"""Turns free, realistic people and recorded motion into the cast of the game. Run fetch_people.py first.

blender --background --factory-startup --python people.py -- <download folder> <project folder> <preview folder>
"""
import glob
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402
from parts import *  # noqa: E402,F403

DOWNLOADS, PROJECT, PREVIEWS = sys.argv[sys.argv.index("--") + 1:]
PEOPLE = os.path.join(PROJECT, "Assets", "_Project", "Art", "People")
TALLER, SMALLER_HEAD = 1.12, 0.945  # the model is about eleven, Wren is fifteen
FACES = {"AK_09_EyeBlinkLeft": "BlinkLeft", "AK_10_EyeBlinkRight": "BlinkRight", "AK_25_JawOpen": "JawOpen", "AK_03_BrowInnerUp": "BrowsUp",
         "AK_01_BrowDownLeft": "BrowDownLeft", "AK_02_BrowDownRight": "BrowDownRight", "AK_44_MouthSmileLeft": "SmileLeft",
         "AK_45_MouthSmileRight": "SmileRight", "AK_21_EyeWideLeft": "EyeWideLeft", "AK_22_EyeWideRight": "EyeWideRight"}
MOTIONS = {"Idle": "idle_neutral_01", "LookAround1": "idle_look_around_01", "LookAround2": "idle_look_around_02", "WalkSlow": "walk_slow_01",
           "Walk": "walk_neutral", "WalkFast": "walk_fast_01", "Jog": "run_neutral", "Run": "run_fast_01",
           "Limp": "walk_injured", "LimpRun": "run_injured", "OutOfBreath": "idle_breathe_02"}
SNEAKS = {"Crouch_Idle_Loop": "CrouchIdle", "Crouch_Fwd_Loop": "CrouchWalk", "Interact": "Reach", "PickUp_Table": "PickUp"}
FIGHTS = {"Jump_Start": "JumpUp", "Jump_Loop": "InTheAir", "Jump_Land": "Land", "Roll": "Roll", "Punch_Jab": "Jab", "Punch_Cross": "Cross",
          "Hit_Chest": "Hurt", "Death01": "Fall"}
CLIMBS = {"ClimbUp_1m": "ClimbUp", "Melee_Hook": "Hook", "Hit_Knockback": "KnockedDown", "LayToIdle": "GetUp", "Idle_Shield_Loop": "Held"}


def new_file():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 30


def bring_in(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


def only(objects, active):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active


# ---- paint ----

def pixels(path):
    im = bpy.data.images.load(path)
    w, h = im.size
    return np.array(im.pixels[:], np.float32).reshape(h, w, 4)[..., :3]


def picture(name, rgb_, size):
    h, w = rgb_.shape[:2]
    im = bpy.data.images.new(name, w, h)
    im.pixels.foreach_set(np.dstack([np.clip(rgb_, 0, 1), np.ones((h, w), np.float32)]).astype(np.float32).ravel())
    if w != size:
        im.scale(size, size)
    im.filepath_raw, im.file_format = os.path.join(PEOPLE, name + ".png"), "PNG"
    im.save()


def average(x, r):
    """Mean over a square, for every pixel at once."""
    p = np.pad(x, ((r + 1, r), (r + 1, r)) + ((0, 0),) * (x.ndim - 2), mode="edge").cumsum(0, dtype=np.float64).cumsum(1)
    k = 2 * r + 1
    return ((p[k:, k:] - p[:-k, k:] - p[k:, :-k] + p[:-k, :-k]) / (k * k)).astype(np.float32)


def brushed(x, r):
    """Gouache: every spot takes the calmest patch of colour next to it, which keeps edges and loses photo grain."""
    mean, grey = average(x, r), x.mean(2)
    spread = average(grey * grey, r) - average(grey, r) ** 2
    best, out = np.full(grey.shape, np.inf, np.float32), np.zeros_like(x)
    for dy in (-r, r):
        for dx in (-r, r):
            s = np.roll(spread, (dy, dx), (0, 1))
            pick = s < best
            best[pick] = s[pick]
            out[pick] = np.roll(mean, (dy, dx), (0, 1))[pick]
    return out


def dye(x, where, colour, usual):
    """Repaints cloth. Folds and shadows stay, because only the brightness of the old colour is kept."""
    light = x.max(2) / usual
    return np.where(where[..., None], np.array(colour, np.float32) * np.clip(light, 0, 1.35)[..., None], x)


def srgb(colour):
    c = np.array(colour[:3], np.float32)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - 0.055)


