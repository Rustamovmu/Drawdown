"""Building kit for Pell Lake: boards, shingles, bricks and pipes instead of plain boxes.

Everything is in metres, Z up, with the front of a building facing -Y.
"""
import functools
import math
import random
from contextlib import contextmanager

import bpy
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree


def rgb(h):
    h = h.lstrip("#")
    srgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb)


BONE, BLUE, MUSTARD, SAGE = rgb("CFC4AC"), rgb("6E8590"), rgb("B98A35"), rgb("7F8A6B")
OXIDE, TAR, RUST = rgb("7A3B2A"), rgb("3A3634"), rgb("9A5630")
WET, DRY, STONE, MUD = rgb("5A4636"), rgb("8C7558"), rgb("77736A"), rgb("4A3D32")
RED, ENAMEL, STEEL, BLACK = rgb("B5402E"), rgb("E4DECF"), rgb("5E6262"), rgb("1E1C1B")
BRICK, CURTAIN = rgb("85503C"), rgb("A8743C")
SILT, WEED, LAKEBED = rgb("6E6A58"), rgb("3E4A34"), rgb("40362B")
PAINTED, GLOW, GLASS, OLDGLOW, NEONRED, NEONBLUE = 0, 1, 2, 3, 4, 5

# What a piece is made of: the layer it takes from the scanned surfaces (see ArtSource/Materials/make_surfaces.py).
WOOD, BARE, SHINGLE, BRICKS, ROCK, CONCRETE, ENAMELLED, RUSTED, CLOTH, SOIL, PLAIN = 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 15
TILES, TIN, STUCCO, REDBRICK, BLOCKWORK = 10, 11, 12, 13, 14
# What covers walls and floors inside has materials of its own (see ArtSource/Materials/make_insides.py), and each picture is this wide in metres.
COVERS = {16: ("Paper1", 1.06), 17: ("Paper2", 1.06), 18: ("Paper3", 0.90), 19: ("Paper4", 1.06), 20: ("Carpet", 1.0), 21: ("Lino", 1.9),
          22: ("Posters", 1.0), 23: ("RugRed", 1.0), 24: ("RugBlue", 1.0), 25: ("RugBrown", 1.0), 26: ("LampShade", 1.0), 27: ("Mirrors", 1.0)}
FLOWERS, STRIPES, CIRCLES, DAMASK, CARPET, CHECKED, POSTERS, RUG_RED, RUG_BLUE, RUG_BROWN, SHADE, MIRRORS = range(16, 28)
ACROSS = {SHINGLE: 0.55, BRICKS: 0.6, ROCK: 0.9, CONCRETE: 1.8, ENAMELLED: 1.1, RUSTED: 0.9, CLOTH: 0.45, SOIL: 1.4,
          TILES: 1.7, TIN: 2.0, STUCCO: 2.4, REDBRICK: 2.6, BLOCKWORK: 2.0}  # metres per picture
# Where single planks lie in the two photos of wood, from the top, so every board gets a real board.
PLANKS = {WOOD: [(224, 571), (571, 916), (916, 1253), (1253, 1587), (1587, 1924)],
          BARE: [(80, 220), (220, 368), (368, 517), (517, 656), (656, 808), (808, 947), (947, 1104), (1104, 1250), (1250, 1404),
                 (1404, 1534), (1534, 1685), (1685, 1835), (1835, 1990)]}
USUALLY = {BONE: WOOD, BLUE: WOOD, MUSTARD: WOOD, SAGE: WOOD, OXIDE: WOOD, TAR: PLAIN, RUST: RUSTED, WET: BARE, DRY: BARE, STONE: ROCK,
           MUD: SOIL, RED: ENAMELLED, ENAMEL: ENAMELLED, STEEL: ENAMELLED, BLACK: PLAIN, BRICK: BRICKS, CURTAIN: CLOTH, SILT: SOIL,
           WEED: SOIL, LAKEBED: SOIL}


