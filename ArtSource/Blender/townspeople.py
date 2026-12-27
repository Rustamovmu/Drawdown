"""Prepares the people of Pell Lake, and one set of recorded moves for the men and one for the women. Run fetch_people.py first.

blender --background --factory-startup --python townspeople.py -- <download folder> <project folder> <preview folder>
PART=<a name from CAST>, MotionsM or MotionsF does only that one, so several can run side by side.
"""
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from people import *  # noqa: E402,F401,F403

FOLK = os.path.join(PROJECT, "Assets", "_Project", "Art", "People", "Folk")
# Who they are in the town, and which Rocketbox avatar plays them.
CAST = {"Sheriff": "Security_Male_01", "Hale": "Construction_Male_02", "Rosa": "Female_Adult_01", "Holt": "Delivery_Male_01", "Bram": "Male_Adult_05", "Ada": "Business_Female_02",
        "Lyle": "Male_Adult_03", "June": "Female_Adult_09", "Dell": "Male_Adult_12", "Emmett": "Male_Adult_13", "Pete": "Wood_Male_01",
        "Odell": "Male_Adult_10", "Hollis": "Male_Adult_14", "Joe": "Male_Adult_02", "Vera": "Female_Adult_14", "Rick": "Male_Adult_20", "Connie": "Medical_Female_01",
        "Mina": "Female_Child_02", "Gus": "Male_Child_01", "Crewe": "Business_Male_03", "Elias": "Male_Adult_07",
        "Guard": "Police_Male_02"}  # one of the masked men who keep people away from the lake
# The recordings, and how many frames of each are kept.
MOVES = {"Idle": ("idle_neutral_01", 300), "Breathe": ("idle_breathe_01", None), "LookAround": ("idle_look_around_01", None), "Wait": ("idle_waiting_01", 420),
         "TouchFace": ("idle_touch_face_01", None), "Talk1": ("gestic_talk_neutral_01", 420), "Talk2": ("gestic_talk_relaxed_01", 420), "Walk": ("walk_neutral", None),
         "Run": ("run_fast_01", None), "Wave": ("wave_01", None), "Sit": ("sit_chair_idle_neutral_01", 360), "SitLook": ("sit_chair_idle_look_around", None),
         "SitTable": ("sit_table_idle_relaxed_01", 400), "Drink": ("drink_drinking", 360), "Newspaper": ("newspaper_hand_idle", 400)}


def avatar(who):
    things = bring_in(os.path.join(DOWNLOADS, "folk", "%s__%s_facial.fbx" % (who, who)))
    arm, ob = next(o for o in things if o.type == "ARMATURE"), next(o for o in things if o.type == "MESH")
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
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    arm.name = arm.data.name = "Rig"
    return arm, ob


def star(down, across, at, size):
    """How far inside a five-pointed star every pixel is: 1 inside, 0 outside."""
    x, y = across - at[0], at[1] - down
    angle = np.abs((np.arctan2(x, y) / (2 * np.pi) * 5 + 0.5) % 1 - 0.5) / 5 * 2 * np.pi
    r = np.hypot(x, y)
    tip, notch = np.array((size, 0.0)), size * 0.42 * np.array((np.cos(np.pi / 5), np.sin(np.pi / 5)))
    side = (notch[0] - tip[0]) * (r * np.sin(angle) - tip[1]) - (notch[1] - tip[1]) * (r * np.cos(angle) - tip[0])
    return side > 0


def workwear(x):
    """Blue jeans become the brown trousers of a man who went to work in 1954."""
    blue = np.clip((x[..., 2] - x[..., 0]) / 0.06 - 0.2, 0, 1)[..., None]
    grey = x[..., :3].mean(axis=2, keepdims=True)
    x[..., :3] = x[..., :3] * (1 - blue) + np.clip(grey * np.array([0.98, 0.82, 0.64], x.dtype) * 0.9, 0, 1) * blue
    return x


def uniform(x):
    """The guard's grey becomes the tan of the Pell County sheriff, and his labels become stars."""
    h, w = x.shape[:2]
    rows, cols = np.mgrid[0:h, 0:w].astype(np.float32)
    down, across = 1 - rows / h, cols / w
    light, colour = x[..., :3].max(2), x[..., :3].max(2) - x[..., :3].min(2)
    label = (across > 0.535) & (across < 0.584) & (down > 0.450) & (down < 0.473)
    x[label] = np.roll(x, int(0.055 * w), 1)[label]
    for middle in (0.154, 0.858):
        patch = np.hypot(across - middle, down - 0.522) < 0.030
        x[patch] = np.roll(x, int(0.062 * h), 0)[patch]
    light = x[..., :3].max(2)
    shirt = np.clip((light - 0.15) / 0.06, 0, 1) * (colour < 0.09) * (down < 0.85)
    tan = np.clip(light[..., None] * np.array([1.82, 1.56, 1.12], np.float32), 0, 1)
    x[..., :3] = x[..., :3] * (1 - shirt[..., None]) + tan * shirt[..., None]
    gold, brown = np.array([0.80, 0.62, 0.26], np.float32), np.array([0.25, 0.15, 0.09], np.float32)
    for middle in (0.154, 0.858):
        away = np.hypot(across - middle, down - 0.522)
        x[away < 0.027, :3], x[(away < 0.027) & (away > 0.0245), :3] = brown, gold
        x[star(down, across, (middle, 0.522), 0.019), :3] = gold
    x[star(down, across, (0.560, 0.458), 0.0165), :3] = gold
    return x