def paint_clothes():
    x = pixels(os.path.join(DOWNLOADS, "rocketbox", "cf001_body_color.tga"))
    h, w = x.shape[:2]
    rows, cols = np.mgrid[0:h, 0:w].astype(np.float32)
    down, across = 1 - rows / h, cols / w  # as seen when looking at the picture
    r, g, b = x[..., 0], x[..., 1], x[..., 2]
    # The maker's print near the hem is painted over with the shirt next to it.
    print_ = (across > 0.565) & (across < 0.615) & (down > 0.705) & (down < 0.74)
    x[print_] = np.roll(x, int(0.06 * w), 1)[print_]
    label = (across > 0.855) & (across < 0.882) & (down > 0.640) & (down < 0.665)
    x[label] = np.roll(x, int(0.03 * w), 1)[label]
    r, g, b = x[..., 0], x[..., 1], x[..., 2]
    violet = (np.minimum(r, b) - g) > 0.10
    shoes = violet & (down < 0.30) & ((across < 0.33) | (across > 0.67))
    x = dye(x, violet & ~shoes, srgb(MUSTARD), 0.78)
    x = dye(x, shoes, srgb(RED), 0.64)
    pale = (x.max(2) - x.min(2) < 0.035) & (down < 0.60) & (x.max(2) > 0.25)
    x = np.where(pale[..., None], x * np.array([1.0, 0.95, 0.84], np.float32), x)
    jeans = (down > 0.618) & ((across < 0.335) | (across > 0.665))
    x = np.where(jeans[..., None], x * np.array([0.66, 0.70, 0.74], np.float32), x)
    # A stripe across the chest and back, because plain shirts come later.
    shirt = violet & ~shoes
    for a, c in (((0.262, 0.285), RED), ((0.292, 0.300), BONE), ((0.540, 0.563), RED), ((0.570, 0.578), BONE)):
        x = dye(x, shirt & (down > a[0]) & (down < a[1]), srgb(c), 0.78)
    picture("Wren_Body", brushed(x, 5) * 0.75 + x * 0.25, 2048)


def paint_head():
    x = pixels(os.path.join(DOWNLOADS, "rocketbox", "cf001_head_color.tga"))
    picture("Wren_Head", brushed(x, 3) * 0.55 + x * 0.45, 2048)


def bumps(part):
    x = pixels(os.path.join(DOWNLOADS, "rocketbox", "cf001_%s_normal.tga" % part))
    # A real bump map agrees with itself: which way is "up" can be worked out instead of guessed.
    nx, ny = x[..., 0] - 0.5, x[..., 1] - 0.5
    agree = float((np.gradient(nx, axis=0) * np.gradient(ny, axis=1)).sum())
    if agree < 0:
        x[..., 1] = 1 - x[..., 1]
    print("[people] %s bumps: %s" % (part, "flipped for Unity" if agree < 0 else "already right for Unity"))
    picture("Wren_%s_Normal" % part.capitalize(), x, 1024)


# ---- body ----

def grow_up(ob, arm):
    ob.data.name = ob.name = "Wren"
    keys = ob.data.shape_keys
    for k in list(keys.key_blocks)[1:]:
        if k.name in FACES:
            k.name = FACES[k.name]
        else:
            ob.shape_key_remove(k)
    for o in (arm, ob):
        o.animation_data_clear()
    for old in list(bpy.data.actions):
        bpy.data.actions.remove(old)
    only([arm, ob], arm)
    arm.scale = [s * TALLER for s in arm.scale]
    arm.location *= TALLER
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    arm.name = arm.data.name = "Rig"

    head = {"Bip01 Head"} | {b.name for b in arm.data.bones["Bip01 Head"].children_recursive}
    pivot = arm.data.bones["Bip01 Head"].head_local.copy()
    names = {g.index: g.name for g in ob.vertex_groups}
    share = [sum(g.weight for g in v.groups if names[g.group] in head) for v in ob.data.vertices]
    for block in keys.key_blocks:
        for i, s in enumerate(share):
            if s > 0:
                p = block.data[i].co
                block.data[i].co = p.lerp(pivot + (p - pivot) * SMALLER_HEAD, s)
    for v in ob.data.vertices:
        v.co = keys.key_blocks[0].data[v.index].co

    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    bones = arm.data.edit_bones
    for n in head:
        b = bones[n]
        b.head, b.tail = pivot + (b.head - pivot) * SMALLER_HEAD, pivot + (b.tail - pivot) * SMALLER_HEAD
    for side in "LR":  # shoulders hang from the chest, as Unity expects, not from the neck
        bones["Bip01 %s Clavicle" % side].parent = bones["Bip01 Spine2"]
    bpy.ops.object.mode_set(mode="OBJECT")


def ponytail(ob, arm):
    """Three bones down the ponytail, so it can swing."""
    pivot = arm.data.bones["Bip01 Head"].head_local
    v = ob.data.vertices
    head = ob.vertex_groups["Bip01 Head"].index

    def behind(p):
        """It is one piece with her head, so it is found by where it hangs: behind the skull, below the hair band."""
        p = (p - pivot) / (TALLER * SMALLER_HEAD)
        return p.z < 0.05 and p.y > (0.054 if p.z < -0.055 else 0.094)
    hair = [q.index for q in v if behind(q.co) and any(g.group == head and g.weight > 0.5 for g in q.groups)]
    assert hair, "no ponytail found"
    top, low = max(v[i].co.z for i in hair), min(v[i].co.z for i in hair)

    def middle(z):
        near = sorted(hair, key=lambda i: abs(v[i].co.z - z))[:10]
        return Vector((0, sum(v[i].co.y for i in near) / len(near), z))
    knots = [middle(top - 0.012), middle(top - (top - low) * 0.36), middle(top - (top - low) * 0.68), middle(low + 0.004)]
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    parent = arm.data.edit_bones["Bip01 Head"]
    for n in range(3):
        b = arm.data.edit_bones.new("Ponytail%d" % (n + 1))
        b.head, b.tail, b.parent = knots[n], knots[n + 1], parent
        parent = b
    end = arm.data.edit_bones.new("Ponytail4")
    end.head, end.tail, end.parent = knots[3], knots[3] + (knots[3] - knots[2]) * 0.3, parent
    bpy.ops.object.mode_set(mode="OBJECT")
    groups = [ob.vertex_groups.new(name="Ponytail%d" % (n + 1)) for n in range(3)]
    zs = [k.z for k in knots]
    for i in hair:
        z = v[i].co.z
        # Each bone takes over from the one above it, softly.
        spot = float(np.interp(-z, [-q for q in zs], [0, 1, 2, 3]))
        pull = [max(0.0, 1 - abs(spot - 0.5 - n)) for n in range(3)]
        pull[0] += max(0.0, 0.5 - spot)
        pull[2] += max(0.0, spot - 2.5)
        stay = max(0.0, 1 - spot / 0.35)
        for g in ob.vertex_groups:
            if not g.name.startswith("Ponytail"):
                g.remove([i])
        for g, p in zip(groups, pull):
            if p > 0:
                g.add([i], p / sum(pull) * (1 - stay), "REPLACE")
        if stay > 0:
            ob.vertex_groups["Bip01 Head"].add([i], stay, "REPLACE")
    print("[people] ponytail: %d corners, %.2f m long" % (len(hair), top - low))


