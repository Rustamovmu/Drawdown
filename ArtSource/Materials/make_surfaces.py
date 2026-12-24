"""Packs photo-scanned surfaces from Poly Haven (CC0) into three tall pictures Unity reads as texture arrays.

python3 make_surfaces.py <folder with the downloaded 2K pictures> <project folder>

The colour is stored relative to the photo's own middle colour, so a blue house stays the blue it was painted,
and only the peeling, grain, rust and dirt come from the photograph.
"""
import os
import sys

import numpy as np
from PIL import Image

SIZE = 1024
# The order is the number each piece of a model carries (see kit.py).
LAYERS = ["blue_painted_planks", "weathered_plank_siding", "plastered_wall_05", "concrete_wall_006", "rock_boulder_dry",
          "concrete_wall_009", "green_metal_rust", "rusty_metal_02", "hessian_380", "brown_mud_03",
          "floor_tiles_06", "corrugated_iron_02", "painted_plaster_wall", "brick_wall_006", "concrete_block_wall"]  # there is no room for more: 15 means plain
DEEPEST = 4.0  # the brightest a spot can be, compared with the middle of its photo


def linear(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)


def picture(folder, name, kind):
    im = Image.open(os.path.join(folder, "%s_%s.jpg" % (name, kind))).convert("RGB")
    return im.resize((SIZE, SIZE), Image.LANCZOS)


def main():
    source, project = sys.argv[1:]
    out = os.path.join(project, "Assets", "_Project", "Art", "PellLake", "Surfaces")
    os.makedirs(out, exist_ok=True)
    tall = {k: Image.new("RGB", (SIZE, SIZE * len(LAYERS))) for k in ("Colour", "Normal", "Mask")}
    for i, name in enumerate(LAYERS):
        c = linear(np.asarray(picture(source, name, "colour"), np.float32) / 255)
        ratio = np.clip(c / np.maximum(np.median(c.reshape(-1, 3), 0), 0.004), 0, DEEPEST) ** 0.85
        tall["Colour"].paste(Image.fromarray((srgb(np.clip(ratio / DEEPEST, 0, 1)) * 255 + 0.5).astype(np.uint8)), (0, SIZE * i))
        tall["Normal"].paste(picture(source, name, "normal"), (0, SIZE * i))
        tall["Mask"].paste(picture(source, name, "arm"), (0, SIZE * i))
    for kind, im in tall.items():
        im.save(os.path.join(out, "Surface%s.jpg" % kind), quality=93, subsampling=0)
        print(kind, im.size, os.path.getsize(os.path.join(out, "Surface%s.jpg" % kind)) // 1024, "KB")


main()
