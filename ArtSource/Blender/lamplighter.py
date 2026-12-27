"""The Lamplighter: a tall figure of black timber, wreck and rope with a storm lantern hanging where a face should be.

blender --background --factory-startup --python lamplighter.py -- <download folder> <project folder> <preview folder>

Run fetch_people.py first. The walk, the run and the listening are recorded from people (Microsoft Rocketbox), then played by
a skeleton with legs and arms twice as long. The lantern is a scan-quality model by Poly Haven, thinned out and sooted.
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector, noise

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402
from parts import *  # noqa: E402,F403

DOWNLOADS, PROJECT, PREVIEWS = sys.argv[sys.argv.index("--") + 1:]
NAME = "Lamplighter"
CHAR, SOOT, ASH, ROPE, OILSKIN = rgb("332C28"), rgb("171412"), rgb("7D7265"), rgb("6F6148"), rgb("2A2D30")
MOTIONS = {"Idle": "idle_breathe_02", "Listen": "listen_door", "Search": "idle_look_around_03", "Walk": "walk_bruised", "Hunt": "run_injured"}
LEGS, ARMS, BACK = 2.0, 2.25, 1.32
B = "Bip01 "
# How much longer than a person each stretch of bone is, measured from the joint before it.
STRETCH = {B + "Spine": BACK, B + "Spine1": BACK, B + "Spine2": BACK, B + "Neck": BACK, B + "Head": 1.5}
for s in "LR":
    STRETCH.update({B + s + " Thigh": 1.35, B + s + " Calf": LEGS, B + s + " Foot": LEGS, B + s + " Toe0": 1.7,
                    B + s + " Clavicle": 1.3, B + s + " UpperArm": 1.5, B + s + " Forearm": ARMS, B + s + " Hand": ARMS})
KEEP = [B + "Pelvis"] + list(STRETCH)


def bring_in(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


def recording(name):
    """Every frame of a recorded move, as where each joint is and how it is turned."""
    things = bring_in(os.path.join(DOWNLOADS, "rocketbox", "m_%s.max.fbx" % name))
    actions = set(bpy.data.actions)
    src = next(o for o in things if o.type == "ARMATURE")
    first, last = (int(f) for f in src.animation_data.action.frame_range)
    frames = []
    for f in range(first, last + 1):
        bpy.context.scene.frame_set(f)
        frames.append({n: ((src.matrix_world @ src.pose.bones[n].head).copy(), (src.matrix_world @ src.pose.bones[n].matrix).to_quaternion()) for n in KEEP})
    parents = {n: src.pose.bones[n].parent.name if src.pose.bones[n].parent else None for n in KEEP}
    for o in things:
        bpy.data.objects.remove(o)
    for a in actions:
        if a.name not in MOTIONS:
            bpy.data.actions.remove(a)
    return frames, parents


# ---- timber and rope ----

class Body(Model):
    """A model that remembers which bone every corner belongs to."""

    def __init__(self, name, seed):
        super().__init__(name, seed)
        self.owner = []

    def poly(self, points, colour, mat=PAINTED, smooth=False):
        """Wood this rough sometimes folds over itself; two triangles never do."""
        if len(points) == 4 and crosses_itself([Vector(p) for p in points]):
            super().poly([points[0], points[1], points[2]], colour, mat, smooth)
            super().poly([points[0], points[2], points[3]], colour, mat, smooth)
        else:
            super().poly(points, colour, mat, smooth)

    def give(self, *bones):
        """Everything built since the last call moves with these bones: a name, or (name, share) pairs."""
        self.owner += [[(b, 1.0) if isinstance(b, str) else b for b in bones]] * (len(self.v) - len(self.owner))


def spline(points, step=0.05):
    """A smooth line through the points, cut into short pieces."""
    p = [Vector(q) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    out = []
    for i in range(1, len(p) - 2):
        n = max(1, round((p[i + 1] - p[i]).length / step))
        for k in range(n):
            t = k / n
            out.append(0.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t
                              + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
    return out + [p[-2]]


def timber(m, points, r0, r1, colour=CHAR, square=0.0, sides=14, flat=1.0, cracks=2, rough=0.10, step=0.055, across=None, tip=None):
    """A length of old wood: worn edges, cracks along the grain, darkest where the cracks go in."""
    line = spline(points, step)
    seed, n = m.rng.uniform(0, 90), len(line)
    splits = [(m.rng.randrange(sides), m.rng.uniform(-0.1, 0.4), m.rng.uniform(0.6, 1.1), m.rng.uniform(0.16, 0.34)) for _ in range(cracks)]
    rings, shades, side = [], [], Vector(across) if across else None
    for i, p in enumerate(line):
        d = (line[min(i + 1, n - 1)] - line[max(i - 1, 0)]).normalized()
        if side is not None:
            side = side - d * side.dot(d)
        if side is None or side.length < 1e-3:
            side = d.cross(Vector((0, 1, 0)) if abs(d.y) < 0.9 else Vector((1, 0, 0)))
        side = side.normalized()
        up, t = side.cross(d), i / (n - 1)
        r = r0 + (r1 - r0) * t
        if tip is not None and t > 1 - tip:
            r *= max(0.12, (1 - t) / tip) ** 0.6
        ring_, shade = [], []
        for k in range(sides):
            a = 2 * math.pi * k / sides
            c, s = math.cos(a), math.sin(a)
            shape = 1 + square * (1 / max(abs(c), abs(s)) - 1) * 0.85
            grain = noise.noise(Vector((c * 2.4 + seed, s * 2.4, t * 0.8 * n * step)))
            lump = noise.noise(Vector((c + seed, s, i * step * 5)))
            deep = 0.0
            for at, lo, hi, depth in splits:
                if k == at and lo < t < hi:
                    deep = max(deep, depth * min(1, (t - lo) * 8, (hi - t) * 8))
            k_ = shape * (1 + rough * grain + rough * 0.7 * lump - deep)
            ring_.append(p + (side * c + up * s * flat) * r * k_)
            shade.append(max(0, min(1, 0.42 + 0.9 * grain + 0.35 * lump)) * (1 - min(1, deep * 5)))
        rings.append(ring_)
        shades.append(shade)
    for i in range(n - 1):
        for k in range(sides):
            j = (k + 1) % sides
            s = (shades[i][k] + shades[i][j] + shades[i + 1][k] + shades[i + 1][j]) / 4
            tone = mix(SOOT, colour, min(1, s * 2)) if s < 0.5 else mix(colour, ASH, min(0.8, (s - 0.5) * 1.5))
            m.poly([rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j]], m.jit(tone, 0.07), smooth=True)
    m.poly(rings[0], m.jit(SOOT))
    m.poly(rings[-1][::-1], m.jit(mix(colour, ASH, 0.4)))


def rope(m, points, r=0.013, colour=ROPE, sides=6, step=0.022, frayed=0):
    """Laid rope: three strands, so the light catches it in slanting bars."""
    line = spline(points, step)
    rings, side = [], None
    for i, p in enumerate(line):
        d = (line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]).normalized()
        side = d.orthogonal() if side is None else side - d * side.dot(d)
        side = side.normalized()
        up, twist = side.cross(d), i * step / r * 0.42
        rings.append([p + (side * math.cos(a) + up * math.sin(a)) * r * (1 + 0.24 * math.cos(3 * (a - twist)))
                      for a in (2 * math.pi * k / sides for k in range(sides))])
    for i in range(len(rings) - 1):
        for k in range(sides):
            j = (k + 1) % sides
            groove = 0.5 + 0.5 * math.cos(3 * (2 * math.pi * (k + 0.5) / sides - i * step / r * 0.42))
            m.poly([rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j]], m.jit(mix(mix(colour, SOOT, 0.45), colour, groove), 0.05), smooth=True)
    for r_, flip in ((rings[0], False), (rings[-1], True)):
        m.poly(r_[::-1] if flip else r_, m.jit(colour))
    d = (line[-1] - line[-2]).normalized()
    for _ in range(frayed):
        out = (d + Vector([m.rng.uniform(-0.5, 0.5) for _ in range(3)])).normalized() * m.rng.uniform(0.04, 0.10)
        w = d.cross(out).normalized() * r * 0.35 if d.cross(out).length > 1e-4 else side * r * 0.3
        both(m, [line[-1] - w, line[-1] + w, line[-1] + out], m.jit(colour, 0.2))


def bind(m, centre, axis, R, turns=4, r=0.013, colour=ROPE, flat=1.0, across=None):
    """Rope wound round a joint, a little carelessly, with the end left hanging."""
    c, d = Vector(centre), Vector(axis).normalized()
    u = Vector(across) if across else d.orthogonal()
    u = (u - d * u.dot(d)).normalized()
    v, pts, n = d.cross(u), [], 12
    for i in range(turns * n + 1):
        a = 2 * math.pi * i / n
        along = (i / n - turns / 2) * r * 1.95 + math.sin(a * 0.5 + turns) * r * 0.35
        R_ = R * (1 + m.rng.uniform(-0.015, 0.03)) + r * 0.6
        pts.append(c + (u * math.cos(a) + v * math.sin(a) * flat) * R_ + d * along)
    out = (pts[-1] - c).normalized()
    pts += [pts[-1] + out * 0.02 + Vector((0, 0, -0.05)), pts[-1] + out * 0.03 + Vector((m.rng.uniform(-0.03, 0.03), 0, -m.rng.uniform(0.10, 0.2)))]
    rope(m, pts, r, colour, step=0.024, sides=6, frayed=3)


def iron(m, points, r, colour=None, sides=7):
    m.tube(spline(points, 0.04), r, colour or m.jit(mix(RUST, BLACK, 0.6)), sides)


# ---- the body ----

def lantern():
    """The scanned lantern, thinned out, its brass picture turned into paint on the corners."""
    with bpy.data.libraries.load(os.path.join(DOWNLOADS, "lantern", "Lantern_01_1k.blend")) as (theirs, ours):
        ours.objects = ["Lantern_01", "Lantern_01_glass"]
    metal, glass = ours.objects
    for o, share in ((metal, 0.16), (glass, 0.22)):
        bpy.context.scene.collection.objects.link(o)
        bpy.context.view_layer.objects.active = o
        thin = o.modifiers.new("Thin", "DECIMATE")
        thin.ratio = share
        bpy.ops.object.modifier_apply(modifier="Thin")
    image = bpy.data.images.load(os.path.join(DOWNLOADS, "lantern", "Lantern_01_brass_diff_1k.png"))
    w, h = image.size
    px = np.array(image.pixels[:], np.float32).reshape(h, w, 4)[..., :3]
    return metal, glass, px


def add_lantern(m, hook, size):
    metal, glass, px = lantern()
    top = max(v.co.z for v in metal.data.vertices)
    place = Matrix.Translation(hook) @ Matrix.Scale(size, 4) @ Matrix.Translation((0, 0, -top + 0.004)) @ Matrix.Rotation(math.radians(0), 4, "Z")
    h, w = px.shape[:2]
    uv = metal.data.uv_layers[0].data
    for poly in metal.data.polygons:
        u = sum((uv[i].uv for i in poly.loop_indices), Vector((0, 0))) / len(poly.loop_indices)
        c = px[int(u.y * h) % h, int(u.x * w) % w]
        c = tuple(float(x) ** 2.2 for x in c)  # the picture is stored for screens, the paint for light
        soot = 0.35 + 0.45 * max(0, min(1, (poly.center.z - 0.12) / 0.1)) + 0.25 * noise.noise(poly.center * 22)
        m.poly([place @ metal.data.vertices[i].co for i in poly.vertices], mix(tuple(x * 1.25 for x in c), SOOT, max(0, min(0.85, soot))), smooth=True)
    for poly in glass.data.polygons:
        m.poly([place @ glass.data.vertices[i].co for i in poly.vertices], SAGE, GLASS, smooth=True)
    mid = place @ Vector((0, 0, sum(v.co.z for v in glass.data.vertices) / len(glass.data.vertices)))
    flame = [(-0.20, 0.10), (-0.13, 0.155), (-0.04, 0.17), (0.06, 0.12), (0.15, 0.06), (0.23, 0.012)]
    m.tube([mid + Vector((0, 0, z * size * 0.16)) for z, _ in flame], [r * size * 0.10 for _, r in flame], rgb("73FFB8"), 9, mat=OLDGLOW)
    for o in (metal, glass):
        bpy.data.objects.remove(o)
    return mid


def build(J):
    """`J` holds the joints of the standing skeleton. Returns the model, the bones it needs besides, and where the flame is."""
    m, more = Body(NAME, 77), {}
    P, S2, N, H = J[B + "Pelvis"], J[B + "Spine2"], J[B + "Neck"], J[B + "Head"]
    fwd, up = Vector((0, -1, 0)), Vector((0, 0, 1))

    # Legs: a squared house post above the knee, a driven mooring pile below it.
    for s, side in (("L", 1), ("R", -1)):
        hip, knee, ankle, toe = (J[B + s + " " + n] for n in ("Thigh", "Calf", "Foot", "Toe0"))
        down = (knee - hip).normalized()
        timber(m, [hip - down * 0.10, hip.lerp(knee, 0.5) + Vector((side * 0.012, -0.012, 0)), knee + down * 0.07], 0.082, 0.066, square=0.9, across=(1, 0.1, 0), cracks=3)
        if s == "L":  # split once, and mended with an iron strap
            for k in (0.36, 0.44):
                c = hip.lerp(knee, k)
                iron(m, [c + Vector((math.cos(a) * 0.092, math.sin(a) * 0.092, 0)) for a in (2 * math.pi * i / 10 for i in range(11))], 0.011)
        m.give(B + s + " Thigh")
        shin = (ankle - knee).normalized()
        timber(m, [knee - shin * 0.09 + fwd * 0.035, knee.lerp(ankle, 0.45) + fwd * (0.03 if s == "L" else -0.01), ankle + shin * 0.03], 0.064, 0.05, cracks=3, rough=0.16)
        bind(m, knee + fwd * 0.012, shin, 0.086, turns=5, r=0.015)
        if s == "R":
            bind(m, knee.lerp(ankle, 0.62), shin, 0.062, turns=3, r=0.012)
        m.give(B + s + " Calf")
        # Feet like the roots of something pulled out of the lakebed.
        flat_ = Vector((toe.x - ankle.x, toe.y - ankle.y, 0)).normalized()
        out = flat_.cross(up)
        sole = 0.03
        for a, long, thick in ((-0.42, 0.26, 0.026), (-0.08, 0.36, 0.032), (0.30, 0.31, 0.028), (2.7, 0.13, 0.03)):
            way = flat_ * math.cos(a) + out * math.sin(a)
            tipp = Vector((ankle.x, ankle.y, sole)) + way * long
            timber(m, [ankle + up * 0.05, Vector((ankle.x, ankle.y, ankle.z * 0.62)) + way * long * 0.42, Vector((tipp.x, tipp.y, sole + 0.022)) - way * 0.07, tipp],
                   0.042, thick * 0.55, sides=8, cracks=1, rough=0.2, tip=0.25)
        bind(m, ankle + up * 0.055, up, 0.058, turns=3, r=0.013)
        m.give(B + s + " Foot")

    # Hips: a thwart from a rowing boat, with the lake's own weed still on it.
    hipL, hipR = J[B + "L Thigh"], J[B + "R Thigh"]
    wide = (hipL - hipR).normalized()
    timber(m, [hipR - wide * 0.13 + up * 0.05, P + up * 0.055, hipL + wide * 0.13 + up * 0.05], 0.062, 0.058, square=0.9, across=(0, 0, 1), cracks=3)
    timber(m, [P + up * 0.0 + fwd * 0.02, P - up * 0.17 + fwd * 0.03], 0.05, 0.03, square=0.6, tip=0.4)
    for h in (hipL, hipR):
        bind(m, h + up * 0.045, wide, 0.082, turns=4, r=0.015)
    for i in range(7):
        weed(m, P + wide * m.rng.uniform(-0.24, 0.24) + up * 0.02 + Vector((0, m.rng.choice((-0.065, 0.065)), 0)), m.rng.uniform(0.18, 0.46), m.rng.uniform(-1, 1))
    m.give(B + "Pelvis")

    # Back: the keel. Ribs: what was left of the boat's.
    S0, S1 = J[B + "Spine"], J[B + "Spine1"]
    timber(m, [P + up * 0.02, S0, S1 + up * 0.05], 0.062, 0.058, square=0.8, across=(1, 0, 0), cracks=2)
    m.give(B + "Spine")
    back = Vector((0, 0.03, 0))
    timber(m, [S1 - up * 0.05, S1.lerp(S2, 0.5) + back * 0.6, S2 + up * 0.06], 0.06, 0.06, square=0.8, across=(1, 0, 0), cracks=2)

    def rib(at, half, deep, drop, broken=(1.0, 1.0)):
        for side, stop in ((1, broken[0]), (-1, broken[1])):
            loop = [Vector((side * half * math.sin(a), 0.05 - deep * (1 - math.cos(a)) / 2, -drop * (a / 2.75) ** 1.5)) for a in (2.75 * stop * i / 6 for i in range(7))]
            timber(m, [at + p for p in loop], 0.027, 0.018, square=0.8, sides=8, cracks=1, flat=1.5, step=0.07, across=(0, 0, 1), tip=0.12 if stop == 1 else 0.05)
        bind(m, at + Vector((0, 0.01, 0)), up, 0.072, turns=2, r=0.011)
    rib(S1 + up * 0.03, 0.185, 0.27, 0.10, (0.62, 0.95))
    rib(S1.lerp(S2, 0.5), 0.215, 0.30, 0.12, (1.0, 0.9))
    m.give(B + "Spine1")
    timber(m, [S2 - up * 0.05, S2.lerp(N, 0.5) + back, N + up * 0.03], 0.062, 0.064, square=0.7, across=(1, 0, 0), cracks=2)
    rib(S2 + up * 0.02, 0.235, 0.32, 0.12, (0.95, 1.0))
    rib(S2.lerp(N, 0.55), 0.225, 0.29, 0.10, (1.0, 0.72))
    # Shoulders: an ox yoke, worn hollow where it once sat on two necks.
    shL, shR = J[B + "L UpperArm"], J[B + "R UpperArm"]
    span = (shL - shR).normalized()
    top = (shL + shR) / 2
    yoke = [shR - span * 0.15 - up * 0.05, shR + up * 0.055, top - span * 0.09 + up * 0.03 + back, top + span * 0.09 + up * 0.03 + back, shL + up * 0.07, shL + span * 0.17 - up * 0.02]
    timber(m, yoke, 0.07, 0.066, square=0.45, sides=16, across=(0, 0, 1), cracks=4, rough=0.13, tip=0.10)
    for x in (-1, 1):
        for k in (0, 1):
            bind(m, top + span * 0.10 * x + up * (0.03 + 0.0 * k) + back, span, 0.074, turns=3, r=0.013)
    for x, long in ((-0.2, 0.36), (0.13, 0.22), (0.24, 0.5)):
        weed(m, top + span * x + up * 0.06 - fwd * 0.06, long, m.rng.uniform(-1, 1))
    m.give(B + "Spine2")

    # Arms: a spar, then the handles of two oars. The right one ends in a lamplighter's hook.
    for s, side in (("L", 1), ("R", -1)):
        sh, elbow, wrist = (J[B + s + " " + n] for n in ("UpperArm", "Forearm", "Hand"))
        along = (elbow - sh).normalized()
        timber(m, [sh - along * 0.09, sh.lerp(elbow, 0.5) + Vector((side * 0.02, 0.01, 0)), elbow + along * 0.05], 0.05, 0.042, cracks=3, rough=0.15)
        bind(m, sh, along, 0.062, turns=4, r=0.014)
        m.give(B + s + " UpperArm")
        fore = (wrist - elbow).normalized()
        timber(m, [elbow - fore * 0.10, elbow.lerp(wrist, 0.6) + Vector((0, 0.012, 0)), wrist + fore * 0.03], 0.042, 0.027, cracks=2)
        bind(m, elbow, fore, 0.055, turns=4, r=0.013)
        m.give(B + s + " Forearm")
        reach = (fore + Vector((0, 0, -0.35))).normalized()
        inward = Vector((-side, 0, 0))
        inward = (inward - reach * inward.dot(reach)).normalized()
        ahead = reach.cross(inward) * (1 if reach.cross(inward).y < 0 else -1)
        if s == "L":  # long fingers: roots again, three and a thumb
            for a, long, thick in ((-0.30, 0.33, 0.0155), (-0.04, 0.40, 0.017), (0.24, 0.35, 0.015), (0.75, 0.20, 0.016)):
                way = (reach * math.cos(a) + ahead * math.sin(a)).normalized()
                timber(m, [wrist - fore * 0.03, wrist + way * long * 0.38 - inward * 0.022, wrist + way * long * 0.72 - inward * 0.004, wrist + way * long + inward * 0.06],
                       thick, 0.005, sides=7, cracks=0, rough=0.24, step=0.04, tip=0.2)
            bind(m, wrist, fore, 0.034, turns=5, r=0.010)
        else:  # the pole he lit the lamps with, bound to what is left of his arm
            end = wrist + reach * 0.62
            timber(m, [wrist - fore * 0.20 + inward * 0.036, wrist + reach * 0.2 + inward * 0.012, end], 0.021, 0.017, colour=mix(CHAR, DRY, 0.25), sides=9, cracks=1, rough=0.06)
            brass = mix(rgb("8A6A32"), SOOT, 0.45)
            m.tube([end - reach * 0.03, end + reach * 0.05], [0.026, 0.022], m.jit(brass), 10)
            hook = [end + reach * 0.03, end + reach * 0.16, end + reach * 0.24 + ahead * 0.03, end + reach * 0.27 + ahead * 0.095, end + reach * 0.215 + ahead * 0.15, end + reach * 0.155 + ahead * 0.135]
            iron(m, hook, 0.0105, m.jit(brass))
            m.tube([end + reach * 0.05, end + reach * 0.09 - ahead * 0.05, end + reach * 0.11 - ahead * 0.075], [0.011, 0.012, 0.024], m.jit(brass), 8)
            for k in (0.05, -0.12):
                bind(m, wrist + (reach if k > 0 else fore) * k + inward * 0.012, fore, 0.043, turns=4, r=0.010, flat=1.0)
        m.give(B + s + " Hand")

    # The neck is the bracket off a street lamp. What it carries is where a face should be.
    foot, crown = N + back * 1.4 + up * 0.0, H + Vector((0, 0.02, 0.30))
    tip_ = Vector((H.x, H.y - 0.34, H.z + 0.205))
    timber(m, [foot - up * 0.10, N.lerp(H, 0.5) + back * 1.5, H + back * 1.2 + up * 0.04], 0.044, 0.036, square=0.5, cracks=2)
    bind(m, N + back * 1.2 + up * 0.05, up, 0.052, turns=5, r=0.013)
    m.give(B + "Neck")
    timber(m, [H + back * 1.2 - up * 0.02, H + Vector((0, 0.045, 0.16)), crown, Vector((H.x, H.y - 0.13, H.z + 0.375)), Vector((H.x, H.y - 0.27, H.z + 0.32)), tip_ + up * 0.05],
           0.037, 0.018, cracks=2, sides=12, across=(1, 0, 0), step=0.045, tip=0.08)
    iron(m, [H + Vector((0, 0.03, 0.10)), H + Vector((0, -0.07, 0.17)), H + Vector((0, -0.16, 0.30))], 0.009)
    iron(m, [tip_ + up * 0.075, tip_ + up * 0.03, tip_ + Vector((0, -0.018, 0.004)), tip_ + Vector((0, 0.0, -0.014)), tip_ + Vector((0, 0.018, 0.004))], 0.008)
    bind(m, H + Vector((0, 0.045, 0.16)), up, 0.040, turns=3, r=0.011)
    m.give(B + "Head")
    flame = add_lantern(m, tip_ + Vector((0, 0, 0.004)), 1.72)
    m.give("Lamp")
    more["Lamp"] = (tip_, tip_ - up * 0.3, B + "Head")
    more["LampEnd"] = (tip_ - up * 0.3, tip_ - up * 0.35, "Lamp")

    # What is left of the coat, and lines that were never untied. These swing, so each has a little chain of its own.
    def strip(name, start, long, wide_, out_, bone, colour, lag=0.0):
        pts = [start + Vector((0, 0, -long * k / 3)) + Vector(out_) * (k / 3) ** 0.7 for k in range(4)]
        for k in range(3):
            more["%s%d" % (name, k + 1)] = (pts[k], pts[k + 1], bone if k == 0 else "%s%d" % (name, k))
        more[name + "End"] = (pts[3], pts[3] - up * 0.05, name + "3")
        across_ = span
        rows, cols = 13, 5
        grid = []
        for i in range(rows):
            t = i / (rows - 1)
            f = t * 3
            k = min(2, int(f))
            c = pts[k].lerp(pts[k + 1], f - k)
            w = wide_ * (1 - 0.25 * t + 0.12 * noise.noise(Vector((t * 5, lag, 3))))
            grid.append([c + across_ * w * (x / (cols - 1) - 0.5) + Vector((0, 0.022 * math.sin(x * 2.1 + t * 4 + lag), 0)) for x in range(cols)])
        ends = [m.rng.uniform(0.62, 1.0) for _ in range(cols - 1)]
        for i in range(rows - 1):
            for x in range(cols - 1):
                t = (i + 1) / (rows - 1)
                gone = noise.noise(Vector((x * 0.9 + lag * 3, t * 6, lag))) > 0.34 and t > 0.3
                if t > ends[x] or gone:
                    continue
                q = [grid[i][x], grid[i][x + 1], grid[i + 1][x + 1], grid[i + 1][x]]
                if t + 1 / (rows - 1) > ends[x]:  # torn to a point
                    q = [grid[i][x], grid[i][x + 1], (grid[i + 1][x] + grid[i + 1][x + 1]) / 2 + Vector((m.rng.uniform(-0.03, 0.03), 0, -0.05))]
                shade = m.jit(mix(colour, SOOT, 0.35 + 0.5 * noise.noise(Vector((x * 2.0, t * 3, lag)))), 0.14)
                for face in (q, q[::-1]):
                    at = len(m.v)
                    m.poly(face, shade)
                    for v in m.v[at:]:
                        f = max(0, min(2.999, (start.z - v.z) / long * 3))
                        k = int(f)
                        rest = f - k
                        # Halfway into each piece it starts to follow the next one, so the cloth bends and never folds.
                        share = max(0, rest - 0.5) if k < 2 else 0
                        m.owner.append([("%s%d" % (name, k + 1), 1 - share)] + ([("%s%d" % (name, k + 2), share)] if share > 0 else []))

    def line(name, start, long, out_, bone, float_=False):
        pts = [start + Vector((0, 0, -long * k / 3)) + Vector(out_) * (k / 3) for k in range(4)]
        for k in range(3):
            more["%s%d" % (name, k + 1)] = (pts[k], pts[k + 1], bone if k == 0 else "%s%d" % (name, k))
        more[name + "End"] = (pts[3], pts[3] - up * 0.05, name + "3")
        for k in range(3):
            rope(m, [pts[k], pts[k + 1]], 0.012, frayed=5 if k == 2 and not float_ else 0)
            if k == 2 and float_:  # a cork float, worn to the wood
                c = pts[3]
                m.tube([c + up * 0.05, c + up * 0.03, c - up * 0.05, c - up * 0.075], [0.022, 0.048, 0.05, 0.022], m.jit(mix(OXIDE, SOOT, 0.45)), 10)
            m.give("%s%d" % (name, k + 1))

    behind = Vector((0, 0.085, 0))
    for i, (x, long, wide_) in enumerate(((-0.25, 0.95, 0.19), (-0.12, 1.30, 0.20), (0.02, 1.12, 0.21), (0.15, 1.42, 0.19), (0.27, 0.86, 0.18))):
        strip("Coat%s" % "ABCDE"[i], top + span * x + up * 0.075 + behind, long, wide_, (span.x * x * 0.25, 0.10, 0), B + "Spine2", OILSKIN, lag=i * 1.7 + 0.4)
    line("LineA", hipR - wide * 0.10 + up * 0.02, 0.62, (-0.02, 0.0, 0), B + "Pelvis", float_=True)
    line("LineB", shL + span * 0.12 - up * 0.04, 0.85, (0.03, 0.02, 0), B + "Spine2")
    return m, more, flame


def soften(ob, angle=42):
    """Joins the loose faces into whole surfaces, so light rolls round a post and only breaks at real edges."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    for e in bm.edges:
        e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(math.pi) < math.radians(angle)
    bm.to_mesh(ob.data)
    bm.free()


