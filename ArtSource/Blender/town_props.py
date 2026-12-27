"""Prepares what stands about in the bigger town: furniture, lamps, wheelchairs, a horse for the carousel.

blender --background --factory-startup --python town_props.py -- <raw folder> <project folder> <preview folder> [name ...]

The raw folder holds models from polyhaven.com (CC0), unpacked and each in a folder of its own, by the names below.
Everything stands on its origin and has its front at -Y (Unity's +Z). Three pictures each, as in weapons.py.
"""
import math
import os
import sys

from mathutils import Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import weapons  # noqa: E402
from weapons import bring, one_mesh, scanned  # noqa: E402

weapons.OUT = os.path.join(weapons.PROJECT, "Assets", "_Project", "Art", "Town")
FULL, HALF = 1024, 512


def find(folder, *ends):
    """A picture by the end of its name. Not everybody calls the same thing the same."""
    path = os.path.join(weapons.RAW, folder, "textures")
    for end in ends:
        for same in (end, end.replace("_rough_", "_roughness_"), end.replace("_metal_", "_metallic_"), end.replace("_rough_", "_arm_")):
            for f in sorted(os.listdir(path)):
                if f.rsplit(".", 1)[0].lower() == (folder + same).lower():
                    return os.path.join(path, f)
    return None


def without(it, *materials):
    """The same mesh without everything made of these."""
    import bmesh
    b = bmesh.new()
    b.from_mesh(it.data)
    gone = [f for f in b.faces if it.data.materials[f.material_index].name in materials]
    bmesh.ops.delete(b, geom=gone, context="FACES")
    b.to_mesh(it.data)
    b.free()


def prop(name, folder, triangles, size=HALF, scale=1.0, only=None, never=(), part="", turn=0.0, less=(), stays=False):
    def make():
        weapons.SIZE = size
        parts = [o for o in bring(folder, None) if not o.name.startswith("wdg_") and o.name not in never and (only is None or only(o.name))]
        for o in parts:
            o.shape_key_clear()
            if less:
                without(o, *less)
        if (only is not None or folder in ("cardboard_box_01",)) and not stays:  # it stood beside its brothers
            for o in parts:
                o.location = (0, 0, o.location[2])
        count = sum(len(p.vertices) - 2 for o in parts for p in o.data.polygons)
        it = one_mesh(name, parts, Matrix.Rotation(math.radians(turn), 4, "Z"), min(1.0, triangles / count), scale=scale)
        low = min(v.co.z for v in it.data.vertices)
        it.data.transform(Matrix.Translation((0, 0, -low)))
        return it, scanned(folder, part)
    return make


