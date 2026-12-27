"""Prepares what makes a room somebody's room: sofas, stoves, clocks, books, plants, tools, cakes.

blender --background --factory-startup --python furniture.py -- <raw folder> <project folder> <preview folder> [name ...]

The raw folder holds models from polyhaven.com (CC0), unpacked and each in a folder of its own, by the names below.
Everything stands on its origin with its front at -Y (Unity's +Z). What hangs on a wall has its origin on the wall, in its middle.
Three pictures each, as in weapons.py. When a model has several sets of pictures they are packed side by side.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import weapons  # noqa: E402
from weapons import bring, noise, one_mesh, picture  # noqa: E402

weapons.OUT = os.path.join(weapons.PROJECT, "Assets", "_Project", "Art", "Town")
HALF, SMALL = 512, 256
UPRIGHT = Matrix()


def pictures_of(material, folder):
    """Which files this material reads, by what they are for."""
    out = {}
    for node in material.node_tree.nodes if material and material.use_nodes else ():
        if node.type != "TEX_IMAGE" or not node.image:
            continue
        name = os.path.basename(node.image.filepath.replace("\\", "/"))
        for key, words in (("colour", ("_diff_",)), ("bumps", ("_nor_gl_",)), ("rough", ("_rough_", "_roughness_")), ("metal", ("_metal_", "_metallic_")), ("holes", ("_alpha_", "_opacity_"))):
            if any(w in name for w in words):
                out[key] = os.path.join(weapons.RAW, folder, "textures", name)
    return out


def read(files, holes):
    colour = picture(files["colour"], True)  # as it is written: Blender would lighten or darken the ones with sixteen bits
    flat = np.full_like(colour, 0.5) + np.array([0, 0, 0.5], np.float32)
    rough = picture(files["rough"], True)[:, :, 0] if "rough" in files else np.full(colour.shape[:2], 0.6, np.float32)
    metal = picture(files["metal"], True)[:, :, 0] if "metal" in files else np.zeros_like(rough)
    if holes:
        colour = np.dstack([colour, picture(files["holes"], True)[:, :, 0] if "holes" in files else np.ones_like(rough)])
    return [colour, picture(files["bumps"], True) if "bumps" in files else flat, np.dstack([metal, rough, np.ones_like(rough)])]


def made(name, folder, triangles, size=SMALL, scale=1.0, only=None, never=(), drop=("glass", "flame"), hang=False, pose=(0, 0, 0), paint=None, holes=False):
    """`only` and `never` choose pieces by a part of their names, `drop` leaves out materials, `pose` turns it, `paint` changes its colours."""
    def make():
        weapons.SIZE = size
        chosen = [o for o in bring(folder, None) if not o.name.startswith("wdg_") and "LOD1" not in o.name and (only is None or any(w in o.name for w in only)) and not any(w in o.name for w in never)]
        columns, parts = [], []
        for o in chosen:
            o.shape_key_clear()
            at = {}
            for i, m in enumerate(o.data.materials):
                files = pictures_of(m, folder) if m and not any(w in m.name[len(folder):] for w in drop) else {}
                if "colour" in files:
                    if files["colour"] not in [c["colour"] for c in columns]:
                        columns.append(files)
                    at[i] = [c["colour"] for c in columns].index(files["colour"])
            import bmesh
            b = bmesh.new()
            b.from_mesh(o.data)
            bmesh.ops.delete(b, geom=[f for f in b.faces if f.material_index not in at], context="FACES")
            if b.faces:
                b.to_mesh(o.data)
                parts.append((o, at))
            b.free()
        wide = 1 if len(columns) == 1 else 2 if len(columns) == 2 else 4
        if wide > 1:  # each piece's picture inside its own square first
            for o, at in parts:
                layer = o.data.uv_layers[0]
                for p in o.data.polygons:
                    u = [layer.data[i].uv[0] for i in p.loop_indices]
                    low = math.floor(sum(u) / len(u))
                    for i in p.loop_indices:
                        layer.data[i].uv = (min(0.999, max(0.001, layer.data[i].uv[0] - low)), layer.data[i].uv[1])
        where = {o.name: {o.data.materials[i].name: c for i, c in at.items()} for o, at in parts}
        count = sum(len(p.vertices) - 2 for o, _ in parts for p in o.data.polygons)
        turn = Matrix.Rotation(math.radians(pose[2]), 4, "Z") @ Matrix.Rotation(math.radians(pose[1]), 4, "Y") @ Matrix.Rotation(math.radians(pose[0]), 4, "X")
        it = one_mesh(name, [o for o, _ in parts], turn, min(1.0, triangles / count), scale=scale, shift=None if wide == 1 else lambda o, m: (1 / wide, where[o.name][m] / wide))
        co = np.array([v.co for v in it.data.vertices])
        lo, hi = co.min(axis=0), co.max(axis=0)
        it.data.transform(Matrix.Translation((-(lo[0] + hi[0]) / 2, -hi[1] if hang else -(lo[1] + hi[1]) / 2, -(lo[2] + hi[2]) / 2 if hang else -lo[2])))
        sets = [read(c, holes) for c in columns]
        while len(sets) < wide:
            sets.append([np.zeros_like(s) for s in sets[0]])
        sheets = [np.hstack([s[k] for s in sets]) for k in range(3)]
        if paint:
            sheets[0] = np.dstack([np.clip(paint(sheets[0][:, :, :3]), 0, 1), *([sheets[0][:, :, 3]] if holes else [])])
        return it, sheets
    return make


def tint(r, g, b, much=1.0, grey=0.0):
    """The whole of it a little redder, greener or duller."""
    def paint(c):
        mid = c.mean(axis=2, keepdims=True)
        c = mid * grey + c * (1 - grey)
        return c * (1 - much + much * np.array([r, g, b]))
    return paint


def cloth(r, g, b, above=0.42):
    """Only what is white: the bedspread, not the wood."""
    def paint(c):
        mid, spread = c.mean(axis=2, keepdims=True), (c.max(axis=2) - c.min(axis=2))[:, :, None]
        white = np.clip((mid - above) / 0.1, 0, 1) * np.clip((0.22 - spread) / 0.06, 0, 1)
        return c * (1 - white) + mid * np.array([r, g, b]) * white
    return paint


# ---- what nobody gives away: made here, with rounded edges and pictures painted in numpy ----

def nobodys_clock(sheet):
    """There is a maker's name on its face. In this town nobody made it."""
    high, wide = sheet.shape[:2]
    rows = slice(int(high * (1 - 0.66)), int(high * (1 - 0.585)))
    sheet = sheet.copy()
    sheet[rows, int(wide * 0.235):int(wide * 0.235) + int(wide * 0.08)] = sheet[rows, int(wide * 0.335):int(wide * 0.335) + int(wide * 0.08)]
    return sheet


