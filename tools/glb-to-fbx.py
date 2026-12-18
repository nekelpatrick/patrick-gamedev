import json
import os
import sys
import traceback

import bmesh
import bpy
import numpy as np

USAGE = (
    "blender --background --python tools/glb-to-fbx.py -- "
    "<in.glb> <out.fbx> <triangles> <height_m> "
    "[--clip NAME] [--skeleton-only] [--fps 30] [--max-texture 2048] [--report out.json] "
    "[--cloth-to-hips] [--pale-knee V] [--dark-cloth] [--dull-gold] [--clear-cloth-crosses] "
    "[--short-cape H] [--smooth-red R] [--steel-lift F] [--leather-pale V] [--fur-value F] [--cut-bridges] "
    "[--worn-red V] [--cross-patch] [--cross-drop D] [--front-cross F] [--redden-cross]"
)

VALUES = {
    "--pale-knee": ("pale_knee", float),
    "--clip": ("clip", str),
    "--fps": ("fps", int),
    "--max-texture": ("max_texture", int),
    "--report": ("report", str),
    "--short-cape": ("short_cape", float),
    "--smooth-red": ("smooth_red", int),
    "--steel-lift": ("steel_lift", float),
    "--leather-pale": ("leather_pale", float),
    "--fur-value": ("fur_value", float),
    "--worn-red": ("worn_red", float),
    "--cross-drop": ("cross_drop", float),
    "--front-cross": ("front_cross", float),
}

FLAGS = {
    "--skeleton-only": "skeleton_only",
    "--cloth-to-hips": "cloth_to_hips",
    "--dark-cloth": "dark_cloth",
    "--dull-gold": "dull_gold",
    "--clear-cloth-crosses": "clear_crosses",
    "--cut-bridges": "cut_bridges",
    "--cross-patch": "cross_patch",
    "--redden-cross": "redden_cross",
}


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    positional = []
    opts = {"clip": "", "skeleton_only": False, "fps": 30, "max_texture": 2048, "report": "",
            "cloth_to_hips": False, "pale_knee": 0.0, "dark_cloth": False, "dull_gold": False, "clear_crosses": False,
            "short_cape": 0.0, "smooth_red": 0, "steel_lift": 1.0, "leather_pale": 0.0, "fur_value": 1.0,
            "cut_bridges": False, "worn_red": 0.0, "cross_patch": False, "cross_drop": 0.0, "front_cross": 1.0, "redden_cross": False}
    i = 0
    while i < len(argv):
        a = argv[i]
        if a in FLAGS:
            opts[FLAGS[a]] = True
            i += 1
        elif a in VALUES:
            key, kind = VALUES[a]
            opts[key] = kind(argv[i + 1])
            i += 2
        else:
            positional.append(a)
            i += 1
    if len(positional) != 4:
        raise SystemExit("usage: " + USAGE)
    opts["src"] = os.path.abspath(positional[0])
    opts["dst"] = os.path.abspath(positional[1])
    opts["triangles"] = int(positional[2])
    opts["height"] = float(positional[3])
    return opts


def override(obj):
    return bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj], selected_editable_objects=[obj])


def select_only(objs):
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    if objs:
        bpy.context.view_layer.objects.active = objs[0]


def action_fcurves(action):
    curves = []
    for layer in getattr(action, "layers", []):
        for strip in layer.strips:
            for bag in getattr(strip, "channelbags", []):
                curves.extend(bag.fcurves)
    if not curves and hasattr(action, "fcurves"):
        curves.extend(action.fcurves)
    return curves


