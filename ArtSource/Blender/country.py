"""The country round Pell Lake: places to go into, the dam, and what stands beside the roads.

These buildings are hollow. A doorway is a real opening with a room behind it.
"""
from kit import *  # noqa: F401,F403
from parts import *  # noqa: F401,F403
from houses import corrugated
from landmarks import blocks, ladder

T = 0.17  # how thick a wall is
CREAM, OLIVE, TEAL, NAVY = rgb("D8CBA6"), rgb("5F6340"), rgb("3F6B68"), rgb("2F3E52")
PLASTER, LINO, CONC, WALNUT = rgb("B7AF98"), rgb("A79A7C"), rgb("8E8B82"), rgb("5B3F2A")
AMBER = rgb("FFB45C")
PALE_BRICK = mix(BRICK, CREAM, 0.38)  # the photo is dark already


@contextmanager
def at(m, x, y, z=0.0, turn=0.0):
    keep = m.M
    m.M = keep @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(turn, 4, "Z")
    try:
        yield
    finally:
        m.M = keep


def sheet(m, F, L, z0, z1, colour, holes=(), kind=ENAMELLED, d=0.0, cell=1.3, amount=0.03, mat=PAINTED):
    """A flat wall with openings. Bricks and blocks run on unbroken from piece to piece."""
    def cuts(lo, hi, extra):
        edges = sorted({lo, hi, *(e for e in extra if lo < e < hi)})
        out = [lo]
        for a, b in zip(edges, edges[1:]):
            n = max(1, math.ceil((b - a) / cell))
            out += [a + (b - a) * i / n for i in range(1, n + 1)]
        return out
    A, Z = cuts(0.0, L, [e for h in holes for e in h[:2]]), cuts(z0, z1, [e for h in holes for e in h[2:4]])
    before, m.whole = m.whole, tuple(F.u)
    with m.made_of(kind):
        for a0, a1 in zip(A, A[1:]):
            for b0, b1 in zip(Z, Z[1:]):
                mid = ((a0 + a1) / 2, (b0 + b1) / 2)
                if any(h[0] < mid[0] < h[1] and h[2] < mid[1] < h[3] for h in holes):
                    continue
                m.poly([F.pt(a0, b0, d), F.pt(a1, b0, d), F.pt(a1, b1, d), F.pt(a0, b1, d)], m.jit(colour, amount), mat)
    m.whole = before


def boards(m, F, L, z0, z1, colour, holes=(), width=0.21, d=0.0):
    """Upright panelling, one flat face a board."""
    a = 0.0
    with m.made_of(WOOD):
        while a < L - 0.01:
            b = min(a + width, L)
            spans = [(z0, z1)]
            for a0, a1, h0, h1 in holes:
                if a0 < (a + b) / 2 < a1:
                    spans = [s for lo, hi in spans for s in ((lo, min(hi, h0)), (max(lo, h1), hi)) if s[1] - s[0] > 0.02]
            shade = m.jit(colour, 0.1)
            for lo, hi in spans:
                m.poly([F.pt(a, lo, d), F.pt(b - 0.006, lo, d), F.pt(b - 0.006, hi, d), F.pt(a, hi, d)], shade)
            a = b


def floor(m, x0, x1, y0, y1, z, colour, other=None, tile=0.42, kind=ENAMELLED, down=False):
    """Lino in two colours, or one flat surface. `down` makes it a ceiling."""
    before, m.whole = m.whole, (1, 0, 0)
    nx, ny = max(1, round((x1 - x0) / tile)), max(1, round((y1 - y0) / tile))
    with m.made_of(kind):
        for i in range(nx):
            for j in range(ny):
                a0, a1, b0, b1 = x0 + (x1 - x0) * i / nx, x0 + (x1 - x0) * (i + 1) / nx, y0 + (y1 - y0) * j / ny, y0 + (y1 - y0) * (j + 1) / ny
                quad = [(a0, b0, z), (a1, b0, z), (a1, b1, z), (a0, b1, z)]
                m.poly(quad[::-1] if down else quad, m.jit(other if other and (i + j) % 2 else colour, 0.05))
    m.whole = before


class House:
    """Four walls with an outside, an inside and openings you can look and walk through."""

    def __init__(self, m, W, D, B, H, cx=0.0, cy=0.0):
        self.m, self.W, self.D, self.B, self.H, self.cx, self.cy = m, W, D, B, H, cx, cy
        x0, x1, y0, y1 = cx - W / 2, cx + W / 2, cy - D / 2, cy + D / 2
        self.x0, self.x1, self.y0, self.y1 = x0, x1, y0, y1
        self.long = {"front": W, "right": D, "back": W, "left": D}
        self.out = {"front": Frame((x0, y0, B), (1, 0, 0)), "right": Frame((x1, y0, B), (0, 1, 0)),
                    "back": Frame((x1, y1, B), (-1, 0, 0)), "left": Frame((x0, y1, B), (0, -1, 0))}
        self.inn = {"front": Frame((x1 - T, y0 + T, B), (-1, 0, 0)), "right": Frame((x1 - T, y1 - T, B), (0, -1, 0)),
                    "back": Frame((x0 + T, y1 - T, B), (1, 0, 0)), "left": Frame((x0 + T, y0 + T, B), (0, 1, 0))}
        self.gaps = {"front": [], "right": [], "back": [], "left": []}

    def gap(self, side, a, z, w, h):
        """An opening centred at `a`, from `z` up."""
        self.gaps[side].append((a - w / 2, a + w / 2, z, z + h))

    def outer(self, side, more=0.0):
        return [(a - more, b + more, c - more if c > 0 else c, d + more) for a, b, c, d in self.gaps[side]]

    def inner(self, side):
        L = self.long[side]
        return [(L - T - b, L - T - a, c, d) for a, b, c, d in self.gaps[side]]

    def window(self, side, a, z, w, h, trim=BONE, bars=(1, 1), curtain=0.0):
        m, F, l, r = self.m, self.out[side], a - w / 2, a + w / 2
        self.gap(side, a, z, w, h)
        for i in range(1, bars[0] + 1):
            m.fbox(F, l + w * i / (bars[0] + 1) - 0.017, l + w * i / (bars[0] + 1) + 0.017, z, z + h, -0.10, -0.065, m.jit(trim, 0.05))
        for i in range(1, bars[1] + 1):
            m.fbox(F, l, r, z + h * i / (bars[1] + 1) - 0.02, z + h * i / (bars[1] + 1) + 0.02, -0.105, -0.06, m.jit(trim, 0.05))
        self.lining(side, l, r, z, z + h, trim)
        m.fbox(F, l - 0.12, r + 0.12, z - 0.06, z, -T, 0.13, m.jit(trim, 0.05), d1_top=0.11)
        if curtain:
            I, L = self.inn[side], self.long[side]
            for e0, e1 in ((l - 0.08, l + w * curtain), (r - w * curtain, r + 0.08)):
                n = 6
                with m.made_of(CLOTH):
                    for i in range(n):
                        c0, c1 = L - T - (e0 + (e1 - e0) * (i + 1) / n), L - T - (e0 + (e1 - e0) * i / n)
                        both(m, [I.pt(c0, z - 0.15, 0.03 + 0.04 * (i % 2)), I.pt(c1, z - 0.15, 0.07 - 0.04 * (i % 2)),
                                 I.pt(c1, z + h + 0.08, 0.07 - 0.04 * (i % 2)), I.pt(c0, z + h + 0.08, 0.03 + 0.04 * (i % 2))], m.jit(CURTAIN, 0.12))
            m.tube([I.pt(L - T - r - 0.2, z + h + 0.1, 0.06), I.pt(L - T - l + 0.2, z + h + 0.1, 0.06)], 0.013, m.jit(WET), 5)

    def lining(self, side, l, r, z0, z1, trim, sill=True):
        """The frame round an opening, right through the wall."""
        m, F, k = self.m, self.out[side], 0.09
        with m.made_of(WOOD):
            m.fbox(F, l - k, l, z0, z1 + 0.01, -T - 0.02, 0.06, m.jit(trim, 0.05))
            m.fbox(F, r, r + k, z0, z1 + 0.01, -T - 0.02, 0.06, m.jit(trim, 0.05))
            m.fbox(F, l - k - 0.02, r + k + 0.02, z1, z1 + 0.12, -T - 0.02, 0.07, m.jit(trim, 0.05))

    def door(self, side, a, colour, trim=BONE, w=1.08, h=2.16, swing=1.75, pane=True):
        """A door somebody left open. It hangs on the left and swings into the room."""
        m, F, l, r = self.m, self.out[side], a - w / 2, a + w / 2
        self.gap(side, a, 0.0, w, h)
        self.lining(side, l, r, 0.0, h, trim)
        if colour is None:
            return
        hinge = F.pt(l + 0.02, 0, -T)
        along = F.u * math.cos(swing) - F.n * math.sin(swing)
        leaf = Frame(hinge, along)
        with m.made_of(WOOD):
            for i in range(5):
                m.fbox(leaf, i * (w - 0.04) / 5, (i + 1) * (w - 0.04) / 5 - 0.004, 0.02, 0.98 if pane else h - 0.03, -0.022, 0.022, m.jit(colour, 0.08))
            if pane:
                for a0, a1, z0, z1 in ((0, 0.13, 0.98, h - 0.03), (w - 0.17, w - 0.04, 0.98, h - 0.03), (0.13, w - 0.17, 1.86, h - 0.03), (0.13, w - 0.17, 0.98, 1.06)):
                    m.fbox(leaf, a0, a1, z0, z1, -0.022, 0.022, m.jit(colour, 0.08))
        for s in (-1, 1):
            m.box(leaf.pt(w - 0.11, 1.0, s * 0.05), (0.06, 0.06, 0.06), MUSTARD)

    def walls(self, skin, colour, inside=PLASTER, panel="sheet", trim=BONE, rise=0.0, ridge="x", low=None, split=0.95, corners=True, stone=True, foot=True, lined=ENAMELLED):
        """Call after the openings. `skin` is clapboard, battens, bricks, blocks or panels."""
        m, B, H = self.m, self.B, self.H
        ends = ("left", "right") if ridge == "x" else ("front", "back")
        for side, L in self.long.items():
            f, i, g = self.out[side], self.inn[side], rise if side in ends else 0.0
            holes = self.outer(side)
            if skin == "clapboard":
                m.clapboard(f, L, H, colour, holes, gable=g)
            elif skin == "battens":
                m.battens(f, L, H, colour, holes)
                if g:
                    a = 0.0
                    while a < L - 0.05:
                        b = min(a + 0.24, L)
                        top = [g * (1 - abs(2 * e / L - 1)) for e in (a, b - 0.01)]
                        with m.made_of(WOOD):
                            m.hexa([f.pt(a, H - 0.02, 0.03), f.pt(b - 0.01, H - 0.02, 0.03), f.pt(b - 0.01, H - 0.02, 0), f.pt(a, H - 0.02, 0),
                                    f.pt(a, H + top[0], 0.03), f.pt(b - 0.01, H + top[1], 0.03), f.pt(b - 0.01, H + top[1], 0), f.pt(a, H + top[0], 0)], m.jit(colour, 0.12))
                        a = b
            elif skin == "blocks":
                blocks(m, f, L, H, low or colour, colour, holes, split)
                sheet(m, f, L, 0, H, mix(colour, BLACK, 0.4), holes, CONCRETE, -0.004)
            else:
                kind = {"bricks": BRICKS, "redbrick": REDBRICK, "blockwork": BLOCKWORK, "stucco": STUCCO, "tin": TIN}.get(skin, ENAMELLED)
                if low:
                    sheet(m, f, L, 0, split, low, [h for h in holes], kind, 0.012, 0.9 if kind == ENAMELLED else 1.3, 0.05)
                    sheet(m, f, L, split, H, colour, holes, kind, 0.0, 0.9 if kind == ENAMELLED else 1.3, 0.05)
                else:
                    sheet(m, f, L, 0, H, colour, holes, kind, 0.0, 1.3, 0.05)
            if g and skin not in ("battens",):
                both(m, [f.pt(0.02, H, -0.015), f.pt(L - 0.02, H, -0.015), f.pt(L / 2, H + g - 0.04, -0.015)], TAR)
            if stone:
                m.stones(Frame(f.o - Vector((0, 0, B)), f.u), L, B)
            elif foot:
                sheet(m, Frame(f.o - Vector((0, 0, B)), f.u), L, -0.6, B, CONC, (), CONCRETE, 0.03)
            if panel == "boards":
                boards(m, i, L - 2 * T, 0, H, inside, self.inner(side))
            else:
                sheet(m, i, L - 2 * T, 0, H, inside, self.inner(side), lined)
            with m.made_of(WOOD):  # skirting, between the doorways
                a = 0.0
                for a0, a1, z0, _ in sorted(self.inner(side)) + [(L - 2 * T, 0, 0, 0)]:
                    if z0 < 0.1:
                        if a0 - a > 0.05:
                            m.fbox(i, a, a0 - (0.09 if a0 < L - 2 * T else 0), 0, 0.12, 0, 0.02, m.jit(trim if panel != "boards" else inside, 0.05))
                        a = a1 + 0.09
        if corners:
            for cx in (self.x0, self.x1):
                for cy in (self.y0, self.y1):
                    m.box((cx, cy, B + H / 2 - 0.04), (0.13, 0.13, H - 0.1), m.jit(trim, 0.05))
        # The dark between ceiling and roof.
        with m.made_of(PLAIN):
            m.box((self.cx, self.cy, B + H + 0.04), (self.W - 0.04, self.D - 0.04, 0.06), TAR)

    def room(self, ground=None, checks=None, ceiling=CREAM, wood=None):
        m, z = self.m, self.B
        a = (self.x0 + T - 0.02, self.x1 - T + 0.02, self.y0 + T - 0.02, self.y1 - T + 0.02)
        with m.made_of(CONCRETE):
            m.box((self.cx, self.cy, z - 0.24), (self.W - 0.06, self.D - 0.06, 0.4), m.jit(CONC))
        if wood:
            m.planks(*a, z - 0.02, wood, along="x", width=0.17)
        else:
            floor(m, *a, z + 0.002, ground or LINO, checks)
        floor(m, *a, z + self.H, ceiling, tile=1.1, kind=STUCCO, down=True)
        for side in self.gaps:  # thresholds
            for a0, a1, z0, _ in self.gaps[side]:
                if z0 <= 0.01:
                    m.fbox(self.out[side], a0 - 0.05, a1 + 0.05, -0.12, 0.012, -T - 0.05, 0.12, m.jit(WET))

    def split(self, x, door_at, colour, panel="sheet", w=1.05, h=2.12, trim=BONE):
        """A wall across the house from front to back, with a doorway."""
        m, L = self.m, self.D - 2 * T
        for s in (-1, 1):
            F = Frame((x + s * 0.06, self.y0 + T if s > 0 else self.y1 - T, self.B), (0, s, 0))
            a = door_at - self.y0 - T if s > 0 else self.y1 - T - door_at
            (boards if panel == "boards" else sheet)(m, F, L, 0, self.H, colour, [(a - w / 2, a + w / 2, 0, h)])
        F = Frame((x + 0.06, self.y0 + T, self.B), (0, 1, 0))
        a = door_at - self.y0 - T
        with m.made_of(WOOD):
            for e in (a - w / 2 - 0.07, a + w / 2):
                m.fbox(F, e, e + 0.07, 0, h, -0.145, 0.025, m.jit(trim, 0.05))
            m.fbox(F, a - w / 2 - 0.09, a + w / 2 + 0.09, h, h + 0.1, -0.15, 0.03, m.jit(trim, 0.05))

    def flat_roof(self, parapet, colour, coping=CONC, skin=BRICKS):
        m, z = self.m, self.B + self.H
        for side, L in self.long.items():
            f = self.out[side]
            g, back = Frame(f.o + Vector((0, 0, self.H)), f.u), Frame(f.pt(L, self.H, -0.24), -f.u)
            sheet(m, g, L, 0, parapet, colour, (), skin, 0.0, 1.3, 0.05)
            sheet(m, back, L, 0, parapet, mix(colour, TAR, 0.4), (), skin)
            a = -0.06
            while a < L + 0.06:
                b = min(a + 1.1, L + 0.06)
                with m.made_of(CONCRETE):
                    m.fbox(g, a, b - 0.01, parapet, parapet + 0.08, -0.29, 0.06, m.jit(coping, 0.07), d1_top=0.045)
                a = b
        floor(m, self.x0 + 0.1, self.x1 - 0.1, self.y0 + 0.1, self.y1 - 0.1, z + 0.09, mix(TAR, STONE, 0.3), tile=1.4, kind=CONCRETE)


