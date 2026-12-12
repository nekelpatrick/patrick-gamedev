import argparse
import json
import math
import os
import sys

import av
import numpy as np
from PIL import Image, ImageFilter


def read_frames(path):
    container = av.open(path)
    stream = container.streams.video[0]
    rate = stream.average_rate
    fps = float(rate) if rate else 24.0
    frames = [frame.to_ndarray(format="rgb24") for frame in container.decode(stream)]
    container.close()
    return frames, fps


def parse_key(text):
    text = text.strip().lstrip("\x23")
    return tuple(int(text[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


def key_frame(rgb, key, low, high, erode):
    f = rgb.astype(np.float32) / 255.0
    r, g, b = f[..., 0], f[..., 1], f[..., 2]
    if key[1] >= max(key[0], key[2]):
        spill = g - np.maximum(r, b)
    elif key[2] >= max(key[0], key[1]):
        spill = b - np.maximum(r, g)
    else:
        spill = r - np.maximum(g, b)
    alpha = 1.0 - np.clip((spill - low) / max(high - low, 1e-4), 0.0, 1.0)
    if key[1] >= max(key[0], key[2]):
        g = np.minimum(g, np.maximum(r, b) + 0.02)
    elif key[2] >= max(key[0], key[1]):
        b = np.minimum(b, np.maximum(r, g) + 0.02)
    else:
        r = np.minimum(r, np.maximum(g, b) + 0.02)
    out = np.stack([r, g, b, alpha], axis=-1)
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


def find_loop(thumbs, fps, min_s, max_s):
    n = len(thumbs)
    lo = max(2, int(round(min_s * fps)))
    hi = max(lo + 1, int(round(max_s * fps)))
    best = None
    for i in range(0, max(1, n // 2)):
        for j in range(i + lo, min(n, i + hi + 1)):
            err = float(np.mean((thumbs[i] - thumbs[j]) ** 2))
            score = err - 0.00002 * (j - i)
            if best is None or score < best[0]:
                best = (score, i, j, err)
    if best is None:
        return 0, n - 1, float("nan")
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
    parser.add_argument("--lead", type=float, default=0.15)
    parser.add_argument("--tail", type=float, default=0.1)
    parser.add_argument("--onset", type=float, default=0.18)
    parser.add_argument("--no-stabilize", action="store_true")
    args = parser.parse_args()

    frames, fps = read_frames(args.video)
    if not frames:
        print("anim-sheet: no frames in " + args.video)
        return 2
    key = parse_key(args.key)
    keyed = [key_frame(f, key, args.low, args.high, args.erode) for f in frames]

    anchors = [anchor_of(k) for k in keyed]
    base = next((a for a in anchors if a is not None), None)
    if base is None:
        print("anim-sheet: keying left nothing opaque; check --key, --low and --high")
        return 3
    drift = 0.0
    heights = [a[2] for a in anchors if a is not None]
    if not args.no_stabilize:
        fixed = []
        for k, a in zip(keyed, anchors):
            if a is None:
                fixed.append(k)
                continue
            dx, dy = base[0] - a[0], base[1] - a[1]
            drift = max(drift, math.hypot(dx, dy))
            fixed.append(shift(k, dx, dy))
        keyed = fixed

    thumbs = [thumb(k) for k in keyed]
    if args.mode == "loop":
        start, end, err = find_loop(thumbs, fps, args.min_loop, args.max_loop)
        picks = [start + (end - start) * i / args.frames for i in range(args.frames)]
        peak = None
    else:
        start, end, err, peak = find_oneshot(thumbs, fps, args.lead, args.tail, args.onset)
        picks = [start + (end - start) * i / max(1, args.frames - 1) for i in range(args.frames)]
    chosen = [keyed[int(round(p))] for p in picks]

    cols = args.cols if args.cols > 0 else int(math.ceil(math.sqrt(args.frames)))
    rows = int(math.ceil(args.frames / cols))
    w, h = chosen[0].size
    cell_w = args.cell
    cell_h = int(round(args.cell * h / w))
    atlas = Image.new("RGBA", (cols * cell_w, rows * cell_h), (0, 0, 0, 0))
    for index, image in enumerate(chosen):
        cell = image.resize((cell_w, cell_h), Image.LANCZOS)
        atlas.paste(cell, ((index % cols) * cell_w, (index // cols) * cell_h))

    os.makedirs(args.out_dir, exist_ok=True)
    atlas_path = os.path.join(args.out_dir, args.name + ".png")
    atlas.save(atlas_path, optimize=True)

    span_s = (end - start) / fps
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
        "sourceFrames": len(frames),
        "startSeconds": round(start / fps, 3),
        "endSeconds": round(end / fps, 3),
        "matchError": round(err, 6),
        "peakSeconds": None if peak is None else round(peak / fps, 3),
        "anchorDriftPixels": round(drift, 2),
        "heightRange": [round(min(heights), 1), round(max(heights), 1)] if heights else None,
        "pivot": [round(base[0] / w, 4), round(1.0 - base[1] / h, 4)],
    }
    with open(os.path.join(args.out_dir, args.name + ".json"), "w", encoding="utf-8") as handle:
        json.dump(meta, handle, indent=2)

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

    print(json.dumps(meta))
    return 0


if __name__ == "__main__":
    sys.exit(main())
