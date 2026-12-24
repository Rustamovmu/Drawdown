"""The people of Old Pell got out of the way of the water. Their coats have not noticed.

blender --background --factory-startup --python coats.py -- <download folder> <project folder> <preview folder>

Run fetch_people.py first. Clothes and poses come from Microsoft Rocketbox (adults only); the people inside are taken out, so what is left
is a coat, a pair of shoes and a hat, holding the shape of somebody running.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from people import PROJECT, PREVIEWS, DOWNLOADS, brushed, bring_in, forget_where, only, pixels, turn  # noqa: E402
from kit import *  # noqa: E402,F403
from parts import mix  # noqa: E402

CELL, COLS, ROWS = 512, 4, 2
WHITE = (3.5 / COLS, 0.25)  # a plain corner of the picture, for everything that is painted instead
# file, whose clothes, which recording, which frame, hat, what is carried, tint
FIGURES = [
    ("LowTownCoat1", "Business_Male_02", "m_run_fast_01", 6, "fedora", None, (0.92, 0.95, 1.0)),
    ("LowTownCoat2", "Business_Female_03", "f_run_fast_01", 8, "cloche", None, (1.05, 0.94, 0.84)),
    ("LowTownCoat3", "Male_Adult_03", "m_run_neutral", 7, "cap", "suitcase", (1.25, 1.12, 0.95)),
    ("LowTownCoat4", "Female_Adult_15", "f_idle_look_around_01", 52, None, None, (0.95, 0.9, 0.8)),
    ("LowTownCoat5", "Business_Male_04", "m_umbrella_idle_01", 400, "fedora", "umbrella", (1.3, 1.25, 1.1)),
]


def strike(arm, motion, frame):
    """One instant of a recorded move, copied bone by bone."""
    src = next(o for o in bring_in(os.path.join(DOWNLOADS, "rocketbox", motion + ".max.fbx")) if o.type == "ARMATURE")
    bpy.context.scene.frame_set(frame)
    rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    pose, scale = {}, None
    for b in arm.data.bones:
        n, up = b.name, b.parent.name if b.parent else None
        base = pose[up] @ rest[up].inverted() @ rest[n] if up else rest[n]
        if n in src.pose.bones:
            # The source is turned and scaled as an object; the person is still standing the way they were imported.
            q = turn(arm.matrix_world.inverted() @ src.matrix_world @ src.pose.bones[n].matrix)
            spot = arm.matrix_world.inverted() @ src.matrix_world @ src.pose.bones[n].head if not up else base.translation
            pose[n] = Matrix.LocRotScale(spot, q, None)
        else:
            pose[n] = base
        p = arm.pose.bones[n]
        p.rotation_mode = "QUATERNION"
        local = base.inverted() @ pose[n]
        p.rotation_quaternion = local.to_quaternion()
        if not up:
            p.location = local.translation
    bpy.context.view_layer.update()


def undressed(body, tex, uv):
    """Which faces are a person and which are cloth."""
    h, w = tex.shape[:2]
    mats = [m.name for m in body.data.materials]
    groups = {g.index: g.name for g in body.vertex_groups}
    main = [groups[max(v.groups, key=lambda g: g.weight).group] if v.groups else "" for v in body.data.vertices]
    person = []
    for p in body.data.polygons:
        if not mats[p.material_index].endswith("_body"):
            person.append(p.index)
            continue
        bones = [main[i] for i in p.vertices]
        hand = sum("Hand" in b or "Finger" in b for b in bones)
        u = sum((uv[i].uv for i in p.loop_indices), Vector((0, 0))) / len(p.loop_indices)
        r, g, b = tex[int(u.y * h) % h, int(u.x * w) % w]
        skin = r > 0.30 and r > 1.22 * g and g > 1.05 * b and r - b > 0.14
        open_ = any(k in b for b in bones for k in ("Hand", "Finger", "Forearm", "Neck", "Head", "Clavicle", "Spine2", "Spine1", "Calf", "Thigh", "Foot"))
        if hand >= 2 and skin or hand == len(bones) or skin and open_:
            person.append(p.index)
    return set(person)


def lathe(m, M, rings, colour, sides=28, squash=1.0, dent=0.0):
    """A round thing from (radius, height) pairs, seen from both sides."""
    keep, m.M = m.M, M

    def at(i, k):
        r, z = rings[i]
        t = 2 * math.pi * k / sides
        pinch = dent * max(0.0, z - 0.06) * abs(math.cos(t)) ** 3
        return Vector((r * squash * math.cos(t), r * math.sin(t), z - pinch * 0.6))
    for i in range(len(rings) - 1):
        for k in range(sides):
            q = [at(i, k), at(i, k + 1), at(i + 1, k + 1), at(i + 1, k)]
            m.poly(q, m.jit(colour, 0.04), smooth=True)
            m.poly(q[::-1], tuple(c * 0.4 for c in colour), smooth=True)
    m.M = keep


def hat(m, kind, head):
    """Hovering where a head should be."""
    if kind == "fedora":
        felt, band = mix(STEEL, DRY, 0.35), BLACK
        lathe(m, head, [(0.158, 0.012), (0.150, -0.004), (0.118, 0.0), (0.096, 0.004), (0.094, 0.036)], felt, squash=0.86)
        lathe(m, head, [(0.0965, 0.004), (0.0955, 0.034)], band, squash=0.86)
        lathe(m, head, [(0.094, 0.034), (0.088, 0.085), (0.074, 0.112), (0.045, 0.112), (0.0, 0.098)], felt, squash=0.86, dent=0.5)
    elif kind == "cloche":
        lathe(m, head, [(0.118, -0.045), (0.104, -0.012), (0.099, 0.03), (0.088, 0.072), (0.055, 0.098), (0.0, 0.106)], mix(OXIDE, BLACK, 0.25), squash=0.9)
        lathe(m, head, [(0.1055, -0.014), (0.101, 0.014)], BONE, squash=0.9)
    elif kind == "cap":
        lathe(m, head, [(0.098, -0.004), (0.118, 0.026), (0.112, 0.05), (0.06, 0.066), (0.0, 0.068)], mix(DRY, STEEL, 0.4), squash=0.92)
        keep, m.M = m.M, head
        for z, c in ((0.0, mix(DRY, STEEL, 0.4)), (-0.008, BLACK)):
            peak = [Vector((0.082 * math.cos(t), -0.088 - 0.055 * math.sin(t), z - 0.012 * math.sin(t))) for t in (math.pi * i / 10 for i in range(11))]
            m.poly(peak if z < 0 else peak[::-1], c)
        m.M = keep


def umbrella(m, hand, lean):
    """Up against the rain, open and dry side down, with nobody holding the handle."""
    axis = Matrix.Translation(hand) @ lean.to_matrix().to_4x4()
    m.tube([axis @ Vector((0, 0, z)) for z in (-0.12, 0.86)], 0.008, m.jit(WET), 6)
    m.tube([axis @ Vector(p) for p in ((0, 0, -0.12), (0, 0.012, -0.165), (0, 0.05, -0.18), (0, 0.075, -0.15))], 0.014, m.jit(WET), 8)
    n, top = 8, Vector((0, 0, 0.88))

    def canopy(k, i, half):
        """k: which rib, i: how far out, half: between two ribs, where the cloth sags."""
        t, r = 2 * math.pi * k / n, i / 6
        out = 0.56 * math.sin(r * 1.35) / math.sin(1.35) * (0.955 if half else 1.0)
        return axis @ (top + Vector((out * math.cos(t), out * math.sin(t), -0.24 * r ** 2 + (0.02 * r if half else 0))))
    for k in range(n):
        for a, b, ha, hb in ((k, k + 0.5, 0, 1), (k + 0.5, k + 1, 1, 0)):
            for i in range(6):
                q = [canopy(a, i, ha), canopy(a, i + 1, ha), canopy(b, i + 1, hb), canopy(b, i, hb)]
                q = q if i else [q[0], q[1], q[2]]
                m.poly(q, m.jit(BLACK, 0.12), smooth=True)
                m.poly(q[::-1], tuple(c * 0.6 for c in BLACK), smooth=True)
        m.tube([canopy(k, i, 0) + Vector((0, 0, -0.006)) for i in range(7)], 0.004, STEEL, 4)
        m.tube([axis @ Vector((0, 0, 0.6)), canopy(k, 3, 0)], 0.003, STEEL, 4)
    m.tube([axis @ Vector((0, 0, 0.87)), axis @ Vector((0, 0, 0.95))], [0.012, 0.004], STEEL, 6)


def bag(m, hand, ahead):
    """A cardboard suitcase, swung back by the run."""
    side = Vector((ahead.y, -ahead.x, 0)).normalized()
    R = Matrix((side, ahead, Vector((0, 0, 1)))).transposed().to_4x4()
    m.M = Matrix.Translation(hand) @ Matrix.Rotation(0.5, 4, side) @ R
    m.box((0, 0, -0.27), (0.17, 0.58, 0.38), m.jit(mix(DRY, RUST, 0.35)))
    for y in (-0.19, 0.19):
        m.box((0, y, -0.27), (0.178, 0.035, 0.388), m.jit(WET))
    for y in (-0.27, 0.27):
        for z in (-0.44, -0.1):
            m.box((0, y, z), (0.18, 0.05, 0.05), m.jit(BRICK))
    m.tube([(0, -0.07, -0.08), (0, -0.06, -0.02), (0, 0.06, -0.02), (0, 0.07, -0.08)], 0.013, m.jit(WET), 6)
    m.M = Matrix.Identity(4)


def figure(index, name, who, motion, frame, wears, carries, tint, atlas):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    things = bring_in(os.path.join(DOWNLOADS, "rocketbox", who + ".fbx"))
    arm = next(o for o in things if o.type == "ARMATURE")
    body = next(o for o in things if o.type == "MESH")
    tex = pixels(os.path.join(DOWNLOADS, "rocketbox", who + "_body.tga"))
    uv = body.data.uv_layers[0].data
    gone = undressed(body, tex, uv)
    step = tex.shape[0] // CELL
    small = tex[:step * CELL, :step * CELL].reshape(CELL, step, CELL, step, 3).mean((1, 3))
    small = np.clip((brushed(small, 2) * 0.7 + small * 0.3) * np.array(tint, np.float32) * 1.25 + 0.012, 0, 1)
    cx, cy = index % COLS, index // COLS
    atlas[cy * CELL:(cy + 1) * CELL, cx * CELL:(cx + 1) * CELL] = small

    strike(arm, motion, frame)
    world = lambda b: arm.matrix_world @ arm.pose.bones[b].head  # noqa: E731
    posed = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    co = [posed.matrix_world @ v.co for v in posed.data.vertices]
    # Facing: across the hips, turned a quarter.
    across = world("Bip01 L Thigh") - world("Bip01 R Thigh")
    ahead = Vector((across.y, -across.x, 0)).normalized()
    hips = world("Bip01 Pelvis")
    square = Matrix.Rotation(-math.atan2(ahead.x, -ahead.y), 4, "Z") @ Matrix.Translation((-hips.x, -hips.y, 0))
    # A runner has both feet off the ground at this point. So have the shoes.
    co = [square @ p for p in co]
    head, neck = square @ world("Bip01 Head"), square @ world("Bip01 Neck")
    hands = {s: square @ ((world("Bip01 %s Hand" % s) + world("Bip01 %s Finger2" % s)) / 2) for s in "LR"}
    face = (square.to_3x3() @ (arm.matrix_world.to_3x3() @ arm.pose.bones["Bip01 Head"].matrix.to_3x3())).normalized()

    m = Model(name, 300 + index)

    m.kind = PLAIN  # it keeps its own paint, no photo scan
    keep = [p for p in body.data.polygons if p.index not in gone]
    used = sorted({i for p in keep for i in p.vertices})
    where = {v: k for k, v in enumerate(used)}
    normal = [Vector() for _ in used]
    for p in keep:
        q = [co[i] for i in p.vertices]
        n = (q[1] - q[0]).cross(q[2] - q[0])
        for i in p.vertices:
            normal[where[i]] += n
    normal = [n.normalized() for n in normal]
    points = [co[i] for i in used]
    inner = [p - n * 0.006 for p, n in zip(points, normal)]
    faces = [tuple(where[i] for i in p.vertices) for p in keep]
    k = len(points)
    # The lining: the same cloth seen from inside, and almost no light gets there.
    faces2 = [tuple(i + k for i in f[::-1]) for f in faces]

    up = (head - neck).normalized()
    if wears:
        f = Vector((0, -1, 0)) - up * Vector((0, -1, 0)).dot(up)
        if frame == 52:
            f = -(face @ Vector((0, 0, 1)))
        f.normalize()
        s = (-f).cross(up)
        q = Matrix((s, -f, up)).transposed().to_4x4()
        lift = {"fedora": 0.155, "cloche": 0.13, "cap": 0.15}[wears]
        hat(m, wears, Matrix.Translation(head + up * lift) @ q @ Matrix.Rotation(0.10, 4, "X"))
    if carries == "umbrella":
        s = max("LR", key=lambda h: hands[h].z)
        umbrella(m, hands[s], Vector((0.0, -0.16, 1)).to_track_quat("Z", "Y"))
    elif carries == "suitcase":
        s = min("LR", key=lambda h: hands[h].z)
        bag(m, hands[s], Vector((0, -1, 0)))

    verts = points + inner + [Vector(p) for p in m.v]
    base = 2 * k
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces + faces2 + [tuple(i + base for i in f) for f in m.f])
    mesh.polygons.foreach_set("use_smooth", [True] * (2 * len(faces)) + list(m.s))
    layer, paint = mesh.uv_layers.new(name="UVMap").data, mesh.color_attributes.new("Col", "FLOAT_COLOR", "CORNER").data
    j = 0
    foot = min(p.z for p in points)

    def into(u):
        return ((cx + min(0.998, max(0.002, u.x % 1.0))) / COLS, (cy + min(0.998, max(0.002, u.y % 1.0))) / ROWS)
    for p in keep:  # outside
        for i, v in zip(p.loop_indices, p.vertices):
            layer[j].uv = into(uv[i].uv)
            z = co[v].z - foot
            wet = 0.62 + 0.38 * min(1.0, z / 0.55)
            paint[j].color = (wet, wet, wet, 1)
            j += 1
    for p in keep:  # inside
        for i in reversed(range(len(p.vertices))):
            layer[j].uv = into(uv[p.loop_indices[i]].uv)
            paint[j].color = (0.05, 0.05, 0.055, 1)
            j += 1
    for f, c in zip(m.f, m.c):
        for _ in f:
            layer[j].uv, paint[j].color = WHITE, (*c, 1)
            j += 1
    for o in things:
        bpy.data.objects.remove(o)
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    ob = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(ob)
    print("[Drawdown] %s: %d triangles, %.2f m tall, lowest %.2f, %d of %d faces were a person" %
          (name, sum(len(p.vertices) - 2 for p in mesh.polygons), ob.dimensions.z, foot, len(gone), len(gone) + len(keep)))
    return ob


def cloth(picture):
    mat = bpy.data.materials.new("Coats")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shade, im, col = nodes["Principled BSDF"], nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeVertexColor")
    im.image, col.layer_name = picture, "Col"
    times = nodes.new("ShaderNodeMix")
    times.data_type, times.blend_type, times.inputs[0].default_value = "RGBA", "MULTIPLY", 1.0
    links.new(im.outputs["Color"], times.inputs[6])
    links.new(col.outputs["Color"], times.inputs[7])
    links.new(times.outputs[2], shade.inputs["Base Color"])
    shade.inputs["Roughness"].default_value = 0.8
    return mat


def main():
    atlas = np.ones((ROWS * CELL, COLS * CELL, 3), np.float32)
    done = os.path.join(PREVIEWS, "coats_work")
    os.makedirs(done, exist_ok=True)
    for i, f in enumerate(FIGURES):
        ob = figure(i, *f, atlas)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(done, f[0] + ".blend"))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    im = bpy.data.images.new("LowTownCoats", COLS * CELL, ROWS * CELL)
    im.pixels.foreach_set(np.dstack([atlas, np.ones(atlas.shape[:2], np.float32)]).astype(np.float32).ravel())
    art = os.path.join(PROJECT, "Assets", "_Project", "Art", "PellLake")
    im.filepath_raw, im.file_format = os.path.join(art, "LowTownCoats.png"), "PNG"
    im.save()
    im.pack()
    mat = cloth(im)
    for i, f in enumerate(FIGURES):
        with bpy.data.libraries.load(os.path.join(done, f[0] + ".blend")) as (theirs, ours):
            ours.objects = [f[0]]
        ob = ours.objects[0]
        bpy.context.scene.collection.objects.link(ob)
        ob.data.materials.append(mat)
        only([ob], ob)
        path = os.path.join(art, "Models", f[0] + ".fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, bake_space_transform=True, colors_type="SRGB",
                                 apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", path_mode="STRIP")
        forget_where(path)
        ob.location.x = (i - 2) * 1.5
    blend = os.path.join(PROJECT, "ArtSource", "Blender", "LowTownCoats.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    forget_where(blend)
    look()


def look():
    scene = bpy.context.scene
    for at, power, colour in (((-3, -5, 4), 500, (0.5, 1, 0.75)), ((4, -3, 3), 300, (1, 0.95, 0.85)), ((0, 5, 4), 300, (0.6, 0.8, 1))):
        lamp = bpy.data.lights.new("Lamp", "POINT")
        lamp.energy, lamp.color, lamp.shadow_soft_size = power, colour, 0.4
        o = bpy.data.objects.new("Lamp", lamp)
        o.location = at
        scene.collection.objects.link(o)
    ground = bpy.data.meshes.new("Ground")
    ground.from_pydata([(-20, -20, 0), (20, -20, 0), (20, 20, 0), (-20, 20, 0)], [], [(0, 1, 2, 3)])
    scene.collection.objects.link(bpy.data.objects.new("Ground", ground))
    world = bpy.data.worlds.new("Night")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.18, 0.22, 0.24, 1)
    scene.world = world
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.engine = "BLENDER_EEVEE"
    scene.view_settings.view_transform = "AgX"
    scene.render.resolution_x, scene.render.resolution_y = 1500, 620
    for i, at in enumerate(((-1.6, -7.5, 1.9), (3.0, 7.2, 2.4))):
        cam.location, cam.data.lens = at, 38
        cam.rotation_euler = (Vector((0.1, 0, 1.1)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, "LowTownCoats_%d.png" % (i + 1))
        bpy.ops.render.render(write_still=True)


main()