# ---- things people own ----

def table(m, w, d, h, colour, metal=False):
    m.planks(-w / 2, w / 2, -d / 2, d / 2, h, colour, width=0.16, thick=0.035) if not metal else m.box((0, 0, h), (w, d, 0.035), m.jit(colour))
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.box((sx * (w / 2 - 0.07), sy * (d / 2 - 0.07), h / 2), (0.055, 0.055, h), m.jit(STEEL if metal else colour, 0.1))


def chair(m, colour, h=0.45):
    m.box((0, 0, h), (0.42, 0.42, 0.035), m.jit(colour))
    for sx in (-0.18, 0.18):
        m.box((sx, -0.18, h / 2), (0.036, 0.036, h), m.jit(colour))
        m.box((sx, 0.19, 0.46), (0.036, 0.036, 0.92), m.jit(colour), rot=(-0.05, 0, 0))
    for z in (0.62, 0.74, 0.86):
        m.box((0, 0.205 + (z - 0.46) * 0.05, z), (0.36, 0.02, 0.07), m.jit(colour, 0.1), rot=(-0.05, 0, 0))


def pillow(m, x, y, z, w, d, h, colour):
    with m.made_of(CLOTH):
        m.box((x, y, z), (w, d, h), m.jit(colour, 0.06), taper=0.82)


def bed(m, blanket, w=1.05, l=2.0):
    for y, h in ((-l / 2, 0.62), (l / 2, 0.98)):
        for i in range(5):
            m.box((-w / 2 + w * (i + 0.5) / 5, y, h / 2 + 0.12), (w / 5 - 0.01, 0.045, h - 0.24), m.jit(WET, 0.1))
        for s in (-1, 1):
            m.box((s * w / 2, y, h / 2), (0.07, 0.07, h), m.jit(WET))
    with m.made_of(CLOTH):
        m.box((0, 0, 0.42), (w - 0.04, l - 0.08, 0.2), m.jit(CREAM))
        m.box((0, -0.2, 0.47), (w + 0.05, l - 0.5, 0.17), m.jit(blanket), taper=0.95)
        m.box((0.02, 0.55, 0.57), (w, 0.3, 0.05), m.jit(CREAM), rot=(0.03, 0, 0.03))
    pillow(m, 0.03, l / 2 - 0.27, 0.58, 0.62, 0.36, 0.13, ENAMEL)


def sofa(m, colour, w=1.9):
    with m.made_of(CLOTH):
        m.box((0, 0, 0.24), (w, 0.82, 0.3), m.jit(colour))
        m.box((0, 0.36, 0.55), (w, 0.2, 0.62), m.jit(colour), rot=(-0.12, 0, 0))
        for s in (-1, 1):
            m.box((s * (w / 2 - 0.02), 0, 0.42), (0.2, 0.84, 0.44), m.jit(colour, 0.06))
            m.box((s * w * 0.21, -0.06, 0.44), (w * 0.4, 0.62, 0.14), m.jit(colour, 0.12), taper=0.93)
            m.box((s * w * 0.21, 0.23, 0.66), (w * 0.39, 0.15, 0.36), m.jit(colour, 0.12), rot=(-0.16, 0, 0))


def goods(m, F, a0, a1, z, d, colours, tall=(0.1, 0.24)):
    """Tins, bottles and boxes standing on a shelf at height `z`."""
    a = a0 + 0.03
    while a < a1 - 0.05:
        w, h, c = m.rng.uniform(0.055, 0.13), m.rng.uniform(*tall), m.rng.choice(colours)
        kind = m.rng.random()
        if kind < 0.45:
            p = F.pt(a + w / 2, z, d)
            with m.made_of(ENAMELLED):
                m.tube([p, p + Vector((0, 0, h * 0.72))] + ([p + Vector((0, 0, h * 0.86)), p + Vector((0, 0, h))] if kind < 0.18 else []),
                       [w * 0.42] * 2 + ([w * 0.15] * 2 if kind < 0.18 else []), m.jit(c, 0.1), 7)
        elif kind < 0.92:
            with m.made_of(PLAIN):
                m.fbox(F, a, a + w * 0.92, z, z + h, d - 0.07, d + 0.07, m.jit(c, 0.1))
        a += w + m.rng.uniform(0.0, 0.03)


def shelves(m, F, a0, a1, levels, depth=0.3, colour=WALNUT, stock=(RED, MUSTARD, SAGE, ENAMEL, BLUE, OXIDE, CREAM), full=True):
    for z in levels:
        m.fbox(F, a0, a1, z - 0.03, z, 0.0, depth, m.jit(colour))
        if full:
            goods(m, F, a0, a1, z, depth * 0.55, stock)
    for a in (a0 - 0.03, a1):
        m.fbox(F, a, a + 0.03, 0.02, max(levels) + 0.34, 0.0, depth, m.jit(colour))


def counter(m, x0, x1, y0, y1, h, colour, top):
    with m.made_of(WOOD):
        n = max(1, round((x1 - x0) / 0.2))
        for i in range(n):
            a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
            m.box(((a + b) / 2, (y0 + y1) / 2, h / 2), (b - a - 0.006, y1 - y0 - 0.06, h), m.jit(colour, 0.08))
    with m.made_of(ENAMELLED):
        m.box(((x0 + x1) / 2, (y0 + y1) / 2, h + 0.02), (x1 - x0 + 0.06, y1 - y0 + 0.06, 0.045), m.jit(top))


def hanging_lamp(m, x, y, z, drop=0.7, colour=SAGE):
    m.tube([(x, y, z), (x, y, z - drop)], 0.007, BLACK, 4)
    with m.made_of(ENAMELLED):
        m.tube([(x, y, z - drop), (x, y, z - drop - 0.05), (x, y, z - drop - 0.2)], [0.03, 0.07, 0.21], m.jit(colour), 12, caps=False)
        m.tube([(x, y, z - drop - 0.199), (x, y, z - drop - 0.052)], [0.205, 0.065], ENAMEL, 12, caps=False, inside=True)
    m.tube([(x, y, z - drop - h) for h in (0.08, 0.12, 0.19, 0.22)], [0.03, 0.055, 0.055, 0.02], AMBER, 8, mat=GLOW)


def tube_light(m, x, y, z, along=(1, 0, 0), length=1.3):
    u = Vector(along) * length / 2
    c = Vector((x, y, z - 0.05))
    m.box(c + Vector((0, 0, 0.03)), (abs(u.x) * 2 + 0.16, abs(u.y) * 2 + 0.16, 0.05), m.jit(ENAMEL))
    m.tube([c - u - Vector((0, 0, 0.02)), c + u - Vector((0, 0, 0.02))], 0.022, rgb("FFE0A8"), 6, mat=GLOW)


def iron_stove(m, height):
    with m.made_of(RUSTED):
        m.box((0, 0, 0.44), (0.62, 0.5, 0.52), m.jit(BLACK))
        m.box((0, 0, 0.72), (0.7, 0.58, 0.05), m.jit(BLACK))
        m.box((0, -0.26, 0.42), (0.34, 0.03, 0.26), m.jit(TAR))
        for sx in (-0.24, 0.24):
            for sy in (-0.18, 0.18):
                m.box((sx, sy, 0.1), (0.06, 0.06, 0.2), BLACK)
        m.tube([(0, 0.1, 0.72), (0, 0.1, height)], 0.075, m.jit(TAR), 9)
    m.box((0, -0.278, 0.4), (0.24, 0.01, 0.05), AMBER, mat=GLOW)
    m.box((0, 0, 0.02), (1.0, 0.9, 0.05), m.jit(BRICK))


def television(m, colour=WALNUT):
    with m.made_of(WOOD):
        m.box((0, 0, 0.34), (0.82, 0.46, 0.56), m.jit(colour))
    m.box((-0.09, -0.232, 0.38), (0.52, 0.012, 0.4), rgb("26332F"), mat=GLASS)
    for i in range(3):
        m.box((0.3, -0.236, 0.5 - i * 0.1), (0.05, 0.03, 0.05), m.jit(STEEL))
    for s in (-1, 1):
        m.tube([(0.05, 0.05, 0.62), (0.05 + s * 0.22, 0.08, 1.05)], 0.004, STEEL, 4)
        m.box((s * 0.34, 0, 0.04), (0.04, 0.38, 0.08), m.jit(BLACK))


def fridge(m, colour=ENAMEL):
    with m.made_of(ENAMELLED):
        m.box((0, 0, 0.86), (0.68, 0.62, 1.66), m.jit(colour))
        m.box((0, -0.325, 1.38), (0.66, 0.03, 0.5), m.jit(colour))
        m.box((0, -0.325, 0.58), (0.66, 0.03, 1.02), m.jit(colour))
    for z, h in ((1.24, 0.16), (0.92, 0.26)):
        m.box((-0.27, -0.37, z), (0.025, 0.04, h), m.jit(STEEL))


def rug(m, w, d, colour, edge):
    with m.made_of(CLOTH):
        for sx, sy, z, c in ((w, d, 0.006, edge), (w - 0.24, d - 0.24, 0.010, colour)):
            m.poly([(-sx / 2, -sy / 2, z), (sx / 2, -sy / 2, z), (sx / 2, sy / 2, z), (-sx / 2, sy / 2, z)], m.jit(c))


