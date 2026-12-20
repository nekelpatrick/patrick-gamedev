import argparse
import math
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


def fix(path, dest, lo, hi, to, pale_lo, pale_hi):
    h, s, v = hsv(path)
    a, b = min(lo, pale_lo), max(hi, pale_hi)
    up = np.clip((h - (a - 20.0)) / 20.0, 0.0, 1.0)
    down = np.clip(((b + 20.0) - h) / 20.0, 0.0, 1.0)
    w = np.minimum(up, down)
    warm = to + 360.0 if to < a else to
    target = np.where(h >= (a + b) / 2.0, warm, a - 30.0)
    strong = np.clip((s - 0.18) / 0.12, 0.0, 1.0)
    nh = np.mod(h + (target - h) * w * strong, 360.0)
    grey = w * (1.0 - strong)
    ns = s * (1.0 - grey) + 0.02 * grey
    ns = ns * (1.0 - 0.3 * w * strong)
    out = np.stack([nh * 255.0 / 360.0, ns * 255.0, v * 255.0], axis=-1)
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "HSV").convert("RGB").save(dest, quality=88)


def files(args):
    found = []
    for p in args:
        if os.path.isdir(p):
            inside = [os.path.join(p, n) for n in sorted(os.listdir(p)) if n.lower().endswith(EXT)]
            if not inside:
                print("no image in %s" % p)
                return None
            found.extend(inside)
        elif os.path.isfile(p) and p.lower().endswith(EXT):
            found.append(p)
        else:
            print("no image at %s" % p)
            return None
    return found


def valid(a):
    for name, value in (("--max", a.max), ("--pale-max", a.pale_max)):
        if not math.isfinite(value) or value < 0.0 or value > 100.0:
            print("%s must be a percent from 0 to 100, got %s" % (name, value))
            return False
    for name, pair in (("--hue", a.hue), ("--pale-hue", a.pale_hue)):
        if not all(math.isfinite(v) and 0.0 <= v <= 360.0 for v in pair) or pair[0] > pair[1]:
            print("%s must be two degrees from 0 to 360, low first, got %s %s" % (name, pair[0], pair[1]))
            return False
    if not math.isfinite(a.to) or a.to < 0.0 or a.to > 360.0:
        print("--to must be degrees from 0 to 360, got %s" % a.to)
        return False
    return True


def main():
    ap = argparse.ArgumentParser(description="Fail images whose share of a banned hue range (default purple, 250 to 335 degrees) passes --max percent, or whose share of pale tints of it (--pale-hue, saturation over 4 percent, value over 30 percent, as in a lilac sky) passes --pale-max percent. --fix writes corrected copies into the --fix folder and never overwrites: saturated hues on the warm side of the band turn toward --to degrees, those on the cool side turn blue, and pale tints go grey. Exit 0 when all pass, 1 when one fails, 2 on an out-of-range option, when a path holds no image or when nothing was checked. Needs Pillow and numpy.")
    ap.add_argument("paths", nargs="+")
    ap.add_argument("--hue", nargs=2, type=float, default=[250.0, 335.0])
    ap.add_argument("--max", type=float, default=0.5)
    ap.add_argument("--pale-hue", nargs=2, type=float, default=[270.0, 345.0])
    ap.add_argument("--pale-max", type=float, default=0.3)
    ap.add_argument("--fix")
    ap.add_argument("--to", type=float, default=32.0)
    a = ap.parse_args()
    if not valid(a):
        return 2
    lo, hi = a.hue
    found = files(a.paths)
    if not found:
        print("no images to check")
        return 2
    failed = 0
    for f in found:
        pct = share(f, lo, hi)
        pale = share(f, a.pale_hue[0], a.pale_hue[1], 0.04, 0.30)
        bad = pct > a.max or pale > a.pale_max
        failed += bad
        print("%s %6.2f%% pale %5.2f%%  %s" % ("FAIL" if bad else "ok  ", pct, pale, f))
        if bad and a.fix:
            os.makedirs(a.fix, exist_ok=True)
            dest = os.path.join(a.fix, os.path.basename(f))
            if os.path.exists(dest):
                print("      no fixed copy, %s already exists" % dest)
                continue
            fix(f, dest, lo, hi, a.to, a.pale_hue[0], a.pale_hue[1])
            fixed_pale = share(dest, a.pale_hue[0], a.pale_hue[1], 0.04, 0.30)
            print("      fixed copy %6.2f%% pale %5.2f%%  %s" % (share(dest, lo, hi), fixed_pale, dest))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
