"""Adds autumn maple leaves to the forest's stack of pictures, as number 12.

python3 -I make_maple_leaves.py <folder with LeafSet028_1K-JPG_*.jpg from ambientCG (CC0)> <project folder>

The upper half is the scan as it is: sixteen single leaves. The lower half is two sprays put together from them, for the crown of a tree.
Run it after forest.py has made its twelve pictures. It can be run again: whatever stood in place 12 is replaced.
"""
import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter

RAW, PROJECT = sys.argv[1:3]
OUT = os.path.join(PROJECT, "Assets", "_Project", "Art", "Forest")
SIZE, PLACE = 1024, 12
# Where each leaf lies on the scan: x, y, width, height. The stems point to the left.
LEAVES = [(11, 4, 225, 122), (290, 26, 167, 84), (536, 14, 180, 95), (790, 8, 217, 111), (10, 133, 227, 109), (274, 142, 204, 96), (558, 159, 163, 73), (783, 139, 231, 105),
          (12, 264, 221, 113), (280, 260, 209, 112), (524, 271, 228, 97), (769, 265, 234, 111), (4, 387, 247, 117), (284, 394, 196, 100), (523, 389, 224, 109), (792, 392, 182, 111)]


def scan(part, mode):
    return Image.open(os.path.join(RAW, "LeafSet028_1K-JPG_%s.jpg" % part)).convert(mode)


def spread(colour, alpha):
    """What is cut away takes the colour of the leaf beside it, or every leaf gets a pale rim."""
    a = np.asarray(alpha, np.float32) / 255
    rgb = np.asarray(colour, np.float32)
    out, open_ = rgb.copy(), a < 0.9
    for reach in (60, 14, 4):  # the nearest leaf has the last word
        near = gaussian_filter(a, reach)
        soft = np.dstack([gaussian_filter(rgb[..., k] * a, reach) for k in range(3)]) / np.maximum(near, 1e-5)[..., None]
        here = open_ & (near > 0.01)
        out[here] = soft[here]
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))


def turned_bumps(bumps, angle):
    """A picture of bumps that is turned has to have its slopes turned too."""
    v = np.asarray(bumps, np.float32) / 127.5 - 1
    c, s = math.cos(angle), math.sin(angle)
    return Image.fromarray(np.clip((np.stack([v[..., 0] * c - v[..., 1] * s, v[..., 0] * s + v[..., 1] * c, v[..., 2]], 2) + 1) * 127.5, 0, 255).astype(np.uint8))


