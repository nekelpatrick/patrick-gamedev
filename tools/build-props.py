import json
import math
import os
import sys
import traceback

import bmesh
import bpy
import numpy as np

USAGE = "blender --background --python tools/build-props.py -- <out_folder> [--blend out.blend] [--report out.json] [--size 1024]"

SIZE = 1024
MATERIAL = "props"

STEEL = (0.0, 0.5, 0.5, 1.0)
IRON = (0.5, 0.75, 0.75, 1.0)
LEATHER = (0.75, 0.75, 1.0, 1.0)
WOOD = (0.5, 0.5, 1.0, 0.75)
FACE = (0.0, 0.0, 0.5, 0.5)
HEMP = (0.5, 0.375, 0.625, 0.5)
SLAG = (0.5, 0.0, 0.75, 0.25)
BARK = (0.75, 0.0, 1.0, 0.25)
PAD = 0.01
MAUL_HEAD = 1.8
EMBER = (1.0, 0.36, 0.08)
SHARP = math.radians(40.0)

SHIELD_TOP = 0.34
SHIELD_RIM = 0.026
SHIELD_THICK = 0.018
SHIELD_BEND = 0.55
SHIELD_OUTLINE = ((0.34, 0.25), (0.31, 0.28), (0.12, 0.28), (-0.12, 0.235), (-0.32, 0.16), (-0.47, 0.075), (-0.58, 0.0))
SHIELD_ARM = 0.07
SHIELD_CROSS_ARM = 0.042
SHIELD_CROSS_BAR = 0.12


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opts = {"out": "", "blend": "", "report": "", "size": SIZE}
    rest = []
    i = 0
    while i < len(argv):
        a = argv[i]
        if a in ("--blend", "--report", "--size"):
            opts[a[2:]] = argv[i + 1]
            i += 2
        else:
            rest.append(a)
            i += 1
    if len(rest) != 1:
        raise SystemExit("usage: " + USAGE)
    opts["out"] = os.path.abspath(rest[0])
    opts["size"] = int(opts["size"])
    return opts


class Part:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    def face(self, points, uvs):
        verts = [self.bm.verts.new(p) for p in points]
        f = self.bm.faces.new(verts)
        for loop, uv in zip(f.loops, uvs):
            loop[self.uv].uv = uv
        return f


def region_uv(region, s, t):
    u0, v0, u1, v1 = region
    return (u0 + PAD + (u1 - u0 - 2 * PAD) * s, v0 + PAD + (v1 - v0 - 2 * PAD) * t)


def tube(part, region, rings, sides, length_span):
    z0 = rings[0][0]
    z1 = rings[-1][0]
    span = max(1e-6, z1 - z0)
    for r in range(len(rings) - 1):
        za, ra = rings[r]
        zb, rb = rings[r + 1]
        for k in range(sides):
            a0 = 2.0 * math.pi * k / sides
            a1 = 2.0 * math.pi * (k + 1) / sides
            pts = [
                (ra * math.cos(a0), ra * math.sin(a0), za),
                (ra * math.cos(a1), ra * math.sin(a1), za),
                (rb * math.cos(a1), rb * math.sin(a1), zb),
                (rb * math.cos(a0), rb * math.sin(a0), zb),
            ]
            ta = length_span[0] + (length_span[1] - length_span[0]) * (za - z0) / span
            tb = length_span[0] + (length_span[1] - length_span[0]) * (zb - z0) / span
            uvs = [region_uv(region, k / sides, ta), region_uv(region, (k + 1) / sides, ta),
                   region_uv(region, (k + 1) / sides, tb), region_uv(region, k / sides, tb)]
            if ra > 1e-6 or rb > 1e-6:
                if ra <= 1e-6:
                    part.face([pts[0], pts[2], pts[3]], [uvs[0], uvs[2], uvs[3]])
                elif rb <= 1e-6:
                    part.face([pts[0], pts[1], pts[2]], [uvs[0], uvs[1], uvs[2]])
                else:
                    part.face(pts, uvs)


def cap(part, region, z, radius, sides, down):
    pts = []
    uvs = []
    for k in range(sides):
        a = 2.0 * math.pi * k / sides
        pts.append((radius * math.cos(a), radius * math.sin(a), z))
        uvs.append(region_uv(region, 0.5 + 0.5 * math.cos(a), 0.5 + 0.5 * math.sin(a)))
    if down:
        pts.reverse()
        uvs.reverse()
    part.face(pts, uvs)


def box(part, region, lo, hi):
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    c = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
    quads = ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (1, 2, 6, 5), (3, 0, 4, 7))
    for q in quads:
        pts = [c[i] for i in q]
        part.face(pts, [region_uv(region, 0, 0), region_uv(region, 1, 0), region_uv(region, 1, 1), region_uv(region, 0, 1)])