def strokes(down, across, at, tall, turned, words):
    """Stencilled letters, upright or upside down: how much of every pixel is paint."""
    shapes = {"T": ((0, 1, .7, 1), (.35, 1, .35, 0)), "V": ((0, 1, .36, 0), (.36, 0, .72, 1)), "W": ((0, 1, .22, 0), (.22, 0, .45, .8), (.45, .8, .68, 0), (.68, 0, .9, 1)),
              "A": ((0, 0, .36, 1), (.36, 1, .72, 0), (.14, .34, .58, .34))}
    wide = {"T": .7, "V": .72, "W": .9, "A": .72}
    turn = np.deg2rad(turned)
    x, y = (across - at[0]) / tall, (at[1] - down) / tall
    x, y = x * np.cos(turn) + y * np.sin(turn), y * np.cos(turn) - x * np.sin(turn)
    pen, paint = -(sum(wide[c] for c in words) + 0.3 * (len(words) - 1)) / 2, np.zeros_like(x)
    for c in words:
        for x0, y0, x1, y1 in shapes[c]:
            ax, ay, bx, by = pen + x0, y0 - .5, pen + x1, y1 - .5
            t = np.clip(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1)
            paint = np.maximum(paint, np.clip((0.105 - np.hypot(x - ax - t * (bx - ax), y - ay - t * (by - ay))) / 0.03, 0, 1))
        pen += wide[c] + 0.3
    return paint


def authority(x):
    """No police: the letters on his chest and back are those of the Tri-Valley Water Authority."""
    h, w = x.shape[:2]
    rows, cols = np.mgrid[0:h, 0:w].astype(np.float32)
    down, across = 1 - rows / h, cols / w
    cloth = x[int(h * (1 - 0.66)):int(h * (1 - 0.60)), int(w * 0.13):int(w * 0.27)].copy() * 0.8  # a quiet piece of his sleeve
    for left, right, top, low in ((0.434, 0.562, 0.256, 0.312), (0.394, 0.480, 0.424, 0.470)):
        r0, r1, c0, c1 = int(h * (1 - low)), int(h * (1 - top)), int(w * left), int(w * right)
        x[r0:r1, c0:c1] = np.resize(cloth, (max(r1 - r0, cloth.shape[0]), cloth.shape[1], 4))[:r1 - r0, np.arange(c1 - c0) % cloth.shape[1]]
    paint = np.maximum(strokes(down, across, (0.498, 0.284), 0.034, 180, "TVWA"), strokes(down, across, (0.437, 0.447), 0.019, 4, "TVWA"))[..., None]
    worn = 0.78 + 0.22 * np.sin(across * 900) * np.sin(down * 1100)
    x[..., :3] = x[..., :3] * (1 - paint * worn[..., None]) + np.array([0.66, 0.63, 0.54], np.float32) * paint * worn[..., None]
    return x


def keep_picture(source, name, bump=False):
    im = bpy.data.images.load(source)
    w, h = im.size
    x = np.array(im.pixels[:], np.float32).reshape(h, w, 4)
    bpy.data.images.remove(im)
    see_through = "opacity" in source and not bump
    if bump:  # which way is up can be worked out, because a real bump map agrees with itself
        nx, ny = x[..., 0] - 0.5, x[..., 1] - 0.5
        if float((np.gradient(nx, axis=0) * np.gradient(ny, axis=1)).sum()) < 0:
            x[..., 1] = 1 - x[..., 1]
    if name == "Elias_body":
        x = workwear(x)
    if name == "Sheriff_body":
        x = uniform(x)
    if name == "Guard_equipment":  # what kind of radio it is, and the picture on it, are of another year
        rows, cols = np.mgrid[0:h, 0:w].astype(np.float32)
        dark = (cols / w > 0.055) & (cols / w < 0.155) & (1 - rows / h > 0.05) & (1 - rows / h < 0.275)
        x[dark, :3] = np.minimum(x[dark, :3] * 0.4, 0.09)
    if name == "Guard_body":
        x = authority(x)
    for _ in range(1 if max(w, h) > 1024 else 0):  # half the size
        x = (x[::2, ::2] + x[1::2, ::2] + x[::2, 1::2] + x[1::2, 1::2]) / 4
    im = bpy.data.images.new(name, x.shape[1], x.shape[0], alpha=True)
    im.pixels.foreach_set(x.astype(np.float32).ravel())
    path = os.path.join(FOLK, name + (".png" if see_through else ".jpg"))
    im.filepath_raw, im.file_format = path, "PNG" if see_through else "JPEG"
    im.save(quality=88) if not see_through else im.save()
    return path