def shaped(name, build, sheets, bevel=0.012, soft=2, angle=30, shade=42):
    """`build` gets a list to put boxes and lathes in; every face knows which corner of the sheet it is painted from."""
    def make():
        import bmesh
        size, pieces = SMALL, []
        weapons.SIZE = size
        build(pieces)
        b = bmesh.new()
        uv = b.loops.layers.uv.new("UVMap")
        for verts, faces, patch, round_ in pieces:
            mine = bmesh.new()
            vs = [mine.verts.new(v) for v in verts]
            for f in faces:
                mine.faces.new([vs[i] for i in f])
            bmesh.ops.recalc_face_normals(mine, faces=mine.faces)
            if round_:
                sharp = [e for e in mine.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(angle)]
                bmesh.ops.bevel(mine, geom=sharp, offset=round_, segments=soft, affect="EDGES", profile=0.5, clamp_overlap=True)
            co = np.array([v.co for v in mine.verts])
            lo, hi = co.min(axis=0), co.max(axis=0)
            span = max(hi - lo)
            fresh = {v: b.verts.new(v.co) for v in mine.verts}
            for f in mine.faces:
                g = b.faces.new([fresh[v] for v in f.verts])
                g.smooth = True
                n = f.normal
                axis = max(range(3), key=lambda i: abs(n[i]))
                i, j = ((1, 2), (0, 2), (0, 1))[axis]
                for loop, v in zip(g.loops, f.verts):
                    s, t = (v.co[i] - lo[i]) / span, (v.co[j] - lo[j]) / span
                    loop[uv].uv = (patch[0] + (patch[2] - patch[0]) * (0.02 + 0.96 * s), patch[1] + (patch[3] - patch[1]) * (0.02 + 0.96 * t))
            mine.free()
        mesh = bpy.data.meshes.new(name)
        b.to_mesh(mesh)
        b.free()
        it = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(it)
        bpy.context.view_layer.objects.active = it
        it.select_set(True)
        flat = it.modifiers.new("Triangles", "TRIANGULATE")
        bpy.ops.object.modifier_apply(modifier=flat.name)
        it.data.set_sharp_from_angle(angle=math.radians(shade))
        return it, sheets(size)
    return make


