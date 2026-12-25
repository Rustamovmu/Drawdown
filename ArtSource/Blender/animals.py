"""Prepares the animals of the woods: a buck, a doe, a fox and a crow. Nothing of the lake is in them.

blender --background --factory-startup --python animals.py -- <download folder> <project folder> <preview folder>
PART=Deer, Fox or Crow does only that one. FAST=1 leaves the pictures of the skins at a quarter of their size.

The deer is "Old Deer (Male)" by Čestmír Dammer (CC0), the same one the stag at the bend was made of: here it is what it was, with antlers
of a size a deer can carry, and once more without any. The fox is the free "Fox" by Quaternius (CC0), made rounder. Both have new coats,
painted hair by hair where it lies on the body. The crow is made here from nothing.
<download folder>/monsters/deer holds deer1.blend and its pictures, <download folder>/animals holds Fox.glb.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import monsters  # noqa: E402
from pack import *  # noqa: E402,F401,F403

ANIMALS = monsters.MONSTERS = os.path.join(PROJECT, "Assets", "_Project", "Art", "Animals")
os.makedirs(ANIMALS, exist_ok=True)
FINE = 512 if FAST else 2048
TINES = 0.60    # of what the old deer carries
STEP = 1.60     # metres in one round of its walk, as big as the stag
WHITE = np.array((0.80, 0.765, 0.70), np.float32)


# ---- coats ----

def part_of(ob, slots):
    """Only the faces with these materials, as a mesh of their own."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index not in slots], context="FACES")
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me)
    bm.free()
    it = bpy.data.objects.new("part", me)
    bpy.context.scene.collection.objects.link(it)
    return it


