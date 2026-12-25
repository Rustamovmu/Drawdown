"""Makes Pell Lake's forest out of scanned plants from Poly Haven (CC0), light enough to draw thousands of them.

Blender -b --python forest.py -- <folder with the downloaded models> <project folder> [only these names...]

A fir comes out twice. Near: real bent twigs low down, flat ones higher up. Middle: every twig is one flat card.
From further away the game shows a picture of the tree, which ForestArt.cs takes in Unity.
Run make_maple_leaves.py and maple.py after this one: they add the maples to the same pictures.
All plants share one material: the vertex alpha says which picture in the stack a piece uses.
Vertex colours: red is soft shadow, green is how far the wind moves it, blue is its own rhythm.
"""
import math
import os
import random
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402

RAW, PROJECT, *ONLY = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.join(PROJECT, "Assets", "_Project", "Art", "Forest")
SIZE = 1024
# The order is the number in the vertex alpha (times 15).
STACK = [
    ("fir_tree_01", "fir_tree_01_bark"), ("fir_tree_01", "fir_tree_01_twig"), ("fern_02", "fern_02"),
    ("grass_medium_01", "grass_medium_01_dry"), ("grass_medium_02", "grass_medium_02_dry"),
    ("shrub_03", "shrub_03"), ("shrub_04", "shrub_04"), ("tree_stump_01", "tree_stump_01"),
    ("dead_tree_trunk", "dead_tree_trunk"), ("rock_moss_set_01", "rock_moss_set_01"), ("boulder_01", "boulder_01"),
    ("dry_branches_medium_01", "dry_branches_medium_01"),
]
BARK, TWIG, FERN, GRASS, REED, HERB, WEED, STUMP, LOG, ROCK, BOULDER, BRANCH = range(12)


def bring(folder, name):
    """One model out of a big file, without loading the rest of it."""
    with bpy.data.libraries.load(os.path.join(RAW, folder, folder + ".blend"), link=False) as (_, wanted):
        wanted.objects = [name]
    ob = wanted.objects[0]
    for m in list(ob.modifiers):
        ob.modifiers.remove(m)
    return ob


def taken_apart(ob):
    """Triangles as plain arrays: places, faces, the picture coordinates of each corner, and the material of each face."""
    me = ob.data
    me.calc_loop_triangles()
    n = len(me.loop_triangles)
    tri, loop, face = np.empty(n * 3, np.int32), np.empty(n * 3, np.int32), np.empty(n, np.int32)
    me.loop_triangles.foreach_get("vertices", tri)
    me.loop_triangles.foreach_get("loops", loop)
    me.loop_triangles.foreach_get("polygon_index", face)
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get("co", co)
    at = me.attributes["UVMap"]
    wide = 3 if at.data_type == "FLOAT_VECTOR" else 2
    uv = np.empty(len(me.loops) * wide, np.float32)
    at.data.foreach_get("vector", uv)
    mat = np.empty(len(me.polygons), np.int32)
    me.polygons.foreach_get("material_index", mat)
    names = [m.name if m else "" for m in me.materials]
    return co.reshape(-1, 3), tri.reshape(-1, 3), uv.reshape(-1, wide)[:, :2][loop].reshape(-1, 3, 2), mat[face], names


def fewer(co, tri, uv, count):
    """The same shape with about this many triangles."""
    if len(tri) <= count:
        return co, tri, uv
    me = bpy.data.meshes.new("thin")
    me.from_pydata(co.tolist(), [], tri.tolist())
    me.uv_layers.new(name="UVMap").data.foreach_set("uv", uv.reshape(-1).astype(np.float32))
    ob = bpy.data.objects.new("thin", me)
    bpy.context.scene.collection.objects.link(ob)
    # The scans are full of cracks along their seams. Close them first, or they open into holes.
    weld = ob.modifiers.new("w", "WELD")
    weld.merge_threshold = 0.0004
    thin = ob.modifiers.new("d", "DECIMATE")
    thin.ratio = count / len(tri)
    done = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(ob)
    holder = bpy.data.objects.new("done", done)
    c, t, u, _, _ = taken_apart(holder)
    bpy.data.objects.remove(holder)
    return c, t, u