def beam(part, region, a, b, width, height, up):
    a = np.array(a, dtype=np.float64)
    b = np.array(b, dtype=np.float64)
    axis = b - a
    length = np.linalg.norm(axis)
    if length < 1e-6:
        return
    axis /= length
    up = np.array(up, dtype=np.float64)
    up = up - axis * np.dot(up, axis)
    up /= max(1e-6, np.linalg.norm(up))
    side = np.cross(axis, up)
    hw = side * width * 0.5
    hh = up * height * 0.5
    ring_a = [a - hw - hh, a + hw - hh, a + hw + hh, a - hw + hh]
    ring_b = [b - hw - hh, b + hw - hh, b + hw + hh, b - hw + hh]
    for k in range(4):
        k1 = (k + 1) % 4
        pts = [tuple(ring_a[k]), tuple(ring_b[k]), tuple(ring_b[k1]), tuple(ring_a[k1])]
        part.face(pts, [region_uv(region, k / 4.0, 0), region_uv(region, k / 4.0, 1), region_uv(region, (k + 1) / 4.0, 1), region_uv(region, (k + 1) / 4.0, 0)])
    part.face([tuple(p) for p in ring_a], [region_uv(region, 0, 0), region_uv(region, 0.2, 0), region_uv(region, 0.2, 0.2), region_uv(region, 0, 0.2)])
    part.face([tuple(p) for p in reversed(ring_b)], [region_uv(region, 0.8, 0.8), region_uv(region, 1, 0.8), region_uv(region, 1, 1), region_uv(region, 0.8, 1)])


def poly(part, points, uvs):
    pts = []
    uv = []
    for p, u in zip(points, uvs):
        if pts and sum((p[i] - pts[-1][i]) ** 2 for i in range(3)) < 1e-12:
            continue
        pts.append(p)
        uv.append(u)
    if len(pts) > 2 and sum((pts[0][i] - pts[-1][i]) ** 2 for i in range(3)) < 1e-12:
        pts.pop()
        uv.pop()
    if len(pts) >= 3:
        part.face(pts, uv)


def build_spear():
    part = Part("spear")
    sides = 8
    tube(part, WOOD, [(-0.66, 0.0165), (1.12, 0.0152)], sides, (0.0, 1.0))
    tube(part, LEATHER, [(-0.13, 0.0192), (0.13, 0.0192)], sides, (0.0, 1.0))
    cap(part, LEATHER, -0.13, 0.0192, sides, True)
    cap(part, LEATHER, 0.13, 0.0192, sides, False)
    tube(part, IRON, [(-0.73, 0.0), (-0.70, 0.012), (-0.66, 0.0185), (-0.61, 0.0185)], sides, (0.0, 1.0))
    cap(part, IRON, -0.61, 0.0185, sides, False)
    tube(part, IRON, [(1.10, 0.0215), (1.18, 0.0195), (1.21, 0.0135)], sides, (0.0, 1.0))
    cap(part, IRON, 1.10, 0.0215, sides, True)
    base = 1.21
    profile = [(0.0, 0.011), (0.04, 0.027), (0.10, 0.033), (0.16, 0.026), (0.22, 0.012), (0.26, 0.0)]
    thick = 0.0055
    for i in range(len(profile) - 1):
        za, wa = profile[i]
        zb, wb = profile[i + 1]
        ta_ = min(1.0, wa / 0.02 + 0.3) * thick
        tb_ = min(1.0, wb / 0.02 + 0.3) * thick
        ra = [(wa, 0.0, base + za), (0.0, ta_, base + za), (-wa, 0.0, base + za), (0.0, -ta_, base + za)]
        rb = [(wb, 0.0, base + zb), (0.0, tb_, base + zb), (-wb, 0.0, base + zb), (0.0, -tb_, base + zb)]
        ta = za / 0.26
        tb = zb / 0.26
        for k in range(4):
            k1 = (k + 1) % 4
            poly(part, [ra[k], ra[k1], rb[k1], rb[k]], [region_uv(STEEL, k / 4.0, ta), region_uv(STEEL, (k + 1) / 4.0, ta), region_uv(STEEL, (k + 1) / 4.0, tb), region_uv(STEEL, k / 4.0, tb)])
    return part


def build_pitchfork():
    part = Part("pitchfork")
    sides = 7
    tube(part, WOOD, [(-0.72, 0.0145), (0.40, 0.0160), (0.96, 0.0150)], sides, (0.0, 1.0))
    cap(part, WOOD, -0.72, 0.0145, sides, True)
    tube(part, IRON, [(0.93, 0.0190), (1.02, 0.0175)], sides, (0.0, 1.0))
    cap(part, IRON, 0.93, 0.0190, sides, True)
    beam(part, IRON, (-0.085, 0.0, 1.02), (0.085, 0.0, 1.02), 0.024, 0.018, (0.0, 1.0, 0.0))
    for x, lean in ((-0.075, -0.012), (0.0, 0.0), (0.075, 0.012)):
        root = (x, 0.0, 1.02)
        knee = (x + lean, -0.010, 1.16)
        tip = (x + lean * 1.6, -0.032, 1.32)
        beam(part, IRON, root, knee, 0.012, 0.012, (0.0, 1.0, 0.0))
        beam(part, IRON, knee, tip, 0.007, 0.007, (0.0, 1.0, 0.0))
    return part


