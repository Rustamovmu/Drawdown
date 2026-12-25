"""Prepares what the story needs: the set in the lamplighter's doorway, the stool it stands on, Odell's loudspeaker, and the town's stone.

blender --background --factory-startup --python story_props.py -- <raw folder> <project folder> <preview folder> [name ...]

The raw folder holds, unpacked and each in a folder of its own, from polyhaven.com (CC0):
  vintage_radio_transceiver, painted_wooden_stool, boombox, namaqualand_boulder_05, Lantern_01
and in memorial/: tex/granite_tile_03_*.jpg (also polyhaven.com, CC0) and inscription.png (from ArtSource/Materials/make_inscription.py)
Everything stands on its origin and has its front at -Y (Unity's +Z). Three pictures each, as in weapons.py.
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import weapons  # noqa: E402
from weapons import bring, noise, one_mesh, picture, scanned  # noqa: E402

weapons.OUT = os.path.join(weapons.PROJECT, "Assets", "_Project", "Art", "Story")


def two_sheets(folder, part):
    """Its own pictures on the left of one sheet, those of its smaller pieces on the right."""
    return [np.hstack([a, b]) for a, b in zip(scanned(folder), scanned(folder, part))]


def set_():
    name = "vintage_radio_transceiver"
    parts = [o for o in bring(name, None) if o.name != name + "_cable" and "morse" not in o.name]
    return one_mesh("OldSet", parts, Matrix(), 0.42, scale=1.1, shift=lambda _, m: (0.5, 0.5 if "accessories" in m else 0.0)), two_sheets(name, "_accessories")


def stool():
    return one_mesh("Stool", bring("painted_wooden_stool", None), Matrix(), 1.0), scanned("painted_wooden_stool")


def loudspeaker():
    return one_mesh("Loudspeaker", bring("boombox", None), Matrix(), 0.5, shift=lambda _, m: (0.5, 0.5 if "speakers" in m else 0.0)), two_sheets("boombox", "_speakers")


# ---- the stone at the top of the boat ramp ----

LEANS = math.radians(33)            # how far its face lies back
FACE = (2.36, 1.18)                 # metres of polished granite in the picture
MIDDLE = Vector((0.02, -0.20, 0.56))  # of the face
SHEET = 2048


def granite():
    """The polished side: granite with the joints of the tiles left out, the inscription cut into it, and thirty years of weather."""
    at = os.path.join(weapons.RAW, "memorial")
    weapons.SIZE = SHEET
    colour, made = picture(os.path.join(at, "tex", "granite_tile_03_colour.jpg")), picture(os.path.join(at, "tex", "granite_tile_03_arm.jpg"), True)
    side = colour.shape[0]
    one = (slice(int(side * 0.515), int(side * 0.985)), slice(int(side * 0.35), int(side * 0.65)))  # a single tile
    def laid(pixels):
        tile = pixels[one]
        tile = np.vstack([np.hstack([tile, tile[:, ::-1]]), np.hstack([tile, tile[:, ::-1]])[::-1]])
        high, wide = SHEET // 2, SHEET
        return np.tile(tile, (high // tile.shape[0] + 1, wide // tile.shape[1] + 1, 1))[:high, :wide]
    colour, rough = laid(colour), laid(made)[:, :, 1]
    deep = 1 - picture(os.path.join(at, "inscription.png"), True)[:, :, 0]
    weapons.SIZE = 1024

    up, across = np.gradient(-deep * 9.0)  # rows run from the bottom up
    bumps = np.dstack([-across, -up, np.ones_like(deep)])
    bumps = bumps / np.linalg.norm(bumps, axis=2, keepdims=True) * 0.5 + 0.5
    cloud = (noise(SHEET, 6, 41) * 0.5 + noise(SHEET, 23, 42) * 0.3 + noise(SHEET, 90, 43) * 0.2)[: SHEET // 2]
    runs = np.repeat(noise(SHEET, 70, 44)[:1], SHEET // 2, axis=0) * np.linspace(0.2, 1, SHEET // 2)[:, None]  # rain leaves streaks from the top
    grey = colour.mean(axis=2, keepdims=True)
    colour = (grey + (colour - grey) * 0.45) * np.array([1.18, 1.2, 1.2]) * (0.78 + 0.3 * cloud[:, :, None]) * (1 - 0.22 * runs[:, :, None])
    colour *= 1 - 0.80 * np.clip(deep * 1.6, 0, 1)[:, :, None]     # soot and moss sit in the letters
    rough = np.clip(0.30 + 0.25 * cloud + 0.15 * rough + 0.35 * deep, 0, 1)
    return [colour, bumps, np.dstack([np.zeros_like(deep), rough, 1 - 0.55 * deep])]


def memorial():
    """A boulder out of the valley with one side sawn off and polished."""
    it = one_mesh("Memorial", bring("namaqualand_boulder_05", ["namaqualand_boulder_05_LOD2"]), Matrix.Diagonal((1.62, 1.95, 2.25, 1)), 1.0, origin=(0.05, 0.02, 0.05))
    away = Vector((0, -math.cos(LEANS), math.sin(LEANS)))
    across, up = Vector((1, 0, 0)), Vector((0, math.sin(LEANS), math.cos(LEANS)))
    shape = bmesh.new()
    shape.from_mesh(it.data)
    uv = shape.loops.layers.uv.active
    for f in shape.faces:
        for loop in f.loops:
            loop[uv].uv = loop[uv].uv.x * 0.5, loop[uv].uv.y * 0.5  # the scan lies at the bottom left of the sheet
    cut = bmesh.ops.bisect_plane(shape, geom=shape.verts[:] + shape.edges[:] + shape.faces[:], plane_co=MIDDLE, plane_no=away, clear_outer=True)
    rim = [e for e in cut["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
    for f in bmesh.ops.holes_fill(shape, edges=rim, sides=0)["faces"]:
        if f.normal.dot(away) < 0:
            f.normal_flip()
        f.smooth = False
        for loop in f.loops:
            there = loop.vert.co - MIDDLE
            loop[uv].uv = 0.5 + (there.dot(across) + 0.08) / FACE[0], 0.75 + (there.dot(up) + 0.04) / FACE[1] * 0.5
    edge = [v.co - MIDDLE for v in {v for e in rim if e.is_valid for v in e.verts}]
    print("[stone] its face reaches %.2f to %.2f across and %.2f to %.2f up" % (min(e.dot(across) for e in edge), max(e.dot(across) for e in edge), min(e.dot(up) for e in edge), max(e.dot(up) for e in edge)))
    for high in np.arange(-0.4, 0.45, 0.1):
        near = [e.dot(across) for e in edge if abs(e.dot(up) - high) < 0.05]
        if near:
            print("[stone]    at %.1f from %.2f to %.2f" % (high, min(near), max(near)))
    bmesh.ops.triangulate(shape, faces=shape.faces[:])
    shape.to_mesh(it.data)
    shape.free()
    it.data.set_sharp_from_angle(angle=math.radians(42))

    sheets = []
    scan = scanned("namaqualand_boulder_05")
    grey = scan[0].mean(axis=2, keepdims=True)
    scan[0] = (grey + (scan[0] - grey) * 0.35) * np.array([0.80, 0.82, 0.82])  # the same stone, outside and inside
    for scan, face in zip(scan, granite()):
        low = np.hstack([scan, np.full_like(scan, 0.5)])
        sheets.append(np.vstack([low, face]).astype(np.float32))
    return it, sheets


def lantern():
    """An old brass lantern, small enough that twenty of them may stand together. Its glass and its flame are made in the game."""
    it = one_mesh("Lantern", bring("Lantern_01", ["Lantern_01"]), Matrix(), 0.075)
    colour, bumps = picture(weapons.find("Lantern_01", "_brass_diff_1k")), picture(weapons.find("Lantern_01", "_brass_nor_gl_1k"), True)
    metal, rough = (picture(weapons.find("Lantern_01", "_brass_%s_1k" % what), True)[:, :, 0] for what in ("metallic", "roughness"))
    return it, [colour, bumps, np.dstack([metal, np.clip(rough + 0.12, 0, 1), np.ones_like(rough)])]


weapons.MADE = {"Lantern": lantern, "OldSet": set_, "Stool": stool, "Loudspeaker": loudspeaker, "Memorial": memorial}
weapons.main()