class Plant:
    """Collects triangles from different sources into one mesh."""

    def __init__(self):
        self.co, self.uv, self.normal, self.colour = [], [], [], []

    def add(self, corners, uv, normals, shade, sway, rhythm, layer):
        n = len(corners)
        if n == 0:
            return
        self.co.append(np.asarray(corners, np.float32).reshape(n, 3, 3))
        self.uv.append(np.asarray(uv, np.float32).reshape(n, 3, 2))
        self.normal.append(np.asarray(normals, np.float32).reshape(n, 3, 3))
        col = np.ones((n, 3, 4), np.float32)
        col[..., 0], col[..., 1], col[..., 2], col[..., 3] = shade, sway, rhythm, layer / 15
        self.colour.append(col)

    @property
    def triangles(self):
        return sum(len(c) for c in self.co)

    def mesh(self, name):
        co, uv, no, col = (np.concatenate(v) for v in (self.co, self.uv, self.normal, self.colour))
        n = len(co)
        # Corners that agree in everything become one point again.
        key = np.concatenate([co.reshape(-1, 3), uv.reshape(-1, 2), no.reshape(-1, 3) * 0.2, col.reshape(-1, 4)], 1)
        _, first, back = np.unique(np.round(key, 4), axis=0, return_index=True, return_inverse=True)
        me = bpy.data.meshes.new(name)
        me.vertices.add(len(first))
        me.vertices.foreach_set("co", co.reshape(-1, 3)[first].reshape(-1))
        me.loops.add(n * 3)
        me.loops.foreach_set("vertex_index", back.reshape(-1).astype(np.int32))
        me.polygons.add(n)
        me.polygons.foreach_set("loop_start", np.arange(0, n * 3, 3, dtype=np.int32))
        me.update(calc_edges=True)
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", uv.reshape(-1))
        me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER").data.foreach_set("color", col.reshape(-1))
        me.polygons.foreach_set("use_smooth", np.ones(n, bool))
        length = np.linalg.norm(no, axis=2, keepdims=True)
        me.normals_split_custom_set((no / np.maximum(length, 1e-6)).reshape(-1, 3).tolist())
        me.materials.append(bpy.data.materials.get("Forest") or bpy.data.materials.new("Forest"))
        return me


def flat_normals(corners):
    n = np.cross(corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0])
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)


def smooth_normals(co, tri):
    n = np.cross(co[tri[:, 1]] - co[tri[:, 0]], co[tri[:, 2]] - co[tri[:, 0]])
    total = np.zeros_like(co)
    for k in range(3):
        np.add.at(total, tri[:, k], n)
    return (total / np.maximum(np.linalg.norm(total, axis=1, keepdims=True), 1e-9))[tri]


def islands(tri, count):
    """Which twig each triangle belongs to."""
    root = np.arange(count)
    while True:
        low = root[tri].min(1)
        before = root.copy()
        for k in range(3):
            np.minimum.at(root, tri[:, k], low)
        root = root[root]
        if (root == before).all():
            return root[tri[:, 0]]


def big_limbs(co, tri, uv, count):
    """The longest branches that fit in the budget. The small ones are hidden inside the needles anyway."""
    which = islands(tri, len(co))
    _, which = np.unique(which, return_inverse=True)
    size = np.zeros(which.max() + 1)
    corners = co[tri]
    for axis in range(3):
        lo, hi = np.full(len(size), 1e9), np.full(len(size), -1e9)
        np.minimum.at(lo, which, corners[..., axis].min(1))
        np.maximum.at(hi, which, corners[..., axis].max(1))
        size += (hi - lo) ** 2
    many = np.bincount(which)
    best = np.argsort(-size)
    keep = np.zeros(len(size), bool)
    keep[best[np.cumsum(many[best]) <= max(count * 2.2, many[best[0]])]] = True
    pick = keep[which]
    return fewer(co, tri[pick], uv[pick], count)