def triangle_count(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def world_vertices(obj):
    count = len(obj.data.vertices)
    co = np.empty(count * 3, dtype=np.float64)
    obj.data.vertices.foreach_get("co", co)
    co = co.reshape(count, 3)
    m = np.array(obj.matrix_world)
    return co @ m[:3, :3].T + m[:3, 3]


def head_mask(obj):
    groups = [g.index for g in obj.vertex_groups if g.name.lower().endswith(("head", "headtop_end", "head_end"))]
    if not groups:
        return None
    mask = np.zeros(len(obj.data.vertices), dtype=bool)
    wanted = set(groups)
    for v in obj.data.vertices:
        for g in v.groups:
            if g.group in wanted and g.weight >= 0.5:
                mask[v.index] = True
                break
    return mask


def measure(meshes):
    bottom = None
    top_all = None
    top_head = None
    for obj in meshes:
        co = world_vertices(obj)
        if len(co) == 0:
            continue
        z = co[:, 2]
        bottom = z.min() if bottom is None else min(bottom, z.min())
        top_all = z.max() if top_all is None else max(top_all, z.max())
        mask = head_mask(obj)
        if mask is not None and mask.any():
            hz = z[mask].max()
            top_head = hz if top_head is None else max(top_head, hz)
    if bottom is None:
        return None
    top = top_head if top_head is not None else top_all
    return {"bottom": float(bottom), "top": float(top), "top_all": float(top_all), "head_measured": top_head is not None}


def flatten_hierarchy(arm, meshes):
    keep = set(meshes)
    if arm is not None:
        keep.add(arm)
    for obj in list(keep):
        if obj.parent is not None:
            mw = obj.matrix_world.copy()
            obj.parent = None
            obj.matrix_world = mw
    for obj in list(bpy.context.scene.objects):
        if obj not in keep:
            bpy.data.objects.remove(obj, do_unlink=True)


def apply_transforms(objs, location):
    for obj in objs:
        select_only([obj])
        with override(obj):
            bpy.ops.object.transform_apply(location=location, rotation=True, scale=True)


def scale_location_curves(factor):
    for action in bpy.data.actions:
        for fc in action_fcurves(action):
            if fc.data_path.endswith(".location"):
                for k in fc.keyframe_points:
                    k.co[1] *= factor
                    k.handle_left[1] *= factor
                    k.handle_right[1] *= factor
                fc.update()


def hips_xy(arm):
    if arm is None:
        return None
    for b in arm.data.bones:
        if b.name.lower().endswith("hips"):
            p = arm.matrix_world @ b.head_local
            return p.x, p.y
    for b in arm.data.bones:
        if b.parent is None:
            p = arm.matrix_world @ b.head_local
            return p.x, p.y
    return None


LEG_PARTS = ("UpLeg", "Leg", "Foot", "ToeBase", "Toe_End")
SIDES = ("Left", "Right")


def short_name(name):
    return name.split(":")[-1]


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def segment_distance(points, a, b):
    ab = b - a
    length = float(ab @ ab)
    if length < 1e-12:
        return np.linalg.norm(points - a, axis=1)
    t = np.clip(((points - a) @ ab) / length, 0.0, 1.0)
    return np.linalg.norm(points - (a + t[:, None] * ab), axis=1)


def relax(obj, values, rounds):
    count = len(obj.data.edges)
    if count == 0 or rounds <= 0:
        return values
    pairs = np.empty(count * 2, dtype=np.int64)
    obj.data.edges.foreach_get("vertices", pairs)
    pairs = pairs.reshape(count, 2)
    a, b = pairs[:, 0], pairs[:, 1]
    degree = np.bincount(np.concatenate([a, b]), minlength=len(values)).astype(np.float64)
    current = values.astype(np.float64)
    for _ in range(rounds):
        total = np.bincount(a, weights=current[b], minlength=len(values)) + np.bincount(b, weights=current[a], minlength=len(values))
        mean = np.where(degree > 0, total / np.maximum(degree, 1.0), current)
        current = 0.5 * current + 0.5 * mean
    return current


def cloth_to_hips(arm, meshes, height, size):
    if arm is None:
        return {"cloth_vertices": 0}
    bones = {short_name(b.name): b for b in arm.data.bones}
    need = ["Hips"] + [s + p for s in SIDES for p in ("UpLeg", "Leg", "Foot")]
    if any(n not in bones for n in need):
        return {"cloth_vertices": 0, "missing": [n for n in need if n not in bones]}
    mw = arm.matrix_world

    def head(n):
        return np.array(mw @ bones[n].head_local, dtype=np.float64)

    segments = []
    for side in SIDES:
        chain = [side + "UpLeg", side + "Leg", side + "Foot", side + "ToeBase", side + "Toe_End"]
        chain = [n for n in chain if n in bones]
        for k in range(len(chain) - 1):
            segments.append((head(chain[k]), head(chain[k + 1])))
    feet = []
    for side in SIDES:
        chain = [n for n in (side + "Foot", side + "ToeBase", side + "Toe_End") if n in bones]
        feet.append((head(chain[0]), head(chain[-1])))
    hip_z = head("Hips")[2]
    foot_z = min(head("LeftFoot")[2], head("RightFoot")[2])
    span = max(1e-4, hip_z - foot_z)
    scale = height / 1.8
    r_in = 0.075 * scale
    r_out = 0.14 * scale
    moved = 0
    grounded = 0
    plated = 0
    for obj in meshes:
        short = {g.index: short_name(g.name) for g in obj.vertex_groups}
        leg_groups = {}
        for index, name in short.items():
            for side in SIDES:
                if name.startswith(side) and name[len(side):] in LEG_PARTS:
                    leg_groups[index] = side
        if not leg_groups:
            continue
        hips_name = bones["Hips"].name
        hips_group = obj.vertex_groups.get(hips_name) or obj.vertex_groups.new(name=hips_name)
        thigh = {}
        for side in SIDES:
            name = bones[side + "UpLeg"].name
            thigh[side] = obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)
        co = world_vertices(obj)
        dist = np.full(len(co), np.inf)
        for a, b in segments:
            dist = np.minimum(dist, segment_distance(co, a, b))
        cloth = smooth(r_in, r_out, dist)
        metal = metal_vertices(obj, size)
        if metal is not None:
            plated += int(np.count_nonzero((cloth > 0.5) & (metal > 0.5)))
            cloth = cloth * (1.0 - smooth(0.35, 0.65, metal))
        cloth = relax(obj, cloth, 8)
        near = np.full(len(co), np.inf)
        for a, b in feet:
            near = np.minimum(near, segment_distance(co, a, b))
        floor = 1.0 - (1.0 - smooth(foot_z, foot_z + 0.12 * scale, co[:, 2])) * (1.0 - smooth(0.1 * scale, 0.16 * scale, near))
        grounded += int(np.count_nonzero((cloth > 0.5) & (floor < 0.5)))
        cloth = cloth * floor
        drop = np.clip((hip_z - co[:, 2]) / span, 0.0, 1.0)
        keep = 0.2 + 0.3 * np.clip((drop - 0.4) / 0.6, 0.0, 1.0)
        for v in obj.data.vertices:
            c = float(cloth[v.index])
            if c <= 0.001:
                continue
            totals = {"Left": 0.0, "Right": 0.0}
            entries = []
            for g in v.groups:
                side = leg_groups.get(g.group)
                if side is not None and g.weight > 0.0:
                    totals[side] += g.weight
                    entries.append((g.group, g.weight))
            total = totals["Left"] + totals["Right"]
            if total <= 1e-4:
                continue
            k = float(keep[v.index])
            for group, weight in entries:
                obj.vertex_groups[group].add([v.index], weight * (1.0 - c), "REPLACE")
            for side in SIDES:
                if totals[side] > 0.0:
                    thigh[side].add([v.index], totals[side] * c * k, "ADD")
            hips_group.add([v.index], total * c * (1.0 - k), "ADD")
            moved += 1
    return {"cloth_vertices": moved, "grounded": grounded, "plated": plated, "r_in": r_in, "r_out": r_out}


