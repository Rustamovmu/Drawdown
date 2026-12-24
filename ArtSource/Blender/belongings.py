"""What people were carrying when the water stopped: a suitcase, a chair, a clock. They hang in the air over the street.

blender --background --factory-startup --python belongings.py -- <download folder> <project folder> <preview folder>

The models are by Poly Haven (CC0, see fetch_people.py for the list), thinned out, with their photographs turned into paint.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402
from kit import *  # noqa: E402,F403

DOWNLOADS, PROJECT, PREVIEWS = sys.argv[sys.argv.index("--") + 1:]
POLY = os.path.join(DOWNLOADS, "poly")
# name, file, share of the detail that is kept, which objects, brightness
THINGS = [
    ("LowTownSuitcase", "vintage_suitcase", 0.55, "vintage_suitcase_01_", 1.0),
    ("LowTownChair", "painted_wooden_chair_01", 1.0, "", 1.1),
    ("LowTownClock", "vintage_grandfather_clock_01", 0.6, "vintage_grandfather_clock_01_", 1.2),
    ("LowTownBasket", "wicker_basket_02", 0.4, "", 1.0),
    ("LowTownPortrait", "standing_picture_frame_01", 0.8, "", 1.0),
    ("LowTownRocker", "Rockingchair_01", 0.5, "", 1.2),
]


def picture(mat):
    """The colour photograph a material uses."""
    key = mat.name
    names = sorted(n for n in os.listdir(os.path.join(POLY, "textures")) if n.startswith(key + "_diff"))
    if not names:
        return None
    im = bpy.data.images.load(os.path.join(POLY, "textures", names[0]))
    w, h = im.size
    return np.array(im.pixels[:], np.float32).reshape(h, w, 4)[..., :3]


def bring(name, file, share, start, light):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(os.path.join(POLY, file + ".blend")) as (theirs, ours):
        ours.objects = [o for o in theirs.objects if o.startswith(start or file)]
    m = Model(name, len(name))
    m.kind = PLAIN  # it keeps its own paint, no photo scan
    parts = [o for o in ours.objects if o.type == "MESH"]
    for o in parts:
        bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    corners = [o.matrix_world @ Vector(c) for o in parts for c in o.bound_box]
    low = Vector([min(c[i] for c in corners) for i in range(3)])
    high = Vector([max(c[i] for c in corners) for i in range(3)])
    middle = Matrix.Translation(-(low + high) / 2)
    pictures = {}
    for o in parts:
        thin = o.modifiers.new("Thin", "DECIMATE")
        thin.ratio = share
        shape = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
        mesh = shape.data
        place = middle @ o.matrix_world
        if o.name.endswith("_HourHand"):  # every clock in Low Town stopped at eight minutes to midnight
            place = place @ Matrix.Rotation(math.radians(120), 4, "Y")
        flip = place.determinant() < 0
        uv = mesh.uv_layers[0].data
        for poly in mesh.polygons:
            mat = o.data.materials[poly.material_index]
            if mat.name.endswith("_glass"):
                continue
            if mat.name not in pictures:
                pictures[mat.name] = picture(mat)
            px = pictures[mat.name]
            u = sum((uv[i].uv for i in poly.loop_indices), Vector((0, 0))) / len(poly.loop_indices)
            h, w = px.shape[:2]
            y, x = int((u.y % 1) * h) % h, int((u.x % 1) * w) % w
            patch = px[max(0, y - 6):y + 7, max(0, x - 6):x + 7].reshape(-1, 3).mean(0)
            c = tuple(float(v) ** 2.2 * light for v in patch)
            points = [place @ mesh.vertices[i].co for i in poly.vertices]
            m.poly(points[::-1] if flip else points, m.jit(c, 0.05), smooth=False)
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    return m


def main():
    sheet = []
    for thing in THINGS:
        m = bring(*thing)
        name = thing[0]
        ob = m.finish(sag=0, ground=False, reach=0.35)
        for o in bpy.data.objects:
            o.select_set(o == ob)
        bpy.context.view_layer.objects.active = ob
        fbx = os.path.join(PROJECT, "Assets", "_Project", "Art", "PellLake", "Models", name + ".fbx")
        bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH"}, bake_space_transform=True, colors_type="SRGB",
                                 apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE")
        forget_where(fbx)
        work = os.path.join(PREVIEWS, "belongings_%s.blend" % name)
        bpy.ops.wm.save_as_mainfile(filepath=work)
        sheet.append((name, work))
        print("[Drawdown] %s: %d triangles, size %s m" % (name, sum(len(p.vertices) - 2 for p in ob.data.polygons), [round(d, 2) for d in ob.dimensions]))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for i, (name, work) in enumerate(sheet):
        with bpy.data.libraries.load(work) as (theirs, ours):
            ours.objects = [name]
        ob = ours.objects[0]
        bpy.context.scene.collection.objects.link(ob)
        ob.location = ((i - 2.5) * 1.05, 0, ob.dimensions.z / 2)
    blend = os.path.join(PROJECT, "ArtSource", "Blender", "LowTownBelongings.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    forget_where(blend)
    scene = bpy.context.scene
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = 3
    o = bpy.data.objects.new("Sun", sun)
    o.rotation_euler = (math.radians(50), 0, math.radians(-30))
    scene.collection.objects.link(o)
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    scene.collection.objects.link(cam)
    cam.location = (0.4, -7.5, 1.6)
    cam.data.lens = 34
    cam.rotation_euler = (Vector((0, 0, 0.9)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.4, 0.43, 0.46, 1)
    scene.world, scene.camera = world, cam
    scene.render.engine = "BLENDER_EEVEE"
    scene.view_settings.view_transform = "AgX"
    scene.render.resolution_x, scene.render.resolution_y = 1500, 560
    scene.render.filepath = os.path.join(PREVIEWS, "LowTownBelongings.png")
    bpy.ops.render.render(write_still=True)


main()