def whole_twigs(which, where, uv):
    """A scanned twig is made of loose scraps, one after the other. Scraps that lie on one flat card are one twig."""
    _, which = np.unique(which, return_inverse=True)
    first = np.full(which.max() + 1, len(which))
    np.minimum.at(first, which, np.arange(len(which)))
    scraps = np.argsort(first)
    members = [[] for _ in scraps]
    for i, w in enumerate(which):
        members[w].append(i)
    twig, answer, held_p, held_u = -1, np.empty(len(which), np.int64), None, None
    for scrap in scraps:
        mine = members[scrap]
        p, u = where[mine].reshape(-1, 3), uv[mine].reshape(-1, 2)
        if held_p is not None:
            pp, uu = np.concatenate([held_p, p]), np.concatenate([held_u, u])
            a = np.c_[uu, np.ones(len(uu))]
            off = np.linalg.norm(a @ np.linalg.lstsq(a, pp, rcond=None)[0] - pp, axis=1).max()
            if off < 0.16 and np.linalg.norm(p.mean(0) - held_p.mean(0)) < 1.6:
                held_p, held_u = pp, uu
                answer[mine] = twig
                continue
        twig += 1
        held_p, held_u = p, u
        answer[mine] = twig
    return answer


def fir(name, folder, source, wood_near, wood_middle, bent, near_cards=1.0, middle_cards=0.4):
    """bent: the share of twigs that keep their real shape in the near version, the lowest ones first.
    The cards: which share of the other twigs is there at all. The fewer there are, the bigger each one gets."""
    dice = random.Random(name)
    co, tri, uv, mat, names = taken_apart(bring(folder, source))
    is_twig = np.array(["twig" in n for n in names])[mat]
    is_trunk = np.array(["trunk" in n for n in names])[mat]
    is_dead = np.array(["dead" in n for n in names])[mat]
    tall = co[:, 2].max()

    twigs, twig_uv = tri[is_twig], uv[is_twig]
    which = whole_twigs(islands(twigs, len(co)), co[twigs], twig_uv)
    order = np.argsort(which, kind="stable")
    twigs, twig_uv, which = twigs[order], twig_uv[order], which[order]
    starts = np.flatnonzero(np.r_[True, which[1:] != which[:-1]])
    ends = np.r_[starts[1:], len(which)]
    where = co[twigs]
    middle = np.array([where[s:e].reshape(-1, 3).mean(0) for s, e in zip(starts, ends)])

    wood = tri[~is_twig]
    trunk_like = co[tri[is_trunk]].reshape(-1, 3) if is_trunk.any() else co[wood].reshape(-1, 3)
    # Where the stem is at each height. Saplings have no separate trunk: the thickest part near the middle is it.
    rows = np.linspace(0, tall, 24)
    stem = np.array([np.median(trunk_like[np.abs(trunk_like[:, 2] - z) < tall / 20], 0)[:2] if (np.abs(trunk_like[:, 2] - z) < tall / 20).any() else (0, 0) for z in rows])
    if not is_trunk.any():
        stem *= 0
    away = lambda p: p[..., :2] - np.stack([np.interp(p[..., 2], rows, stem[:, k]) for k in (0, 1)], -1)
    reach = np.linalg.norm(away(middle), axis=1)
    crown = np.maximum(np.interp(middle[:, 2], rows, [max(reach[np.abs(middle[:, 2] - z) < tall / 10], default=1.0) for z in rows]), 0.5)

    def twig_light(p, k):
        """Softly shaded towards the stem, and lit as if the whole crown were one round thing."""
        out = away(p)
        far = np.linalg.norm(out, axis=-1)
        shade = np.clip(0.42 + 0.58 * (far / crown[k]) ** 0.8, 0, 1) * (0.86 + 0.14 * p[..., 2] / tall)
        sway = np.clip(0.12 + far / 3.2, 0, 1) * (0.35 + 0.65 * p[..., 2] / tall)
        round_ = np.concatenate([out / np.maximum(far[..., None], 0.15), np.full(far.shape + (1,), 0.55)], -1)
        return shade, sway, round_

    rhythm = [dice.random() for _ in starts]
    print("[forest] %s: %d twigs of about %d triangles" % (name, len(starts), len(twigs) / len(starts)))
    low_first = np.argsort(np.argsort(middle[:, 2] + np.array([dice.random() * tall * 0.5 for _ in starts])))
    near, far_ = Plant(), Plant()
    for k, (s, e) in enumerate(zip(starts, ends)):
        p, u = where[s:e], twig_uv[s:e]
        ends_of = u.reshape(-1, 2)
        lo, hi = ends_of.min(0), ends_of.max(0)
        fit = np.linalg.lstsq(np.c_[ends_of, np.ones(len(ends_of))], p.reshape(-1, 3), rcond=None)[0]
        q = np.array([[lo[0], lo[1]], [hi[0], lo[1]], [hi[0], hi[1]], [lo[0], hi[1]]])
        flat = np.c_[q, np.ones(4)] @ fit
        luck = dice.random()
        for plant, real, cards in ((near, low_first[k] < bent * len(starts), near_cards), (far_, False, middle_cards)):
            if not real and luck > cards:
                continue
            bigger = middle[k] + (flat - middle[k]) * min(cards ** -0.55, 2.2)
            pp, uu = (p, u) if real else (bigger[[[0, 1, 2], [0, 2, 3]]], q[[[0, 1, 2], [0, 2, 3]]])
            shade, sway, round_ = twig_light(pp, k)
            n = flat_normals(pp)[:, None, :]
            n = np.where(n[..., 2:] < 0, -n, n)
            plant.add(pp, uu, round_ + n * 0.55, shade, sway, rhythm[k], TWIG)

    for plant, count, with_dead in ((near, wood_near, True), (far_, wood_middle, False)):
        parts = [(is_trunk, 0.42), (~is_twig & ~is_trunk & ~is_dead, 0.58)] if is_trunk.any() else [(~is_twig & ~is_dead, 1.0)]
        if with_dead:
            parts.append((is_dead, 0.14))
        for pick, share in parts:
            if not pick.any():
                continue
            thinner = fewer if pick is is_trunk else big_limbs
            c, t, u = thinner(co, tri[pick], uv[pick], int(count * share))
            p = c[t]
            if pick is is_trunk:
                # Bark wraps round the stem, a whole number of times, one metre high.
                out = away(p)
                turn = np.arctan2(out[..., 1], out[..., 0]) / (2 * math.pi)
                turn = turn[:, :1] + (turn - turn[:, :1] + 0.5) % 1.0 - 0.5
                u = np.stack([turn * 2, p[..., 2] / 0.9], -1)
            thick = np.linalg.norm(away(p), axis=-1)
            inside = np.clip(0.55 + thick / 4, 0, 1) if pick is not is_trunk else 0.8 - 0.25 * np.clip(p[..., 2] / tall, 0, 1)
            sway = np.clip(thick / 3.2, 0, 1) * (0.35 + 0.65 * p[..., 2] / tall)
            plant.add(p, u, smooth_normals(c, t), inside, sway, 0.5, BARK)
    save(name, near, far_)