def cut_bridges(meshes, height):
    reach_limit = 0.2 * height / 1.8
    removed = 0
    for obj in meshes:
        groups = {g.index: short_name(g.name) for g in obj.vertex_groups}
        if not groups:
            continue
        reach = set()
        body = set()
        for index, name in groups.items():
            for side in SIDES:
                if name in (side + "Hand", side + "ForeArm"):
                    reach.add(index)
                if name.startswith(side) and name[len(side):] in LEG_PARTS:
                    body.add(index)
            if name == "Hips":
                body.add(index)
        owner = np.full(len(obj.data.vertices), -1, dtype=np.int64)
        for v in obj.data.vertices:
            best = 0.0
            for g in v.groups:
                if g.weight > best:
                    best = g.weight
                    owner[v.index] = g.group
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        kill = []
        for f in bm.faces:
            owners = [int(owner[v.index]) for v in f.verts]
            if not (any(o in reach for o in owners) and any(o in body for o in owners)):
                continue
            if max(e.calc_length() for e in f.edges) > reach_limit:
                kill.append(f)
        removed += len(kill)
        bmesh.ops.delete(bm, geom=kill, context="FACES")
        loose = [v for v in bm.verts if not v.link_faces]
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
        bm.to_mesh(obj.data)
        bm.free()
        obj.data.update()
    return {"bridge_faces": removed}


def base_pixels(obj, size):
    for slot in obj.material_slots:
        bsdf = find_principled(slot.material) if slot.material is not None else None
        if bsdf is None:
            continue
        img, _ = trace_image(bsdf.inputs.get("Base Color"))
        if img is not None:
            return read_pixels(img, size)
    return None


def vertex_colors(obj, px):
    me = obj.data
    h, w = px.shape[0], px.shape[1]
    loops = len(me.loops)
    uv = np.empty(loops * 2, dtype=np.float64)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(loops, 2)
    index = np.empty(loops, dtype=np.int64)
    me.loops.foreach_get("vertex_index", index)
    x = np.clip((uv[:, 0] * w).astype(np.int64), 0, w - 1)
    y = np.clip((uv[:, 1] * h).astype(np.int64), 0, h - 1)
    rgb = px[y, x, :3].astype(np.float64)
    total = np.zeros((len(me.vertices), 3))
    np.add.at(total, index, rgb)
    count = np.bincount(index, minlength=len(me.vertices)).astype(np.float64)
    return total / np.maximum(count, 1.0)[:, None]


def metal_vertices(obj, size):
    for slot in obj.material_slots:
        bsdf = find_principled(slot.material) if slot.material is not None else None
        if bsdf is None:
            continue
        img, channel = trace_image(bsdf.inputs.get("Metallic"))
        if img is None:
            continue
        px = read_pixels(img, size)
        if px is None:
            continue
        value = channel_of(px, channel, 2)
        return vertex_colors(obj, np.repeat(value[:, :, None], 3, axis=2))[:, 0]
    return None


def short_cape(arm, meshes, height, fraction, size):
    bones = {short_name(b.name): b for b in arm.data.bones} if arm is not None else {}
    if "Spine1" not in bones:
        return {"cape_faces": 0, "missing": "Spine1"}
    scale = height / 1.8
    back = float((arm.matrix_world @ bones["Spine1"].head_local).y) + 0.02 * scale
    base = fraction * height
    half = 0.45 * scale
    removed = 0
    for obj in meshes:
        px = base_pixels(obj, size)
        if px is None:
            continue
        rgb = vertex_colors(obj, px)
        co = world_vertices(obj)
        r, g, b = rgb[:, 0], rgb[:, 1], rgb[:, 2]
        cape = (r > g * 1.5) & (r > b * 1.4) & (r > 0.08) & (co[:, 1] > back)
        cut = base + 0.12 * scale * np.minimum(1.0, np.abs(co[:, 0]) / half) ** 2
        below = co[:, 2] < cut
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bm.verts.ensure_lookup_table()
        kill = [f for f in bm.faces if all(cape[v.index] and below[v.index] for v in f.verts)]
        removed += len(kill)
        bmesh.ops.delete(bm, geom=kill, context="FACES")
        loose = [v for v in bm.verts if not v.link_faces]
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
        bm.to_mesh(obj.data)
        bm.free()
        obj.data.update()
    return {"cape_faces": removed, "cut": base}


def vertex_normals(obj):
    me = obj.data
    count = len(me.vertices)
    nrm = np.empty(count * 3, dtype=np.float64)
    if hasattr(me, "vertex_normals"):
        me.vertex_normals.foreach_get("vector", nrm)
    else:
        me.vertices.foreach_get("normal", nrm)
    nrm = nrm.reshape(count, 3) @ np.array(obj.matrix_world)[:3, :3].T
    return nrm / np.maximum(np.linalg.norm(nrm, axis=1), 1e-6)[:, None]


def loop_triangles(obj):
    me = obj.data
    if hasattr(me, "calc_loop_triangles"):
        me.calc_loop_triangles()
    count = len(me.loop_triangles)
    verts = np.empty(count * 3, dtype=np.int64)
    loops = np.empty(count * 3, dtype=np.int64)
    me.loop_triangles.foreach_get("vertices", verts)
    me.loop_triangles.foreach_get("loops", loops)
    uv = np.empty(len(me.loops) * 2, dtype=np.float64)
    me.uv_layers.active.data.foreach_get("uv", uv)
    return verts.reshape(count, 3), uv.reshape(-1, 2)[loops.reshape(count, 3)]


