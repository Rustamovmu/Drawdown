"""Bosun, the Farrows' dog: scruffy, one good ear, and a cork float on his collar in case he falls in."""
from parts import *  # noqa: F401,F403

COAT, SADDLE, PALE = mix(MUSTARD, WET, 0.55), mix(TAR, WET, 0.35), mix(BONE, DRY, 0.25)
UP = Vector((0, 0, 1))


class Skin:
    """Remembers which bones pull on which corners while the model is being built."""

    def __init__(self, model):
        self.m, self.pull = model, []

    def give(self, bones):
        """`bones` is {bone: weight} for everything added since last time, or a function of the position."""
        for p in self.m.v[len(self.pull):]:
            self.pull.append(bones(p) if callable(bones) else bones)


def loft(m, rings, colour, sides=10, caps=True):
    """A soft shape through (x, y, z, half width, half height) rings. `colour` is a function of the position."""
    pts = [Vector(r[:3]) for r in rings]
    loops = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        side = Vector((1, 0, 0))
        up = side.cross(d).normalized()
        w, h = rings[i][3:5]
        loops.append([p + side * math.cos(t) * w + up * math.sin(t) * h for t in (2 * math.pi * (k + 0.5) / sides for k in range(sides))])
    for a, b in zip(loops, loops[1:]):
        for k in range(sides):
            j = (k + 1) % sides
            quad = [a[k], a[j], b[j], b[k]]
            mid = sum(quad, Vector()) / 4
            m.poly(quad[::-1], m.jit(colour(mid), 0.1))
    if caps:
        m.poly(loops[0], m.jit(colour(pts[0]), 0.08))
        m.poly(loops[-1][::-1], m.jit(colour(pts[-1]), 0.08))


def tuft(m, root, tip, wide, colour):
    root, tip = Vector(root), Vector(tip)
    s = (tip - root).cross(Vector((0.3, 1, 0.2))).normalized() * wide
    both(m, [root - s, root + s, tip], m.jit(colour, 0.12))


def coat(p):
    if p.z > 0.545 and p.y > -0.24:
        return SADDLE
    if p.z < 0.40 or (p.y < -0.30 and p.z < 0.56):
        return PALE
    return COAT