def person(name):
    new_file()
    who = CAST[name]
    arm, ob = avatar(who)
    ob.name = ob.data.name = name
    gun = [i for i, m in enumerate(ob.data.materials) if "pistol" in m.name]
    if gun:  # none of them carries one
        work = bmesh.new()
        work.from_mesh(ob.data)
        bmesh.ops.delete(work, geom=[f for f in work.faces if f.material_index in gun], context="FACES")
        work.to_mesh(ob.data)
        work.free()
        for i in reversed(gun):
            ob.data.materials.pop(index=i)
    parts = []
    for mat in list(ob.data.materials):
        part = mat.name.split("_", 1)[1].split(".")[0]
        parts.append(part)
        start = os.path.join(DOWNLOADS, "folk", "%s__%s" % (who, mat.name.split(".")[0]))
        colour = next(p for p in (start + "_color.tga", start + "_opacity_color.tga") if os.path.exists(p))
        painted = keep_picture(colour, "%s_%s" % (name, part))
        if os.path.exists(start + "_normal.tga"):
            keep_picture(start + "_normal.tga", "%s_%s_Normal" % (name, part), bump=True)
        mat.name = "%s_%s" % (name, part)
        mat.use_nodes = True
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        nodes.clear()
        surface, picture_, out = nodes.new("ShaderNodeBsdfPrincipled"), nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeOutputMaterial")
        picture_.image = bpy.data.images.load(painted)
        surface.inputs["Roughness"].default_value = 0.8
        links.new(picture_.outputs["Color"], surface.inputs["Base Color"])
        if painted.endswith(".png"):
            links.new(picture_.outputs["Alpha"], surface.inputs["Alpha"])
        links.new(surface.outputs["BSDF"], out.inputs["Surface"])
    arm.animation_data_create()
    save([arm, ob], "Folk/" + name, arm)
    sex = "f" if "Female" in who else "m"
    for clip in ("Idle", "Walk"):
        borrow(arm, clip, os.path.join(DOWNLOADS, "folk", "%s_%s.max.fbx" % (sex, MOVES[clip][0])), 30)
    portrait(arm, name)


def portrait(arm, name):
    scene = bpy.context.scene
    scene.render.engine, scene.view_settings.view_transform = "BLENDER_EEVEE", "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 300, 620
    s = scene.render.image_settings
    s.file_format, s.color_mode = "PNG", "RGB"
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.42, 0.40, 0.38, 1)
    scene.world = world
    sun, cam = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")), bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    sun.data.energy, sun.rotation_euler, cam.data.lens = 2.4, (0.9, 0, 0.6), 60
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam
    arm.animation_data.action = bpy.data.actions["Idle"]
    scene.frame_set(5)
    face = arm.pose.bones["Bip01 Head"].head.z + 0.06
    for i, (at, angle, away) in enumerate(((0.9, 0.35, 3.9), (face, 0.2, 0.95), (0.9, 2.7, 3.9))):
        hips = arm.pose.bones["Bip01 Pelvis"].head
        at = Vector((hips.x, hips.y, at))
        cam.location = at + Vector((math.sin(angle) * away, -math.cos(angle) * away, 0.1))
        cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, "%s_%d.png" % (name, i))
        bpy.ops.render.render(write_still=True)


def moves(sex):
    """The skeleton alone: Unity lays its moves over every person of that build."""
    new_file()
    arm, ob = avatar(CAST["Rosa" if sex == "f" else "Dell"])
    bpy.data.objects.remove(ob)
    for name, (clip, most) in MOVES.items():
        borrow(arm, name, os.path.join(DOWNLOADS, "folk", "%s_%s.max.fbx" % (sex, clip)), most)
    save([arm], "Folk/Motions" + sex.upper(), arm, 1.5)


if __name__ == "__main__":
    os.makedirs(FOLK, exist_ok=True)
    os.makedirs(PREVIEWS, exist_ok=True)
    part = os.environ.get("PART")
    for name in ([part] if part else [*CAST, "MotionsM", "MotionsF"]):
        moves(name[-1].lower()) if name.startswith("Motions") else person(name)
