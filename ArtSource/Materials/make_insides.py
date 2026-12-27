"""What covers walls and floors inside: four wallpapers, a carpet, a linoleum, three rugs and a sheet of posters. All drawn here,
except the weave of the carpet and the linoleum, which are photographs from polyhaven.com (CC0: dirty_carpet, old_linoleum_flooring_01).

python3 make_insides.py <folder with those two> <folder with the fonts> <Assets/_Project/Art/Inside>
Fonts as in make_papers.py. They only leave their shapes in the picture.
Mirrors.jpg is not made here: it is the barber's shop and the drugstore, photographed in the game from behind their mirrors.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.ndimage import gaussian_filter

RAW, FONTS, OUT = sys.argv[1:4]
os.makedirs(OUT, exist_ok=True)
BIG = 2048  # drawn four times as large, then made smaller


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name + ".ttf"), size)


def cloud(w, h, cells, seed, wraps=True):
    grid = np.random.default_rng(seed).random((max(2, cells * h // w), cells)).astype(np.float32)
    if wraps:
        grid = np.pad(grid, ((2, 2), (2, 2)), mode="wrap")
        big = np.asarray(Image.fromarray(grid).resize((w * grid.shape[1] // cells, h * grid.shape[0] // (grid.shape[0] - 4)), Image.BICUBIC))
        x, y = 2 * w // cells, 2 * h // (grid.shape[0] - 4)
        return big[y:y + h, x:x + w]
    return np.asarray(Image.fromarray(grid).resize((w, h), Image.BICUBIC))


class Roll:
    """A picture that goes on at every edge."""

    def __init__(self, ground, size=BIG):
        self.size, self.im = size, Image.new("RGB", (size, size), ground)
        self.d = ImageDraw.Draw(self.im)

    def each(self, points):
        s = self.size
        for dx in (-s, 0, s):
            for dy in (-s, 0, s):
                moved = [(x + dx, y + dy) for x, y in points]
                xs, ys = [p[0] for p in moved], [p[1] for p in moved]
                if max(xs) > -80 and min(xs) < s + 80 and max(ys) > -80 and min(ys) < s + 80:
                    yield moved

    def shape(self, points, colour):
        for p in self.each(points):
            self.d.polygon(p, fill=colour)

    def line(self, points, colour, width):
        for p in self.each(points):
            self.d.line(p, fill=colour, width=width, joint="curve")
            for x, y in (p[0], p[-1]):
                self.d.ellipse((x - width / 2, y - width / 2, x + width / 2, y + width / 2), fill=colour)

    def disc(self, x, y, r, colour):
        self.shape([(x + r * math.cos(t / 12 * math.pi), y + r * math.sin(t / 12 * math.pi)) for t in range(24)], colour)

    def leaf(self, x, y, turn, long, wide, colour, vein=None):
        c, s = math.cos(turn), math.sin(turn)
        side = [(long * t, wide * math.sin(math.pi * t ** 0.8)) for t in np.linspace(0, 1, 14)]
        self.shape([(x + a * c - b * s, y + a * s + b * c) for a, b in side + [(a, -b) for a, b in side[::-1]]], colour)
        if vein:
            self.line([(x, y), (x + long * 0.85 * c, y + long * 0.85 * s)], vein, 5)

    def flower(self, x, y, r, turn, colours, petals=5):
        dark, light, heart = colours
        for i in range(petals):
            t = turn + 2 * math.pi * i / petals
            px, py = x + r * 0.58 * math.cos(t), y + r * 0.58 * math.sin(t)
            c, s = math.cos(t), math.sin(t)
            for k, colour in ((1.0, dark), (0.78, light)):
                self.shape([(px + k * r * (0.52 * math.cos(a) * c - 0.44 * math.sin(a) * s), py + k * r * (0.52 * math.cos(a) * s + 0.44 * math.sin(a) * c)) for a in np.linspace(0, 2 * math.pi, 22)], colour)
            self.line([(x, y), (px, py)], dark, 6)
        self.disc(x, y, r * 0.24, heart)

    def done(self, name, size=512, seed=1, soft=1.4, fade=0.12):
        """Printed on paper: the ink is a little uneven, and forty years of light have been at it."""
        im = np.asarray(self.im.filter(ImageFilter.GaussianBlur(soft)).resize((size, size), Image.LANCZOS), np.float32) / 255
        fibre = np.random.default_rng(seed).normal(0, 1, (size, size)).astype(np.float32)
        fibre = (fibre + np.roll(fibre, 1, 0) + np.roll(fibre, 2, 0)) / 3
        im *= (1 + 0.022 * fibre + fade * (cloud(size, size, 8, seed + 5) - 0.5) * 0.5)[..., None]
        im = im * 0.94 + im.mean(axis=2, keepdims=True) * 0.06
        seam = np.ones(size, np.float32)
        seam[:2], seam[-1:] = 0.90, 0.95  # where one roll meets the next
        im *= seam[None, :, None]
        Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name + ".jpg"), quality=90)


def sprigs():
    """A living room: rust and mustard flowers on cream, the second row moved by half."""
    r = Roll((226, 214, 186))
    for y in range(0, BIG, 32):
        r.line([(0, y), (BIG, y)], (220, 207, 177), 6)
    stem, leaf, dark = (116, 122, 84), (142, 146, 102), (94, 102, 70)
    for x, y, flip, warm in ((512, 520, 1, 0), (1536, 1544, -1, 0), (1536, 520, -1, 1), (512, 1544, 1, 1)):
        curve = [(x + flip * 150 * math.sin(t * 2.4) - flip * 40, y + 330 - 660 * t) for t in np.linspace(0, 1, 24)]
        r.line(curve, stem, 15)
        for i, (t, side) in enumerate(((3, 1), (6, -1), (10, 1), (14, -1), (17, 1), (20, -1))):
            px, py = curve[t]
            r.leaf(px, py, -math.pi / 2 + side * (0.85 + 0.1 * (i % 3)), 178 - 9 * i, 40, leaf if i % 2 else dark, stem)
        rust, gold = ((150, 74, 48), (188, 104, 68), (222, 176, 82)), ((176, 128, 52), (210, 166, 86), (132, 74, 46))
        big, small = (rust, gold) if warm == 0 else (gold, rust)
        r.flower(curve[-1][0], curve[-1][1], 132, 0.4 * flip, big)
        r.flower(curve[8][0] - flip * 150, curve[8][1] - 36, 84, 1.1, small)
        r.line([curve[8], (curve[8][0] - flip * 110, curve[8][1] - 30)], stem, 10)
        r.flower(curve[2][0] + flip * 128, curve[2][1] + 40, 58, 0.2, small)
        r.line([curve[2], (curve[2][0] + flip * 90, curve[2][1] + 32)], stem, 9)
        for k in range(3):
            r.disc(x + flip * (-250 + 46 * k), y - 250 + 60 * k, 13, (188, 104, 68))
    r.done("Paper1", seed=11)


def stripes():
    """A bedroom: stripes, and a thin garland on every second one."""
    r = Roll((214, 212, 198))
    for i in range(4):
        x = i * 512
        r.shape([(x + 8, -10), (x + 236, -10), (x + 236, BIG + 10), (x + 8, BIG + 10)], (170, 182, 182))
        for off, w in ((254, 8), (490, 8), (24, 5), (220, 5)):
            r.line([(x + off, -20), (x + off, BIG + 20)], (190, 164, 104) if w == 8 else (196, 204, 202), w)
    for i in range(4):
        x0 = i * 512 + 372
        vine = [(x0 + 34 * math.sin(2 * math.pi * y / 512 + i * math.pi), y) for y in range(-64, BIG + 65, 32)]
        r.d.line(vine, fill=(128, 136, 104), width=8, joint="curve")
        for k in range(8):
            y = 256 * k + 128 * (i % 2)
            x = x0 + 34 * math.sin(2 * math.pi * y / 512 + i * math.pi)
            for side in (-1, 1):
                r.leaf(x, y + 60, side * 0.7 - math.pi / 2, 62, 15, (134, 144, 108))
            if k % 2 == 0:
                r.flower(x, y, 40, k, ((150, 88, 84), (196, 138, 126), (216, 186, 120)))
    r.done("Paper2", seed=12)


def circles():
    """The seventies are still on the wall."""
    r = Roll((206, 180, 132))
    brown, orange, gold, cream = (104, 66, 42), (186, 98, 44), (204, 148, 62), (224, 206, 166)

    def pill(x, y, w, h, c):
        n = min(w, h) * 0.98
        pts = []
        for cx, cy, a in ((x + w - n, y + h - n, 0), (x - w + n, y + h - n, 1), (x - w + n, y - h + n, 2), (x + w - n, y - h + n, 3)):
            pts += [(cx + n * math.cos((a + t / 10) * math.pi / 2), cy + n * math.sin((a + t / 10) * math.pi / 2)) for t in range(11)]
        r.shape(pts, c)
    for i in range(2):
        for j in range(2):
            for half in (0, 1):
                x, y = 1024 * i + 512 * half + 256, 1024 * j + 512 * half + 256
                pair = (brown, orange) if (i + j + half) % 2 else (orange, brown)
                for k, c in enumerate((pair[0], cream, gold, pair[1], cream, pair[0])):
                    pill(x, y, 246 - 38 * k, 492 / 2 + 160 - 52 * k if k < 5 else 120, c)
    r.done("Paper3", seed=13)


def damask():
    """One colour on itself. The wall says which."""
    ground, print_ = (196, 196, 196), (228, 228, 228)
    r = Roll(ground)
    for x, y in ((512, 512), (1536, 1536), (1536, 512), (512, 1536)):
        for flip in (-1, 1):
            frame = [(x + flip * (430 * math.sin(math.pi * t) ** 1.4), y - 560 + 1120 * t) for t in np.linspace(0, 1, 40)]
            r.line(frame, print_, 20)
            r.line([(px - flip * 46 * math.sin(math.pi * k / 39), py) for k, (px, py) in enumerate(frame)], print_, 7)
            for t, long, turn in ((8, 150, 0.9), (13, 175, 0.5), (19, 190, 0.1), (26, 170, -0.5), (31, 140, -0.9)):
                px, py = frame[t]
                r.leaf(px, py, (0 if flip < 0 else math.pi) + flip * turn, long, 34, print_, ground)
            for k in range(4):
                r.leaf(x, y + 210 - 92 * k, -math.pi / 2 + flip * (1.15 - 0.16 * k), 250 - 42 * k, 40, print_, ground)
        r.leaf(x, y + 60, -math.pi / 2, 330, 60, print_, ground)
        r.flower(x, y - 60, 120, math.pi / 10, (ground, print_, ground), 8)
        r.leaf(x, y + 210, math.pi / 2, 190, 46, print_, ground)
    r.done("Paper4", seed=14, fade=0.05)


def floors():
    for name, file, size, grey, keep in (("Carpet", "dirty_carpet", 512, True, 0.45), ("Lino", "old_linoleum_flooring_01", 1024, False, 0.7)):
        im = np.asarray(Image.open(os.path.join(RAW, file + "_diff.jpg")).convert("RGB").resize((size, size), Image.LANCZOS), np.float32) / 255
        wide = gaussian_filter(im, (46, 46, 0), mode="wrap")
        im = im - (wide - wide.mean(axis=(0, 1))) * (1 - keep)  # the big stains would show how often it repeats
        if grey:
            im = im.mean(axis=2, keepdims=True).repeat(3, axis=2)
            im = (im / im.mean() * 0.45 + 0.55) * 0.74
        Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, name + ".jpg"), quality=90)
        Image.open(os.path.join(RAW, file + "_nor.jpg")).convert("RGB").resize((size, size), Image.LANCZOS).save(os.path.join(OUT, name + "_Normal.jpg"), quality=90)


# ---- rugs ----

def rug(name, ground, field, second, line, light, seed):
    """Knotted by hand somewhere far away. Drawn as a quarter and mirrored, and then worn down the middle."""
    W, H = 1024, 1536
    im = Image.new("RGB", (W // 2, H // 2), ground)
    d = ImageDraw.Draw(im)
    for inset, colour in ((14, line), (22, second), (92, line), (100, field), (118, light), (124, field), (150, line), (156, ground)):
        d.rectangle((inset, inset, W, H), fill=colour)

    def diamond(x, y, r, *colours):
        for k, c in enumerate(colours):
            q = r * (1 - k / len(colours))
            steps = max(2, int(q // 9))
            pts = []
            for sx, sy in ((1, -1), (1, 1), (-1, 1), (-1, -1)):
                for s in range(steps):
                    a, b = s * q / steps, (s + 1) * q / steps
                    if (sx, sy) in ((1, -1), (-1, 1)):
                        pts += [(x + sx * a, y + sy * (q - a)), (x + sx * b, y + sy * (q - a))]
                    else:
                        pts += [(x + sx * (q - a), y + sy * a), (x + sx * (q - a), y + sy * b)]
            d.polygon(pts, fill=c)
    for i in range(16):  # the border: a flower, a leaf, a flower
        for at in ((57, 57 + 64 * i), (57 + 64 * i, 57)):
            diamond(*at, 25 if i % 2 == 0 else 15, *((line, light, field, light) if i % 2 == 0 else (line, ground)))
    for i in range(24):
        for at in ((121, 121 + 30 * i), (121 + 30 * i, 121)):
            diamond(*at, 8, light if i % 2 else second)
    for j in range(13):  # small ones all over the field
        for i in range(9):
            x, y = 190 + 46 * i + (23 if j % 2 else 0), 186 + 46 * j
            diamond(x, y, 13, second if (i + j) % 3 else light, field)
    diamond(W // 2, H // 2, 330, line, field, field, field, second, light, second, line, ground, light)
    diamond(W // 2, H // 2 - 330, 90, line, light, second, field)
    diamond(156, 156, 170, line, second, light, second, field)
    whole = Image.new("RGB", (W, H))
    whole.paste(im, (0, 0))
    whole.paste(im.transpose(Image.FLIP_LEFT_RIGHT), (W // 2, 0))
    whole.paste(whole.crop((0, 0, W, H // 2)).transpose(Image.FLIP_TOP_BOTTOM), (0, H // 2))
    for a in range(0, H, 6):  # fringes
        ImageDraw.Draw(whole).line([(a * W / H * 1.5 % W, 0), (a * W / H * 1.5 % W, 12)], fill=(214, 200, 168), width=4)
        ImageDraw.Draw(whole).line([(a * W / H * 1.5 % W, H - 13), (a * W / H * 1.5 % W, H)], fill=(214, 200, 168), width=4)
    worn(name, whole, seed, 0.30)


def shag(name, colours, seed):
    """Long wool, round corners, brown and orange."""
    W, H = 1024, 1536
    im = Image.new("RGB", (W, H), colours[0])
    d = ImageDraw.Draw(im)
    for k in range(1, 9):
        inset = 58 * k
        d.rounded_rectangle((inset, inset, W - inset, H - inset), max(20, 210 - 20 * k), fill=colours[k % len(colours)])
    worn(name, im, seed, 0.12, rough=0.34)


def worn(name, im, seed, thin, rough=0.16):
    W, H = im.size
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255
    rng = np.random.default_rng(seed)
    knots = rng.normal(0, 1, (H // 2, W // 2)).repeat(2, 0).repeat(2, 1).astype(np.float32)
    rows = 0.5 + 0.5 * np.sin(np.arange(H) * math.pi / 3)[:, None]
    path = np.clip(cloud(W, H, 5, seed + 1, False) * 1.6 - 0.5, 0, 1) * thin
    a = a * (1 - path[..., None]) + (a.mean(axis=2, keepdims=True) * 0.55 + np.array([0.40, 0.36, 0.29]) * 0.6) * path[..., None]
    a *= (0.92 + 0.10 * rows + rough * 0.5 * knots * 0.35 + 0.16 * (cloud(W, H, 9, seed + 2, False) - 0.5))[..., None]
    small = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((W // 2, H // 2), Image.LANCZOS)
    small.save(os.path.join(OUT, name + ".jpg"), quality=90)


# ---- posters ----

def posters():
    """Eight sheets of paper on one picture, four by two: what hangs in a record shop, in an arcade, in a boy's room, in an office."""
    w, h = 512, 768
    sheet = Image.new("RGB", (4 * w, 2 * h))

    def sky(top, bottom, middle=None):
        t = np.linspace(0, 1, h)[:, None, None]
        top, bottom = np.array(top, np.float32), np.array(bottom, np.float32)
        if middle is None:
            a = top * (1 - t) + bottom * t
        else:
            middle = np.array(middle, np.float32)
            a = np.where(t < 0.5, top * (1 - 2 * t) + middle * 2 * t, middle * (2 - 2 * t) + bottom * (2 * t - 1))
        return Image.fromarray(np.broadcast_to(a, (h, w, 3)).astype(np.uint8).copy())

    def write(im, words, name, size, x, y, colour, wide=None, shadow=None):
        f = font(name, size)
        if wide:
            while f.getlength(words) > wide and size > 8:
                size -= 1
                f = font(name, size)
        d = ImageDraw.Draw(im)
        if shadow:
            d.text((x + size * 0.06, y + size * 0.06), words, font=f, fill=shadow, anchor="mm")
        d.text((x, y), words, font=f, fill=colour, anchor="mm")

    def pines(d, base, seed, colour, low=30, high=120, step=22):
        rng = np.random.default_rng(seed)
        x = -20
        while x < w + 20:
            tall = rng.uniform(low, high)
            for k in range(5):
                y = base - tall * (1 - k / 5.5)
                half = tall * 0.055 * (k + 1.2)
                d.polygon([(x, y - tall * 0.12), (x - half, y + tall * 0.17), (x + half, y + tall * 0.17)], fill=colour)
            d.rectangle((x - 2, base - tall * 0.2, x + 2, base + 4), fill=colour)
            x += rng.uniform(step * 0.5, step * 1.4)

    def band():
        im = sky((24, 14, 52), (240, 120, 70), (150, 40, 100))
        d = ImageDraw.Draw(im)
        for k in range(9):
            y0 = 300 + k * 24
            half = math.sqrt(max(0, 170 ** 2 - (y0 - 330) ** 2))
            d.rectangle((256 - half, y0 - 10 + k, 256 + half, y0 + 9 - k * 0.6), fill=(250, 214 - 12 * k, 110))
        d.pieslice((86, 160, 426, 500), 180, 360, fill=(250, 220, 120))
        d.rectangle((0, 520, w, h), fill=(18, 12, 38))
        for k in range(12):
            y = 520 + (k ** 1.7) * 4
            d.line([(0, y), (w, y)], fill=(240, 90, 150), width=2)
        for k in range(-14, 15):
            d.line([(256 + k * 16, 520), (256 + k * 130, h)], fill=(240, 90, 150), width=2)
        pines(d, 522, 3, (18, 12, 38), 20, 84)
        write(im, "GLASS HARBOR", "LeagueGothic", 124, 256, 104, (255, 236, 200), 470, (240, 70, 130))
        write(im, "THE NIGHT SHIFT TOUR", "LeagueGothic", 44, 256, 690, (255, 236, 200), 440)
        write(im, "HARBOR HALL  .  AUGUST 1987", "LeagueGothic", 32, 256, 732, (250, 190, 140), 440)
        return im

    def film():
        im = sky((10, 22, 30), (54, 92, 92), (22, 50, 58))
        d = ImageDraw.Draw(im)
        d.ellipse((306, 90, 396, 180), fill=(226, 226, 196))
        pines(d, 392, 8, (10, 24, 28), 40, 130)
        d.rectangle((0, 390, w, h), fill=(14, 34, 40))
        for k in range(60):
            y = 396 + k * 6
            half = 14 + k * 1.3 + 9 * math.sin(k * 2.1)
            d.line([(351 - half, y), (351 + half, y)], fill=(150 - k, 160 - k, 140 - k), width=2)
        d.polygon([(120, 448), (330, 448), (300, 486), (146, 486)], fill=(6, 14, 18))  # a small boat with nobody in it
        d.line([(210, 448), (210, 372)], fill=(6, 14, 18), width=5)
        d.ellipse((202, 356, 218, 374), fill=(250, 196, 90))
        write(im, "THE LAST FERRY", "OldStandardTT-Bold", 62, 256, 580, (232, 224, 196), 456)
        write(im, "NOBODY BOUGHT A TICKET BACK", "LeagueGothic", 34, 256, 636, (190, 60, 44), 430)
        write(im, "STARTS FRIDAY", "LeagueGothic", 48, 256, 712, (232, 224, 196), 300)
        return im

    def arcade():
        im = Image.new("RGB", (w, h), (8, 10, 30))
        d = ImageDraw.Draw(im)
        rng = np.random.default_rng(6)
        for _ in range(130):
            x, y = rng.integers(0, w), rng.integers(0, 560)
            d.rectangle((x, y, x + 2, y + 2), fill=(200, 210, 255))
        cell = 13
        jelly = "001111100/011111110/111111111/101111101/010101010/100101001/010010010"
        fish = "100011110/110111111/111111011/111111111/110111111/100011110/000001100"
        crab = "110000011/100111001/111111111/001010100/011111110/101000101/100000001"
        for row, (what, colour) in enumerate(((jelly, (90, 240, 160)), (fish, (250, 120, 90)), (crab, (250, 210, 80)))):
            for k in range(3):
                for j, bits in enumerate(what.split("/")):
                    for i, b in enumerate(bits):
                        if b == "1":
                            x, y = 48 + k * 148 + i * cell, 232 + row * 112 + j * cell
                            d.rectangle((x, y, x + cell - 2, y + cell - 2), fill=colour)
        d.rounded_rectangle((196, 606, 316, 650), 22, fill=(120, 200, 255))
        d.rectangle((244, 580, 274, 610), fill=(120, 200, 255))
        d.rectangle((250, 562, 256, 582), fill=(255, 255, 255))
        for x in (222, 252, 282):
            d.ellipse((x - 8, 620, x + 8, 636), fill=(8, 10, 30))
        write(im, "DEEP SIX", "LeagueGothic", 176, 256, 122, (255, 226, 90), 470, (220, 50, 80))
        write(im, "ONE QUARTER . THREE LIVES", "LeagueGothic", 46, 256, 712, (120, 200, 255), 440)
        return im

    def visit():
        im = sky((238, 196, 128), (248, 226, 178))
        d = ImageDraw.Draw(im)
        d.ellipse((186, 128, 326, 268), fill=(232, 112, 62))
        for k, c in enumerate(((150, 160, 130), (106, 128, 108), (62, 90, 82))):
            pts = [(x, 330 + 40 * k + 34 * math.sin(x * 0.011 * (1 + 0.4 * k) + 2 * k)) for x in range(0, w + 9, 8)]
            d.polygon(pts + [(w, h), (0, h)], fill=c)
        pines(d, 482, 21, (38, 60, 56), 46, 132)
        d.rectangle((0, 478, w, 640), fill=(70, 122, 134))
        for k in range(26):
            y, x = 488 + k * 6, 256 + 40 * math.sin(k * 1.7)
            d.line([(x - 60 + k, y), (x + 60 - k, y)], fill=(236, 176, 112), width=3)
        d.rectangle((0, 634, w, h), fill=(248, 236, 204))
        write(im, "VISIT PELL LAKE", "LeagueGothic", 92, 256, 688, (150, 60, 38), 460)
        write(im, "BOATS . CAMPING . QUIET", "LeagueGothic", 34, 256, 740, (62, 90, 82), 420)
        return im

    def radio():
        im = Image.new("RGB", (w, h), (196, 58, 40))
        d = ImageDraw.Draw(im)
        for k in range(24):
            a = 2 * math.pi * k / 24
            d.polygon([(256, 330), (256 + 900 * math.cos(a), 330 + 900 * math.sin(a)), (256 + 900 * math.cos(a + 0.13), 330 + 900 * math.sin(a + 0.13))], fill=(214, 84, 54))
        d.polygon([(256, 170), (166, 560), (196, 560), (256, 290), (316, 560), (346, 560)], fill=(36, 28, 30))
        for y in (330, 400, 480):
            half = (y - 170) * 0.21
            d.line([(256 - half, y), (256 + half, y)], fill=(36, 28, 30), width=9)
        for r in (60, 100, 140):
            for side in (0, 180):
                d.arc((256 - r, 170 - r, 256 + r, 170 + r), side - 38, side + 38, fill=(248, 230, 190), width=12)
        d.ellipse((240, 154, 272, 186), fill=(248, 230, 190))
        write(im, "RADIO PELL", "LeagueGothic", 128, 256, 640, (248, 230, 190), 470)
        write(im, "1540 AM . WE ARE UP ALL NIGHT", "LeagueGothic", 38, 256, 722, (248, 230, 190), 450)
        return im

    def fair():
        im = sky((28, 40, 78), (236, 150, 74), (120, 70, 92))
        d = ImageDraw.Draw(im)
        c, r = (256, 380), 168
        for k in range(12):
            a = 2 * math.pi * k / 12
            x, y = c[0] + r * math.cos(a), c[1] + r * math.sin(a)
            d.line([c, (x, y)], fill=(250, 226, 170), width=4)
            d.rounded_rectangle((x - 17, y - 8, x + 17, y + 20), 7, fill=((226, 80, 60), (250, 200, 90), (90, 170, 170))[k % 3])
        for q in (r, r - 14, 60):
            d.ellipse((c[0] - q, c[1] - q, c[0] + q, c[1] + q), outline=(250, 226, 170), width=5)
        d.polygon([(256, 380), (186, 640), (206, 640), (256, 420), (306, 640), (326, 640)], fill=(250, 226, 170))
        d.rectangle((0, 622, w, h), fill=(60, 30, 36))
        write(im, "HARVEST FAIR", "LeagueGothic", 122, 256, 112, (250, 226, 170), 470, (180, 50, 50))
        write(im, "PELL LAKE . SEPTEMBER 12 TO 20", "LeagueGothic", 38, 256, 668, (250, 226, 170), 450)
        write(im, "RIDES  CORN  MUSIC", "LeagueGothic", 42, 256, 722, (250, 200, 90), 420)
        return im

    def safety():
        im = Image.new("RGB", (w, h), (232, 228, 210))
        d = ImageDraw.Draw(im)
        d.rectangle((0, 0, w, 150), fill=(34, 84, 104))
        d.rectangle((0, h - 92, w, h), fill=(34, 84, 104))
        write(im, "KNOW YOUR SIREN", "LeagueGothic", 98, 256, 80, (232, 228, 210), 460)
        for k, (n, words) in enumerate((("1", "WATER IS BEING LET OUT"), ("2", "LEAVE THE SHORE"), ("3", "GO HOME AND CLOSE THE DOOR"))):
            y = 246 + k * 146
            d.ellipse((38, y - 50, 138, y + 50), fill=(196, 92, 46))
            write(im, n, "LeagueGothic", 88, 88, y, (232, 228, 210))
            f = font("LeagueGothic", 40)
            row, rows = "", []
            for word in words.split():
                if f.getlength(row + " " + word) > 316:
                    rows.append(row)
                    row = word
                else:
                    row = (row + " " + word).strip()
            rows.append(row)
            for i, line in enumerate(rows):
                d.text((160, y + (i - (len(rows) - 1) / 2) * 42), line, font=f, fill=(40, 44, 50), anchor="lm")
        write(im, "TRI-VALLEY WATER AUTHORITY", "LeagueGothic", 40, 256, h - 46, (232, 228, 210), 450)
        return im

    def ball():
        im = Image.new("RGB", (w, h), (28, 60, 48))
        d = ImageDraw.Draw(im)
        d.rectangle((22, 22, w - 22, h - 22), outline=(236, 222, 184), width=6)
        d.ellipse((106, 180, 406, 480), fill=(240, 232, 212))
        for side in (-1, 1):
            arc = [(256 + side * (176 - 96 * math.cos(t)), 330 + 150 * math.sin(t)) for t in np.linspace(-1.05, 1.05, 22)]
            d.line(arc, fill=(180, 46, 40), width=6, joint="curve")
            for (x, y), (x2, y2) in list(zip(arc, arc[1:]))[1:-1:2]:
                d.line([(x - 13, y - side * 5), (x + 13, y + side * 5)], fill=(180, 46, 40), width=4)
        write(im, "PELL LAKE PIKES", "LeagueGothic", 96, 256, 112, (236, 222, 184), 430)
        write(im, "COUNTY CHAMPIONS", "LeagueGothic", 66, 256, 576, (236, 222, 184), 420)
        write(im, "1985  AND  ALMOST  1986", "LeagueGothic", 44, 256, 650, (214, 160, 70), 400)
        return im
    for i, make in enumerate((band, film, arcade, visit, radio, fair, safety, ball)):
        im = np.asarray(make().filter(ImageFilter.GaussianBlur(0.7)), np.float32) / 255
        fold = np.ones((h, w), np.float32)
        for y in (h // 3, 2 * h // 3):
            fold[y - 1:y + 1] *= 0.86
            fold[y + 1:y + 3] *= 1.07
        fold[:, w // 2 - 1:w // 2 + 1] *= 0.88
        im *= (fold * (0.95 + 0.10 * (cloud(w, h, 5, 70 + i, False) - 0.3)))[..., None]
        im = im * 0.93 + 0.035
        sheet.paste(Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)), (i % 4 * w, i // 4 * h))
    sheet.resize((1024, 768), Image.LANCZOS).save(os.path.join(OUT, "Posters.jpg"), quality=91)


sprigs(), stripes(), circles(), damask(), floors(), posters()
rug("RugRed", (92, 30, 28), (30, 38, 62), (150, 62, 40), (24, 18, 22), (206, 178, 128), 31)
rug("RugBlue", (38, 52, 74), (112, 42, 34), (120, 118, 96), (20, 24, 32), (196, 172, 124), 32)
shag("RugBrown", ((92, 58, 38), (178, 96, 44), (206, 154, 78), (216, 198, 160)), 33)