def bosun():
    m = Model("Dog", 177)
    m.kind = PLAIN  # painted as it is, with no scanned surface over it
    skin = Skin(m)

    # ---- body ----
    loft(m, [(0, 0.37, 0.505, 0.05, 0.06), (0, 0.33, 0.505, 0.105, 0.12), (0, 0.19, 0.495, 0.122, 0.135), (0, 0.02, 0.492, 0.108, 0.118),
             (0, -0.14, 0.478, 0.132, 0.158), (0, -0.26, 0.485, 0.134, 0.168), (0, -0.345, 0.515, 0.098, 0.128), (0, -0.375, 0.53, 0.05, 0.07)], coat)
    for i in range(16):
        y = 0.30 - i * 0.038
        x = 0.028 * (-1) ** i
        tuft(m, (x, y, 0.598 + 0.012 * math.sin(i)), (x * 2.2, y + 0.085, 0.622 + 0.007 * (i % 3)), 0.034, SADDLE)
    for i in range(10):
        s = (-1) ** i
        tuft(m, (0.05 * s * (1 - i * 0.06), -0.35, 0.60 - i * 0.022), (0.055 * s, -0.405 - 0.01 * (i % 3), 0.525 - i * 0.022), 0.024, PALE)
    for i in range(8):
        s = (-1) ** i
        tuft(m, (0.07 * s, 0.05 - i * 0.03, 0.36), (0.075 * s, 0.10 - i * 0.03, 0.305), 0.022, PALE)

    def body_pull(p):
        k = min(1, max(0, (0.16 - p.y) / 0.32))
        k = k * k * (3 - 2 * k)
        return {"chest": k, "hips": 1 - k}
    skin.give(body_pull)

    # ---- legs ----
    for s, side in ((1, "L"), (-1, "R")):
        x = 0.082 * s
        leg = lambda p: PALE if p.z < 0.13 else COAT  # noqa: E731
        loft(m, [(x, -0.235, 0.47, 0.045, 0.07), (x, -0.235, 0.38, 0.045, 0.058), (x, -0.245, 0.25, 0.031, 0.036),
                 (x, -0.24, 0.12, 0.026, 0.028), (x, -0.25, 0.045, 0.029, 0.033)][::-1], leg, 8)
        loft(m, [(x, -0.222, 0.027, 0.03, 0.026), (x, -0.27, 0.03, 0.036, 0.03), (x, -0.305, 0.02, 0.028, 0.019)], leg, 8)
        for k in (-1, 0, 1):
            m.box((x + k * 0.017, -0.316, 0.008), (0.007, 0.016, 0.012), BLACK)
        tuft(m, (x, -0.21, 0.24), (x, -0.165, 0.19), 0.014, COAT)
        skin.give({"front" + side: 1.0})
        x = 0.09 * s
        loft(m, [(x * 0.85, 0.255, 0.50, 0.05, 0.085), (x, 0.24, 0.40, 0.052, 0.092), (x, 0.215, 0.29, 0.038, 0.055), (x, 0.265, 0.20, 0.027, 0.034),
                 (x, 0.315, 0.145, 0.023, 0.027), (x, 0.295, 0.05, 0.027, 0.03)][::-1], leg, 8)
        loft(m, [(x, 0.32, 0.027, 0.03, 0.026), (x, 0.27, 0.03, 0.035, 0.029), (x, 0.235, 0.02, 0.028, 0.019)], leg, 8)
        for k in (-1, 0, 1):
            m.box((x + k * 0.017, 0.226, 0.008), (0.007, 0.016, 0.012), BLACK)
        tuft(m, (x, 0.31, 0.30), (x, 0.375, 0.225), 0.02, PALE)
        tuft(m, (x, 0.32, 0.38), (x, 0.39, 0.30), 0.024, COAT)
        skin.give({"back" + side: 1.0})

    # ---- tail ----
    tip = lambda p: PALE if p.z > 0.76 else SADDLE  # noqa: E731
    loft(m, [(0, 0.34, 0.545, 0.03, 0.03), (0, 0.40, 0.60, 0.031, 0.034), (0, 0.445, 0.68, 0.031, 0.036), (0, 0.445, 0.77, 0.026, 0.032), (0, 0.41, 0.84, 0.008, 0.01)], tip, 7)
    for i in range(7):
        z = 0.61 + i * 0.034
        tuft(m, (0, 0.425 + 0.02 * math.sin(i * 0.5), z), (0.02 * (-1) ** i, 0.51 - 0.004 * i * i * 0.4, z + 0.01), 0.026, PALE if i > 3 else SADDLE)

    def tail_pull(p):
        k = min(1, max(0, (p.z - 0.62) / 0.1))
        return {"tail2": k, "tail1": 1 - k}
    skin.give(tail_pull)

    # ---- neck, collar and the cork float ----
    neck = lambda p: PALE if (p.y + 0.36) * 0.8 + (p.z - 0.62) * -0.45 < -0.035 else COAT  # noqa: E731
    loft(m, [(0, -0.245, 0.515, 0.10, 0.12), (0, -0.325, 0.61, 0.083, 0.10), (0, -0.385, 0.70, 0.071, 0.083), (0, -0.41, 0.76, 0.068, 0.075)], neck)
    for i in range(9):
        t = i / 8
        tuft(m, (0.05 * (-1) ** i, -0.25 - 0.11 * t, 0.60 + 0.13 * t), (0.075 * (-1) ** i, -0.175 - 0.10 * t, 0.585 + 0.14 * t), 0.024, COAT if i % 3 else SADDLE)

    def neck_pull(p):
        k = min(1, max(0, (p.z - 0.50) / 0.1))
        return {"neck": k, "chest": 1 - k}
    skin.give(neck_pull)
    axis = Vector((0, -0.55, 0.83)).normalized()
    ring(m, (0, -0.352, 0.65), (1, 0, 0), axis.cross(Vector((1, 0, 0))), 0.091, 0.0125, [m.jit(RED, 0.06)], 16, 5)
    cork = Vector((0, -0.445, 0.575))
    m.tube([cork + UP * 0.052, cork + UP * 0.022], 0.006, STEEL, 5)
    m.tube([cork + UP * h for h in (0.028, 0.02, -0.02, -0.028)], [0.014, 0.024, 0.024, 0.014], mix(DRY, MUSTARD, 0.3), 8)
    m.tube([cork + UP * 0.006, cork - UP * 0.006], 0.0252, RED, 8, caps=False)
    skin.give({"neck": 1.0})

    # The rope runs down to the grass and back to the kennel.
    rope = [(0.03, -0.27, 0.60), (0.12, -0.16, 0.36), (0.19, -0.02, 0.14), (0.28, 0.16, 0.022), (0.42, 0.30, 0.014), (0.47, 0.50, 0.014), (0.62, 0.62, 0.014), (0.80, 0.66, 0.03)]
    m.tube(rope, 0.0095, m.jit(DRY, 0.05), 5)

    def rope_pull(p):
        k = min(1, max(0, (p.z - 0.05) / 0.5))
        return {"neck": k, "root": 1 - k}
    skin.give(rope_pull)

    # ---- head ----
    def face(p):
        if p.y < -0.555 or (abs(p.x) < 0.022 and p.z > 0.82 and p.y < -0.44):
            return PALE
        return mix(COAT, SADDLE, 0.55) if p.z > 0.83 and p.y > -0.5 else COAT
    loft(m, [(0, -0.35, 0.79, 0.045, 0.045), (0, -0.385, 0.80, 0.077, 0.072), (0, -0.455, 0.808, 0.085, 0.078), (0, -0.52, 0.802, 0.069, 0.064),
             (0, -0.555, 0.789, 0.047, 0.043), (0, -0.62, 0.781, 0.039, 0.036), (0, -0.672, 0.778, 0.033, 0.03), (0, -0.69, 0.777, 0.02, 0.02)], face)
    loft(m, [(0, -0.672, 0.797, 0.021, 0.015), (0, -0.697, 0.796, 0.02, 0.017), (0, -0.708, 0.792, 0.011, 0.01)], lambda p: BLACK, 8)
    for s in (-1, 1):
        eye = Vector((0.05 * s, -0.528, 0.826))
        m.tube([eye, eye + Vector((0.006 * s, -0.011, 0.002))], [0.0135, 0.009], BLACK, 8, mat=GLASS)
        tuft(m, eye + Vector((0.0, 0.004, 0.016)), eye + Vector((0.016 * s, -0.022, 0.03)), 0.012, PALE)
        for k in range(4):  # whiskers and cheeks
            tuft(m, (0.045 * s, -0.56 - k * 0.025, 0.765), (0.062 * s, -0.545 - k * 0.022, 0.72 - 0.006 * (k % 2)), 0.013, PALE)
        tuft(m, (0.078 * s, -0.44, 0.785), (0.105 * s, -0.40, 0.74), 0.022, COAT)
        tuft(m, (0.075 * s, -0.40, 0.775), (0.09 * s, -0.355, 0.725), 0.022, SADDLE)
    m.box((0, -0.60, 0.7485), (0.05, 0.13, 0.004), mix(OXIDE, BLACK, 0.45))
    skin.give({"head": 1.0})

    loft(m, [(0, -0.495, 0.742, 0.042, 0.014), (0, -0.575, 0.734, 0.034, 0.0135), (0, -0.645, 0.735, 0.025, 0.011), (0, -0.662, 0.738, 0.013, 0.006)], lambda p: PALE, 8)
    m.box((0, -0.595, 0.7475), (0.036, 0.105, 0.007), rgb("9C5148"), rot=(0.03, 0, 0))
    for k in range(3):
        tuft(m, (0.012 * (k - 1), -0.64, 0.728), (0.014 * (k - 1), -0.625, 0.685), 0.012, PALE)
    skin.give({"jaw": 1.0})

    # One ear stands up. The other gave up years ago.
    def ear(points, dark):
        f, b = [Vector(p) for p in points], Vector((0, 0.014, 0.004))
        m.poly(f, m.jit(mix(OXIDE, COAT, 0.55)))
        m.poly([p + b for p in f][::-1], m.jit(dark))
        for i in range(len(f)):
            j = (i + 1) % len(f)
            m.poly([f[i], f[i] + b, f[j] + b, f[j]], m.jit(dark))
    ear([(0.028, -0.425, 0.868), (0.082, -0.41, 0.845), (0.088, -0.415, 0.93), (0.066, -0.42, 0.985)], SADDLE)
    skin.give({"earL": 1.0})
    ear([(-0.082, -0.41, 0.845), (-0.028, -0.425, 0.868), (-0.05, -0.425, 0.935), (-0.085, -0.42, 0.925)], SADDLE)
    ear([(-0.115, -0.468, 0.862), (-0.085, -0.425, 0.928), (-0.048, -0.43, 0.937), (-0.075, -0.475, 0.90)], SADDLE)
    skin.give({"earR": 1.0})

    ob = m.finish(sag=0, reach=0.35, rays=14, dirt_height=0.05, dirt_most=0.55)
    return rig(ob, skin.pull), 2.3, 0.45