def picture(m, F, a, z, w, h, colour):
    m.fbox(F, a - w / 2, a + w / 2, z - h / 2, z + h / 2, 0, 0.022, m.jit(WALNUT))
    m.fbox(F, a - w / 2 + 0.03, a + w / 2 - 0.03, z - h / 2 + 0.03, z + h / 2 - 0.03, 0.02, 0.025, m.jit(colour))


def gun_pegs(m, F, a, z, rows=3):
    """An empty rack. What hung there is for somebody to find (Unity puts it there)."""
    for s in (-0.34, 0.34):
        m.fbox(F, a + s - 0.045, a + s + 0.045, z, z + rows * 0.3, 0, 0.03, m.jit(WALNUT))
        for r in range(rows):
            m.box(F.pt(a + s, z + 0.12 + r * 0.3, 0.075), (0.035, 0.035, 0.035) if abs(F.n.x) > 0.5 else (0.035, 0.12, 0.035), m.jit(WET))


def antlers(m, F, a, z):
    m.fbox(F, a - 0.11, a + 0.11, z - 0.16, z + 0.12, 0, 0.03, m.jit(WET))
    for s in (-1, 1):
        beam_ = [(0.03, 0.05, 0.03), (0.16, 0.16, 0.12), (0.3, 0.3, 0.14), (0.34, 0.5, 0.1), (0.28, 0.66, 0.06)]
        m.tube([F.pt(a + s * x, z + h, d) for x, h, d in beam_], [0.02, 0.018, 0.015, 0.011, 0.004], m.jit(CREAM), 6)
        for x, h, d, tx, th in ((0.16, 0.16, 0.12, 0.14, 0.36), (0.3, 0.3, 0.14, 0.44, 0.42), (0.34, 0.5, 0.1, 0.46, 0.62)):
            m.tube([F.pt(a + s * x, z + h, d), F.pt(a + s * tx, z + th, d + 0.05)], [0.013, 0.003], m.jit(CREAM), 5)


def porch(m, x0, x1, y0, y1, B, top, trim, roofing, gate, rail=True):
    """A deck along the front from `y0` (outer edge) to the wall at `y1`, with steps at `gate`."""
    m.planks(x0, x1, y0, y1, B - 0.04, DRY, along="y", width=0.14)
    m.box(((x0 + x1) / 2, y0 + 0.03, B - 0.14), (x1 - x0, 0.05, 0.17), m.jit(trim))
    m.box(((x0 + x1) / 2, (y0 + y1) / 2, B / 2 - 0.3), (x1 - x0 - 0.2, y1 - y0 - 0.2, B + 0.3), TAR)
    n = max(2, round((x1 - x0) / 2.1) + 1)
    posts = [x0 + 0.12 + (x1 - x0 - 0.24) * i / (n - 1) for i in range(n)]
    posts = [p for p in posts if abs(p - gate) > 0.68] + [gate - 0.8, gate + 0.8]
    for p in sorted(posts):
        m.box((p, y0 + 0.12, B + (top - B) / 2), (0.11, 0.11, top - B), m.jit(trim, 0.06))
    m.box(((x0 + x1) / 2, y0 + 0.12, top), (x1 - x0, 0.11, 0.15), m.jit(trim))
    m.slope((x0 - 0.2, y0 - 0.25, top), (x1 + 0.2, y0 - 0.25, top), (x0 - 0.2, y1 + 0.02, top + 0.5), (x1 + 0.2, y1 + 0.02, top + 0.5), roofing)
    if rail:
        for p, q in zip(sorted(posts), sorted(posts)[1:]):
            if p < gate < q:
                continue
            m.box(((p + q) / 2, y0 + 0.12, B + 0.88), (q - p, 0.07, 0.05), m.jit(trim))
            k = max(1, int((q - p) / 0.17))
            for i in range(1, k):
                m.box((p + (q - p) * i / k, y0 + 0.12, B + 0.46), (0.032, 0.032, 0.8), m.jit(trim, 0.08))
    steps = max(1, math.ceil(B / 0.18))
    for i in range(1, steps):
        h = B - i * B / steps
        m.box((gate, y0 - i * 0.29 + 0.14, h / 2 - 0.2), (1.5, 0.3, h + 0.4), m.jit(DRY, 0.12))


def yard_things(m, x, y):
    """Firewood, a barrel and a bucket. Somebody lives here."""
    for row in range(5):
        for i in range(9 - row % 2):
            c = Vector((x, y + i * 0.2 + (row % 2) * 0.1, 0.12 + row * 0.165))
            m.tube([c - Vector((0.24, 0, 0)), c + Vector((0.24 + m.rng.uniform(-0.05, 0.05), 0, 0))], m.rng.uniform(0.075, 0.098), m.jit(DRY, 0.22), 7)
    with m.made_of(RUSTED):
        m.tube([(x, y - 0.75, 0), (x, y - 0.75, 0.86)], 0.29, m.jit(BLUE), 12)


# ---- the houses in the woods ----

def holt_cabin():
    """A hunter's cabin: one room, a stove, a bed and an empty gun rack."""
    m = Model("HoltCabin", 101)
    h = House(m, 7.4, 5.8, 0.5, 2.55, 0, 0.9)
    h.door("front", 4.9, m.jit(OXIDE), WET, pane=False)
    h.window("front", 1.9, 0.95, 1.2, 1.05, WET, curtain=0.24)
    h.window("left", 2.6, 1.0, 1.0, 0.95, WET, curtain=0.22)
    h.window("back", 2.2, 1.05, 0.9, 0.9, WET)
    h.walls("battens", mix(WET, DRY, 0.25), mix(DRY, WALNUT, 0.35), "boards", WET, rise=1.9)
    h.room(wood=DRY, ceiling=WALNUT)
    with at(m, 0, 0.9):
        m.gable_roof(7.4, 5.8, 3.05, 1.9, mix(OXIDE, TAR, 0.45), WET, eave=0.5, verge=0.42, missing=0.03)
    porch(m, -3.75, 3.75, -3.7, -2.0, 0.5, 2.75, WET, mix(OXIDE, TAR, 0.45), 1.2)
    B, I = 0.5, h.inn
    m.chimney(-2.6, 2.2, 2.9, 5.6)
    with at(m, -2.6, 3.0, B, 0):
        iron_stove(m, 2.55)
    with at(m, 2.75, 2.55, B, 0):
        bed(m, OXIDE)
    with at(m, -0.4, 0.4, B, 0.12):
        table(m, 1.3, 0.8, 0.74, WALNUT)
        m.tube([(0.2, 0.1, 0.76), (0.2, 0.1, 0.86)], 0.045, m.jit(BLUE), 9)
        m.box((-0.3, -0.05, 0.765), (0.3, 0.2, 0.012), m.jit(ENAMEL), rot=(0, 0, 0.3))
    with at(m, -0.5, -0.3, B, 3.3):
        chair(m, WALNUT)
    with at(m, 0.5, 1.15, B, 0.4):
        chair(m, WALNUT)
    with at(m, 0.2, 1.4, B):
        rug(m, 2.0, 1.5, OXIDE, MUSTARD)
    gun_pegs(m, I["back"], 3.75, 1.15, 3)
    antlers(m, I["back"], 3.75, 2.18)
    shelves(m, I["left"], 0.25, 1.2, (0.9, 1.3, 1.7), 0.26)
    picture(m, I["right"], 2.2, 1.6, 0.5, 0.36, SAGE)
    hanging_lamp(m, -0.3, 0.6, B + 2.55, 0.55)
    yard_things(m, -4.3, 0.4)
    return m.finish(sag=0.08, lean=(0.03, 0)), 13.0, 2.0


def marsh_house():
    """Two rooms and a telephone that has been off the hook since Sunday."""
    m = Model("MarshHouse", 103)
    h = House(m, 9.0, 6.0, 0.5, 2.6, 0, 0.6)
    h.door("front", 5.6, m.jit(TEAL))
    h.window("front", 1.8, 0.85, 1.5, 1.25, curtain=0.2, bars=(1, 1))
    h.window("front", 7.6, 0.95, 1.0, 1.1, curtain=0.2)
    h.window("right", 3.0, 0.95, 1.0, 1.1, curtain=0.24)
    h.window("left", 3.0, 0.95, 1.0, 1.1, curtain=0.24)
    h.window("back", 2.0, 1.05, 0.9, 0.95)
    h.window("back", 6.6, 1.05, 0.9, 0.95, curtain=0.2)
    h.walls("clapboard", SAGE, mix(CREAM, SAGE, 0.18), "sheet", BONE, rise=2.2)
    h.room(wood=WALNUT, ceiling=CREAM)
    h.split(-0.6, 2.4, mix(CREAM, MUSTARD, 0.16))
    with at(m, 0, 0.6):
        m.gable_roof(9.0, 6.0, 3.1, 2.2, TAR, BONE, eave=0.42)
    porch(m, -0.6, 3.6, -3.9, -2.4, 0.5, 2.75, BONE, TAR, 1.1)
    B, I = 0.5, h.inn
    m.chimney(3.3, 1.6, 3.2, 6.0)
    with at(m, 2.4, 2.9, B, math.pi * 0.0):
        sofa(m, mix(OXIDE, MUSTARD, 0.4))
    with at(m, 2.4, 1.3, B):
        rug(m, 2.3, 1.7, NAVY, CREAM)
        table(m, 0.95, 0.5, 0.42, WALNUT)
    with at(m, 2.6, -1.72, B, math.pi):
        television(m)
    with at(m, -4.0, 3.0, B, 0):
        fridge(m)
    counter(m, -3.6, -1.7, 2.75, 3.4, 0.88, CREAM, LINO)
    shelves(m, I["back"], 2.35, 3.5, (1.45, 1.8), 0.24, CREAM)
    with at(m, -2.6, 0.2, B, 0.05):
        table(m, 1.2, 0.85, 0.74, mix(LINO, RED, 0.35), metal=True)
        m.box((0.2, 0.1, 0.8), (0.22, 0.15, 0.08), m.jit(BLACK))
    for x, y, t in ((-2.6, -0.65, 3.1), (-3.6, 0.3, -1.6), (-2.5, 1.05, 0.1)):
        with at(m, x, y, B, t):
            chair(m, CREAM)
    picture(m, I["right"], 1.3, 1.6, 0.6, 0.45, BLUE)
    picture(m, I["left"], 1.0, 1.6, 0.36, 0.5, MUSTARD)
    hanging_lamp(m, -2.6, 0.2, B + 2.6, 0.75, RED)
    hanging_lamp(m, 1.9, 0.9, B + 2.6, 0.45, CREAM)
    return m.finish(sag=0.08, lean=(-0.02, 0)), 14.5, 2.2


def kline_house():
    """The biggest house on the county road, painted by somebody with money."""
    m = Model("KlineHouse", 107)
    h = House(m, 10.0, 6.8, 0.55, 2.75, 0, 0.4)
    h.door("front", 5.0, m.jit(OXIDE))
    for a in (1.6, 3.2, 6.9, 8.5):
        h.window("front", a, 0.8, 1.0, 1.4, curtain=0.2)
    for side in ("left", "right"):
        for a in (1.8, 4.9):
            h.window(side, a, 0.9, 1.0, 1.25, curtain=0.22)
    for a in (2.4, 7.6):
        h.window("back", a, 1.0, 1.0, 1.1)
    h.walls("clapboard", BONE, mix(CREAM, BLUE, 0.22), "sheet", ENAMEL, corners=True)
    h.room(wood=WALNUT, ceiling=ENAMEL)
    h.split(1.1, 1.4, mix(CREAM, OXIDE, 0.10), trim=ENAMEL)
    with at(m, 0, 0.4):
        hip_roof(m, 10.0, 6.8, 3.3, 2.3, mix(NAVY, TAR, 0.5), ENAMEL)
    porch(m, -5.1, 5.1, -4.7, -3.0, 0.55, 2.95, ENAMEL, mix(NAVY, TAR, 0.5), 0.0)
    B, I = 0.55, h.inn
    m.chimney(-3.4, 1.8, 3.6, 6.6)
    with at(m, -2.2, 2.75, B):
        sofa(m, TEAL, 2.1)
    with at(m, -2.2, 0.9, B):
        rug(m, 2.6, 1.9, OXIDE, NAVY)
        table(m, 1.0, 0.55, 0.42, WALNUT)
    with at(m, -4.1, -1.6, B, 2.4):
        television(m)
    shelves(m, I["left"], 2.55, 3.75, (0.5, 0.9, 1.3, 1.7), 0.28)
    with at(m, 3.0, 0.4, B):
        table(m, 1.7, 0.95, 0.75, WALNUT)
    for x, y, t in ((2.5, -0.45, 3.1), (3.5, -0.45, 3.2), (2.5, 1.25, 0.1), (3.5, 1.25, -0.1)):
        with at(m, x, y, B, t):
            chair(m, WALNUT)
    counter(m, 1.9, 4.2, 3.0, 3.6, 0.9, ENAMEL, NAVY)
    with at(m, 4.45, 2.2, B, -math.pi / 2):
        fridge(m, CREAM)
    for a, c in ((1.1, SAGE), (5.7, MUSTARD)):
        picture(m, I["back"], a, 1.65, 0.55, 0.7, c)
    hanging_lamp(m, 3.0, 0.4, B + 2.75, 0.8, NAVY)
    hanging_lamp(m, -2.2, 0.8, B + 2.75, 0.5, CREAM)
    return m.finish(sag=0.06), 15.5, 2.3


