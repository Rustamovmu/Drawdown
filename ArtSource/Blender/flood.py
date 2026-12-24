"""The flood of 1954, stopped as it broke over Old Pell. It stands at the foot of the street like a cliff.

blender --background --factory-startup --python flood.py -- <project folder> <preview folder>

The street is towards -Y. The mesh is one sheet of water, pushed around with noise and painted by how thin and how torn it is.
"""
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Vector, noise

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402
from kit import rgb  # noqa: E402

PROJECT, PREVIEWS = sys.argv[sys.argv.index("--") + 1:]
NAME = "LowTownFlood"
WIDE, ACROSS, UP = 96.0, 440, 104
DEEP, BODY, THIN, FOAM, SILT = rgb("0B1A1C"), rgb("16383A"), rgb("3F7F78"), rgb("C9D6CC"), rgb("2B2A22")
# The shape of the break, from the calm behind it, over the lip, down the hollow face and out across the road. (towards the street, height)
PROFILE = [(-30, 9.5), (-20, 11.5), (-11, 14.5), (-5, 17.2), (0, 18.6), (3.6, 18.4), (6.6, 16.9), (8.6, 14.4), (9.3, 12.2), (8.5, 12.4), (6.4, 13.9), (3.6, 14.2),
           (1.2, 12.6), (-0.4, 9.6), (-0.9, 6.4), (-0.2, 3.6), (1.6, 1.7), (4.2, 0.75), (7.0, 0.32), (10.0, 0.05), (12.0, -0.5)]