BONES = {  # name: (from, to, parent)
    "root": ((0, 0.1, 0), (0, 0.1, 0.15), None),
    "hips": ((0, 0.30, 0.50), (0, 0.05, 0.49), "root"),
    "chest": ((0, 0.05, 0.49), (0, -0.27, 0.50), "hips"),
    "neck": ((0, -0.27, 0.54), (0, -0.40, 0.72), "chest"),
    "head": ((0, -0.40, 0.755), (0, -0.68, 0.78), "neck"),
    "jaw": ((0, -0.485, 0.75), (0, -0.66, 0.737), "head"),
    "earL": ((0.056, -0.418, 0.86), (0.07, -0.418, 0.97), "head"),
    "earR": ((-0.056, -0.418, 0.86), (-0.07, -0.418, 0.93), "head"),
    "tail1": ((0, 0.345, 0.55), (0, 0.44, 0.66), "hips"),
    "tail2": ((0, 0.44, 0.66), (0, 0.42, 0.84), "tail1"),
    "frontL": ((0.082, -0.235, 0.43), (0.082, -0.245, 0.03), "chest"),
    "frontR": ((-0.082, -0.235, 0.43), (-0.082, -0.245, 0.03), "chest"),
    "backL": ((0.09, 0.25, 0.46), (0.09, 0.30, 0.03), "hips"),
    "backR": ((-0.09, 0.25, 0.46), (-0.09, 0.30, 0.03), "hips"),
}

