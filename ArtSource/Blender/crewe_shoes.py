"""Cuts Mr. Crewe's shoes off him, so that they can stand in a puddle without him.

blender --background --factory-startup --python crewe_shoes.py -- <project folder> <preview folder>
His body is a Microsoft Rocketbox avatar (MIT), prepared by townspeople.py.
"""
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402

PROJECT, PREVIEW = sys.argv[sys.argv.index("--") + 1:]
FOLK, STORY = (os.path.join(PROJECT, "Assets", "_Project", "Art", *p) for p in (("People", "Folk"), ("Story",)))
CUT = 0.092  # metres above the ground: the edge of the shoe, under the trouser leg

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(FOLK, "Crewe.fbx"))
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
rest = body.matrix_world.copy()
mesh = bmesh.new()
mesh.from_mesh(body.data)
mesh.transform(rest)
low = min(v.co.z for v in mesh.verts)
bmesh.ops.bisect_plane(mesh, geom=mesh.verts[:] + mesh.edges[:] + mesh.faces[:], plane_co=(0, 0, low + CUT), plane_no=(0, 0, 1), clear_outer=True)
left = set(mesh.verts)
while left:  # whatever does not reach the ground is trouser
    part, edge = set(), [left.pop()]
    while edge:
        v = edge.pop()
        part.add(v)
        for e in v.link_edges:
            o = e.other_vert(v)
            if o in left:
                left.discard(o)
                edge.append(o)
    print("[shoes]", len(part), "corners, from", round(min(v.co.z for v in part) - low, 3))
    if min(v.co.z for v in part) > low + 0.02:
        bmesh.ops.delete(mesh, geom=list(part), context="VERTS")
for side in (-1, 1):  # he stood with his feet apart; the shoes stand side by side
    those = [v for v in mesh.verts if v.co.x * side > 0]
    middle = sum((v.co.x for v in those)) / len(those)
    bmesh.ops.translate(mesh, verts=those, vec=Vector((side * 0.062 - middle, 0, -low)))
centre = sum((v.co.y for v in mesh.verts)) / len(mesh.verts)
bmesh.ops.translate(mesh, verts=mesh.verts, vec=Vector((0, -centre, 0)))
data = bpy.data.meshes.new("Shoes")
mesh.to_mesh(data)
data.materials.append(bpy.data.materials.new("Shoes"))
for p in data.polygons:
    p.material_index = 0
shoes = bpy.data.objects.new("Shoes", data)
for o in list(bpy.data.objects):
    if o is not shoes:
        bpy.data.objects.remove(o)
bpy.context.scene.collection.objects.link(shoes)
shoes.select_set(True)
bpy.context.view_layer.objects.active = shoes
out = os.path.join(STORY, "Shoes.fbx")
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={"MESH"}, bake_space_transform=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE")
forget_where(out)

paint = data.materials[0]
paint.use_nodes = True
picture = paint.node_tree.nodes.new("ShaderNodeTexImage")
picture.image = bpy.data.images.load(os.path.join(FOLK, "Crewe_body.jpg"))
paint.node_tree.links.new(picture.outputs[0], paint.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
scene = bpy.context.scene
cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
cam.location = (0.45, -0.55, 0.5)
cam.rotation_euler = (Vector((0, 0, 0.04)) - cam.location).to_track_quat("-Z", "Y").to_euler()
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3
sun.rotation_euler = (0.7, 0.2, 0.4)
scene.collection.objects.link(cam)
scene.collection.objects.link(sun)
scene.camera = cam
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x, scene.render.resolution_y = 640, 480
scene.render.filepath = os.path.join(PREVIEW, "Shoes.png")
bpy.ops.render.render(write_still=True)
print("[shoes] %d triangles, size %s" % (sum(len(p.vertices) - 2 for p in data.polygons), [round(d, 3) for d in shoes.dimensions]))
