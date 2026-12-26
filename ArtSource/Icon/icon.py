"""The program's icon: Wren's recorder in front of the green light of Low Town.

    blender -b --factory-startup ArtSource/Blender/TapeRecorder.blend -P ArtSource/Icon/icon.py -- <folder>
    python3 ArtSource/Icon/icon.py <folder> Assets/_Project/Art/UI/Icon.png

It also writes IconGround.png and IconFront.png beside it, for phones: every maker cuts another shape out of the two.
"""
import math
import sys

SIZE = 1024
LAYER, SAFE = 432, 66 / 108  # Android's layers, and how much of them is seen in every shape


def render(folder):
    import bpy
    from mathutils import Euler, Vector
    scene = bpy.context.scene
    recorder = bpy.data.objects['TapeRecorder']
    middle = sum((Vector(corner) for corner in recorder.bound_box), Vector()) / 8
    recorder.data.transform(__import__('mathutils').Matrix.Translation(-middle))
    recorder.rotation_euler = Euler((math.radians(-14), math.radians(20), math.radians(5)))
    colour = {'Glow': (0.9, 0.3, 0.1, 1), 'Glass': (0.02, 0.05, 0.05, 1), 'OldGlow': (0.2, 1, 0.6, 1)}
    for material in recorder.data.materials:
        shader = material.node_tree.nodes['Principled BSDF']
        shader.inputs['Roughness'].default_value = 0.42
        if material.name in colour:
            shader.inputs['Base Color'].default_value = colour[material.name]

    def lamp(name, at, power, tint, size):
        light = bpy.data.objects.new(name, bpy.data.lights.new(name, 'AREA'))
        light.data.energy, light.data.color, light.data.size = power, tint, size
        light.location = at
        light.rotation_euler = (-Vector(at)).to_track_quat('-Z', 'Y').to_euler()
        scene.collection.objects.link(light)

    lamp('evening', (-0.6, 0.35, 0.75), 14, (1.0, 0.80, 0.58), 0.35)
    lamp('low town', (0.65, 0.30, 0.05), 5, (0.25, 1.0, 0.68), 0.3)
    lamp('sky', (0.0, -0.4, 0.9), 2.2, (0.75, 0.82, 1.0), 0.8)
    eye = bpy.data.objects.new('eye', bpy.data.cameras.new('eye'))
    eye.location, eye.data.lens = (0, 0, 1.05), 95
    scene.collection.objects.link(eye)
    scene.camera = eye
    scene.world = bpy.data.worlds.new('night')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value = (0.03, 0.05, 0.055, 1)
    scene.render.engine, scene.cycles.samples, scene.cycles.use_denoising = 'CYCLES', 96, True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.render.film_transparent = True
    scene.view_settings.view_transform = 'Standard'
    scene.render.filepath = folder + '/recorder.png'
    bpy.ops.render.render(write_still=True)


def put_together(folder, out):
    import numpy
    from PIL import Image, ImageDraw, ImageFilter
    y, x = numpy.mgrid[0:SIZE, 0:SIZE] / SIZE
    glow = numpy.exp(-((x - 0.60) ** 2 + (y - 0.40) ** 2) / 0.075)[..., None]
    mist = numpy.clip((y - 0.35) / 0.65, 0, 1)[..., None] ** 1.5
    back = numpy.array([9, 19, 21.0]) + glow * numpy.array([38, 128, 98.0]) + mist * numpy.array([26, 34, 30.0])
    back += numpy.random.default_rng(1987).normal(0, 1.3, back.shape)  # no bands
    sheet = Image.fromarray(numpy.clip(back, 0, 255).astype('uint8')).convert('RGBA')
    recorder = Image.open(folder + '/recorder.png').convert('RGBA')
    shadow = Image.new('RGBA', recorder.size, (0, 6, 8, 0))
    shadow.putalpha(recorder.getchannel('A').filter(ImageFilter.GaussianBlur(26)).point(lambda a: int(a * 0.75)))
    ground = sheet.copy()
    sheet.alpha_composite(shadow, (0, 24))
    sheet.alpha_composite(recorder)
    layers(ground, shadow, recorder, out)
    big = Image.new('L', (SIZE * 2, SIZE * 2), 0)
    ImageDraw.Draw(big).rounded_rectangle((64, 64, SIZE * 2 - 64, SIZE * 2 - 64), 400, fill=255)
    sheet.putalpha(big.resize((SIZE, SIZE), Image.LANCZOS))
    sheet.save(out)


def layers(ground, shadow, recorder, out):
    import numpy
    from PIL import Image
    solid = numpy.argwhere(numpy.asarray(recorder.getchannel('A')) > 128)[:, ::-1]
    middle = (solid.min(0) + solid.max(0)) / 2
    share = SAFE * LAYER / (2 * numpy.linalg.norm(solid - middle, axis=1).max())  # the furthest corner still fits into the circle
    size = round(SIZE * share)
    at = [round(LAYER / 2 - m * share) for m in middle]
    front = Image.new('RGBA', (LAYER, LAYER), (0, 6, 8, 0))
    front.alpha_composite(shadow.resize((size, size), Image.LANCZOS), (at[0], at[1] + round(24 * share)))
    front.alpha_composite(recorder.resize((size, size), Image.LANCZOS), tuple(at))
    front.save(out.replace('.png', 'Front.png'))
    ground.convert('RGB').resize((LAYER, LAYER), Image.LANCZOS).save(out.replace('.png', 'Ground.png'))


if __name__ == '__main__':
    if 'bpy' in sys.modules or '--' in sys.argv:
        render(sys.argv[-1])
    else:
        put_together(sys.argv[1], sys.argv[2])
