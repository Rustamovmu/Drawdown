"""The last page of the gate book, and what Gus has pinned to his board.

python3 make_papers.py <folder with the fonts> <Assets/_Project/Art/Story>
Fonts, all free: Old Standard TT, League Gothic, Reenie Beanie and La Belle Aurore (SIL Open Font License), Homemade Apple and Permanent Marker (Apache 2.0).
They only leave their shapes in the picture. The photograph is taken in the game itself, see the end of this file.
"""
import json
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONTS, OUT = sys.argv[1:3]
rng = np.random.default_rng(1152)
INK, RED, PENCIL = (28, 34, 58), (122, 34, 26), (62, 60, 58)


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name + ".ttf"), size)


def cloud(w, h, cells, seed):
    small = np.random.default_rng(seed).random((max(2, cells * h // w) + 2, cells + 2))
    return np.asarray(Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255


def paper(w, h, colour, seed, wet=0.0, worn=0.2):
    base = np.ones((h, w, 3), np.float32) * np.array(colour, np.float32) / 255
    base *= (0.94 + 0.08 * cloud(w, h, w // 5, seed) + 0.05 * cloud(w, h, w // 3, seed + 1))[..., None]
    if wet:
        stain = np.clip((cloud(w, h, 4, seed + 2) * 0.65 + cloud(w, h, 11, seed + 3) * 0.35 - 0.5) * 3.2, 0, 1)
        edge = np.clip(1 - np.abs(stain - 0.12) * 9, 0, 1)
        base *= 1 - wet * (stain * 0.16 + edge * 0.15)[..., None] * np.array([0.7, 0.95, 1.35], np.float32)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    rim = np.minimum(np.minimum(x, w - x), np.minimum(y, h - y))
    base *= (1 - worn + worn * np.clip(rim / (min(w, h) * 0.09), 0, 1) ** 0.6)[..., None]
    return base


def written(base, marks, strength=0.9):
    """`marks` is a list of (mask, colour, how much the water has pulled at it)."""
    for mask, colour, runs in marks:
        if runs:
            ran = np.asarray(mask.filter(ImageFilter.GaussianBlur(9)), np.float32) / 255
            down = np.asarray(mask.resize((mask.width, mask.height)).transform(mask.size, Image.AFFINE, (1, 0, 0, 0, 1, -14)).filter(ImageFilter.GaussianBlur(7)), np.float32) / 255
            ran = np.clip(ran + down, 0, 1) * runs * 0.55
            base = base * (1 - ran[..., None]) + np.array(colour, np.float32) / 255 * ran[..., None]
        ink = np.asarray(mask.filter(ImageFilter.GaussianBlur(0.6 + 1.4 * runs)), np.float32) / 255
        ink = np.clip(ink * (0.86 + 0.24 * cloud(mask.width, mask.height, mask.width // 7, 77)), 0, 1) * strength * (1 - 0.25 * runs)
        base = base * (1 - ink[..., None]) + np.array(colour, np.float32) / 255 * ink[..., None]
    return base


def picture(base, clear=None):
    data = (np.clip(base, 0, 1) * 255).astype(np.uint8)
    return Image.fromarray(data if clear is None else np.dstack([data, (clear * 255).astype(np.uint8)]), "RGB" if clear is None else "RGBA")


# ---- the gate book ----

def gate_book():
    W, H = 1720, 1180
    half = W // 2
    base = paper(W, H, (214, 203, 172), 5, wet=1.0, worn=0.24)
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    base *= (1 - 0.42 * np.exp(-np.abs(x - half) / 26) - 0.10 * np.exp(-np.abs(x - half) / 120))[..., None]  # down into the fold
    printed, pen, wet, crossed = (Image.new("L", (W, H), 0) for _ in range(4))
    p = ImageDraw.Draw(printed)
    rules = Image.new("L", (W, H), 0)
    r = ImageDraw.Draw(rules)

    def head(x0, words, size, y0, name="LeagueGothic"):
        f = font(name, size)
        p.text((x0 + half / 2 - p.textlength(words, font=f) / 2, y0), words, font=f, fill=255)

    for side in (0, half):
        head(side, "TRI-VALLEY WATER AUTHORITY", 44, 44)
        head(side, "PELL DAM      GATE BOOK" if side == 0 else "SATURDAY, OCTOBER 23, 1954", 34, 98)
        for i in range(17):
            r.line((side + 62, 196 + i * 54, side + half - 62, 196 + i * 54), fill=150, width=2)
        r.line((side + 62, 150, side + half - 62, 150), fill=255, width=4)
        r.line((side + (62 if side == 0 else 236), 150, side + (62 if side == 0 else 236), 196 + 16 * 54), fill=190, width=2)

    hand = font("LaBelleAurore", 52)

    def write(on, x0, row, words, size=None, lean=0.0):
        f, wide = hand if size is None else font("LaBelleAurore", size), int(on.width)
        room, small = (half if x0 < half else W) - 66 - x0, size or 52
        while p.textlength(words, font=f) > room:  # he writes closer when the line gets short
            small -= 1
            f = font("LaBelleAurore", small)
        line = Image.new("L", (wide, 110), 0)
        ImageDraw.Draw(line).text((8, 14), words, font=f, fill=255)
        line = line.rotate(lean, Image.BICUBIC, center=(0, 60))
        at = (int(x0 + rng.uniform(-3, 3)), int(196 + row * 54 - 74 + rng.uniform(-2, 2)))
        on.paste(255, (at[0], at[1], at[0] + line.width, at[1] + line.height), line)

    write(pen, 78, 1, "Persons living in the valley of Pell,")
    write(pen, 78, 2, "by our own count of October 1:")
    write(pen, 560, 3, "57", 78)
    write(pen, 78, 5, "Children by Miss Marsh's register,")
    write(pen, 78, 6, "to go up first, with the school bus:")
    write(pen, 560, 7, "22", 78)
    write(pen, 78, 9, "Lamps to burn until the last has passed.")
    write(pen, 78, 12, "Lindqvist and child, on duty.", None, 0.6)
    write(pen, 78, 13, "To follow.", None, 0.6)

    entries = [(1, "6.10", "First carts up."), (2, "7.45", "School up. 22, all well."), (3, "9.30", "Church empty. Ferry laid up."),
               (5, "11.20", "Counted at the top of the hill:"), (8, "11.52", "GATES CLOSED."), (9, "", "By order,  A. Crewe"), (12, "12.08", "Gone down to look.")]
    for row, when, words in entries:
        on = wet if row == 12 else pen
        write(on, half + 88, row, when)
        write(on, half + 256, row, words)
    write(pen, half + 330, 6, "41", 78)
    c = ImageDraw.Draw(crossed)
    top = 196 + 6 * 54
    for k in range(3):
        c.line((half + 318, top - 8 + k * 9, half + 432, top - 16 + k * 8), fill=255, width=6)
    write(crossed, half + 470, 6, "57", 84)

    full = written(base, [(rules, (120, 138, 150), 0), (printed, (44, 40, 36), 0), (pen, INK, 0.12), (crossed, INK, 0.05), (wet, INK, 0.75)])
    picture(full).save(os.path.join(OUT, "GateBook.jpg"), quality=90)
    print("[papers] GateBook.jpg", os.path.getsize(os.path.join(OUT, "GateBook.jpg")) // 1024, "KB")
    return picture(full)


# ---- the board ----

CARDS = []  # name, picture, where on the board (metres from its lower left corner), how wide, how it leans


def card(name, w, h, lines, at, wide, lean=0.0, colour=(232, 226, 208), hand="ReenieBeanie", ink=INK, ruled=True, seed=None):
    base = paper(w, h, colour, seed or 100 + len(CARDS) * 7, worn=0.12)
    mask, blue, big = (Image.new("L", (w, h), 0) for _ in range(3))
    if ruled:
        d = ImageDraw.Draw(blue)
        for y0 in range(int(h * 0.30), h - 6, 30):
            d.line((0, y0, w, y0), fill=110, width=1)
    d, b = ImageDraw.Draw(mask), ImageDraw.Draw(big)
    for (x0, y0, words, size, *who) in lines:
        who = who[0] if who else hand
        target = b if who == "PermanentMarker" else d
        f = font(who, size)
        while target.textlength(words, font=f) > w - x0 - 8 and size > 12:
            size -= 1
            f = font(who, size)
        target.text((x0, y0), words, font=f, fill=255)
    CARDS.append((name, picture(written(base, [(blue, (120, 160, 190), 0), (mask, ink, 0.0), (big, (30, 28, 30), 0.0)])), at, wide, lean))


def pin_up(name, image, at, wide, lean=0.0):
    CARDS.append((name, image.convert("RGB"), at, wide, lean))


def valley():
    """The map every child in Pell Lake has had to draw once: what was where before the water."""
    W, H = 620, 460
    base = paper(W, H, (222, 214, 186), 41, worn=0.2)
    lake, lines, words, marks = (Image.new("L", (W, H), 0) for _ in range(4))
    pts = [(80, 250), (120, 160), (240, 110), (380, 120), (500, 190), (520, 290), (430, 360), (270, 380), (140, 340)]
    smooth = []
    for i in range(len(pts)):
        p0, p1, p2, p3 = (np.array(pts[(i + k) % len(pts)], float) for k in (-1, 0, 1, 2))
        for t in np.linspace(0, 1, 12, endpoint=False):
            smooth.append(tuple(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3)))
    ImageDraw.Draw(lake).polygon(smooth, fill=70)
    ImageDraw.Draw(lines).line(smooth + smooth[:1], fill=255, width=4)
    d = ImageDraw.Draw(lines)
    d.line((520, 180, 540, 300), fill=255, width=12)
    d.line((60, 440, 150, 400, 260, 420, 600, 400), fill=255, width=5)
    for x0, y0 in ((250, 220), (290, 210), (330, 240), (270, 270), (320, 290), (360, 200)):
        d.rectangle((x0, y0, x0 + 18, y0 + 14), outline=255, width=3)
    d.line((214, 236, 214, 206), fill=255, width=3)
    d.line((206, 214, 222, 214), fill=255, width=3)
    d.rectangle((202, 236, 226, 262), outline=255, width=3)
    t = ImageDraw.Draw(words)
    for x0, y0, s, size in ((262, 312, "OLD PELL", 40), (170, 268, "chapel", 30), (546, 220, "DAM", 34), (80, 398, "us", 34), (20, 20, "THE VALLEY BEFORE THE WATER", 44)):
        t.text((x0, y0), s, font=font("ReenieBeanie", size), fill=255)
    m = ImageDraw.Draw(marks)
    m.ellipse((240, 192, 392, 306), outline=255, width=5)
    m.text((396, 300), "lights HERE!!", font=font("ReenieBeanie", 42), fill=255)
    return picture(written(base, [(lake, (70, 110, 130), 0), (lines, PENCIL, 0), (words, INK, 0), (marks, RED, 0)]))


def board(book):
    notice = Image.open(os.path.join(OUT, "Notice.png")).convert("RGBA")
    back = Image.new("RGBA", notice.size, (150, 112, 70, 255))
    back.alpha_composite(notice)
    pin_up("map", valley(), (0.42, 0.90), 0.62, 1.5)
    card("question", 420, 150, [(20, 26, "WHO CLOSED THE GATES?", 46, "PermanentMarker")], (1.29, 1.13), 0.46, -1.2, ruled=False)
    pin_up("notice", back.resize((360, 509), Image.LANCZOS), (0.98, 0.86), 0.24, -2.2)
    card("early", 330, 130, [(12, 6, "says MIDNIGHT", 48), (12, 58, "Ada + clocks: 11.52", 48)], (1.31, 0.93), 0.30, 2.0)
    card("crewe", 330, 220, [(14, 8, "MR. CREWE", 40, "PermanentMarker"), (14, 70, "polite", 46), (14, 112, "shoes: CLEAN. how??", 46), (14, 156, "wanted my full name", 46)], (1.74, 0.93), 0.28, -2.4)
    card("water", 330, 160, [(14, 6, "on tape he is just", 48), (14, 52, "WATER", 66, "PermanentMarker")], (1.76, 0.72), 0.26, 1.8, colour=(228, 214, 150))
    card("siren", 330, 110, [(14, 8, "runs when the siren goes.", 46), (14, 52, "late for what?", 46)], (1.50, 0.73), 0.24, -1.0)
    pin_up("page", book.crop((860, 0, 1720, 1180)).resize((384, 527), Image.LANCZOS), (2.18, 0.86), 0.32, 1.6)
    card("count", 360, 190, [(20, 10, "57", 60, "PermanentMarker"), (20, 76, "- 41", 60, "PermanentMarker"), (170, 40, "= 16", 84, "PermanentMarker"), (188, 140, "people!!!", 42)], (2.20, 0.58), 0.27, -2.0)
    photo = os.path.join(OUT, "Photograph.jpg")
    if os.path.exists(photo):
        shot = Image.open(photo).convert("RGB").resize((600, 432), Image.LANCZOS)
        pin_up("photograph", shot, (1.82, 0.42), 0.44, 2.6)
    card("same", 330, 110, [(14, 8, "1954. SAME TIE.", 48), (14, 54, "SAME SHOES.", 48)], (1.46, 0.45), 0.24, -2.4, colour=(228, 214, 150))
    card("nell", 330, 170, [(14, 6, "NELL", 56, "PermanentMarker"), (14, 78, "9 years old.", 46), (14, 118, "nobody told us about her", 46)], (2.42, 0.36), 0.27, 1.4, colour=(226, 196, 190))
    for i, (name, words) in enumerate((("echo", ("sounds like Odell.", "IS NOT ODELL")), ("birds", ("birds on the wires:", "WALK. don't run")), ("tenant", ("empty house, NOT empty.", "keep the light on it")), ("pack", ("dogs from the lake.", "climb on something")))):
        card(name, 330, 110, [(12, 6, words[0], 46), (12, 52, words[1], 46)], (0.24 + 0.27 * i, 0.53 - 0.02 * (i % 2)), 0.25, (-1.8, 1.2, 2.2, -1.0)[i], colour=(206, 222, 206))
    names = ("TomHadley", "RuthVance", "DrWrey", "EdithMarsh", "JonasKline", "NoraBrandt", "WaltDecker", "AgnesVoss", "PercyFarrow", "LenaHollis", "HenryStoll", "IrisPell", "DeliaCrane", "Nobody", "CalHollis", "AugustSiever")
    said = ("Tom Hadley", "Ruth Vance", "Dr. Wrey", "Edith Marsh", "Jonas Kline", "Nora Brandt", "Walt Decker", "Agnes Voss", "Percy Farrow", "Lena Hollis", "Henry Stoll", "Iris Pell", "Delia Crane", "somebody", "Cal Hollis", "August Siever")
    for i, (key, name) in enumerate(zip(names, said)):
        card(key, 210, 76, [(12, 14, name, 44)], (0.17 + 0.152 * (i % 8), 0.29 - 0.115 * (i // 8)), 0.142, float(rng.uniform(-3, 3)), ruled=False)

    # All of it on one sheet, so that the whole board is drawn at once.
    SIDE, x0, y0, tall, rows = 2048, 4, 4, 0, []
    sheet = Image.new("RGB", (SIDE, SIDE), (190, 180, 150))
    notes = []
    for name, image, at, wide, lean in sorted(CARDS, key=lambda c: -c[1].height):
        if x0 + image.width + 4 > SIDE:
            x0, y0, tall = 4, y0 + tall + 6, 0
        sheet.paste(image, (x0, y0))
        notes.append(dict(name=name, x=round(at[0], 4), y=round(at[1], 4), wide=wide, high=round(wide * image.height / image.width, 4), lean=round(lean, 2),
                          u0=(x0 + 0.5) / SIDE, v0=1 - (y0 + image.height - 0.5) / SIDE, u1=(x0 + image.width - 0.5) / SIDE, v1=1 - (y0 + 0.5) / SIDE))
        x0, tall = x0 + image.width + 6, max(tall, image.height)
    used = y0 + tall + 4
    size = -(-used // 64) * 64
    sheet = sheet.crop((0, 0, SIDE, size))
    for n in notes:
        n["v0"], n["v1"] = (1 - (1 - n[k]) * SIDE / size for k in ("v0", "v1"))
        for k in ("u0", "v0", "u1", "v1"):
            n[k] = round(n[k], 6)
    sheet.save(os.path.join(OUT, "Board.jpg"), quality=90)
    with open(os.path.join(OUT, "Board.json"), "w") as f:
        json.dump(dict(cards=sorted(notes, key=lambda n: [c[0] for c in CARDS].index(n["name"]))), f, indent=0)
    print("[papers] Board.jpg %s, %d of %d rows used, %d cards, %d KB" % (sheet.size, used, sheet.height, len(notes), os.path.getsize(os.path.join(OUT, "Board.jpg")) // 1024))


def photograph(shot):
    """Takes a picture from the game back to the summer of 1954. Beside it lies where the heads are; the water has got at all of them but his."""
    im = Image.open(shot).convert("L")
    w, h = 1240, 868
    k = max(w / im.width, h / im.height)
    heads = [((u * im.width * k - (im.width * k - w) / 2), ((1 - v) * im.height * k - (im.height * k - h) / 2)) for u, v in json.load(open(shot + ".json"))]
    im = im.resize((math.ceil(im.width * k), math.ceil(im.height * k)), Image.LANCZOS)
    im = im.crop(((im.width - w) // 2, (im.height - h) // 2, (im.width - w) // 2 + w, (im.height - h) // 2 + h)).filter(ImageFilter.GaussianBlur(1.1))
    a = np.asarray(im, np.float32) / 255
    lo, hi = np.percentile(a, (1, 99))
    a = np.clip((a - lo) / (hi - lo), 0, 1) ** 0.86
    a = a * a * (3 - 2 * a) * 0.55 + a * 0.45
    grain = np.asarray(Image.fromarray((np.random.default_rng(3).normal(0.5, 0.18, (h, w)).clip(0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.9)), np.float32) / 255 - 0.5
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    away = np.hypot((x - w / 2) / w, (y - h / 2) / h)
    a = (a + grain * 0.30) * (1.05 - 0.75 * away ** 2)
    a = 0.09 + 0.80 * np.clip(a, 0, 1)
    ragged = cloud(w, h, 26, 11) * 0.55 + cloud(w, h, 70, 12) * 0.30
    run = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(13)), np.float32) / 255
    for i, (hx, hy) in enumerate(heads):
        wide, high = 40 + 8 * (i % 3), 52 + 14 * (i % 2)
        far = np.hypot((x - hx) / wide, (y - hy - 6 - 0.10 * np.maximum(0, y - hy)) / high) + (ragged - ragged.mean()) * 1.5
        inside = np.clip((1.06 - far) / 0.20, 0, 1)
        a = a * (1 - inside) + (run * 0.45 + 0.46) * inside
        a -= 0.075 * np.exp(-((far - 1.06) / 0.07) ** 2)  # where it dried last
    tone = np.dstack([a * 1.0 + 0.035, a * 0.965 + 0.012, a * 0.86])
    scratch = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(scratch)
    for _ in range(16):
        x0, y0 = rng.uniform(0, w), rng.uniform(0, h)
        d.line((x0, y0, x0 + rng.uniform(-24, 24), y0 + rng.uniform(30, 180)), fill=int(rng.uniform(60, 150)), width=1)
    tone += (np.asarray(scratch.filter(ImageFilter.GaussianBlur(0.5)), np.float32) / 255 * 0.5)[..., None]
    crease = np.abs((x - y * 0.55) - w * 0.80)
    tone *= (1 - 0.25 * np.exp(-(crease / 2.2) ** 2) + 0.18 * np.exp(-((crease - 4) / 3) ** 2))[..., None]
    b = 44
    full = np.ones((h + 2 * b, w + 2 * b + 0, 3), np.float32) * np.array([0.86, 0.83, 0.74], np.float32) * (0.97 + 0.03 * cloud(w + 2 * b, h + 2 * b, 400, 9) + 0.03 * cloud(w + 2 * b, h + 2 * b, 6, 10))[..., None]
    full[b:b + h, b:b + w] = tone
    picture(full).save(os.path.join(OUT, "Photograph.jpg"), quality=90)
    print("[papers] Photograph.jpg", os.path.getsize(os.path.join(OUT, "Photograph.jpg")) // 1024, "KB")


def reel_label():
    """The lid of the box, in the hand of whoever ran the station in 1954."""
    w = 420
    base = paper(w, w, (196, 170, 118), 61, wet=0.8, worn=0.3)
    strip, pen, printed = (Image.new("L", (w, w), 0) for _ in range(3))
    ImageDraw.Draw(strip).rectangle((40, 92, w - 40, 300), fill=235)
    d = ImageDraw.Draw(pen)
    d.text((70, 104), "Nell", font=font("HomemadeApple-Regular", 62), fill=255)
    d.text((72, 214), "Children's Hour", font=font("HomemadeApple-Regular", 29), fill=255)
    p = ImageDraw.Draw(printed)
    p.text((66, 318), "RADIO PELL    7 IN. REEL    1954", font=font("LeagueGothic", 30), fill=255)
    for y0 in (196, 268):
        p.line((62, y0, w - 62, y0), fill=130, width=2)
    picture(written(base, [(strip, (222, 212, 180), 0), (printed, (92, 40, 30), 0), (pen, INK, 0.08)])).save(os.path.join(OUT, "ReelLabel.jpg"), quality=90)


reel_label()
if len(sys.argv) > 3:  # make_papers.py <fonts> <out> <a picture of the five of them, taken in the game>
    photograph(sys.argv[3])
board(gate_book())
