"""Prepares the weapons of Pell Lake: free scans and models, each made into one mesh with one set of pictures.

blender --background --factory-startup --python weapons.py -- <raw folder> <project folder> <preview folder> [name ...]

The raw folder holds, unpacked and each in a folder of its own:
  bolt_action_rifle_7_62, service_pistol, hatchet, baseball_bat, ammo_box, fish_knife, medical_tape   from polyhaven.com (CC0)
  shotgun   from opengameart.org/content/double-barrel-shotgun (CC0)

Whatever is held has its origin where the right palm closes round it, and points at -Y (Unity's +Z).
Three pictures each: colour, bumps, and what it is made of (red: metal, green: roughness, blue: how open to the light).
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402

RAW, PROJECT, PREVIEWS, *ONLY = sys.argv[sys.argv.index("--") + 1:]
OUT = os.path.join(PROJECT, "Assets", "_Project", "Art", "Weapons")
SIZE = 1024
UP_TO_POINTING = Matrix.Rotation(math.radians(90), 4, "X")  # what stands along +Z lies along -Y
ALONG_X = Matrix.Rotation(math.radians(-90), 4, "Z")        # what points along +X points along -Y


def bring(folder, names):
    path = os.path.join(RAW, folder)
    file = next(os.path.join(d, f) for d, _, fs in os.walk(path) for f in sorted(fs) if f.endswith(".blend") and "Hight" not in f)
    with bpy.data.libraries.load(file, link=False) as (has, wanted):
        wanted.objects = [n for n in has.objects if (n in names if names else True)]
    return [o for o in wanted.objects if o and o.type == "MESH"]


def picture(path, grey=False):
    """Rows of pixels from the bottom up, 0 to 1."""
    image = bpy.data.images.load(path)
    if grey or path.endswith(".exr"):
        image.colorspace_settings.name = "Non-Color"
    w, h = image.size
    pixels = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    pixels = pixels.reshape(h, w, 4)[:, :, :3]
    step = max(1, w // SIZE)
    if step > 1:
        pixels = pixels[: h // step * step, : w // step * step].reshape(h // step, step, w // step, step, 3).mean(axis=(1, 3))
    return pixels


def find(folder, *ends):
    path = os.path.join(RAW, folder, "textures")
    for end in ends:
        for f in sorted(os.listdir(path)):
            if f.rsplit(".", 1)[0] == folder + end:
                return os.path.join(path, f)
    return None


def scanned(folder, part=""):
    """The pictures of a Poly Haven scan."""
    colour = picture(find(folder, part + "_diff_1k"))
    bumps = find(folder, part + "_nor_gl_1k")
    bumps = picture(bumps, True) if bumps else np.full_like(colour, 0.5) + np.array([0, 0, 0.5], np.float32)
    rough = picture(find(folder, part + "_rough_1k"), True)[:, :, 0]
    metal = find(folder, part + "_metal_1k")
    metal = picture(metal, True)[:, :, 0] if metal else np.zeros_like(rough)
    return [colour, bumps, np.dstack([metal, rough, np.ones_like(rough)])]


def noise(size, cells, seed):
    rng = np.random.default_rng(seed)
    grid = rng.random((cells + 1, cells + 1))
    t = np.linspace(0, cells, size, endpoint=False)
    i, f = t.astype(int), t % 1
    f = f * f * (3 - 2 * f)
    a = grid[i][:, i] * (1 - f)[None] + grid[i][:, i + 1] * f[None]
    b = grid[i + 1][:, i] * (1 - f)[None] + grid[i + 1][:, i + 1] * f[None]
    return a * (1 - f)[:, None] + b * f[:, None]


def shotgun():
    """Its wood is a photograph. Its steel came pink, so it is painted again: blued, and worn grey where hands and holsters rub."""
    at = os.path.join(RAW, "shotgun", "Shotgun", "doubleBarrel")
    wood, rough, shade = picture(at + "D.png"), picture(at + "R.png", True)[:, :, 0], picture(at + "AO.png", True)[:, :, 0]
    is_wood = np.clip((wood[:, :, 0] - 0.03) / 0.05, 0, 1)
    worn = noise(SIZE, 7, 3) * 0.4 + noise(SIZE, 230, 4) * 0.35 + noise(SIZE, 500, 5) * 0.25
    scratched = np.clip((noise(SIZE, 420, 7) - 0.93) / 0.05, 0, 1) * np.clip(worn * 2.2 - 0.7, 0, 1)
    steel = np.array([0.165, 0.172, 0.185])[None, None] * (0.72 + 0.56 * worn[:, :, None]) + scratched[:, :, None] * 0.14
    grain = np.clip(wood * np.array([1.25, 1.12, 1.05]) * (0.80 + 0.35 * noise(SIZE, 60, 6)[:, :, None]), 0, 1)
    colour = grain * is_wood[:, :, None] + steel * (1 - is_wood[:, :, None])
    made = np.dstack([(1 - is_wood) * 0.95, np.where(is_wood > 0.5, 0.38 + 0.3 * rough, 0.36 + 0.22 * worn - 0.08 * scratched), np.clip(0.25 + shade, 0, 1)])
    return [colour, np.dstack([np.full_like(worn, 0.5), np.full_like(worn, 0.5), np.ones_like(worn)]), made]


def one_mesh(name, objects, turn, fewer=1.0, scale=1.0, origin=(0, 0, 0), shift=None):
    """Everything in one mesh, turned to point the right way, standing on its origin. `shift` moves a piece's picture on the sheet."""
    for o in bpy.data.objects:
        o.select_set(False)
    for o in objects:
        if o.name not in bpy.context.scene.collection.objects:
            bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()  # only now does Blender know where they are
    for o in objects:
        where = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = where
        for m in list(o.modifiers):
            if m.type in ("NODES", "TRIANGULATE", "WEIGHTED_NORMAL"):
                o.modifiers.remove(m)
        o.data = o.data.copy()
        layer = o.data.uv_layers[0] if o.data.uv_layers else None
        if layer is None:  # an attribute that is not marked as a picture's coordinates
            at = next(a for a in o.data.attributes if a.domain == "CORNER" and a.data_type in ("FLOAT2", "FLOAT_VECTOR"))
            places = [tuple(d.vector)[:2] for d in at.data]
            layer = o.data.uv_layers.new(name="UVMap")
            for d, p in zip(layer.data, places):
                d.uv = p
        layer.name = "UVMap"
        layer.active = True
        if shift:
            for p in o.data.polygons:
                wide, along = shift(o, o.data.materials[p.material_index].name)
                for i in p.loop_indices:
                    layer.data[i].uv = (layer.data[i].uv[0] * wide + along, layer.data[i].uv[1])
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1:
        bpy.ops.object.join()
    it = bpy.context.view_layer.objects.active
    it.data.transform(turn @ Matrix.Scale(scale, 4) @ Matrix.Translation(-Vector(origin)) @ it.matrix_world)
    it.matrix_world = Matrix()
    if fewer < 1:
        thin = it.modifiers.new("Fewer", "DECIMATE")
        thin.ratio = fewer
        bpy.ops.object.modifier_apply(modifier=thin.name)
    flat = it.modifiers.new("Triangles", "TRIANGULATE")  # one face of the free shotgun crosses itself
    bpy.context.view_layer.objects.active = it
    bpy.ops.object.modifier_apply(modifier=flat.name)
    it.name = it.data.name = name
    it.data.materials.clear()
    for p in it.data.polygons:
        p.material_index = 0
        p.use_smooth = True
    for a in [a.name for a in it.data.attributes if a.domain == "CORNER" and a.name not in ("UVMap",) and not a.is_internal and a.data_type in ("FLOAT_COLOR", "BYTE_COLOR", "FLOAT2")]:
        it.data.attributes.remove(it.data.attributes[a])
    bpy.ops.object.select_all(action="DESELECT")
    it.select_set(True)
    it.data.set_sharp_from_angle(angle=math.radians(42))
    return it