def coins(name, count, spread):
    """A little heap: half of them silver, half of them copper. Each has a rim, a ring of beads and a star, drawn here."""
    import bpy
    import numpy as np

    def make():
        size = 256
        weapons.SIZE = size
        rng = np.random.default_rng(1987 + count)
        v, u = np.mgrid[0:size, 0:size] / (size - 1.0)
        x, y = (u * 2 % 1) * 2 - 1, v * 4 - 1          # the lower half of the sheet: two faces beside each other
        r, a = np.hypot(x, y), np.arctan2(y, x)
        height = np.clip((r - 0.86) / 0.04, 0, 1) * 1.0
        height += 0.6 * np.clip((0.035 - np.hypot((r - 0.76), (np.mod(a + np.pi / 36, np.pi / 18) - np.pi / 36) * 0.76)) / 0.015, 0, 1)
        star = 0.52 * np.cos(np.pi / 5) / np.cos(np.mod(a + np.pi / 2, 2 * np.pi / 5) - np.pi / 5) * (0.72 + 0.28 * np.abs(np.cos(2.5 * (a + np.pi / 2))) ** 2)
        height += 0.8 * np.clip((star - r) / 0.06, 0, 1)
        height[v >= 0.5] = (np.sin(u[v >= 0.5] * 700) * 0.5 + 0.5) * 0.8  # the upper half: a milled edge
        gx, gy = np.gradient(height, axis=1) * 5.0, np.gradient(height, axis=0) * 5.0
        n = np.dstack([-gx, -gy, np.ones_like(gx)])
        n /= np.linalg.norm(n, axis=2, keepdims=True)
        worn = weapons.noise(size, 9, 2) * 0.6 + weapons.noise(size, 90, 3) * 0.4
        silver, copper = np.array([0.80, 0.79, 0.75]), np.array([0.86, 0.60, 0.30])
        colour = np.where((u < 0.5)[:, :, None], silver, copper) * (0.62 + 0.38 * np.clip(height, 0, 1) + 0.18 * (worn - 0.5))[:, :, None]
        rough = np.clip(0.42 - 0.20 * np.clip(height, 0, 1) + 0.25 * (worn - 0.5), 0.12, 0.8)
        sheets = [np.clip(colour, 0, 1).astype(np.float32), (n * 0.5 + 0.5).astype(np.float32), np.dstack([np.ones_like(rough), rough, np.ones_like(rough)]).astype(np.float32)]

        verts, faces, uvs = [], [], []
        sides, wide, thick = 18, 0.036, 0.0055
        for i in range(count):
            t, far = i * 2.399963, spread * math.sqrt((i + 0.3) / count)
            under = sum(1 for _ in range(1) if i % 4 == 3) * thick
            at = Matrix.Translation((far * math.cos(t), far * math.sin(t), thick / 2 + under + 0.004 * (i % 3 == 2))) @ Matrix.Rotation(rng.uniform(0, 6.28), 4, "Z") @ Matrix.Rotation(rng.uniform(-0.16, 0.16) + (0.5 if i % 7 == 6 else 0), 4, "X")
            if i % 7 == 6:
                at = Matrix.Translation((0, 0, 0.013)) @ at
            left = 0.0 if rng.random() < 0.5 else 0.5
            big = wide * (1.0 if left == 0.0 else 0.86)
            for z, flip in ((thick / 2, False), (-thick / 2, True)):
                ringed = [len(verts) + k for k in range(sides)]
                for k in range(sides):
                    b = 2 * math.pi * k / sides
                    verts.append(tuple(at @ Matrix.Translation((big * math.cos(b), big * math.sin(b), z)).to_translation()))
                face = [(k, (left + 0.25 + 0.245 * math.cos(2 * math.pi * k / sides), 0.25 + 0.245 * math.sin(2 * math.pi * k / sides))) for k in range(sides)]
                if flip:
                    face.reverse()
                faces.append([ringed[k] for k, _ in face])
                uvs.append([p for _, p in face])
            top, low = len(verts) - 2 * sides, len(verts) - sides
            for k in range(sides):
                j = (k + 1) % sides
                faces.append([low + k, low + j, top + j, top + k])
                uvs.append([(left + 0.5 * k / sides, 0.55), (left + 0.5 * (k + 1) / sides, 0.55), (left + 0.5 * (k + 1) / sides, 0.95), (left + 0.5 * k / sides, 0.95)])
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(verts, [], faces)
        layer = mesh.uv_layers.new(name="UVMap")
        for poly, places in zip(mesh.polygons, uvs):
            poly.use_smooth = False
            for loop, p in zip(poly.loop_indices, places):
                layer.data[loop].uv = p
        it = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(it)
        return it, sheets
    return make