def spray(seed, colour, alpha, bumps, rough):
    """A twig from the middle of the lower edge, with a dozen or so leaves on it."""
    dice = random.Random(seed)
    big = 512
    out = [Image.new("RGB", (big, big), (92, 66, 40)), Image.new("L", (big, big), 0), Image.new("RGB", (big, big), (128, 128, 255)), Image.new("L", (big, big), 200)]
    draw = [ImageDraw.Draw(p) for p in out]

    def twig(points, wide):
        for (x0, y0), (x1, y1) in zip(points, points[1:]):
            draw[0].line((x0, y0, x1, y1), fill=(74, 58, 44), width=wide)
            draw[1].line((x0, y0, x1, y1), fill=255, width=wide)

    main = [(256, 511)]
    for i in range(6):
        main.append((main[-1][0] + dice.uniform(-22, 22), main[-1][1] - 58))
    twig(main, 6)
    ends = [(main[-1], -90)]
    for i in range(1, 6):
        side = 1 if i % 2 else -1
        for way in (side, -side)[: 2 if i < 5 else 1]:
            angle = -90 + way * dice.uniform(38, 66)
            far = dice.uniform(56, 118) * (1.1 - i * 0.09)
            x, y = main[i]
            end = (x + far * math.cos(math.radians(angle)), y + far * math.sin(math.radians(angle)))
            twig([main[i], end], 3)
            ends.append((end, angle))
            ends.append((((x + end[0]) / 2, (y + end[1]) / 2), angle + way * 45))
            if dice.random() < 0.6:
                ends.append(((x + 0.7 * (end[0] - x), y + 0.7 * (end[1] - y)), angle - way * 50))
    dice.shuffle(ends)
    for (x, y), angle in ends:
        if dice.random() < 0.12:
            continue  # this one has fallen already
        lx, ly, w, h = LEAVES[dice.randrange(16)]
        lx, w = lx + w * 0.26, w * 0.74  # half of the stem is behind other leaves anyway
        box = (max(lx - 3, 0), max(ly - 3, 0), min(lx + w + 3, 1024), min(ly + h + 3, 512))
        size = dice.uniform(0.72, 0.98)
        turn = angle + dice.uniform(-28, 28)
        parts = []
        for picture in (colour, alpha, bumps, rough):
            piece = picture.crop(tuple(int(b) for b in box))
            parts.append(piece.resize((int(piece.size[0] * size), int(piece.size[1] * size)), Image.LANCZOS))
        parts[2] = turned_bumps(parts[2], math.radians(-turn))
        # The end of its stem sits on the twig: put it in the middle of a square and turn the square.
        wide, high = parts[0].size
        side = 2 * max(wide, high) + 4
        light = dice.uniform(0.82, 1.08)
        for k, piece in enumerate(parts):
            square = Image.new(piece.mode, (side, side), 0)
            square.paste(piece, (side // 2, side // 2 - high // 2))
            parts[k] = square.rotate(-turn, Image.BICUBIC)
        parts[0] = Image.fromarray(np.clip(np.asarray(parts[0], np.float32) * light, 0, 255).astype(np.uint8))
        corner = (int(x - side / 2), int(y - side / 2))
        for k in (0, 2, 3):
            out[k].paste(parts[k], corner, parts[1])
        out[1].paste(255, (corner[0], corner[1], corner[0] + side, corner[1] + side), parts[1])
    # Nothing may touch the border, or the neighbour in the stack shows through; only the twig comes in from below.
    edge = Image.new("L", (big, big), 0)
    ImageDraw.Draw(edge).rectangle((5, 5, big - 6, big), fill=255)
    out[1] = Image.fromarray(np.minimum(np.asarray(out[1]), np.asarray(edge)))
    return out


def main():
    colour, alpha, bumps, rough = scan("Color", "RGB"), scan("Opacity", "L"), scan("NormalGL", "RGB"), scan("Roughness", "L")
    colour = spread(colour, alpha)
    sheet = [Image.new("RGB", (SIZE, SIZE)), Image.new("L", (SIZE, SIZE)), Image.new("RGB", (SIZE, SIZE)), Image.new("L", (SIZE, SIZE))]
    for k, picture in enumerate((colour, alpha, bumps, rough)):
        sheet[k].paste(picture, (0, 0))
    for i, seed in enumerate((7, 21)):
        for k, picture in enumerate(spray(seed, colour, alpha, bumps, rough)):
            sheet[k].paste(picture, (i * 512, 512))
    low = (0, 512, 1024, 1024)
    sheet[0].paste(spread(sheet[0].crop(low), sheet[1].crop(low)), (0, 512))
    looks = np.dstack([np.asarray(sheet[0]), np.asarray(sheet[1])])
    b = np.asarray(sheet[2])
    feels = np.dstack([b[..., 0], b[..., 1], np.asarray(sheet[3])])
    for name, tile, mode, how in (("ForestColour.png", looks, "RGBA", dict(optimize=True)), ("ForestBumps.jpg", feels, "RGB", dict(quality=95, subsampling=0))):
        path = os.path.join(OUT, name)
        Image.MAX_IMAGE_PIXELS = None
        stack = np.asarray(Image.open(path).convert(mode))
        assert stack.shape[0] >= PLACE * SIZE, "run forest.py first"
        Image.fromarray(np.vstack([stack[:PLACE * SIZE], tile]), mode).save(path, **how)
        print(name, os.path.getsize(path) // 1024, "KB")
    share = [float((looks[y:y + 512, x:x + 512, 3] > 127).mean()) for y, x in ((0, 0), (512, 0), (512, 512))]
    print("covered: single leaves %.2f, sprays %.2f and %.2f" % tuple(share))


main()