def skeleton(rest, more):
    arm = bpy.data.objects.new(NAME, bpy.data.armatures.new(NAME))
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for n in KEEP:
        bone = arm.data.edit_bones.new(n)
        bone.head, bone.tail = (0, 0, 0), (0, 0.12, 0)
        bone.matrix = Matrix.LocRotScale(rest[n][0], rest[n][1], None)
    for n in KEEP:
        if PARENTS[n]:
            arm.data.edit_bones[n].parent = arm.data.edit_bones[PARENTS[n]]
    for n, (a, b, parent) in more.items():
        bone = arm.data.edit_bones.new(n)
        bone.head, bone.tail, bone.parent = a, b, arm.data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def stretch(frame, hips):
    """The recorded pose on the longer skeleton: every bone turned the same way, only further from the last."""
    out = {B + "Pelvis": (hips, frame[B + "Pelvis"][1])}
    for n in KEEP[1:]:
        p = PARENTS[n]
        out[n] = (out[p][0] + (frame[n][0] - frame[p][0]) * STRETCH[n], frame[n][1])
    return out


def perform(arm, name, frames, floor):
    """Writes a move onto the skeleton, walking on the spot. Prints how fast its feet would carry it."""
    ahead = [f[B + "Pelvis"][0].y - f[B + "L Foot"][0].y for f in frames]
    last = len(frames) - 1
    travel = frames[-1][B + "Pelvis"][0] - frames[0][B + "Pelvis"][0]
    travel.z = 0
    moving = travel.length > 0.3
    order = list(range(last + 1))
    if moving:  # each gait starts as the left foot lands, so walking can turn into running mid-step
        k = max(order, key=lambda i: ahead[i])
        order = list(range(k, last + 1)) + list(range(1, k + 1))
    base = frames[0][B + "Pelvis"][0]
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data_create().action = action
    rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    was, soles = {}, []
    for f, i in enumerate(order):
        at = frames[i][B + "Pelvis"][0]
        sway = at - base - travel * (i / last if moving else 0)
        hips = Vector((sway.x * 1.5, sway.y * 1.5, at.z * LEGS + floor))
        pose = {n: Matrix.LocRotScale(p, q, None) for n, (p, q) in stretch(frames[i], hips).items()}
        soles.append([pose[B + s + " Foot"].translation.copy() for s in "LR"])
        for n in KEEP:
            p = PARENTS[n]
            local = rest[n].inverted() @ pose[n] if p is None else (rest[p].inverted() @ rest[n]).inverted() @ (pose[p].inverted() @ pose[n])
            bone = arm.pose.bones[n]
            bone.rotation_mode = "QUATERNION"
            q = local.to_quaternion()
            if n in was and was[n].dot(q) < 0:
                q.negate()
            was[n] = q
            bone.rotation_quaternion = q
            bone.keyframe_insert("rotation_quaternion", frame=f)
            if p is None:
                bone.location = local.translation
                bone.keyframe_insert("location", frame=f)
    print("[lamplighter] %-7s %3d frames, %.2f m/s, ankles %.2f to %.2f m" % (name, last, travel.length * LEGS * 30 / last, min(p.z for s in soles for p in s), max(p.z for s in soles for p in s)))