# Degrees about (x: nose down, y: roll, z: turn), by frame at 30 a second.
MOVES = {
    "Idle": {
        "chest": {0: (0, 0, 0), 24: (-0.9, 0, 0), 48: (0, 0, 0), 72: (-0.9, 0, 0), 96: (0, 0, 0)},
        "neck": {0: (0, 0, 0), 20: (-2, 0, 5), 44: (-1, 0, 5), 60: (2, 0, -6), 82: (1, 0, -5), 96: (0, 0, 0)},
        "head": {0: (0, 0, 0), 18: (-3, 0, 9), 44: (-1, 3, 9), 58: (3, 0, -10), 82: (1, -3, -8), 96: (0, 0, 0)},
        "earL": {0: (0, 0, 0), 58: (0, 0, 0), 61: (-16, 0, 14), 64: (5, 0, 0), 67: (0, 0, 0), 96: (0, 0, 0)},
        "earR": {0: (0, 0, 0), 30: (0, 0, 0), 33: (-10, 0, 0), 37: (0, 0, 0), 96: (0, 0, 0)},
        "tail1": {i * 8: (0, 0, 17 * (-1) ** i if 0 < i < 12 else 0) for i in range(13)},
        "tail2": {0: (0, 0, 0), **{i * 8 + 3: (0, 0, 20 * (-1) ** i if 0 < i < 11 else 0) for i in range(12)}, 96: (0, 0, 0)},
    },
    "Bark": {
        "chest": {0: (0, 0, 0), 1: (3, 0, 0), 3: (-10, 0, 0), 6: (-5, 0, 0), 9: (2, 0, 0), 14: (0, 0, 0)},
        "neck": {0: (0, 0, 0), 1: (7, 0, 0), 3: (-15, 0, 0), 6: (-9, 0, 0), 9: (3, 0, 0), 14: (0, 0, 0)},
        "head": {0: (0, 0, 0), 1: (5, 0, 0), 3: (-13, 0, 0), 6: (-7, 0, 0), 9: (4, 0, 0), 14: (0, 0, 0)},
        "jaw": {0: (0, 0, 0), 1: (12, 0, 0), 3: (36, 0, 0), 5: (30, 0, 0), 8: (3, 0, 0), 14: (0, 0, 0)},
        "earL": {0: (0, 0, 0), 3: (-24, 0, 0), 8: (8, 0, 0), 14: (0, 0, 0)},
        "earR": {0: (0, 0, 0), 3: (-30, 0, 0), 8: (10, 0, 0), 14: (0, 0, 0)},
        "frontL": {0: (0, 0, 0), 3: (14, 0, 0), 9: (-2, 0, 0), 14: (0, 0, 0)},
        "frontR": {0: (0, 0, 0), 3: (18, 0, 0), 9: (-2, 0, 0), 14: (0, 0, 0)},
        "tail1": {0: (0, 0, 0), 3: (-14, 0, 8), 8: (4, 0, -8), 14: (0, 0, 0)},
        "tail2": {0: (0, 0, 0), 4: (-10, 0, 10), 9: (4, 0, -8), 14: (0, 0, 0)},
    },
    "Listen": {
        "neck": {0: (-8, 5, 0), 27: (-8, 5, 0), 34: (-9, -5, 0), 61: (-9, -5, 0), 68: (-8, 5, 0)},
        "head": {0: (4, 25, 4), 26: (4, 26, 4), 33: (3, -22, -4), 60: (3, -23, -4), 68: (4, 25, 4)},
        "earL": {0: (12, 0, 0), 28: (12, 0, 0), 31: (-8, 0, 0), 35: (12, 0, 0), 68: (12, 0, 0)},
        "earR": {0: (18, 0, 0), 34: (24, 0, 0), 68: (18, 0, 0)},
        "tail1": {0: (-6, 0, 0), 68: (-6, 0, 0)},
        "tail2": {0: (-4, 0, 0), 34: (-4, 0, 6), 68: (-4, 0, 0)},
    },
}