def shield_half_width(z):
    pts = SHIELD_OUTLINE
    if z >= pts[0][0]:
        return pts[0][1]
    for i in range(len(pts) - 1):
        za, wa = pts[i]
        zb, wb = pts[i + 1]
        if zb <= z <= za:
            t = (z - za) / (zb - za)
            return wa + (wb - wa) * t
    return 0.0


def shield_y(x):
    return x * x / (2.0 * SHIELD_BEND)


def sheet_uv(region, x, z):
    return region_uv(region, (x + 0.30) / 0.60, (z + 0.60) / 0.96)


def build_shield():
    part = Part("shield")
    rows = [SHIELD_TOP, SHIELD_TOP - SHIELD_RIM]
    z = SHIELD_TOP - SHIELD_RIM
    while z > -0.52:
        z = max(z - 0.06, -0.52)
        rows.append(z)
    rows.append(-0.58)
    cols = 8
    grid = []
    for z in rows:
        w = shield_half_width(z)
        inner = max(0.0, w - SHIELD_RIM)
        xs = [-w] + [(-inner + 2.0 * inner * k / cols) for k in range(cols + 1)] + [w]
        grid.append([(x, z) for x in xs])
    n = len(grid[0])
    last = len(grid) - 2
    for r in range(len(grid) - 1):
        for k in range(n - 1):
            quad = (grid[r + 1][k], grid[r + 1][k + 1], grid[r][k + 1], grid[r][k])
            rim = r == 0 or k == 0 or k == n - 2 or r == last
            region = STEEL if rim else FACE
            front = [(p[0], shield_y(p[0]), p[1]) for p in quad]
            poly(part, front, [sheet_uv(region, p[0], p[1]) for p in quad])
            back = [(p[0], shield_y(p[0]) + SHIELD_THICK, p[1]) for p in reversed(quad)]
            poly(part, back, [sheet_uv(WOOD, p[0], p[1]) for p in reversed(quad)])
    left = [row[0] for row in grid]
    right = [row[-1] for row in grid]
    for chain, flip in ((left, True), (right, False), (grid[0], False)):
        for i in range(len(chain) - 1):
            p = chain[i]
            q = chain[i + 1]
            pf = (p[0], shield_y(p[0]), p[1])
            qf = (q[0], shield_y(q[0]), q[1])
            pb = (p[0], shield_y(p[0]) + SHIELD_THICK, p[1])
            qb = (q[0], shield_y(q[0]) + SHIELD_THICK, q[1])
            pts = [pb, qb, qf, pf] if flip else [pf, qf, qb, pb]
            poly(part, pts, [region_uv(STEEL, 0.1, 0.1), region_uv(STEEL, 0.9, 0.1), region_uv(STEEL, 0.9, 0.2), region_uv(STEEL, 0.1, 0.2)])
    back = SHIELD_THICK
    for zc in (0.14, -0.08):
        box(part, LEATHER, (-0.11, back, zc - 0.022), (0.11, back + 0.012, zc + 0.022))
        box(part, LEATHER, (-0.11, back, zc - 0.022), (-0.085, back + 0.075, zc + 0.022))
        box(part, LEATHER, (0.085, back, zc - 0.022), (0.11, back + 0.075, zc + 0.022))
        box(part, LEATHER, (-0.11, back + 0.063, zc - 0.022), (0.11, back + 0.075, zc + 0.022))
    for v in part.bm.verts:
        v.co.y -= back + 0.045
        v.co.z -= 0.03
    return part