def thing(name, folder, source, layer, near, middle, sway=0.0, scale=1.0, tidy=True, flat=0.0):
    """One plant or stone from one scan. flat: how much its light follows the ground instead of its own leaves."""
    out = []
    for count in (near, middle):
        plant = Plant()
        put(plant, folder, source, layer, count, sway, scale, flat=flat)
        out.append(plant)
    save(name, *out)


def put(plant, folder, source, layer, count, sway, scale=1.0, at=(0, 0), turn=0.0, rhythm=0.5, flat=0.0):
    co, tri, uv, _, _ = taken_apart(bring(folder, source))
    co, tri, uv = fewer(co, tri, uv, count)
    c, s = math.cos(turn), math.sin(turn)
    co = co @ np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]]) * scale
    tall = max(co[:, 2].max(), 0.01)
    p = co[tri] + np.array([at[0], at[1], 0])
    up = np.clip(co[tri][..., 2] / tall, 0, 1)
    normals = smooth_normals(co, tri) * (1 - flat) + np.array([0, 0, 1.0]) * flat
    plant.add(p, uv, normals, 0.5 + 0.5 * up if sway else 1.0, sway * up * up, rhythm, layer)


def patch(name, seed, tufts, far_tufts):
    """A square metre or so of autumn grass."""
    out = []
    for kinds, many in ((tufts, 1.0), (far_tufts, 1.5)):
        dice, plant = random.Random(seed), Plant()
        for folder, source, layer, count, times in kinds:
            for _ in range(times):
                r, a = 0.78 * math.sqrt(dice.random()), dice.random() * 6.283
                put(plant, folder, source, layer, count, 0.35, dice.uniform(1.0, 1.75) * (1.25 if many > 1 else 1), (r * math.cos(a), r * math.sin(a)), dice.random() * 6.283, dice.random(), flat=0.6)
        out.append(plant)
    save(name, *out)