def rig(ob, pull):
    scene = bpy.context.scene
    scene.render.fps = 30
    arm = bpy.data.objects.new("Bosun", bpy.data.armatures.new("Bosun"))
    scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (a, b, parent) in BONES.items():
        bone = arm.data.edit_bones.new(name)
        bone.head, bone.tail = a, b
        if parent:
            bone.parent = arm.data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")

    groups = {name: ob.vertex_groups.new(name=name) for name in BONES}
    for i, bones in enumerate(pull):
        for name, weight in bones.items():
            if weight > 0:
                groups[name].add([i], weight, "REPLACE")
    ob.parent = arm
    ob.modifiers.new("Bones", "ARMATURE").object = arm

    arm.animation_data_create()
    for move, bones in MOVES.items():
        action = bpy.data.actions.new(move)
        action.use_fake_user = True
        arm.animation_data.action = action
        last = max(max(keys) for keys in bones.values())
        for bone in arm.pose.bones:
            rest = bone.bone.matrix_local.to_quaternion()
            bone.rotation_mode = "QUATERNION"
            for frame, (x, y, z) in bones.get(bone.name, {0: (0, 0, 0), last: (0, 0, 0)}).items():
                turn = (Matrix.Rotation(math.radians(z), 3, "Z") @ Matrix.Rotation(math.radians(y), 3, "Y") @ Matrix.Rotation(math.radians(x), 3, "X")).to_quaternion()
                bone.rotation_quaternion = rest.inverted() @ turn @ rest
                bone.keyframe_insert("rotation_quaternion", frame=frame)
    arm.animation_data.action = bpy.data.actions["Idle"]
    scene.frame_set(0)
    return ob


MODELS = {"dog": bosun}