@functools.lru_cache(None)
def usually(colour):
    """What something of this colour is made of, when nobody said."""
    def look(c):
        whole = sum(c) + 1e-6
        return (3 * c[0] / whole, 3 * c[1] / whole, 3 * c[2] / whole, 0.35 * math.log(whole))
    here = look(colour)
    return USUALLY[min(USUALLY, key=lambda c: sum((a - b) ** 2 for a, b in zip(look(c), here)))]


def out_of(kind):
    """Everything the function builds is made of `kind`, unless the caller has already said otherwise."""
    def wrap(build):
        @functools.wraps(build)
        def built(m, *args, **options):
            with m.made_of(kind if m.kind is None else m.kind):
                return build(m, *args, **options)
        return built
    return wrap


def crosses_itself(corners):
    """True if the outline of a flat shape runs over itself, like a bow tie. Unity throws those away."""
    count = len(corners)
    normal = Vector((0, 0, 0))
    for i in range(count):
        normal += (corners[i] - corners[0]).cross(corners[(i + 1) % count] - corners[0])
    if count < 4 or normal.length < 1e-9:
        return False
    normal.normalize()

    def side(a, b, p):
        k = (b - a).cross(p - a).dot(normal)
        return 0 if abs(k) < 1e-6 else math.copysign(1, k)

    edges = [(corners[i], corners[(i + 1) % count]) for i in range(count)]
    return any(side(a, b, c) * side(a, b, d) < 0 and side(c, d, a) * side(c, d, b) < 0
               for i, (a, b) in enumerate(edges) for c, d in edges[i + 2:])


class Frame:
    """A wall: `a` runs along it, `z` goes up, `d` comes out of it."""

    def __init__(self, origin, along):
        self.o, self.u = Vector(origin), Vector(along).normalized()
        self.n = Vector((self.u.y, -self.u.x, 0))

    def pt(self, a, z, d):
        return self.o + self.u * a + Vector((0, 0, z)) + self.n * d