def spline(points, count):
    p = [Vector(q) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    fine = []
    for i in range(1, len(p) - 2):
        for k in range(24):
            t = k / 24
            fine.append(0.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t
                               + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
    fine.append(p[-2])
    far = [0.0]
    for a, b in zip(fine, fine[1:]):
        far.append(far[-1] + (b - a).length)
    out = []
    for i in range(count):
        s = far[-1] * i / (count - 1)
        k = min(max(0, int(np.searchsorted(far, s)) - 1), len(fine) - 2)
        out.append(fine[k].lerp(fine[k + 1], (s - far[k]) / max(1e-6, far[k + 1] - far[k])))
    return out


def fbm(x, y, z, octaves=4):
    v, a = 0.0, 0.5
    for _ in range(octaves):
        v += a * noise.noise(Vector((x, y, z)))
        x, y, z, a = x * 2.03 + 7.1, y * 2.03 + 3.3, z * 2.03 + 1.7, a * 0.5
    return v


def smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def blend(a, b, k):
    return tuple(p * (1 - k) + q * k for p, q in zip(a, b))


def water():
    line = spline(PROFILE, UP)
    lip = max(range(UP), key=lambda j: line[j].x if line[j].y > 8 else -99) / (UP - 1)
    foot = next(j for j in range(UP) if j / (UP - 1) > lip and line[j].y < 1.2) / (UP - 1)
    points, colours = [], []
    for i in range(ACROSS + 1):
        x = WIDE * (i / ACROSS - 0.5)
        # Along its length the wave is not one shape: it is lower and already falling at the sides, highest over the road.
        big = fbm(x * 0.035, 3.1, 0.0, 3)
        # It is still climbing on the left, breaking on the right, and torn open where the chapel tower stands in its way.
        tower = math.exp(-(x / 4.6) ** 2)
        tall = 1.0 + 0.62 * big + 0.13 * math.sin(x * 0.075 + 0.9) - 0.16 * smooth(16, 46, abs(x)) + 0.10 * tower
        push = 11.0 * fbm(x * 0.045, 9.7, 0.0, 3) + 2.0 * smooth(10, 44, abs(x)) - 7.5 * tower
        curl = 1.0 + 1.1 * fbm(x * 0.06, 1.3, 5.0, 2) + 0.35 * smooth(4, 20, x) - 0.5 * smooth(6, 24, -x)
        for j, q in enumerate(line):
            v = j / (UP - 1)
            t, h = q.x, q.y
            over = smooth(0.30, lip, v) * (1 - smooth(lip, lip + 0.2, v))
            t = t + push * (1 - smooth(foot, 1, v) * 0.5) + over * (curl - 1) * 5.0
            h = h * tall if h > 0 else h
            # Long ropes of water drawn up the face, then smaller lumps, then a torn edge.
            ropes = fbm(x * 0.55, h * 0.10, v * 2.0, 4)
            lumps = fbm(x * 0.9, t * 0.5, h * 0.5, 4)
            edge = smooth(lip - 0.09, lip, v) * (1 - smooth(lip, lip + 0.06, v))
            strand = max(0.0, noise.noise(Vector((x * 1.15, 4.0, 0.0))) + 0.6 * noise.noise(Vector((x * 2.2, 9.0, 0.0)))) ** 1.3
            tear = (strand * 1.5 + 0.7 * fbm(x * 1.7, v * 22, 4.0, 3)) * edge
            churn = smooth(foot - 0.06, foot + 0.02, v)
            a, b = line[max(0, j - 1)], line[min(UP - 1, j + 1)]
            d = (b - a).normalized()
            n = Vector((-d.y, d.x)) * -1
            out = 0.75 * ropes * (0.4 + smooth(0.2, 0.6, v)) + 0.35 * lumps + churn * (0.55 * fbm(x * 1.1, t * 1.1, 2.0, 4) + 0.12) * (1 - smooth(0.96, 1, v))
            t += n.x * out + tear * 1.9
            h += n.y * out - abs(tear) * 2.9 + (0.0 if h < 2 else 0.35 * lumps)
            points.append((x + 0.5 * ropes, -t, h))
            # Paint.
            thin = smooth(lip - 0.16, lip, v) * (1 - smooth(lip, lip + 0.12, v))
            c = blend(DEEP, BODY, 0.35 + 0.65 * smooth(-0.25, 0.35, ropes))
            c = blend(c, SILT, 0.45 * smooth(lip + 0.18, foot, v) * smooth(-0.1, 0.3, lumps))
            c = blend(c, THIN, 0.75 * thin)
            web = 1 - min(1, abs(fbm(x * 0.8 + 0.3 * lumps, v * 14, 8.0, 3)) * 7)
            white = max(smooth(lip - 0.05, lip - 0.005, v) * (1 - smooth(lip + 0.0, lip + 0.05, v)) * (0.72 + 0.9 * abs(tear) + 0.7 * lumps),
                        churn * smooth(-0.28, 0.3, fbm(x * 0.8, t * 0.9, 6.0, 4)), 0.5 * web ** 2 * (0.25 + smooth(0.12, 0.3, v)), 0.75 * smooth(0.16, 0.36, ropes) * thin, 0.85 * tower * smooth(0.16, lip, v) * (1 - smooth(lip + 0.1, foot, v)) * smooth(-0.25, 0.2, ropes + lumps))
            colours.append(blend(c, FOAM, max(0.0, min(0.92, white))))
    faces = [(i * UP + j, i * UP + j + 1, (i + 1) * UP + j + 1, (i + 1) * UP + j) for i in range(ACROSS) for j in range(UP - 1)]
    return points, faces, colours


def spray(points, colours, rng, count=1500):
    """Drops torn from the lip, hanging where they were."""
    v, f, c = [], [], []
    lip = [p for p, k in zip(points, colours) if p[2] > 8 and k[0] > 0.25 and p[1] < -3]
    foot = [p for p, k in zip(points, colours) if p[2] < 1.4 and k[0] > 0.3]
    for n in range(count):
        high = n % 4 != 0
        p = Vector(rng.choice(lip if high else foot))
        far = rng.random() ** 2.2
        p += Vector((rng.gauss(0, 0.5), -far * (7 if high else 4) - 0.1, -far * 3 * rng.random() - 0.1 if high else rng.random() ** 2 * 2.6))
        r = rng.uniform(0.02, 0.09) * (1.2 - far)
        axis = Vector((rng.gauss(0, 0.3), -1, rng.gauss(-0.5, 0.3))).normalized()
        side = axis.orthogonal().normalized()
        up = axis.cross(side)
        k = len(v)
        v += [p + axis * r * 2.2] + [p + (side * math.cos(a) + up * math.sin(a)) * r for a in (0, 2.0944, 4.18879)] + [p - axis * r * 1.4]
        f += [(k, k + 1, k + 2), (k, k + 2, k + 3), (k, k + 3, k + 1), (k + 4, k + 2, k + 1), (k + 4, k + 3, k + 2), (k + 4, k + 1, k + 3)]
        c += [blend(FOAM, THIN, rng.uniform(0, 0.6))] * 5
    return v, f, c


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    p, f, c = water()
    v2, f2, c2 = spray(p, c, random.Random(54))
    f += [tuple(i + len(p) for i in q) for q in f2]
    p, c = p + [tuple(q) for q in v2], c + c2
    mesh = bpy.data.meshes.new(NAME)
    mesh.from_pydata(p, [], f)
    mesh.polygons.foreach_set("use_smooth", [True] * len(f))
    paint = mesh.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    corner = np.empty(len(mesh.loops), np.int32)
    mesh.loops.foreach_get("vertex_index", corner)
    paint.data.foreach_set("color", np.hstack([np.array(c, np.float32)[corner], np.ones((len(corner), 1), np.float32)]).ravel())
    mat = bpy.data.materials.new("Painted")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    col = nodes.new("ShaderNodeVertexColor")
    col.layer_name = "Col"
    links.new(col.outputs["Color"], nodes["Principled BSDF"].inputs["Base Color"])
    nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.22
    mesh.materials.append(mat)
    ob = bpy.data.objects.new(NAME, mesh)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    blend_, fbx = os.path.join(PROJECT, "ArtSource", "Blender", NAME + ".blend"), os.path.join(PROJECT, "Assets", "_Project", "Art", "PellLake", "Models", NAME + ".fbx")
    bpy.ops.wm.save_as_mainfile(filepath=blend_, compress=True)
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH"}, bake_space_transform=True, colors_type="SRGB",
                             apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF")
    forget_where(blend_)
    forget_where(fbx)
    print("[Drawdown] %s: %d triangles, size %s m, fbx %d KB" % (NAME, sum(len(q) - 2 for q in f), [round(d, 1) for d in ob.dimensions], os.path.getsize(fbx) // 1024))
    look()


def look():
    """From where Wren stands, by green lamplight."""
    scene = bpy.context.scene
    for at, power, colour in (((-6, -24, 3.2), 900, (0.3, 1, 0.6)), ((-6, -39, 3.2), 900, (0.3, 1, 0.6)), ((5, -14, 5), 700, (0.3, 1, 0.6))):
        lamp = bpy.data.lights.new("Lamp", "POINT")
        lamp.energy, lamp.color, lamp.shadow_soft_size = power, colour, 0.2
        o = bpy.data.objects.new("Lamp", lamp)
        o.location = at
        scene.collection.objects.link(o)
    moon = bpy.data.lights.new("Moon", "SUN")
    moon.energy, moon.color = 0.9, (0.45, 0.75, 0.85)
    o = bpy.data.objects.new("Moon", moon)
    o.rotation_euler = (math.radians(50), 0, math.radians(25))
    scene.collection.objects.link(o)
    ground = bpy.data.meshes.new("Ground")
    ground.from_pydata([(-60, -80, 0), (60, -80, 0), (60, 30, 0), (-60, 30, 0)], [], [(0, 1, 2, 3)])
    scene.collection.objects.link(bpy.data.objects.new("Ground", ground))
    world = bpy.data.worlds.new("Night")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.05, 0.12, 0.14, 1)
    scene.world = world
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.engine = "BLENDER_EEVEE"
    scene.view_settings.view_transform = "AgX"
    scene.render.resolution_x, scene.render.resolution_y = 1280, 760
    for i, (at, to, lens) in enumerate((((1.5, -42, 1.7), (0, 0, 7.5), 28), ((-16, -20, 1.7), (4, 0, 9), 24))):
        cam.location, cam.data.lens = at, lens
        cam.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, "%s_%d.png" % (NAME, i + 1))
        bpy.ops.render.render(write_still=True)


main()