def build_crossbow():
    part = Part("crossbow")
    stock = [(-0.32, 0.030, -0.035, 0.065), (-0.12, 0.028, -0.030, 0.045), (0.05, 0.024, -0.026, 0.030), (0.30, 0.022, -0.024, 0.026), (0.44, 0.024, -0.024, 0.030)]
    for i in range(len(stock) - 1):
        za, wa, ya0, ya1 = stock[i]
        zb, wb, yb0, yb1 = stock[i + 1]
        ra = [(-wa, ya0, za), (wa, ya0, za), (wa, ya1, za), (-wa, ya1, za)]
        rb = [(-wb, yb0, zb), (wb, yb0, zb), (wb, yb1, zb), (-wb, yb1, zb)]
        ta = (za + 0.32) / 0.76
        tb = (zb + 0.32) / 0.76
        for k in range(4):
            k1 = (k + 1) % 4
            part.face([ra[k], ra[k1], rb[k1], rb[k]], [region_uv(WOOD, k / 4.0, ta), region_uv(WOOD, (k + 1) / 4.0, ta), region_uv(WOOD, (k + 1) / 4.0, tb), region_uv(WOOD, k / 4.0, tb)])
        if i == 0:
            part.face(list(reversed(ra)), [region_uv(WOOD, 0, 0), region_uv(WOOD, 0.1, 0), region_uv(WOOD, 0.1, 0.1), region_uv(WOOD, 0, 0.1)])
        if i == len(stock) - 2:
            part.face(list(rb), [region_uv(WOOD, 0, 0), region_uv(WOOD, 0.1, 0), region_uv(WOOD, 0.1, 0.1), region_uv(WOOD, 0, 0.1)])
    segments = 10
    span = 0.34
    prod = []
    for k in range(segments + 1):
        x = -span + 2.0 * span * k / segments
        prod.append((x, -0.018, 0.42 - 0.085 * (x / span) ** 2))
    for k in range(segments):
        taper = 0.026 - 0.01 * abs(prod[k][0] + prod[k + 1][0]) * 0.5 / span
        beam(part, IRON, prod[k], prod[k + 1], taper, 0.012, (0.0, 0.0, 1.0))
    beam(part, LEATHER, (0.0, 0.0, 0.385), (0.0, 0.0, 0.445), 0.062, 0.07, (0.0, -1.0, 0.0))
    beam(part, IRON, (-0.045, -0.006, 0.44), (-0.045, -0.006, 0.56), 0.012, 0.012, (0.0, -1.0, 0.0))
    beam(part, IRON, (0.045, -0.006, 0.44), (0.045, -0.006, 0.56), 0.012, 0.012, (0.0, -1.0, 0.0))
    beam(part, IRON, (-0.051, -0.006, 0.56), (0.051, -0.006, 0.56), 0.012, 0.012, (0.0, -1.0, 0.0))
    nut = (0.0, -0.036, 0.24)
    beam(part, HEMP, prod[0], nut, 0.005, 0.005, (0.0, -1.0, 0.0))
    beam(part, HEMP, prod[-1], nut, 0.005, 0.005, (0.0, -1.0, 0.0))
    beam(part, IRON, (0.0, -0.034, 0.22), (0.0, -0.034, 0.26), 0.034, 0.016, (0.0, -1.0, 0.0))
    beam(part, WOOD, (0.0, -0.032, 0.25), (0.0, -0.032, 0.40), 0.009, 0.009, (0.0, -1.0, 0.0))
    beam(part, IRON, (0.0, -0.032, 0.40), (0.0, -0.032, 0.455), 0.015, 0.012, (0.0, -1.0, 0.0))
    beam(part, IRON, (0.0, 0.03, 0.2), (0.0, 0.1, -0.12), 0.012, 0.01, (0.0, 0.0, -1.0))
    return part


def rod(part, region, end_region, a, b, radius, wobble):
    a = np.array(a, dtype=np.float64)
    b = np.array(b, dtype=np.float64)
    axis = b - a
    axis /= np.linalg.norm(axis)
    ref = np.array((0.0, 0.0, 1.0)) if abs(axis[2]) < 0.9 else np.array((1.0, 0.0, 0.0))
    u = np.cross(axis, ref)
    u /= np.linalg.norm(u)
    v = np.cross(axis, u)
    sides = len(wobble)
    offsets = [(u * math.cos(2.0 * math.pi * k / sides) + v * math.sin(2.0 * math.pi * k / sides)) * radius * wobble[k] for k in range(sides)]
    ring_a = [tuple(a + o) for o in offsets]
    ring_b = [tuple(b + o) for o in offsets]
    for k in range(sides):
        k1 = (k + 1) % sides
        part.face([ring_a[k], ring_a[k1], ring_b[k1], ring_b[k]], [region_uv(region, k / sides, 0), region_uv(region, (k + 1) / sides, 0), region_uv(region, (k + 1) / sides, 1), region_uv(region, k / sides, 1)])
    if end_region is None:
        return
    circle = [region_uv(end_region, 0.5 + 0.5 * math.cos(2.0 * math.pi * k / sides), 0.5 + 0.5 * math.sin(2.0 * math.pi * k / sides)) for k in range(sides)]
    part.face(list(reversed(ring_a)), list(reversed(circle)))
    part.face(ring_b, circle)


def merge(target, other):
    mesh = bpy.data.meshes.new(other.name)
    other.bm.to_mesh(mesh)
    other.bm.free()
    target.bm.from_mesh(mesh)
    bpy.data.meshes.remove(mesh)


def build_ladle():
    part = Part("ladle")
    sides = 8
    cup = 12
    tube(part, WOOD, [(-0.61, 0.0165), (0.32, 0.0175)], sides, (0.0, 1.0))
    cap(part, WOOD, 0.32, 0.0175, sides, False)
    tube(part, LEATHER, [(-0.11, 0.0195), (0.11, 0.0195)], sides, (0.0, 1.0))
    cap(part, LEATHER, -0.11, 0.0195, sides, True)
    cap(part, LEATHER, 0.11, 0.0195, sides, False)
    tube(part, IRON, [(-0.67, 0.0225), (-0.57, 0.021)], sides, (0.0, 1.0))
    cap(part, IRON, -0.67, 0.0225, sides, True)
    cap(part, IRON, -0.57, 0.021, sides, False)
    rim = -0.75
    floor = -0.92
    r_rim = 0.1
    r_floor = 0.078
    lip = 0.012
    tube(part, IRON, [(floor, r_floor), (rim, r_rim)], cup, (0.0, 1.0))
    cap(part, IRON, floor, r_floor, cup, True)
    tube(part, IRON, [(rim, r_rim), (rim, r_rim - lip)], cup, (0.0, 0.1))
    tube(part, IRON, [(rim, r_rim - lip), (rim - 0.035, r_rim - lip - 0.004)], cup, (0.0, 0.3))
    cap(part, SLAG, rim - 0.035, r_rim - lip - 0.004, cup, False)
    for z in (floor + 0.035, rim - 0.03):
        r = r_floor + (r_rim - r_floor) * (z - floor) / (rim - floor) + 0.004
        tube(part, IRON, [(z - 0.012, r), (z + 0.012, r)], cup, (0.0, 1.0))
    for x in (-1.0, 1.0):
        edge = (x * (r_rim + 0.004), 0.0, rim + 0.005)
        beam(part, IRON, (0.0, 0.0, -0.66), edge, 0.018, 0.008, (0.0, 1.0, 0.0))
        beam(part, IRON, edge, (x * (r_rim + 0.004), 0.0, rim - 0.06), 0.018, 0.008, (1.0, 0.0, 0.0))
    return part


