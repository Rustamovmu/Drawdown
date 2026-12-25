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
    "WatchLamp": prop("WatchLamp", "industrial_wall_lamp", 2400, HALF, less=("industrial_wall_lamp_glass",)),
}
weapons.main()
