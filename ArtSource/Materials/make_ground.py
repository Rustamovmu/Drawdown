"""Packs photo-scanned ground from Poly Haven (CC0) into three tall pictures Unity reads as texture arrays.

python3 make_ground.py <folder with the downloaded 2K pictures> <project folder>
"""
import os
import sys

from PIL import Image

SIZE = 2048
# The order is the number a ground material asks for (see GreyboxStreetBuilder.Earth).
LAYERS = ["asphalt_02", "concrete_pavement_02", "forrest_ground_01", "forest_leaves_04", "dry_decay_leaves", "brown_mud_03", "gravel", "grass_path_2"]


def main():
    source, project = sys.argv[1:]
    out = os.path.join(project, "Assets", "_Project", "Art", "PellLake", "Surfaces")
    os.makedirs(out, exist_ok=True)
    for kind, name, quality in (("colour", "Colour", 90), ("normal", "Normal", 90), ("arm", "Mask", 84)):
        tall = Image.new("RGB", (SIZE, SIZE * len(LAYERS)))
        for i, layer in enumerate(LAYERS):
            im = Image.open(os.path.join(source, "%s_%s.jpg" % (layer, kind))).convert("RGB")
            tall.paste(im if im.size == (SIZE, SIZE) else im.resize((SIZE, SIZE), Image.LANCZOS), (0, SIZE * i))
        path = os.path.join(out, "Ground%s.jpg" % name)
        tall.save(path, quality=quality)
        print(name, tall.size, os.path.getsize(path) // 1024, "KB")


main()
