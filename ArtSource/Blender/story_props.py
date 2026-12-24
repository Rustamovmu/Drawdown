"""Prepares what the first chapter needs: the set in the lamplighter's doorway, the stool it stands on, and Odell's loudspeaker.

blender --background --factory-startup --python story_props.py -- <raw folder> <project folder> <preview folder> [name ...]

The raw folder holds, unpacked and each in a folder of its own, from polyhaven.com (CC0):
  vintage_radio_transceiver, painted_wooden_stool, boombox
Everything stands on its origin and has its front at -Y (Unity's +Z). Three pictures each, as in weapons.py.
"""
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import weapons  # noqa: E402
from weapons import bring, one_mesh, scanned  # noqa: E402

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


weapons.MADE = {"OldSet": set_, "Stool": stool, "Loudspeaker": loudspeaker}
weapons.main()
