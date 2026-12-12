import argparse
import os
import sys

import numpy as np
from PIL import Image

sys.stdout.reconfigure(encoding="utf-8")
EXT = (".jpg", ".jpeg", ".png", ".webp")


def hsv(path):
    with Image.open(path) as im:
        a = np.asarray(im.convert("RGB").convert("HSV")).astype(np.float32)
    return a[..., 0] * 360.0 / 255.0, a[..., 1] / 255.0, a[..., 2] / 255.0


def share(path, lo, hi, min_s=0.12, min_v=0.15):
    h, s, v = hsv(path)
    m = (h >= lo) & (h <= hi) & (s > min_s) & (v > min_v)
    return float(m.mean() * 100.0)


def fix(path, dest, lo, hi, to):
    h, s, v = hsv(path)
    up = np.clip((h - (lo - 20.0)) / 25.0, 0.0, 1.0)
    down = np.clip(((hi + 23.0) - h) / 18.0, 0.0, 1.0)
    w = np.minimum(up, down) * np.clip((s - 0.04) / 0.08, 0.0, 1.0)
    target = to + 360.0 if to < lo else to
    nh = np.mod(h * (1.0 - w) + target * w, 360.0)
    ns = s * (1.0 - 0.5 * w)
    out = np.stack([nh * 255.0 / 360.0, ns * 255.0, v * 255.0], axis=-1)
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "HSV").convert("RGB").save(dest, quality=88)


def files(args):
    for p in args:
        if os.path.isdir(p):
            for n in sorted(os.listdir(p)):
                if n.lower().endswith(EXT):
                    yield os.path.join(p, n)
        elif p.lower().endswith(EXT):
            yield p


def main():
    ap = argparse.ArgumentParser(description="Fail images whose share of a banned hue range (default purple, 250 to 335 degrees) passes --max percent, or whose share of pale tints of it (--pale-hue, saturation over 4 percent, value over 30 percent, as in a lilac sky) passes --pale-max percent. --fix writes recolored copies toward --to degrees into a new folder and never overwrites. Exit 0 when all pass, 1 when one fails. Needs Pillow and numpy.")
    ap.add_argument("paths", nargs="+")
    ap.add_argument("--hue", nargs=2, type=float, default=[250.0, 335.0])
    ap.add_argument("--max", type=float, default=0.5)
    ap.add_argument("--pale-hue", nargs=2, type=float, default=[270.0, 345.0])
    ap.add_argument("--pale-max", type=float, default=0.3)
    ap.add_argument("--fix")
    ap.add_argument("--to", type=float, default=32.0)
    a = ap.parse_args()
    lo, hi = a.hue
    failed = 0
    for f in files(a.paths):
        pct = share(f, lo, hi)
        pale = share(f, a.pale_hue[0], a.pale_hue[1], 0.04, 0.30)
        bad = pct > a.max or pale > a.pale_max
        failed += bad
        print("%s %6.2f%% pale %5.2f%%  %s" % ("FAIL" if bad else "ok  ", pct, pale, f))
        if bad and a.fix:
            os.makedirs(a.fix, exist_ok=True)
            dest = os.path.join(a.fix, os.path.basename(f))
            fix(f, dest, lo, hi, a.to)
            print("      fixed copy %6.2f%%  %s" % (share(dest, lo, hi), dest))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
