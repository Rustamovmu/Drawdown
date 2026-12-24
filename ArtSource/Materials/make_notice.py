"""Prints the notice that hangs on the lamplighter's door, soaks it, folds it, and writes his last words to Ada under it.

python3 make_notice.py <folder with the fonts> <Assets/_Project/Art/Story>
Fonts, all free: Old Standard TT and League Gothic (SIL Open Font License), Homemade Apple (Apache 2.0). They only leave their shapes in the picture.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONTS, OUT = sys.argv[1:]
W, H = 1024, 1448
rng = np.random.default_rng(1954)


def cloud(cells, seed):
    small = np.random.default_rng(seed).random((cells * H // W + 2, cells + 2))
    return np.asarray(Image.fromarray((small * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


ink = Image.new("L", (W, H), 0)
draw = ImageDraw.Draw(ink)


def printed(y, words, name, size, spread=0, wide=None):
    """One line in the middle, squeezed or stretched to a width the way a job printer picks his type."""
    f = font(name, size)
    if spread:
        words = (" " * spread).join(words)
    left, top, right, bottom = draw.textbbox((0, 0), words, font=f)
    line = Image.new("L", (right - left + 8, bottom - top + 8), 0)
    ImageDraw.Draw(line).text((4 - left, 4 - top), words, font=f, fill=255)
    if wide:
        line = line.resize((wide, line.height), Image.LANCZOS)
    ink.paste(line, ((W - line.width) // 2, y), line)
    return y + line.height


def rule(y, wide, thick):
    draw.rectangle(((W - wide) // 2, y, (W + wide) // 2, y + thick), fill=255)


rule(72, 860, 7)
rule(84, 860, 2)
printed(108, "TRI-VALLEY WATER AUTHORITY", "LeagueGothic.ttf", 74, wide=800)
printed(204, "PUBLIC NOTICE", "OldStandardTT-Bold.ttf", 118, wide=820)
rule(330, 300, 3)
printed(352, "to all persons living in the valley of", "OldStandardTT-Regular.ttf", 40)
printed(410, "PELL", "LeagueGothic.ttf", 150, spread=1, wide=360)
printed(566, "THE GATES OF THE DAM WILL BE CLOSED ON", "OldStandardTT-Bold.ttf", 36, wide=800)
printed(622, "SATURDAY, OCTOBER 23, 1954", "LeagueGothic.ttf", 92, wide=830)
printed(730, "AT TWELVE MIDNIGHT", "LeagueGothic.ttf", 138, wide=830)
rule(878, 860, 2)
for i, words in enumerate(("Every house is to be empty before that hour.",
                           "The lamps on Main Street will be kept burning",
                           "until the last family has gone up the hill.")):
    printed(898 + i * 48, words, "OldStandardTT-Regular.ttf", 39)
printed(1062, "E. Lindqvist, Lamplighter", "OldStandardTT-Bold.ttf", 38)
rule(1120, 860, 2)
rule(1128, 860, 7)

hand = Image.new("L", (W, 300), 0)
pen = ImageDraw.Draw(hand)
for i, words in enumerate(("Ada - go up with the first cart.", "I'll finish the street, and come.   E.")):
    pen.text((70 + 26 * i, 20 + i * 104), words, font=font("HomemadeApple-Regular.ttf", 41), fill=255)
hand = hand.rotate(1.6, Image.BICUBIC)

# Type that has been wet: it feathers a little, and the press did not touch everywhere.
type_ = np.asarray(ink.filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255
type_ = np.clip(type_ * (0.80 + 0.35 * cloud(190, 1)) * (0.82 + 0.3 * cloud(9, 2)), 0, 1) * 0.92
wrote = np.zeros((H, W), np.float32)
wrote[1148:1448] = np.asarray(hand.filter(ImageFilter.GaussianBlur(0.7)), np.float32) / 255
bled = np.asarray(Image.fromarray((wrote * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9)), np.float32) / 255

paper = np.ones((H, W, 3), np.float32) * np.array([0.845, 0.795, 0.665], np.float32)
paper *= (0.93 + 0.10 * cloud(260, 3) + 0.05 * cloud(500, 4))[..., None]
stain = np.clip((cloud(5, 5) * 0.65 + cloud(13, 6) * 0.35 - 0.50) * 3.2, 0, 1)
edge = np.clip(1 - np.abs(stain - 0.12) * 9, 0, 1)
paper *= 1 - (stain * 0.16 + edge * 0.13)[..., None] * np.array([0.7, 0.95, 1.35], np.float32)
y, x = np.mgrid[0:H, 0:W].astype(np.float32)
rim = np.minimum(np.minimum(x, W - x), np.minimum(y, H - y))
paper *= (0.74 + 0.26 * np.clip(rim / 110, 0, 1) ** 0.6)[..., None]
bumps = np.zeros((H, W), np.float32)
for at, along in ((H * 0.335, y), (H * 0.668, y), (W * 0.502, x)):  # it had been folded to fit a coat pocket
    away = along - at + (cloud(6, int(at)) - 0.5) * 7
    paper *= (1 - 0.16 * np.exp(-(away / 2.4) ** 2) + 0.07 * np.exp(-((away - 6) / 5) ** 2))[..., None]
    bumps += -np.exp(-(away / 3.5) ** 2) * 1.6
bumps += (cloud(16, 8) - 0.5) * 9 + (cloud(120, 9) - 0.5) * 0.9

dark, blue = np.array([0.105, 0.098, 0.09], np.float32), np.array([0.10, 0.12, 0.235], np.float32)
paper = paper * (1 - type_[..., None]) + dark * type_[..., None]
paper = paper * (1 - 0.18 * bled[..., None]) + blue * 0.18 * bled[..., None]
paper = paper * (1 - 0.86 * wrote[..., None]) + blue * 0.86 * wrote[..., None]

# Torn all round, more where the nail was pulled through.
ragged = rim - 9 - 13 * cloud(70, 10) - 9 * cloud(21, 11)
hole = np.hypot(x - W * 0.497, (y - 44) * 0.8) - 11 - 5 * cloud(60, 12)
clear = np.clip(np.minimum(ragged, np.where(y < 90, hole, 99)) / 1.6, 0, 1)
fibre = np.clip(1 - ragged / 7, 0, 1)
paper = paper * (1 - 0.5 * fibre[..., None]) + np.array([0.90, 0.87, 0.79], np.float32) * 0.5 * fibre[..., None]

os.makedirs(OUT, exist_ok=True)
Image.fromarray((np.dstack([np.clip(paper, 0, 1), clear]) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "Notice.png"), optimize=True)
gy, gx = np.gradient(bumps)
normal = np.dstack([-gx, gy, np.ones_like(gx)])
normal /= np.linalg.norm(normal, axis=2, keepdims=True)
Image.fromarray(((normal * 0.5 + 0.5) * 255).astype(np.uint8)).resize((W // 2, H // 2), Image.LANCZOS).save(os.path.join(OUT, "Notice_Normal.jpg"), quality=88)
print("[notice]", os.path.getsize(os.path.join(OUT, "Notice.png")) // 1024, "KB")