def rifle():
    main = "bolt_action_rifle_7_62"
    parts = [o for o in bring(main, None) if "bullet" not in o.name]
    a, b = scanned(main), scanned(main, "_accesories")
    # Two sets of pictures side by side on one sheet: the rifle on the left, its scope and cloth on the right.
    return one_mesh("Rifle", parts, ALONG_X, 0.62, origin=(-0.335, 0, -0.012), shift=lambda o, _: (0.5, 0.5 if "scope" in o.name or "wrap" in o.name else 0.0)), [np.hstack([x, y]) for x, y in zip(a, b)]


def pistol():
    parts = bring("service_pistol", ["service_pistol_pistol_a", "service_pistol_slide_a", "service_pistol_hammer_a", "service_pistol_trigger_a"])
    return one_mesh("Pistol", parts, ALONG_X, 0.85, origin=(0.004, 0, 0.005)), scanned("service_pistol")


def hatchet():
    colour, bumps, made = scanned("hatchet")
    orange = np.clip((colour[:, :, 0] - colour[:, :, 2] * 1.6 - 0.05) / 0.15, 0, 1)[:, :, None]
    colour = colour * (1 - orange) + colour.mean(axis=2, keepdims=True) * np.array([0.92, 0.62, 0.42]) * orange  # old leather, not orange plastic
    return one_mesh("Hatchet", bring("hatchet", ["hatchet"]), UP_TO_POINTING, 0.5, origin=(0, 0, -0.01), scale=1.35), [colour, bumps, made]