class Coat:
    """Where every spot of a picture lies on the animal, and hair that lies the way it grows there."""

    def __init__(self, ob, slots, size, scale, leg):
        it = part_of(ob, slots)
        me = it.data
        n = len(me.vertices)
        co, no = np.empty(n * 3, np.float32), np.empty(n * 3, np.float32)
        me.vertices.foreach_get("co", co)
        me.vertices.foreach_get("normal", no)
        co = co.reshape(-1, 3)
        x, self.there = laid_out(it, np.hstack([co, no.reshape(-1, 3)]), size)
        bpy.data.objects.remove(it)
        self.size, self.p, self.n = size, x[..., :3], x[..., 3:6]
        self.x, self.y, self.z = (self.p[..., i] for i in range(3))
        self.q = self.p * scale  # hair is as thick on a small animal as on a big one
        self.leg = leg(self.p)
        self.soft, self.small, self.tiny = Grain(1), Grain(2), Grain(3)
        self.clumps = 0.45 * self.hair(self.small, 46, 8, 0.05) + 0.55 * self.hair(self.small, 96, 13, 0.035)
        self.strands = 0.6 * self.hair(self.tiny, 230, 20, 0.02) + 0.4 * self.hair(self.small, 390, 30, 0.012)

    def hair(self, grain, fine, long, bend):
        s = self.soft
        q = self.q + bend * (np.dstack([s(self.q * 6 + 9), s(self.q * 6 + 21), s(self.q * 6 + 33)]) - 0.5)
        along = grain(np.dstack([q[..., 0] * fine, q[..., 1] * long + q[..., 2] * long * 0.7, q[..., 2] * fine]))
        down = grain(np.dstack([q[..., 0] * fine, q[..., 1] * fine, q[..., 2] * long]))
        return along * (1 - self.leg) + down * self.leg

    def rough(self, times, off=0):
        """Edges between two colours are never straight."""
        return self.soft(self.q * times + off) - 0.5

    def save(self, name, colour, bald=None, bumps=1.0, more=None):
        light = 0.66 + 0.26 * ease(0.20, 0.80, self.clumps) + 0.34 * (self.strands - 0.35) + 0.16 * (self.soft(self.q * 2.3 + 60) - 0.5)
        if bald is not None:
            light = light * (1 - bald) + bald * (0.85 + 0.3 * self.small(self.q * 40))
        light *= 0.72 + 0.28 * ease(-1.0, -0.1, self.n[..., 2])
        write(name, spread(np.clip(colour * light[..., None] * 1.12, 0, 1), self.there, 10), 92)
        height = self.clumps * 0.9 + self.strands * 1.5
        if bald is not None:
            height = height * (1 - bald) + bald * self.tiny(self.q * 70) * 0.4
        height = spread(height[..., None], self.there, 10)[..., 0]
        k = self.size / 2048 * 1.5 * bumps
        dx, dy = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * k, (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * k
        n = np.dstack([-dx, -dy, np.ones_like(dx)])
        n = n / np.linalg.norm(n, axis=2, keepdims=True) * 0.5 + 0.5
        write(name + "_Normal", spread(n if more is None else carved(n, more), self.there, 10), 92)


def over(colour, other, share):
    return between(colour, np.broadcast_to(np.asarray(other, np.float32), colour.shape), np.clip(share, 0, 1))


# ---- the deer ----

def paint_deer(ob, rest):
    """The grey-brown coat of October: dark along the back, white at the throat, under the belly and behind."""
    pics = os.path.join(DOWNLOADS, "monsters", "deer", "pics")
    slots = {s.material.name.split(".")[0]: i for i, s in enumerate(ob.material_slots)}
    knee = rest["Frontleg_L.001"].translation.z
    c = Coat(ob, {slots["Body"]}, FINE, 1.0, lambda p: ease(knee * 1.45, knee * 1.15, p[..., 2]))
    chest, hip, nape = rest["Frontleg_L"].translation, rest["Hip"].translation, rest["Head"].translation
    top = rest["Backbone"].translation.z
    colour = np.broadcast_to(np.array((0.455, 0.365, 0.275), np.float32), c.p.shape).copy()
    colour = over(colour, (0.300, 0.235, 0.175), ease(top - 0.18, top + 0.10, c.z + 0.10 * c.rough(5)) * ease(0.2, 0.9, c.n[..., 2]) * 0.9)
    colour = over(colour, (0.385, 0.315, 0.245), ease(chest.y + 0.15, nape.y, c.y) * 0.0 + ease(chest.y, nape.y, c.y) * 0.8)
    belly = ease(-0.25, -0.75, c.n[..., 2] + 0.35 * c.rough(7, 3)) * ease(knee * 1.05, knee * 1.5, c.z)
    colour = over(colour, WHITE, belly * 0.85)
    throat = ease(0.10, 0.045, np.abs(c.x) + 0.05 * c.rough(9)) * ease(-0.05, -0.6, c.n[..., 1] + c.n[..., 2] * 0.6) * ease(nape.y + 0.42, nape.y + 0.22, c.y) * ease(nape.z - 0.55, nape.z - 0.30, c.z)
    colour = over(colour, WHITE, throat)
    behind = ease(0.25, 0.75, c.n[..., 1]) * ease(0.20, 0.10, np.abs(c.x) + 0.06 * c.rough(8, 5)) * ease(hip.z - 0.52, hip.z - 0.30, c.z) * ease(hip.z + 0.06, hip.z - 0.06, c.z)
    colour = over(colour, WHITE, behind * 0.95)
    inside = ease(0.30, 0.80, -c.n[..., 0] * np.sign(c.x)) * ease(knee * 0.8, knee * 1.3, c.z) * ease(top - 0.25, top - 0.45, c.z)
    colour = over(colour, (0.66, 0.60, 0.51), inside * 0.7)
    colour = over(colour, (0.36, 0.275, 0.20), ease(knee * 0.9, knee * 0.55, c.z) * 0.6)
    hoofs = ease(0.115, 0.085, c.z)
    colour = over(colour, (0.07, 0.062, 0.055), hoofs)
    c.save("Deer_Body", colour, hoofs, more=upright(read(os.path.join(pics, "deer-body-normal.png"), FINE)[..., :3]))

    # The head keeps what the painter saw: lids, nostrils and the folds of the ears.
    h = Coat(ob, {slots["Head"]}, FINE // 2, 1.6, lambda p: np.zeros(p.shape[:2], np.float32))
    was = read(os.path.join(pics, "head.png"), FINE // 2)[..., :3]
    known = was.max(2) > 0.03
    seen = grey(spread(was, known, 20))
    share = np.clip(seen / np.median(seen[known]), 0.12, 1.9)
    nose, eye = min(v.co.y for v in ob.data.vertices if v.groups and abs(v.co.x) < 0.08), nape
    long = nape.y - nose
    s = np.clip((nape.y - h.y) / long, 0, 1)  # 0 at the back of the head, 1 at the tip of its nose
    colour = np.broadcast_to(np.array((0.42, 0.335, 0.25), np.float32), h.p.shape).copy()
    colour = over(colour, (0.27, 0.205, 0.15), ease(0.5, 0.95, h.n[..., 2]) * ease(0.95, 0.4, s))
    colour = over(colour, WHITE, ease(-0.1, -0.7, h.n[..., 2] + 0.3 * h.rough(9)) * ease(1.0, 0.9, s) * 0.9)
    colour = over(colour, WHITE, ease(0.80, 0.86, s + 0.03 * h.rough(12)) * ease(0.94, 0.90, s) * 0.75)
    ears = ease(0.10, 0.16, np.abs(h.x)) * ease(-0.1, -0.5, h.n[..., 1])
    colour = over(colour, (0.62, 0.55, 0.49), ears * 0.8)
    tip = ease(0.925, 0.955, s)
    colour = over(colour, (0.055, 0.050, 0.050), tip)
    colour = colour * between(np.ones_like(colour), np.repeat(share[..., None], 3, 2), np.full(share.shape, 0.62, np.float32))
    h.save("Deer_Head", colour, tip, 0.8, upright(read(os.path.join(pics, "deer-head-normal.png"), FINE // 2)[..., :3]))

    x = read(os.path.join(pics, "deer-antlers.png"), 1024)[..., :3]
    there = ~((x[..., 0] > 0.7) & (x[..., 1] > 0.6) & (x[..., 2] < 0.55))
    for _ in range(2):
        there &= np.roll(there, 1, 0) & np.roll(there, -1, 0) & np.roll(there, 1, 1) & np.roll(there, -1, 1)
    x = grey(spread(x, there, 30))[..., None]
    write("Deer_Antlers", np.clip(x * np.array((1.02, 0.86, 0.64), np.float32) * (0.62 + 0.55 * clouds(1024, 4)[..., None]), 0, 1))
    write("Deer_Antlers_Normal", upright(read(os.path.join(pics, "deer-antlers-normal.png"), 1024)[..., :3]))


def walk(beast, stand, tips):
    """One foot after the other: hind, fore, and then the same on the other side. Each is down for two thirds of the round."""
    down, count, out = 0.64, round(1.15 * RATE), []
    for i in range(count + 1):
        t = i / count
        sway = math.sin(2 * math.pi * (t * 2 + 0.1))
        pose = beast.nudged(beast.standing(stand, Vector((0, 0, -0.018 + 0.010 * sway))), {
            "Backbone.002": (5 + 2.4 * sway, 0, 0), "Head": (-3 - 1.6 * sway, 0, 0), "Backbone": (0, 1.6 * math.sin(2 * math.pi * t), 0)})
        for limb, lands, knee in ((("Backleg_L", "Backleg_L.001", "Backleg_L.002"), 0.00, 1), (("Frontleg_L", "Frontleg_L.001", "Frontleg_L.002"), 0.23, -1),
                                  (("Backleg_R", "Backleg_R.001", "Backleg_R.002"), 0.50, 1), (("Frontleg_R", "Frontleg_R.001", "Frontleg_R.002"), 0.73, -1)):
            u, half, fore = t - lands, down * STEP / 2, limb[0].startswith("Front")
            y = through([(0, -half, STEP), (down, half, STEP), (down + 0.10, half + 0.06, None), (down + 0.22, 0.02, None), (0.96, -half - 0.03, None)], u)
            z = through([(0, 0, 0), (down, 0, 0), (down + 0.09, 0.10, None), (down + 0.20, 0.20 if fore else 0.15, None), (0.95, 0.03, None)], u)
            toe = through([(0, -12, None), (down * 0.4, 0, None), (down, 26, None), (down + 0.10, 62, None), (down + 0.22, 48 if fore else 34, None), (0.96, -14, None)], u)
            home, tip = stand[limb[2]], tips[limb[2]]
            about = Quaternion((1, 0, 0), math.radians(toe))
            spot = Vector((tip.x * 0.92, tip.y + y, tip.z + z)) - about @ (tip - home.translation)
            pose = beast.reached(pose, limb, spot, about @ turn(home), Vector((0, knee, 0.15)), 0.08)
        out.append(pose)
    return out


def round_again(beast, poses, over_):
    """Its last moments run into its first."""
    n = len(poses) - 1
    return [beast.mixed(p, poses[0], ((i - (n - over_)) / over_) ** 2 * (3 - 2 * (i - (n - over_)) / over_)) if i > n - over_ else p for i, p in enumerate(poses)]


def deer():
    arm, meshes = open_model(os.path.join(DOWNLOADS, "monsters", "deer", "deer1.blend"))
    beast = Beast(arm, meshes, STAG, lambda n: not n.startswith("IK"))
    stand = beast.at("Eat.001", 0)
    beast.takes["Idle"] = [beast.at("Idle.000", f) for f in seconds(0, 160, 6.6)]
    beast.takes["Look"] = [beast.at("LookAround.000", f) for f in seconds(0, 140, 5.8)]
    beast.takes["Graze"] = round_again(beast, [beast.at("Eat.001", f) for f in seconds(26, 92, 4.6)], 24)
    tips = {leg + ".002": hoof(beast, meshes, stand, leg + ".002") for leg in ("Frontleg_L", "Frontleg_R", "Backleg_L", "Backleg_R")}
    beast.takes["Run"] = [gallop(beast, stand, beast.at("Run", f), i / round(0.52 * RATE), tips) for i, f in enumerate(seconds(0, 14, 0.52))]
    beast.takes["Walk"] = walk(beast, stand, tips)
    falls = [beast.at(DIES, f) for f in eased(seconds(0, 16, 0.9))]
    for i in range(9):
        falls[i] = beast.mixed(stand, falls[i], (i / 9) ** 2 * (3 - 2 * i / 9))
    beast.takes["Die"] = falls + [falls[-1]] * 6
    low = [min((p[n] @ Vector((0, beast.long[n], 0))).z for n in beast.names) for p in falls]
    print("[animals] dying, its lowest joint is at", [round(z, 2) for z in low[::6]])

    horns = next(o for o in meshes if o.name.startswith("Horns"))
    root = Vector((0, 0, 0))
    low_ = sorted(horns.data.vertices, key=lambda v: (horns.matrix_world @ v.co).z)[:24]
    for v in low_:
        root += horns.matrix_world @ v.co / len(low_)
    for v in horns.data.vertices:  # each side grows out of its own spot
        p = horns.matrix_world @ v.co
        foot = Vector((root.x + math.copysign(0.10, p.x), root.y, root.z))
        v.co = horns.matrix_world.inverted() @ (foot + (p - foot) * TINES)
    many = len(horns.data.vertices)
    ob = one_mesh(meshes, arm, STAG, "Buck", rounder=1)
    names = {"Head": "Deer_Head", "Body": "Deer_Body", "Antlers": "Deer_Antlers", "Eye": "Deer_Eyes"}
    paint_deer(ob, beast.rest)
    antlers = {i for i, s in enumerate(ob.material_slots) if s.material.name.split(".")[0] == "Antlers"}
    for slot in ob.material_slots:
        new = names[slot.material.name.split(".")[0]]
        slot.material = material(new, os.path.join(ANIMALS, new + ".jpg"), 0.8, os.path.join(ANIMALS, new + "_Normal.jpg")) if new != "Deer_Eyes" else material(new, glow=(0.03, 0.022, 0.015))
    rig = beast.build("Rig")
    dress(ob, set(beast.names), lambda n: "Hip", rig)

    # A doe has no antlers, and her neck is half as thick.
    doe = ob.copy()
    doe.data = ob.data.copy()
    doe.name = doe.data.name = "Doe"
    bpy.context.scene.collection.objects.link(doe)
    bm = bmesh.new()
    bm.from_mesh(doe.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in antlers], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(doe.data)
    bm.free()
    slim = {"Backbone.002": 0.24, "Backbone.001": 0.05, "Head": 0.02}
    line = {n: (beast.rest[n].translation, beast.rest[n] @ Vector((0, beast.long[n], 0))) for n in slim}
    owner = {g.index: g.name for g in doe.vertex_groups}
    for v in doe.data.vertices:
        its = [(owner[g.group], g.weight) for g in v.groups if g.weight > 0]
        total, moved = sum(w for _, w in its) or 1, Vector()
        for n, w in its:
            moved += (thin(v.co, *line[n], slim[n], 0.0) if n in line else v.co) * (w / total)
        if its:
            v.co = moved
    print("[animals] the buck: %d corners of them antlers %d" % (len(ob.data.vertices), many))
    deliver(rig, ob, "Buck")
    deliver(rig, doe, "Doe", takes=False)
    print("[animals] the buck is %.2f m to its tips, the doe %.2f" % (max(v.co.z for v in ob.data.vertices), max(v.co.z for v in doe.data.vertices)))
    shots = [("Idle", 20, (0, -0.1, 1.1), 1.1, 5.6), ("Look", 80, (0, -0.8, 1.6), 0.35, 2.7), ("Graze", 40, (0, -0.2, 0.8), 1.1, 5.6), ("Die", 30, (0, -0.1, 0.5), 1.0, 6.0)]
    doe.hide_render = True
    kept = [o for o in (doe,)]
    photographs_of(rig, [ob, *kept], ob, "Buck", shots + [("Walk", f, (0, 0, 1.0), 1.5, 5.6) for f in (0, 7, 14, 21, 28)] + [("Run", f, (0, 0, 1.0), 1.5, 5.6) for f in (0, 4, 8, 12)])
    ob.hide_render, doe.hide_render = True, False
    photographs_of(rig, [ob, doe], doe, "Doe", shots[:3])
    if not FAST:
        doe.hide_render = ob.hide_render = False
        keep_blend("Deer")


def photographs_of(rig, both_, ob, name, shots):
    _photos(rig, ob, [o for o in both_ if o is not ob], name, shots)


def _photos(rig, ob, others, name, shots):
    scene = bpy.context.scene
    for o in list(bpy.data.objects):
        if o is not rig and o is not ob and o not in others:
            bpy.data.objects.remove(o)
    scene.render.engine, scene.view_settings.view_transform = "BLENDER_EEVEE", "AgX"
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = 640, 520, 100
    scene.render.image_settings.file_format, scene.render.image_settings.color_mode = "PNG", "RGB"
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.36, 0.40, 0.44, 1)
    scene.world = world
    sun, cam = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")), bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    sun.data.energy, sun.rotation_euler, cam.data.lens = 4, (0.9, 0.1, 0.7), 60
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam
    for i, (take, frame, at, angle, away) in enumerate(shots):
        rig.animation_data.action = bpy.data.actions[take]
        scene.frame_set(frame)
        at = Vector(at)
        cam.location = at + Vector((math.sin(angle) * away, -math.cos(angle) * away, away * 0.12))
        cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, "%s_%02d.png" % (name, i))
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(sun)
    bpy.data.objects.remove(cam)


# ---- the fox ----

FOX = 0.172  # its back is at 38 cm


def paint_fox(ob, rest, eyes):
    """Red above, white below, black stockings, and a white tip to the tail. As big as it was downloaded."""
    c = Coat(ob, {0}, FINE, 0.30, lambda p: ease(1.15, 0.85, p[..., 2]))
    head, tail, end = rest["Head"], rest["Tail1"], rest["Tail8"]
    knee = rest["FrontLowerLeg.L"].z
    colour = np.broadcast_to(np.array((0.56, 0.355, 0.215), np.float32), c.p.shape).copy()
    colour = over(colour, (0.43, 0.235, 0.120), ease(0.35, 0.95, c.n[..., 2] + 0.5 * c.rough(5)) * 0.8)
    colour = over(colour, (0.68, 0.480, 0.310), ease(0.1, -0.3, c.n[..., 2] + 0.5 * c.rough(6, 2)) * 0.6)
    body = ease(tail.y + 0.15, tail.y - 0.15, c.y)
    colour = over(colour, WHITE, ease(-0.45, -0.80, c.n[..., 2] + 0.35 * c.rough(6)) * body * ease(knee * 1.1, knee * 1.5, c.z) * 0.92)
    throat = ease(0.02, -0.55, c.n[..., 2] * 0.8 + c.n[..., 1] * 0.45 + 0.3 * c.rough(7, 4)) * ease(rest["Neck1"].y + 0.55, rest["Neck1"].y + 0.15, c.y) * ease(knee * 1.15, knee * 1.45, c.z)
    colour = over(colour, WHITE, throat * 0.95)
    # Cheeks and muzzle.
    s = c.y - head.y
    cheeks = ease(head.z + 0.10, head.z - 0.08, c.z + 0.10 * c.rough(9)) * ease(0.12, -0.05, s)
    colour = over(colour, WHITE, cheeks)
    socks = ease(knee * 0.94, knee * 0.66, c.z + 0.22 * c.rough(9, 8) - 0.10 * ease(0.0, 0.8, -c.n[..., 1]))
    colour = over(colour, (0.060, 0.050, 0.045), socks * 0.96)
    ears = ease(head.z + 0.50, head.z + 0.62, c.z + 0.04 * c.rough(9)) * ease(0.4, 0.2, s) * ease(rest["Neck2"].y + 0.1, rest["Neck2"].y - 0.1, c.y)
    colour = over(colour, (0.075, 0.060, 0.055), ears * 0.95)
    colour = over(colour, (0.72, 0.64, 0.56), ears * ease(-0.2, -0.6, c.n[..., 1]) * ease(head.z + 0.95, head.z + 0.75, c.z))
    dark = ease(tail.y + 0.3, tail.y + 1.0, c.y) * ease(0.2, 0.9, c.n[..., 2] + 0.6 * c.rough(5, 12))
    colour = over(colour, (0.22, 0.12, 0.075), dark * 0.65)
    tipped = ease(end.y - 0.16, end.y - 0.02, c.y + 0.22 * c.rough(7, 6))
    colour = over(colour, WHITE, tipped)
    for at_, r in eyes:  # dark lids, and the dark line from the eye to the mouth
        far = np.linalg.norm(c.p - np.array(at_, np.float32), axis=2)
        colour = over(colour, (0.035, 0.028, 0.025), ease(r * 1.35, r * 0.85, far))
        mouth = np.array((at_[0] * 0.72, at_[1] - 0.26, at_[2] - 0.17), np.float32)
        way_ = mouth - np.array(at_, np.float32)
        t_ = np.clip(((c.p - np.array(at_, np.float32)) @ way_) / (way_ @ way_), 0, 1)
        off = np.linalg.norm(c.p - (np.array(at_, np.float32) + t_[..., None] * way_), axis=2)
        colour = over(colour, (0.10, 0.065, 0.045), ease(0.055, 0.02, off + 0.02 * c.rough(20)) * 0.75)
    nose = min(v.co.y for v in ob.data.vertices)
    tip = ease(nose + 0.10, nose + 0.06, c.y)
    colour = over(colour, (0.045, 0.040, 0.040), tip)
    c.save("Fox", colour, tip, 1.15)


TROT = 0.72  # metres in one round


def trot(beast, stand):
    """A fox hardly ever walks: one fore foot and the hind foot across from it go together, in a line as if it had only two."""
    count, down, out = round(0.52 * RATE), 0.46, []
    for i in range(count + 1):
        t = i / count
        bob = math.sin(2 * math.pi * (2 * t + 0.12))
        pose = beast.nudged(beast.standing(stand, Vector((0, 0, -0.006 + 0.007 * bob))), {
            "Neck1": (7 + 1.5 * bob, 0, 0), "Neck2": (4, 0, 0), "Head": (-6 - 1.2 * bob, 0, 0),
            "Tail1": (6 + 2 * bob, 0, 3 * math.sin(2 * math.pi * t)), "Tail3": (4 * math.sin(2 * math.pi * (2 * t - 0.1)), 0, 4 * math.sin(2 * math.pi * (t - 0.12)))})
        for upper, lower, end, lands, knee in (("FrontUpperLeg.L", "FrontLowerLeg.L", "IKFrontLeg.L", 0.0, None), ("BackUpperLeg.R", "BackLowerLeg.R", "IKBackLeg.R", 0.03, None),
                                               ("FrontUpperLeg.R", "FrontLowerLeg.R", "IKFrontLeg.R", 0.5, None), ("BackUpperLeg.L", "BackLowerLeg.L", "IKBackLeg.L", 0.53, None)):
            u, half, fore = t - lands, down * TROT / 2, upper.startswith("Front")
            y = through([(0, -half, TROT), (down, half, TROT), (down + 0.12, half + 0.030, None), (down + 0.27, 0.0, None), (0.94, -half - 0.018, None)], u)
            z = through([(0, 0, 0), (down, 0, 0), (down + 0.12, 0.050, None), (down + 0.27, 0.070 if fore else 0.052, None), (0.94, 0.012, None)], u)
            toe = through([(0, -10, None), (down * 0.5, 0, None), (down, 30, None), (down + 0.12, 62, None), (down + 0.27, 40, None), (0.94, -8, None)], u)
            home = stand[end]
            spot = home.translation + Vector((-home.translation.x * 0.55, y, z))
            pose = beast.reached(pose, (upper, lower, end), spot, Quaternion((1, 0, 0), math.radians(toe)) @ turn(home), None, 0.012)
        out.append(pose)
    return out


BOUND = 1.70  # metres in one round of its gallop


def bound(beast, poses):
    """The gallop it came with, but its feet stay where they touch the ground."""
    count, down, out = len(poses) - 1, 0.20, []
    legs = [("FrontUpperLeg" + s, "FrontLowerLeg" + s, "IKFrontLeg" + s) for s in SIDES] + [("BackUpperLeg" + s, "BackLowerLeg" + s, "IKBackLeg" + s) for s in SIDES]
    lands = {}
    for limb in legs:  # when each of them is lowest
        low = [p[limb[2]].translation.z for p in poses[:count]]
        least = min(low)
        near = [i for i, z in enumerate(low) if z < least + 0.012]
        turn_ = sum(complex(math.cos(2 * math.pi * i / count), math.sin(2 * math.pi * i / count)) for i in near)
        lands[limb] = (math.atan2(turn_.imag, turn_.real) / (2 * math.pi)) % 1 - down / 2, least
    print("[animals] the fox lands at", [round(a % 1, 2) for a, _ in lands.values()])
    for i, pose in enumerate(poses):
        for limb in legs:
            at_, least = lands[limb]
            u, home = (i / count - at_) % 1, pose[limb[2]]
            half = down * BOUND / 2
            middle = poses[round(((at_ + down / 2) % 1) * count) % count][limb[2]].translation
            y = through([(0, -half, BOUND), (down, half, BOUND)], u) if u <= down else None
            spot = home.translation.copy()
            if y is not None:
                spot = Vector((middle.x, middle.y + y, least))
            else:  # back to where the next step begins, by the way it always took
                share = min(1, (u - down) / 0.16) if u < 0.6 else min(1, (1 - u) / 0.16)
                edge = Vector((middle.x, middle.y + (half if u < 0.6 else -half), least + 0.01))
                spot = edge.lerp(home.translation, share * share * (3 - 2 * share))
            pose = beast.reached(pose, limb, spot, turn(home), None, 0.012)
        out.append(pose)
    return out


def fox():
    new_file()
    bpy.ops.import_scene.gltf(filepath=os.path.join(DOWNLOADS, "animals", "Fox.glb"))
    bpy.context.scene.render.fps = 24
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    ob = bpy.data.objects["Fox"]
    world = arm.matrix_world.copy()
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
    parents = {}
    for s in SIDES:
        parents.update({"IKFrontLeg" + s: "FrontLowerLeg" + s, "IKBackLeg" + s: "BackLowerLeg" + s})
    beast = Beast(arm, [ob], FOX, lambda n: not n.startswith(("Pole", "Ear")), parents)
    rest = {n: m.translation / FOX for n, m in beast.rest.items()}

    def at(action, frame):
        for b in beast.arm.pose.bones:
            b.matrix_basis.identity()
        return beast.at(action, frame)
    beast.takes["Idle"] = [at("Idle", f) for f in seconds(0, 80, 3.6)]
    beast.takes["Sniff"] = [at("Idle_2_HeadLow", f) for f in seconds(0, 96, 4.2)]
    beast.takes["Walk"] = trot(beast, at("Idle", 0))
    beast.takes["Run"] = bound(beast, [at("Gallop", f) for f in seconds(0, 13, 0.40)])
    fall = [at("Death", f) for f in eased(seconds(0, 25, 0.7))]
    beast.takes["Die"] = fall + [fall[-1]] * 8
    for name in ("Run", "Walk"):
        foot, z = [p["FF.L"].translation.y for p in beast.takes[name]], [p["FF.L"].translation.z for p in beast.takes[name]]
        down = [i for i, h in enumerate(z) if h < min(z) + 0.012]
        gone = [abs(foot[i + 1] - foot[i]) for i in down if i + 1 in down]
        print("[animals] the fox, %s: a fore foot sweeps %.2f m, is down for %d of %d frames and goes %.3f m in each: %.2f m a round" % (
            name, max(foot) - min(foot), len(down), len(foot), sum(gone) / max(1, len(gone)), sum(gone) / max(1, len(gone)) * (len(foot) - 1)))

    # One round skin instead of facets. The eyes stay what they are.
    me = ob.data
    slots = [s.material.name for s in ob.material_slots]
    print("[animals]", slots)
    eyes = slots.index(next(n for n in slots if n.startswith("Eyes")))
    balls = []
    for side in (-1, 1):
        its = [me.vertices[i].co for f in me.polygons if f.material_index == eyes for i in f.vertices if me.vertices[i].co.x * side > 0]
        middle = sum(its, Vector()) / len(its)
        balls.append((middle, max((p - middle).length for p in its)))
    print("[animals] eyes at", [([round(x, 3) for x in p], round(r, 3)) for p, r in balls])
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == eyes], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0015)
    holes = [e for e in bm.edges if len(e.link_faces) == 1]
    bmesh.ops.holes_fill(bm, edges=holes, sides=12)
    bmesh.ops.join_triangles(bm, faces=bm.faces, angle_face_threshold=1.0, angle_shape_threshold=1.2, cmp_seam=False, cmp_sharp=False, cmp_uvs=False, cmp_vcols=False, cmp_materials=True)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.material_index = 0
        f.smooth = True
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    only([ob], ob)
    smooth = ob.modifiers.new("Rounder", "SUBSURF")
    smooth.levels, smooth.boundary_smooth = 1, "ALL"
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    # Winter is coming: a thicker brush, a ruff, and legs that end in paws rather than sticks.
    owner = {g.index: g.name for g in ob.vertex_groups}
    lines = {"Tail%d" % i: (rest["Tail%d" % i], rest["Tail%d" % (i + 1)], -0.30 if 1 < i < 7 else -0.12) for i in range(1, 8)}
    lines["Tail8"] = (rest["Tail8"], rest["Tail8"] * 2 - rest["Tail7"], -0.05)
    for n in (1, 2):
        lines["Neck%d" % n] = (rest["Neck%d" % n], rest["Neck%d" % (n + 1)], -0.14)
    for v in me.vertices:
        its = [(owner[g.group], g.weight) for g in v.groups if g.weight > 0]
        total, moved = sum(w for _, w in its) or 1, Vector()
        for n, w in its:
            moved += (thin(v.co, *lines[n], 0.0) if n in lines else v.co) * (w / total)
        if its:
            v.co = moved
    me.update()
    normals, knee = [v.normal.copy() for v in me.vertices], rest["FrontLowerLeg.L"].z
    for v, n in zip(me.vertices, normals):  # so much hair that its legs look short
        trunk = sum(g.weight for g in v.groups if owner[g.group].startswith(("Torso", "Body", "Back", "Neck1", "FrontShoulder")) and "Leg" not in owner[g.group])
        thigh = sum(g.weight for g in v.groups if owner[g.group].startswith(("BackLeg", "BackUpper", "FrontUpper")))
        under = float(ease(0.1, -0.7, n.z))
        v.co += n * (trunk * (0.035 + 0.02 * under) + thigh * 0.030) + Vector((0, 0, -trunk * under * 0.16))
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name="UVMap")
    for a in list(me.color_attributes):
        me.color_attributes.remove(a)
    only([ob], ob)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.006, area_weight=0.4)
    bpy.ops.object.mode_set(mode="OBJECT")
    paint_fox(ob, rest, balls)
    pic = lambda n: os.path.join(ANIMALS, n)  # noqa: E731
    me.materials.append(material("Fox", pic("Fox.jpg"), 0.85, pic("Fox_Normal.jpg")))
    me.materials.append(material("Fox_Eyes", glow=(0.03, 0.02, 0.008)))
    me.transform(Matrix.Scale(FOX, 4))
    ob.name = me.name = "Fox"
    seen = [ob]
    skin_ = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    for middle, r in balls:
        near, n, _, _ = skin_.find_nearest(middle * FOX)
        r *= FOX * 0.60
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=r, location=near - n * r * 0.42)
        ball = bpy.context.view_layer.objects.active
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        ball.data.materials.append(me.materials[1])
        ball.data.uv_layers[0].name = "UVMap"
        ball.vertex_groups.new(name="Head").add(range(len(ball.data.vertices)), 1, "REPLACE")
        for p in ball.data.polygons:
            p.use_smooth = True
        seen.append(ball)
    only(seen, ob)
    bpy.ops.object.join()
    me = ob.data
    rig = beast.build("Rig")
    dress(ob, set(beast.names), lambda n: "Head" if n.startswith("Ear") else "Body", rig)
    deliver(rig, ob, "Fox")
    print("[animals] the fox is %.2f m to the tips of its ears" % max(v.co.z for v in me.vertices))
    _photos(rig, ob, [], "Fox", [("Idle", 0, (0, 0, 0.24), 1.2, 1.5), ("Idle", 0, (0, -0.32, 0.34), 0.45, 0.75), ("Sniff", 40, (0, 0, 0.2), 0.9, 1.5), ("Die", 24, (0, 0, 0.12), 0.9, 1.6)]
            + [("Walk", f, (0, 0, 0.2), 1.5, 1.5) for f in (0, 6, 12, 18)] + [("Run", f, (0, 0, 0.2), 1.5, 1.5) for f in (0, 3, 6, 9)])
    if not FAST:
        keep_blend("Fox")