def splat(obj, values, h, w):
    verts, uvs = loop_triangles(obj)
    out = np.zeros((h, w, values.shape[1]), dtype=np.float32)
    hit = np.zeros((h, w), dtype=bool)
    pts = uvs * np.array([w, h])
    for t in range(len(verts)):
        a, b, c = pts[t]
        x0 = max(int(np.floor(min(a[0], b[0], c[0]))), 0)
        y0 = max(int(np.floor(min(a[1], b[1], c[1]))), 0)
        x1 = min(int(np.ceil(max(a[0], b[0], c[0]))), w - 1)
        y1 = min(int(np.ceil(max(a[1], b[1], c[1]))), h - 1)
        d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if x1 < x0 or y1 < y0 or abs(d) < 1e-9:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        l1 = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / d
        l2 = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / d
        l3 = 1.0 - l1 - l2
        inside = (l1 >= -0.01) & (l2 >= -0.01) & (l3 >= -0.01)
        if not inside.any():
            continue
        block = l1[:, :, None] * values[verts[t, 0]] + l2[:, :, None] * values[verts[t, 1]] + l3[:, :, None] * values[verts[t, 2]]
        out[y0:y1 + 1, x0:x1 + 1][inside] = block[inside]
        hit[y0:y1 + 1, x0:x1 + 1] |= inside
    return out, hit


def dilate(data, hit, rounds):
    filled = hit.astype(np.float64)
    data = data.astype(np.float64)
    for _ in range(rounds):
        near = box_blur(filled, 1)
        grow = (filled < 0.5) & (near > 1e-6)
        if not grow.any():
            break
        for ch in range(data.shape[2]):
            spread = box_blur(data[:, :, ch] * filled, 1) / np.maximum(near, 1e-6)
            data[:, :, ch] = np.where(grow, spread, data[:, :, ch])
        filled = np.where(grow, 1.0, filled)
    return data, filled


def bone_heads(arm):
    if arm is None:
        return {}
    return {short_name(b.name).lower(): np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones}


def cross_patch(P, N, neck, s, drop, front):
    u = np.abs(P[:, :, 0] - neck[0])
    weight = np.zeros(P.shape[:2])
    depth = np.zeros(P.shape[:2])
    for side, lift, k in ((-1.0, -drop, front), (1.0, 0.02, 1.0)):
        v = P[:, :, 2] - (neck[2] - (0.18 - lift) * s)
        facing = smooth(0.1, 0.3, side * N[:, :, 1]) * (side * (P[:, :, 1] - neck[1]) > 0.0)
        upright = np.minimum(0.019 * s * k - u, 0.0915 * s * k - np.abs(v))
        beam = np.minimum(0.019 * s * k - np.abs(v - 0.035 * s * k), 0.0665 * s * k - u)
        inner = np.maximum(upright, beam)
        part = smooth(-0.002 * s, 0.002 * s, inner) * facing
        depth = np.where(part > weight, inner / k, depth)
        weight = np.maximum(weight, part)
    edge = smooth(0.007 * s, 0.004 * s, depth)
    red = np.array([0.56, 0.11, 0.08])[None, None, :] * (1.0 - 0.45 * edge)[:, :, None]
    return red, weight, np.full(P.shape[:2], 0.35)


def chest_region(P, N, neck, hips, s):
    u = np.abs(P[:, :, 0] - neck[0])
    z = P[:, :, 2]
    return (smooth(0.17 * s, 0.15 * s, u) * smooth(hips[2] + 0.04 * s, hips[2] + 0.07 * s, z)
            * smooth(neck[2] - 0.02 * s, neck[2] - 0.05 * s, z) * smooth(0.05, 0.2, np.abs(N[:, :, 1])))


def paint_marks(arm, meshes, height, size, opts):
    bones = bone_heads(arm)
    if "neck" not in bones:
        return {"missing": "neck"}, None, None
    s = height / 1.8
    neck = bones["neck"]
    hips = bones["hips"] if "hips" in bones else neck - np.array([0.0, 0.0, 0.4 * s])
    stats = {}
    layer = None
    chest = None
    for obj in meshes:
        px = base_pixels(obj, size)
        if px is None:
            continue
        h, w = px.shape[0], px.shape[1]
        data, hit = splat(obj, np.concatenate([world_vertices(obj), vertex_normals(obj)], axis=1), h, w)
        data, covered = dilate(data, hit, 4)
        P = data[:, :, 0:3]
        N = data[:, :, 3:6]
        if opts["cross_patch"]:
            rgb, weight, detail = cross_patch(P, N, neck, s, opts["cross_drop"], opts["front_cross"])
            weight = weight * covered
            if layer is not None and layer["weight"].shape == weight.shape:
                take = weight > layer["weight"]
                layer["rgb"][take] = rgb[take]
                layer["weight"] = np.maximum(layer["weight"], weight)
            else:
                layer = {"rgb": rgb, "weight": weight, "detail": detail}
            stats["cross_patch_pixels"] = int((layer["weight"] > 0.5).sum())
        if opts["redden_cross"]:
            region = chest_region(P, N, neck, hips, s) * covered
            chest = region if chest is None or chest.shape != region.shape else np.maximum(chest, region)
    return stats, layer, chest


def box_blur(a, r):
    pad = np.pad(a, ((r + 1, r), (r + 1, r)), mode="edge")
    c = pad.cumsum(0).cumsum(1)
    k = 2 * r + 1
    s = c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]
    return s / float(k * k)


