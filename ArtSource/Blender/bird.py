"""Makes the birds on the wires: one that sits, the same one for further away, and one with its wings out.

blender --background --factory-startup --python bird.py -- <project folder> <preview folder>

They are black against the evening and there are hundreds of them, so they are only as much as one can see of a starling up there.
The first uv says how it is shaded (across) and how far out on a wing it is (up): the wings beat in the shader. A bird is 21 cm long and stands on the spot where its feet are.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

PROJECT, PREVIEWS = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.join(PROJECT, "Assets", "_Project", "Art", "Monsters", "Birds.fbx")
# Along the bird, from the tip of its beak to the root of its tail: how far, how high above that line, how wide and how tall.
RINGS = [(-0.088, -0.002, 0.0015, 0.0015), (-0.074, 0.000, 0.0045, 0.0050), (-0.066, 0.002, 0.0110, 0.0115), (-0.052, 0.004, 0.0165, 0.0170), (-0.036, 0.001, 0.0185, 0.0200),
         (-0.016, -0.004, 0.0270, 0.0275), (0.010, -0.007, 0.0310, 0.0310), (0.040, -0.004, 0.0250, 0.0260), (0.066, 0.002, 0.0130, 0.0140), (0.078, 0.004, 0.0085, 0.0070)]


NECK = -0.034


class Bird:
    def __init__(self, name):
        self.name, self.points, self.faces, self.uv = name, [], [], []

    def add(self, p, shade, wing=0.0):
        self.points.append(tuple(p))
        self.uv.append((shade, wing))
        return len(self.points) - 1

    def body(self, sides, rings, lean, lift):
        turn = Matrix.Rotation(math.radians(-lean), 3, "X")
        rows = []
        for y, z, w, h in rings:
            row = []
            for k in range(sides):
                a = 2 * math.pi * k / sides + math.pi / sides
                p = Vector((math.cos(a) * w, y, z + math.sin(a) * h))
                if lean and y < NECK:  # it looks ahead, however it sits
                    nape = Vector((0, NECK, 0))
                    p = turn @ nape + Matrix.Rotation(math.radians(6), 3, "X") @ (p - nape)
                else:
                    p = turn @ p
                row.append(self.add((p.x, p.y, p.z + lift), 0.75 if y < -0.066 else 0.25 + 0.2 * math.sin(a)))
            rows.append(row)
        for a, b in zip(rows, rows[1:]):
            for k in range(sides):
                self.faces.append((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
        self.faces.append(tuple(rows[0]))
        self.faces.append(tuple(reversed(rows[-1])))
        return turn, lift

    def flat(self, corners, shade, wings=None):
        """Seen from both sides."""
        ids = [self.add(c, shade, wings[i] if wings else 0.0) for i, c in enumerate(corners)]
        self.faces.append(tuple(ids))
        ids = [self.add(c, shade, wings[i] if wings else 0.0) for i, c in enumerate(corners)]
        self.faces.append(tuple(reversed(ids)))

    def make(self, material):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.points, [], self.faces)
        layer = me.uv_layers.new(name="UVMap")
        for loop in me.loops:
            layer.data[loop.index].uv = self.uv[loop.vertex_index]
        for p in me.polygons:
            p.use_smooth = True
        me.materials.append(material)
        me.validate()
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        cut = ob.modifiers.new("Triangles", "TRIANGULATE")
        bpy.ops.object.modifier_apply(modifier=cut.name)
        print("[bird] %s: %d triangles" % (self.name, len(ob.data.polygons)))
        return ob


def sitting(name, sides, rings, close):
    b = Bird(name)
    lean, lift = 46, 0.052
    turn, _ = b.body(sides, rings, lean, lift)
    at = lambda x, y, z: turn @ Vector((x, y, z)) + Vector((0, 0, lift))  # noqa: E731
    # The tail hangs down behind the wire, and the tips of the folded wings cross over it.
    b.flat([at(-0.008, 0.070, 0.005), at(0.008, 0.070, 0.005), at(0.013, 0.132, 0.000), at(-0.013, 0.132, 0.000)], 0.12)
    if close:
        for s in (-1, 1):
            b.flat([at(s * 0.024, -0.022, 0.014), at(s * 0.0325, 0.010, -0.010), at(s * 0.020, 0.062, -0.006), at(s * 0.004, 0.100, 0.010), at(s * 0.012, 0.045, 0.024)], 0.55)
            foot = Vector((s * 0.009, 0.0, 0.0))
            b.flat([at(s * 0.009, 0.012, -0.030), at(s * 0.012, 0.012, -0.030), foot + Vector((s * 0.002, 0, 0)), foot], 0.95)
    return b


def flying():
    b = Bird("BirdFlying")
    b.body(6, [RINGS[i] for i in (0, 2, 4, 6, 8, 9)], 0, 0)
    b.flat([(-0.008, 0.070, 0.004), (0.008, 0.070, 0.004), (0.024, 0.128, 0.004), (-0.024, 0.128, 0.004)], 0.12)
    for s in (-1, 1):
        b.flat([(s * 0.020, -0.030, 0.010), (s * 0.085, -0.048, 0.012), (s * 0.085, 0.022, 0.010), (s * 0.020, 0.036, 0.008)], 0.5, [0.0, 0.45, 0.45, 0.0])
        b.flat([(s * 0.085, -0.048, 0.012), (s * 0.188, 0.012, 0.012), (s * 0.150, 0.026, 0.011), (s * 0.085, 0.022, 0.010)], 0.5, [0.45, 1.0, 0.85, 0.45])
    return b


bpy.ops.wm.read_factory_settings(use_empty=True)
mat = bpy.data.materials.new("Bird")
mat.use_nodes = True
mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.022, 0.026, 1)
all_ = [sitting("BirdNear", 8, RINGS, True).make(mat), sitting("BirdFar", 4, [RINGS[i] for i in (0, 3, 6, 9)], False).make(mat), flying().make(mat)]
for o in all_:
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="STRIP", bake_space_transform=True)

scene = bpy.context.scene
for i, o in enumerate(all_):
    o.location.x = i * 0.32 - 0.3
bpy.ops.mesh.primitive_cylinder_add(radius=0.006, depth=2, rotation=(0, math.pi / 2, 0), location=(0, 0, -0.006))
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x, scene.render.resolution_y = 1100, 420
world = bpy.data.worlds.new("w")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.55, 0.6, 1)
scene.world = world
sun, cam = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")), bpy.data.objects.new("c", bpy.data.cameras.new("c"))
sun.data.energy, sun.rotation_euler, cam.data.lens = 4, (0.7, 0.2, 0.6), 60
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
cam.location = (0.5, -1.35, 0.25)
cam.rotation_euler = (Vector((0.03, 0, 0.03)) - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.render.filepath = os.path.join(PREVIEWS, "birds.png")
bpy.ops.render.render(write_still=True)