def key(arm, name, bends, last):
    """A move made by hand, as turns away from standing. Degrees about (x: forwards, y: roll, z: turn)."""
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data.action = action
    for bone in arm.pose.bones:
        turns = bends.get(bone.name, {0: (0, 0, 0), last: (0, 0, 0)})
        rest = bone.bone.matrix_local.to_quaternion()
        bone.rotation_mode, bone.location = "QUATERNION", Vector()
        for frame, (x, y, z) in turns.items():
            turn = (Matrix.Rotation(math.radians(z), 3, "Z") @ Matrix.Rotation(math.radians(y), 3, "Y") @ Matrix.Rotation(math.radians(x), 3, "X")).to_quaternion()
            bone.rotation_quaternion = rest.inverted() @ turn @ rest
            bone.keyframe_insert("rotation_quaternion", frame=frame)
        if bone.name == B + "Pelvis":
            for frame in (0, last):
                bone.keyframe_insert("location", frame=frame)


TAKE = {
    B + "Spine": {0: (0, 0, 0), 14: (12, 0, 0), 48: (13, 0, 0)}, B + "Spine1": {0: (0, 0, 0), 14: (13, 0, 0), 48: (14, 0, 0)},
    B + "Spine2": {0: (0, 0, 0), 15: (12, 0, 0), 48: (14, 0, 0)}, B + "Neck": {0: (0, 0, 0), 17: (10, 0, 0), 48: (14, 0, 0)},
    B + "L UpperArm": {0: (0, 0, 0), 9: (8, 0, 14), 20: (-84, 0, 8), 48: (-92, 0, 4)}, B + "R UpperArm": {0: (0, 0, 0), 9: (8, 0, -14), 23: (-70, 0, -10), 48: (-80, 0, -6)},
    B + "L Forearm": {0: (0, 0, 0), 12: (-30, 0, 0), 24: (-6, 0, 0), 48: (-2, 0, 0)}, B + "R Forearm": {0: (0, 0, 0), 12: (-34, 0, 0), 26: (-12, 0, 0), 48: (-8, 0, 0)},
    B + "L Hand": {0: (0, 0, 0), 12: (25, 0, 0), 26: (-12, 0, 0), 48: (6, 0, 0)}, B + "R Hand": {0: (0, 0, 0), 48: (0, 0, 0)},
}