def bat():
    return one_mesh("Bat", bring("baseball_bat", ["baseball_bat"]), UP_TO_POINTING, 1.0, scale=0.92, origin=(0, 0, -0.13)), scanned("baseball_bat")


def scatter():
    parts = bring("shotgun", None)
    # Down at the wrist, where the stock is thin enough to hold.
    return one_mesh("Shotgun", parts, ALONG_X, 1.0, scale=0.152, origin=(-1.55, 0.107, -0.02)), shotgun()


def ammo():
    colour, bumps, made = scanned("ammo_box")
    # What is stencilled on it is misspelt, so it is painted over with the green around it.
    h, w = colour.shape[:2]
    words = (slice(int(h * (1 - 0.875)), int(h * (1 - 0.500))), slice(int(w * 0.064), int(w * 0.158)))
    green = np.median(colour[words].reshape(-1, 3), axis=0)
    colour[words] = green * (0.8 + 0.4 * noise(SIZE, 130, 8)[words][:, :, None])
    # Army green under the rust, light enough to be seen on a dark floor.
    colour = np.clip(colour * 1.9 + np.array([0.035, 0.045, 0.02]), 0, 1)
    grey = colour.mean(axis=2, keepdims=True)
    colour = (grey + (colour - grey) * 0.62) * np.array([0.95, 1.0, 1.0])
    made[:, :, 0] *= 0.25
    return one_mesh("AmmoBox", bring("ammo_box", None), Matrix(), 0.7, scale=0.72), [colour, bumps, made]


def knife():
    """For gutting fish. It stands on its handle, with the edge to one side; she holds it with the edge down."""
    return one_mesh("Knife", bring("fish_knife", None), KNIFE_TURN @ UP_TO_POINTING, 1.0, scale=1.16, origin=(0, 0, -0.052)), scanned("fish_knife")


def bandage():
    """A roll of white tape, a little larger than life, and dirty from thirty years in a drawer."""
    colour, bumps, made = scanned("medical_tape")
    dirt = noise(SIZE, 9, 21)[:, :, None] * 0.5 + noise(SIZE, 60, 22)[:, :, None] * 0.5
    return one_mesh("Bandage", bring("medical_tape", None), Matrix(), 1.0, scale=1.5, origin=(0, 0, -0.0125)), [colour * (0.72 + 0.28 * dirt) * np.array([1.0, 0.97, 0.90]), bumps, made]


