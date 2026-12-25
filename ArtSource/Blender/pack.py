"""Prepares the Pack: the dogs of Old Pell, thirty-three years in the lake. A starved, wet body, and on it a real skull.

blender --background --factory-startup --python pack.py -- <download folder> <project folder> <preview folder>
FAST=1 leaves the pictures of the skin at a quarter of their size.

How they move, and the bones they move on, is the free "Husky" by Quaternius (CC0). Its body is only what this one is carved from.
The skull is a dire wolf's and the jaw that of a Mesocyon, both scanned by the Smithsonian's National Museum of Natural History (CC0).
<download folder>/pack holds Husky.glb, Skull.glb and Jaw.glb.
"""
import os
import sys

import bpy
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from monsters import *  # noqa: E402,F401,F403

FROM = os.path.join(DOWNLOADS, "pack")
SIZE = 0.405            # its back is at 74 cm
FAST = bool(os.environ.get("FAST"))
SKIN = 512 if FAST else 2048
NAPE = Vector((0, -1.555, 2.640))   # the back of its skull
HINGE = NAPE + Vector((0, -0.125, -0.040))  # of its jaw, as big as it was downloaded
SIDES = (".L", ".R")


# ---- what the skin is painted with ----

class Grain:
    """Soft noise in space: the same spot always has the same value, however the skin is cut open."""

    def __init__(self, seed):
        self.table = np.random.default_rng(seed).random((48, 48, 48)).astype(np.float32)

    def __call__(self, p):
        i = np.floor(p).astype(np.int64)
        f = p - i
        f = (f * f * (3 - 2 * f)).astype(np.float32)
        out = 0
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    w = (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * (f[..., 2] if dz else 1 - f[..., 2])
                    out = out + w * self.table[(i[..., 0] + dx) % 48, (i[..., 1] + dy) % 48, (i[..., 2] + dz) % 48]
        return out


def laid_out(ob, values, size):
    """What each spot of the picture is on the body: every value the corners have, spread over the faces. Also which spots are used at all."""
    ob.data.calc_loop_triangles()
    uv = np.empty(len(ob.data.loops) * 2, np.float32)
    ob.data.uv_layers[0].data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2) * size
    out, there = np.zeros((size, size, values.shape[1]), np.float32), np.zeros((size, size), bool)
    for t in ob.data.loop_triangles:
        a, b, c = uv[list(t.loops)]
        low, high = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 2, np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 3
        low, high = np.clip(low, 0, size), np.clip(high, 0, size)
        area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(area) < 1e-6 or (high <= low).any():
            continue
        ys, xs = np.mgrid[low[1]:high[1], low[0]:high[0]] + 0.5
        v = ((xs - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (ys - a[1])) / area
        w = ((b[0] - a[0]) * (ys - a[1]) - (xs - a[0]) * (b[1] - a[1])) / area
        u, room = 1 - v - w, 1.5 / math.sqrt(abs(area))
        inside = (u > -room) & (v > -room) & (w > -room)
        sure = (u >= 0) & (v >= 0) & (w >= 0)
        spot, known = out[low[1]:high[1], low[0]:high[0]], there[low[1]:high[1], low[0]:high[0]]
        inside &= sure | ~known
        i = t.vertices
        spot[inside] = (u[..., None] * values[i[0]] + v[..., None] * values[i[1]] + w[..., None] * values[i[2]])[inside]
        known |= inside
    return out, there


def ribs(p):
    """How far a rib stands out, 0 to 1, and how much of a rib cage there is at all."""
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    where = ease(-0.92, -0.70, y) * ease(0.36, 0.16, y) * ease(1.12, 1.26, z) * ease(1.90, 1.78, z) * ease(0.10, 0.20, np.abs(x))
    wave = 0.5 + 0.5 * np.cos((y + 0.42 * (z - 1.5)) / 0.142 * 2 * math.pi)
    return wave ** 1.6, where


def paint(ob, legs):
    size = SKIN
    me = ob.data
    n = len(me.vertices)
    co, no = np.empty(n * 3, np.float32), np.empty(n * 3, np.float32)
    me.vertices.foreach_get("co", co)
    me.vertices.foreach_get("normal", no)
    x, there = laid_out(ob, np.hstack([co.reshape(-1, 3), no.reshape(-1, 3), legs[:, None]]), size)
    p, normal, leg = x[..., :3], x[..., 3:6], ease(0.25, 0.75, x[..., 6])
    soft, small, tiny = Grain(1), Grain(2), Grain(3)

    def hair(grain, fine, long, bend):
        """Wet hair lies along the body, and down the legs."""
        q = p + bend * (np.dstack([soft(p * 6 + 9), soft(p * 6 + 21), soft(p * 6 + 33)]) - 0.5)
        along = grain(np.dstack([q[..., 0] * fine, q[..., 1] * long + q[..., 2] * long * 0.7, q[..., 2] * fine]))
        down = grain(np.dstack([q[..., 0] * fine, q[..., 1] * fine, q[..., 2] * long]))
        return along * (1 - leg) + down * leg

    clumps = 0.55 * hair(small, 26, 2.6, 0.10) + 0.45 * hair(small, 58, 5.0, 0.08)
    strands = 0.55 * hair(tiny, 120, 7, 0.06) + 0.45 * hair(small, 230, 11, 0.05)
    rib, cage = ribs(p)
    patches = soft(p * 3.1 + 5) * 0.65 + soft(p * 8.3 + 17) * 0.35
    y, z = p[..., 1], p[..., 2]
    # Bald where it is stretched over bone, and where the skull has come through.
    bare = np.clip(cage * rib * 0.55 + ease(0.52, 0.72, patches) * 0.95 + ease(-1.55, -1.80, y) * ease(2.2, 2.4, z) * 0.9, 0, 1)
    bare = ease(0.30, 0.75, bare + (strands - 0.5) * 0.9)
    muddy = np.clip(ease(0.62, 0.10, z) * 0.85 + ease(0.55, 0.75, soft(p * 4.7 + 40)) * 0.5, 0, 1) * ease(0.25, 0.65, clumps + 0.25)
    mud = read(os.path.join(DOWNLOADS, "tex", "brown_mud_03_colour.jpg"), 1024)[..., :3]
    pick = (np.dstack([(p[..., 1] + p[..., 0]) * 0.9, p[..., 2] * 0.9]) % 1.0 * 1023).astype(int)
    dirt = mud[pick[..., 1], pick[..., 0]] * 0.55

    shade = np.clip(0.20 + 1.15 * ease(0.30, 0.78, clumps) * (0.45 + 0.75 * strands), 0, 1.4)
    fur = shade[..., None] * np.array((0.215, 0.190, 0.160), np.float32) + np.array((0.022, 0.021, 0.020), np.float32)
    fur *= (0.75 + 0.5 * soft(p * 2.2 + 60))[..., None]
    skin = np.array((0.47, 0.45, 0.385), np.float32) * (0.70 + 0.45 * tiny(p * 60)[..., None]) * (0.75 + 0.5 * small(p * 14 + 3)[..., None])
    veins = ease(0.030, 0.0, np.abs(small(p * 9 + 70) - 0.5)) * 0.35
    skin = skin * (1 - veins[..., None] * np.array((0.7, 0.45, 0.4), np.float32))
    out = between(fur, skin, bare * 0.85)
    out = between(out, dirt, muddy)
    out *= (1 - 0.55 * cage * (1 - rib) ** 2)[..., None]                                   # between the ribs
    out *= (0.55 + 0.45 * ease(-1.0, 0.1, normal[..., 2]))[..., None]                     # under the belly
    write("Hound_Skin", spread(np.clip(out, 0, 1), there, 10))

    height = (clumps * 1.9 + strands * 1.5) * (1 - bare * 0.85) + cage * rib * 5.0 + bare * tiny(p * 70) * 0.35 + bare * -0.6
    height = spread(height[..., None], there, 10)[..., 0]
    k = size / 2048 * 1.7
    dx, dy = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * k, (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * k
    bumps_ = np.dstack([-dx, -dy, np.ones_like(dx)])
    bumps_ /= np.linalg.norm(bumps_, axis=2, keepdims=True)
    write("Hound_Skin_Normal", spread(bumps_ * 0.5 + 0.5, there, 10))


# ---- the body ----

def through_the_neck(y):
    """How high the middle of its neck is, that far forward."""
    return float(np.interp(-y, (0.92, 1.25, 1.42, 1.58, 1.76), (1.66, 1.92, 2.14, 2.40, 2.62)))


def starve(p, held):
    """The dog it was carved from is well fed. This one has not eaten for thirty-three years. `held`: which bones carry the spot."""
    x, y, z = p
    leg = sum(w for n, w in held if "Leg" in n or n.startswith(("FF", "IK")))
    tail = sum(w for n, w in held if n.startswith("Tail"))
    neck = sum(w for n, w in held if n.startswith("Neck"))
    trunk = max(0.0, 1 - leg - tail - neck)
    s = lambda a, b, v: float(ease(a, b, v))  # noqa: E731
    # The belly goes up behind the ribs, and in at the flanks.
    loin = s(-0.15, 0.35, y) * s(1.0, 0.62, y)
    low = s(1.78, 1.25, z)
    z += trunk * loin * low * 0.215
    x *= 1 - trunk * (0.30 * loin + 0.12) * s(1.95, 1.65, z)
    # A deep, narrow chest that ends in a keel.
    chest = s(-1.05, -0.7, y) * s(0.15, -0.35, y)
    z -= trunk * chest * low * 0.085
    x *= 1 - trunk * chest * low * 0.22
    # A back like the roof of a tent, with every bone of it to be seen, and the hips.
    ridge = s(0.17, 0.0, abs(x)) * s(1.62, 1.80, z) * (1 - tail) * (1 - neck * 0.6)
    z += ridge * (0.030 + 0.022 * math.cos(y / 0.118 * 2 * math.pi)) if y > -1.2 else 0
    z += trunk * 0.050 * math.exp(-((abs(x) - 0.17) ** 2 / 0.005 + (y - 0.52) ** 2 / 0.018)) * s(1.6, 1.75, z)
    z += trunk * 0.055 * math.exp(-((abs(x) - 0.13) ** 2 / 0.006 + (y + 0.86) ** 2 / 0.02)) * s(1.6, 1.75, z)
    # Its neck is all sinew.
    if neck > 0:
        on = through_the_neck(y)
        x *= 1 - neck * 0.40
        z = on + (z - on) * (1 - neck * 0.34)
    # Small paws, all bone.
    paw = sum(w for n, w in held if n.startswith(("FF", "IK")))
    if paw > 0:
        side = math.copysign(0.374 if y > 0 else 0.297, x)
        x = side + (x - side) * (1 - 0.30 * paw)
        z *= 1 - 0.16 * paw
    return Vector((x, y, z)), leg, tail


def thin(p, a, b, k, joints=0.75):
    """Nearer to the line from a to b."""
    way = b - a
    t = max(0.0, min(1.0, (p - a).dot(way) / way.length_squared))
    on = a + way * t
    knuckle = 1 - 0.55 * math.sin(math.pi * t)  # at both ends the joints stay as thick as they were
    return on + (p - on) * (1 - k * (1 - knuckle * joints))


def body(ob, rest):
    """One skin without a head, made rounder, then starved."""
    me = ob.data
    names = {g.index: g.name for g in ob.vertex_groups}
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0015)
    held = bm.verts.layers.deform.verify()

    def of(v, *starts):
        return sum(w for g, w in v[held].items() if names.get(g, "").startswith(starts))
    head = [v for v in bm.verts if of(v, "Head", "Ear") > 0.5 or v.co.y < -1.80 and v.co.z > 2.2 or v.co.z > 2.78 and v.co.y < -1.5]
    bmesh.ops.delete(bm, geom=head, context="VERTS")
    # Eyes and whatever else lay loose in it.
    left, islands = set(bm.verts), []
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
    print("[pack] pieces:", [len(i) for i in islands][:12])
    for isle in islands[1:]:
        bmesh.ops.delete(bm, geom=list(isle), context="VERTS")
    bmesh.ops.join_triangles(bm, faces=bm.faces, angle_face_threshold=1.0, angle_shape_threshold=1.2, cmp_seam=False, cmp_sharp=False, cmp_uvs=False, cmp_vcols=False, cmp_materials=False)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    only([ob], ob)
    smooth = ob.modifiers.new("Rounder", "SUBSURF")
    smooth.levels, smooth.boundary_smooth = 1, "ALL"
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    lines = {}
    for s in SIDES:
        at = lambda n: rest[n + s]  # noqa: E731
        lines.update({"FrontUpperLeg" + s: (at("FrontUpperLeg"), at("FrontLowerLeg"), 0.34), "FrontLowerLeg" + s: (at("FrontLowerLeg"), at("IKFrontLeg"), 0.50), "BackLeg" + s: (at("BackLeg"), at("BackUpperLeg"), 0.26),
                      "BackUpperLeg" + s: (at("BackUpperLeg"), at("BackLowerLeg"), 0.38), "BackLowerLeg" + s: (at("BackLowerLeg"), at("IKBackLeg"), 0.46)})
    tails = {"Tail%d" % i: (rest["Tail%d" % i], rest["Tail%d" % (i + 1)], 0.62) for i in range(1, 6)}
    lines.update({n: (a, b, k) for n, (a, b, k) in tails.items()})
    lines["Tail6"] = (rest["Tail6"], rest["Tail6"] + (rest["Tail6"] - rest["Tail5"]), 0.6)
    legs = np.zeros(len(me.vertices), np.float32)
    for v in me.vertices:
        its = [(names[g.group], g.weight) for g in v.groups if g.weight > 0]
        total = sum(w for _, w in its) or 1
        its = [(n, w / total) for n, w in its]
        new, leg, tail = starve(v.co, its)
        moved = Vector()
        rest_ = 1.0
        for n, w in its:
            if n in lines:
                a, b, k = lines[n]
                moved += thin(new, a, b, k, 0.0 if n.startswith("Tail") else 0.75) * w
                rest_ -= w
        v.co = moved + new * max(rest_, 0)
        legs[v.index] = min(1, leg + tail)
    for f in me.polygons:
        f.use_smooth = True
    me.update()
    return legs


# ---- the skull ----

def scanned(path, faces, name, corner, picture_, size):
    """A scan with fewer faces, its picture put into one corner of a common one."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    ob = next(o for o in new if o.type == "MESH")
    world = ob.matrix_world.copy()
    ob.parent = None
    ob.data.transform(world)
    ob.matrix_world = Matrix()
    for o in new:
        if o is not ob:
            bpy.data.objects.remove(o)
    only([ob], ob)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bm.to_mesh(ob.data)
    bm.free()
    mat = ob.data.materials[0]
    maps = {}
    for link in mat.node_tree.links:
        if link.from_node.type == "TEX_IMAGE":
            maps["normal" if link.to_node.type == "NORMAL_MAP" else link.to_socket.name] = link.from_node.image
        elif link.from_node.type == "NORMAL_MAP":
            for l2 in mat.node_tree.links:
                if l2.to_node == link.from_node and l2.from_node.type == "TEX_IMAGE":
                    maps["normal"] = l2.from_node.image
    print("[pack] %s: %d faces, pictures %s" % (name, len(ob.data.polygons), {k: v.size[:] for k, v in maps.items()}))
    for kind, sheet in picture_.items():
        im = maps.get("Base Color" if kind == "colour" else "normal")
        if im is None:
            continue
        im = im.copy()
        im.colorspace_settings.name = "Non-Color"
        im.scale(size, size)
        x = np.empty(size * size * 4, np.float32)
        im.pixels.foreach_get(x)
        sheet[:size, corner * size:(corner + 1) * size] = x.reshape(size, size, 4)[..., :3]
    fewer = ob.modifiers.new("Fewer", "DECIMATE")
    fewer.ratio = faces / len(ob.data.polygons)
    bpy.ops.object.modifier_apply(modifier=fewer.name)
    for d in ob.data.uv_layers[0].data:
        d.uv = ((d.uv[0] % 1.0001 + corner) / 2, d.uv[1] % 1.0001)
    ob.data.materials.clear()
    ob.name = ob.data.name = name
    for f in ob.data.polygons:
        f.use_smooth = True
    return ob


def straight(ob):
    """The scan lies at an angle. Its longest way becomes forward, and the line along the top of it, up."""
    p = np.array([v.co[:] for v in ob.data.vertices])
    p -= p.mean(0)
    _, _, axes = np.linalg.svd(p, full_matrices=False)
    ahead = axes[0] * (1 if axes[0][0] > 0 else -1)          # its teeth point to +x in the scan
    side = axes[1] if abs(axes[1][2]) < abs(axes[2][2]) else axes[2]
    side = side - ahead * side.dot(ahead)
    side /= np.linalg.norm(side)
    up = np.cross(ahead, side)
    if up[2] < 0:
        side, up = -side, -up
    turned = np.stack([p @ -side * 1.0, -(p @ ahead), p @ up], 1)   # forward is -y
    if np.linalg.det(np.stack([-side, -ahead, up])) < 0:
        turned[:, 0] *= -1
    for v, q in zip(ob.data.vertices, turned):
        v.co = q
    ob.data.update()
    return turned.min(0), turned.max(0)


def head(rest):
    """Skull and jaw, where the head of the dog was."""
    size = 512 if FAST else 1024
    pictures = {"colour": np.full((size, size * 2, 3), 0.2, np.float32), "normal": np.full((size, size * 2, 3), (0.5, 0.5, 1.0), np.float32)}
    skull = scanned(os.path.join(FROM, "Skull.glb"), 5200, "Skull", 0, pictures, size)
    low, high = straight(skull)
    print("[pack] the skull is", (high - low).round(3))
    k = 0.300 / SIZE / (high[1] - low[1])
    tilt = Matrix.Rotation(math.radians(float(os.environ.get("TILT", 13))), 4, "X")
    skull.data.transform(tilt @ Matrix.Scale(k, 4))
    back = max(v.co.y for v in skull.data.vertices)
    skull.data.transform(Matrix.Translation(NAPE - Vector((0, back, 0))))

    jaw = scanned(os.path.join(FROM, "Jaw.glb"), 1500, "Jaw", 1, pictures, size)
    # Its teeth are at -x and up is z. Forward is to be -y, and its hinge the middle.
    jaw.data.transform(Matrix.Rotation(math.radians(90), 4, "Z"))
    p = [v.co for v in jaw.data.vertices]
    long = max(v.y for v in p) - min(v.y for v in p)
    j = 0.232 / SIZE / long
    jaw.data.transform(Matrix.Scale(j, 4))
    end = max(jaw.data.vertices, key=lambda v: v.co.y - 0.2 * v.co.z).co.y
    hinge = max((v.co for v in jaw.data.vertices if v.co.y > end - 0.12), key=lambda c: c.y + c.z * 0.5).copy()
    bm = bmesh.new()
    bm.from_mesh(jaw.data)
    middle = sum(v.co.x for v in bm.verts) / len(bm.verts)
    spread_ = Matrix.Rotation(math.radians(-9.5), 4, "Z")      # the two halves meet at the chin
    chin = min(v.co.y for v in bm.verts)
    for v in bm.verts:
        c = spread_ @ Vector((v.co.x - middle, v.co.y - chin, v.co.z))
        v.co = Vector((c.x + 0.022, c.y + chin, c.z))
    twin = bmesh.ops.duplicate(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:])["geom"]
    verts = [g for g in twin if isinstance(g, bmesh.types.BMVert)]
    for v in verts:
        v.co.x *= -1
    bmesh.ops.reverse_faces(bm, faces=[g for g in twin if isinstance(g, bmesh.types.BMFace)])
    bm.to_mesh(jaw.data)
    bm.free()
    jaw.data.transform(Matrix.Translation(HINGE - Vector((0, hinge.y, hinge.z))))

    bone = pictures["colour"]
    light = grey(bone)
    # From the brown of a cave to the grey of a lake: paler, with green in the hollows.
    pale = np.clip(light / 0.20, 0, 2.2)[..., None] ** 0.85 * np.array((0.43, 0.405, 0.335), np.float32)
    green = ease(0.17, 0.05, light)[..., None] * np.array((0.03, 0.05, 0.02), np.float32)
    write("Hound_Bone", np.clip(pale * 0.86 + bone * 0.25 + green, 0, 0.92))
    write("Hound_Bone_Normal", pictures["normal"])

    # Something is still behind its eyes.
    eyes = []
    for s in (-1, 1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=0.0095 / SIZE, location=(s * 0.034 / SIZE, NAPE.y - 0.146 / SIZE, NAPE.z + 0.020 / SIZE))
        eyes.append(bpy.context.view_layer.objects.active)
    return skull, jaw, eyes


def add_bone(arm, name, parent, at):
    only([arm], arm)
    bpy.ops.object.mode_set(mode="EDIT")
    b = arm.data.edit_bones.new(name)
    back = arm.matrix_world.inverted()
    b.head, b.tail = back @ at, back @ (at + Vector((0, -0.2, 0)))
    b.parent = arm.data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")


# ---- what they do ----

def takes(beast):
    def at(action, frame):
        for b in beast.arm.pose.bones:  # what an action does not mention would stay as the last one left it
            b.matrix_basis.identity()
        return beast.at(action, frame)

    tail = {"Tail1": (-88, 0, 0), "Tail2": (-22, 0, 0), "Tail3": (-4, 0, 0), "Tail4": (10, 0, 0)}

    def worn(pose, wag=0.0, jaw=0.0, **more):
        """Tail between the legs, jaw hanging."""
        turns = {n: (a[0], a[1], wag * (i + 1)) for i, (n, a) in enumerate(tail.items())}
        turns["Jaw"] = (jaw, 0, 0)
        for n, a in more.items():
            turns[n.replace("_", ".")] = a
        return beast.nudged(pose, turns)

    stand = at("Attack", 0)
    wave = lambda t, k=1, o=0.0: math.sin(2 * math.pi * (t * k + o))  # noqa: E731
    count = round(4.0 * RATE)
    beast.takes["Idle"] = [worn(stand, 2 * wave(i / count), 7 + 3 * wave(i / count, 2), Neck1=(16 + 1.5 * wave(i / count, 2), 0, 0), Neck2=(10, 0, 4 * wave(i / count)), Neck3=(-8, 0, 5 * wave(i / count, 1, 0.1)))
                           for i in range(count + 1)]
    # Nose to the sky, and a mouth as wide as it goes.
    count = round(2.6 * RATE)
    howl = []
    for i in range(count + 1):
        t = i / count
        up = float(ease(0, 0.22, t) * ease(1.0, 0.80, t))
        howl.append(worn(stand, 0, 6 + 24 * float(ease(0.12, 0.30, t) * ease(0.92, 0.76, t)) + 2 * wave(t, 9) * up, Neck1=(16 - 38 * up, 0, 0), Neck2=(10 - 34 * up, 0, 0), Neck3=(-8 - 22 * up, 0, 0), Head=(-12 * up, 0, 1.5 * wave(t, 3) * up)))
    beast.takes["Howl"] = howl
    run = [at("Gallop", f) for f in seconds(0, 13, 0.44)]
    beast.takes["Run"] = [worn(p, 0, 9 + 6 * wave(i / (len(run) - 1)), Tail1=(-56, 0, 0), Neck1=(8, 0, 0)) for i, p in enumerate(run)]
    walk = [at("Walk", f) for f in seconds(0, 25, 0.9)]
    beast.takes["Walk"] = [worn(p, 0, 6, Neck1=(14, 0, 0), Neck2=(8, 0, 0)) for p in walk]
    # Low before it springs: the legs fold, the head comes down, and it shows its teeth.
    legs = [("FrontUpperLeg", "FrontLowerLeg", "IKFrontLeg"), ("BackUpperLeg", "BackLowerLeg", "IKBackLeg")]

    def crouched(share, shake=0.0):
        low = worn(stand, 0, 4 + 14 * share, Neck1=(16 + 20 * share, 0, 0), Neck2=(10 + 12 * share, 0, 0), Neck3=(-8 - 16 * share, 0, shake), Head=(-10 * share, 0, shake))
        down = Matrix.Translation(Vector((0, 0.05 * share, -0.155 * share)))
        feet = {l[2] + s: stand[l[2] + s] for l in legs for s in SIDES}
        moved = beast.standing(low, Vector((0, 0.05 * share, -0.155 * share)))
        for l in legs:
            for s in SIDES:
                limb = tuple(n + s for n in l)
                moved = beast.reached(moved, limb, feet[limb[2]].translation, turn(feet[limb[2]]), slack=0.02)
        return moved
    count = round(0.55 * RATE)
    beast.takes["Crouch"] = [crouched(float(ease(0, 0.6, i / count)), 1.5 * wave(i / count, 5) * (i / count)) for i in range(count + 1)]
    leap = [at("Gallop_Jump", f) for f in seconds(4, 19, 0.52)]
    first = crouched(1.0)
    leap = [beast.mixed(first, p, min(1, i / 4)) if i < 4 else p for i, p in enumerate(leap)]
    beast.takes["Leap"] = [worn(p, 0, 10 + 26 * float(ease(0.0, 0.35, i / (len(leap) - 1)) * ease(1.05, 0.72, i / (len(leap) - 1)))) if i >= 4 else p for i, p in enumerate(leap)]
    # It has got hold of something, and shakes it.
    count = round(0.7 * RATE)
    beast.takes["Hold"] = [beast.nudged(crouched(0.45), {"Neck1": (0, 0, 15 * wave(i / count, 2)), "Neck2": (0, 6 * wave(i / count, 2, 0.1), 13 * wave(i / count, 2, 0.06)), "Head": (4 * wave(i / count, 4), 12 * wave(i / count, 2, 0.12), 0),
                                                         "Torso2": (0, 0, 5 * wave(i / count, 2, -0.08))}) for i in range(count + 1)]
    fall = [worn(at("Death", f), 0, 8, Tail1=(-20, 0, 0)) for f in eased(seconds(0, 25, 0.75))]
    lies = fall[-1]
    # On its side, paddling, and up again.
    down = [worn(at("Death", f), 0, 8, Tail1=(-20, 0, 0)) for f in eased(seconds(6, 25, 0.36))]
    count = round(0.75 * RATE)
    paddle = [beast.nudged(lies, {**{"FrontUpperLeg" + s: (26 * wave(i / count, 2, 0.3 * k), 0, 0) for k, s in enumerate(SIDES)}, **{"FrontLowerLeg" + s: (-22 * wave(i / count, 2, 0.3 * k + 0.12), 0, 0) for k, s in enumerate(SIDES)},
                                  **{"BackUpperLeg" + s: (22 * wave(i / count, 2, 0.5 + 0.3 * k), 0, 0) for k, s in enumerate(SIDES)}, "Neck1": (-9 * wave(i / count, 1), 0, 0), "Neck2": (-8 * wave(i / count, 2), 0, 0), "Jaw": (8 + 8 * wave(i / count, 3), 0, 0)}) for i in range(1, count)]
    up = [worn(at("Death", f), 0, 8, Tail1=(-20, 0, 0)) for f in eased(seconds(25, 2, 0.45))]
    beast.takes["Sprawl"] = down + paddle + up[1:]
    beast.takes["Die"] = fall + [lies] * 8
    for name in ("Run", "Walk"):
        foot = [p["FF.L"].translation.y for p in beast.takes[name]]
        z = [p["FF.L"].translation.z for p in beast.takes[name]]
        floor = [i for i, h in enumerate(z) if h < min(z) + 0.03]
        print("[pack] %s: a fore foot sweeps %.2f m, and is down for %d of %d frames" % (name, max(foot) - min(foot), len(floor), len(foot)))
    return stand


def dog():
    new_file()
    bpy.ops.import_scene.gltf(filepath=os.path.join(FROM, "Husky.glb"))
    bpy.context.scene.render.fps = 24
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    ob = bpy.data.objects["Cube"]
    world = arm.matrix_world.copy()
    top = arm.parent
    for o in list(bpy.data.objects):
        if o not in (arm, ob):
            bpy.data.objects.remove(o)
    arm.matrix_world = world
    for m in list(ob.modifiers):
        ob.modifiers.remove(m)
    to = ob.matrix_world.copy()
    ob.parent = None
    ob.data.transform(to)
    ob.matrix_world = Matrix()
    add_bone(arm, "Jaw", "Head", HINGE)
    parents = {}
    for s in SIDES:
        parents.update({"IKFrontLeg" + s: "FrontLowerLeg" + s, "IKBackLeg" + s: "BackLowerLeg" + s})
    beast = Beast(arm, [ob], SIZE, lambda n: not n.startswith(("Pole", "Ear")), parents)
    rest = {n: m.translation / SIZE for n, m in beast.rest.items()}
    legs = body(ob, rest)
    skull, jaw, eyes = head(rest)

    # The skin ends in rags round the back of the skull.
    me = ob.data
    count = {}
    for f in me.polygons:
        for k in f.edge_keys:
            count[k] = count.get(k, 0) + 1
    edge = {i for k, c in count.items() if c == 1 for i in k}
    tree = BVHTree.FromPolygons([v.co for v in skull.data.vertices], [tuple(p.vertices) for p in skull.data.polygons])
    dice = np.random.default_rng(3)
    for i in edge:
        near, normal, _, far = tree.find_nearest(me.vertices[i].co)
        if near is not None and far < 0.5:
            me.vertices[i].co = me.vertices[i].co.lerp(near + normal * 0.012, 0.88) + Vector((0, -0.07 * dice.random(), 0))
    print("[pack] %d spots round its neck" % len(edge))
    only([ob], ob)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.006, area_weight=0.4)
    bpy.ops.object.mode_set(mode="OBJECT")
    paint(ob, legs)

    pic = lambda n: os.path.join(MONSTERS, n)  # noqa: E731
    ob.data.materials.append(material("Hound_Skin", pic("Hound_Skin.jpg"), 0.58, pic("Hound_Skin_Normal.jpg")))
    bone = material("Hound_Bone", pic("Hound_Bone.jpg"), 0.5, pic("Hound_Bone_Normal.jpg"))
    eye = material("Hound_Eyes", glow=(0.45, 0.8, 0.55))
    for o, b, m in [(skull, "Head", bone), (jaw, "Jaw", bone)] + [(e, "Head", eye) for e in eyes]:
        o.vertex_groups.new(name=b).add(range(len(o.data.vertices)), 1, "REPLACE")
        o.data.materials.append(m)
        for layer in o.data.uv_layers:
            layer.name = ob.data.uv_layers[0].name
    only([ob, skull, jaw] + eyes, ob)
    bpy.ops.object.join()
    ob.data.transform(Matrix.Scale(SIZE, 4))
    ob.name = ob.data.name = "Hound"

    stand = takes(beast)
    rig = beast.build("Rig")
    dress(ob, set(beast.names), lambda n: "Neck3" if n.startswith("Ear") else "Body", rig)

    weeds = Weeds(ob, beast.rest, [beast.takes["Idle"][0]], 7)
    skin = {v for f in ob.data.polygons if f.material_index == 0 for v in f.vertices}
    ok = set(skin)
    spots = lambda *a, **k: [i for i in weeds.spots(*a, **k) if i in ok]  # noqa: E731
    for i in spots({"Neck1", "Neck2", "Neck3"}, 34, lambda p, n: n.z < 0.55, 0.035):
        weeds.hang(i, 0.07 + 0.11 * weeds.dice.random(), 0.075, 0.08, 3)
    for i in spots({"Torso2", "Torso3", "Torso", "FrontShoulder.L", "FrontShoulder.R"}, 26, lambda p, n: n.z < 0.1, 0.05):
        weeds.hang(i, 0.05 + 0.10 * weeds.dice.random(), 0.07, 0.08, 3)
    for i in spots({"Tail2", "Tail3", "Tail4", "Tail5", "Tail6"}, 16, apart=0.03):
        weeds.hang(i, 0.06 + 0.09 * weeds.dice.random(), 0.05, 0.05, 2)
    for i in spots({"Torso", "Back"}, 7, lambda p, n: n.z > 0.5, 0.10):
        weeds.hang(i, 0.16 + 0.18 * weeds.dice.random(), 0.10, 0.35, 4)
    weeds.add_to(material("Weed", pic("Weed.png"), 0.45))
    deliver(rig, ob, "Hound", weeds=weeds)
    tall = lambda b: max(p.z for p in (v.co for v in ob.data.vertices))  # noqa: E731
    print("[pack] it is %.2f m tall" % tall(0))
    photographs(rig, ob, "Hound", [("Idle", 0, (0, -0.1, 0.45), 1.35, 3.1), ("Idle", 0, (0, -0.55, 0.85), 0.55, 1.5), ("Howl", 38, (0, -0.2, 0.6), 1.2, 3.1), ("Crouch", 16, (0, -0.2, 0.4), 0.9, 2.8), ("Leap", 9, (0, -0.2, 0.6), 1.2, 3.1), ("Hold", 4, (0, -0.4, 0.5), 0.5, 2.2),
                                   ("Sprawl", 22, (0, 0, 0.3), 1.0, 3.1), ("Die", 28, (0, 0, 0.3), 1.0, 3.1)] + [("Run", f, (0, 0, 0.5), 1.5, 3.1) for f in (0, 3, 6, 10)] + [("Walk", f, (0, 0, 0.5), 1.5, 3.1) for f in (0, 8, 14, 20)])
    if not FAST:
        keep_blend("Hound")


if __name__ == "__main__":
    os.makedirs(PREVIEWS, exist_ok=True)
    dog()