weapons.find = find
aged = lambda n: n.endswith("_aged")  # noqa: E731
weapons.MADE = {
    "Wheelchair": prop("Wheelchair", "wheelchair_01", 5200, FULL),
    "HospitalBed": prop("HospitalBed", "old_bed_frame", 5200, FULL),
    "MedicalBox": prop("MedicalBox", "medical_box", 1100),
    "Crutches": prop("Crutches", "vintage_crutches_01", 1100),
    "Desk": prop("Desk", "metal_office_desk", 3200, FULL),
    "Files": prop("Files", "drawer_cabinet", 3000, FULL),
    "CashRegister": prop("CashRegister", "CashRegister_01", 3200, HALF, less=("CashRegister_01_glass",)),
    "SteelShelves": prop("SteelShelves", "steel_frame_shelves_01", 2200),
    "DisplayShelves": prop("DisplayShelves", "wooden_display_shelves_01", 2200),
    "Carton": prop("Carton", "cardboard_box_01", 700),
    "HandTruck": prop("HandTruck", "hand_truck", 2400),
    "ToolChest": prop("ToolChest", "metal_tool_chest", 2200),
    "BarberChair": prop("BarberChair", "BarberShopChair_01", 3400, FULL),
    "Projector": prop("Projector", "filmstrip_projector_8mm", 4200, HALF, scale=2.2, only=lambda n: not any(w in n for w in ("cable", "schuko", "cord")), stays=True),
    "Television": prop("Television", "Television_01", 1500),
    "Armchair": prop("Armchair", "ArmChair_01", 3000),
    "Chair": prop("Chair", "painted_wooden_chair_02", 1246, HALF, never=("old",), scale=0.82),
    "RoundTable": prop("RoundTable", "round_wooden_table_01", 2200, HALF, scale=0.78),
    "DayBed": prop("DayBed", "vintage_day_bed", 2700),
    "Nightstand": prop("Nightstand", "ClassicNightstand_01", 1300),
    "Hydrant": prop("Hydrant", "fire_hydrant", 3400, HALF, only=aged, part="_aged"),
    "TrashCan": prop("TrashCan", "metal_trash_can", 2300, HALF, only=lambda n: "rust" not in n),
    "TownLamp": prop("TownLamp", "street_lamp_01", 4600, HALF, less=("street_lamp_01_glass",), scale=1.12),
    "MeterBox": prop("MeterBox", "utility_box_01", 1600),
    "Bench": prop("Bench", "painted_wooden_bench", 630, HALF, scale=1.12),
    "CoveredCar": prop("CoveredCar", "covered_car", 6200, FULL),
    "PicnicTable": prop("PicnicTable", "wooden_picnic_table", 2600, HALF, part="_top", scale=0.96),
    "FireRing": prop("FireRing", "stone_fire_pit", 2600, HALF, scale=1.15),
    "Lifebuoy": prop("Lifebuoy", "lifebuoy", 1300),
    "CarouselHorse": prop("CarouselHorse", "horse_statue_01", 4200, FULL, scale=7.4, less=("horse_statue_01_base",)),
    "GothicStatue": prop("GothicStatue", "gothic_statue", 5200, FULL),
    "IronGate": prop("IronGate", "large_iron_gate", 9000, HALF),
    "Drum": prop("Drum", "Barrel_01", 1500, HALF, part="_explosive"),
    "Ladder": prop("Ladder", "wooden_ladder", 1700),
    "Tyre": prop("Tyre", "old_tyre", 1100),
    "Crate": prop("Crate", "wooden_crate_02", 1900),
    "Sofa": prop("Sofa", "Sofa_01", 3000, FULL),
    "Bookshelf": prop("Bookshelf", "wooden_bookshelf_worn", 2200),
    "DeskLamp": prop("DeskLamp", "desk_lamp_arm_01", 2200),
    "LifeJacket": prop("LifeJacket", "life_jacket", 2200),
    "Sconce": prop("Sconce", "industrial_caged_sconce", 2400, HALF, only=lambda n: n == "industrial_caged_sconce_c"),
    "CoinsFew": coins("CoinsFew", 5, 0.075),
    "Coins": coins("Coins", 12, 0.14),
    "CoinsMany": coins("CoinsMany", 30, 0.23),
    "SupplyCrate": prop("SupplyCrate", "wooden_military_crate", 2600, FULL),
    "WatchLamp": prop("WatchLamp", "industrial_wall_lamp", 2400, HALF, less=("industrial_wall_lamp_glass",)),
}
if __name__ == "__main__":
    weapons.main()