def lake_cabin():
    """A summer cabin somebody closed up in a hurry."""
    m = Model("LakeCabin", 109)
    h = House(m, 6.6, 5.2, 0.7, 2.45, 0, 0.8)
    h.door("front", 3.3, m.jit(MUSTARD), BONE)
    h.window("front", 1.3, 0.8, 1.2, 1.25, BONE, bars=(1, 1))
    h.window("front", 5.3, 0.8, 1.2, 1.25, BONE, bars=(1, 1))
    h.window("right", 2.6, 0.95, 1.0, 1.0, BONE)
    h.window("back", 4.6, 1.05, 0.9, 0.9, BONE)
    h.walls("clapboard", OXIDE, mix(DRY, CREAM, 0.3), "boards", BONE, rise=1.8, ridge="y")
    h.room(wood=DRY, ceiling=DRY)
    with at(m, 0, 0.8):
        roof(m, 6.6, 5.2, 3.15, 1.8, SAGE, BONE, "y", eave=0.45, missing=0.03)
    porch(m, -3.3, 3.3, -3.8, -1.8, 0.7, 2.85, BONE, SAGE, 0.0)
    B, I = 0.7, h.inn
    with at(m, -2.4, 2.35, B, math.pi / 2):
        bed(m, BLUE, 1.0)
    with at(m, 2.4, 2.75, B, 0):
        iron_stove(m, 2.45)
    with at(m, 1.3, 0.3, B, -0.2):
        table(m, 1.1, 0.75, 0.73, DRY)
    for x, y, t in ((1.2, -0.55, 2.9), (2.3, 0.4, 1.9)):
        with at(m, x, y, B, t):
            chair(m, BLUE)
    shelves(m, I["left"], 0.4, 1.5, (0.8, 1.2, 1.6), 0.25, DRY)
    for i in range(3):  # fishing rods in the corner
        m.tube([(2.95 - i * 0.07, -1.45 + i * 0.05, B), (3.05, -1.55 + i * 0.03, B + 2.1)], [0.013, 0.004], m.jit(WET, 0.3), 5)
    picture(m, I["back"], 1.4, 1.6, 0.7, 0.4, BLUE)
    hanging_lamp(m, 0.2, 0.6, B + 2.45, 0.5, OXIDE)
    keep = Frame((3.3 + 0.05, -0.6, 0), (0, 1, 0))
    with m.made_of(WOOD):  # an upturned canoe against the wall
        for i in range(9):
            t0, t1 = i / 9, (i + 1) / 9
            w0, w1 = 0.42 * math.sin(math.pi * min(max(t0, 0.03), 0.97)) ** 0.6, 0.42 * math.sin(math.pi * min(max(t1, 0.03), 0.97)) ** 0.6
            for s0, s1 in ((-1, -0.55), (-0.55, 0), (0, 0.55), (0.55, 1)):
                q = [keep.pt(4.2 * a - 0.3, 0.75 + s * w, 0.12 + 0.36 * math.sqrt(max(0, 1 - s * s)) * (w / 0.42)) for a, s, w in ((t0, s0, w0), (t1, s0, w1), (t1, s1, w1), (t0, s1, w0))]
                m.poly(q, m.jit(RED, 0.05), smooth=True)
    return m.finish(sag=0.08, lean=(0.04, 0.01)), 13.0, 2.1


# ---- places with a counter ----

def pump(m, colour):
    with m.made_of(ENAMELLED):
        m.box((0, 0, 0.09), (0.86, 0.6, 0.18), m.jit(CONC))
        m.box((0, 0, 0.72), (0.62, 0.42, 1.1), m.jit(colour))
        m.box((0, 0, 1.47), (0.68, 0.46, 0.42), m.jit(ENAMEL))
        m.box((0, 0, 1.70), (0.72, 0.5, 0.05), m.jit(STEEL))
    for s in (-1, 1):
        F = Frame((-s * 0.34, s * -0.23, 0), (s, 0, 0))
        m.fbox(F, 0.07, 0.61, 1.31, 1.63, 0, 0.006, BLACK)
        for r, z in ((0, 1.53), (1, 1.41)):
            for i in range(4):
                m.text(F, str(m.rng.randrange(10)), 0.2 + i * 0.09, z, 0.09, 0.012, ENAMEL)
        m.fbox(F, 0.1, 0.58, 0.95, 1.2, 0, 0.012, m.jit(ENAMEL))
        m.text(F, "REGULAR", 0.34, 1.07, 0.1, 0.02, RED)
    m.tube([(0.34, 0, 1.2), (0.47, 0, 1.0), (0.5, 0, 0.45), (0.42, -0.05, 0.25), (0.37, -0.1, 0.5), (0.35, -0.1, 0.92)], 0.018, BLACK, 7)
    m.box((0.36, -0.1, 0.98), (0.07, 0.05, 0.2), m.jit(STEEL))


def filling_station():
    """Hale's: two pumps, a till, and a garage where nothing has been fixed since the lake went."""
    m = Model("FillingStation", 113)
    h = House(m, 13.0, 6.2, 0.16, 3.1, 0.6, 5.4)
    h.door("front", 1.15, m.jit(RED), ENAMEL, w=1.1)
    h.window("front", 3.75, 0.75, 3.4, 1.65, ENAMEL, bars=(2, 0))
    h.gap("front", 9.6, 0.0, 4.2, 2.75)
    h.lining("front", 7.5, 11.7, 0.0, 2.75, ENAMEL)
    h.window("left", 3.1, 1.2, 1.8, 1.1, ENAMEL, bars=(2, 0))
    h.window("back", 3.0, 1.7, 1.6, 0.8, ENAMEL, bars=(2, 0))
    h.walls("panels", ENAMEL, CREAM, "sheet", ENAMEL, low=RED, split=0.7, corners=False, stone=False)
    h.room(ground=CREAM, checks=mix(OXIDE, BLACK, 0.2), ceiling=ENAMEL)
    h.split(0.2, 6.2, CREAM, trim=ENAMEL)
    h.flat_roof(0.55, ENAMEL, RED, ENAMELLED)
    f, I, B = h.out["front"], h.inn, h.B
    m.fbox(f, 0, 13.0, 3.02, 3.22, 0, 0.07, m.jit(RED, 0.04))
    m.text(f, "HALE'S GAS & GARAGE", 5.2, 3.43, 0.42, 0.02, RED)
    # The roller door is stuck two thirds of the way up.
    for i in range(3):
        m.fbox(f, 7.5, 11.7, 2.2 + i * 0.19, 2.38 + i * 0.19, -0.12, -0.07, m.jit(mix(ENAMEL, STEEL, 0.3), 0.06))
    # Inside: till, shelves, cold drinks, and a map of the county.
    counter(m, -4.7, -2.6, 6.0, 6.6, 1.0, OXIDE, ENAMEL)
    m.box((-4.1, 6.3, B + 1.16), (0.42, 0.4, 0.3), m.jit(STEEL))
    m.box((-4.1, 6.16, B + 1.33), (0.4, 0.14, 0.1), m.jit(BLACK), rot=(0.5, 0, 0))
    shelves(m, I["back"], 0.3, 2.2, (0.5, 1.0, 1.5, 2.0), 0.3, CREAM)
    shelves(m, I["left"], 3.6, 5.5, (0.5, 1.0, 1.5), 0.3, CREAM)
    with at(m, -0.55, 7.7, B):
        with m.made_of(ENAMELLED):
            m.box((0, 0, 0.95), (0.9, 0.7, 1.9), m.jit(RED))
        m.box((0, -0.356, 1.12), (0.76, 0.012, 1.3), rgb("FFE0A8"), mat=GLOW)
        G = Frame((-0.36, -0.365, 0), (1, 0, 0))
        for z in (0.55, 0.88, 1.21, 1.54):
            goods(m, G, 0, 0.72, z, 0.03, (RED, SAGE, OXIDE, MUSTARD), (0.2, 0.26))
        m.text(G, "COLD SODA", 0.36, 1.82, 0.12, 0.012, ENAMEL)
    for y in (3.9, 5.0):  # gondola shelves in the shop
        with at(m, -2.6, y, B):
            F = Frame((-1.0, 0, 0), (1, 0, 0))
            m.box((0, 0, 0.55), (2.0, 0.04, 1.1), m.jit(CREAM))
            for s, G in ((1, F), (-1, Frame((1.0, 0, 0), (-1, 0, 0)))):
                shelves(m, G, 0.03, 1.97, (0.16, 0.5, 0.84), 0.26, CREAM)
    for x, y in ((-3.4, 4.4), (-1.0, 6.2)):
        tube_light(m, x, y, B + 3.1)
    # The garage: a bench, tyres, oil drums, a hoist with nothing on it.
    with at(m, 6.35, 5.6, B, -math.pi / 2):
        table(m, 3.2, 0.7, 0.9, WET)
        m.box((0.6, 0.0, 1.0), (0.5, 0.26, 0.2), m.jit(RED))
    F = I["right"]
    for i in range(9):
        a = 1.0 + i * 0.32
        m.fbox(F, a, a + 0.05, 1.55 - (i % 3) * 0.08, 1.95, 0.02, 0.04, m.jit(STEEL, 0.2))
    for k in range(4):
        ring(m, (0.95, 7.7, B + 0.11 + k * 0.2), (1, 0, 0), (0, 1, 0), 0.27, 0.1, [BLACK], 16, 6)
    for x, y in ((1.0, 6.7), (1.0, 6.05)):
        with m.made_of(RUSTED):
            m.tube([(x, y, B), (x, y, B + 0.88)], 0.29, m.jit(BLUE if y > 6.3 else RED), 12)
    for s in (-1, 1):
        with m.made_of(ENAMELLED):
            m.box((3.8 + s * 0.55, 5.4, B + 0.09), (0.36, 3.6, 0.1), m.jit(MUSTARD))
    tube_light(m, 3.7, 5.4, B + 3.1, (0, 1, 0), 2.2)
    # The canopy with its light.
    for x in (-3.4, 3.0):
        with m.made_of(ENAMELLED):
            m.box((x, -3.6, 2.1), (0.24, 0.24, 4.2), m.jit(ENAMEL))
    with m.made_of(ENAMELLED):
        m.box((-0.2, -3.6, 4.34), (9.4, 4.6, 0.36), m.jit(ENAMEL))
        for y, w in ((-5.92, 9.46), (-1.28, 9.46)):
            m.box((-0.2, y, 4.36), (w, 0.04, 0.2), m.jit(RED))
        for x in (-4.92, 4.52):
            m.box((x, -3.6, 4.36), (0.04, 4.64, 0.2), m.jit(RED))
    for x in (-2.8, -0.2, 2.4):
        m.box((x, -3.6, 4.15), (1.3, 0.5, 0.03), rgb("FFE0A8"), mat=GLOW)
    with m.made_of(CONCRETE):
        m.box((-0.2, -3.6, 0.0), (7.4, 1.3, 0.3), m.jit(CONC))
    for x, c in ((-1.5, RED), (1.1, RED)):
        with at(m, x, -3.6, 0.15):
            pump(m, c)
    # The sign by the road.
    m.tube([(-9.6, -7.4, -0.5), (-9.6, -7.4, 6.2)], 0.11, m.jit(STEEL), 9)
    with m.made_of(ENAMELLED):
        m.box((-9.6, -7.4, 5.5), (0.24, 2.5, 1.5), m.jit(ENAMEL))
        m.box((-9.6, -7.4, 4.35), (0.2, 2.0, 0.62), m.jit(ENAMEL))
    for s in (-1, 1):
        G = Frame((-9.6 + s * 0.12, -7.4 - s * 1.25, 0), (0, s, 0))
        m.fbox(G, 0.0, 2.5, 5.9, 6.25, 0, 0.01, RED)
        m.text(G, "HALE'S", 1.25, 5.42, 0.62, 0.014, RED)
        m.text(G, "GAS", 1.25, 4.98, 0.3, 0.014, NAVY)
        m.text(G, "REG 89.9", 1.25, 4.35, 0.36, 0.0, BLACK)
    for x, y in ((6.0, 1.7), (6.5, 1.3)):
        ring(m, (x, y, 0.12), (1, 0, 0), (0, 1, 0), 0.27, 0.1, [BLACK], 16, 6)
    with at(m, 9.3, 1.2, 0, -0.5):
        booth(m)
    return m.finish(sag=0.03), 24.0, 2.6


