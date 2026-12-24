"""Draws the on-screen cassette as flat pictures.

blender --background --factory-startup --python hud.py -- <output folder>
"""
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from parts import *  # noqa: E402,F403


def cassette():
    m = Model("Cassette", 61)
    m.kind = PLAIN  # it keeps its own paint, no photo scan
    W, H = 3.2, 2.04
    F = Frame((-W / 2, 0, -H / 2), (1, 0, 0))
    shell_c, win = mix(TAR, WET, 0.15), (0.86, 2.34, 0.72, 1.18)
    cut = 0.09

    def sheet(a0, a1, z0, z1, d, colour):
        """A rounded card with the window cut out of it."""
        l, r, b, t = win
        flat(m, F, [(a0 + cut, z0), (a1 - cut, z0), (a1, z0 + cut), (a1, b), (a0, b), (a0, z0 + cut)], d, colour)
        flat(m, F, [(a0, t), (a1, t), (a1, z1 - cut), (a1 - cut, z1), (a0 + cut, z1), (a0, z1 - cut)], d, colour)
        flat(m, F, [(a0, b), (l, b), (l, t), (a0, t)], d, colour)
        flat(m, F, [(r, b), (a1, b), (a1, t), (r, t)], d, colour)
    sheet(0, W, 0, H, 0, shell_c)
    sheet(0.17, W - 0.17, 0.50, H - 0.14, 0.02, m.jit(mix(ENAMEL, MUSTARD, 0.12), 0.02))
    # Two ruled lines to write on, and the maker's stripes.
    for z in (1.62, 1.34):
        m.fbox(F, 0.42, W - 0.30, z, z + 0.012, 0.02, 0.024, mix(BLUE, ENAMEL, 0.35))
    for z, h, c in ((0.555, 0.05, RED), (0.615, 0.03, MUSTARD)):
        m.fbox(F, 0.17, win[0] - 0.12, z, z + h, 0.02, 0.024, c)
        m.fbox(F, win[1] + 0.12, W - 0.17, z, z + h, 0.02, 0.024, c)
    for z0, z1 in ((win[2] - 0.05, win[2]), (win[3], win[3] + 0.05)):
        m.fbox(F, win[0] - 0.05, win[1] + 0.05, z0, z1, 0.02, 0.05, m.jit(TAR))
    for a0, a1 in ((win[0] - 0.05, win[0]), (win[1], win[1] + 0.05)):
        m.fbox(F, a0, a1, win[2], win[3], 0.02, 0.05, m.jit(TAR))
    # The thicker part along the bottom, and five screws. One is not original.
    m.fbox(F, 0.62, W - 0.62, 0.02, 0.40, 0, 0.09, m.jit(mix(TAR, WET, 0.3)), a_top=(0.72, W - 0.72))
    for a, z in ((0.10, 0.12), (W - 0.10, 0.12), (0.09, H - 0.11), (W - 0.09, H - 0.11), (W / 2, 0.20)):
        d = 0.09 if a == W / 2 else 0.0
        disc(m, F, a, z, 0.045, d + 0.012, STEEL if a > 0.2 or z > 1 else RUST, 10)
        bar(m, F, a - 0.03, z - 0.012, a + 0.03, z + 0.012, 0.012, d + 0.013, d + 0.016, BLACK)
    for a in (1.05, 2.15):
        disc(m, F, a, 0.20, 0.06, 0.092, BLACK, 10)
    return m.finish(sag=0, reach=0.05, ground=False), W, H


def reel():
    m = Model("Reel", 62)
    m.kind = PLAIN  # it keeps its own paint, no photo scan
    F = Frame((0, 0, 0), (1, 0, 0))
    disc(m, F, 0, 0, 0.185, 0.02, m.jit(ENAMEL, 0.02), 24)
    disc(m, F, 0, 0, 0.105, 0.03, BLACK, 20)
    for i in range(6):
        t = 2 * math.pi * i / 6
        bar(m, F, 0.066 * math.cos(t), 0.066 * math.sin(t), 0.112 * math.cos(t), 0.112 * math.sin(t), 0.03, 0.03, 0.04, m.jit(ENAMEL, 0.02))
    bar(m, F, 0.125, 0.0, 0.172, 0.0, 0.022, 0.02, 0.026, RED)
    return m.finish(sag=0, reach=0.3, ground=False), 0.4, 0.4