# ---- the crow ----

# Along the bird, from the tip of its beak to the root of its tail: how far, how high above that line, how wide and how tall.
CROW = [(-0.232, -0.012, 0.0015, 0.002), (-0.212, -0.006, 0.0055, 0.0075), (-0.186, 0.000, 0.0085, 0.0115), (-0.172, 0.003, 0.0150, 0.0170), (-0.150, 0.008, 0.0255, 0.0260),
        (-0.124, 0.008, 0.0290, 0.0290), (-0.098, 0.002, 0.0300, 0.0310), (-0.066, -0.008, 0.0430, 0.0440), (-0.026, -0.016, 0.0560, 0.0560), (0.024, -0.014, 0.0560, 0.0550),
        (0.072, -0.004, 0.0420, 0.0420), (0.112, 0.004, 0.0240, 0.0250), (0.140, 0.006, 0.0110, 0.0120)]
SPAN = 0.45  # from the middle of it to the tip of a wing; the shader beats them and has to know


class Crow:
    """Its first uv says how light it is (across) and how far out on a wing (up), as for the birds on the wires."""

    def __init__(self, name):
        self.name, self.points, self.faces, self.uv = name, [], [], []

    def add(self, p, shade, wing=0.0):
        self.points.append(tuple(p))
        self.uv.append((shade, wing))
        return len(self.points) - 1

    def body(self, sides, lean, lift):
        self.turn, self.lift = Matrix.Rotation(math.radians(-lean), 3, "X"), Vector((0, 0, lift))
        rows = []
        for y, z, w, h in CROW:
            row = []
            for k in range(sides):
                a = 2 * math.pi * k / sides + math.pi / sides
                p = Vector((math.cos(a) * w, y, z + math.sin(a) * h))
                nape = Vector((0, -0.098, 0))
                p = self.turn @ nape + Matrix.Rotation(math.radians(5 if lean else 0), 3, "X") @ (p - nape) if y < -0.098 else self.turn @ p
                row.append(self.add(p + self.lift, 0.55 if y < -0.18 else 0.22 + 0.24 * math.sin(a)))
            rows.append(row)
        for a, b in zip(rows, rows[1:]):
            for k in range(sides):
                j = (k + 1) % sides
                self.faces.append((a[k], b[k], b[j], a[j]))
        self.faces.append(tuple(rows[0]))
        self.faces.append(tuple(reversed(rows[-1])))

    def at(self, x, y, z):
        return self.turn @ Vector((x, y, z)) + self.lift

    def flat(self, corners, shade, wings=None):
        for side in (0, 1):  # seen from above and from below
            ids = [self.add(c, shade, wings[i] if wings else 0.0) for i, c in enumerate(corners)]
            self.faces.append(tuple(ids if side else reversed(ids)))

    def make(self, mat):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.points, [], self.faces)
        layer = me.uv_layers.new(name="UVMap")
        for loop in me.loops:
            layer.data[loop.index].uv = self.uv[loop.vertex_index]
        for p in me.polygons:
            p.use_smooth = True
        me.materials.append(mat)
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        only([ob], ob)
        ob.modifiers.new("Triangles", "TRIANGULATE")
        bpy.ops.object.modifier_apply(modifier="Triangles")
        print("[animals] %s: %d triangles" % (self.name, len(me.polygons)))
        return ob