def booth(m):
    """A telephone box. The light in it still works."""
    with m.made_of(ENAMELLED):
        m.box((0, 0, 0.05), (0.92, 0.92, 0.14), m.jit(CONC))
        for sx in (-0.42, 0.42):
            for sy in (-0.42, 0.42):
                m.box((sx, sy, 1.15), (0.06, 0.06, 2.2), m.jit(STEEL))
        m.box((0, 0, 2.32), (0.96, 0.96, 0.26), m.jit(BLUE))
        for z in (0.35, 1.05, 2.15):
            for sx in (-0.42, 0.42):
                m.box((sx, 0, z), (0.03, 0.84, 0.05), m.jit(STEEL))
            m.box((0, 0.42, z), (0.84, 0.03, 0.05), m.jit(STEEL))
        m.box((0, 0.4, 0.22), (0.84, 0.03, 0.3), m.jit(STEEL))
        m.box((0, 0.3, 1.3), (0.3, 0.16, 0.5), m.jit(BLACK))
    m.box((0, 0, 2.18), (0.6, 0.6, 0.02), rgb("FFE0A8"), mat=GLOW)
    m.tube([(-0.13, 0.2, 1.2), (-0.13, 0.17, 1.46)], 0.025, BLACK, 6)
    m.tube([(-0.13, 0.2, 1.2), (-0.1, 0.14, 0.95), (0.05, 0.2, 1.02)], 0.008, STEEL, 5)
    for s, F in ((1, Frame((-0.48, -0.482, 0), (1, 0, 0))), (-1, Frame((0.48, 0.482, 0), (-1, 0, 0)))):
        m.text(F, "TELEPHONE", 0.48, 2.32, 0.14, 0.004, ENAMEL)


def diner():
    """Dot's: a dining car that stopped here in 1951."""
    m = Model("Diner", 127)
    h = House(m, 13.2, 5.2, 0.55, 2.35, 0, 2.6)
    h.door("front", 6.6, m.jit(RED), STEEL, w=1.1, h=2.08)
    for a in (1.45, 3.05, 4.65, 8.55, 10.15, 11.75):
        h.window("front", a, 0.86, 1.4, 1.1, STEEL, bars=(0, 0))
    h.window("left", 2.6, 0.86, 1.9, 1.1, STEEL, bars=(1, 0))
    h.window("right", 2.6, 0.86, 1.9, 1.1, STEEL, bars=(1, 0))
    h.walls("panels", mix(STEEL, ENAMEL, 0.62), CREAM, "sheet", STEEL, low=mix(STEEL, ENAMEL, 0.5), split=0.72, corners=False, stone=False)
    h.room(ground=ENAMEL, checks=RED, ceiling=ENAMEL)
    f, I, B = h.out["front"], h.inn, h.B
    for side, L in h.long.items():  # stripes round the car
        for z0, z1, c in ((0.1, 0.2, RED), (0.36, 0.46, RED), (0.6, 0.68, RED), (2.1, 2.2, RED)):
            for a0, a1 in (((0, 6.0), (7.2, L)) if side == "front" else ((0, L),)):
                m.fbox(h.out[side], a0, a1, z0, z1, 0, 0.035, m.jit(c, 0.05))
    # The barrel roof.
    n, x0, x1, half, z0, rise = 10, -6.85, 6.85, 2.85, B + 2.33, 0.95
    ring_ = [(2.6 - half * math.cos(math.pi * i / n), z0 + rise * math.sin(math.pi * i / n)) for i in range(n + 1)]
    with m.made_of(ENAMELLED):
        for (ya, za), (yb, zb) in zip(ring_, ring_[1:]):
            for i in range(8):
                a, b = x0 + (x1 - x0) * i / 8, x0 + (x1 - x0) * (i + 1) / 8
                m.poly([(a, ya, za), (b - 0.012, ya, za), (b - 0.012, yb, zb), (a, yb, zb)], m.jit(mix(STEEL, ENAMEL, 0.45), 0.05), smooth=True)
        for x, flip in ((x0, True), (x1, False)):
            pts = [(x, y, z) for y, z in ring_]
            m.poly(pts[::-1] if not flip else pts, m.jit(RED))
            m.poly(pts if not flip else pts[::-1], m.jit(RED))
        m.box((0, 2.6, z0 - 0.01), (13.6, 5.6, 0.03), m.jit(STEEL))
    # Counter, stools, coffee machine, pies.
    counter(m, -5.4, 3.6, 3.3, 3.9, 1.02, RED, ENAMEL)
    for x in [-5.0 + i * 0.86 for i in range(10)]:
        m.tube([(x, 2.8, B), (x, 2.8, B + 0.68)], 0.035, m.jit(STEEL), 7)
        m.tube([(x, 2.8, B), (x, 2.8, B + 0.03)], 0.2, m.jit(STEEL), 12)
        with m.made_of(CLOTH):
            m.tube([(x, 2.8, B + 0.68), (x, 2.8, B + 0.76)], 0.19, m.jit(RED), 12)
    for x in (-4.4, -1.0, 2.2):
        m.tube([(x, 3.6, B + 1.05), (x, 3.6, B + 1.09)], 0.16, m.jit(ENAMEL), 12)
        with m.made_of(SOIL):
            m.tube([(x, 3.6, B + 1.09), (x, 3.6, B + 1.14)], [0.14, 0.13], m.jit(CURTAIN), 12)
    shelves(m, I["back"], 1.4, 5.4, (1.35, 1.72), 0.26, STEEL)
    counter(m, -5.4, 4.8, 4.62, 5.0, 0.9, mix(STEEL, ENAMEL, 0.5), STEEL)
    for x in (2.4, 3.0):
        with m.made_of(ENAMELLED):
            m.tube([(x, 4.8, B + 0.94), (x, 4.8, B + 1.5), (x, 4.8, B + 1.58)], [0.15, 0.15, 0.05], m.jit(STEEL), 12)
    # Booths under the windows.
    for x in (-5.15, -3.55, -1.95, 1.95, 3.55, 5.15):
        with at(m, x, 0.85, B):
            m.box((0, 0, 0.74), (0.66, 1.15, 0.04), m.jit(ENAMEL))
            m.tube([(0, 0.1, 0), (0, 0.1, 0.72)], 0.045, m.jit(STEEL), 7)
            for s, c in ((-1, RED), (1, MUSTARD)):
                m.tube([(s * 0.12, -0.42, 0.76), (s * 0.12, -0.42, 0.9)], [0.035, 0.022], m.jit(c), 7)
        for s in (-1, 1):
            with m.made_of(CLOTH):
                m.box((x + s * 0.6, 0.85, B + 0.24), (0.42, 1.15, 0.46), m.jit(RED))
                m.box((x + s * 0.78, 0.85, B + 0.66), (0.09, 1.15, 0.94), m.jit(RED))
    with at(m, 5.6, 4.1, B, -math.pi / 2):  # the jukebox
        with m.made_of(WOOD):
            m.box((0, 0, 0.7), (0.85, 0.55, 1.36), m.jit(WALNUT))
        m.box((0, -0.28, 0.95), (0.66, 0.012, 0.5), AMBER, mat=GLOW)
        m.box((0, -0.28, 0.42), (0.6, 0.012, 0.4), m.jit(MUSTARD))
    for x in (-4.4, -1.5, 1.5, 4.4):
        hanging_lamp(m, x, 1.6, B + 2.35, 0.3, RED)
    # The sign on the roof.
    G = Frame((-2.2, 1.0, z0 + 0.55), (1, 0, 0))
    for a in (0.3, 4.1):
        m.tube([G.pt(a, -0.2, -0.05), G.pt(a, 1.3, -0.05)], 0.035, m.jit(STEEL), 6)
        m.tube([G.pt(a, 1.1, -0.05), G.pt(a, 0.1, -1.1)], 0.025, m.jit(STEEL), 6)
    m.fbox(G, 0, 4.4, 0.18, 1.38, 0, 0.12, m.jit(RED))
    curve = [("DOT'S", 1.22, 0.78, 0.72), ("DINER", 3.28, 0.76, 0.56)]
    for words, a, z, size in curve:
        glow_text(m, G, words, a, z, size, 0.135, rgb("FFD9A0"))
    # Steps to the door, and somewhere to put a cigarette.
    with m.made_of(CONCRETE):
        for i in range(3):
            m.box((0, -0.45 - i * 0.3, (0.55 - i * 0.18) / 2 - 0.1), (1.9, 0.9 if i == 0 else 0.3, 0.55 - i * 0.18 + 0.2), m.jit(CONC, 0.05))
    for s in (-1, 1):
        m.tube([(s * 0.9, -1.2, 0), (s * 0.9, -1.2, 0.95), (s * 0.9, -0.1, 1.45)], 0.02, m.jit(STEEL), 6)
    # A sign for people who drive past.
    m.tube([(9.8, -7.2, -0.5), (9.8, -7.2, 4.9)], 0.09, m.jit(STEEL), 9)
    with m.made_of(ENAMELLED):
        m.box((9.8, -7.2, 4.4), (0.2, 2.2, 1.2), m.jit(RED))
    for s in (-1, 1):
        S = Frame((9.8 + s * 0.1, -7.2 - s * 1.1, 0), (0, s, 0))
        glow_text(m, S, "EAT", 1.1, 4.42, 0.85, 0.02, rgb("FFD9A0"))
    return m.finish(sag=0.02), 21.0, 2.4


def glow_text(m, F, words, a, z, size, d, colour):
    """Letters that are lamps."""
    before = len(m.m)
    m.text(F, words, a, z, size, d, colour, thick=0.02)
    for i in range(before, len(m.m)):
        m.m[i] = GLOW


# ---- the county's own ----

