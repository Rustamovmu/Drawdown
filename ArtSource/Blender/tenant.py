"""Prepares the Tenant: somebody who has been in the house so long that he is papered over. Run fetch_people.py first.

blender --background --factory-startup --python tenant.py -- <download folder> <project folder> <preview folder>
FAST=1 leaves the pictures at a quarter of their size.

Under the paper is a man from Microsoft Rocketbox (MIT, an adult), a little too long and much too flat, his mouth open behind it. The papers are two real ones:
a pale one with small roses, 1850-1900, and below it a dark one with baskets of flowers of the same years, both from the Cooper Hewitt, Smithsonian Design Museum (CC0), as <download folder>/paper/Damask.jpg and Roses.jpg.
"""
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import echo  # noqa: E402
from monsters import *  # noqa: E402,F401,F403
from pack import Grain, laid_out  # noqa: E402
from townspeople import avatar  # noqa: E402

WHO = "Male_Adult_12"
FAST = bool(os.environ.get("FAST"))
SIZE = 512 if FAST else 2048
FLAT = 0.66                       # of a man's depth
B_ = "Bip01 "
# The part of each photograph that is paper: left, bottom, right, top; and how wide one length of it is, in metres.
WIDE = 0.40
ROSE, IVORY = np.array((0.43, 0.26, 0.255)), np.array((0.80, 0.74, 0.63))
PAPERS = {"Damask": ((0.070, 0.075, 0.925, 0.975), 0.34), "Roses": ((0.05, 0.03, 0.95, 0.96), WIDE)}


