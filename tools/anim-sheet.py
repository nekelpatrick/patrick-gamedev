import argparse
import json
import math
import os
import sys

import av
import numpy as np
from PIL import Image, ImageFilter


def parse_key(text):
    text = text.strip().lstrip("\x23")
    if len(text) != 6:
        raise ValueError("--key needs six hex digits, like 00b140")
    try:
        rgb = [int(text[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    except ValueError:
        raise ValueError("--key needs six hex digits, like 00b140")
    order = sorted(range(3), key=lambda c: rgb[c], reverse=True)
    if rgb[order[0]] - rgb[order[1]] < 0.15:
        raise ValueError("--key needs one channel well above the other two, because the keyer works on that channel")
    return order[0]


def key_frame(rgb, channel, low, high, erode):
    f = rgb.astype(np.float32) / 255.0
    others = [c for c in range(3) if c != channel]
    rest = np.maximum(f[..., others[0]], f[..., others[1]])
    spill = f[..., channel] - rest
    alpha = 1.0 - np.clip((spill - low) / max(high - low, 1e-4), 0.0, 1.0)
    f[..., channel] = np.minimum(f[..., channel], rest + 0.02)
    out = np.concatenate([f, alpha[..., None]], axis=-1)
    image = Image.fromarray((out * 255.0 + 0.5).astype(np.uint8), "RGBA")
    if erode > 0:
        a = image.getchannel("A").filter(ImageFilter.MinFilter(erode * 2 + 1))
        image.putalpha(a)
    return image


def anchor_of(image, threshold=128):
    a = np.asarray(image.getchannel("A"))
    mask = a >= threshold
    rows = np.where(mask.sum(axis=1) > 2)[0]
    if rows.size == 0:
        return None
    top, bottom = int(rows[0]), int(rows[-1])
    band = max(1, int((bottom - top) * 0.15))
    ys, xs = np.nonzero(mask[bottom - band:bottom + 1])
    cx = float(xs.mean()) if xs.size else float(np.nonzero(mask)[1].mean())
    return cx, float(bottom), float(bottom - top)


def shift(image, dx, dy):
    if abs(dx) < 0.25 and abs(dy) < 0.25:
        return image
    return image.transform(image.size, Image.AFFINE, (1, 0, -dx, 0, 1, -dy), resample=Image.BILINEAR, fillcolor=(0, 0, 0, 0))


def thumb(image, size=64):
    small = image.resize((size, size), Image.BILINEAR)
    arr = np.asarray(small).astype(np.float32) / 255.0
    lum = arr[..., :3].mean(axis=-1) * arr[..., 3]
    return np.concatenate([lum.ravel(), arr[..., 3].ravel()])


def scan(path, channel, args):
    container = av.open(path)
    try:
        stream = container.streams.video[0]
        rate = stream.average_rate
        fps = float(rate) if rate else 24.0
        base = None
        size = None
        drift = 0.0
        offsets = []
        thumbs = []
        heights = []
        for frame in container.decode(stream):
            keyed = key_frame(frame.to_ndarray(format="rgb24"), channel, args.low, args.high, args.erode)
            if size is None:
                size = keyed.size
            anchor = anchor_of(keyed)
            if base is None and anchor is not None:
                base = anchor
            dx = dy = 0.0
            if anchor is not None:
                dx, dy = base[0] - anchor[0], base[1] - anchor[1]
                drift = max(drift, math.hypot(dx, dy))
                heights.append(anchor[2])
            offsets.append((dx, dy))
            if not args.no_stabilize:
                keyed = shift(keyed, dx, dy)
            thumbs.append(thumb(keyed))
    finally:
        container.close()
    return fps, size, base, drift, offsets, thumbs, heights


def collect(path, wanted, offsets, channel, args):
    images = {}
    last = max(wanted)
    container = av.open(path)
    try:
        stream = container.streams.video[0]
        for index, frame in enumerate(container.decode(stream)):
            if index in wanted:
                keyed = key_frame(frame.to_ndarray(format="rgb24"), channel, args.low, args.high, args.erode)
                if not args.no_stabilize:
                    dx, dy = offsets[index]
                    keyed = shift(keyed, dx, dy)
                images[index] = keyed
            if index >= last:
                break
    finally:
        container.close()
    return images


def find_loop(thumbs, fps, min_s, max_s):
    n = len(thumbs)
    lo = max(2, int(round(min_s * fps)))
    hi = max(lo, int(round(max_s * fps)))
    table = np.stack(thumbs)
    best = None
    for i in range(n - lo):
        first = i + lo
        stop = min(n, i + hi + 1)
        errs = np.mean((table[first:stop] - table[i]) ** 2, axis=1)
        for k in np.nonzero(errs <= errs.min() + 1e-9)[0]:
            rank = (round(float(errs[k]), 9), -(int(k) + lo))
            if best is None or rank < best[0]:
                best = (rank, i, first + int(k), float(errs[k]))
    if best is None:
        return None
    return best[1], best[2], best[3]


def find_oneshot(thumbs, fps, lead_s, tail_s, onset_share):
    n = len(thumbs)
    diffs = [float(np.mean((thumbs[0] - t) ** 2)) for t in thumbs]
    peak = int(np.argmax(diffs))
    threshold = diffs[peak] * onset_share
    onset = next((k for k in range(n) if diffs[k] > threshold), 0)
    start = max(0, onset - int(round(lead_s * fps)))
    settled = next((k for k in range(peak, n) if diffs[k] < threshold), None)
    if settled is None:
        settled = peak + int(np.argmin(diffs[peak:]))
    end = min(n - 1, settled + int(round(tail_s * fps)))
    if end <= start:
        end = n - 1
    return start, end, diffs[end], peak


def check(args):
    problems = []
    if args.frames < 2:
        problems.append("--frames must be 2 or more")
    if args.cols < 0:
        problems.append("--cols must be 0 (automatic) or more")
    if args.cell < 8:
        problems.append("--cell must be 8 pixels or more")
    if not 0.0 <= args.low < args.high <= 1.0:
        problems.append("--low and --high need 0 <= low < high <= 1")
    if args.erode < 0:
        problems.append("--erode must be 0 or more")
    if args.min_loop <= 0.0 or args.max_loop < args.min_loop:
        problems.append("--min-loop must be above 0 and at most --max-loop")
    if args.loop_error <= 0.0:
        problems.append("--loop-error must be above 0")
    if args.lead < 0.0 or args.tail < 0.0:
        problems.append("--lead and --tail must be 0 or more")
    if not 0.0 < args.onset < 1.0:
        problems.append("--onset must be between 0 and 1")
    if args.speed <= 0.0:
        problems.append("--speed must be above 0")
    return problems


def main():
    parser = argparse.ArgumentParser(description="Turn a chroma-keyed character clip into a sprite atlas, metadata and previews.")
    parser.add_argument("video")
    parser.add_argument("out_dir")
    parser.add_argument("name")
    parser.add_argument("--mode", choices=["loop", "oneshot"], default="loop")
    parser.add_argument("--frames", type=int, default=16)
    parser.add_argument("--cols", type=int, default=0)
    parser.add_argument("--cell", type=int, default=384)
    parser.add_argument("--key", default="00b140")
    parser.add_argument("--low", type=float, default=0.06)
    parser.add_argument("--high", type=float, default=0.22)
    parser.add_argument("--erode", type=int, default=1)
    parser.add_argument("--min-loop", type=float, default=0.6)
    parser.add_argument("--max-loop", type=float, default=2.4)
    parser.add_argument("--loop-error", type=float, default=0.004)
    parser.add_argument("--speed", type=float, default=1.0)
    parser.add_argument("--lead", type=float, default=0.15)
    parser.add_argument("--tail", type=float, default=0.1)
    parser.add_argument("--onset", type=float, default=0.18)
    parser.add_argument("--no-stabilize", action="store_true")
    args = parser.parse_args()

    problems = check(args)
    try:
        channel = parse_key(args.key)
    except ValueError as error:
        problems.append(str(error))
    if problems:
        print("anim-sheet: " + "; ".join(problems))
        return 2

    try:
        fps, size, base, drift, offsets, thumbs, heights = scan(args.video, channel, args)
    except (av.error.FFmpegError, IndexError) as error:
        print("anim-sheet: could not read " + args.video + ": " + str(error))
        return 2
    if not thumbs:
        print("anim-sheet: no frames in " + args.video)
        return 2
    if base is None:
        print("anim-sheet: keying left nothing opaque; check --key, --low and --high")
        return 3

    within = None
    if args.mode == "loop":
        found = find_loop(thumbs, fps, args.min_loop, args.max_loop)
        if found is None:
            print("anim-sheet: the clip has {0} frames, fewer than --min-loop needs at {1:.3f} fps".format(len(thumbs), fps))
            return 4
        start, end, err = found
        within = err <= args.loop_error
        picks = [start + (end - start) * i / args.frames for i in range(args.frames)]
        peak = None
    else:
        start, end, err, peak = find_oneshot(thumbs, fps, args.lead, args.tail, args.onset)
        picks = [start + (end - start) * i / max(1, args.frames - 1) for i in range(args.frames)]
    indices = [int(round(p)) for p in picks]

    images = collect(args.video, set(indices), offsets, channel, args)
    missing = sorted(set(indices) - set(images))
    if missing:
        print("anim-sheet: the second read of " + args.video + " lacked frames " + ", ".join(str(m) for m in missing[:5]))
        return 2
    chosen = [images[i] for i in indices]

    cols = args.cols if args.cols > 0 else int(math.ceil(math.sqrt(args.frames)))
    rows = int(math.ceil(args.frames / cols))
    w, h = size
    cell_w = args.cell
    cell_h = int(round(args.cell * h / w))
    atlas = Image.new("RGBA", (cols * cell_w, rows * cell_h), (0, 0, 0, 0))
    for index, image in enumerate(chosen):
        cell = image.resize((cell_w, cell_h), Image.LANCZOS)
        atlas.paste(cell, ((index % cols) * cell_w, (index // cols) * cell_h))

    os.makedirs(args.out_dir, exist_ok=True)
    atlas_path = os.path.join(args.out_dir, args.name + ".png")
    atlas.save(atlas_path, optimize=True)

    span_s = (end - start) / fps / args.speed
    play_fps = args.frames / span_s if span_s > 0 else 12.0
    if args.mode == "oneshot":
        play_fps = (args.frames - 1) / span_s if span_s > 0 else 12.0
    meta = {
        "name": args.name,
        "source": os.path.basename(args.video),
        "mode": args.mode,
        "frames": args.frames,
        "cols": cols,
        "rows": rows,
        "cellWidth": cell_w,
        "cellHeight": cell_h,
        "fps": round(play_fps, 3),
        "sourceFps": round(fps, 3),
        "sourceFrames": len(thumbs),
        "startSeconds": round(start / fps, 3),
        "endSeconds": round(end / fps, 3),
        "matchError": round(err, 6),
        "withinLoopError": within,
        "speed": args.speed,
        "peakSeconds": None if peak is None else round(peak / fps, 3),
        "anchorDriftPixels": round(drift, 2),
        "stabilized": not args.no_stabilize,
        "heightRange": [round(min(heights), 1), round(max(heights), 1)] if heights else None,
        "pivot": [round(base[0] / w, 4), round(1.0 - base[1] / h, 4)],
    }
    with open(os.path.join(args.out_dir, args.name + ".json"), "w", encoding="utf-8") as handle:
        json.dump(meta, handle, indent=2, allow_nan=False)

    strip_h = 256
    strip_w = int(round(strip_h * w / h))
    strip = Image.new("RGB", (strip_w * len(chosen), strip_h), (38, 34, 32))
    gif_frames = []
    for index, image in enumerate(chosen):
        small = image.resize((strip_w, strip_h), Image.LANCZOS)
        bg = Image.new("RGBA", small.size, (38, 34, 32, 255))
        bg.alpha_composite(small)
        strip.paste(bg.convert("RGB"), (index * strip_w, 0))
        gif_frames.append(bg.convert("P", palette=Image.ADAPTIVE, colors=128))
    strip.save(os.path.join(args.out_dir, args.name + "-strip.jpg"), quality=90)
    duration = int(round(1000.0 / max(play_fps, 1.0)))
    gif_frames[0].save(os.path.join(args.out_dir, args.name + ".gif"), save_all=True, append_images=gif_frames[1:], duration=duration, loop=0, disposal=2)

    if within is False:
        sys.stderr.write("anim-sheet: no loop between --min-loop and --max-loop stays under --loop-error {0}; the best seam is {1:.6f} and will jump\n".format(args.loop_error, err))
    print(json.dumps(meta, allow_nan=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