def pack():
    m = Model("Pack", 63)
    m.kind = PLAIN  # it keeps its own paint, no photo scan
    F = Frame((0, 0, 0), (1, 0, 0))
    for i, r in enumerate((0.98, 0.93, 0.80, 0.77, 0.58, 0.55, 0.40)):
        disc(m, F, 0, 0, r, 0.004 * i, mix(WET, BLACK, 0.25 + 0.16 * (i % 2)), 40)
    return m.finish(sag=0, reach=0.3, ground=False), 2.0, 2.0


def meter():
    m = Model("Meter", 64)
    m.kind = PLAIN  # it keeps its own paint, no photo scan
    W, H = 2.0, 1.2
    F = Frame((-W / 2, 0, -H / 2), (1, 0, 0))
    m.fbox(F, 0, W, 0, H, -0.05, 0.0, m.jit(TAR))
    m.fbox(F, 0.08, W - 0.08, 0.10, H - 0.08, 0.0, 0.01, mix(ENAMEL, MUSTARD, 0.22))
    for i in range(11):
        t = math.radians(140 - i * 10)
        long = 0.13 if i % 5 == 0 else 0.08
        c = RED if i > 7 else BLACK
        bar(m, F, W / 2 + 0.80 * math.cos(t), 0.12 + 0.80 * math.sin(t), W / 2 + (0.80 + long) * math.cos(t), 0.12 + (0.80 + long) * math.sin(t), 0.026, 0.01, 0.014, c)
    m.fbox(F, 0.7, W - 0.7, 0.08, 0.2, 0.01, 0.05, m.jit(TAR), a_top=(0.78, W - 0.78))
    return m.finish(sag=0, reach=0.3, ground=False), W, H


def lamp():
    m = Model("Lamp", 65)
    m.kind = PLAIN  # it keeps its own paint, no photo scan
    F = Frame((0, 0, 0), (1, 0, 0))
    disc(m, F, 0, 0, 0.19, 0.0, STEEL, 20)
    disc(m, F, 0, 0, 0.15, 0.01, ENAMEL, 20)
    return m.finish(sag=0, reach=0.3, ground=False), 0.4, 0.4


def draw(make, folder, pixels_per_unit):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    ob, w, h = make()
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy, sun.angle = 2.6, 0.3
    light = bpy.data.objects.new("Sun", sun)
    light.rotation_euler = (math.radians(62), 0, math.radians(-28))
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    cam.data.type, cam.data.ortho_scale = "ORTHO", max(w, h) * 1.02
    cam.location, cam.rotation_euler = (0, -5, 0), (math.radians(90), 0, 0)
    for o in (light, cam):
        scene.collection.objects.link(o)
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.9, 0.86, 0.8, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.55
    scene.world, scene.camera = world, cam
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.file_format, scene.render.image_settings.color_mode = "PNG", "RGBA"
    scene.render.resolution_x, scene.render.resolution_y = round(w * 1.02 * pixels_per_unit), round(h * 1.02 * pixels_per_unit)
    scene.render.filepath = os.path.join(folder, ob.name + ".png")
    bpy.ops.render.render(write_still=True)
    print("[Drawdown] %s: %d x %d" % (ob.name, scene.render.resolution_x, scene.render.resolution_y))


out = sys.argv[sys.argv.index("--") + 1]
os.makedirs(out, exist_ok=True)
for make, scale in ((cassette, 240), (reel, 320), (pack, 128), (meter, 200), (lamp, 240)):
    draw(make, out, scale)