class Model:
    def __init__(self, name, seed):
        self.name, self.rng = name, random.Random(seed)
        self.v, self.f, self.c, self.m, self.s, self.k, self.w = [], [], [], [], [], [], []
        self.kind = None
        self.uv = {}  # where a face lies on its picture, when somebody has said so
        self.whole = None  # set to a direction, and the picture runs on from piece to piece along it
        self.M = Matrix.Identity(4)

    @contextmanager
    def made_of(self, kind):
        before, self.kind = self.kind, kind
        try:
            yield
        finally:
            self.kind = before

    # ---- raw shapes ----
    def jit(self, colour, amount=0.09):
        k = 1 + self.rng.uniform(-amount, amount)
        w = self.rng.uniform(-amount, amount) * 0.35
        return (colour[0] * (k + w), colour[1] * k, colour[2] * (k - w))

    def poly(self, points, colour, mat=PAINTED, smooth=False):
        i = len(self.v)
        self.v += [self.M @ Vector(p) for p in points]
        self.f.append(tuple(range(i, i + len(points))))
        self.c.append(colour)
        self.m.append(mat)
        self.s.append(smooth)
        self.k.append(usually(tuple(colour[:3])) if self.kind is None else self.kind)
        self.w.append(self.whole)

    def hexa(self, p, colour, mat=PAINTED):
        """Eight corners: the lower four anticlockwise seen from above, then the upper four."""
        for ids in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.poly([p[i] for i in ids], colour, mat)

    def box(self, centre, size, colour, rot=(0, 0, 0), mat=PAINTED, taper=1.0):
        R = Matrix.Rotation(rot[2], 3, "Z") @ Matrix.Rotation(rot[1], 3, "Y") @ Matrix.Rotation(rot[0], 3, "X")
        c, (x, y, z) = Vector(centre), (s / 2 for s in size)
        ring = ((-x, -y), (x, -y), (x, y), (-x, y))
        self.hexa([c + R @ Vector((a, b, -z)) for a, b in ring]
                  + [c + R @ Vector((a * taper, b * taper, z)) for a, b in ring], colour, mat)

    def fbox(self, F, a0, a1, z0, z1, d0, d1, colour, mat=PAINTED, d1_top=None, a_top=None):
        t0, t1 = a_top or (a0, a1)
        dt = d1 if d1_top is None else d1_top
        self.hexa([F.pt(a0, z0, d1), F.pt(a1, z0, d1), F.pt(a1, z0, d0), F.pt(a0, z0, d0),
                   F.pt(t0, z1, dt), F.pt(t1, z1, dt), F.pt(t1, z1, d0), F.pt(t0, z1, d0)], colour, mat)

    def tube(self, points, radius, colour, sides=8, caps=True, mat=PAINTED, inside=False):
        """A round bar or pipe. `inside` faces the surface inwards, for the inner face of a bowl."""
        pts = [Vector(p) for p in points]
        radii = radius if isinstance(radius, (list, tuple)) else [radius] * len(pts)
        rings, side = [], None
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            if side:  # carry the last ring's direction along, so the bar never twists between rings
                side = side - d * side.dot(d)
            if not side or side.length < 1e-3:
                side = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.95 else Vector((0, 1, 0)))
            side = side.normalized()
            up = side.cross(d)
            rings.append([p + (side * math.cos(t) + up * math.sin(t)) * radii[i]
                          for t in (2 * math.pi * k / sides for k in range(sides))])
        for r0, r1 in zip(rings, rings[1:]):
            for k in range(sides):
                j = (k + 1) % sides
                quad = [r0[j], r0[k], r1[k], r1[j]]
                self.poly(quad[::-1] if inside else quad, colour, mat, smooth=sides > 6)
        if caps:
            self.poly(rings[0], colour, mat)
            self.poly(rings[-1][::-1], colour, mat)

    # ---- walls ----
    @out_of(WOOD)
    def clapboard(self, F, length, height, colour, holes=(), gable=0.0, row=0.15, profile=None):
        z, rng = 0.0, self.rng
        while z < height + gable - 0.03:
            top = min(z + row, height + gable)

            def inset(h):
                if profile:
                    return profile(h)
                return 0 if h <= height or not gable else length / 2 * (h - height) / gable
            spans = [(inset(z), length - inset(z))]
            mid = (z + top) / 2
            for a0, a1, z0, z1 in holes:
                if z0 < mid < z1:
                    spans = [s for lo, hi in spans for s in ((lo, min(hi, a0)), (max(lo, a1), hi)) if s[1] - s[0] > 0.03]
            for lo, hi in spans:
                cuts = [lo, hi]
                if hi - lo > 2.6:
                    cuts.insert(1, lo + (hi - lo) * rng.uniform(0.3, 0.7))
                for b0, b1 in zip(cuts, cuts[1:]):
                    slip = rng.uniform(0.008, 0.028) if rng.random() < 0.05 else 0
                    faded = tuple(0.55 * c + 0.45 * g for c, g in zip(colour, STONE))
                    shade = self.jit(faded if rng.random() < 0.05 else colour, 0.07)
                    t0 = max(b0, inset(top)) if b0 == inset(z) else b0
                    t1 = min(b1, length - inset(top)) if b1 == length - inset(z) else b1 - 0.004
                    if t1 - t0 < 0.02:
                        t0 = t1 = (t0 + t1) / 2
                    self.fbox(F, b0, b1 - 0.004, z - 0.012 - slip, top - slip, 0, 0.040 + rng.uniform(0, 0.006),
                              shade, d1_top=0.014, a_top=(t0, t1))
            z += row

    @out_of(WOOD)
    def battens(self, F, length, height, colour, holes=(), board=0.24):
        a, rng = 0.0, self.rng
        while a < length - 0.02:
            b = min(a + board * rng.uniform(0.85, 1.15), length)
            spans = [(0, height)]
            for a0, a1, z0, z1 in holes:
                if a0 < (a + b) / 2 < a1:
                    spans = [s for lo, hi in spans for s in ((lo, min(hi, z0)), (max(lo, z1), hi)) if s[1] - s[0] > 0.03]
            for lo, hi in spans:
                drop = rng.uniform(0, 0.05) if lo == 0 else 0
                self.fbox(F, a, b - 0.012, lo - drop, hi, 0, 0.025 + rng.uniform(0, 0.012), self.jit(colour, 0.12))
                self.fbox(F, b - 0.03, b + 0.02, lo - drop * 0.5, hi, 0.02, 0.055, self.jit(colour, 0.1))
            a = b

    @out_of(WOOD)
    def window(self, F, a, z, w, h, trim, lit=True, bars=(1, 1), curtain=0.3, ajar=0.0, glow=GLOW):
        """Centred at (a, z). Curtains hang unevenly because someone pulled them."""
        l, r, b, t = a - w / 2, a + w / 2, z - h / 2, z + h / 2
        self.fbox(F, l, r, b, t, -0.02, 0.004, rgb("FFB45C") if lit else BLACK, glow if lit else GLASS)
        for side in (-1, 1) if curtain else ():
            cover = w * curtain * self.rng.uniform(0.6, 1.25)
            e0, e1 = (l, l + cover) if side < 0 else (r - cover, r)
            pinch = cover * 0.35
            top = (l, l + cover) if side < 0 else (r - cover, r)
            bottom = (e0, e1 - pinch) if side < 0 else (e0 + pinch, e1)
            with self.made_of(CLOTH + (0.35 if glow == GLOW else -0.35) if lit else CLOTH):  # the shader lets the lamp behind it through
                self.fbox(F, bottom[0], bottom[1], b, t, 0.005, 0.012, self.jit(CURTAIN), a_top=top)
        for i in range(1, bars[0] + 1):
            x = l + w * i / (bars[0] + 1)
            self.fbox(F, x - 0.014, x + 0.014, b, t, 0.01, 0.034, trim)
        for i in range(1, bars[1] + 1):
            y = b + h * i / (bars[1] + 1) + ajar
            self.fbox(F, l, r, y - 0.018, y + 0.018, 0.01, 0.040, trim)
        k = 0.095
        self.fbox(F, l - k, l, b, t + 0.01, -0.02, 0.062, self.jit(trim, 0.05))
        self.fbox(F, r, r + k, b, t + 0.01, -0.02, 0.062, self.jit(trim, 0.05))
        self.fbox(F, l - k - 0.03, r + k + 0.03, t, t + 0.13, -0.02, 0.075, self.jit(trim, 0.05))
        self.fbox(F, l - k - 0.05, r + k + 0.05, b - 0.06, b, -0.02, 0.125, self.jit(trim, 0.05), d1_top=0.105)

    @out_of(WOOD)
    def door(self, F, a, z, colour, trim, w=0.92, h=2.05, pane=True):
        l, r = a - w / 2, a + w / 2
        self.fbox(F, l, r, z, z + h, -0.02, 0.015, colour)
        for x0, x1 in ((l + 0.1, a - 0.04), (a + 0.04, r - 0.1)):
            self.fbox(F, x0, x1, z + 0.18, z + 0.92, 0.01, 0.028, self.jit(colour, 0.12))
        if pane:
            self.fbox(F, l + 0.14, r - 0.14, z + 1.15, z + 1.82, 0.01, 0.022, rgb("FFB45C"), GLOW)
            self.fbox(F, a - 0.012, a + 0.012, z + 1.15, z + 1.82, 0.02, 0.034, colour)
        self.box(F.pt(r - 0.08, z + 1.0, 0.05), (0.05, 0.05, 0.05), MUSTARD)
        for x0, x1 in ((l - 0.1, l), (r, r + 0.1)):
            self.fbox(F, x0, x1, z, z + h, -0.02, 0.06, self.jit(trim, 0.05))
        self.fbox(F, l - 0.13, r + 0.13, z + h, z + h + 0.14, -0.02, 0.075, self.jit(trim, 0.05))
        self.fbox(F, l - 0.1, r + 0.1, z - 0.05, z, -0.02, 0.14, self.jit(WET))

    # ---- roofs ----
    @out_of(SHINGLE)
    def slope(self, eave0, eave1, ridge0, ridge1, colour, course=0.24, missing=0.012, thick=0.026):
        """Shingles between an eave and a ridge. Corners run anticlockwise seen from outside."""
        e0, e1, r0, r1 = (Vector(p) for p in (eave0, eave1, ridge0, ridge1))
        n = (e1 - e0).cross(r0 - e0).normalized()
        rows = max(1, round(((r0 - e0).length + (r1 - e1).length) / 2 / course))
        self.hexa([p - n * 0.09 for p in (e0, e1, r1, r0)] + [p - n * 0.012 for p in (e0, e1, r1, r0)], self.jit(WET))
        for i in range(rows):
            t0, t1 = i / rows, min(1, (i + 1.25) / rows)
            a0, a1 = e0.lerp(r0, t0), e1.lerp(r1, t0)
            b0, b1 = e0.lerp(r0, t1), e1.lerp(r1, t1)
            width, x = max((a1 - a0).length, 0.01), -self.rng.uniform(0, 0.3)
            while x < width:
                step = self.rng.uniform(0.26, 0.46)
                s0, s1 = max(0, x) / width, min(width, x + step - 0.008) / width
                x += step
                if s1 - s0 < 0.004 or self.rng.random() < missing:
                    continue
                lift = thick + self.rng.uniform(0, 0.014) + (0.03 if self.rng.random() < 0.02 else 0)
                drop = (a0 - b0).normalized() * self.rng.uniform(0, 0.022)
                low = [a0.lerp(a1, s0) + drop, a0.lerp(a1, s1) + drop, b0.lerp(b1, s1), b0.lerp(b1, s0)]
                up = [low[0] + n * lift, low[1] + n * lift, low[2] + n * 0.006, low[3] + n * 0.006]
                self.hexa([p - n * 0.01 for p in low] + up, self.jit(colour, 0.17))

    def gable_roof(self, length, width, z, rise, colour, trim, eave=0.4, verge=0.3, y=0.0, sides=(-1, 1), missing=0.012):
        """Ridge along X, centred on the origin."""
        k = rise / (width / 2)
        x = length / 2 + verge
        for s in sides:
            ey, ez = y + s * (width / 2 + eave), z - eave * k
            low = [(-x, ey, ez), (x, ey, ez)]
            top = [(-x, y, z + rise), (x, y, z + rise)]
            if s > 0:
                low, top = low[::-1], top[::-1]
            self.slope(low[0], low[1], top[0], top[1], colour, missing=missing)
            self.box((0, ey - s * 0.02, ez - 0.07), (2 * x, 0.035, 0.15), self.jit(trim, 0.05))
            for gx in (-x, x):
                a, b = Vector((gx, ey, ez - 0.05)), Vector((gx, y, z + rise - 0.05))
                w = Vector((0.02 if gx > 0 else -0.02, 0, 0))
                ring = [a - Vector((0, 0, 0.12)), b - Vector((0, 0, 0.12)), b, a]
                face, back = [p + w for p in ring], [p - w for p in ring]
                if (s > 0) == (gx > 0):
                    face, back = face[::-1], back[::-1]
                shade = self.jit(trim, 0.05)
                self.poly(face, shade)
                self.poly(back[::-1], shade)
                self.poly([back[0], back[1], face[1], face[0]], shade)
        px = -x
        while px < x:
            seg = min(self.rng.uniform(0.3, 0.42), x - px)
            for s in (-1, 1):
                self.box((px + seg / 2, y + s * 0.075, z + rise + 0.022), (seg - 0.01, 0.19, 0.03),
                         self.jit(colour, 0.15), rot=(-s * math.atan(k), 0, 0))
            px += seg

    def gutter(self, x0, x1, y, z, down_x, ground=0.0):
        fall = 0.05
        self.tube([(x0, y, z), ((x0 + x1) / 2, y, z - fall * 0.8), (x1, y, z - fall)], 0.055, self.jit(STEEL), 6)
        back = 0.32 if y < 0 else -0.32
        self.tube([(down_x, y, z - 0.04), (down_x, y, z - 0.16), (down_x, y + back, z - 0.42), (down_x, y + back, ground + 0.22),
                   (down_x, y + back - math.copysign(0.16, back), ground + 0.08)], 0.038, self.jit(STEEL), 6)

    # ---- parts ----
    @out_of(PLAIN)
    def core(self, x0, x1, y0, y1, z0, z1, rise=0.0, inset=0.015):
        """Dark tar paper behind the boards, so gaps look like gaps."""
        x0, x1, y0, y1 = x0 + inset, x1 - inset, y0 + inset, y1 - inset
        self.hexa([(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], TAR)
        if rise:
            ym = (y0 + y1) / 2
            self.poly([(x1, y0, z1), (x1, y1, z1), (x1, ym, z1 + rise - 0.03)], TAR)
            self.poly([(x0, y1, z1), (x0, y0, z1), (x0, ym, z1 + rise - 0.03)], TAR)

    @out_of(ROCK)
    def stones(self, F, length, height, colour=STONE):
        z = -0.25
        while z < height:
            h, a = self.rng.uniform(0.13, 0.2), -0.03
            while a < length:
                w = self.rng.uniform(0.2, 0.48)
                self.fbox(F, a, min(a + w - 0.015, length + 0.03), z, min(z + h - 0.012, height), -0.1,
                          self.rng.uniform(0.03, 0.085), self.jit(colour, 0.2), d1_top=self.rng.uniform(0.02, 0.06))
                a += w
            z += h

    @out_of(BRICKS)
    def chimney(self, x, y, z0, z1, w=0.62, d=0.5):
        z, i = z0, 0
        while z < z1:
            grow = 0.05 if z > z1 - 0.24 else 0
            half = self.rng.uniform(0.46, 0.54)
            for lo, hi in ((0, half), (half, 1)) if i % 2 else ((0, half * 0.55), (half * 0.55, 1)):
                width = (w + grow) * (hi - lo) - 0.008
                self.box((x - (w + grow) / 2 + (w + grow) * (lo + hi) / 2 + self.rng.uniform(-0.006, 0.006), y, z + 0.036),
                         (width, d + grow + self.rng.uniform(-0.012, 0.012), 0.068), self.jit(BRICK, 0.2))
            z += 0.076
            i += 1
        self.box((x, y, z1 + 0.05), (w + 0.12, d + 0.12, 0.07), self.jit(STONE), rot=(0.02, 0.015, 0))
        self.tube([(x, y, z1), (x, y, z1 + 0.34)], [0.13, 0.115], self.jit(RUST), 10)

    @out_of(BARE)
    def planks(self, x0, x1, y0, y1, z, colour, along="x", width=0.15, thick=0.04, gone=0.0):
        """Decking. `along` is the direction each plank runs."""
        lo, hi = (y0, y1) if along == "x" else (x0, x1)
        p = lo
        while p < hi - 0.02:
            w = min(width * self.rng.uniform(0.9, 1.1), hi - p)
            if self.rng.random() >= gone:
                e0, e1 = self.rng.uniform(-0.03, 0.03), self.rng.uniform(-0.03, 0.03)
                dz, tilt = self.rng.uniform(-0.006, 0.006), self.rng.uniform(-0.012, 0.012)
                if along == "x":
                    self.box(((x0 + x1 + e0 + e1) / 2, p + w / 2, z + dz), (x1 - x0 + e1 - e0, w - 0.012, thick), self.jit(colour, 0.16), rot=(tilt, 0, 0))
                else:
                    self.box((p + w / 2, (y0 + y1 + e0 + e1) / 2, z + dz), (w - 0.012, y1 - y0 + e1 - e0, thick), self.jit(colour, 0.16), rot=(0, tilt, 0))
            p += w

    @out_of(PLAIN)
    def text(self, F, words, a, z, size, d, colour, wobble=0.0, thick=0.006):
        curve = bpy.data.curves.new("sign", "FONT")
        curve.body, curve.size, curve.align_x, curve.align_y = words, size, "CENTER", "CENTER"
        curve.extrude = thick
        ob = bpy.data.objects.new("sign", curve)
        bpy.context.scene.collection.objects.link(ob)
        mesh = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        for p in mesh.polygons:
            pts = []
            for i in p.vertices:
                x, y, h = mesh.vertices[i].co
                pts.append(F.pt(a + x, z + y + math.sin(x * 3.1) * wobble, d + h))
            self.poly(pts, colour)
        bpy.data.objects.remove(ob)

    # ---- finish ----
    def lay(self, corners, normal, kind, whole=None):
        """Where each corner lies on the photo of what it is made of. Grain runs along the longest side."""
        if kind == PLAIN:
            return kind, [(0, 0)] * len(corners)
        if kind in COVERS:  # upright, and going on from one piece to the next
            across = COVERS[kind][1]
            if abs(normal.z) > 0.7:
                return PLAIN, [(p.x / across, p.y / across) for p in corners]
            along = Vector((-normal.y, normal.x, 0)).normalized()
            return PLAIN, [(p.dot(along) / across, p.z / across) for p in corners]
        sides = [b - a for a, b in zip(corners, corners[1:] + corners[:1])]
        along = max(sides, key=lambda s: s.length)
        if along.length < 1e-6 or normal.length < 1e-6:
            return kind, [(0, 0)] * len(corners)
        if whole is not None:
            along = Vector(whole) - normal * normal.dot(Vector(whole))
            if along.length < 1e-3:
                along = normal.orthogonal()
        along = along.normalized()
        up = normal.cross(along)
        a, b = [p.dot(along) for p in corners], [p.dot(up) for p in corners]
        low, wide = min(b), max(b) - min(b)
        if kind in PLANKS and wide > 0.36:
            kind = ENAMELLED  # too wide for one board: a smooth painted panel
        shift = 0.0 if whole is not None else self.rng.random()
        if kind in PLANKS:
            top, bottom = self.rng.choice(PLANKS[kind])
            edge = 0.13 * (bottom - top)
            v0, v1 = 1 - (bottom - edge) / 2048, 1 - (top + edge) / 2048
            size = 2048 * 0.17 / (bottom - top)  # a board in the photo is about 17 cm wide
            return kind, [(x / size + shift, v0 + (y - low) / max(wide, 0.02) * (v1 - v0)) for x, y in zip(a, b)]
        across = 2.3 if kind == BRICKS and whole is not None else ACROSS[round(kind)]  # a whole wall shows the photo at its real size
        return kind, [(x / across + shift, y / across + shift * 7) for x, y in zip(a, b)]

    def finish(self, sag=0.05, lean=(0.0, 0.0), rays=12, reach=1.6, ground=True,
               dirt_height=0.42, dirt_colour=MUD, dirt_most=0.72):
        """Bend it slightly, then paint soft shadow, dirt and damp into the vertices."""
        crossed = [f for f in self.f if crosses_itself([self.v[i] for i in f])]
        if crossed:
            places = ["%d corners near (%.2f, %.2f, %.2f)" % (len(f), *self.v[f[0]]) for f in crossed]
            raise ValueError("%s: %d shapes cross themselves: %s" % (self.name, len(crossed), "; ".join(places[:4])))
        xs, zs = [p.x for p in self.v], [p.z for p in self.v]
        x0, x1, zt = min(xs), max(xs), max(max(zs), 0.1)
        for p in self.v:
            h = max(p.z, 0) / zt
            mid = math.sin(math.pi * (p.x - x0) / max(x1 - x0, 0.01))
            p.z -= sag * mid * h * h
            wob = noise.noise(p * 0.35 + Vector((3.1, 7.7, 1.3)))
            p.x += lean[0] * h + wob * 0.022 * h
            p.y += lean[1] * h + noise.noise(p * 0.35) * 0.022 * h

        tree = BVHTree.FromPolygons(self.v, self.f)
        dirs = []
        for i in range(rays):
            t, r = 2 * math.pi * i * 0.618034, math.sqrt((i + 0.5) / rays)
            dirs.append((r * math.cos(t), r * math.sin(t), math.sqrt(1 - r * r)))

        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.v, [], self.f)
        layer = mesh.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
        grain = mesh.uv_layers.new(name="Grain")
        k = 0
        covers = sorted({c for c in self.k if c in COVERS})
        for poly in mesh.polygons:
            kind, places = self.lay([self.v[i] for i in poly.vertices], poly.normal, self.k[poly.index], self.w[poly.index])
            for loop, place in zip(poly.loop_indices, self.uv.get(poly.index, places)):
                grain.data[loop].uv = place
            base, n, mid = self.c[poly.index], poly.normal, poly.center
            poly.material_index, poly.use_smooth = self.m[poly.index], self.s[poly.index]
            if self.k[poly.index] in covers:
                poly.material_index = 6 + covers.index(self.k[poly.index])
            t1 = n.orthogonal().normalized()
            t2 = n.cross(t1)
            for vi in poly.vertices:
                p = self.v[vi]
                start, hit = p.lerp(mid, 0.12) + n * 0.012, 0.0
                for a, b, c in dirs:
                    d = t1 * a + t2 * b + n * c
                    dist = tree.ray_cast(start, d, reach)[3]
                    if ground and d.z < -0.05:
                        g = max(start.z, 0) / -d.z
                        dist = g if dist is None else min(dist, g)
                    if dist is not None and dist < reach:
                        hit += 1 - dist / reach
                light = 1 - 0.78 * hit / rays
                blotch = 0.5 + 0.5 * noise.noise(p * 1.7)
                dirt = min(dirt_most, math.exp(-max(p.z, 0) / dirt_height) * (0.35 + 0.5 * blotch)) if ground else 0
                damp = max(0, noise.noise(Vector((p.x * 2.3, p.y * 2.3, p.z * 0.35))) - 0.12) * 0.55
                out = []
                for ch in range(3):
                    v = base[ch] * (1 - dirt) + dirt_colour[ch] * dirt
                    v = v * (1 - damp) + v * 0.45 * damp
                    out.append(max(0, v * (0.9 + 0.2 * blotch) * light))
                layer.data[k].color = (*out, kind / 15)
                k += 1
        for name in ("Painted", "Glow", "Glass", "OldGlow", "NeonRed", "NeonBlue", *(COVERS[c][0] for c in covers)):
            mesh.materials.append(material(name))
        ob = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(ob)
        return ob


GLOWS = {"Glow": "FFB45C", "OldGlow": "73FFB8", "NeonRed": "FF3A22", "NeonBlue": "4A80FF"}


def material(name):
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shader = nodes["Principled BSDF"]
    if name == "Painted":
        paint = nodes.new("ShaderNodeVertexColor")
        paint.layer_name = "Col"
        links.new(paint.outputs["Color"], shader.inputs["Base Color"])
        shader.inputs["Roughness"].default_value = 0.85
    elif name in GLOWS:
        shader.inputs["Base Color"].default_value = (0, 0, 0, 1)
        shader.inputs["Emission Color"].default_value = (*rgb(GLOWS[name]), 1)
        shader.inputs["Emission Strength"].default_value = 1.6
    else:
        shader.inputs["Base Color"].default_value = (0.02, 0.03, 0.035, 1)
        shader.inputs["Roughness"].default_value = 0.12
    return mat
