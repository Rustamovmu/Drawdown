"""Prepares the Echo: a hollow cast of somebody Wren knows. From behind it could be them. In front there is nothing but a mouth. Run fetch_people.py first.

blender --background --factory-startup --python echo.py -- <download folder> <project folder> <preview folder>
PART=EchoMan or EchoWoman does only that one, so they can run side by side.

They are Odell and Ada as the townspeople script makes them (Microsoft Rocketbox, adults only), a little too long in the neck, the forearms, the fingers
and the shins, all of one dry white stuff that has begun to crack.
"""
import os
import sys

import bpy
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from monsters import *  # noqa: E402,F401,F403
from townspeople import CAST, avatar  # noqa: E402

SHAPES = {"EchoMan": ("Odell", 19), "EchoWoman": ("Ada", 23)}
LONGER = {"Neck": 1.42, "Forearm": 1.17, "UpperArm": 1.05, "Calf": 1.13, "Thigh": 1.04, "Hand": 1.10, "Finger": 1.26}
WIDE_OPEN = 2.5  # times as far as a jaw goes
B_ = "Bip01 "


def cracks(size, seed, cells):
    """How deep a crack is at every spot, 0 to 1: the borders between patches that have dried apart. It runs on over the edges of the picture."""
    dice = np.random.default_rng(seed)
    at = dice.random((cells, 2)) * size
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    wave = size * 0.011
    xs = xs + wave * (clouds(size, seed + 1) - 0.5) * 2
    ys = ys + wave * (clouds(size, seed + 2) - 0.5) * 2
    first = np.full((size, size), 1e9, np.float32)
    second = first.copy()
    for x, y in at:
        dx, dy = np.abs(xs - x), np.abs(ys - y)
        d = np.hypot(np.minimum(dx, size - dx), np.minimum(dy, size - dy))
        second = np.where(d < first, first, np.minimum(second, d))
        first = np.minimum(first, d)
    return np.clip(1 - (second - first) / (size * 0.0024), 0, 1)