def strap(ob, arm, shoulder, hip, colour, cloth=None):
    """Webbing cut from her own shirt and lifted a little, so it bends exactly as the shirt does and never sinks in."""
    band = ob.copy()
    band.data = ob.data.copy()
    band.name = band.data.name = "Strap"
    band.shape_key_clear()
    bpy.context.scene.collection.objects.link(band)
    along = (shoulder - hip).normalized()
    wide = along.cross(Vector((0, 1, 0))).normalized()
    bm = bmesh.new()
    bm.from_mesh(band.data)
    uv = bm.loops.layers.uv.active

    def shirt(face):
        u, v = (sum(l[uv].uv[k] for l in face.loops) / len(face.loops) for k in (0, 1))
        return face.material_index == 0 and 0.335 < u < 0.67 and 0.25 < v < 0.94
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not (cloth or shirt)(f)], context="FACES")
    for side in (-1, 1):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=shoulder + wide * 0.019 * side, plane_no=wide * side, clear_outer=True)
    bm.normal_update()
    out = {v: v.normal.copy() for v in bm.verts}
    for v in bm.verts:  # going round her side the slanted cut would grow into a wedge, so it is drawn in there
        middle = shoulder.z - (v.co.x - shoulder.x) * wide.x / wide.z
        v.co.z = middle + (v.co.z - middle) * float(np.interp(v.co.x, (0.06, 0.13), (1.0, 0.48)))
    for v in bm.verts:
        v.co += out[v] * 0.007
    rim = [e for e in bm.edges if e.is_boundary]
    made = bmesh.ops.extrude_edge_only(bm, edges=rim)["geom"]
    for v in made:
        if isinstance(v, bmesh.types.BMVert):
            v.co -= min(out.items(), key=lambda q: (q[0].co - v.co).length_squared if q[0].is_valid else 9)[1] * 0.009
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(band.data)
    bm.free()
    band.data.materials.clear()
    paint = band.data.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
    for c in paint.data:
        c.color = (*colour[:3], 1)
    return band


def satchel(ob, arm, cloth=None):
    """No free satchel was good enough. Canvas, a flap, and a rolled map that never fits."""
    tree = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    shoulder, hip = Vector((-0.075, 0.03, 1.30)), Vector((0.15, 0.03, 0.93))
    canvas, leather = mix(SAGE, WET, 0.35), mix(OXIDE, WET, 0.4)
    band = strap(ob, arm, shoulder, hip, leather, cloth)
    m = Model("Satchel", 31)
    m.kind = PLAIN  # painted as it is, with no scanned surface over it
    # It rides behind her left hip, out of the way of her arm.
    way = Vector((math.sin(math.radians(38)), math.cos(math.radians(38)), 0))
    high = 0.875
    back = tree.ray_cast(Vector((0.03, 0.03, high)) + way * 0.6, -way, 0.6)[0]
    top = back + way * 0.034 + Vector((0, 0, 0.075))
    m.M = Matrix.Translation(back + way * 0.036) @ Matrix.Rotation(math.radians(52), 4, "Z") @ Matrix.Rotation(-0.06, 4, "Y")
    m.box((0, 0, 0), (0.060, 0.225, 0.155), m.jit(canvas, 0.05), taper=0.9)
    m.box((0.005, 0, 0.040), (0.066, 0.236, 0.086), m.jit(mix(canvas, TAR, 0.18), 0.05), taper=0.94)
    for y in (-0.062, 0.062):
        m.box((0.039, y, 0.0), (0.007, 0.021, 0.100), m.jit(leather, 0.05))
        m.box((0.044, y, -0.022), (0.005, 0.028, 0.021), STEEL)
    for y in (-0.114, 0.114):
        m.box((0, y, 0.068), (0.028, 0.010, 0.075), m.jit(leather, 0.05))
    m.tube([Vector((-0.006, -0.105, 0.092)), Vector((-0.006, 0.150, 0.104))], 0.015, m.jit(BONE, 0.04), 9)
    m.tube([Vector((-0.006, 0.010, 0.0974)), Vector((-0.006, 0.020, 0.0979))], 0.0163, RED, 9)
    bag = m.finish(sag=0, reach=0.12, rays=14, ground=False)
    bag.data.materials[0].name = "Satchel"
    band.data.materials.append(bag.data.materials[0])

    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    b = arm.data.edit_bones.new("Satchel")
    b.head, b.tail, b.parent = top, top - Vector((0, 0, 0.14)), arm.data.edit_bones["Bip01 Pelvis"]
    end = arm.data.edit_bones.new("SatchelEnd")
    end.head, end.tail, end.parent = b.tail, b.tail - Vector((0, 0, 0.03)), b
    bpy.ops.object.mode_set(mode="OBJECT")
    bag.vertex_groups.new(name="Satchel").add(range(len(bag.data.vertices)), 1.0, "REPLACE")
    for m_ in list(band.modifiers):
        band.modifiers.remove(m_)
    only([bag, band], bag)
    bpy.ops.object.join()
    bag.parent = arm
    bag.modifiers.new("Bones", "ARMATURE").object = arm
    return bag