def block(x0, x1, y0, y1, z0, z1, patch, bevel=0.012, taper=1.0):
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    v = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)]
    v += [(cx + (x - cx) * taper, cy + (y - cy) * taper, z1) for x, y, _ in v[:4]]
    return v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], patch, bevel


def lathe(rings, patch, sides=18, x=0.0, y=0.0, open_=False):
    v = [(x + r * math.cos(2 * math.pi * i / sides), y + r * math.sin(2 * math.pi * i / sides), z) for r, z in rings for i in range(sides)]
    f = [(k * sides + i, k * sides + (i + 1) % sides, (k + 1) * sides + (i + 1) % sides, (k + 1) * sides + i) for k in range(len(rings) - 1) for i in range(sides)]
    if not open_:
        f += [tuple(range(sides))[::-1], tuple(range((len(rings) - 1) * sides, len(rings) * sides))]
    return v, f, patch, 0


A_, B_, C_, D_ = (0, 0.5, 0.5, 1), (0.5, 0.5, 1, 1), (0, 0, 0.5, 0.5), (0.5, 0, 1, 0.5)  # four quarters of a sheet


def quarters(a, b, c, d):
    """Four paints on one sheet, each (colour, metal, roughness, how blotchy)."""
    def sheets(size):
        h = size // 2
        colour, stuff = np.zeros((size, size, 3)), np.zeros((size, size, 3))
        for (y, x), (rgb, metal, rough, blotchy) in zip(((h, 0), (h, h), (0, 0), (0, h)), (a, b, c, d)):
            worn = (noise(size, 11, int(x + y * 3 + 5)) * 0.6 + noise(size, 110, int(x + y * 3 + 6)) * 0.4)[:h, :h]
            colour[y:y + h, x:x + h] = np.array(rgb) * (1 - blotchy + 2 * blotchy * worn)[:, :, None]
            stuff[y:y + h, x:x + h] = np.dstack([np.full((h, h), metal), np.clip(rough + (worn - 0.5) * 0.25, 0.05, 1), np.ones((h, h))])
        return [colour, np.zeros((size, size, 3)) + np.array([0.5, 0.5, 1.0]), stuff]
    return sheets


CHROME, BLACK, BRASS = ((0.62, 0.62, 0.60), 1.0, 0.25, 0.12), ((0.045, 0.045, 0.045), 0.0, 0.5, 0.2), ((0.50, 0.36, 0.17), 1.0, 0.34, 0.2)


def fridge(p):
    """Rounded like a loaf, one big door and a small one for ice, and a chrome handle."""
    p += [block(-0.36, 0.36, -0.27, 0.33, 0.06, 1.62, A_, 0.05), block(-0.35, 0.35, -0.335, -0.275, 0.10, 1.12, A_, 0.028), block(-0.35, 0.35, -0.335, -0.275, 1.14, 1.60, A_, 0.028)]
    p += [block(-0.31, -0.28, -0.385, -0.33, 0.86, 1.06, B_, 0.008), block(-0.31, -0.28, -0.385, -0.33, 1.20, 1.36, B_, 0.008), block(0.10, 0.28, -0.345, -0.334, 1.50, 1.535, B_, 0.003)]
    p += [block(-0.33, 0.33, -0.25, 0.30, 0.0, 0.07, C_, 0.0)]


def lamp_foot(p):
    p += [lathe([(0.085, 0), (0.088, 0.012), (0.05, 0.03), (0.03, 0.05), (0.075, 0.12), (0.095, 0.18), (0.07, 0.25), (0.025, 0.29), (0.014, 0.30), (0.012, 0.36)], A_, 20)]


def floor_lamp(p):
    p += [lathe([(0.15, 0), (0.15, 0.014), (0.13, 0.03), (0.03, 0.045), (0.014, 0.06), (0.012, 0.75), (0.02, 0.77), (0.012, 0.79), (0.012, 1.36)], A_, 20)]


def shade(low, high, tall):
    return lambda p: p.append(lathe([(low, 0.0), (low + (high - low) * 0.5 + 0.004, tall * 0.5), (high, tall)], A_, 24, open_=True))