def build_maul():
    part = Part("maul")
    sides = 8
    tube(part, WOOD, [(-0.63, 0.0235), (0.18, 0.021)], sides, (0.0, 1.0))
    tube(part, LEATHER, [(-0.12, 0.0265), (0.10, 0.0265)], sides, (0.0, 1.0))
    cap(part, LEATHER, -0.12, 0.0265, sides, True)
    cap(part, LEATHER, 0.10, 0.0265, sides, False)
    tube(part, IRON, [(0.15, 0.0245), (0.20, 0.0235)], sides, (0.0, 1.0))
    cap(part, IRON, 0.15, 0.0245, sides, True)
    cap(part, IRON, 0.20, 0.0235, sides, False)
    head = Part("maul_head")
    zc = -0.7

    def at(x, y, z):
        return (x * MAUL_HEAD, y * MAUL_HEAD, zc + z * MAUL_HEAD)

    box(head, IRON, at(-0.15, -0.075, -0.08), at(0.09, 0.075, 0.08))
    box(head, STEEL, at(-0.17, -0.07, -0.075), at(-0.15, 0.07, 0.075))
    box(head, IRON, at(-0.045, -0.045, 0.08), at(0.045, 0.045, 0.12))
    base = [at(0.09, -0.06, -0.07), at(0.09, 0.06, -0.07), at(0.09, 0.06, 0.07), at(0.09, -0.06, 0.07)]
    tip = [at(0.24, -0.009, 0.03), at(0.24, 0.009, 0.03), at(0.24, 0.009, 0.048), at(0.24, -0.009, 0.048)]
    for k in range(4):
        k1 = (k + 1) % 4
        poly(head, [base[k], tip[k], tip[k1], base[k1]], [region_uv(IRON, k / 4.0, 0), region_uv(IRON, k / 4.0, 1), region_uv(IRON, (k + 1) / 4.0, 1), region_uv(IRON, (k + 1) / 4.0, 0)])
    poly(head, tip, [region_uv(IRON, 0, 0), region_uv(IRON, 0.1, 0), region_uv(IRON, 0.1, 0.1), region_uv(IRON, 0, 0.1)])
    bmesh.ops.remove_doubles(head.bm, verts=head.bm.verts, dist=1e-5)
    bmesh.ops.bevel(head.bm, geom=list(head.bm.edges), offset=0.008, segments=2, profile=0.5, affect="EDGES", clamp_overlap=True)
    merge(part, head)
    return part


def build_bucket():
    part = Part("bucket")
    sides = 14
    top = -0.21
    bottom = -0.47
    r_top = 0.13
    r_bot = 0.11
    wall = 0.013
    tube(part, WOOD, [(bottom, r_bot), (top, r_top)], sides, (0.0, 1.0))
    cap(part, WOOD, bottom, r_bot, sides, True)
    tube(part, WOOD, [(top, r_top), (top, r_top - wall)], sides, (0.0, 0.05))
    tube(part, WOOD, [(top, r_top - wall), (bottom + 0.025, r_bot - wall)], sides, (0.0, 1.0))
    cap(part, WOOD, bottom + 0.025, r_bot - wall, sides, False)
    for z in (bottom + 0.045, top - 0.045):
        r = r_bot + (r_top - r_bot) * (z - bottom) / (top - bottom) + 0.004
        tube(part, IRON, [(z - 0.013, r), (z + 0.013, r)], sides, (0.0, 1.0))
    arch = [(-math.cos(math.pi * k / 8.0) * (r_top + 0.01), 0.0, top + 0.03 + math.sin(math.pi * k / 8.0) * 0.18) for k in range(9)]
    for k in range(8):
        beam(part, IRON, arch[k], arch[k + 1], 0.009, 0.009, (0.0, 1.0, 0.0))
    for x in (-1.0, 1.0):
        box(part, IRON, (x * (r_top + 0.006) - 0.011, -0.016, top - 0.06), (x * (r_top + 0.006) + 0.011, 0.016, top + 0.035))
    return part