# ---- motion ----

def turn(matrix):
    return matrix.to_quaternion().normalized()


def borrow(arm, name, path, most=None):
    """Copies a recorded move onto her skeleton, bone by bone. Both skeletons name and turn their bones the same way.

    `most` keeps only that many frames of a long one, and lets its end run into its beginning."""
    known = set(bpy.data.actions)
    things = bring_in(path)
    src = next(o for o in things if o.type == "ARMATURE")
    first, last = (int(f) for f in src.animation_data.action.frame_range)
    rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    order = [b.name for b in arm.data.bones if b.name in src.pose.bones]
    parents = {n: (arm.data.bones[n].parent.name if arm.data.bones[n].parent else None) for n in rest}
    top = order[0]
    size, frames, ahead = None, [], []
    for frame in range(first, last + 1):
        bpy.context.scene.frame_set(frame)
        world = src.matrix_world
        pose, turns = {}, {}
        for n in order:
            q = turn(world @ src.pose.bones[n].matrix)
            if n == top:
                place = world @ src.pose.bones[n].head
                size = size or rest[n].translation.z / 0.92
                base, pose[n] = rest[n], Matrix.LocRotScale(place * size, q, None)
            else:
                base = pose[parents[n]] @ rest[parents[n]].inverted() @ rest[n]
                pose[n] = Matrix.LocRotScale(base.translation, q, None)
            turns[n] = turn(base.inverted() @ pose[n])
        frames.append((pose[top], turns))
        ahead.append(pose[top].translation.y - pose["Bip01 L Foot"].translation.y)

    if most and len(frames) > most + 24:
        for i in range(24):
            (a, x), (b, y), k = frames[most + i], frames[i], i / 24
            y = {n: q if q.dot(x[n]) >= 0 else -q for n, q in y.items()}
            body = Matrix.LocRotScale(a.translation.lerp(b.translation, k), turn(a).slerp(turn(b), k), None)
            frames[i] = (body, {n: x[n].slerp(y[n], k) for n in y})
        frames = frames[:most] + [frames[0]]
        last = first + most

    travel = frames[-1][0].translation - frames[0][0].translation
    travel.z = 0
    if travel.length > 0.3:  # every gait starts as the left foot lands, so walking can turn into running mid-step
        k = max(range(len(frames)), key=lambda i: ahead[i])
        start = frames[k][0].translation * Vector((1, 1, 0))
        turned = [(p, t, -start) for p, t in frames[k:]] + [(p, t, travel - start) for p, t in frames[1:k + 1]]
    else:
        turned = [(p, t, Vector()) for p, t in frames]

    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data_create().action = action
    was = {}
    for f, (body, turns, shift) in enumerate(turned):
        spot = body.copy()
        spot.translation += shift
        arm.pose.bones[top].location = (rest[top].inverted() @ spot).translation
        arm.pose.bones[top].keyframe_insert("location", frame=f)
        for n, q in turns.items():
            q = q.copy()
            if n in was and was[n].dot(q) < 0:
                q.negate()
            was[n] = q
            arm.pose.bones[n].rotation_mode = "QUATERNION"
            arm.pose.bones[n].rotation_quaternion = q
            arm.pose.bones[n].keyframe_insert("rotation_quaternion", frame=f)
    for o in things:
        bpy.data.objects.remove(o)
    for old in set(bpy.data.actions) - known - {action}:  # the files also hold helpers that move whole objects
        bpy.data.actions.remove(old)
    print("[people] %s: %d frames, %.2f m/s" % (name, last - first, travel.length * 30 / (last - first)))


def grip(arm):
    """A right hand closed around a handle."""
    action = bpy.data.actions.new("Grip")
    action.use_fake_user = True
    arm.animation_data.action = action
    for b in arm.pose.bones:
        b.rotation_quaternion, b.location = Quaternion(), Vector()
        b.keyframe_insert("rotation_quaternion", frame=0)
        b.keyframe_insert("rotation_quaternion", frame=10)
    bone = arm.data.bones
    across = (bone["Bip01 R Finger4"].head_local - bone["Bip01 R Finger1"].head_local).normalized()
    knuckles = (bone["Bip01 R Finger1"].head_local + bone["Bip01 R Finger4"].head_local) / 2
    ahead = (knuckles - bone["Bip01 R Hand"].head_local).normalized()
    palm = across.cross(ahead).normalized()
    if palm.x < 0:  # with her arms out, her right palm looks towards her body
        palm.negate()
    curl = ahead.cross(palm).normalized()  # turning about this brings the fingertips to the palm
    for finger in range(5):
        for joint, share in (("", 0.8), ("1", 1.1), ("2", 0.8)):
            n = "Bip01 R Finger%d%s" % (finger, joint)
            q = turn(bone[n].matrix_local)
            axis, bend = (curl, 66) if finger else ((ahead * 0.6 + curl * 0.4).normalized(), 20)
            arm.pose.bones[n].rotation_quaternion = Quaternion(q.inverted() @ axis, math.radians(bend * share))
            for f in (0, 10):
                arm.pose.bones[n].keyframe_insert("rotation_quaternion", frame=f)