KNIFE_TURN = Matrix.Rotation(math.radians(90), 4, "Y")
MADE = {"Knife": knife, "Bandage": bandage, "Rifle": rifle, "Pistol": pistol, "Hatchet": hatchet, "Bat": bat, "Shotgun": scatter, "AmmoBox": ammo}


def save(name, pixels):
    h, w = pixels.shape[:2]
    image = bpy.data.images.new(name, w, h, alpha=False)
    image.colorspace_settings.name = "Non-Color"
    full = np.ones((h, w, 4), np.float32)
    full[:, :, :3] = np.clip(pixels, 0, 1)
    image.pixels.foreach_set(full.reshape(-1))
    image.filepath_raw = os.path.join(OUT, name + ".jpg")
    image.file_format = "JPEG"
    image.save(quality=90)
    return image


def look(it, sheets):
    """One picture from the side and one from the front corner, to judge it by."""
    scene = bpy.context.scene
    mat = bpy.data.materials.new("Look")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shader = nodes["Principled BSDF"]
    images = []
    for image, colour in zip(sheets, (True, False, False)):
        node = nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(image.filepath_raw)
        node.image.colorspace_settings.name = "sRGB" if colour else "Non-Color"
        images.append(node)
    links.new(images[0].outputs["Color"], shader.inputs["Base Color"])
    bump = nodes.new("ShaderNodeNormalMap")
    links.new(images[1].outputs["Color"], bump.inputs["Color"])
    links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    split = nodes.new("ShaderNodeSeparateColor")
    links.new(images[2].outputs["Color"], split.inputs["Color"])
    links.new(split.outputs["Red"], shader.inputs["Metallic"])
    links.new(split.outputs["Green"], shader.inputs["Roughness"])
    it.data.materials.append(mat)
    points = [Vector(c) for c in it.bound_box]
    middle, wide = sum(points, Vector()) / 8, max(it.dimensions)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy, sun.rotation_euler = 3, (0.7, 0.3, 0.9)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam
    cam.data.lens, cam.data.clip_start = 60, 0.01
    scene.world = bpy.data.worlds.new("w")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.32, 0.36, 0.42, 1)
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 900, 500
    for i, way in enumerate((Vector((-1, 0.0, 0.12)), Vector((0.8, -0.75, 0.5)))):
        cam.location = middle + way.normalized() * wide * 1.95
        cam.rotation_euler = (middle - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, "%s_%d.png" % (it.name, i))
        bpy.ops.render.render(write_still=True)
    for o in (sun, cam):
        bpy.data.objects.remove(o)
    it.data.materials.clear()


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(PREVIEWS, exist_ok=True)
    for name in ONLY or MADE:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        it, sheets = MADE[name]()
        for part, pixels in zip(("", "_Normal", "_Made"), sheets):
            sheets[("", "_Normal", "_Made").index(part)] = save(name + part, pixels)
        look(it, sheets)
        it.data.materials.append(bpy.data.materials.new("Weapon"))
        path = os.path.join(OUT, name + ".fbx")
        bpy.ops.object.select_all(action="DESELECT")
        it.select_set(True)
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
        forget_where(path)
        co = np.array([v.co for v in it.data.vertices])
        # As Unity will see it: x to the right, y up, z along the barrel.
        lo, hi = co.min(axis=0), co.max(axis=0)
        print("[weapon] %-8s %5d triangles  x %.3f..%.3f  y %.3f..%.3f  z %.3f..%.3f" % (name, sum(len(p.vertices) - 2 for p in it.data.polygons), -hi[0], -lo[0], lo[2], hi[2], -hi[1], -lo[1]))


if __name__ == "__main__":
    main()