def build_firewood():
    part = Part("firewood")
    rng = np.random.default_rng(23)
    zc = -0.25
    logs = ((0.0, 0.0, 0.04), (0.072, 0.012, 0.034), (-0.07, 0.016, 0.036), (0.035, 0.066, 0.031), (-0.036, 0.068, 0.033), (0.004, -0.066, 0.035), (0.07, -0.056, 0.028))
    for y, dz, r in logs:
        half = 0.25 + 0.06 * rng.random()
        shift = 0.08 * (rng.random() - 0.5)
        tilt = 0.024 * (rng.random(4) - 0.5)
        wobble = [0.8 + 0.4 * rng.random() for _ in range(7)]
        rod(part, BARK, WOOD, (-half + shift, y + tilt[0], zc + dz + tilt[1]), (half + shift, y + tilt[2], zc + dz + tilt[3]), r, wobble)
    for x in (-0.15, 0.15):
        rod(part, HEMP, None, (x - 0.012, 0.0, zc), (x + 0.012, 0.0, zc), 0.112, [1.0] * 12)
        beam(part, HEMP, (x, 0.0, zc + 0.112), (x * 0.2, 0.0, -0.01), 0.008, 0.008, (0.0, 1.0, 0.0))
    return part


def noise(shape, scale, rng):
    h, w = shape
    gh = max(2, int(h / scale) + 2)
    gw = max(2, int(w / scale) + 2)
    grid = rng.random((gh, gw))
    ys = np.linspace(0, gh - 1.001, h)
    xs = np.linspace(0, gw - 1.001, w)
    y0 = ys.astype(int)
    x0 = xs.astype(int)
    fy = (ys - y0)[:, None]
    fx = (xs - x0)[None, :]
    fy = fy * fy * (3 - 2 * fy)
    fx = fx * fx * (3 - 2 * fx)
    a = grid[y0][:, x0]
    b = grid[y0][:, x0 + 1]
    c = grid[y0 + 1][:, x0]
    d = grid[y0 + 1][:, x0 + 1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(shape, base, rng, octaves=4):
    total = np.zeros(shape)
    amp = 0.5
    scale = base
    norm = 0.0
    for _ in range(octaves):
        total += noise(shape, scale, rng) * amp
        norm += amp
        amp *= 0.5
        scale = max(2.0, scale / 2.0)
    return total / norm


def scratches(shape, count, rng, length):
    h, w = shape
    img = np.zeros(shape)
    for _ in range(count):
        x = rng.random() * w
        y = rng.random() * h
        a = rng.random() * math.pi
        n = int(length * (0.3 + rng.random()))
        for s in range(n):
            xi = int(x + math.cos(a) * s) % w
            yi = int(y + math.sin(a) * s) % h
            img[yi, xi] = max(img[yi, xi], 0.6 + 0.4 * rng.random())
    return img


def paint(size, seed):
    rng = np.random.default_rng(seed)
    albedo = np.zeros((size, size, 3))
    glow = np.zeros((size, size, 3))
    metal = np.zeros((size, size))
    smooth = np.zeros((size, size))
    height = np.zeros((size, size))

    def rect(region):
        u0, v0, u1, v1 = region
        return slice(int(v0 * size), int(v1 * size)), slice(int(u0 * size), int(u1 * size))

    ys, xs = rect(STEEL)
    shape = (ys.stop - ys.start, xs.stop - xs.start)
    grime = fbm(shape, shape[0] / 4, rng)
    pits = fbm(shape, 6, rng)
    lines = scratches(shape, 260, rng, shape[0] * 0.12)
    pitted = np.clip((pits - 0.7) * 8.0, 0, 1)
    v = 0.38 + 0.08 * grime - 0.04 * pitted + 0.08 * lines
    tint = np.stack([v * 1.02, v * 1.0, v * 0.95], axis=2)
    rust = np.clip((fbm(shape, shape[0] / 6, rng) - 0.62) * 4.0, 0, 1)
    tint = tint * (1 - rust[..., None] * 0.6) + np.array([0.24, 0.13, 0.07]) * rust[..., None] * 0.6
    albedo[ys, xs] = tint
    metal[ys, xs] = 0.8 - 0.5 * rust
    smooth[ys, xs] = 0.34 + 0.08 * lines - 0.12 * grime - 0.15 * rust
    height[ys, xs] = 0.5 * grime - 0.5 * pitted - 0.4 * lines

    ys, xs = rect(IRON)
    shape = (ys.stop - ys.start, xs.stop - xs.start)
    grime = fbm(shape, shape[0] / 3, rng)
    rust = np.clip((fbm(shape, shape[0] / 5, rng) - 0.5) * 3.0, 0, 1)
    v = 0.19 + 0.06 * grime
    tint = np.stack([v, v * 0.97, v * 0.93], axis=2)
    tint = tint * (1 - rust[..., None] * 0.7) + np.array([0.22, 0.11, 0.06]) * rust[..., None] * 0.7
    albedo[ys, xs] = tint
    metal[ys, xs] = 0.7 - 0.5 * rust
    smooth[ys, xs] = 0.3 - 0.15 * rust
    height[ys, xs] = 0.6 * grime + 0.4 * rust

    ys, xs = rect(WOOD)
    shape = (ys.stop - ys.start, xs.stop - xs.start)
    across = np.linspace(0, 1, shape[1])[None, :]
    wave = fbm(shape, shape[0] / 2, rng)
    grain = 0.5 + 0.5 * np.sin((across * 34.0 + wave * 3.0) * math.pi * 2.0)
    fine = fbm(shape, 3, rng)
    v = 0.55 + 0.25 * grain + 0.2 * fine
    dirt = fbm(shape, shape[0] / 3, rng)
    base = np.array([0.30, 0.20, 0.12]) * (0.85 + 0.3 * dirt[..., None])
    albedo[ys, xs] = base * v[..., None]
    smooth[ys, xs] = 0.18 + 0.06 * grain
    height[ys, xs] = 0.4 * grain + 0.3 * fine

    ys, xs = rect(LEATHER)
    shape = (ys.stop - ys.start, xs.stop - xs.start)
    hide = fbm(shape, 5, rng)
    wear = fbm(shape, shape[0] / 3, rng)
    v = 0.85 + 0.25 * hide + 0.2 * wear
    albedo[ys, xs] = np.array([0.17, 0.11, 0.07])[None, None, :] * v[..., None]
    smooth[ys, xs] = 0.22 + 0.1 * wear
    height[ys, xs] = 0.5 * hide

    ys, xs = rect(HEMP)
    shape = (ys.stop - ys.start, xs.stop - xs.start)
    fiber = fbm(shape, 3, rng)
    albedo[ys, xs] = np.array([0.46, 0.41, 0.31])[None, None, :] * (0.8 + 0.3 * fiber[..., None])
    smooth[ys, xs] = 0.12

    ys, xs = rect(FACE)
    shape = (ys.stop - ys.start, xs.stop - xs.start)
    t = np.linspace(0, 1, shape[0])[:, None] * np.ones((1, shape[1]))
    s = np.ones((shape[0], 1)) * np.linspace(0, 1, shape[1])[None, :]
    x = (s - PAD / 0.5) / (1 - 4 * PAD) * 0.60 - 0.30
    z = (t - PAD / 0.5) / (1 - 4 * PAD) * 0.96 - 0.60
    chips = fbm(shape, shape[0] / 24, rng)
    stain = fbm(shape, shape[0] / 3, rng)
    outline_z = np.array([p[0] for p in reversed(SHIELD_OUTLINE)])
    outline_w = np.array([p[1] for p in reversed(SHIELD_OUTLINE)])
    margin = np.interp(z, outline_z, outline_w) - SHIELD_RIM - np.abs(x)
    worn = chips + 0.3 * np.clip(1.0 - margin / 0.06, 0, 1) + 0.12 * np.clip(-z - 0.2, 0, 1)
    paint_mask = (worn < 0.8).astype(np.float64)
    bone = np.array([0.66, 0.62, 0.53]) * (0.9 + 0.15 * stain[..., None])
    bone = bone * (1.0 - 0.35 * np.clip(-z - 0.1, 0, 1)[..., None])
    across = np.linspace(0, 1, shape[1])[None, :]
    wood = np.array([0.28, 0.19, 0.11]) * (0.75 + 0.3 * (0.5 + 0.5 * np.sin(across * 50.0 * math.pi + stain * 4.0)))[..., None]
    face = bone * paint_mask[..., None] + wood * (1 - paint_mask[..., None])
    cross_z = SHIELD_TOP - SHIELD_RIM - SHIELD_CROSS_BAR - 0.03
    vertical = (np.abs(x) < SHIELD_CROSS_ARM) & (z < SHIELD_TOP - SHIELD_RIM - 0.03) & (z > -0.5)
    horizontal = (np.abs(z - cross_z) < SHIELD_CROSS_ARM) & (np.abs(x) < 0.2)
    cross = (vertical | horizontal).astype(np.float64)
    cross = cross * paint_mask
    red = np.array([0.36, 0.05, 0.04]) * (0.85 + 0.25 * stain[..., None])
    face = face * (1 - cross[..., None]) + red * cross[..., None]
    albedo[ys, xs] = face
    smooth[ys, xs] = 0.2 * paint_mask + 0.15
    height[ys, xs] = 0.6 * paint_mask + 0.2 * stain

    ys, xs = rect(SLAG)
    shape = (ys.stop - ys.start, xs.stop - xs.start)
    crust = fbm(shape, shape[0] / 6, rng)
    cells = fbm(shape, shape[0] / 9, rng)
    crack = np.clip(1.0 - np.abs(cells - 0.5) * 16.0, 0, 1) * np.clip((0.62 - crust) * 6.0, 0, 1)
    base = np.array([0.085, 0.07, 0.062])[None, None, :] * (0.75 + 0.5 * crust[..., None])
    ember = np.array([0.34, 0.12, 0.04])[None, None, :]
    albedo[ys, xs] = base * (1 - crack[..., None]) + ember * crack[..., None]
    melt = crack + 0.35 * np.clip((0.6 - crust) * 3.0, 0, 1)
    rows = np.minimum(np.arange(shape[0]), np.arange(shape[0])[::-1])[:, None]
    cols = np.minimum(np.arange(shape[1]), np.arange(shape[1])[::-1])[None, :]
    inset = np.clip((np.minimum(rows, cols) - 12.0) / 12.0, 0, 1)
    glow[ys, xs] = np.array(EMBER)[None, None, :] * (np.clip(melt, 0, 1) * inset)[..., None]
    smooth[ys, xs] = 0.08
    height[ys, xs] = 0.5 * crust - 0.6 * crack

    ys, xs = rect(BARK)
    shape = (ys.stop - ys.start, xs.stop - xs.start)
    across = np.linspace(0, 1, shape[1])[None, :]
    wave = fbm(shape, shape[0] / 3, rng)
    fine = fbm(shape, 4, rng)
    fissure = np.clip(1.0 - np.abs(np.sin((across * 14.0 + wave * 2.0) * math.pi)) * 3.0, 0, 1)
    base = np.array([0.19, 0.15, 0.115])[None, None, :] * (0.7 + 0.45 * fine[..., None])
    albedo[ys, xs] = base * (1.0 - 0.6 * fissure[..., None])
    smooth[ys, xs] = 0.1
    height[ys, xs] = 0.3 * fine - 0.7 * fissure

    albedo = np.clip(albedo, 0.0, 1.0)
    return albedo, glow, np.clip(metal, 0, 1), np.clip(smooth, 0, 1), height


def normal_from_height(height, strength):
    gy, gx = np.gradient(height)
    n = np.stack([-gx * strength, -gy * strength, np.ones_like(height)], axis=2)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def save_png(pixels, path, colorspace):
    h, w = pixels.shape[0], pixels.shape[1]
    rgba = np.ones((h, w, 4), dtype=np.float32)
    rgba[:, :, :pixels.shape[2]] = pixels[:, :, :4]
    name = os.path.splitext(os.path.basename(path))[0]
    img = bpy.data.images.new(name, w, h, alpha=True, float_buffer=False)
    img.colorspace_settings.name = colorspace
    img.pixels.foreach_set(np.ascontiguousarray(rgba).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    img.filepath = path
    return img


def make_material(albedo_img, normal_img):
    mat = bpy.data.materials.new(MATERIAL)
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = albedo_img
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    ntex = nt.nodes.new("ShaderNodeTexImage")
    ntex.image = normal_img
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(ntex.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.7
    return mat


def to_object(part, mat):
    bmesh.ops.remove_doubles(part.bm, verts=part.bm.verts, dist=1e-5)
    bmesh.ops.dissolve_degenerate(part.bm, edges=part.bm.edges, dist=1e-6)
    for face in part.bm.faces:
        face.smooth = True
    for edge in part.bm.edges:
        edge.smooth = not (len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > SHARP)
    mesh = bpy.data.meshes.new(part.name)
    part.bm.to_mesh(mesh)
    part.bm.free()
    obj = bpy.data.objects.new(part.name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    mesh.materials.append(mat)
    return obj


def triangles(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def export(obj, path):
    for o in bpy.context.scene.objects:
        o.select_set(o is obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_triangles=True,
        use_tspace=False,
        path_mode="STRIP",
        embed_textures=False,
        use_metadata=False,
    )


def run(opts):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(opts["out"], exist_ok=True)
    size = opts["size"]
    albedo, glow, metal, smooth, height = paint(size, 7)
    normal = normal_from_height(height, 6.0)
    mask = np.zeros((size, size, 4))
    mask[:, :, 0] = metal
    mask[:, :, 1] = 1.0
    mask[:, :, 3] = smooth
    albedo_img = save_png(albedo, os.path.join(opts["out"], MATERIAL + "_albedo.png"), "sRGB")
    normal_img = save_png(normal, os.path.join(opts["out"], MATERIAL + "_normal.png"), "Non-Color")
    save_png(mask, os.path.join(opts["out"], MATERIAL + "_mask.png"), "Non-Color")
    save_png(glow, os.path.join(opts["out"], MATERIAL + "_emission.png"), "sRGB")
    mat = make_material(albedo_img, normal_img)
    report = {"out": opts["out"], "props": {}}
    for build in (build_spear, build_shield, build_crossbow, build_pitchfork, build_ladle, build_maul, build_bucket, build_firewood):
        part = build()
        obj = to_object(part, mat)
        path = os.path.join(opts["out"], obj.name + ".fbx")
        export(obj, path)
        co = np.array([v.co[:] for v in obj.data.vertices])
        report["props"][obj.name] = {"triangles": triangles(obj), "min": co.min(axis=0).round(3).tolist(), "max": co.max(axis=0).round(3).tolist()}
    if opts["blend"]:
        os.makedirs(os.path.dirname(os.path.abspath(opts["blend"])), exist_ok=True)
        for img in bpy.data.images:
            img.pack()
        bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(opts["blend"]), compress=True)
    print("PROPS " + json.dumps(report))
    if opts["report"]:
        with open(opts["report"], "w") as f:
            json.dump(report, f, indent=1)


def main():
    try:
        run(parse_args())
    except SystemExit as e:
        print(str(e))
        sys.stdout.flush()
        os._exit(2)
    except Exception:
        traceback.print_exc()
        sys.stdout.flush()
        sys.stderr.flush()
        os._exit(1)
    sys.stdout.flush()


main()