def save(objects, name, active, loose=0.2, moves=True):
    # The exporter writes whatever pose a skeleton is in as its neutral one, and Unity measures every joint from that.
    for arm in (o for o in objects if o.type == "ARMATURE"):
        arm.animation_data.action = None
        for bone in arm.pose.bones:
            bone.matrix_basis.identity()
    bpy.context.view_layer.update()
    only(objects, active)
    fbx = os.path.join(PEOPLE, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"ARMATURE", "MESH"}, colors_type="SRGB", apply_scale_options="FBX_SCALE_UNITS",
                             mesh_smooth_type="FACE", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=moves, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_simplify_factor=loose, bake_anim_force_startend_keying=True, path_mode="STRIP")
    forget_where(fbx)
    print("[people] %s.fbx %d KB" % (name, os.path.getsize(fbx) // 1024))


def wren():
    new_file()
    things = bring_in(os.path.join(DOWNLOADS, "rocketbox", "Female_Child_01_facial.fbx"))
    arm, ob = next(o for o in things if o.type == "ARMATURE"), next(o for o in things if o.type == "MESH")
    for old, new in (("cf001_body", "Wren_Body"), ("cf001_head", "Wren_Head")):
        mat = bpy.data.materials[old]
        mat.name = new
        mat.use_nodes = True
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        nodes.clear()
        surface, colour, out = nodes.new("ShaderNodeBsdfPrincipled"), nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeOutputMaterial")
        colour.image = bpy.data.images.load(os.path.join(PEOPLE, new + ".png"))
        surface.inputs["Roughness"].default_value = 0.85
        links.new(colour.outputs["Color"], surface.inputs["Base Color"])
        links.new(surface.outputs["BSDF"], out.inputs["Surface"])
    grow_up(ob, arm)
    ponytail(ob, arm)
    bag = satchel(ob, arm)
    for name, clip in MOTIONS.items():
        borrow(arm, name, os.path.join(DOWNLOADS, "rocketbox", "f_%s.max.fbx" % clip))
    grip(arm)
    arm.animation_data.action = bpy.data.actions["Idle"]
    bpy.context.scene.frame_set(0)
    save([arm, ob, bag], "Wren", arm)
    look(arm)
    for im in bpy.data.images:
        if im.source == "FILE":
            im.filepath = "//../../Assets/_Project/Art/People/" + os.path.basename(im.filepath)
    blend = os.path.join(PROJECT, "ArtSource", "Blender", "Wren.blend")
    bpy.context.scene.render.filepath = "_" * 1000  # or the end of the longer, older path stays in the file
    bpy.context.scene.render.filepath = "//"
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    forget_where(blend)
    tall = max(v.co.z for v in ob.data.vertices)
    print("[people] Wren: %.2f m tall, %d triangles, %d bones, %d faces" % (tall, sum(len(p.vertices) - 2 for p in ob.data.polygons), len(arm.data.bones), len(ob.data.shape_keys.key_blocks) - 1))


# ---- the other one ----

BOY = "Male_Child_02__"


def paint_boy():
    for part, r, share in (("Body", 5, 0.75), ("Head", 3, 0.55)):
        x = pixels(os.path.join(DOWNLOADS, "folk", BOY + "cm012_%s_color.tga" % part.lower()))
        picture("Jay_" + part, brushed(x, r) * share + x * (1 - share), 2048)
        x = pixels(os.path.join(DOWNLOADS, "folk", BOY + "cm012_%s_normal.tga" % part.lower()))
        nx, ny = x[..., 0] - 0.5, x[..., 1] - 0.5
        if float((np.gradient(nx, axis=0) * np.gradient(ny, axis=1)).sum()) < 0:
            x[..., 1] = 1 - x[..., 1]
        picture("Jay_%s_Normal" % part, x, 1024)


def fit(ob, his, hers):
    """Moves a body from its own skeleton onto another with the same bones, so that every grip, seat and move made for the one fits the other."""
    head = {"Bip01 Head"} | {b.name for b in his.data.bones["Bip01 Head"].children_recursive}
    move = {}
    for b in his.data.bones:
        n = "Bip01 Head" if b.name in head else b.name  # a face keeps its own shape
        move[b.name] = np.array(hers.data.bones[n].matrix_local @ his.data.bones[n].matrix_local.inverted())
    names = {g.index: g.name for g in ob.vertex_groups}
    count = len(ob.data.vertices)
    blend = np.zeros((count, 4, 4))
    for i, v in enumerate(ob.data.vertices):
        pulls = [(names[g.group], g.weight) for g in v.groups if g.weight > 0 and names[g.group] in move]
        total = sum(w for _, w in pulls)
        assert total > 0, "a corner that hangs on nothing"
        for n, w in pulls:
            blend[i] += move[n] * (w / total)
    for block in ob.data.shape_keys.key_blocks:
        co = np.empty(count * 3, np.float32)
        block.data.foreach_get("co", co)
        four = np.c_[co.reshape(-1, 3), np.ones(count)]
        block.data.foreach_set("co", np.einsum("nij,nj->ni", blend, four)[:, :3].astype(np.float32).ravel())
    # He may have other soles than she has. What is under his ankles is stretched until he stands on the ground.
    rest = ob.data.shape_keys.key_blocks[0].data
    ankle = hers.data.bones["Bip01 L Foot"].head_local.z
    low = min(p.co.z for p in rest)
    print("[people] his soles are %.1f cm off the ground, his ankles %.1f cm above it" % (low * 100, ankle * 100))
    for block in ob.data.shape_keys.key_blocks:
        for p in block.data:
            if p.co.z < ankle:
                p.co.z = ankle - (ankle - p.co.z) * ankle / (ankle - low)
    for v in ob.data.vertices:
        v.co = rest[v.index].co
    ob.parent = hers
    for m in list(ob.modifiers):
        ob.modifiers.remove(m)
    ob.modifiers.new("Bones", "ARMATURE").object = hers


def jay():
    new_file()
    things = bring_in(os.path.join(DOWNLOADS, "folk", BOY + "Male_Child_02_facial.fbx"))
    his, ob = next(o for o in things if o.type == "ARMATURE"), next(o for o in things if o.type == "MESH")
    grow_up(ob, his)
    his.name, ob.name, ob.data.name = "His", "Jay", "Jay"
    things = bring_in(os.path.join(PEOPLE, "Wren.fbx"))  # with everything she can do
    hers = next(o for o in things if o.type == "ARMATURE")
    for o in things:
        if o != hers:
            bpy.data.objects.remove(o)
    for left in (bpy.data.meshes, bpy.data.materials):  # or his bag's paint gets a number behind its name, and Unity does not know it
        for one in [one for one in left if one.users == 0]:
            left.remove(one)
    for a in bpy.data.actions:
        a.name = a.name.split("|")[-1]
    fit(ob, his, hers)
    bpy.data.objects.remove(his)
    hers.name = hers.data.name = "Rig"
    for part in ("Body", "Head"):
        mat = next(m for m in ob.data.materials if part.lower() in m.name)
        mat.name = "Jay_" + part
        mat.use_nodes = True
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        nodes.clear()
        surface, colour, out = nodes.new("ShaderNodeBsdfPrincipled"), nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeOutputMaterial")
        colour.image = bpy.data.images.load(os.path.join(PEOPLE, "Jay_%s.png" % part))
        surface.inputs["Roughness"].default_value = 0.85
        links.new(colour.outputs["Color"], surface.inputs["Base Color"])
        links.new(surface.outputs["BSDF"], out.inputs["Surface"])
    body = next(i for i, m in enumerate(ob.data.materials) if m.name == "Jay_Body")
    trunk = {g.index for g in ob.vertex_groups if g.name in ("Bip01 Pelvis", "Bip01 Spine", "Bip01 Spine1", "Bip01 Spine2", "Bip01 L Clavicle", "Bip01 R Clavicle", "Bip01 Neck")}
    on = [sum(g.weight for g in v.groups if g.group in trunk) for v in ob.data.vertices]
    def bones(change):
        only([hers], hers)
        bpy.ops.object.mode_set(mode="EDIT")
        change(hers.data.edit_bones)
        bpy.ops.object.mode_set(mode="OBJECT")
    held = {n: (hers.data.bones[n].head_local.copy(), hers.data.bones[n].tail_local.copy(), hers.data.bones[n].matrix_local.copy()) for n in ("Satchel", "SatchelEnd")}
    bones(lambda all_: [all_.remove(all_[n]) for n in ("SatchelEnd", "Satchel")])
    bag = satchel(ob, hers, lambda f: f.material_index == body and all(on[v.index] > 0.4 for v in f.verts))

    def back(all_):  # the bag lies against him, but it swings from the same spot
        for n, (top, low, whole) in held.items():
            all_[n].head, all_[n].tail = top, low
            all_[n].matrix = whole
    bones(back)
    save([hers, ob, bag], "Jay", hers, moves=False)
    LOOKS[:] = [("Idle", 0, 0.8, 0.35, 3.4, 0.3), ("Idle", 0, 0.8, 2.6, 3.4, 0.5), ("Walk", 0, 0.8, 1.2, 3.4, 0.2), ("Run", 4, 0.8, 1.2, 3.4, 0.2), ("Idle", 0, 1.42, 0.3, 0.95, 0.03), ("Idle", 0, 1.1, 0.5, 1.5, 0.1), ("Idle", 0, 0.9, 2.4, 1.6, 0.2),
                ("Idle", 0, 0.12, 0.6, 1.2, 0.3)]
    look(hers, "jay", False)
    print("[people] Jay: %.2f m tall, %d triangles" % (max(v.co.z for v in ob.data.vertices), sum(len(p.vertices) - 2 for p in ob.data.polygons)))


def library(file, wanted):
    """Only the skeleton of one of the Quaternius libraries, and only the moves the game uses, under the game's names."""
    new_file()
    path = glob.glob(os.path.join(DOWNLOADS, "ual*", "**", file), recursive=True)[0]
    arm = next(o for o in bring_in(path) if o.type == "ARMATURE")
    for o in list(bpy.data.objects):
        if o != arm:
            bpy.data.objects.remove(o)
    for a in list(bpy.data.actions):
        short = a.name.split("|")[-1]
        if short in wanted:
            a.name = wanted[short]
            a.use_fake_user = True
        else:
            bpy.data.actions.remove(a)
    return arm


def blunt(arm):
    """The second library has an empty bone at the end of every toe and finger. Unity would take the ones on the feet for her toes, and the real ones would not bend."""
    only([arm], arm)
    bpy.ops.object.mode_set(mode="EDIT")
    for bone in [b for b in arm.data.edit_bones if b.name.startswith("ball_leaf")]:
        arm.data.edit_bones.remove(bone)
    bpy.ops.object.mode_set(mode="OBJECT")
    # A move that still speaks of a bone that is gone would be left out of the file.
    for bag in (bag for a in bpy.data.actions for layer in a.layers for strip in layer.strips for bag in strip.channelbags):
        for curve in [c for c in bag.fcurves if '"ball_leaf' in c.data_path]:
            bag.fcurves.remove(curve)


def at_rest(arm):
    """With no body in the file, Unity takes the first frame of the first motion as the neutral pose, so that has to be one."""
    arm.animation_data.action = bpy.data.actions.new("AtRest")
    for bone in arm.pose.bones:
        bone.matrix_basis.identity()
        for frame in (0, 1):
            for what in ("location", "rotation_quaternion" if bone.rotation_mode == "QUATERNION" else "rotation_euler", "scale"):
                bone.keyframe_insert(what, frame=frame)
    arm.animation_data.action.use_fake_user = True


def sneaks():
    arm = library("AnimationLibrary_Unity_Standard.fbx", SNEAKS)
    # How fast the feet push the ground back is how fast she should travel.
    arm.animation_data.action = bpy.data.actions["CrouchWalk"]
    first, last = (int(f) for f in arm.animation_data.action.frame_range)
    path_, fps = [], bpy.context.scene.render.fps
    for f in range(first, last + 1):
        bpy.context.scene.frame_set(f)
        path_.append([arm.matrix_world @ arm.pose.bones["DEF-toe." + s].head for s in "LR"])
    low = min(p.z for both_ in path_ for p in both_)
    speeds = sorted((b[s].y - a[s].y) * fps for a, b in zip(path_, path_[1:]) for s in (0, 1) if a[s].z < low + 0.012 and b[s].z < low + 0.012)
    bpy.context.scene.frame_set(first)
    print("[people] crouch walk: %.2f m/s at hip height %.2f" % (abs(speeds[len(speeds) // 2]), (arm.matrix_world @ arm.data.bones["DEF-hips"].head_local).z))
    at_rest(arm)
    save([arm], "Sneaking", arm)


def fights():
    arm = library("AnimationLibrary_Unity_Standard.fbx", FIGHTS)
    kick(arm)
    at_rest(arm)
    save([arm], "Fighting", arm)
    arm = library("UAL2_Standard.fbx", CLIMBS)
    blunt(arm)
    at_rest(arm)
    save([arm], "Climbing", arm)


KICK = 0.80  # seconds
# When, where her right ankle is (from the middle between her feet: right, ahead, up), how far her toes point up, how far she leans back, how far her hips go forward
KICKS = ((0.00, None, 0, 0, 0.00), (0.17, (0.07, 0.24, 0.62), 15, 6, 0.02), (0.30, (0.03, 0.92, 0.92), 72, 21, 0.13), (0.37, (0.03, 0.93, 0.90), 74, 22, 0.14),
         (0.52, (0.07, 0.34, 0.58), 25, 9, 0.05), (0.80, None, 0, 0, 0.00))


def kick(arm):
    """There is no free kick to be had, so this one is made by hand: from the way she stands to box, knee up, straight out from the hip, and back."""
    arm.animation_data.action = bpy.data.actions["Jab"]
    bpy.context.scene.frame_set(int(arm.animation_data.action.frame_range[0]))
    bones = [b.name for b in arm.data.bones]
    parent = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}
    world = arm.matrix_world.copy()
    home = {n: world @ arm.pose.bones[n].matrix for n in bones}
    rest = {n: world @ arm.data.bones[n].matrix_local for n in bones}
    middle = (home["DEF-foot.L"].translation + home["DEF-foot.R"].translation) / 2

    def below(top):
        return [n for n in bones if n == top or any(p == top for p in ancestors(n))]

    def ancestors(n):
        while parent[n]:
            n = parent[n]
            yield n

    def swing(pose, top, q, about):
        turned = Matrix.Translation(about) @ q.to_matrix().to_4x4() @ Matrix.Translation(-about)
        for n in below(top):
            pose[n] = turned @ pose[n]

    def leg(pose, side, ankle, sole, knee):
        """Bends hip and knee so that the ankle comes to this place."""
        thigh, shin, foot = ("DEF-%s.%s" % (n, side) for n in ("thigh", "shin", "foot"))
        hip = pose[thigh].translation.copy()
        upper, lower = (pose[shin].translation - hip).length, (pose[foot].translation - pose[shin].translation).length
        way = ankle - hip
        far = min(way.length, (upper + lower) * 0.995)
        way.normalize()
        along = (upper * upper - lower * lower + far * far) / (2 * far)
        out = (knee - way * knee.dot(way)).normalized()
        bend = hip + way * along + out * math.sqrt(max(upper * upper - along * along, 0))
        swing(pose, thigh, (pose[shin].translation - hip).rotation_difference(bend - hip), hip)
        swing(pose, shin, (pose[foot].translation - bend).rotation_difference(hip + way * far - bend), bend)
        spot = pose[foot].translation.copy()
        swing(pose, foot, sole @ turn(home[foot]) @ turn(pose[foot]).inverted(), spot)

    action = bpy.data.actions.new("Kick")
    action.use_fake_user = True
    was, count = {}, round(KICK * 30)
    frames = []
    for f in range(count + 1):
        t = f / 30
        i = min(k for k in range(1, len(KICKS)) if t <= KICKS[k][0] + 1e-6)
        a, b = KICKS[i - 1], KICKS[i]
        u = min(1.0, (t - a[0]) / (b[0] - a[0]))
        u = u * u if i == 2 else u * u * (3 - 2 * u)  # the blow itself gets faster until it lands
        stands = home["DEF-foot.R"].translation - middle
        spot = middle + Vector(a[1] or stands).lerp(Vector(b[1] or stands), u)
        up, lean, ahead = (a[k] + (b[k] - a[k]) * u for k in (2, 3, 4))
        pose = {n: m.copy() for n, m in home.items()}
        for n in bones:
            pose[n].translation += Vector((0, ahead, 0.02 * lean / 22))
        hips = pose["DEF-hips"].translation.copy()
        swing(pose, "DEF-hips", Quaternion((0, 0, 1), math.radians(lean * 0.9)) @ Quaternion((1, 0, 0), math.radians(lean * 0.55)), hips)
        chest = pose["DEF-spine.002"].translation.copy()
        swing(pose, "DEF-spine.002", Quaternion((1, 0, 0), math.radians(lean * 0.35)) @ Quaternion((0, 0, 1), math.radians(-lean * 0.9)), chest)
        leg(pose, "L", home["DEF-foot.L"].translation.copy(), Quaternion(), Vector((-0.15, 1, 0)))
        leg(pose, "R", spot, Quaternion((1, 0, 0), math.radians(up)), Vector((0.12, 0.75, 0.7)) if up else Vector((0.15, 1, 0)))
        frames.append(pose)
    arm.animation_data.action = action
    for f, pose in enumerate(frames):
        for n in bones:
            up_ = parent[n]
            base = pose[up_] @ rest[up_].inverted() @ rest[n] if up_ else rest[n]
            here = base.inverted() @ pose[n]
            b = arm.pose.bones[n]
            b.rotation_mode = "QUATERNION"
            q = here.to_quaternion().normalized()
            if n in was and was[n].dot(q) < 0:
                q.negate()
            was[n] = q
            b.rotation_quaternion = q
            b.keyframe_insert("rotation_quaternion", frame=f)
            if n in ("root", "DEF-hips"):
                b.location = here.translation
                b.keyframe_insert("location", frame=f)
    print("[people] kick: %d frames" % len(frames))


LOOKS = [("Idle", 0, 0.8, 0.35, 3.4, 0.3), ("Idle", 0, 0.8, 2.6, 3.4, 0.5), ("Walk", 0, 0.8, 1.2, 3.4, 0.2), ("Walk", 10, 0.8, 1.2, 3.4, 0.2), ("Run", 4, 0.8, 1.2, 3.4, 0.2),
         ("Run", 14, 0.8, 1.2, 3.4, 0.2), ("LookAround1", 40, 0.8, 0.2, 3.4, 0.2), ("Idle", 0, 1.42, 0.3, 0.95, 0.03), ("Run", 10, 0.95, 2.6, 2.4, 0.4), ("Idle", 0, 1.0, 2.7, 1.7, 0.25)]


def look(arm, who="wren", hands=True):
    scene = bpy.context.scene
    scene.render.engine, scene.view_settings.view_transform = "BLENDER_EEVEE", "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 420, 760
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.36, 0.33, 0.30, 1)
    scene.world = world
    sun, cam = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")), bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    sun.data.energy, sun.rotation_euler, cam.data.lens = 2.6, (0.9, 0, 0.6), 60
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam

    def shot(name, action, frame, at, angle, away, high):
        arm.animation_data.action = bpy.data.actions[action]
        scene.frame_set(frame)
        hips = arm.pose.bones["Bip01 Pelvis"].head
        at = Vector((hips.x, hips.y, at))
        cam.location = at + Vector((math.sin(angle) * away, -math.cos(angle) * away, high))
        cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, name + ".png")
        bpy.ops.render.render(write_still=True)
    for i, args in enumerate(LOOKS):
        shot("%s_%d" % (who, i), *args)
    for i, off in enumerate(((-0.1, -0.5, 0.05), (0.4, -0.2, -0.2)) if hands else ()):
        arm.animation_data.action = bpy.data.actions["Grip"]
        scene.frame_set(0)
        at = arm.pose.bones["Bip01 R Finger1"].head
        cam.location = at + Vector(off)
        cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, "grip_%d.png" % i)
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(sun)
    bpy.data.objects.remove(cam)


if __name__ == "__main__":
    os.makedirs(PEOPLE, exist_ok=True)
    os.makedirs(PREVIEWS, exist_ok=True)
    part = os.environ.get("PART", "all")
    if part in ("all", "clothes"):
        paint_clothes()
    if part in ("all", "skin"):
        paint_head()
        bumps("body")
        bumps("head")
    if part in ("all", "sneaks"):
        sneaks()
    if part in ("all", "fights"):
        fights()
    if part in ("all", "wren"):
        wren()
    if part in ("all", "jay"):
        paint_boy()
        jay()