def bumps_of(height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack([-dx, -dy, np.ones_like(dx)])
    return n / np.linalg.norm(n, axis=2, keepdims=True)


def wiped(ob, share, size=1024):
    """Where on the picture the face has been, from what each vertex says."""
    out = np.zeros((size, size), np.float32)
    uv = ob.data.uv_layers[0].data
    for p in ob.data.polygons:
        s = np.array([share.get(v, 0) for v in p.vertices])
        if s.max() <= 0:
            continue
        a, b, c = (np.array(uv[l].uv) % 1.0 * size for l in p.loop_indices)
        low, high = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 2, np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 3
        low, high = np.clip(low, 0, size), np.clip(high, 0, size)
        ys, xs = np.mgrid[low[1]:high[1], low[0]:high[0]] + 0.5
        area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(area) < 1e-6 or xs.size == 0:
            continue
        v = ((xs - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (ys - a[1])) / area
        w = ((b[0] - a[0]) * (ys - a[1]) - (xs - a[0]) * (b[1] - a[1])) / area
        u = 1 - v - w
        room = 2.0 / math.sqrt(abs(area))  # a little over the edge, or the seams show
        inside = (u > -room) & (v > -room) & (w > -room)
        spot = out[low[1]:high[1], low[0]:high[0]]
        spot[inside] = np.maximum(spot[inside], np.clip(u * s[0] + v * s[1] + w * s[2], 0, 1)[inside])
    return out


def plaster(name, part, colour, bump, seed, blank=None, size=1024):
    """The picture of the person with the colour gone out of it, and the folds of their clothes still there. Where the face was there is nothing."""
    x = read(colour, size)[..., :3]
    light = grey(x)
    gone = np.zeros((size, size), np.float32) if blank is None else ease(0.02, 0.45, blank)
    spread_ = light.std() + 1e-5
    kept = np.clip((light - light.mean()) / spread_, -1.6, 1.6) * (1 - gone) + 1.25 * gone
    patches, fine = clouds(size, seed), clouds(size, seed + 7)
    deep = np.maximum(cracks(size, seed, 190), 0.75 * cracks(size, seed + 3, 620) * ease(0.50, 0.66, patches))
    deep = deep * ease(0.30, 0.52, clouds(size, seed + 5))
    base = 0.66 + 0.085 * kept + 0.10 * (fine - 0.5) - 0.16 * ease(0.55, 0.85, patches)
    out = base[..., None] * np.array((1.0, 0.975, 0.925), np.float32)
    out = out * 0.90 + between(x, np.full_like(x, 0.6), gone) * 0.10
    out = out * (1 - 0.78 * deep[..., None])
    write("%s_%s" % (name, part), out)
    n = read(bump, size)[..., :3] * 2 - 1
    if float((np.gradient(n[..., 0], axis=0) * np.gradient(n[..., 1], axis=1)).sum()) < 0:
        n[..., 1] *= -1  # which way is up can be worked out, because a real bump map agrees with itself
    n = between(n, np.broadcast_to(np.array((0, 0, 1), np.float32), n.shape), gone)
    own = bumps_of(-deep * 1.3 + fine * 0.8, 2.2)
    n = np.dstack([n[..., 0] + own[..., 0], n[..., 1] + own[..., 1], np.clip(n[..., 2], 0.2, 1) * own[..., 2]])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    write("%s_%s_Normal" % (name, part), n * 0.5 + 0.5)


def longer(arm, ob):
    """Stretches some bones along themselves, and the skin with them."""
    bones = arm.data.bones
    old = {b.name: b.head_local.copy() for b in bones}

    def by(name):
        return next((k for part, k in LONGER.items() if part in name), 1.0)

    def way(b):
        kids = [c for c in b.children if "Nub" not in c.name]
        if not kids:
            return (b.tail_local - b.head_local).normalized()
        return (max(kids, key=lambda c: (c.head_local - b.head_local).length).head_local - b.head_local).normalized()

    ways, new = {b.name: way(b) for b in bones}, {}

    def stretched(name, v):
        d, w = v - old[name], ways[name]
        return new[name] + d + w * (d.dot(w) * (by(name) - 1))

    for b in bones:  # parents come first
        new[b.name] = stretched(b.parent.name, old[b.name]) if b.parent else old[b.name].copy()
    names = {g.index: g.name for g in ob.vertex_groups}
    keys = ob.data.shape_keys.key_blocks if ob.data.shape_keys else []
    moved = []
    for v in ob.data.vertices:
        held = [(names[g.group], g.weight) for g in v.groups if names[g.group] in new and g.weight > 0]
        total = sum(w for _, w in held)
        moved.append(sum((stretched(n, v.co) * w for n, w in held), Vector()) / total if total else v.co.copy())
    shift = [m - v.co for m, v in zip(moved, ob.data.vertices)]
    for key in keys:
        for i, d in enumerate(shift):
            key.data[i].co = key.data[i].co + d
    for v, m in zip(ob.data.vertices, moved):
        v.co = m
    only([arm], arm)
    bpy.ops.object.mode_set(mode="EDIT")
    for b in arm.data.edit_bones:
        b.use_connect = False
    for b in arm.data.edit_bones:
        d = new[b.name] - old[b.name]
        b.head, b.tail = b.head + d, b.tail + d
    bpy.ops.object.mode_set(mode="OBJECT")
    low = min(v.co.z for v in ob.data.vertices)  # back onto the ground
    for b in [arm]:
        b.location.z -= low
    ob.location.z = 0
    bpy.context.view_layer.update()


def face(arm, ob):
    """Everything above the mouth closes: no eyes, no nose. The mouth stays, and opens further than one does."""
    keys = ob.data.shape_keys.key_blocks
    base = np.array([k.co[:] for k in keys[0].data])
    jaw = np.array([k.co[:] for k in keys["JawOpen"].data]) - base
    for k in list(keys)[1:]:
        ob.shape_key_remove(k)
    ob.shape_key_clear()
    me = ob.data
    skull = arm.data.bones[B_ + "Head"].head_local
    mats = [m.name for m in me.materials]
    heads = [i for i, m in enumerate(mats) if m.split(".")[0].endswith("_head")]
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    layer = bm.verts.layers.float_vector.new("Jaw")
    for v in bm.verts:
        v[layer] = Vector(jaw[v.index])
    share = bm.verts.layers.float.new("Closed")
    thin = [f for f in bm.faces if not (mats[f.material_index].split(".")[0].endswith("_body") or f.material_index in heads)]
    bmesh.ops.delete(bm, geom=thin, context="FACES")

    # What lies loose inside the head: eyes, teeth and tongue.
    on_head = {v for f in bm.faces if f.material_index in heads for v in f.verts}
    left, islands = set(on_head), []
    while left:
        heap, isle = [left.pop()], set()
        while heap:
            v = heap.pop()
            isle.add(v)
            for e in v.link_edges:
                o = e.other_vert(v)
                if o in left:
                    left.discard(o)
                    heap.append(o)
        islands.append(isle)
    islands.sort(key=len, reverse=True)
    print("[echo] pieces of the head:", [len(i) for i in islands][:14])
    for isle in islands[1:]:
        ys, zs = [v.co.y for v in isle], [v.co.z for v in isle]
        print("[echo]   %4d  y %.3f..%.3f  z %.3f..%.3f above the neck" % (len(isle), min(ys), max(ys), min(zs) - skull.z, max(zs) - skull.z))
        if max((v.co - w.co).length for v in list(isle)[:12] for w in isle) < 0.075 and min(zs) > skull.z:
            bmesh.ops.delete(bm, geom=list(isle), context="VERTS")

    verts = [v for v in bm.verts if any(f.material_index in heads for f in v.link_faces)]
    bmesh.ops.remove_doubles(bm, verts=verts, dist=0.0002)
    verts = [v for v in bm.verts if any(f.material_index in heads for f in v.link_faces)]
    opens = max(v[layer].length for v in verts)
    lips = [v for v in verts if v[layer].length > 0.35 * opens]
    top = max(v.co.z for v in lips)
    front = min(v.co.y for v in verts)
    middle = Vector((skull.x, (front + max(v.co.y for v in verts)) / 2, (top + max(v.co.z for v in verts)) / 2))
    print("[echo] the mouth ends %.3f above the neck, the head is %.3f high" % (top - skull.z, max(v.co.z for v in verts) - skull.z))
    crown = max(v.co.z for v in verts)
    # 1 where the face has been, 0 at the lips, at the hair and at the back of the head.
    closed = {}
    for v in verts:
        above = min(1, max(0, (v.co.z - top - 0.002) / 0.014))
        ahead = min(1, max(0, (middle.y + 0.004 - v.co.y) / 0.030))
        below = min(1, max(0, (top + 0.70 * (crown - top) - v.co.z) / (0.12 * (crown - top))))
        closed[v] = above * ahead * below
        v[share] = closed[v]
    for _ in range(90):
        spots = {}
        for v in verts:
            if closed[v] > 0 and v.link_edges:
                near = [e.other_vert(v).co for e in v.link_edges]
                spots[v] = v.co.lerp(sum(near, Vector()) / len(near), 0.6 * closed[v])
        for v, p in spots.items():
            v.co = p
    # Smoothing pulls it flat. Out again to the shape of an egg that touches the lip, the temples and the hair.
    whole = [v for v in verts if closed[v] > 0.02]
    brow = [v.co.y for v in verts if closed[v] == 0 and v.co.z > top + 0.6 * (crown - top) and abs(v.co.x - skull.x) < 0.03]
    lip = min(v.co.y for v in lips)
    wide = max(abs(v.co.x - skull.x) for v in whole)
    ahead, tall = middle.y - 0.5 * (lip + min(brow)) + 0.002, 0.75 * (crown - top)
    centre = Vector((skull.x, middle.y, top + 0.36 * (crown - top)))
    for _ in range(3):
        for v in whole:
            d = v.co - centre
            egg = 1 / math.sqrt((d.x / wide) ** 2 + (d.y / ahead) ** 2 + (d.z / tall) ** 2)
            v.co = v.co.lerp(centre + d * egg, 0.6 * closed[v])
        spots = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5) for v in whole}
        for v, p in spots.items():
            v.co = p

    # What one sees through the open mouth is the inside of a hollow thing.
    lip_ = sum((v.co for v in lips), Vector()) / len(lips)
    bm.faces.ensure_lookup_table()
    of_head = [f for f in bm.faces if f.material_index in heads]
    number = {v: i for i, v in enumerate(verts)}
    tree = BVHTree.FromPolygons([v.co for v in verts], [[number[v] for v in f.verts] for f in of_head])
    ways = [Vector((math.sin(a) * math.cos(t), -math.cos(a) * math.cos(t), math.sin(t))) for a in np.radians((-70, -45, -20, 0, 20, 45, 70)) for t in np.radians((-50, -20, 5, 30))]
    dark, hollow = 0, len(me.materials)
    for f in of_head:  # nothing of it can be seen from anywhere in front while the mouth is closed
        c = f.calc_center_median()
        if (c - lip_).length < 0.085 and abs(c.x - skull.x) < 0.045:
            out_ = [w for w in ways if w.dot(f.normal) > 0.05]
            if all(tree.ray_cast(c + f.normal * 0.0006, w, 0.3)[0] is not None for w in out_) and c.y > lip + 0.004 and c.z > lip_.z - 0.055:
                f.material_index, dark = hollow, dark + 1
    print("[echo] %d faces are the inside of its mouth" % dark)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    moves = [Vector(d.vector) for d in me.attributes["Jaw"].data]
    gone = {i: d.value for i, d in enumerate(me.attributes["Closed"].data) if d.value > 0}
    me.attributes.remove(me.attributes["Jaw"])
    me.attributes.remove(me.attributes["Closed"])
    me.materials.append(material("Echo_Hollow", None, 1.0))
    me.materials[-1].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.004, 0.004, 0.004, 1)
    ob.shape_key_add(name="Basis", from_mix=False)
    key = ob.shape_key_add(name="Mouth", from_mix=False)
    for i, d in enumerate(moves):
        key.data[i].co = me.vertices[i].co + d * WIDE_OPEN
    for p in me.polygons:
        p.use_smooth = True
    return gone