def grade_albedo(px, metal, opts):
    rgb = px[:, :, :3].astype(np.float64)
    mx = rgb.max(axis=2)
    mn = rgb.min(axis=2)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0.0)
    cloth = smooth(0.30, 0.18, sat)
    nonmetal = smooth(0.45, 0.25, metal) if metal is not None else np.ones_like(mx)
    stats = {}
    if opts["dull_gold"]:
        r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
        hue = ((r >= g * 0.95) & (g > b * 1.2) & (g > r * 0.5)).astype(np.float64)
        weight = hue * smooth(0.28, 0.42, sat) * smooth(0.28, 0.40, mx)
        grey = (0.30 * r + 0.59 * g + 0.11 * b)[:, :, None]
        dull = (grey + (rgb - grey) * 0.25) * 0.78
        rgb = rgb + (dull - rgb) * weight[:, :, None]
        stats["gold_pixels"] = int((weight > 0.5).sum())
    if opts["clear_crosses"]:
        h, w = mx.shape
        radius = max(4, w // 80)
        pale = smooth(0.48, 0.58, mx) * cloth
        frac = box_blur(pale, radius * 2)
        r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
        red = ((r > g * 1.4) & (r > b * 1.4) & (r > 0.15)).astype(np.float64) * smooth(0.3, 0.45, sat)
        cross = red * smooth(0.10, 0.22, frac)
        cross = np.clip(box_blur(cross, 4) * 2.5, 0.0, 1.0)
        fill = np.empty_like(rgb)
        weight = np.maximum(box_blur(pale, radius * 2), 1e-3)
        for ch in range(3):
            fill[:, :, ch] = box_blur(rgb[:, :, ch] * pale, radius * 2) / weight
        taken = np.zeros_like(mx, dtype=bool)
        step = radius * 3
        for dy, dx in ((0, step), (0, -step), (step, 0), (-step, 0), (step, step), (-step, -step)):
            src = np.roll(rgb, (dy, dx), axis=(0, 1))
            ok = (np.roll(cross, (dy, dx), axis=(0, 1)) < 0.05) & (np.roll(pale, (dy, dx), axis=(0, 1)) > 0.5) & ~taken
            fill[ok] = src[ok]
            taken |= ok
        rgb = rgb + (fill - rgb) * cross[:, :, None]
        stats["cross_pixels"] = int((cross > 0.5).sum())
        mx = rgb.max(axis=2)
        mn = rgb.min(axis=2)
        sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0.0)
        cloth = smooth(0.30, 0.18, sat)
    if opts["smooth_red"] > 0:
        r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
        red = ((r > g * 1.5) & (r > b * 1.4) & (r > 0.06)).astype(np.float64) * nonmetal
        radius = opts["smooth_red"]
        weight = np.maximum(box_blur(box_blur(red, radius), radius), 1e-3)
        soft = np.empty_like(rgb)
        for ch in range(3):
            soft[:, :, ch] = box_blur(box_blur(rgb[:, :, ch] * red, radius), radius) / weight
        keep = 0.35
        rgb = rgb + (soft * (1.0 - keep) + rgb * keep - rgb) * red[:, :, None]
        stats["red_pixels"] = int((red > 0.5).sum())
    marked = np.zeros_like(mx)
    chest = opts.get("chest")
    if chest is not None and chest.shape == mx.shape:
        h, w = mx.shape
        r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
        pale = smooth(0.48, 0.58, mx) * cloth
        frac = box_blur(pale, max(4, w // 80) * 2)
        hue = ((r > g * 1.4) & (r > b * 1.4)).astype(np.float64)
        marked = np.clip(box_blur(chest * hue * smooth(0.42, 0.34, mx) * smooth(0.08, 0.18, frac), 1) * 1.3, 0.0, 1.0)
        detail = np.clip(mx / np.maximum(box_blur(mx, max(4, w // 128)), 1e-3), 0.8, 1.2)
        red = np.array([0.48, 0.085, 0.065]) * detail[:, :, None]
        rgb = rgb + (red - rgb) * marked[:, :, None]
        stats["reddened_pixels"] = int((marked > 0.5).sum())
    if opts["worn_red"] > 0.0:
        r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
        red = ((r > g * 1.5) & (r > b * 1.4) & (r > 0.06)).astype(np.float64) * nonmetal * (1.0 - marked)
        h, w = mx.shape
        level = np.maximum(box_blur(mx, max(4, w // 64)), 1e-3)
        fold = np.clip(mx / level, 0.6, 1.4)
        cell = max(8, w // 40)
        coarse = np.random.default_rng(11).random((h // cell + 1, w // cell + 1))
        blot = box_blur(np.kron(coarse, np.ones((cell, cell)))[:h, :w], cell // 2)
        worn = rgb * (opts["worn_red"] * fold * (0.75 + 0.5 * blot))[:, :, None]
        dirt = np.array([0.11, 0.08, 0.06]) * fold[:, :, None]
        worn = worn + (dirt - worn) * (smooth(0.5, 0.8, blot) * 0.65)[:, :, None]
        rgb = rgb + (worn - rgb) * red[:, :, None]
        stats["worn_red_pixels"] = int((red > 0.5).sum())
    if opts["steel_lift"] != 1.0 and metal is not None:
        steel = smooth(0.35, 0.65, metal)
        rgb = rgb * (1.0 + (opts["steel_lift"] - 1.0) * steel)[:, :, None]
        stats["steel_pixels"] = int((steel > 0.5).sum())
    leather = np.zeros_like(mx)
    if opts["leather_pale"] > 0.0:
        h, w = mx.shape
        level = box_blur(mx, max(4, w // 96))
        leather = smooth(opts["leather_pale"], opts["leather_pale"] + 0.08, level) * cloth * nonmetal
        edge = np.clip(box_blur(leather, max(4, w // 96)) * 2.5, 0.0, 1.0) * smooth(0.36, 0.46, mx) * cloth * nonmetal
        leather = np.maximum(leather, edge)
        detail = np.clip(mx / np.maximum(level, 1e-3), 0.6, 1.4)[:, :, None]
        hide = np.array([0.16, 0.115, 0.085]) * detail
        rgb = rgb + (hide - rgb) * leather[:, :, None]
        stats["leather_pixels"] = int((leather > 0.5).sum())
    if opts["fur_value"] != 1.0:
        fur = cloth * nonmetal * (1.0 - leather)
        rgb = rgb * (1.0 - (1.0 - opts["fur_value"]) * fur)[:, :, None]
        blue = rgb[:, :, 2]
        rgb[:, :, 2] = blue + (np.minimum(blue, rgb[:, :, 1] * 0.92) - blue) * fur
        stats["fur_pixels"] = int((fur > 0.5).sum())
    if opts["dark_cloth"]:
        weight = cloth * nonmetal * smooth(0.40, 0.52, mx)
        detail = np.clip(mx / 0.62, 0.6, 1.3)[:, :, None]
        wool = np.array([0.17, 0.145, 0.13]) * detail
        rgb = rgb + (wool - rgb) * weight[:, :, None]
        stats["dark_cloth_pixels"] = int((weight > 0.5).sum())
    elif opts["pale_knee"] > 0.0:
        knee = opts["pale_knee"]
        weight = cloth * nonmetal * smooth(knee, knee + 0.08, mx)
        target = knee + (mx - knee) * 0.35
        factor = np.where(mx > 1e-6, target / np.maximum(mx, 1e-6), 1.0)
        graded = rgb * factor[:, :, None] * np.array([1.0, 0.95, 0.87])
        rgb = rgb + (graded - rgb) * weight[:, :, None]
        stats["pale_pixels"] = int((weight > 0.5).sum())
    paint = opts.get("paint")
    if paint is not None and paint["weight"].shape == mx.shape:
        h, w = mx.shape
        value = rgb.max(axis=2)
        detail = np.clip(value / np.maximum(box_blur(value, max(4, w // 128)), 1e-3), 0.7, 1.3)
        target = paint["rgb"] * (1.0 + (detail - 1.0) * paint["detail"])[:, :, None]
        rgb = rgb + (target - rgb) * paint["weight"][:, :, None]
        stats["painted_pixels"] = int((paint["weight"] > 0.5).sum())
    out = px.copy()
    out[:, :, :3] = np.clip(rgb, 0.0, 1.0).astype(np.float32)
    return out, stats


def wants_grade(opts):
    return (opts["dull_gold"] or opts["clear_crosses"] or opts["dark_cloth"] or opts["pale_knee"] > 0.0
            or opts["smooth_red"] > 0 or opts["steel_lift"] != 1.0 or opts["leather_pale"] > 0.0 or opts["fur_value"] != 1.0
            or opts["worn_red"] > 0.0 or opts.get("paint") is not None or opts.get("chest") is not None)


def decimate(meshes, target):
    before = sum(triangle_count(o) for o in meshes)
    if target <= 0 or before <= target * 1.05:
        return before, before
    ratio = float(target) / float(before)
    for obj in meshes:
        if obj.data.shape_keys is not None:
            print("GLB2FBX warning: " + obj.name + " has shape keys, left undecimated")
            continue
        select_only([obj])
        mod = obj.modifiers.new("GlbToFbxDecimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = ratio
        mod.use_collapse_triangulate = True
        with override(obj):
            bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
            bpy.ops.object.modifier_apply(modifier=mod.name)
    after = sum(triangle_count(o) for o in meshes)
    return before, after


def trace_image(socket, depth=0):
    if socket is None or not socket.is_linked or depth > 8:
        return None, None
    link = socket.links[0]
    node = link.from_node
    if node.type == "TEX_IMAGE":
        return node.image, None
    if node.type in ("SEPARATE_COLOR", "SEPRGB", "SEPARATE_RGB"):
        img, _ = trace_image(node.inputs[0], depth + 1)
        return img, link.from_socket.name
    for inp in node.inputs:
        img, channel = trace_image(inp, depth + 1)
        if img is not None:
            return img, channel
    return None, None


def find_principled(mat):
    if mat is None or mat.node_tree is None:
        return None
    for node in mat.node_tree.nodes:
        if node.type == "BSDF_PRINCIPLED":
            return node
    return None


def find_occlusion(mat):
    for node in mat.node_tree.nodes:
        if node.type == "GROUP":
            sock = node.inputs.get("Occlusion")
            if sock is not None and sock.is_linked:
                return trace_image(sock)
    return None, None


def read_pixels(img, max_size):
    w, h = img.size
    if w == 0 or h == 0:
        return None
    if max(w, h) > max_size:
        f = float(max_size) / float(max(w, h))
        img.scale(max(1, int(w * f)), max(1, int(h * f)))
        w, h = img.size
    px = np.empty(w * h * img.channels, dtype=np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, img.channels)
    if img.channels < 4:
        pad = np.ones((h, w, 4), dtype=np.float32)
        pad[:, :, :img.channels] = px
        if img.channels == 1:
            pad[:, :, 1] = px[:, :, 0]
            pad[:, :, 2] = px[:, :, 0]
        px = pad
    return px


def write_png(pixels, path, colorspace):
    h, w = pixels.shape[0], pixels.shape[1]
    name = os.path.splitext(os.path.basename(path))[0]
    img = bpy.data.images.new(name, w, h, alpha=True, float_buffer=False)
    img.colorspace_settings.name = colorspace
    img.pixels.foreach_set(np.ascontiguousarray(pixels, dtype=np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    img.filepath = path
    return img


CHANNELS = {"Red": 0, "R": 0, "Green": 1, "G": 1, "Blue": 2, "B": 2}


def channel_of(px, name, fallback):
    return px[:, :, CHANNELS.get(name, fallback)]


def export_material(mat, stem, folder, max_size, written, opts, grades):
    bsdf = find_principled(mat)
    if bsdf is None:
        return None
    base_img, _ = trace_image(bsdf.inputs.get("Base Color"))
    normal_img, _ = trace_image(bsdf.inputs.get("Normal"))
    metal_img, metal_ch = trace_image(bsdf.inputs.get("Metallic"))
    rough_img, rough_ch = trace_image(bsdf.inputs.get("Roughness"))
    occ_img, occ_ch = find_occlusion(mat)
    albedo = None
    normal = None
    if base_img is not None:
        px = read_pixels(base_img, max_size)
        if px is not None:
            if wants_grade(opts):
                metal = None
                if metal_img is not None:
                    metal_px = read_pixels(metal_img, max_size)
                    if metal_px is not None and metal_px.shape[:2] == px.shape[:2]:
                        metal = channel_of(metal_px, metal_ch, 2).astype(np.float64)
                px, stats = grade_albedo(px, metal, opts)
                stats["metal_map"] = metal is not None
                grades[stem] = stats
            albedo = write_png(px, os.path.join(folder, stem + "_albedo.png"), "sRGB")
            written.append(os.path.basename(albedo.filepath_raw))
    paint = opts.get("paint")
    if normal_img is not None:
        px = read_pixels(normal_img, max_size)
        if px is not None:
            px[:, :, 3] = 1.0
            if paint is not None and paint["weight"].shape == px.shape[:2]:
                flatten = (paint["weight"] * (1.0 - paint["detail"]))[:, :, None]
                px[:, :, :3] = px[:, :, :3] + (np.array([0.5, 0.5, 1.0]) - px[:, :, :3]) * flatten
            normal = write_png(px, os.path.join(folder, stem + "_normal.png"), "Non-Color")
            written.append(os.path.basename(normal.filepath_raw))
    if metal_img is not None or rough_img is not None:
        ref = metal_img if metal_img is not None else rough_img
        ref_px = read_pixels(ref, max_size)
        h, w = ref_px.shape[0], ref_px.shape[1]
        mask = np.zeros((h, w, 4), dtype=np.float32)
        metal_value = bsdf.inputs["Metallic"].default_value
        rough_value = bsdf.inputs["Roughness"].default_value
        mask[:, :, 0] = channel_of(ref_px, metal_ch, 2) if metal_img is ref else metal_value
        mask[:, :, 1] = 1.0
        mask[:, :, 3] = 1.0 - rough_value
        if rough_img is not None:
            rough_px = ref_px if rough_img is ref else read_pixels(rough_img, max_size)
            if rough_px.shape[:2] == (h, w):
                mask[:, :, 3] = 1.0 - channel_of(rough_px, rough_ch, 1)
        if occ_img is not None:
            occ_px = ref_px if occ_img is ref else read_pixels(occ_img, max_size)
            if occ_px is not None and occ_px.shape[:2] == (h, w):
                mask[:, :, 1] = channel_of(occ_px, occ_ch, 0)
        if paint is not None and paint["weight"].shape == (h, w):
            mask[:, :, 1] = mask[:, :, 1] + (1.0 - mask[:, :, 1]) * paint["weight"] * (1.0 - paint["detail"])
        write_png(np.clip(mask, 0.0, 1.0), os.path.join(folder, stem + "_mask.png"), "Non-Color")
        written.append(stem + "_mask.png")
    rebuild_material(mat, stem, albedo, normal)
    return stem


def rebuild_material(mat, stem, albedo, normal):
    mat.name = stem
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.8
    if albedo is not None:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = albedo
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    if normal is not None:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = normal
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(tex.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])


def pick_action(arm):
    actions = [a for a in bpy.data.actions if action_fcurves(a)]
    if not actions:
        return None
    current = arm.animation_data.action if arm is not None and arm.animation_data else None
    if current in actions:
        return current
    return max(actions, key=lambda a: a.frame_range[1] - a.frame_range[0])


def assign_action(arm, action):
    if arm.animation_data is None:
        arm.animation_data_create()
    for track in list(arm.animation_data.nla_tracks):
        arm.animation_data.nla_tracks.remove(track)
    arm.animation_data.action = action
    if action is not None and hasattr(arm.animation_data, "action_slot") and len(action.slots) > 0:
        if arm.animation_data.action_slot is None:
            arm.animation_data.action_slot = action.slots[0]


def rest_pose(arm):
    if arm is None:
        return
    if arm.animation_data is not None:
        arm.animation_data.action = None
        for track in list(arm.animation_data.nla_tracks):
            arm.animation_data.nla_tracks.remove(track)
    for pb in arm.pose.bones:
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)


def run(opts):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = opts["fps"]
    scene.render.fps_base = 1.0
    bpy.ops.import_scene.gltf(
        filepath=opts["src"],
        import_pack_images=True,
        merge_vertices=False,
        import_shading="NORMALS",
        bone_heuristic="BLENDER",
        disable_bone_shape=True,
        guess_original_bind_pose=True,
    )
    arms = [o for o in scene.objects if o.type == "ARMATURE"]
    arm = arms[0] if arms else None
    meshes = [o for o in scene.objects if o.type == "MESH"]
    if not meshes and arm is None:
        raise RuntimeError("no mesh or armature in " + opts["src"])
    action = pick_action(arm) if arm is not None else None
    for extra in arms[1:]:
        bpy.data.objects.remove(extra, do_unlink=True)
    flatten_hierarchy(arm, meshes)
    roots = ([arm] if arm is not None else []) + meshes
    apply_transforms(roots, location=False)

    if arm is not None:
        arm.data.pose_position = "REST"
    stats = measure(meshes) if meshes else None
    factor = 1.0
    if stats is not None and opts["height"] > 0.0:
        span = stats["top"] - stats["bottom"]
        if span <= 1e-6:
            raise RuntimeError("degenerate height in " + opts["src"])
        factor = opts["height"] / span
    if abs(factor - 1.0) > 1e-6:
        for obj in roots:
            obj.scale = (factor, factor, factor)
        apply_transforms(roots, location=False)
        scale_location_curves(factor)
    after = measure(meshes) if meshes else None
    shift_x, shift_y = 0.0, 0.0
    hxy = hips_xy(arm)
    if hxy is not None:
        shift_x, shift_y = hxy
    shift_z = after["bottom"] if after is not None else 0.0
    for obj in roots:
        obj.location = (obj.location.x - shift_x, obj.location.y - shift_y, obj.location.z - shift_z)
    apply_transforms(roots, location=True)
    final = measure(meshes) if meshes else None

    cloth = None
    if meshes and arm is not None and opts["cloth_to_hips"] and not opts["skeleton_only"]:
        cloth = cloth_to_hips(arm, meshes, opts["height"] if opts["height"] > 0.0 else 1.8, opts["max_texture"])
    bridges = None
    if meshes and opts["cut_bridges"] and not opts["skeleton_only"]:
        bridges = cut_bridges(meshes, opts["height"] if opts["height"] > 0.0 else 1.8)
    cape = None
    if meshes and opts["short_cape"] > 0.0 and not opts["skeleton_only"]:
        cape = short_cape(arm, meshes, opts["height"] if opts["height"] > 0.0 else 1.8, opts["short_cape"], opts["max_texture"])
    marks = None
    if meshes and not opts["skeleton_only"] and (opts["cross_patch"] or opts["redden_cross"]):
        marks, opts["paint"], opts["chest"] = paint_marks(arm, meshes, opts["height"] if opts["height"] > 0.0 else 1.8, opts["max_texture"], opts)

    tri_before, tri_after = 0, 0
    if meshes and not opts["skeleton_only"]:
        tri_before, tri_after = decimate(meshes, opts["triangles"])

    folder = os.path.dirname(opts["dst"])
    os.makedirs(folder, exist_ok=True)
    stem = os.path.splitext(os.path.basename(opts["dst"]))[0]
    textures = []
    grades = {}
    if meshes and not opts["skeleton_only"]:
        mats = []
        for obj in meshes:
            for slot in obj.material_slots:
                if slot.material is not None and slot.material not in mats:
                    mats.append(slot.material)
        for i, mat in enumerate(mats):
            name = stem if len(mats) == 1 else stem + "_" + str(i)
            export_material(mat, name, folder, opts["max_texture"], textures, opts, grades)
        for obj in meshes:
            obj.data.shade_smooth()

    if opts["skeleton_only"]:
        for obj in meshes:
            bpy.data.objects.remove(obj, do_unlink=True)
        meshes = []

    for obj in meshes:
        if arm is not None:
            has_mod = any(m.type == "ARMATURE" for m in obj.modifiers)
            if has_mod:
                obj.parent = arm
                obj.matrix_parent_inverse = arm.matrix_world.inverted()

    bake = False
    clip_frames = None
    if arm is not None:
        arm.data.pose_position = "POSE"
        if opts["clip"]:
            if action is None:
                raise RuntimeError("--clip given but " + opts["src"] + " has no animation")
            for other in list(bpy.data.actions):
                if other is not action:
                    bpy.data.actions.remove(other)
            action.name = opts["clip"]
            assign_action(arm, action)
            start, end = action.frame_range
            scene.frame_start = int(round(start))
            scene.frame_end = max(int(round(end)), scene.frame_start + 1)
            clip_frames = [scene.frame_start, scene.frame_end]
            bake = True
        else:
            rest_pose(arm)

    types = {"ARMATURE"} if opts["skeleton_only"] else {"ARMATURE", "MESH"}
    select_only(([arm] if arm is not None else []) + meshes)
    bpy.ops.export_scene.fbx(
        filepath=opts["dst"],
        use_selection=True,
        object_types=types,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=False,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_triangles=True,
        use_tspace=False,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        use_armature_deform_only=False,
        armature_nodetype="NULL",
        bake_anim=bake,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        path_mode="STRIP",
        embed_textures=False,
        use_metadata=False,
    )
    report = {
        "src": opts["src"],
        "dst": opts["dst"],
        "triangles_in": tri_before,
        "triangles_out": tri_after,
        "scale": factor,
        "measured": stats,
        "final": final,
        "bones": len(arm.data.bones) if arm is not None else 0,
        "bone_names": [b.name for b in arm.data.bones][:80] if arm is not None else [],
        "clip": opts["clip"],
        "clip_frames": clip_frames,
        "fps": opts["fps"],
        "textures": textures,
        "cloth": cloth,
        "cape": cape,
        "marks": marks,
        "bridges": bridges,
        "grades": grades,
    }
    print("GLB2FBX " + json.dumps(report))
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
