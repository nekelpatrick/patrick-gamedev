"""Turn build frames into review images a person can read.

One frame per image at full width, a caption bar that says what is on screen and where to
look, numbered boxes on the frame with enlarged insets below it, and an optional before
frame stacked above the after frame.

    python -I tools/review-shot.py <frame.png> <out.jpg> --title "..." --note "..."
        [--zoom x,y,w,h[,label]] ... [--before <frame.png>] [--before-title "..."]

Zoom boxes are in the frame's own pixels. Output is a JPEG at quality 92.
"""

import argparse
import sys

from PIL import Image, ImageDraw, ImageFont

WIDTH = 1920
PAD = 24
BAR_BG = (17, 15, 13)
BONE = (236, 228, 212)
DIM = (178, 168, 150)
BOX = (255, 196, 64)
FONT_DIR = "C:/Windows/Fonts/"


def font(name, size):
    try:
        return ImageFont.truetype(FONT_DIR + name, size)
    except OSError:
        return ImageFont.load_default(size)


TITLE = font("segoeuib.ttf", 40)
NOTE = font("segoeui.ttf", 28)
TAG = font("segoeuib.ttf", 30)


def wrap(draw, text, face, width):
    lines = []
    for paragraph in text.split("\n"):
        line = ""
        for word in paragraph.split():
            trial = (line + " " + word).strip()
            if draw.textlength(trial, font=face) <= width:
                line = trial
            else:
                if line:
                    lines.append(line)
                line = word
        lines.append(line)
    return lines


def caption(title, note):
    probe = ImageDraw.Draw(Image.new("RGB", (1, 1)))
    lines = wrap(probe, note, NOTE, WIDTH - 2 * PAD) if note else []
    height = PAD + 52 + len(lines) * 38 + PAD
    bar = Image.new("RGB", (WIDTH, height), BAR_BG)
    draw = ImageDraw.Draw(bar)
    draw.text((PAD, PAD), title, font=TITLE, fill=BONE)
    y = PAD + 56
    for line in lines:
        draw.text((PAD, y), line, font=NOTE, fill=DIM)
        y += 38
    return bar


def fit(frame):
    if frame.width == WIDTH:
        return frame, 1.0
    scale = WIDTH / frame.width
    return frame.resize((WIDTH, round(frame.height * scale)), Image.LANCZOS), scale


def parse_zoom(text):
    parts = text.split(",")
    if len(parts) < 4:
        raise argparse.ArgumentTypeError("zoom takes x,y,w,h[,label]")
    x, y, w, h = (int(p) for p in parts[:4])
    label = ",".join(parts[4:]).strip() if len(parts) > 4 else ""
    return x, y, w, h, label


def boxes(frame, scale, zooms):
    draw = ImageDraw.Draw(frame)
    for i, (x, y, w, h, _) in enumerate(zooms, 1):
        rect = [x * scale, y * scale, (x + w) * scale, (y + h) * scale]
        draw.rectangle(rect, outline=BOX, width=4)
        draw.rectangle([rect[0], rect[1] - 40, rect[0] + 40, rect[1]], fill=BOX)
        draw.text((rect[0] + 11, rect[1] - 40), str(i), font=TAG, fill=BAR_BG)


def insets(source, zooms):
    cell = (WIDTH - 3 * PAD) // 2
    tall = 560
    rows = []
    for start in range(0, len(zooms), 2):
        pair = zooms[start:start + 2]
        crops = []
        for i, (x, y, w, h, label) in enumerate(pair, start + 1):
            crop = source.crop((x, y, x + w, y + h))
            scale = min(cell / w, tall / h)
            crop = crop.resize((round(w * scale), round(h * scale)), Image.LANCZOS)
            tag = caption(f"{i}. {label}" if label else str(i), "")
            panel = Image.new("RGB", (cell, crop.height + tag.height), BAR_BG)
            panel.paste(crop, ((cell - crop.width) // 2, 0))
            panel.paste(tag.crop((0, 0, cell, tag.height)), (0, crop.height))
            crops.append(panel)
        height = max(p.height for p in crops) + PAD
        row = Image.new("RGB", (WIDTH, height), BAR_BG)
        for j, panel in enumerate(crops):
            row.paste(panel, (PAD + j * (cell + PAD), 0))
        rows.append(row)
    return rows


def stack(parts):
    out = Image.new("RGB", (WIDTH, sum(p.height for p in parts)), BAR_BG)
    y = 0
    for part in parts:
        out.paste(part, (0, y))
        y += part.height
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("frame")
    ap.add_argument("out")
    ap.add_argument("--title", required=True)
    ap.add_argument("--note", default="")
    ap.add_argument("--zoom", action="append", type=parse_zoom, default=[])
    ap.add_argument("--before")
    ap.add_argument("--before-title", default="Before")
    args = ap.parse_args()

    source = Image.open(args.frame).convert("RGB")
    for x, y, w, h, _ in args.zoom:
        if w <= 0 or h <= 0 or x < 0 or y < 0 or x + w > source.width or y + h > source.height:
            sys.exit(f"zoom {x},{y},{w},{h} falls outside the {source.width}x{source.height} frame")

    parts = []
    if args.before:
        before, _ = fit(Image.open(args.before).convert("RGB"))
        parts += [caption(args.before_title, ""), before]
    after, scale = fit(source.copy())
    boxes(after, scale, args.zoom)
    parts += [caption(args.title, args.note), after]
    parts += insets(source, args.zoom)
    stack(parts).save(args.out, "JPEG", quality=92, subsampling=0)
    print(args.out)


if __name__ == "__main__":
    main()