def sink(p):
    """A steel basin set in a board of tiles, and its tap."""
    p += [block(-0.42, 0.42, -0.30, 0.30, 0.0, 0.03, A_, 0.006)]
    p += [block(-0.30, 0.10, -0.20, 0.18, 0.024, 0.0315, D_, 0.0)]
    p += [block(0.14, 0.38, -0.22, 0.20, 0.03, 0.036, A_, 0.004)]
    p += [lathe([(0.018, 0.03), (0.016, 0.26)], B_, 10, -0.10, 0.23), block(-0.115, -0.085, 0.02, 0.24, 0.25, 0.28, B_, 0.01), block(-0.112, -0.088, 0.02, 0.05, 0.21, 0.26, B_, 0.006)]
    p += [lathe([(0.026, 0.03), (0.026, 0.06), (0.018, 0.075)], B_, 8, x, 0.23) for x in (-0.19, -0.01)]


def bale(size):
    """Hay, pressed and tied. The picture is a thatched roof from Poly Haven, turned golden."""
    base = picture(os.path.join(weapons.RAW, "..", "raw28t", "thatch_roof_angled_diff.jpg"))[:size, :size]
    bumps = picture(os.path.join(weapons.RAW, "..", "raw28t", "thatch_roof_angled_nor.jpg"), True)[:size, :size]
    grey = base.mean(axis=2, keepdims=True)
    colour = np.clip(grey / grey.mean(), 0.25, 1.9) * np.array([0.50, 0.39, 0.19]) * 0.92
    return [colour, bumps, np.dstack([np.zeros((size, size)), np.full((size, size), 0.95), np.ones((size, size))])]


def hay(p):
    whole = (0, 0, 1, 1)
    p += [block(-0.60, 0.60, -0.29, 0.29, 0.0, 0.46, whole, 0.045)]
    for x in (-0.28, 0.28):
        p += [block(x - 0.008, x + 0.008, -0.297, 0.297, -0.002, 0.467, (0.02, 0.02, 0.05, 0.05), 0.0)]


def books(p):
    """A row of them, no two alike, one leaning."""
    rng = np.random.default_rng(1987)
    x = -0.24
    for i in range(13):
        w, h, d = rng.uniform(0.022, 0.05), rng.uniform(0.17, 0.25), rng.uniform(0.12, 0.17)
        patch = (A_, B_, C_, D_)[int(rng.integers(4))]
        k = 0.42 * rng.random(2)
        p += [block(x, x + w - 0.002, -d, 0.0, 0, h, (patch[0] + k[0] * 0.5, patch[1] + k[1] * 0.5, patch[0] + k[0] * 0.5 + 0.2, patch[1] + k[1] * 0.5 + 0.2), 0.003)]
        x += w


