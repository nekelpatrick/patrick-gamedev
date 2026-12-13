import argparse
import os
import re
import shutil
import subprocess
import sys

from PIL import Image, ImageChops, ImageStat

sys.stdout.reconfigure(encoding="utf-8")
SHOT = re.compile(r"^shot-(\d+)\.png$", re.IGNORECASE)
STILL = 0.1


def shots(folder):
    found = []
    for name in os.listdir(folder):
        m = SHOT.match(name)
        if m:
            found.append((int(m.group(1)), os.path.join(folder, name)))
    return [p for _, p in sorted(found)]


def ffmpeg_exe():
    try:
        import imageio_ffmpeg
        return imageio_ffmpeg.get_ffmpeg_exe()
    except Exception:
        return shutil.which("ffmpeg")


def frame(path, crop, scale):
    with Image.open(path) as im:
        rgb = im.convert("RGB")
    if crop:
        x, y, w, h = crop
        if x < 0 or y < 0 or w < 1 or h < 1 or x + w > rgb.width or y + h > rgb.height:
            raise ValueError("crop %d %d %d %d falls outside the %dx%d shot %s" % (x, y, w, h, rgb.width, rgb.height, path))
        rgb = rgb.crop((x, y, x + w, y + h))
    if scale != 1.0:
        size = (max(2, round(rgb.width * scale)), max(2, round(rgb.height * scale)))
        rgb = rgb.resize(size, Image.Resampling.LANCZOS)
    return rgb


def palette(paths, crop, scale, samples):
    step = max(1, len(paths) // samples)
    picked = [frame(p, crop, scale) for p in paths[::step][:samples]]
    w, h = picked[0].size
    board = Image.new("RGB", (w, h * len(picked)))
    for i, im in enumerate(picked):
        board.paste(im.resize((w, h)), (0, i * h))
    return board.quantize(colors=256, method=Image.Quantize.MEDIANCUT)


def start_mp4(exe, out, size, duration):
    cmd = [exe, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "%dx%d" % size,
           "-framerate", "1000/%d" % duration, "-i", "-", "-c:v", "libx264", "-preset", "medium", "-crf", "18",
           "-pix_fmt", "yuv420p", "-movflags", "+faststart", out]
    flags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
    return subprocess.Popen(cmd, stdin=subprocess.PIPE, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE, creationflags=flags)


def main():
    ap = argparse.ArgumentParser(description="Turn a film folder's shot-*.png (from tools/play-build.ps1 -ShotInterval) into an animated GIF, and an MP4 when imageio-ffmpeg or ffmpeg is present, so motion can be seen. Prints how much each frame changed from the one before. Exit 0 when written, 2 on bad arguments or no shots, 3 when no frame differs from the one before or there is only one frame, 4 when the MP4 encoder failed (the GIF is still written).")
    ap.add_argument("folder")
    ap.add_argument("--out", help="GIF path, default <folder>/film.gif; the MP4 goes beside it")
    ap.add_argument("--crop", nargs=4, type=int, metavar=("X", "Y", "W", "H"), help="box in shot pixels, from the top left")
    ap.add_argument("--scale", type=float, default=0.5, help="size after the crop, 1 for full size (default 0.5)")
    ap.add_argument("--duration", type=int, default=100, help="milliseconds each frame shows, 20 or more (default 100)")
    ap.add_argument("--first", type=int, default=0, help="first shot index used")
    ap.add_argument("--count", type=int, default=0, help="shots used from --first, 0 for all")
    ap.add_argument("--dither", action="store_true", help="dither the GIF; smoother gradients, but the noise moves between frames")
    ap.add_argument("--no-mp4", action="store_true")
    a = ap.parse_args()
    if not os.path.isdir(a.folder):
        print("No folder at %s" % a.folder)
        return 2
    if a.duration < 20 or not 0.05 <= a.scale <= 4.0 or a.first < 0 or a.count < 0:
        print("--duration needs 20 ms or more, --scale 0.05 to 4, --first and --count 0 or more")
        return 2
    paths = shots(a.folder)
    if a.count:
        paths = paths[a.first:a.first + a.count]
    else:
        paths = paths[a.first:]
    if not paths:
        print("No shot-*.png in %s" % a.folder)
        return 2
    crop = tuple(a.crop) if a.crop else None
    out = a.out or os.path.join(a.folder, "film.gif")
    try:
        pal = palette(paths, crop, a.scale, 8)
    except (ValueError, OSError) as e:
        print(e)
        return 2
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    dither = Image.Dither.FLOYDSTEINBERG if a.dither else Image.Dither.NONE
    exe = None if a.no_mp4 else ffmpeg_exe()
    mp4 = os.path.splitext(out)[0] + ".mp4"
    enc = None
    frames = []
    changes = []
    prev = None
    for p in paths:
        try:
            rgb = frame(p, crop, a.scale)
        except (ValueError, OSError) as e:
            print(e)
            return 2
        if prev is not None:
            changes.append(sum(ImageStat.Stat(ImageChops.difference(rgb, prev)).mean) / 3.0)
        prev = rgb
        frames.append(rgb.quantize(palette=pal, dither=dither))
        if exe:
            even = rgb.crop((0, 0, rgb.width - rgb.width % 2, rgb.height - rgb.height % 2))
            if enc is None:
                enc = start_mp4(exe, mp4, even.size, a.duration)
            try:
                enc.stdin.write(even.tobytes())
            except OSError:
                pass
    frames[0].save(out, save_all=True, append_images=frames[1:], duration=a.duration, loop=0, disposal=1)
    w, h = frames[0].size
    print("GIF %s  %d frames  %dx%d  %d ms each  %.1f s" % (out, len(frames), w, h, a.duration, len(frames) * a.duration / 1000.0))
    code = 0
    if enc is not None:
        enc.stdin.close()
        err = enc.stderr.read().decode("utf-8", "replace").strip()
        if enc.wait() == 0:
            print("MP4 %s" % mp4)
        else:
            print("MP4 failed: %s" % err.splitlines()[-1] if err else "MP4 failed")
            code = 4
    elif not a.no_mp4:
        print("MP4 skipped: neither imageio-ffmpeg nor ffmpeg was found")
    if not changes:
        print("Only one frame, so no pair shows whether anything moved.")
        return 3
    if changes:
        moving = sum(1 for c in changes if c >= STILL)
        print("Change from the frame before, mean of 0-255 levels: mean %.2f  min %.2f  max %.2f  moving pairs %d of %d" % (sum(changes) / len(changes), min(changes), max(changes), moving, len(changes)))
        if moving == 0:
            print("No frame differs from the one before by %.1f levels or more: nothing moved." % STILL)
            return 3
    return code


if __name__ == "__main__":
    sys.exit(main())
