"""Cuts single, closed gait cycles out of the long recordings of 100STYLE and gives their skeleton names that Unity knows.

100STYLE by Ian Mason, Sebastian Starke and Taku Komura, CC BY 4.0, https://zenodo.org/records/8127870

blender --background --factory-startup --python steps.py -- <folder with the .bvh files> <project folder> <preview folder or ->
"""
import math
import os
import sys
import tempfile

import bpy
from mathutils import Matrix, Quaternion, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402

RAW, PROJECT, PREVIEWS = sys.argv[sys.argv.index("--") + 1:]
FPS = 30
# Name in the game: file, first frame, how many (at 60 a second). Found by looking for the cycle that closes best.
CYCLES = {"BackWalk": ("Swat_BW", 3428, 66), "BackRun": ("Neutral_BR", 1317, 40)}
NAMES = {"Hips": "Hips", "Chest": "Spine", "Chest2": "Chest", "Chest3": "UpperChest", "Neck": "Neck", "Head": "Head"}
for side in ("Left", "Right"):
    NAMES.update({side + a: side + b for a, b in (("Collar", "Shoulder"), ("Shoulder", "UpperArm"), ("Elbow", "LowerArm"), ("Wrist", "Hand"),
                                                 ("Hip", "UpperLeg"), ("Knee", "LowerLeg"), ("Ankle", "Foot"), ("Toe", "Toes"))})
UP = Vector((0, 0, 1))


def cut(name, first, many):
    """Only these frames, because Blender takes minutes for all of them."""
    lines = open(os.path.join(RAW, name + ".bvh")).read().splitlines()
    at = lines.index("MOTION")
    out = os.path.join(tempfile.mkdtemp(), name + ".bvh")
    with open(out, "w") as f:
        f.write("\n".join(lines[:at + 1] + ["Frames: %d" % (many + 1), lines[at + 2]] + lines[at + 3 + first:at + 4 + first + many]) + "\n")
    return out


def bring_in(name, first, many):
    bpy.ops.import_anim.bvh(filepath=cut(name, first, many), global_scale=0.01, rotate_mode="QUATERNION", axis_forward="-Z", axis_up="Y", use_fps_scale=False, update_scene_fps=False, update_scene_duration=False)
    return bpy.context.object


def facing(m):
    f = m.to_3x3() @ Vector((0, 0, 1))  # in the rest pose the bones of a BVH stand like the world of that file
    return math.atan2(f.x, -f.y)