def paper(name):
    """The picture, cut so that it goes on over its upper and lower edge as the printer meant it to."""
    (l, b, r, t), wide = PAPERS[name]
    x = read(os.path.join(DOWNLOADS, "paper", name + ".jpg"))[..., :3]
    h, w = x.shape[:2]
    x = x[int(b * h):int(t * h), int(l * w):int(r * w)]
    light = grey(x)[::4, ::4]
    light = light - light.mean()
    n, best = light.shape[0], (-1, 0)
    for step in range(n // 3, n - 40):
        a, c = light[step:], light[:n - step]
        best = max(best, (float((a * c).sum() / math.sqrt((a * a).sum() * (c * c).sum() + 1e-9)), step))
    rows = best[1] * 4 if best[0] > 0.35 else x.shape[0]
    print("[tenant] %s repeats after %d of %d rows (%.2f)" % (name, rows, x.shape[0], best[0]))
    x = x[:rows]
    return x, wide / x.shape[1]


def faded(x):
    """The printer's olive would look like a soldier's coat. So: the same baskets in old rose on ivory."""
    light = ease(0.12, 0.62, grey(x))[..., None]
    return (ROSE * (1 - light) + IVORY * light).astype(np.float32)


def printed(x):
    """The pale paper as it was when it was hung: what is printed on it stands out from the ground again."""
    ground = np.percentile(x.reshape(-1, 3)[::97], 80, axis=0)
    return (np.clip(x / ground, 0.02, 1.06) ** 2.3 * IVORY).astype(np.float32)


def papered(x, metres, across, up):
    h, w = x.shape[:2]
    return x[(up / metres).astype(int) % h, (across / metres).astype(int) % w]


def paint(ob, folds, face):
    size, me = SIZE, ob.data
    n = len(me.vertices)
    co, no = np.empty(n * 3, np.float32), np.empty(n * 3, np.float32)
    me.vertices.foreach_get("co", co)
    me.vertices.foreach_get("normal", no)
    x, there = laid_out(ob, np.hstack([co.reshape(-1, 3), no.reshape(-1, 3)]), size)
    p, way = x[..., :3], x[..., 3:6]
    soft, small, tiny = Grain(5), Grain(6), Grain(7)
    wander = (soft(p * 7) - 0.5) * 0.05
    # It was hung on him as on a wall: straight from the front, straight from behind, and a narrow length down each side.
    side = np.abs(way[..., 0]) * 0.8 > np.abs(way[..., 1]) + wander * 3
    across = np.where(side, p[..., 1] / FLAT + 0.11, p[..., 0] + WIDE / 2) + WIDE * 20  # the bunch of flowers where his face would be
    up = p[..., 2] - face + 0.068 + np.where(side, 0.13, 0) + np.where(way[..., 1] > 0, 0.21, 0) + 0.41 * 20
    lines, own = {}, {}
    for name in PAPERS:
        pic, metres = paper(name)
        lines[name] = papered(pic, metres, across + wander * 0.2, up)
    top, under = lines["Roses"], lines["Damask"]
    light = grey(top)
    # Where it has been torn off: along its edges first, then wherever something moves under it.
    torn = soft(p * 5.2 + 3) * 0.55 + small(p * 17 + 9) * 0.30 + tiny(p * 60 + 1) * 0.15
    length = across % WIDE
    seam = np.minimum(length, WIDE - length)
    torn = torn + 0.16 * ease(0.035, 0.0, seam)
    hole = ease(0.685, 0.693, torn)                                                        # not much: too many patches would be a pattern of their own
    rim = ease(0.669, 0.685, torn) * (1 - hole)
    deeper = ease(0.738, 0.746, torn + 0.04 * (small(p * 23 + 30) - 0.5))
    age = np.array((0.80, 0.70, 0.50), np.float32)
    top = printed(top)
    out = top * (0.72 + 0.28 * age)
    out = between(out, faded(under) * np.array((0.46, 0.40, 0.36), np.float32), hole)
    out = between(out, np.broadcast_to(np.array((0.74, 0.70, 0.60), np.float32), out.shape) * (0.8 + 0.3 * tiny(p * 90)[..., None]), rim * 0.9)
    lath = np.array((0.17, 0.145, 0.115), np.float32) * (0.6 + 0.8 * small(np.dstack([p[..., 0] * 6, p[..., 1] * 6, p[..., 2] * 130]))[..., None])
    out = between(out, lath, deeper)
    # Water has come through the ceiling, more than once, and dried with a brown line at the edge each time.
    water = soft(np.dstack([p[..., 0] * 5.5, p[..., 1] * 5.5, p[..., 2] * 2.1]) + 50) * 0.7 + small(p * 12 + 60) * 0.3
    for level, strong in ((0.40, 0.30), (0.52, 0.38), (0.63, 0.34)):
        out *= 1 - (0.75 * strong * ease(0.012, 0.0, np.abs(water - level)))[..., None] * np.array((0.55, 0.75, 0.95), np.float32)
        out *= 1 - (0.10 * ease(level - 0.02, level + 0.02, water))[..., None] * np.array((0.6, 0.9, 1.3), np.float32)
    grime = ease(0.45, 0.05, p[..., 2]) * 0.4 + ease(0.6, 0.85, soft(p * 3 + 80)) * 0.18
    out *= (1 - grime)[..., None]
    n1 = np.full((size, size, 3), (0, 0, 1), np.float32)
    shade = np.ones((size, size), np.float32)
    for part, bump, colour in folds:                                                       # what he wore is still there, under it
        m = upright(read(bump, size)[..., :3]) * 2 - 1
        here = part
        n1 = between(n1, m, here)
        l_ = grey(read(colour, size)[..., :3])
        l_ = l_ / (average(l_[..., None], size // 40)[..., 0] + 0.04)
        shade = shade * (1 - here) + np.clip(0.45 + 0.55 * l_, 0.45, 1.15) * here
    out *= shade[..., None]
    crease = ease(0.028, 0.0, np.abs(small(p * np.array((9, 9, 13)) + 11) - 0.5)) * 0.8 + ease(0.03, 0.0, np.abs(small(p * 24 + 90) - 0.5)) * 0.3
    out *= (1 - 0.28 * crease)[..., None]
    write("Tenant_Paper", spread(np.clip(out, 0, 1), there, 10))
    height = -hole * 2.4 - deeper * 3.0 + rim * 1.4 - crease * 1.3 + (light - 0.5) * 0.25 + ease(0.006, 0.0, seam) * 1.2 + soft(p * 21 + 33) * 2.2
    height = spread(height[..., None], there, 10)[..., 0]
    k = size / 2048 * 1.5
    dx, dy = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * k, (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * k
    n2 = np.dstack([n1[..., 0] * 0.8 - dx, n1[..., 1] * 0.8 - dy, np.ones_like(dx)])
    n2 /= np.linalg.norm(n2, axis=2, keepdims=True)
    write("Tenant_Paper_Normal", spread(n2 * 0.5 + 0.5, there, 10))
    # One loose length of it, for the strips that hang from him.
    pic, _ = paper("Roses")
    h, w = pic.shape[:2]
    small_ = pic[np.linspace(0, h - 1, 1024).astype(int)][:, np.linspace(0, w - 1, 512).astype(int)]
    spots = clouds(1024, 8)[:, :512]
    write("Tenant_Strip", printed(small_) * (0.55 * age + 0.3) * (0.6 + 0.6 * spots[..., None]))


class Strips(Weeds):
    """Loose lengths of paper: they stand off from him and roll up at the end."""

    def ribbon(self, sides, steps, bone, u0, flip):
        first = len(self.uvs)
        super().ribbon(sides, steps, bone, 0, False)
        for k in range(steps + 1):
            for s in (0, 1):
                self.uvs[first + 2 * k + s] = (u0 + s * self.share, self.v0 - k / steps * self.tall)

    def peel(self, i, long, wide, curl):
        n = self.facing[i]
        away = Vector((n.x, n.y, 0)).normalized()
        side = Vector((-away.y, away.x, 0))
        self.share, self.tall, self.v0 = wide / WIDE, long / 0.41, float(self.dice.random()) + 1
        tilt = float(self.dice.random() - 0.5) * 0.5
        path, at, angle, steps = [], self.points[i] + Vector((0, 0, 0.02)) - n * 0.004, 0.25, 7
        for k in range(steps + 1):
            path.append(at.copy())
            angle += curl * (k / steps) ** 1.5
            at = at + (Vector((0, 0, -1)) * math.cos(angle) + away * math.sin(angle)) * (long / steps)

        def sides(which, t):
            c = path[round(t * steps)]
            half = wide * 0.5 * (1 - 0.35 * t)
            s = side + Vector((0, 0, tilt))
            return c - s * half, c + s * half
        self.ribbon(sides, steps, self.owner[i], float(self.dice.random()), False)


def man():
    new_file()
    arm, ob = avatar(WHO)
    ob.name = ob.data.name = "Tenant"
    echo.LONGER = {"Neck": 1.18, "Forearm": 1.13, "UpperArm": 1.07, "Calf": 1.10, "Thigh": 1.09, "Hand": 1.16, "Finger": 1.38}
    keys = ob.data.shape_keys.key_blocks
    base = np.array([k.co[:] for k in keys[0].data])
    jaw = np.array([k.co[:] for k in keys["JawOpen"].data]) - base
    ob.shape_key_clear()
    for v, q in zip(ob.data.vertices, base + jaw * 1.15):
        v.co = q
    echo.longer(arm, ob)
    me = ob.data
    mats = [m.name.split(".")[0] for m in me.materials]
    print("[tenant] he wears", mats)
    heads = {i for i, m in enumerate(mats) if m.endswith("_head")}
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not mats[f.material_index].endswith(("_head", "_body"))], context="FACES")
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
    for isle in islands[1:]:
        if len(isle) < 260 and max((v.co - w.co).length for v in list(isle)[:12] for w in isle) < 0.09:
            bmesh.ops.delete(bm, geom=list(isle), context="VERTS")
    # Paper has been stretched over his face: every hole in it is bridged, and only what stands out can still be told.
    head = [v for v in bm.verts if any(f.material_index in heads for f in v.link_faces)]
    bmesh.ops.remove_doubles(bm, verts=head, dist=0.0002)
    head = [v for v in bm.verts if any(f.material_index in heads for f in v.link_faces)]
    front = min(v.co.y for v in head)
    middle = sum(v.co.y for v in head) / len(head)
    for round_ in range(26):
        spots = {}
        for v in head:
            if v.link_edges and v.co.y < middle:
                near = sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges)
                share = 0.55 * min(1, (middle - v.co.y) / 0.03)
                # Hollows fill up, and what stands out stays.
                spots[v] = v.co.lerp(near, share * (1.0 if near.y < v.co.y else 0.30))
        for v, q in spots.items():
            v.co = q
    print("[tenant] his nose is %.3f in front of the middle of his head" % (middle - min(v.co.y for v in head)), front)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    ob.shape_key_clear() if me.shape_keys else None
    only([arm, ob], arm)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # Flat, as if he had come off the wall.
    y0 = arm.data.bones[B_ + "Pelvis"].head_local.y
    for v in me.vertices:
        v.co.y = y0 + (v.co.y - y0) * FLAT
    only([arm], arm)
    bpy.ops.object.mode_set(mode="EDIT")
    for b in arm.data.edit_bones:
        b.use_connect = False
    for b in arm.data.edit_bones:
        d = (b.head.y - y0) * (FLAT - 1)
        b.head.y, b.tail.y = b.head.y + d, b.tail.y + d
    bpy.ops.object.mode_set(mode="OBJECT")
    for f in me.polygons:
        f.use_smooth = True
    me.update()
    only([ob], ob)

    # Head and body share one picture: the head in a corner of its own.
    uv = me.uv_layers[0]
    parts = {}
    for i, m in enumerate(mats):
        if m.endswith(("_head", "_body")):
            start = os.path.join(DOWNLOADS, "folk", "%s__%s" % (WHO, m))
            parts[i] = (start + "_normal.tga", start + "_color.tga")
    uv.name = "Old"
    new = me.uv_layers.new(name="UVMap")
    for f in me.polygons:
        for l in f.loop_indices:
            u, v = uv.data[l].uv
            u, v = u % 1.0, v % 1.0
            new.data[l].uv = (u * 0.68, v * 0.68) if f.material_index not in heads else (0.69 + u * 0.31, 0.69 + v * 0.31)
    me.uv_layers.remove(me.uv_layers["Old"])
    folds = []
    big = {}
    for i, (bump, colour) in parts.items():
        k, (x0, y0_) = (0.68, (0, 0)) if i not in heads else (0.31, (0.69, 0.69))
        n = int(SIZE * k)
        a, b = int(x0 * SIZE), int(y0_ * SIZE)
        for kind, path in (("bump", bump), ("colour", colour)):
            sheet = big.setdefault(kind, np.full((SIZE, SIZE, 4), (0.5, 0.5, 1, 1), np.float32))
            sheet[b:b + n, a:a + n] = read(path, n)
        mask = big.setdefault("mask", np.zeros((SIZE, SIZE), np.float32))
        mask[b:b + n, a:a + n] = 1.0 if i not in heads else 0.0                          # nothing of his face
    names = {}
    for kind in ("bump", "colour"):
        im = bpy.data.images.new("t_" + kind, SIZE, SIZE)
        im.colorspace_settings.name = "Non-Color"
        im.pixels.foreach_set(big[kind].ravel())
        names[kind] = os.path.join(PREVIEWS, "t_%s.png" % kind)
        im.filepath_raw, im.file_format = names[kind], "PNG"
        im.save()
        bpy.data.images.remove(im)
    folds.append((big["mask"], names["bump"], names["colour"]))
    paint(ob, folds, arm.data.bones[B_ + "Head"].head_local.z + 0.085)

    pic = lambda n: os.path.join(MONSTERS, n)  # noqa: E731
    me.materials.clear()
    me.materials.append(material("Tenant_Paper", pic("Tenant_Paper.jpg"), 0.85, pic("Tenant_Paper_Normal.jpg")))
    for f in me.polygons:
        f.material_index = 0
    borrow(arm, "Walk", os.path.join(DOWNLOADS, "folk", "m_walk_neutral.max.fbx"))
    rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    for m in ob.modifiers:
        m.show_viewport = True
    strips = Strips(ob, rest, [rest], 5)
    upper = {B_ + n for n in ("Spine", "Spine1", "Spine2", "L Clavicle", "R Clavicle", "Pelvis")}
    limbs = {B_ + n for n in ("L Thigh", "R Thigh", "L Calf", "R Calf")}
    for i in strips.spots(upper, 13, lambda p, n: abs(n.z) < 0.5 and n.y > -0.3, 0.10):
        strips.peel(i, 0.16 + 0.34 * strips.dice.random() ** 1.5, 0.06 + 0.07 * strips.dice.random(), 0.5 + 0.7 * strips.dice.random())
    for i in strips.spots(limbs, 9, lambda p, n: abs(n.z) < 0.5, 0.14):
        strips.peel(i, 0.10 + 0.16 * strips.dice.random(), 0.05 + 0.04 * strips.dice.random(), 0.6 + 0.6 * strips.dice.random())
    for i in strips.spots({B_ + "Head"}, 5, lambda p, n: abs(n.z) < 0.6 and n.y > -0.75, 0.05):
        strips.peel(i, 0.09 + 0.10 * strips.dice.random(), 0.045, 1.0)
    strips.add_to(material("Tenant_Strip", pic("Tenant_Strip.jpg"), 0.85))
    keep = bpy.data.actions["Walk"]
    deliver(arm, ob, "Tenant", takes=False)
    arm.animation_data.action = keep
    bpy.context.scene.frame_set(9)
    hips, top = arm.pose.bones[B_ + "Pelvis"].head.copy(), arm.pose.bones[B_ + "Head"].head.copy()
    at, up = Vector((hips.x, hips.y, 0.98)), top + Vector((0, 0, 0.05))
    photographs(arm, ob, "Tenant", [("Walk", 9, at, 0.35, 5.0), ("Walk", 9, at, 1.6, 5.0), ("Walk", 9, at, 2.75, 5.0), ("Walk", 9, up, 0.35, 1.25), ("Walk", 9, up, 1.1, 1.25)], (560, 860))
    if not FAST:
        keep_blend("Tenant")


if __name__ == "__main__":
    os.makedirs(PREVIEWS, exist_ok=True)
    man()