def ease(t, a, b):
    """0 before a, 1 after b, and gently in between."""
    t = min(1.0, max(0.0, (t - a) / (b - a)))
    return t * t * (3 - 2 * t)


def fall(arm, last=96):
    """The bell has reached what walks in his coat. It staggers, its legs give way, and it goes down like a post that has burned through."""
    action = bpy.data.actions.new("Fall")
    action.use_fake_user = True
    arm.animation_data.action = action
    rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    joint = {n: rest[B + "L " + n].translation for n in ("Thigh", "Calf", "Foot")}
    thigh, shin = (joint["Thigh"] - joint["Calf"]).length, (joint["Calf"] - joint["Foot"]).length
    hips, ankle = rest[B + "Pelvis"].translation, joint["Foot"].z
    short = hips.z - joint["Foot"].z - thigh - shin  # the hips are not exactly over the joints of the legs
    for f in range(0, last + 1, 2):
        t = f / 30
        back, down = ease(t, 0.0, 0.30) * (1 - ease(t, 0.45, 0.95)), ease(t, 0.55, 1.45)
        tip = min(1.0, max(0.0, (t - 1.35) / 0.95)) ** 2.2
        shake = math.exp(-max(0.0, t - 2.3) * 7) * math.sin(max(0.0, t - 2.3) * 24) if t > 2.3 else 0.0
        knee, bend = 92 * down * (1 - tip * 0.94), -46 * math.sin(math.pi * down) * (1 - tip)
        lean = 87 * tip - 7 * back + 1.5 * shake
        a, c = math.radians(bend + lean), math.radians(bend + knee + lean)
        # From the knee up while it kneels, and from the foot up before that.
        high = ankle * (1 - down * 0.35) + shin * max(0.0, math.cos(c)) * (1 - down) + thigh * math.cos(a) + short * math.cos(math.radians(lean)) + 0.10 * tip
        ahead = thigh * math.sin(a) + 0.10 * down - 0.12 * back
        twist = math.sin(t * 9) * 5 * back
        reach = ease(t, 1.40, 1.95)
        turns = {
            B + "Pelvis": (lean, 3 * down, twist), B + "Spine": (-9 * back + 15 * down * (1 - tip), 0, twist), B + "Spine1": (-10 * back + 14 * down * (1 - tip) - 3 * shake, 0, -twist),
            B + "Spine2": (-8 * back + 10 * down * (1 - tip), 0, 0), B + "Neck": (-16 * back + 24 * down - 30 * tip, 0, 9 * tip), B + "Head": (-10 * back + 14 * down - 12 * tip - 3 * shake, 0, 24 * tip),
            B + "L Thigh": (bend, 0, 0), B + "R Thigh": (bend * 0.82, 0, 0), B + "L Calf": (knee, 0, 0), B + "R Calf": (knee * 0.97, 0, 0), B + "L Foot": (32 * down, 0, 0), B + "R Foot": (32 * down, 0, 0),
            B + "L UpperArm": (-62 * back - 12 * down - 74 * reach - 82 * tip, 0, 10 * back + 16 * reach + 14 * tip), B + "R UpperArm": (-50 * back - 8 * down - 112 * reach - 44 * tip, 0, -12 * back - 20 * reach - 26 * tip),
            B + "L Forearm": (-76 * back - 14 * down * (1 - reach) - 8 * reach * tip, 0, 0), B + "R Forearm": (-84 * back - 10 * down * (1 - reach) - 12 * reach * tip, 0, 0),
            B + "L Hand": (20 * back - 6 * tip, 0, 0), B + "R Hand": (24 * back - 4 * tip, 0, 0)}
        for bone in arm.pose.bones:
            x, y, z = turns.get(bone.name, (0, 0, 0))
            turn = (Matrix.Rotation(math.radians(z), 3, "Z") @ Matrix.Rotation(math.radians(y), 3, "Y") @ Matrix.Rotation(math.radians(x), 3, "X")).to_quaternion()
            own = rest[bone.name].to_quaternion()
            bone.rotation_mode = "QUATERNION"
            bone.rotation_quaternion = own.inverted() @ turn @ own
            bone.keyframe_insert("rotation_quaternion", frame=f)
            if bone.name == B + "Pelvis":
                bone.location = own.inverted() @ Vector((0, -ahead, high - hips.z))
                bone.keyframe_insert("location", frame=f)
    print("[lamplighter] Fall    thigh %.2f m, shin %.2f m, hips %.2f m" % (thigh, shin, hips.z))