def cycle(arm, many):
    """Every bone for one closed round at 30 frames a second: she looks ahead all the while, and stays where she is."""
    scene, bones, frames = bpy.context.scene, arm.pose.bones, []
    first = int(arm.animation_data.action.frame_range[0])
    rest = arm.data.bones["Hips"].matrix_local
    for i in range(many + 1):
        scene.frame_set(first + i)
        hips = arm.matrix_world @ bones["Hips"].matrix
        frames.append((hips.translation.copy(), hips.to_quaternion() @ (arm.matrix_world @ rest).to_quaternion().inverted(), {b.name: b.rotation_quaternion.copy() for b in bones if b.name != "Hips"}))
    look = [q @ Vector((0, -1, 0)) for _, q, _ in frames]
    yaw = [math.atan2(v.x, -v.y) for v in look]
    for i in range(1, len(yaw)):
        yaw[i] += round((yaw[i - 1] - yaw[i]) / math.tau) * math.tau
    drift = (yaw[-1] - yaw[0]) / many
    mean = sum(y - drift * i for i, y in enumerate(yaw[:-1])) / many
    at, path = Vector((0, 0, frames[0][0].z)), []
    for i, (place, q, _) in enumerate(frames):
        back = Quaternion(UP, -(mean + drift * i))
        if i:
            at = at + back @ (place - frames[i - 1][0])
        path.append((at.copy(), back @ q))
    travel = path[-1][0] - path[0][0]
    out, count = [], round(many * FPS / 60)
    for k in range(count + 1):
        t = k * many / count
        i, u = min(int(t), many - 1), t - min(int(t), many - 1)
        share = k / count  # what does not close is spread over the whole round

        def closed(a, b, start, end):
            q = a.slerp(b if a.dot(b) >= 0 else -b, u)
            wrong = end.inverted() @ start
            if wrong.w < 0:
                wrong.negate()
            return q @ Quaternion().slerp(wrong, share)
        place = path[i][0].lerp(path[i + 1][0], u) - travel * share
        q = closed(path[i][1], path[i + 1][1], path[0][1], path[-1][1])
        out.append((place, q, {n: closed(frames[i][2][n], frames[i + 1][2][n], frames[0][2][n], frames[-1][2][n]) for n in frames[0][2]}))
    # Straight back is straight back, also if her hips were not quite square to it.
    astray = Quaternion(UP, -math.atan2(-travel.x, travel.y)) if abs(travel.y) > abs(travel.x) else Quaternion()
    out = [(astray @ place, astray @ q, others) for place, q, others in out]
    travel = astray @ travel
    middle = sum((o[0] for o in out[:-1]), Vector()) / count
    for place, _, _ in out:
        place.x -= middle.x
        place.y -= middle.y
    print("[steps] %.2f s, %.2f m/s, goes %.0f degrees from where she looks" % (count / FPS, travel.length / (many / 60), math.degrees(math.atan2(travel.x, -travel.y))))
    return out


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 60
    found = {}
    keep = None
    for name, (file, first, many) in CYCLES.items():
        arm = bring_in(file, first, many)
        found[name] = cycle(arm, many)
        if keep is None:
            keep = arm
        else:
            bpy.data.objects.remove(arm)
    arm = keep
    # In these files her hips are at the origin when she rests. Unity measures how tall somebody is from there.
    legs = -min((arm.matrix_world @ b.tail_local).z for b in arm.data.bones)
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for b in arm.data.edit_bones:
        b.use_connect = False
    shift = arm.matrix_world.inverted().to_3x3() @ Vector((0, 0, legs))
    ends = {b.name: (b.head + shift, b.tail + shift, b.roll) for b in arm.data.edit_bones}
    for n, (head, tail, roll) in ends.items():
        b = arm.data.edit_bones[n]
        b.head, b.tail, b.roll = head, tail, roll
    bpy.ops.object.mode_set(mode="OBJECT")
    rest = (arm.matrix_world @ arm.data.bones["Hips"].matrix_local).copy()
    for old in list(bpy.data.actions):
        bpy.data.actions.remove(old)
    bpy.context.scene.render.fps = FPS
    arm.name = "Stepping"
    into = arm.matrix_world.inverted()
    # Before anything is recorded on them: a new name only reaches the motion that is in use at that moment.
    # In two rounds, because some of the new names are old names of others.
    called = {old: arm.data.bones[old] for old in NAMES}
    for old, bone in called.items():
        bone.name = "was " + old
    for old, bone in called.items():
        bone.name = NAMES[old]
    # Unity knows one bone fewer between belly and neck. What the last of them turns, the one below it turns as well.
    lower, upper = (arm.data.bones[n].matrix_local.to_quaternion() for n in (NAMES["Chest3"], "Chest4"))
    for frames in found.values():
        for _, _, others in frames:
            others["Chest3"] = others["Chest3"] @ (lower.inverted() @ upper @ others["Chest4"] @ upper.inverted() @ lower)
            others["Chest4"] = Quaternion()
    for name, frames in found.items():
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        arm.animation_data_create().action = action
        for f, (place, q, others) in enumerate(frames):
            hips = arm.pose.bones[NAMES.get("Hips", "Hips")]
            hips.matrix = into @ Matrix.LocRotScale(place, q @ rest.to_quaternion(), None)
            hips.keyframe_insert("location", frame=f)
            hips.keyframe_insert("rotation_quaternion", frame=f)
            for n, turn in others.items():
                bone = arm.pose.bones[NAMES.get(n, n)]
                bone.rotation_quaternion = turn
                bone.keyframe_insert("rotation_quaternion", frame=f)
    if PREVIEWS != "-":
        pictures(arm, found)
    # With no body in the file, Unity takes the first frame of the first motion as the neutral pose, so that has to be one.
    arm.animation_data.action = bpy.data.actions.new("AtRest")
    arm.animation_data.action.use_fake_user = True
    for bone in arm.pose.bones:
        bone.matrix_basis.identity()
        for frame in (0, 1):
            for what in ("location", "rotation_quaternion", "scale"):
                bone.keyframe_insert(what, frame=frame)
    arm.animation_data.action = None
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    fbx = os.path.join(PROJECT, "Assets", "_Project", "Art", "People", "Stepping.fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"ARMATURE"}, apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.2, bake_anim_force_startend_keying=True, path_mode="STRIP")
    forget_where(fbx)
    held = open(fbx, "rb").read()
    lost = [name for name in found if ("|" + name).encode() not in held]
    if lost:
        raise SystemExit("not in the file: " + ", ".join(lost))
    print("[steps] Stepping.fbx %d KB, hips at %.2f m" % (os.path.getsize(fbx) // 1024, rest.translation.z))


def pictures(arm, found):
    """Side by side, as thin figures: enough to see whether knees and feet are right."""
    with open(os.path.join(PREVIEWS, "steps.txt"), "w") as f:
        for name, frames in found.items():
            arm.animation_data.action = bpy.data.actions[name]
            for k in range(len(frames)):
                bpy.context.scene.frame_set(k)
                for b in arm.pose.bones:
                    h, t = arm.matrix_world @ b.head, arm.matrix_world @ b.tail
                    f.write("%s %d %s %.4f %.4f %.4f %.4f %.4f %.4f\n" % (name, k, b.name, *h, *t))


main()
