"""The round of paper in a watchman's clock. It turns once in twelve hours, and every key leaves its number on it.

python3 make_watch_dial.py <folder with the fonts> <where the picture goes>
Fonts, both free (SIL Open Font License): Old Standard TT and League Gothic. They only leave their shapes in the picture.
There is a ring for each of the six keys, the outermost for the first. The game writes on it: Scripts/Night/WatchPicture.cs knows how wide the rings are.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONTS, OUT = sys.argv[1:3]
SIZE, OVER = 2048, 2
R = SIZE * OVER / 2
INK, RED = (34, 52, 46), (140, 44, 32)
RIM, HOURS, FIRST, LAST = 0.985, 0.900, 0.800, 0.350   # shares of the radius: the edge, the numbers, and where the rings of the keys begin and end
rng = np.random.default_rng(1987)


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name + ".ttf"), int(size * OVER))


def cloud(cells, seed):
    small = np.random.default_rng(seed).random((cells + 2, cells + 2))
    return np.asarray(Image.fromarray((small * 255).astype(np.uint8)).resize((SIZE, SIZE), Image.BICUBIC), np.float32) / 255


line = Image.new("L", (SIZE * OVER, SIZE * OVER), 0)
red = Image.new("L", line.size, 0)
pen, redpen = ImageDraw.Draw(line), ImageDraw.Draw(red)


def at(share, degrees):
    t = math.radians(degrees)
    return R + R * share * math.sin(t), R - R * share * math.cos(t)


def ring(share, wide):
    r = R * share
    pen.ellipse((R - r, R - r, R + r, R + r), outline=255, width=int(wide * OVER))


def turned(words, f, share, degrees, on=line, spread=0.0):
    """Letters round the middle, each on its own feet."""
    widths = [f.getlength(c) + spread * OVER for c in words]
    around = [w / (R * share) * 180 / math.pi for w in widths]
    where = degrees - sum(around) / 2
    for c, a in zip(words, around):
        piece = Image.new("L", (int(f.size * 2), int(f.size * 2)), 0)
        ImageDraw.Draw(piece).text((f.size, f.size), c, font=f, fill=255, anchor="mm")
        piece = piece.rotate(-(where + a / 2), Image.BICUBIC)
        x, y = at(share, where + a / 2)
        on.paste(255, (int(x - f.size), int(y - f.size)), piece)
        where += a


ring(RIM - 0.012, 3)
ring((HOURS + FIRST) / 2 + 0.010, 2.4)
for minute in range(0, 720, 5):
    long = 0.020 if minute % 60 else 0.044
    a, b = at(RIM - 0.014, minute / 2), at(RIM - 0.014 - long - (0.010 if minute % 15 == 0 else 0), minute / 2)
    pen.line((*a, *b), fill=255, width=int((4.4 if minute % 60 == 0 else 1.8) * OVER))
for hour in range(1, 13):
    turned(str(hour), font("LeagueGothic", 118), HOURS - 0.022, hour * 30)
step = (FIRST - LAST) / 6
for k in range(7):
    ring(FIRST - k * step, 1.6 if k % 6 else 2.6)
for hour in range(12):
    a, b = at(FIRST, hour * 30), at(LAST, hour * 30)
    pen.line((*a, *b), fill=150, width=int(1.4 * OVER))
    for quarter in (7.5, 15, 22.5):
        a, b = at(FIRST, hour * 30 + quarter), at(LAST, hour * 30 + quarter)
        pen.line((*a, *b), fill=54, width=int(1.0 * OVER))
for k in range(6):  # which ring is whose
    x, y = at(FIRST - (k + 0.5) * step, 240)
    pen.text((x, y), str(k + 1), font=font("OldStandardTT-Bold", 34), fill=190, anchor="mm")
turned("TRI-VALLEY WATER AUTHORITY", font("LeagueGothic", 58), 0.286, 0, spread=3)
pen.text((R, R - 0.150 * R), "WATCHMAN'S CLOCK", font=font("OldStandardTT-Bold", 38), fill=255, anchor="mm")
pen.text((R, R + 0.150 * R), "PELL LAKE DAM", font=font("LeagueGothic", 54), fill=255, anchor="mm")
pen.text((R, R + 0.215 * R), "TO BE KEPT SEVEN YEARS", font=font("OldStandardTT-Regular", 25), fill=235, anchor="mm")
# Red between six in the evening and six in the morning, as it was printed: only the night has to be watched.
r = R * (RIM - 0.006)
redpen.arc((R - r, R - r, R + r, R + r), 210, 450, fill=255, width=int(7 * OVER))

line = np.asarray(line.resize((SIZE, SIZE), Image.LANCZOS).filter(ImageFilter.GaussianBlur(0.7)), np.float32) / 255
red = np.asarray(red.resize((SIZE, SIZE), Image.LANCZOS).filter(ImageFilter.GaussianBlur(0.7)), np.float32) / 255
worn = 0.80 + 0.20 * np.clip(cloud(60, 3) * 1.6 - 0.2, 0, 1)
sheet = np.ones((SIZE, SIZE, 3), np.float32) * np.array((233, 223, 196), np.float32) / 255
sheet *= (0.965 + 0.05 * cloud(9, 1) + 0.03 * cloud(240, 2) + 0.020 * rng.random((SIZE, SIZE)))[..., None]
y, x = np.mgrid[0:SIZE, 0:SIZE] / SIZE * 2 - 1
out = np.sqrt(x * x + y * y)
sheet *= (1 - np.array((0.10, 0.16, 0.26), np.float32) * np.clip((out - 0.72) / 0.28, 0, 1)[..., None] ** 2)
# A wet thumb, and a ring from a cup that was put down on it.
for cx, cy, wide, thick, much in ((0.42, -0.38, 0.33, 0.020, 0.13), (-0.52, 0.50, 0.075, 0.075, 0.10)):
    away = np.abs(np.hypot(x - cx, y - cy) - (wide if thick < 0.05 else 0.0))
    stain = np.clip(1 - away / thick, 0, 1) * np.clip(cloud(7, 5) * 2.6 - 0.75, 0, 1.3)
    sheet *= 1 - (stain * much)[..., None] * np.array((0.6, 1.0, 1.7), np.float32)
for mask, colour in ((line * worn, INK), (red * worn, RED)):
    sheet = sheet * (1 - mask[..., None]) + np.array(colour, np.float32) / 255 * mask[..., None]
Image.fromarray((np.clip(sheet, 0, 1) * 255).astype(np.uint8)).save(OUT, quality=94)
