"""Cuts the words into the town's stone: white is untouched, black is the bottom of a letter. story_props.py lays it over granite.

python3 make_inscription.py <folder with the fonts> <raw folder>/memorial/inscription.png
Fonts, both free: Old Standard TT and League Gothic (SIL Open Font License). They only leave their shapes in the picture.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONTS, OUT = sys.argv[1:]
W, H = 2048, 1024  # 2.36 by 1.18 metres
TWICE = 2          # drawn larger, so that the edges come out clean

sheet = Image.new("L", (W * TWICE, H * TWICE), 0)


def line(y, words, name, tall, wide=None, spread=""):
    """One line in the middle, with capitals `tall` pixels high."""
    f = ImageFont.truetype(os.path.join(FONTS, name), 400)
    words = spread.join(words)
    left, top, right, bottom = f.getbbox(words)
    drawn = Image.new("L", (right - left, bottom - top), 0)
    ImageDraw.Draw(drawn).text((-left, -top), words, font=f, fill=255)
    capital = f.getbbox("H")[3] - f.getbbox("H")[1]
    scale = tall * TWICE / capital
    drawn = drawn.resize((int(wide * TWICE) if wide else int(drawn.width * scale), int(drawn.height * scale)), Image.LANCZOS)
    sheet.paste(drawn, ((sheet.width - drawn.width) // 2, y * TWICE), drawn)


line(110, "OLD PELL", "OldStandardTT-Bold.ttf", 104, spread="\u2009")
line(242, "GIVEN TO THE WATER, OCTOBER 23, 1954", "OldStandardTT-Bold.ttf", 33)
line(304, "EVERYBODY CAME UP THE HILL", "OldStandardTT-Bold.ttf", 50)
draw = ImageDraw.Draw(sheet)
draw.rectangle((760 * TWICE, 384 * TWICE, (W - 760) * TWICE, 387 * TWICE), fill=255)

# A chisel leaves a groove with sloping sides: deepest where a stroke is widest.
solid = np.asarray(sheet, np.float32) / 255
deep = np.zeros_like(solid)
for reach, share in ((2, 0.4), (5, 0.35), (9, 0.25)):
    deep += share * np.asarray(sheet.filter(ImageFilter.GaussianBlur(reach)), np.float32) / 255
deep = np.minimum(deep, solid)
Image.fromarray(((1 - deep) * 255).astype(np.uint8)).resize((W, H), Image.LANCZOS).save(OUT)
print("wrote", OUT)