weapons.MADE = {
    # to sit, lie and eat
    "LeatherSofa": made("LeatherSofa", "sofa_02", 2700, HALF),
    "FlowerSofa": made("FlowerSofa", "sofa_03", 3400, HALF, scale=0.78, drop=("glass", "fringe")),
    "GreenChair": made("GreenChair", "GreenChair_01", 2400),
    "LoungeChair": made("LoungeChair", "mid_century_lounge_chair", 2800, scale=0.88),
    "BlackChair": made("BlackChair", "modern_arm_chair_01", 2800, scale=0.92),
    "RockingChair": made("RockingChair", "Rockingchair_01", 3000),
    "Ottoman": made("Ottoman", "Ottoman_01", 1300, scale=0.8),
    "LowTable": made("LowTable", "WoodenTable_01", 950, scale=0.72),
    "TallTable": made("TallTable", "side_table_tall_01", 850),
    "SideTable": made("SideTable", "side_table_01", 900, paint=tint(0.62, 0.52, 0.45)),
    "Bed": made("Bed", "GothicBed_01", 4800, HALF),
    "DiningTable": made("DiningTable", "dining_table", 1048, HALF, scale=0.70),
    "DiningChair": made("DiningChair", "dining_chair_02", 2200),
    "Stool": made("Stool", "painted_wooden_stool", 676),
    "WoodStool": made("WoodStool", "wooden_stool_01", 1500),
    "BarStool": made("BarStool", "metal_stool_01", 2000, scale=0.88),
    "WorkStool": made("WorkStool", "metal_stool_02", 1000),
    "PlasticChair": made("PlasticChair", "plastic_monobloc_chair_01", 1000),
    "SchoolChair": made("SchoolChair", "SchoolChair_01", 1700, scale=0.9),
    # to keep things in
    "GlassCabinet": made("GlassCabinet", "vintage_cabinet_01", 5200, HALF, scale=0.92),
    "Wardrobe": made("Wardrobe", "GothicCabinet_01", 4600, HALF, scale=0.86),
    "Commode": made("Commode", "GothicCommode_01", 2600, HALF, scale=0.84),
    "WhiteCabinet": made("WhiteCabinet", "painted_wooden_cabinet", 1500, HALF, scale=0.82),
    "BlueDresser": made("BlueDresser", "painted_wooden_cabinet_02", 966, HALF, scale=0.82),
    "WallShelf": made("WallShelf", "painted_wooden_shelves", 524, hang=True, scale=0.8),
    "LowCabinet": made("LowCabinet", "modern_wooden_cabinet", 3200, HALF, scale=0.60, only=("body",)),
    "CardDrawers": made("CardDrawers", "vintage_wooden_drawer_01", 3000, HALF, scale=0.84),
    "Rack": made("Rack", "worn_metal_rack", 2200, HALF),
    "Trolley": made("Trolley", "industrial_storage_cart", 2300, HALF, scale=0.72),
    # the kitchen
    "Stove": made("Stove", "electric_stove", 3600, HALF, drop=("flame",), scale=1.05),
    "Fridge": shaped("Fridge", fridge, quarters(((0.72, 0.70, 0.62), 0.0, 0.32, 0.05), CHROME, BLACK, BLACK)),
    "Sink": shaped("Sink", sink, quarters(((0.60, 0.61, 0.60), 0.9, 0.30, 0.10), CHROME, BLACK, ((0.20, 0.20, 0.20), 0.9, 0.35, 0.25))),
    "Microwave": made("Microwave", "vintage_microwave", 2000, drop=(), scale=0.50),
    "Kettle": made("Kettle", "vintage_electric_kettle", 1500, drop=(), scale=0.85),
    "Pot": made("Pot", "pot_enamel_01", 1300),
    "Pan": made("Pan", "brass_pan_01", 800),
    "TeaSet": made("TeaSet", "tea_set_01", 3200),
    "Bowl": made("Bowl", "wooden_bowl_02", 500, scale=1.7),
    "CuttingBoard": made("CuttingBoard", "wooden_cutting_board", 360),
    "Food": made("Food", "long_life_food", 1700),
    "Apple": made("Apple", "food_apple_01", 260, 128),
    "Cake": made("Cake", "carrot_cake", 1200),
    "Buns": made("Buns", "hamburger_buns", 1100),
    "Croissant": made("Croissant", "croissant", 600),
    # on the wall
    "Landscape": made("Landscape", "fancy_picture_frame_01", 940, hang=True),
    "OldTown": made("OldTown", "fancy_picture_frame_02", 3000, hang=True, scale=0.85),
    "Mirror": made("Mirror", "ornate_mirror_01", 2400, hang=True, scale=1.15),
    "WallClock": made("WallClock", "wall_clock", 900, hang=True, paint=nobodys_clock),
    "Telephone": made("Telephone", "vintage_telephone_wall_clock", 2600, hang=True, scale=0.8),
    "Dartboard": made("Dartboard", "dartboard", 1200, hang=True),
    "Hose": made("Hose", "garden_hose_wall_mounted_01", 3200, only=("garden_hose",), hang=True),
    "Postcards": made("Postcards", "postcard_set_01", 1360, HALF, hang=True),
    # clocks, photographs, light
    "MantelClock": made("MantelClock", "mantel_clock_01", 1100),
    "TallClock": made("TallClock", "vintage_grandfather_clock_01", 3200, HALF),
    "AlarmClock": made("AlarmClock", "alarm_clock_01", 1300),
    "Photo1": made("Photo1", "standing_picture_frame_01", 700),
    "Photo2": made("Photo2", "standing_picture_frame_02", 900),
    "LampFoot": shaped("LampFoot", lamp_foot, quarters(((0.42, 0.22, 0.13), 0.0, 0.22, 0.25), BRASS, BLACK, BLACK)),
    "FloorLamp": shaped("FloorLamp", floor_lamp, quarters(BRASS, BRASS, BLACK, BLACK)),
    "OilLamp": made("OilLamp", "vintage_oil_lamp", 1500),
    "Lantern": made("Lantern", "wooden_lantern_01", 2000),
    "Candles": made("Candles", "brass_candleholders", 2200, only=("holder_02",)),
    "Candelabra": made("Candelabra", "brass_candleholders", 4600, only=("holder_03",)),
    "CeilingFan": made("CeilingFan", "ceiling_fan", 3000),
    # what people love
    "Pillows": made("Pillows", "throw_pillows_01", 1200),
    "Plant1": made("Plant1", "potted_plant_01", 4600, HALF, never=("pebbles",), holes=True, scale=0.9),
    "Plant2": made("Plant2", "potted_plant_02", 3400, HALF, never=("dirt",), holes=True),
    "Cactus": made("Cactus", "potted_plant_04", 1900),
    "Vase1": made("Vase1", "ceramic_vase_01", 900),
    "Vase2": made("Vase2", "ceramic_vase_02", 900),
    "SmallTelevision": made("SmallTelevision", "television_02", 1700, scale=1.1),
    "Boombox": made("Boombox", "boombox", 2600),
    "TapePlayer": made("TapePlayer", "cassette_player", 1500),
    "Chess": made("Chess", "chess_set", 6000),
    "Ukulele": made("Ukulele", "Ukulele_01", 1500),
    "Suitcase1": made("Suitcase1", "vintage_suitcase", 1900, only=("suitcase_01",)),
    "Suitcase2": made("Suitcase2", "vintage_suitcase", 1900, only=("suitcase_02",)),
    "Basket": made("Basket", "wicker_basket_01", 2400, scale=1.35),
    "Football": made("Football", "football", 700, only=("inflated",)),
    "OldBat": made("OldBat", "baseball_bat", 400),
    "Duck": made("Duck", "rubber_duck_toy", 600, scale=0.45),
    "Books": shaped("Books", books, quarters(((0.30, 0.09, 0.07), 0.0, 0.6, 0.35), ((0.08, 0.14, 0.16), 0.0, 0.6, 0.35), ((0.42, 0.33, 0.20), 0.0, 0.65, 0.3), ((0.14, 0.11, 0.08), 0.0, 0.6, 0.35)), soft=1),
    # shops and work
    "WetFloor": made("WetFloor", "WetFloorSign_01", 228),
    "Broom": made("Broom", "plastic_broom", 1700),
    "Bucket": made("Bucket", "wooden_bucket_01", 1500),
    "TrashBag": made("TrashBag", "trashbag", 1400),
    "PlasticCrate": made("PlasticCrate", "plastic_crate_02", 2400, holes=True, paint=tint(0.80, 0.40, 0.09)),
    "Toolbox": made("Toolbox", "metal_toolbox", 2200),
    "Crowbar": made("Crowbar", "crowbar_01", 420, hang=True),
    "Handsaw": made("Handsaw", "handsaw_wood", 420, hang=True, pose=(-90, 0, 90)),
    "Sledge": made("Sledge", "sledgehammer_01", 460, hang=True),
    "SprayCans": made("SprayCans", "spray_paint_bottles", 1000),
    "Spade": made("Spade", "rusted_spade_01", 900, hang=True),
    "WateringCan": made("WateringCan", "watering_can_metal_01", 1500),
    "Cement": made("Cement", "cement_bag", 844),
    "Jerrycan": made("Jerrycan", "metal_jerrycan", 1800),
    "Vice": made("Vice", "bench_vice_01", 1500),
    "Chemistry": made("Chemistry", "chemistry_set", 6000, HALF, drop=()),
    "Microscope": made("Microscope", "vintage_microscope", 1600),
    "Chalkboard": made("Chalkboard", "standing_chalkboard_01", 1200),
    "Barrel": made("Barrel", "wine_barrel_01", 2200),
    "Chest": made("Chest", "wooden_crate_01", 2000),
    "SeedBags": made("SeedBags", "compost_bags", 1900, HALF, only=("floorstacked", "bags_standing")),
    "RustyDrum": made("RustyDrum", "barrel_stove", 2000),
    "RadioSet": made("RadioSet", "vintage_radio_transceiver", 5600, HALF),
    "Binders": made("Binders", "binder_notebook", 900),
    "Notepads": made("Notepads", "office_notepads", 378, only=("yellow", "sticky")),
    "FilmCamera": made("FilmCamera", "vintage_video_camera", 2000),
    "Bust": made("Bust", "marble_bust_01", 2400),
    "Cleaner": made("Cleaner", "all_purpose_cleaner", 420),
    "Bleach": made("Bleach", "bleach_bottle", 340),
    "HayBale": shaped("HayBale", hay, bale),
}
if __name__ == "__main__":
    weapons.main()