def save(name, near, middle):
    for ob in list(bpy.context.scene.collection.objects):
        bpy.data.objects.remove(ob)
    for level, plant in enumerate((near, middle)):
        ob = bpy.data.objects.new("%s_%s" % (name, ("Near", "Middle")[level]), plant.mesh("%s_%s" % (name, ("Near", "Middle")[level])))
        bpy.context.scene.collection.objects.link(ob)
        ob.select_set(True)
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL", object_types={"MESH"},
                             use_custom_props=False, mesh_smooth_type="FACE", colors_type="LINEAR", bake_space_transform=True, add_leaf_bones=False, bake_anim=False)
    forget_where(path)
    print("[forest] %-12s near %6d  middle %5d triangles  %5d KB" % (name, near.triangles, middle.triangles, os.path.getsize(path) // 1024))


def pictures():
    """Every plant's photos in one tall stack: colour with its cut-out, and bumps with roughness."""
    def read(folder, name, needed=True):
        base = os.path.join(RAW, folder, "textures")
        for ext in ("png", "jpg", "exr"):
            path = os.path.join(base, "%s_1k.%s" % (name, ext))
            if os.path.exists(path):
                im = bpy.data.images.load(path)
                im.colorspace_settings.name = "Non-Color"
                assert tuple(im.size) == (SIZE, SIZE), (path, tuple(im.size))
                a = np.empty(SIZE * SIZE * 4, np.float32)
                im.pixels.foreach_get(a)
                bpy.data.images.remove(im)
                return a.reshape(SIZE, SIZE, 4)
        assert not needed, name
        return None

    colour, bumps = np.ones((SIZE * len(STACK), SIZE, 4), np.float32), np.ones((SIZE * len(STACK), SIZE, 4), np.float32)
    for i, (folder, name) in enumerate(STACK):
        rows = slice(SIZE * (len(STACK) - 1 - i), SIZE * (len(STACK) - i))  # Blender counts rows from the bottom, Unity's stack from the top
        plain = name.replace("_dry", "")
        colour[rows, :, :3] = read(folder, name + "_diff")[..., :3]
        cut = read(folder, plain + "_alpha", False)
        if cut is not None:
            a = cut[..., 0]
            colour[rows, :, 3] = a
            # What is cut away takes the colour of the leaf beside it, or every leaf gets a pale rim.
            rgb, weight = colour[rows, :, :3] * a[..., None], a.copy()
            filled = colour[rows, :, :3].copy()
            open_ = a < 0.5
            for _ in range(7):
                for axis in (0, 1):
                    rgb = rgb + np.roll(rgb, 1, axis) + np.roll(rgb, -1, axis)
                    weight = weight + np.roll(weight, 1, axis) + np.roll(weight, -1, axis)
            mean = (colour[rows, :, :3] * a[..., None]).sum((0, 1)) / a.sum()
            spread = np.where(weight[..., None] > 1e-3, rgb / np.maximum(weight[..., None], 1e-3), mean)
            filled[open_] = spread[open_]
            colour[rows, :, :3] = filled
        bumps[rows, :, :2] = read(folder, plain + "_nor_gl")[..., :2]
        bumps[rows, :, 2] = read(folder, plain + "_rough")[..., 0]
        print("[forest] picture", i, name, "cut out" if cut is not None else "solid", colour[rows, :, :3].mean((0, 1)).round(2))
    for name, data, form in (("ForestColour", colour, "PNG"), ("ForestBumps", bumps, "JPEG")):
        im = bpy.data.images.new(name, SIZE, SIZE * len(STACK), alpha=form == "PNG")
        im.colorspace_settings.name = "Non-Color"
        im.alpha_mode = "CHANNEL_PACKED"
        im.pixels.foreach_set(data.reshape(-1))
        im.file_format = form
        path = os.path.join(OUT, name + (".png" if form == "PNG" else ".jpg"))
        im.save(filepath=path, quality=93)
        forget_where(path)
        print("[forest]", os.path.basename(path), os.path.getsize(path) // 1024, "KB")


FIR, YOUNG = "fir_tree_01", "fir_sapling_medium"
G1, G2 = "grass_medium_01", "grass_medium_02"
WORK = {
    "Pictures": pictures,
    "FirTall": lambda: fir("FirTall", FIR, "fir_tree_01_a_LOD2", 3000, 420, 0.10, 0.55, 0.20),
    "FirBroken": lambda: fir("FirBroken", FIR, "fir_tree_01_b_LOD2", 2800, 400, 0.20, 0.75, 0.28),
    "FirBare": lambda: fir("FirBare", FIR, "fir_tree_01_c_LOD2", 3000, 420, 0.7, 1.0, 0.55),
    "FirYoung": lambda: fir("FirYoung", YOUNG, "fir_sapling_medium_a_LOD2", 2200, 320, 1.0, 1.0, 0.45),
    "FirSlim": lambda: fir("FirSlim", YOUNG, "fir_sapling_medium_b_LOD2", 1600, 280, 1.0, 1.0, 0.5),
    "FirSmall": lambda: fir("FirSmall", YOUNG, "fir_sapling_medium_c_LOD2", 1600, 280, 1.0, 1.0, 0.5),
    "FernWide": lambda: thing("FernWide", "fern_02", "fern_02_b", FERN, 1200, 330, 0.3, 1.1, flat=0.45),
    "FernTall": lambda: thing("FernTall", "fern_02", "fern_02_c", FERN, 1100, 300, 0.3, 1.25, flat=0.45),
    "FernSmall": lambda: thing("FernSmall", "fern_02", "fern_02_a", FERN, 560, 180, 0.3, 1.2, flat=0.45),
    "GrassDry": lambda: patch("GrassDry", 4, [(G1, "grass_medium_01_tall_a_LOD2", GRASS, 170, 5), (G1, "grass_medium_01_tall_b_LOD2", GRASS, 170, 4), (G1, "grass_medium_01_mid_b_LOD2", GRASS, 200, 3)],
                              [(G1, "grass_medium_01_tall_a_LOD2", GRASS, 60, 3)]),
    "GrassReed": lambda: patch("GrassReed", 9, [(G2, "grass_medium_02_c", REED, 300, 3), (G1, "grass_medium_01_tall_c_LOD2", GRASS, 170, 5)],
                               [(G2, "grass_medium_02_c", REED, 90, 2)]),
    "Herb": lambda: thing("Herb", "shrub_03", "shrub_03_a_LOD1", HERB, 500, 150, 0.4, 1.7, flat=0.4),
    "Weed": lambda: thing("Weed", "shrub_04", "shrub_04_c_LOD2", WEED, 700, 200, 0.4, 1.9, flat=0.4),
    "Stump": lambda: thing("Stump", "tree_stump_01", "tree_stump_01", STUMP, 1500, 260),
    "Log": lambda: thing("Log", "dead_tree_trunk", "dead_tree_trunk", LOG, 1300, 200, 0.0, 1.5),
    "RockA": lambda: thing("RockA", "rock_moss_set_01", "rock_moss_set_01_rock01", ROCK, 1300, 220),
    "RockB": lambda: thing("RockB", "rock_moss_set_01", "rock_moss_set_01_rock03", ROCK, 1100, 200),
    "RockC": lambda: thing("RockC", "rock_moss_set_01", "rock_moss_set_01_rock04", ROCK, 1200, 220),
    "Boulder": lambda: thing("Boulder", "boulder_01", "boulder_01_LOD3", BOULDER, 1100, 200),
    "Branches": lambda: thing("Branches", "dry_branches_medium_01", "dry_branches_medium_01_a", BRANCH, 900, 260, 0.0, 1.4),
}

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob)
    for job in ONLY or WORK:
        WORK[job]()