def photographs(arm, flame):
    scene = bpy.context.scene
    scene.render.engine, scene.view_settings.view_transform = "BLENDER_EEVEE", "AgX"
    scene.render.resolution_x, scene.render.resolution_y = 560, 900
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.10, 0.115, 0.13, 1)
    scene.world = world
    ground = bpy.data.meshes.new("g")
    ground.from_pydata([(-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0)], [], [(0, 1, 2, 3)])
    lights = [("Moon", "SUN", 2.2, (0.65, 0.78, 1.0), (0.9, 0, 2.5)), ("Front", "SUN", 1.4, (1.0, 0.9, 0.8), (1.0, 0, -0.5))]
    extra = [bpy.data.objects.new("g", ground)]
    for n, kind, power, tint, turn in lights:
        lamp = bpy.data.lights.new(n, kind)
        lamp.energy, lamp.color = power, tint
        extra.append(bpy.data.objects.new(n, lamp))
        extra[-1].rotation_euler = turn
    glow = bpy.data.lights.new("Flame", "POINT")
    glow.energy, glow.color, glow.shadow_soft_size = 14, rgb("73FFB8"), 0.05
    extra.append(bpy.data.objects.new("Flame", glow))
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    cam.data.lens = 50
    extra.append(cam)
    for o in extra:
        scene.collection.objects.link(o)
    scene.camera = cam
    rest = arm.data.bones["Lamp"].matrix_local.inverted() @ flame
    for i, (action, frame, at, angle, away, high) in enumerate((
            ("Idle", 0, 1.62, 0.45, 6.6, 0.1), ("Idle", 0, 1.62, 1.57, 6.6, 0.1), ("Idle", 0, 1.62, 2.7, 6.6, 0.5), ("Walk", 0, 1.62, 1.35, 6.6, 0.0), ("Walk", 18, 1.62, 1.35, 6.6, 0.0),
            ("Hunt", 0, 1.62, 1.2, 6.6, 0.0), ("Hunt", 6, 1.62, 0.6, 6.6, 0.0), ("Listen", 120, 1.62, 0.8, 6.6, 0.0), ("Take", 40, 1.62, 0.9, 6.6, 0.0), ("Idle", 0, 2.75, 0.5, 2.0, -0.1),
            ("Idle", 0, 2.2, 2.6, 2.6, 0.2), ("Idle", 0, 0.45, 0.7, 2.3, 0.4), *(("Fall", f, 1.2, 1.3, 7.5, 0.8) for f in (10, 26, 40, 52, 60, 68, 96)))):
        arm.animation_data.action = bpy.data.actions[action]
        scene.frame_set(frame)
        glow_at = arm.pose.bones["Lamp"].matrix @ rest
        extra[3].location = glow_at + Vector((0, -0.16, 0))
        target = Vector((0, -0.05, at))
        cam.location = target + Vector((math.sin(angle) * away, -math.cos(angle) * away, high))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, "lamplighter_%02d.png" % i)
        bpy.ops.render.render(write_still=True)
    for o in extra:
        bpy.data.objects.remove(o)