def cast(name):
    who, seed = SHAPES[name]
    new_file()
    model = CAST[who]
    arm, ob = avatar(model)
    ob.name = ob.data.name = name
    print("[echo] %s wears %s" % (name, [m.name for m in ob.data.materials]))
    longer(arm, ob)
    gone = face(arm, ob)
    parts = {}
    for mat in list(ob.data.materials):
        if mat.name.startswith("Echo_"):
            continue
        part = mat.name.split("_", 1)[1].split(".")[0]
        if part in ("body", "head"):
            start = os.path.join(DOWNLOADS, "folk", "%s__%s" % (model, mat.name.split(".")[0]))
            plaster(name, part.title(), start + "_color.tga", start + "_normal.tga", seed + len(parts), wiped(ob, gone) if part == "head" else None)
            parts[mat.name] = part.title()
    only([arm, ob], arm)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for slot in ob.material_slots:
        if slot.material.name in parts:
            new = "%s_%s" % (name, parts[slot.material.name])
            slot.material = material(new, os.path.join(MONSTERS, new + ".jpg"), 0.85, os.path.join(MONSTERS, new + "_Normal.jpg"))
    only([ob], ob)
    bpy.ops.object.material_slot_remove_unused()
    sex = "f" if "Female" in model else "m"
    borrow(arm, "Walk", os.path.join(DOWNLOADS, "folk", "%s_walk_neutral.max.fbx" % sex))
    keep = bpy.data.actions["Walk"]
    deliver(arm, ob, name, takes=False)
    arm.animation_data.action = keep
    bpy.context.scene.frame_set(9)
    hips, head = arm.pose.bones[B_ + "Pelvis"].head.copy(), arm.pose.bones[B_ + "Head"].head.copy()
    at = Vector((hips.x, hips.y, 0.98))
    up = head + Vector((0, 0, 0.05))
    photographs(arm, ob, name, [("Walk", 9, at, 0.35, 5.0, 1), ("Walk", 9, at, 2.75, 5.0, 0), ("Walk", 9, up, 0.12, 1.15, 1), ("Walk", 9, up, 0.9, 1.15, 0)], (420, 640))
    keep_blend(name)


if __name__ == "__main__":
    os.makedirs(MONSTERS, exist_ok=True)
    os.makedirs(PREVIEWS, exist_ok=True)
    for part in ([os.environ["PART"]] if os.environ.get("PART") else SHAPES):
        cast(part)