def crow():
    new_file()
    mat = material("Crow", glow=(0.02, 0.022, 0.026))
    stands = Crow("CrowStands")
    stands.body(12, 24, 0.158)
    at = stands.at
    for k, (w, y) in enumerate(((0.030, 0.262), (0.021, 0.250), (0.012, 0.240))):  # the tail, one feather over the other
        stands.flat([at(-0.011, 0.118, 0.012 - k * 0.004), at(0.011, 0.118, 0.012 - k * 0.004), at(w, y, 0.004 - k * 0.004), at(-w, y, 0.004 - k * 0.004)], 0.10 + k * 0.05)
    for s in (-1, 1):
        # The folded wing in three layers: shoulder, the long feathers, and their tips crossing over the tail.
        stands.flat([at(s * 0.036, -0.082, 0.022), at(s * 0.0600, -0.040, 0.004), at(s * 0.0625, 0.020, -0.014), at(s * 0.0500, 0.080, -0.004), at(s * 0.0360, 0.060, 0.034), at(s * 0.034, -0.020, 0.040)], 0.16)
        stands.flat([at(s * 0.0605, -0.012, 0.004), at(s * 0.0585, 0.040, -0.018), at(s * 0.0340, 0.150, 0.000), at(s * 0.0200, 0.120, 0.028), at(s * 0.0380, 0.040, 0.034)], 0.30)
        stands.flat([at(s * 0.0400, 0.080, 0.000), at(s * 0.0270, 0.215, 0.006), at(s * 0.0080, 0.222, 0.012), at(s * 0.0180, 0.110, 0.030)], 0.08)
        knee, foot = at(s * 0.024, 0.014, -0.058), Vector((s * 0.026, 0.004, 0.0))
        for wide in (Vector((0.0045, 0, 0)), Vector((0, 0.0045, 0))):
            stands.flat([knee - wide * 1.6, knee + wide * 1.6, foot + wide * 0.7 + Vector((0, 0, 0.004)), foot - wide * 0.7 + Vector((0, 0, 0.004))], 0.05)
        for turn_, long in ((-26, 0.040), (0, 0.046), (26, 0.040), (180, 0.030)):
            d = Matrix.Rotation(math.radians(turn_), 3, "Z") @ Vector((0, -1, 0))
            side = Vector((-d.y, d.x, 0)) * 0.0035
            stands.flat([foot - side + Vector((0, 0, 0.005)), foot + side + Vector((0, 0, 0.005)), foot + d * long + Vector((0, 0, 0.001))], 0.05)
    flies = Crow("CrowFlies")
    flies.body(8, 0, 0)
    flies.flat([(-0.012, 0.118, 0.006), (0.012, 0.118, 0.006), (0.062, 0.245, 0.004), (0.034, 0.262, 0.004), (-0.034, 0.262, 0.004), (-0.062, 0.245, 0.004)], 0.12)
    out = lambda x: x / SPAN  # noqa: E731
    for s in (-1, 1):
        inner_, mid = 0.040, 0.215
        flies.flat([(s * inner_, -0.070, 0.016), (s * mid, -0.112, 0.020), (s * mid, 0.050, 0.014), (s * inner_, 0.076, 0.010)], 0.30, [0.0, out(mid), out(mid), 0.0])
        flies.flat([(s * mid, -0.112, 0.020), (s * 0.330, -0.082, 0.020), (s * 0.330, 0.058, 0.016), (s * mid, 0.050, 0.014)], 0.22, [out(mid), out(0.33), out(0.33), out(mid)])
        for k in range(5):  # five fingers at the end of a wing
            y0, y1 = -0.082 + 0.028 * k, -0.082 + 0.028 * (k + 1)
            tip = Vector((s * (SPAN - 0.012 * abs(k - 1.2) ** 1.5), -0.040 + 0.047 * k, 0.020))
            flies.flat([(s * 0.330, y0, 0.020), tip + Vector((0, -0.007, 0)), tip + Vector((0, 0.007, 0)), (s * 0.330, y1, 0.018)], 0.14, [out(0.33), 1.0, 1.0, out(0.33)])
    all_ = [stands.make(mat), flies.make(mat)]
    only(all_, all_[0])
    fbx = os.path.join(ANIMALS, "Crow.fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
    forget_where(fbx)
    mat.node_tree.nodes.clear()
    shader, surface = mat.node_tree.nodes.new("ShaderNodeBsdfPrincipled"), mat.node_tree.nodes.new("ShaderNodeOutputMaterial")
    shader.inputs["Base Color"].default_value, shader.inputs["Roughness"].default_value = (0.02, 0.022, 0.026, 1), 0.45
    mat.node_tree.links.new(shader.outputs[0], surface.inputs[0])
    scene = bpy.context.scene
    all_[1].location = (0.62, 0, 0.25)
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 1000, 520
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.55, 0.6, 1)
    scene.world = world
    sun, cam = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")), bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    sun.data.energy, sun.rotation_euler, cam.data.lens = 4, (0.7, 0.2, 0.6), 60
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam
    cam.location = (1.35, -1.75, 0.75)
    cam.rotation_euler = (Vector((0.32, 0, 0.17)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(PREVIEWS, "Crow_00.png")
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    for name, make in (("Deer", deer), ("Fox", fox), ("Crow", crow)):
        if os.environ.get("PART", name) == name:
            make()