def sheriff():
    """Two desks and one cell."""
    m = Model("Sheriff", 131)
    h = House(m, 11.0, 7.0, 0.35, 3.0, 0, 1.6)
    h.door("front", 5.5, m.jit(NAVY), ENAMEL)
    for a in (1.7, 3.5, 7.5, 9.3):
        h.window("front", a, 0.95, 1.1, 1.35, ENAMEL)
    h.window("left", 2.2, 0.95, 1.1, 1.35, ENAMEL)
    h.window("right", 5.4, 1.75, 0.8, 0.6, ENAMEL, bars=(4, 0))
    h.window("back", 8.0, 1.1, 1.1, 1.1, ENAMEL)
    h.walls("bricks", PALE_BRICK, mix(CREAM, SAGE, 0.25), "sheet", ENAMEL, corners=False, stone=False)
    h.room(ground=LINO, checks=mix(LINO, OLIVE, 0.5), ceiling=ENAMEL)
    h.flat_roof(0.7, PALE_BRICK)
    f, I, B = h.out["front"], h.inn, h.B
    with m.made_of(CONCRETE):
        m.fbox(f, 3.6, 7.4, 2.45, 2.62, 0, 1.5, m.jit(CONC))
        for a in (3.8, 7.2):
            m.tube([f.pt(a, -0.35, 1.35), f.pt(a, 2.45, 1.35)], 0.09, m.jit(ENAMEL), 9)
        m.fbox(f, 3.4, 7.6, -0.5, -0.01, 0, 1.6, m.jit(CONC))
        m.fbox(f, 4.2, 6.8, -0.5, -0.18, 1.6, 1.95, m.jit(CONC))
    m.fbox(f, 3.4, 7.6, 3.02, 3.5, 0, 0.05, m.jit(ENAMEL))
    m.text(f, "SHERIFF  ·  PELL COUNTY", 5.5, 3.26, 0.3, 0.056, NAVY)
    # Flag.
    m.tube([(-7.6, -5.2, -0.4), (-7.6, -5.2, 7.4)], [0.06, 0.035], m.jit(ENAMEL), 8)
    with m.made_of(CLOTH):
        for i in range(8):
            a0, a1 = i * 0.2, (i + 1) * 0.2
            s0, s1 = 0.10 * math.sin(i * 1.1) - a0 * 0.35, 0.10 * math.sin((i + 1) * 1.1) - a1 * 0.35
            both(m, [(-7.56 + a0, -5.2 + s0 * 0.4, 6.25 + s0), (-7.56 + a1, -5.2 + s1 * 0.4, 6.25 + s1),
                     (-7.56 + a1, -5.2 + s1 * 0.4, 7.25 + s1), (-7.56 + a0, -5.2 + s0 * 0.4, 7.25 + s0)], m.jit(NAVY if i < 3 else ENAMEL, 0.05))
    # The cell, at the back on the right.
    cx0, cy0 = 2.2, 2.2
    for k in range(17):
        m.tube([(cx0, cy0 + k * 0.165, B), (cx0, cy0 + k * 0.165, B + 3.0)], 0.014, m.jit(STEEL), 5)
    for k in range(19):
        x = cx0 + k * 0.165
        if not 0.5 < x - cx0 < 1.4:
            m.tube([(x, cy0, B), (x, cy0, B + 3.0)], 0.014, m.jit(STEEL), 5)
    for z in (0.1, 1.1, 2.15, 2.9):
        m.box((cx0, cy0 + 1.35, B + z), (0.03, 2.7, 0.05), m.jit(STEEL))
        for a, b in ((0, 0.5), (1.4, 3.1)) if z < 2 else ((0, 3.1),):
            m.box((cx0 + (a + b) / 2, cy0, B + z), (b - a, 0.03, 0.05), m.jit(STEEL))
    with at(m, 4.75, 3.7, B):
        bed(m, SAGE, 0.8)
    # Desks, a radio, the gun rack, the board.
    for x, y, t in ((-3.2, 0.8, 0.0), (-0.3, 1.4, 0.15)):
        with at(m, x, y, B, t):
            with m.made_of(ENAMELLED):
                m.box((0, 0, 0.74), (1.5, 0.78, 0.04), m.jit(OLIVE))
                for s in (-0.52, 0.52):
                    m.box((s, 0, 0.36), (0.42, 0.7, 0.72), m.jit(OLIVE))
            m.box((-0.35, -0.05, 0.84), (0.4, 0.34, 0.15), m.jit(BLACK), taper=0.8)
            m.box((0.3, 0.05, 0.77), (0.32, 0.23, 0.03), m.jit(ENAMEL), rot=(0, 0, 0.2))
            m.tube([(0.6, 0.2, 0.76), (0.6, 0.2, 0.86)], 0.04, m.jit(RED), 8)
        with at(m, x, y + 0.75, B, t + 0.3):
            chair(m, WALNUT)
    gun_pegs(m, I["back"], 1.4, 1.0, 4)
    m.fbox(I["back"], 3.0, 5.2, 1.0, 2.2, 0, 0.03, m.jit(CURTAIN))
    for i in range(9):
        a, z = 3.1 + (i % 5) * 0.41, 1.1 + (i // 5) * 0.52
        m.fbox(I["back"], a, a + 0.27, z, z + 0.38, 0.03, 0.036, m.jit(ENAMEL, 0.1), a_top=(a + m.rng.uniform(-0.02, 0.02), a + 0.27))
        m.fbox(I["back"], a + 0.06, a + 0.21, z + 0.1, z + 0.26, 0.036, 0.04, m.jit(STONE, 0.2))
        m.text(I["back"], "MISSING", a + 0.135, z + 0.32, 0.055, 0.042, RED)
    with m.made_of(ENAMELLED):
        for i in range(3):
            m.box((-4.95, 2.6 + i * 0.5, B + 0.66), (0.6, 0.48, 1.32), m.jit(OLIVE))
    with at(m, 1.4, -1.1, B, math.pi):
        for i in range(3):
            m.box((0, -0.12 + i * 0.13, 0.44), (1.7, 0.115, 0.04), m.jit(WALNUT))
        for s in (-0.75, 0.75):
            m.box((s, 0, 0.21), (0.06, 0.4, 0.42), m.jit(STEEL))
    for x in (-3.2, 0.4):
        tube_light(m, x, 1.6, B + 3.0)
    return m.finish(sag=0.02), 19.0, 2.4


def school():
    """Pell Lake School. Shut since the nose bleeds."""
    m = Model("School", 137)
    W, D, B, H = 34.0, 10.0, 0.5, 3.7
    x, y = W / 2, D / 2
    m.core(-x, x, -y, y, -0.2, B + H)
    F = {"front": Frame((-x, -y, B), (1, 0, 0)), "right": Frame((x, -y, B), (0, 1, 0)),
         "back": Frame((x, y, B), (-1, 0, 0)), "left": Frame((-x, y, B), (0, -1, 0))}
    spots = [a for a in [1.9 + i * 2.75 for i in range(12)] if abs(a - W / 2) > 3.2]
    holes = [(a - 1.0, a + 1.0, 0.9, 2.9) for a in spots]
    back = [(a - 1.0, a + 1.0, 0.9, 2.9) for a in [1.9 + i * 2.75 for i in range(12)]]
    for side, L, h in (("front", W, holes), ("right", D, ()), ("back", W, back), ("left", D, ())):
        f = F[side]
        sheet(m, f, L, 0, H + 0.6, PALE_BRICK, h, BRICKS, 0.03, 1.6, 0.05)
        sheet(m, Frame(f.o - Vector((0, 0, B)), f.u), L, -0.8, B, CONC, (), CONCRETE, 0.08)
        with m.made_of(CONCRETE):
            m.fbox(f, -0.1, L + 0.1, H + 0.6, H + 0.72, -0.3, 0.12, m.jit(CONC, 0.05))
            m.fbox(f, -0.02, L + 0.02, 3.0, 3.16, 0.0, 0.07, m.jit(CONC, 0.05))
    for f, places in ((F["front"], spots), (F["back"], [1.9 + i * 2.75 for i in range(12)])):
        for i, a in enumerate(places):
            lit = f is F["front"] and i == 7
            m.window(f, a, 1.9, 1.86, 1.9, ENAMEL, lit=lit, bars=(2, 2), curtain=0)
    floor(m, -x + 0.1, x - 0.1, -y + 0.1, y - 0.1, B + H + 0.03, mix(TAR, STONE, 0.3), tile=2.0, kind=CONCRETE)
    # The entrance, with a gable and a bell nobody rings.
    g = House(m, 5.6, 2.6, B, 4.3, 0, -y - 1.2)
    f = g.out["front"]
    for side in ("front", "left", "right"):
        sheet(m, g.out[side], g.long[side], 0, 4.3, PALE_BRICK, [(1.7, 3.9, 0, 2.7)] if side == "front" else (), BRICKS, 0.03, 1.4, 0.05)
        sheet(m, Frame(g.out[side].o - Vector((0, 0, B)), g.out[side].u), g.long[side], -0.8, B, CONC, (), CONCRETE, 0.08)
    m.fbox(f, 1.7, 3.9, 0, 2.7, -0.4, -0.3, BLACK, GLASS)
    for a in (2.25, 3.35):
        m.door(Frame(f.pt(0, 0, -0.3), f.u), a, 0.02, m.jit(NAVY), ENAMEL, w=0.98, h=2.3, pane=False)
    both(m, [f.pt(0, 4.3, 0.03), f.pt(5.6, 4.3, 0.03), f.pt(2.8, 5.7, 0.03)], m.jit(ENAMEL))
    with at(m, 0, -y - 1.2):
        roof(m, 5.6, 2.6, B + 4.3, 1.4, TAR, ENAMEL, "y", eave=0.35)
    m.fbox(f, 0.35, 5.25, 3.1, 3.75, 0.03, 0.07, m.jit(ENAMEL))
    m.text(f, "PELL LAKE SCHOOL", 2.8, 3.43, 0.42, 0.075, NAVY)
    m.text(f, "1938", 2.8, 4.75, 0.34, 0.04, NAVY)
    stoop(m, 0, -y - 2.5, B, 3.2, CONC, 1.3)
    with m.made_of(ENAMELLED):  # the hand-painted board out front
        m.box((-9.0, -y - 5.2, 1.5), (2.6, 0.12, 1.2), m.jit(ENAMEL))
    for s in (-1.1, 1.1):
        m.box((-9.0 + s, -y - 5.2, 0.5), (0.1, 0.1, 1.8), m.jit(WET))
    G = Frame((-10.3, -y - 5.27, 0), (1, 0, 0))
    for words, z, size in (("NO SCHOOL", 1.85, 0.3), ("UNTIL FURTHER", 1.5, 0.22), ("NOTICE", 1.2, 0.22)):
        m.text(G, words, 1.3, z, size, 0.006, BLACK, wobble=0.01)
    # Swings.
    for s in (-1, 1):
        for t in (-0.7, 0.7):
            m.tube([(9.5 + s * 1.9, -y - 4.4 + t, -0.2), (9.5 + s * 1.9, -y - 4.4, 2.5)], 0.035, m.jit(RED), 6)
    m.tube([(7.5, -y - 4.4, 2.5), (11.5, -y - 4.4, 2.5)], 0.04, m.jit(RED), 7)
    for c, swing in ((8.6, 0.0), (10.3, 0.16)):
        for s in (-0.24, 0.24):
            m.tube([(c + s, -y - 4.4, 2.48), (c + s, -y - 4.4 + swing * 2, 0.55)], 0.008, m.jit(STEEL), 4)
        m.box((c, -y - 4.4 + swing * 2, 0.53), (0.55, 0.2, 0.035), m.jit(WET))
    return m.finish(sag=0.0), 40.0, 3.0


def trailer(name, seed, high, low, awning):
    def build():
        m = Model(name, seed)
        W, D, B, H = 12.2, 3.1, 0.75, 2.35
        x, y = W / 2, D / 2
        m.core(-x, x, -y, y, B - 0.1, B + H)
        F = {"front": Frame((-x, -y, B), (1, 0, 0)), "right": Frame((x, -y, B), (0, 1, 0)),
             "back": Frame((x, y, B), (-1, 0, 0)), "left": Frame((-x, y, B), (0, -1, 0))}
        for side, L in (("front", W), ("right", D), ("back", W), ("left", D)):
            f = F[side]
            with m.made_of(ENAMELLED):
                rows = 13
                for r in range(rows):
                    z0, z1 = H * r / rows, H * (r + 1) / rows
                    c = low if r < 5 else high
                    a = 0.0
                    while a < L - 0.01:
                        b = min(a + 3.05, L)
                        m.fbox(f, a, b - 0.006, z0, z1 - 0.004, 0, 0.03, m.jit(c, 0.04), d1_top=0.012)
                        a = b
                m.fbox(f, 0, L, H * 5 / rows - 0.03, H * 5 / rows + 0.03, 0.0, 0.045, m.jit(ENAMEL))
            with m.made_of(WOOD):
                a = 0.0
                while a < L - 0.02:
                    b = min(a + 0.62, L)
                    if m.rng.random() > 0.06:
                        m.fbox(f, a, b - 0.02, -B - 0.05, -0.02, -0.08, -0.04, m.jit(mix(high, STONE, 0.5), 0.1))
                    a = b
        for a, w, lit in ((1.5, 1.5, True), (4.0, 0.9, m.rng.random() < 0.6), (8.4, 1.3, m.rng.random() < 0.7), (10.7, 0.9, False)):
            m.window(F["front"], a, 1.45, w, 0.85, ENAMEL, lit=lit, bars=(1, 0), curtain=0.25)
        m.window(F["left"], 1.55, 1.45, 1.6, 0.8, ENAMEL, lit=True, bars=(1, 0), curtain=0.2)
        for a in (2.0, 6.0, 9.6):
            m.window(F["back"], a, 1.5, 0.9, 0.7, ENAMEL, lit=False, bars=(1, 0), curtain=0.2)
        m.door(F["front"], 6.2, 0.04, m.jit(ENAMEL), high, w=0.86, h=1.95)
        with m.made_of(ENAMELLED):
            for s in (-1, 1):
                m.hexa([(-x - 0.12, s * (y + 0.12), B + H - 0.02), (x + 0.12, s * (y + 0.12), B + H - 0.02), (x + 0.12, 0, B + H - 0.02), (-x - 0.12, 0, B + H - 0.02),
                        (-x - 0.12, s * (y + 0.12), B + H + 0.06), (x + 0.12, s * (y + 0.12), B + H + 0.06), (x + 0.12, 0, B + H + 0.26), (-x - 0.12, 0, B + H + 0.26)]
                       if s < 0 else
                       [(-x - 0.12, 0, B + H - 0.02), (x + 0.12, 0, B + H - 0.02), (x + 0.12, y + 0.12, B + H - 0.02), (-x - 0.12, y + 0.12, B + H - 0.02),
                        (-x - 0.12, 0, B + H + 0.26), (x + 0.12, 0, B + H + 0.26), (x + 0.12, y + 0.12, B + H + 0.06), (-x - 0.12, y + 0.12, B + H + 0.06)], m.jit(mix(STEEL, ENAMEL, 0.4)))
        # Steps, a deck and a tin roof over it.
        dx = -x + 6.2
        m.planks(dx - 1.3, dx + 1.3, -y - 1.6, -y - 0.03, B - 0.03, DRY, along="y", width=0.15)
        for px in (dx - 1.2, dx + 1.2):
            m.box((px, -y - 1.5, 1.35), (0.09, 0.09, 2.75), m.jit(DRY))
            m.box((px, -y - 0.8, B + 0.85), (0.05, 1.5, 0.07), m.jit(DRY))
        for i in range(3):
            m.box((dx, -y - 1.72 - i * 0.28, B - 0.17 - i * 0.18), (1.1, 0.29, 0.05), m.jit(DRY, 0.15))
        for i in range(3):
            corrugated(m, (dx - 1.45 + i * 0.95, -y - 1.75, 2.72), (0.98, 0, 0), (0, 1.75, 0.3), awning, 8, 3, 0.35)
        with m.made_of(ENAMELLED):  # gas for the kitchen
            m.tube([(-x - 0.5, -0.4, 0.35), (-x - 0.5, -0.4, 1.15), (-x - 0.5, -0.4, 1.28)], [0.19, 0.19, 0.06], m.jit(ENAMEL), 12)
            m.tube([(-x - 0.5, 0.1, 0.35), (-x - 0.5, 0.1, 1.15), (-x - 0.5, 0.1, 1.28)], [0.19, 0.19, 0.06], m.jit(ENAMEL), 12)
        m.box((-x - 0.5, -0.15, 0.16), (0.5, 1.0, 0.36), m.jit(CONC))
        ax = x - 1.5
        m.tube([(ax, y - 0.3, B + H), (ax, y - 0.3, B + H + 2.2)], 0.015, STEEL, 5)
        for i in range(5):
            m.tube([(ax - 0.5 + i * 0.02, y - 0.6 + i * 0.16, B + H + 2.0), (ax + 0.5 - i * 0.05, y - 0.6 + i * 0.16, B + H + 2.0)], 0.006, STEEL, 4)
        for i, c in enumerate((RED, SAGE)):
            with at(m, x - 3.2 + i * 1.1, -y - 1.5, 0, 0.3 - i * 0.7):
                m.box((0, 0, 0.4), (0.5, 0.48, 0.03), m.jit(c), rot=(0.08, 0, 0))
                m.box((0, 0.27, 0.68), (0.5, 0.03, 0.55), m.jit(c), rot=(-0.3, 0, 0))
                for sx in (-0.24, 0.24):
                    m.tube([(sx, -0.25, 0), (sx, 0.2, 0.6)], 0.012, STEEL, 5)
                    m.tube([(sx, 0.25, 0), (sx, -0.22, 0.6)], 0.012, STEEL, 5)
        return m.finish(sag=0.03, dirt_height=0.6), 15.0, 1.9
    return build


# ---- water ----

@out_of(ENAMELLED)
def pipe(m, points, r, colour, flanges=True):
    m.tube(points, r, m.jit(colour, 0.04), 14)
    if flanges:
        for p, q in ((points[0], points[1]), (points[-1], points[-2])):
            p, d = Vector(p), (Vector(q) - Vector(p)).normalized()
            m.tube([p, p + d * 0.09], r * 1.28, m.jit(colour, 0.08), 14)


def pump_station():
    """Where they let the lake out. Someone has to have turned the wheel."""
    m = Model("PumpStation", 139)
    h = House(m, 10.0, 6.6, 0.3, 3.45, 0, 2.6)
    h.door("front", 2.6, m.jit(OLIVE), STEEL, w=1.2, h=2.3, pane=False)
    for a in (5.2, 8.0):
        h.window("front", a, 1.61, 1.8, 1.15, STEEL, bars=(4, 1))
    h.window("left", 3.3, 1.61, 1.8, 1.15, STEEL, bars=(4, 1))
    h.window("right", 3.3, 1.61, 1.8, 1.15, STEEL, bars=(4, 1))
    h.walls("blocks", mix(CONC, CREAM, 0.35), mix(ENAMEL, SAGE, 0.35), "sheet", STEEL, low=mix(CONC, OLIVE, 0.35), split=1.15, corners=False, stone=False)
    h.room(ground=CONC, ceiling=CONC)
    h.flat_roof(0.45, mix(CONC, CREAM, 0.35), CONC, CONCRETE)
    f, B = h.out["front"], h.B
    m.fbox(f, 3.9, 9.6, 2.95, 3.35, 0.03, 0.06, m.jit(ENAMEL))
    m.text(f, "TRI-VALLEY WATER  ·  STATION 1", 6.75, 3.15, 0.26, 0.065, NAVY)
    m.fbox(f, 0.6, 1.6, 1.2, 2.0, 0.03, 0.05, m.jit(MUSTARD))
    for words, z, s in (("DANGER", 1.8, 0.18), ("DEEP WATER", 1.55, 0.13), ("KEEP OUT", 1.34, 0.13)):
        m.text(f, words, 1.1, z, s, 0.055, BLACK)
    # Three pumps inside, on their beds.
    for i, x in enumerate((-1.6, 0.9, 3.4)):
        with m.made_of(CONCRETE):
            m.box((x, 3.6, B + 0.16), (1.2, 2.4, 0.32), m.jit(CONC))
        with m.made_of(ENAMELLED):
            m.tube([(x, 3.0, B + 0.8), (x, 4.0, B + 0.8)], 0.42, m.jit(TEAL, 0.05), 16)
            m.tube([(x, 2.6, B + 0.8), (x, 3.0, B + 0.8)], 0.2, m.jit(STEEL), 10)
            m.box((x, 3.5, B + 0.4), (0.7, 0.8, 0.3), m.jit(TEAL))
        pipe(m, [(x, 4.1, B + 0.8), (x, 4.7, B + 0.8), (x, 4.95, B + 1.05), (x, 4.95, B + 3.4)], 0.2, TEAL)
        ring(m, (x, 4.6, B + 1.42), (1, 0, 0), (0, 1, 0), 0.2, 0.018, [RED], 14, 5)
        m.tube([(x, 4.6, B + 1.0), (x, 4.6, B + 1.42)], 0.02, m.jit(STEEL), 5)
    with at(m, -4.45, 2.0, B, math.pi / 2):
        with m.made_of(ENAMELLED):
            m.box((0, 0, 1.0), (2.2, 0.5, 2.0), m.jit(OLIVE))
        for i in range(6):
            m.tube([(-0.85 + i * 0.34, -0.26, 1.55), (-0.85 + i * 0.34, -0.275, 1.55)], 0.1, m.jit(ENAMEL), 12)
            m.box((-0.85 + i * 0.34, -0.26, 1.2), (0.05, 0.03, 0.05), AMBER if i % 3 else RED, mat=GLOW if i % 3 else PAINTED)
            m.box((-0.85 + i * 0.34, -0.28, 0.95), (0.03, 0.08, 0.16), m.jit(BLACK), rot=(0.4 * (-1) ** i, 0, 0))
    with at(m, -3.3, 5.1, B, 0.1):
        table(m, 1.4, 0.7, 0.75, STEEL, metal=True)
        m.box((0, 0, 0.79), (0.4, 0.3, 0.04), m.jit(CURTAIN))
    for x in (-2.4, 2.0):
        tube_light(m, x, 2.4, B + 3.45, (1, 0, 0), 1.6)
    # The mains come out at the side and dive into the hill.
    for y in (0.6, 2.2, 3.8):
        pipe(m, [(5.0, y, 1.1), (7.6, y, 1.1), (8.3, y, 0.75), (9.4, y, -0.9)], 0.42, OLIVE)
        with m.made_of(CONCRETE):
            m.box((6.6, y, 0.25), (0.5, 1.1, 1.1), m.jit(CONC))
        ring(m, (7.1, y, 2.0), (1, 0, 0), (0, 1, 0), 0.34, 0.025, [RED], 16, 5)
        m.tube([(7.1, y, 1.4), (7.1, y, 2.0)], 0.035, m.jit(STEEL), 6)
        m.box((7.1, y, 1.56), (0.3, 0.3, 0.24), m.jit(OLIVE))
    return m.finish(sag=0.0), 19.0, 2.4


GALLERY, GALLERY_DOORS = -12.2, (-31.5, 31.5)  # the floor of the galleries in the dam, and the two ways in from the lakebed: see dam_tunnels in places.py


def dam():
    """Pell Lake Dam, 1931. The crest is at z = 0 and the front looks down the gorge."""
    m = Model("Dam", 149)
    L, piers = 154.0, 22
    step = L / piers
    CON = mix(CONC, STONE, 0.15)
    levels = [0.0, -2.5, -6.0, -10.0, -14.5, -19.0, -25.5]
    gates = (9, 10, 11, 12)
    before, m.whole = m.whole, (1, 0, 0)
    with m.made_of(CONCRETE):
        for i in range(piers):
            a, b = -L / 2 + i * step, -L / 2 + (i + 1) * step - 0.05
            shade = m.jit(CON, 0.07)
            gate = i in gates
            top = -3.2 if gate else 0.0
            out = [2.4 + max(0.0, -z - 1.0) * 0.62 for z in levels]
            zs = [top] + [z for z in levels if z < top]
            fy = [2.4 + max(0.0, -z - 1.0) * 0.62 for z in zs]
            for (z0, y0), (z1, y1) in zip(zip(zs, fy), zip(zs[1:], fy[1:])):
                stain = mix(shade, mix(TAR, WEED, 0.5), m.rng.uniform(0.0, 0.35 if not gate else 0.6))
                for k in range(3):
                    c, d = a + (b - a) * k / 3, a + (b - a) * (k + 1) / 3
                    m.poly([(c, -y1, z1), (d, -y1, z1), (d, -y0, z0), (c, -y0, z0)], m.jit(stain, 0.05))
                    lake = m.jit(mix(shade, WEED, 0.35 if z0 < -2 else 0.05), 0.05)
                    hole = next((x for x in GALLERY_DOORS if c < x - 0.75 and x + 0.75 < d and z1 < GALLERY < z0), None)
                    parts = [(c, d, z1, z0)] if hole is None else [(c, hole - 0.75, z1, z0), (hole + 0.75, d, z1, z0), (hole - 0.75, hole + 0.75, z1, GALLERY), (hole - 0.75, hole + 0.75, GALLERY + 2.2, z0)]
                    for x0, x1, low, high in parts:
                        if high - low > 0.02:
                            m.poly([(x1, 2.4, low), (x0, 2.4, low), (x0, 2.4, high), (x1, 2.4, high)], lake)
                # Dark between the piers, so that nobody sees through the joints. Deep down it stays open in the middle, where the galleries run.
                for x in (a, b):
                    if z0 > -5.0:
                        m.poly([(x, -y1, z1), (x, -y0, z0), (x, 2.4, z0), (x, 2.4, z1)], TAR)
                    else:
                        m.poly([(x, -y1, z1), (x, -y0, z0), (x, -5.5, z0), (x, -5.5, z1)], TAR)
                        m.poly([(x, 0.0, z1), (x, 0.0, z0), (x, 2.4, z0), (x, 2.4, z1)], TAR)
            m.poly([(a, -fy[0], top), (b, -fy[0], top), (b, 2.4, top), (a, 2.4, top)], m.jit(CON, 0.05))
            if gate:  # steel gates between piers, shut much too late
                m.box((a + 0.45, -0.6, -1.6), (0.9, 4.6, 3.3), m.jit(CON, 0.05))
                if i == gates[-1]:
                    m.box((b + 0.35, -0.6, -1.6), (0.9, 4.6, 3.3), m.jit(CON, 0.05))
                with m.made_of(RUSTED):
                    m.box(((a + b) / 2 + 0.4, 0.6, -1.9), (b - a - 0.7, 0.18, 2.7), m.jit(OLIVE, 0.1))
                    for z in (-2.9, -2.1, -1.3):
                        m.box(((a + b) / 2 + 0.4, 0.44, z), (b - a - 0.7, 0.16, 0.14), m.jit(OLIVE, 0.12))
                m.box(((a + b) / 2, 0.0, -0.16), (b - a + 0.06, 4.4, 0.32), m.jit(CON, 0.05))
            # The road along the top, with a wall on both sides.
            for s, y in ((-1, -2.25), (1, 2.25)):
                m.box(((a + b) / 2, y, 0.5), (b - a, 0.28, 1.0), m.jit(CON, 0.05))
                m.box(((a + b) / 2, y, 1.04), (b - a + 0.04, 0.4, 0.1), m.jit(CON, 0.05))
    m.whole = before
    for i in range(0, piers + 1, 3):
        x = -L / 2 + i * step
        x = min(max(x, -L / 2 + 0.4), L / 2 - 0.4)
        m.tube([(x, 2.25, 1.05), (x, 2.25, 4.3), (x, 1.9, 4.7), (x, 1.2, 4.75)], 0.05, m.jit(STEEL), 7)
        with m.made_of(ENAMELLED):
            m.tube([(x, 1.1, 4.78), (x, 1.1, 4.66)], [0.1, 0.24], m.jit(SAGE), 10)
        m.tube([(x, 1.1, 4.7), (x, 1.1, 4.6)], [0.09, 0.05], AMBER, 8, mat=GLOW)
    # The gate house over the middle: four winding wheels and a view of what is missing.
    with at(m, 0, 0):
        g = House(m, 7.0, 3.6, 3.0, 2.6, step * 0, 0.0)
        for px in (-3.2, 3.2):
            for py in (-1.95, 1.95):
                with m.made_of(CONCRETE):
                    m.box((px, py, 1.45), (0.55, 0.45, 3.1), m.jit(CON))
        sheet_side = {"front": 3, "back": 3, "left": 1, "right": 1}
        for side, n in sheet_side.items():
            L2 = g.long[side]
            for k in range(n):
                g.window(side, L2 * (k + 0.5) / n, 0.9, 1.2, 1.1, STEEL, bars=(1, 1))
        g.walls("bricks", PALE_BRICK, CREAM, "sheet", STEEL, corners=False, stone=False, foot=False)
        g.room(ground=CONC, ceiling=CREAM)
        g.flat_roof(0.35, PALE_BRICK)
        m.box((0, 0, 2.72), (7.1, 3.7, 0.12), m.jit(CON))
        m.tube([(0, 0, 5.5), (0, 0, 5.35)], 0.12, AMBER, 9, mat=GLOW)
        G = g.out["front"]
        m.fbox(G, 1.4, 5.6, 2.15, 2.5, 0.0, 0.05, m.jit(CONC))
        m.text(G, "PELL LAKE DAM 1931", 3.5, 2.32, 0.28, 0.055, BLACK)
    # How high the lake used to be, on the water side: numbers down a wall that has no water at it.
    N = Frame((22.0, 2.42, -9.0), (-1, 0, 0))
    for i in range(18):
        m.fbox(N, 0, 0.5 if i % 2 == 0 else 0.28, i * 0.5, i * 0.5 + 0.08, 0, 0.02, ENAMEL)
        if i % 2 == 0:
            m.text(N, str(40 + i // 2), 0.85, i * 0.5 + 0.04, 0.4, 0.02, ENAMEL)
    return m.finish(sag=0.0, ground=False, rays=8, reach=3.0), 95.0, -6.0


def water_tower():
    """You can see it from anywhere, which is why children paint on it."""
    m = Model("WaterTower", 151)
    legs = [(sx, sy) for sx in (-1, 1) for sy in (-1, 1)]
    foot, top, h = 3.4, 2.2, 14.0
    for sx, sy in legs:
        with m.made_of(ENAMELLED):
            m.tube([(sx * foot, sy * foot, -0.3), (sx * top, sy * top, h)], 0.17, m.jit(SAGE), 8)
        with m.made_of(CONCRETE):
            m.box((sx * foot, sy * foot, 0.05), (1.0, 1.0, 0.7), m.jit(CONC))
    def leg(k, z):
        w = foot + (top - foot) * z / h
        return Vector((legs[k][0] * w, legs[k][1] * w, z))
    for a, b in ((0, 1), (1, 3), (3, 2), (2, 0)):
        for z0, z1 in ((0.6, 4.8), (4.8, 9.2), (9.2, 13.4)):
            m.tube([leg(a, z0), leg(b, z1)], 0.022, m.jit(STEEL), 5)
            m.tube([leg(b, z0), leg(a, z1)], 0.022, m.jit(STEEL), 5)
            m.tube([leg(a, z1), leg(b, z1)], 0.06, m.jit(SAGE), 6)
    n, r, base, wall = 28, 3.5, h + 0.9, 4.6
    with m.made_of(ENAMELLED):
        rings = [(0.35, base - 1.5), (1.6, base - 1.15), (2.7, base - 0.55), (r, base + 0.1), (r, base + wall * 0.33), (r, base + wall * 0.66), (r, base + wall), (r + 0.18, base + wall + 0.02), (0.25, base + wall + 1.7)]
        for (r0, z0), (r1, z1) in zip(rings, rings[1:]):
            for i in range(n):
                t0, t1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
                colour = mix(ENAMEL, SAGE, 0.45)
                rusty = m.rng.random() < 0.10
                m.poly([(r0 * math.cos(t0), r0 * math.sin(t0), z0), (r0 * math.cos(t1), r0 * math.sin(t1), z0),
                        (r1 * math.cos(t1), r1 * math.sin(t1), z1), (r1 * math.cos(t0), r1 * math.sin(t0), z1)], mix(m.jit(colour, 0.04), RUST, 0.45 if rusty else 0.0), smooth=True)
        m.tube([(0, 0, base + wall + 1.6), (0, 0, base + wall + 2.3)], [0.2, 0.05], m.jit(RED), 8)
        m.tube([(0, 0, -0.3), (0, 0, base - 1.4)], 0.3, m.jit(SAGE), 12)
    for i in range(n):  # the walkway
        t0, t1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        p = [Vector((q * math.cos(t), q * math.sin(t), base + 0.12)) for q, t in ((r, t0), (r + 0.85, t0), (r + 0.85, t1), (r, t1))]
        both(m, p, m.jit(STEEL, 0.08))
        m.tube([p[1], p[1] + Vector((0, 0, 1.0))], 0.02, m.jit(STEEL), 5)
        for z in (0.5, 1.0):
            m.tube([p[1] + Vector((0, 0, z)), p[2] + Vector((0, 0, z))], 0.016, m.jit(STEEL), 4)
    ladder(m, (0.4, -r - 0.55, base + 0.2), (0.4, -r - 0.55, 0.0), (1, 0, 0), 0.45, STEEL)
    for words, z, size in (("PELL LAKE", base + 2.9, 1.25),):
        for turn in (0.0, math.pi):  # bent round the tank
            i0 = len(m.v)
            m.text(Frame((0, 0, 0), (1, 0, 0)), words, 0, z, size, 0.0, NAVY, thick=0.01)
            for k in range(i0, len(m.v)):
                p = m.v[k]
                t = p.x / r - math.pi / 2 + turn
                m.v[k] = Vector(((r + 0.03) * math.cos(t), (r + 0.03) * math.sin(t), p.z))
    m.tube([(0, 0, base + wall + 2.3), (0, 0, base + wall + 2.5)], [0.09, 0.09], rgb("FF5038"), 8, mat=GLOW)
    return m.finish(sag=0.0, rays=8), 34.0, 9.0


# ---- beside the road ----

def power_pole():
    m = Model("PowerPole", 157)
    m.tube([(0, 0, -0.8), (0.02, 0, 3.0), (0.0, 0.03, 6.4), (0.04, 0.02, 9.2)], [0.18, 0.165, 0.14, 0.115], WET, 9)
    m.box((0.15, 0, 8.6), (0.1, 2.3, 0.13), m.jit(DRY), rot=(0.02, 0, 0))
    for s in (-1, 1):
        m.tube([(0.15, s * 0.6, 8.55), (0.12, 0, 7.95)], 0.018, STEEL, 5)
        for a in (0.55, 1.05):
            p = Vector((0.15, s * a, 8.66 + s * a * 0.02))
            m.tube([p, p + Vector((0, 0, 0.08)), p + Vector((0, 0, 0.17))], [0.02, 0.05, 0.04], m.jit(TEAL), 7)
    return m.finish(sag=0), 15.0, 4.8


def guard_rail():
    """Four metres of it. Put end to end along the drop."""
    m = Model("GuardRail", 163)
    for x in (-1.0, 1.0):
        m.box((x, 0.09, 0.2), (0.14, 0.12, 1.1), m.jit(WET))
    with m.made_of(ENAMELLED):
        shape = [(0.0, 0.42), (-0.07, 0.47), (-0.07, 0.53), (0.0, 0.585), (-0.07, 0.64), (-0.07, 0.70), (0.0, 0.75)]
        for (y0, z0), (y1, z1) in zip(shape, shape[1:]):
            for a, b in ((-2.02, 0), (0, 2.02)):
                both(m, [(a, y0, z0), (b, y0, z0), (b, y1, z1), (a, y1, z1)], mix(m.jit(mix(STEEL, ENAMEL, 0.35), 0.06), RUST, m.rng.uniform(0, 0.25)))
    return m.finish(sag=0), 6.0, 0.6


def welcome_sign():
    m = Model("WelcomeSign", 167)
    for s in (-1, 1):
        m.box((s * 1.9, 0, 1.05), (0.2, 0.2, 3.0), m.jit(WET))
        with m.made_of(ROCK):
            for i in range(9):
                m.box((s * 1.9 + m.rng.uniform(-0.3, 0.3), m.rng.uniform(-0.3, 0.3), 0.1 + 0.05 * i), (0.34, 0.3, 0.2), m.jit(STONE, 0.2), rot=(0, 0, i))
    F = Frame((-1.85, -0.06, 0.95), (1, 0, 0))
    with m.made_of(WOOD):
        for i in range(6):
            m.fbox(F, -0.05 * (i % 2), 3.7 + 0.04 * (i % 3), i * 0.235, i * 0.235 + 0.228, 0, 0.05, m.jit(mix(TEAL, STONE, 0.15), 0.08))
        m.fbox(F, -0.15, 3.85, 1.42, 1.54, -0.1, 0.12, m.jit(WET))
    m.text(F, "WELCOME TO", 1.85, 1.24, 0.2, 0.056, CREAM)
    m.text(F, "PELL LAKE", 1.85, 0.86, 0.56, 0.056, CREAM)
    m.text(F, "POP. 1,204   ·   COME ON IN, THE WATER'S FINE", 1.85, 0.42, 0.145, 0.056, MUSTARD)
    # Somebody has been by with a tin of red paint since.
    bar(m, F, 2.1, 0.36, 3.42, 0.47, 0.05, 0.056, 0.062, RED)
    m.text(F, "WHAT WATER", 2.75, 0.15, 0.24, 0.058, RED, wobble=0.03)
    return m.finish(sag=0, lean=(0.03, 0.0)), 6.5, 1.4


def road_sign(name, seed, build):
    def made():
        m = Model(name, seed)
        with m.made_of(RUSTED):
            m.box((0, 0.03, 1.1), (0.06, 0.035, 2.9), m.jit(STEEL))
        build(m)
        return m.finish(sag=0, lean=(0.06, 0.03)), 5.0, 1.4
    return made


def _stop(m):
    F = Frame((0, 0, 0), (1, 0, 0))
    with m.made_of(ENAMELLED):
        for r, d, c in ((0.42, 0.0, ENAMEL), (0.385, 0.004, RED)):
            pts = [(r * math.cos(math.pi / 8 + k * math.pi / 4), 2.2 + r * math.sin(math.pi / 8 + k * math.pi / 4)) for k in range(8)]
            flat(m, F, pts, d, m.jit(c))
            if d == 0.0:
                m.poly([F.pt(a, z, -0.004) for a, z in pts][::-1], m.jit(STEEL))
    m.text(F, "STOP", 0, 2.2, 0.25, 0.008, ENAMEL)


def _dam_road(m):
    F = Frame((-0.75, 0, 0), (1, 0, 0))
    with m.made_of(ENAMELLED):
        m.fbox(F, 0, 1.5, 2.1, 2.45, -0.01, 0.01, m.jit(mix(SAGE, BLACK, 0.45)))
        m.fbox(F, 0, 1.5, 1.7, 2.05, -0.01, 0.01, m.jit(mix(SAGE, BLACK, 0.45)))
    m.text(F, "DAM ROAD  >", 0.75, 2.27, 0.19, 0.014, ENAMEL)
    m.text(F, "NO SWIMMING", 0.75, 1.87, 0.17, 0.014, ENAMEL)


def _bend(m):
    F = Frame((0, 0, 0), (1, 0, 0))
    with m.made_of(ENAMELLED):
        flat(m, F, [(0, 1.62), (0.52, 2.14), (0, 2.66), (-0.52, 2.14)], 0.0, m.jit(MUSTARD))
        m.poly([F.pt(a, z, -0.004) for a, z in [(-0.52, 2.14), (0, 2.66), (0.52, 2.14), (0, 1.62)]], m.jit(STEEL))
    for a0, z0, a1, z1 in ((-0.08, 1.85, -0.08, 2.1), (-0.08, 2.1, 0.1, 2.26), (0.1, 2.26, 0.1, 2.42)):
        bar(m, F, a0, z0, a1, z1, 0.07, 0.002, 0.006, BLACK)


def mailbox():
    m = Model("Mailbox", 179)
    m.box((0, 0.1, 0.45), (0.1, 0.1, 1.5), m.jit(WET), rot=(0.03, 0.02, 0))
    m.box((0, 0, 1.12), (0.2, 0.5, 0.04), m.jit(WET))
    with m.made_of(ENAMELLED):
        ring_ = [(-0.09, 0.0), (0.09, 0.0), (0.09, 0.12)] + [(0.09 * math.cos(t), 0.12 + 0.09 * math.sin(t)) for t in (math.pi * k / 6 for k in range(1, 6))] + [(-0.09, 0.12)]
        for (x0, z0), (x1, z1) in zip(ring_, ring_[1:] + ring_[:1]):
            m.poly([(x0, 0.26, 1.14 + z0), (x0, -0.26, 1.14 + z0), (x1, -0.26, 1.14 + z1), (x1, 0.26, 1.14 + z1)][::-1], m.jit(STEEL, 0.05))
        for y, flip in ((-0.26, False), (0.26, True)):
            pts = [(x, y, 1.14 + z) for x, z in ring_]
            m.poly(pts[::-1] if flip else pts, m.jit(STEEL))
        m.box((0.1, -0.05, 1.32), (0.012, 0.04, 0.2), m.jit(RED))
    return m.finish(sag=0, lean=(0.03, 0)), 3.6, 0.8


MODELS = {"HoltCabin": holt_cabin, "MarshHouse": marsh_house, "KlineHouse": kline_house, "LakeCabin": lake_cabin,
          "FillingStation": filling_station, "Diner": diner, "Sheriff": sheriff, "School": school,
          "TrailerA": trailer("TrailerA", 191, CREAM, TEAL, SAGE), "TrailerB": trailer("TrailerB", 193, ENAMEL, OXIDE, ENAMEL),
          "TrailerC": trailer("TrailerC", 197, mix(MUSTARD, CREAM, 0.5), WALNUT, RUST),
          "PumpStation": pump_station, "Dam": dam, "WaterTower": water_tower, "PowerPole": power_pole, "GuardRail": guard_rail,
          "WelcomeSign": welcome_sign, "SignStop": road_sign("SignStop", 211, _stop), "SignDamRoad": road_sign("SignDamRoad", 223, _dam_road),
          "SignBend": road_sign("SignBend", 227, _bend), "Mailbox": mailbox}