def main():
    global PARENTS
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = 30
    os.makedirs(PREVIEWS, exist_ok=True)
    takes = {}
    for name, clip in MOTIONS.items():
        takes[name], PARENTS = recording(clip)
    stand = stretch(takes["Idle"][0], Vector((0, 0, takes["Idle"][0][B + "Pelvis"][0].z * LEGS)))
    # Its soles are as thick as its roots, not as a person's heel, so let it down onto the ground.
    floor = 0.12 - min(stand[B + s + " Foot"][0].z for s in "LR")
    stand = {n: (p + Vector((0, 0, floor)), q) for n, (p, q) in stand.items()}
    m, more, flame = build({n: p for n, (p, _) in stand.items()})
    assert len(m.owner) == len(m.v)
    ob = m.finish(sag=0, reach=0.45, rays=14, dirt_height=0.30, dirt_most=0.6)
    arm = skeleton(stand, more)
    groups = {b.name: ob.vertex_groups.new(name=b.name) for b in arm.data.bones}
    for i, owners in enumerate(m.owner):
        for bone, share in owners:
            groups[bone].add([i], share, "REPLACE")
    soften(ob)
    ob.name, arm.name = NAME + "_Body", NAME
    ob.parent = arm
    ob.modifiers.new("Bones", "ARMATURE").object = arm
    for name, frames in takes.items():
        perform(arm, name, frames, floor)
    key(arm, "Take", TAKE, 48)
    fall(arm)
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    if os.environ.get("LOOK_ONLY") != "1":
        arm.animation_data.action = None
        for bone in arm.pose.bones:
            bone.matrix_basis.identity()
        bpy.context.view_layer.update()
        bpy.ops.object.select_all(action="DESELECT")
        for o in (arm, ob):
            o.select_set(True)
        bpy.context.view_layer.objects.active = arm
        fbx = os.path.join(PROJECT, "Assets", "_Project", "Art", "PellLake", "Models", NAME + ".fbx")
        bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"ARMATURE", "MESH"}, colors_type="SRGB", apply_scale_options="FBX_SCALE_UNITS",
                                 mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                                 bake_anim_simplify_factor=0.2, bake_anim_force_startend_keying=True, path_mode="STRIP")
        forget_where(fbx)
        print("[lamplighter] fbx %d KB" % (os.path.getsize(fbx) // 1024))
    arm.animation_data.action = bpy.data.actions["Idle"]
    photographs(arm, flame)
    print("[lamplighter] %.2f m tall, %d triangles, %d bones, flame at %s" % (max(v.co.z for v in ob.data.vertices), tris, len(arm.data.bones), [round(x, 3) for x in flame]))
    if os.environ.get("LOOK_ONLY") != "1":
        for im in list(bpy.data.images):
            bpy.data.images.remove(im)
        arm.animation_data.action = bpy.data.actions["Idle"]
        scene.frame_set(0)
        blend = os.path.join(PROJECT, "ArtSource", "Blender", NAME + ".blend")
        scene.render.filepath = "_" * 1000  # or the end of the longer, older path stays in the file
        scene.render.filepath = "//"
        bpy.ops.outliner.orphans_purge(do_recursive=True)
        bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
        forget_where(blend)


main()
