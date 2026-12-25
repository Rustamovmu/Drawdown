"""A photograph of the watchman's clock, open on a table in the dam keeper's house. The game writes the night on it.

blender --background --factory-startup --python watch_photo.py -- <Dial.jpg> <folder with the planks> <evening sky.hdr> <WatchKey.fbx> <picture.jpg> [wide]

The planks are "Dark Wooden Planks" by Amal Kumar from polyhaven.com (CC0). Ten centimetres are one unit here.
The camera looks straight down, so the dial stays a circle: its middle and its radius in the picture are printed at the end.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

DIAL, PLANKS, SKY, KEY, OUT = sys.argv[sys.argv.index("--") + 1:][:5]
WIDE = "wide" in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
RADIUS = 0.5


def paint(name, colour=(0.8, 0.8, 0.8), rough=0.5, metal=0.0, bump=0.0, grain=30.0, picture=None, mottle=0.0, **more):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, links = m.node_tree.nodes, m.node_tree.links
    s = n["Principled BSDF"]
    s.inputs["Base Color"].default_value = (*colour, 1)
    s.inputs["Roughness"].default_value = rough
    s.inputs["Metallic"].default_value = metal
    for k, v in more.items():
        s.inputs[k].default_value = v
    where = n.new("ShaderNodeTexCoord")
    if picture:
        p = n.new("ShaderNodeTexImage")
        p.image = bpy.data.images.load(picture)
        links.new(where.outputs["UV"], p.inputs["Vector"])
        links.new(p.outputs["Color"], s.inputs["Base Color"])
    if bump or mottle:
        noise = n.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = grain
        noise.inputs["Detail"].default_value = 8
        links.new(where.outputs["Object"], noise.inputs["Vector"])
        if bump:
            b = n.new("ShaderNodeBump")
            b.inputs["Strength"].default_value = bump
            b.inputs["Distance"].default_value = 0.01
            links.new(noise.outputs["Fac"], b.inputs["Height"])
            links.new(b.outputs["Normal"], s.inputs["Normal"])
        if mottle:
            r = n.new("ShaderNodeMapRange")
            r.inputs["From Min"].default_value, r.inputs["From Max"].default_value = 0.35, 0.65
            r.inputs["To Min"].default_value, r.inputs["To Max"].default_value = max(0.05, rough - mottle), min(1.0, rough + mottle)
            links.new(noise.outputs["Fac"], r.inputs["Value"])
            links.new(r.outputs["Result"], s.inputs["Roughness"])
    return m


def put(name, mesh, material, at=(0, 0, 0), turn=(0, 0, 0), smooth=True):
    ob = bpy.data.objects.new(name, mesh)
    ob.location, ob.rotation_euler = at, turn
    mesh.materials.clear()
    mesh.materials.append(material)
    if smooth:
        for p in mesh.polygons:
            p.use_smooth = True
    scene.collection.objects.link(ob)
    return ob


def turned(name, profile, sides=160):
    """A profile (distance from the middle, height) carried once round."""
    b = bmesh.new()
    rows = [[b.verts.new((r * math.cos(t), r * math.sin(t), z)) for t in (i / sides * 2 * math.pi for i in range(sides))] for r, z in profile]
    for a, c in zip(rows, rows[1:]):
        for i in range(sides):
            b.faces.new((a[i], a[(i + 1) % sides], c[(i + 1) % sides], c[i]))
    mesh = bpy.data.meshes.new(name)
    b.normal_update()
    b.to_mesh(mesh)
    return mesh


def flat(name, w, h, cut=1, lift=None):
    b = bmesh.new()
    b.loops.layers.uv.new()
    bmesh.ops.create_grid(b, x_segments=cut, y_segments=cut, size=0.5, calc_uvs=True)
    for v in b.verts:
        v.co = Vector((v.co.x * w, v.co.y * h, lift(v.co.x, v.co.y) if lift else 0))
    mesh = bpy.data.meshes.new(name)
    b.to_mesh(mesh)
    return mesh


BRASS = paint("Brass", (0.62, 0.43, 0.17), 0.30, 1.0, bump=0.08, grain=9, mottle=0.16)
WORN = paint("Worn brass", (0.50, 0.35, 0.15), 0.42, 1.0, bump=0.16, grain=14, mottle=0.2)
STEEL = paint("Steel", (0.42, 0.43, 0.44), 0.33, 1.0, bump=0.1, grain=22, mottle=0.14)
IRON = paint("Iron", (0.12, 0.105, 0.095), 0.55, 0.9, bump=0.5, grain=40, mottle=0.2)
LEATHER = paint("Leather", (0.055, 0.026, 0.014), 0.52, 0.0, bump=0.55, grain=60, mottle=0.12)
THREAD = paint("Thread", (0.42, 0.33, 0.20), 0.9)
LEAD = paint("Lead", (0.16, 0.15, 0.15), 0.6, 0.6, bump=0.2, grain=20)

# ---- the table ----
wood = paint("Table", picture=os.path.join(PLANKS, "Diffuse.jpg"))
n, links = wood.node_tree.nodes, wood.node_tree.links
surface = n["Principled BSDF"]
uv = n["Texture Coordinate"].outputs["UV"]
for file, kind in (("Rough", "Roughness"), ("nor_gl", "Normal")):
    p = n.new("ShaderNodeTexImage")
    p.image = bpy.data.images.load(os.path.join(PLANKS, file + ".jpg"))
    p.image.colorspace_settings.name = "Non-Color"
    links.new(uv, p.inputs["Vector"])
    if kind == "Normal":
        turn = n.new("ShaderNodeNormalMap")
        turn.inputs["Strength"].default_value = 1.3
        links.new(p.outputs["Color"], turn.inputs["Color"])
        links.new(turn.outputs["Normal"], surface.inputs["Normal"])
    else:
        wet = n.new("ShaderNodeMath")  # hands have polished it
        wet.operation = "MULTIPLY"
        wet.inputs[1].default_value = 0.74
        links.new(p.outputs["Color"], wet.inputs[0])
        links.new(wet.outputs[0], surface.inputs["Roughness"])
dark = n.new("ShaderNodeMix")
dark.data_type, dark.blend_type = "RGBA", "MULTIPLY"
dark.inputs["Factor"].default_value = 1
dark.inputs[7].default_value = (1.0, 0.80, 0.64, 1)
colour = next(l for l in links if l.to_socket == surface.inputs["Base Color"])
links.new(colour.from_socket, dark.inputs[6])
links.new(dark.outputs[2], surface.inputs["Base Color"])
put("Table", flat("Table", 8.6, 8.6), wood, (0.6, 0.43, 0), (0, 0, math.radians(90)), False)

# ---- the clock ----
case = turned("Case", [(0.0, 0.0), (0.640, 0.0), (0.662, 0.02), (0.662, 0.185), (0.655, 0.205), (0.632, 0.212), (0.610, 0.205), (0.607, 0.155)])
put("Case", case, LEATHER)
ring = turned("Ring", [(0.607, 0.150), (0.604, 0.196), (0.592, 0.206), (0.560, 0.206), (0.545, 0.196), (0.535, 0.160), (0.516, 0.150), (0.512, 0.120), (0.40, 0.118)])
put("Ring", ring, BRASS)
for i in range(6):
    t = math.radians(i * 60 + 24)
    at = Vector((0.577 * math.cos(t), 0.577 * math.sin(t), 0.206))
    put("Screw", turned("Screw", [(0.0, 0.007), (0.010, 0.0066), (0.0125, 0.0)], 24), STEEL, at)
    b = bmesh.new()
    bmesh.ops.create_cube(b, size=1)
    slot = bpy.data.meshes.new("Slot")
    b.to_mesh(slot)
    ob = put("Slot", slot, IRON, at + Vector((0, 0, 0.0062)), (0, 0, i * 1.1), False)
    ob.scale = (0.021, 0.0028, 0.002)
b = bmesh.new()  # the paper itself, a finger's breadth below the rim
uvs = b.loops.layers.uv.new()
middle, rim = b.verts.new((0, 0, 0.0)), []
for i in range(200):
    t = i / 200 * 2 * math.pi
    rim.append(b.verts.new((RADIUS * math.cos(t), RADIUS * math.sin(t), 0.0012 * math.sin(t * 3 + 1))))
for i in range(200):
    f = b.faces.new((middle, rim[i], rim[(i + 1) % 200]))
    for loop in f.loops:
        loop[uvs].uv = (0.5 + loop.vert.co.x / RADIUS / 2, 0.5 + loop.vert.co.y / RADIUS / 2)
sheet = bpy.data.meshes.new("Dial")
b.to_mesh(sheet)
put("Dial", sheet, paint("Paper", rough=0.92, picture=DIAL, bump=0.10, grain=120), (0, 0, 0.130))
put("Nut", turned("Nut", [(0.0, 0.026), (0.018, 0.025), (0.024, 0.019), (0.026, 0.004), (0.044, 0.002), (0.046, 0.0)], 40), BRASS, (0, 0, 0.131))
b = bmesh.new()  # the finger that shows what time it is
tip = [b.verts.new(p) for p in ((-0.020, 0.545, 0), (0.020, 0.545, 0), (0.0, 0.462, 0), (-0.020, 0.545, 0.012), (0.020, 0.545, 0.012), (0.0, 0.462, 0.006))]
for f in ((3, 5, 4), (0, 1, 2), (0, 2, 5, 3), (1, 4, 5, 2), (0, 3, 4, 1)):
    b.faces.new([tip[i] for i in f])
finger = bpy.data.meshes.new("Finger")
b.to_mesh(finger)
put("Finger", finger, STEEL, (0, 0, 0.150), smooth=False)
# Its lid lies open above it, and on the right is the hole for the key.
lid = turned("Lid", [(0.0, 0.040), (0.30, 0.040), (0.31, 0.046), (0.53, 0.046), (0.55, 0.060), (0.575, 0.095), (0.605, 0.100), (0.640, 0.085), (0.655, 0.03), (0.655, 0.0)])
put("Lid", lid, WORN, (0.02, 1.335, 0.02), (0.02, 0, 0.3))
put("Hinge", turned("Hinge", [(0.0, 0.0), (0.022, 0.0), (0.022, 0.26), (0.0, 0.26)], 24), BRASS, (-0.12, 0.672, 0.12), (0, math.radians(90), 0))
b = bmesh.new()
bmesh.ops.create_cube(b, size=1)
lug = bpy.data.meshes.new("Lug")
b.to_mesh(lug)
ob = put("Lug", lug, BRASS, (0.668, -0.02, 0.10), smooth=False)
ob.scale = (0.05, 0.17, 0.13)


def strap(points, wide):
    """Leather, as thick as three cards, with a seam along each edge."""
    line = bpy.data.curves.new("Strap", "CURVE")
    line.dimensions = "3D"
    s = line.splines.new("BEZIER")
    s.bezier_points.add(len(points) - 1)
    for p, (at, tilt) in zip(s.bezier_points, points):
        p.co, p.handle_left_type, p.handle_right_type, p.tilt = at, "AUTO", "AUTO", tilt
    s.resolution_u = 40
    shape = bpy.data.curves.new("Across", "CURVE")
    e = shape.splines.new("POLY")
    outline = [(-wide / 2, -0.012), (wide / 2, -0.012), (wide / 2 + 0.006, 0), (wide / 2, 0.012), (-wide / 2, 0.012), (-wide / 2 - 0.006, 0)]
    e.points.add(len(outline) - 1)
    for p, (x, y) in zip(e.points, outline):
        p.co = (x, y, 0, 1)
    e.use_cyclic_u = True
    across = bpy.data.objects.new("Across", shape)
    scene.collection.objects.link(across)
    line.bevel_mode, line.bevel_object = "OBJECT", across
    line.twist_mode = "Z_UP"
    ob = bpy.data.objects.new("Strap", line)
    line.materials.append(LEATHER)
    scene.collection.objects.link(ob)


strap([((-0.60, 0.06, 0.10), 0), ((-0.76, 0.10, 0.17), 0), ((-0.98, 0.02, 0.05), 0), ((-1.12, -0.35, 0.03), 0), ((-1.02, -0.72, 0.05), 0), ((-0.70, -1.02, 0.03), 0), ((-0.80, -1.5, 0.03), 0)], 0.19)

# ---- what else lies there ----
bpy.ops.import_scene.fbx(filepath=KEY)
key = next(o for o in bpy.context.selected_objects if o.type == "MESH")
key.data.materials.clear()
key.data.materials.append(IRON)
for p in key.data.polygons:
    p.material_index = 0
bpy.context.view_layer.update()
key.data.transform(key.matrix_world)
b = bmesh.new()  # the chain stays in the box
b.from_mesh(key.data)
bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.z < -0.1125 or v.co.y < -0.0101], context="VERTS")
b.to_mesh(key.data)
key.parent = None
key.matrix_world = Matrix.Translation((-0.635, -0.485, 0.055)) @ Matrix.Rotation(math.radians(-126), 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "X") @ Matrix.Scale(3.6, 4)


def round_(at, turn):
    body = turned("Cartridge", [(0.0, 0.0), (0.046, 0.0), (0.049, 0.006), (0.049, 0.012), (0.042, 0.016), (0.0475, 0.024), (0.0475, 0.185), (0.045, 0.19)], 48)
    head = turned("Bullet", [(0.045, 0.186), (0.044, 0.22), (0.037, 0.258), (0.022, 0.284), (0.0, 0.291)], 48)
    for mesh, how in ((body, BRASS), (head, LEAD)):
        put("Round", mesh, how, at, (math.radians(90), 0, math.radians(turn)))


round_((0.50, -0.62, 0.049), 158)
round_((0.655, -0.50, 0.049), 121)

# A slip torn off the pad, for whatever she has to say about it.
slip = paint("Slip", (0.70, 0.63, 0.47), 0.93, bump=0.12, grain=90)
curl = lambda x, y: 0.012 + 0.030 * max(0, x * 2 - 0.62) ** 2 * 4 + 0.020 * max(0, -y * 2 - 0.5) ** 2 + 0.004 * math.sin(x * 9 + y * 4)  # noqa: E731
put("Slip", flat("Slip", 1.17, 0.42, 60, curl), slip, (-0.02, -0.955, 0.004), (0, 0, math.radians(1.4)))

# ---- light and camera ----
world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
sky = world.node_tree.nodes.new("ShaderNodeTexEnvironment")
sky.image = bpy.data.images.load(SKY)
back = world.node_tree.nodes["Background"]
world.node_tree.links.new(sky.outputs["Color"], back.inputs["Color"])
back.inputs["Strength"].default_value = 0.10


def lamp(name, at, to, size, power, colour):
    light = bpy.data.lights.new(name, "AREA")
    light.size, light.energy, light.color = size, power, colour
    ob = bpy.data.objects.new(name, light)
    ob.location = at
    ob.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(ob)


lamp("A lamp on the table", (-2.1, 1.5, 1.7), (0, -0.15, 0), 0.42, 96, (1.0, 0.70, 0.40))
lamp("The window", (3.2, -0.6, 3.0), (0, -0.2, 0), 2.0, 46, (0.46, 0.62, 1.0))
cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
scene.collection.objects.link(cam)
scene.camera = cam
W, H = (1920, 1080) if WIDE else (1080, 1350)
across = 1.45 * (W / 1080 if WIDE else 1)
down = 6.0
cam.data.sensor_fit = "HORIZONTAL"
cam.data.angle = 2 * math.atan(across / 2 / (down - 0.13))
look = Vector((0.0, -0.16, 0)) if not WIDE else Vector((0.35, -0.05, 0))
cam.location = look + Vector((0, 0, down))
scene.render.engine = "CYCLES"
scene.cycles.samples = 24 if "quick" in sys.argv else 220
scene.render.resolution_percentage = 50 if "quick" in sys.argv else 100
scene.cycles.use_denoising = True
try:
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = "METAL"
    prefs.get_devices()
    for d in prefs.devices:
        d.use = True
    scene.cycles.device = "GPU"
except Exception as e:
    print("on the processor:", e)
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - Medium High Contrast"
scene.view_settings.exposure = 0.0
scene.render.resolution_x, scene.render.resolution_y = W, H
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 93
scene.render.filepath = OUT
bpy.ops.render.render(write_still=True)
print("[photo] middle %.1f %.1f from the top left, radius %.1f" % (W / 2 - look.x * W / across, H / 2 + look.y * W / across, RADIUS * W / across))
