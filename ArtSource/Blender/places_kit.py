"""What the bigger town is built with: shop fronts, inner walls, and notes for Unity about everything that moves, breaks or gives light.

A door, a pane or a lamp is not part of the model. The model only leaves the opening and writes down where it is,
in a list beside its FBX, so that nobody measures anything twice.
"""
from country import *  # noqa: F401,F403
from country import at, both, mix  # noqa: F401
from parts import disc, beam, flat  # noqa: F401

NOTES = {}  # by the name of the model
SLATE, CEMENT, ASH, PINE = rgb("4A5258"), rgb("9A968C"), rgb("6A6660"), rgb("8A6B45")
BRICKRED, BUFF, PLUM = rgb("8C4B38"), rgb("B49468"), rgb("5A3A44")
MINT, ROSE, HOSPITAL = rgb("9DB8A4"), rgb("B98479"), rgb("A8B5A2")
NEON_RED, NEON_BLUE, WARM = rgb("FF5038"), rgb("5FA8FF"), rgb("FFD9A0")


def left_wall(x, y0, z=0):
    """The wall at the smaller x, seen from inside the room. Along it `a` counts from the front."""
    return Frame((x, y0, z), (0, 1, 0))


def right_wall(x, y1, z=0):
    """The wall at the larger x, seen from inside the room. Along it `a` counts from the back."""
    return Frame((x, y1, z), (0, -1, 0))


def light(colour):
    """Which of the four kinds of light is nearest to this colour. Green is Old Pell's, so think twice."""
    r, g, b = (c / max(colour) for c in colour)
    if min(r, g, b) > 0.28 and r >= g >= b:
        return GLOW
    return OLDGLOW if g > r and g > b else NEONBLUE if b > r * 0.8 else GLOW if g > 0.3 else NEONRED


def glow_text(m, F, words, a, z, size, d, colour):
    """Letters that are lamps."""
    before = len(m.m)
    m.text(F, words, a, z, size, d, colour, thick=0.02)
    for i in range(before, len(m.m)):
        m.m[i] = light(colour)


def note(m, what, point, **more):
    p = m.M @ Vector(point)
    NOTES.setdefault(m.name, {}).setdefault(what, []).append(dict(x=round(p.x, 3), y=round(p.y, 3), z=round(p.z, 3), **more))


def way(m, v):
    d = m.M.to_3x3() @ Vector(v)
    return round(d.x, 4), round(d.y, 4)


def turned(m, degrees):
    x, y, _ = m.M.to_3x3() @ Vector((math.cos(math.radians(degrees)), math.sin(math.radians(degrees)), 0))
    return round(math.degrees(math.atan2(y, x)), 1)


def lamp(m, x, y, z, colour="lamp", strength=4.0, reach=7.0, bad=False):
    """A light without a shape. `bad` ones flicker."""
    note(m, "lamps", (x, y, z), kind=colour, strength=strength, range=reach, bad=bad)


def thing(m, name, x, y, z=0.0, turn=0.0, size=1.0):
    """Something from ArtSource/Blender/town_props.py that stands here."""
    note(m, "things", (x, y, z), name=name, turn=turned(m, turn), size=size)


def loot(m, kind, x, y, z, turn=0.0):
    """A place where something useful lies."""
    note(m, "loot", (x, y, z), name=kind, turn=turned(m, turn))


def leaf(m, F, a, z, w, h, kind="DoorWood", locked=False, back=False, d=-T / 2, ajar=False):
    """A door that moves. It hangs on the left as seen from outside, or on the right with `back`, and opens inwards."""
    hinge = F.pt(a + w / 2 if back else a - w / 2, z, d)
    ax, ay = way(m, -F.u if back else F.u)
    nx, ny = way(m, F.n)
    note(m, "doors", hinge, ax=ax, ay=ay, nx=nx, ny=ny, w=round(w, 3), h=h, kind=kind, locked=locked, ajar=ajar)


def pane(m, F, a, z, w, h, d=-0.085, strong=False):
    """Glass, centred at `a`, from `z` up."""
    ax, ay = way(m, F.u)
    note(m, "panes", F.pt(a, z + h / 2, d), ax=ax, ay=ay, w=round(w, 3), h=round(h, 3), strong=strong)


def glazed(h, side, a, z, w, high, trim=BONE, bars=(0, 0), curtain=0.0):
    """A window with glass one can break."""
    h.window(side, a, z, w, high, trim, bars, curtain)
    pane(h.m, h.out[side], a, z, w, high)


def sash(h, side, a, z=0.88, w=1.06, high=1.6, trim=BONE, up=False, curtain=0.0):
    """Two halves above each other. With `up` somebody pushed the lower one up, and there is a way in."""
    m, F = h.m, h.out[side]
    h.window(side, a, z, w, high, trim, (0, 0), curtain)
    l, r, mid = a - w / 2, a + w / 2, z + high / 2
    with m.made_of(WOOD):
        for low, d in ((mid, -0.06), (mid + 0.05 if up else z, -0.115)):
            top = low + high / 2 - (0.05 if up and low != mid else 0)
            for a0, a1, z0, z1 in ((l, l + 0.045, low, top), (r - 0.045, r, low, top), (l, r, low, low + 0.05), (l, r, top - 0.045, top)):
                m.fbox(F, a0, a1, z0, z1, d - 0.02, d + 0.02, m.jit(trim, 0.05))
    pane(m, F, a, mid, w, high / 2, -0.06)
    if not up:
        pane(m, F, a, z, w, high / 2, -0.115)


def way_in(h, side, a, kind="DoorWood", trim=BONE, w=1.04, high=2.12, locked=False, ajar=False, double=False):
    """An opening with a door in it, or with two."""
    wide = w * 2 if double else w
    h.gap(side, a, 0.0, wide, high)
    h.lining(side, a - wide / 2, a + wide / 2, 0.0, high, trim)
    F = h.out[side]
    if double:
        leaf(h.m, F, a - w / 2, 0.0, w, high, kind, locked, False, ajar=ajar)
        leaf(h.m, F, a + w / 2, 0.0, w, high, kind, locked, True)
    else:
        leaf(h.m, F, a, 0.0, w, high, kind, locked, ajar=ajar)


def inner(m, p0, p1, z, H, colour, openings=(), kind=STUCCO, trim=BONE, thick=0.12):
    """A wall inside from p0 to p1. Openings are (middle, width, height, door kind or None[, locked[, sill]])."""
    p0, p1 = Vector((*p0, z)), Vector((*p1, z))
    F = Frame(p0, p1 - p0)
    L = (p1 - p0).length
    holes = [(o[0] - o[1] / 2, o[0] + o[1] / 2, o[5] if len(o) > 5 else 0.0, o[2]) for o in openings]
    sheet(m, Frame(F.pt(0, 0, thick / 2), F.u), L, 0, H, colour, holes, kind)
    sheet(m, Frame(F.pt(L, 0, -thick / 2), -F.u), L, 0, H, colour, [(L - b, L - a, c, d) for a, b, c, d in holes], kind)
    k = thick / 2 + 0.02
    with m.made_of(WOOD):
        for (a, b, c, d), o in zip(holes, openings):
            m.fbox(F, a - 0.07, a + 0.02, c, d + 0.02, -k, k, m.jit(trim, 0.05))
            m.fbox(F, b - 0.02, b + 0.07, c, d + 0.02, -k, k, m.jit(trim, 0.05))
            m.fbox(F, a - 0.09, b + 0.09, d, d + 0.09, -k - 0.01, k + 0.01, m.jit(trim, 0.05))
            if c > 0:
                m.fbox(F, a - 0.09, b + 0.09, c - 0.05, c, -k - 0.03, k + 0.03, m.jit(trim, 0.05))
        for s in (-1, 1):  # skirting
            a = 0.0
            for lo, hi, c, _ in sorted(holes) + [(L, L, 0, 0)]:
                if c < 0.1:
                    if lo - 0.08 - a > 0.05:
                        m.fbox(F, a, lo - 0.08, 0, 0.11, s * thick / 2 if s > 0 else -thick / 2 - 0.018, thick / 2 + 0.018 if s > 0 else -thick / 2, m.jit(trim, 0.05))
                    a = hi + 0.08
    for o in openings:
        if len(o) > 3 and o[3]:
            leaf(m, F, o[0], 0.0, o[1] - 0.04, o[2] - 0.02, o[3], len(o) > 4 and bool(o[4]), d=0.0)
    return F


def tube(m, x, y, z, along=(1, 0, 0), length=1.3, on=True, strength=5.0, reach=7.5, bad=False):
    """A neon tube on the ceiling. Most of them have not worked for a while."""
    u = Vector(along) * length / 2
    c = Vector((x, y, z - 0.05))
    m.box(c + Vector((0, 0, 0.03)), (abs(u.x) * 2 + 0.16, abs(u.y) * 2 + 0.16, 0.05), m.jit(ENAMEL))
    m.tube([c - u - Vector((0, 0, 0.02)), c + u - Vector((0, 0, 0.02))], 0.022, rgb("FFE0A8") if on else CEMENT, 6, mat=GLOW if on else PAINTED)
    if on:
        lamp(m, x, y, z - 0.35, "tube", strength, reach, bad)


def bulb(m, x, y, z, drop=0.6, on=True, strength=4.0, reach=6.5, colour=SAGE, bad=False):
    hanging_lamp(m, x, y, z, drop, colour) if on else m.tube([(x, y, z), (x, y, z - drop)], 0.007, BLACK, 4)
    if on:
        lamp(m, x, y, z - drop - 0.3, "lamp", strength, reach, bad)


def neon(m, F, words, a, z, size, d, colour, board=None):
    """Letters of light on a board."""
    if board:
        wide = size * len(words) * 0.62 + size
        m.fbox(F, a - wide / 2, a + wide / 2, z - size * 0.85, z + size * 0.85, d - 0.12, d - 0.02, m.jit(board, 0.04))
    glow_text(m, F, words, a, z, size, d, colour)


# ---- walls of a town ----

def upper(m, W, D, z, H, colour, skin=REDBRICK, front=(), back=(), sides=(), trim=CEMENT, lit=(), parapet=0.7, cy=0.0, win=(0.95, 1.65), arch=False, blind=()):
    """The storeys nobody can get into, on top of a House. `front` is where windows stand, in metres from the left."""
    x0, x1, y0, y1 = -W / 2, W / 2, cy - D / 2, cy + D / 2
    faces = ((Frame((x0, y0, z), (1, 0, 0)), W, front, "f"), (Frame((x1, y0, z), (0, 1, 0)), D, sides, "r"), (Frame((x1, y1, z), (-1, 0, 0)), W, back, "b"), (Frame((x0, y1, z), (0, -1, 0)), D, sides, "l"))
    w, h = win
    for F, L, places, side in faces:
        sheet(m, F, L, 0, H + parapet, colour, (), skin, 0.0, 1.4, 0.05)
        for i, a in enumerate(places):
            mid = H * 0.5 + 0.05
            on = (side, i) in lit
            m.window(F, a, mid, w, h, trim, on, (0, 1), 0.0 if (side, i) in blind else 0.32)
            if (side, i) in blind:
                m.fbox(F, a - w / 2, a + w / 2, mid - h * 0.1, mid + h / 2, 0.004, 0.012, m.jit(CREAM, 0.06))
            with m.made_of(CONCRETE):
                m.fbox(F, a - w / 2 - 0.2, a + w / 2 + 0.2, mid + h / 2 + 0.05, mid + h / 2 + 0.3, 0.0, 0.05, m.jit(trim, 0.05))
                if arch:
                    m.fbox(F, a - 0.13, a + 0.13, mid + h / 2 + 0.03, mid + h / 2 + 0.38, 0.0, 0.085, m.jit(trim, 0.05))
                m.fbox(F, a - w / 2 - 0.16, a + w / 2 + 0.16, mid - h / 2 - 0.16, mid - h / 2 - 0.04, 0.0, 0.11, m.jit(trim, 0.05))
        with m.made_of(CONCRETE):  # what covers the top of the wall
            a = -0.06
            while a < L + 0.06:
                b = min(a + 1.2, L + 0.06)
                m.fbox(F, a, b - 0.01, H + parapet, H + parapet + 0.09, -0.3, 0.07, m.jit(trim, 0.07), d1_top=0.05)
                a = b
        sheet(m, Frame(F.pt(L, H, -0.24), -F.u), L, 0, parapet, mix(colour, TAR, 0.4), (), skin)
    floor(m, x0 + 0.1, x1 - 0.1, y0 + 0.1, y1 - 0.1, z + H + 0.04, mix(TAR, STONE, 0.3), tile=1.6, kind=CONCRETE)


def cornice(m, F, L, z, colour, deep=0.34, teeth=0.42):
    """What a shopkeeper of 1911 paid extra for."""
    with m.made_of(WOOD):
        for z0, z1, d in ((0.0, 0.10, 0.10), (0.10, 0.34, 0.06), (0.34, 0.46, deep * 0.7), (0.46, 0.58, deep)):
            m.fbox(F, -0.04, L + 0.04, z + z0, z + z1, 0, d, m.jit(colour, 0.05), d1_top=d + (0.03 if z0 > 0.3 else 0))
        n = max(3, round(L / teeth))
        for i in range(n):
            a = L * (i + 0.5) / n
            m.fbox(F, a - 0.07, a + 0.07, z + 0.12, z + 0.34, 0.05, deep * 0.75, m.jit(colour, 0.06), d1_top=deep * 0.9)


def pilaster(m, F, a, z0, z1, colour, w=0.42, d=0.09, kind=REDBRICK, cap=CEMENT):
    with m.made_of(kind):
        z = z0
        while z < z1:
            top = min(z + 1.3, z1)
            m.fbox(F, a - w / 2, a + w / 2, z, top, 0, d, m.jit(colour, 0.05))
            z = top
    with m.made_of(CONCRETE):
        m.fbox(F, a - w / 2 - 0.04, a + w / 2 + 0.04, z0, z0 + 0.3, 0, d + 0.04, m.jit(cap, 0.05))
        m.fbox(F, a - w / 2 - 0.05, a + w / 2 + 0.05, z1 - 0.16, z1, 0, d + 0.05, m.jit(cap, 0.05))


def awning(m, F, a0, a1, z, colour, other=BONE, out=1.25, drop=0.62, torn=True):
    """Striped cloth on two iron arms. It has seen a few winters."""
    n = max(4, round((a1 - a0) / 0.34))
    with m.made_of(CLOTH):
        for i in range(n):
            b0, b1 = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n
            shade = m.jit(colour if i % 2 else other, 0.08)
            sag = m.rng.uniform(0.0, 0.03)
            both(m, [F.pt(b0, z, 0.03), F.pt(b1, z, 0.03), F.pt(b1, z - drop - sag, out), F.pt(b0, z - drop - sag, out)][::-1], shade)
            low = z - drop - sag - (m.rng.uniform(0.16, 0.24) if not (torn and m.rng.random() < 0.12) else 0.07)
            both(m, [F.pt(b0, z - drop - sag, out), F.pt(b1, z - drop - sag, out), F.pt(b1 - 0.02, low, out + 0.01), F.pt((b0 + b1) / 2, low - 0.03, out + 0.01), F.pt(b0 + 0.02, low, out + 0.01)][::-1], shade)
    m.tube([F.pt(a0, z - drop, out), F.pt(a1, z - drop, out)], 0.018, m.jit(STEEL), 6)
    for a in (a0 + 0.04, a1 - 0.04):
        m.tube([F.pt(a, z - drop - 0.25, 0.03), F.pt(a, z - drop, out)], 0.016, m.jit(STEEL), 5)


def shop_front(h, windows, door, sign, colour, letters, frame=BONE, size=0.42, kind="DoorGlass", door_w=1.04, base=0.52, top=2.62, locked=False, band=(2.86, 3.46), double=False, ajar=False, lit=None):
    """Big panes over a low panel, a door between them, and the name over all of it."""
    m, F = h.m, h.out["front"]
    way_in(h, "front", door, kind, frame, door_w, 2.16, locked, ajar, double)
    for a, w in windows:
        h.gap("front", a, base, w, top - base)
        h.lining("front", a - w / 2, a + w / 2, base, top, frame)
        with m.made_of(WOOD):
            m.fbox(F, a - w / 2 - 0.1, a + w / 2 + 0.1, base - 0.07, base, -T - 0.02, 0.12, m.jit(frame, 0.05))
            n = max(1, round(w / 0.9))
            for i in range(n):
                b0, b1 = a - w / 2 + w * i / n, a - w / 2 + w * (i + 1) / n
                m.fbox(F, b0 + 0.06, b1 - 0.06, 0.1, base - 0.12, 0, 0.03, m.jit(frame, 0.06))
        n = max(1, round(w / 1.9))
        for i in range(n):
            b0, b1 = a - w / 2 + w * i / n, a - w / 2 + w * (i + 1) / n
            pane(m, F, (b0 + b1) / 2, base, b1 - b0 - (0.05 if n > 1 else 0), top - base, strong=False)
            if i:
                m.fbox(F, b0 - 0.03, b0 + 0.03, base, top, -0.13, -0.03, m.jit(frame, 0.05))
    with m.made_of(WOOD):
        m.fbox(F, 0.05, h.W - 0.05, band[0], band[1], 0, 0.09, m.jit(colour, 0.04))
        for z0, z1 in ((band[0] - 0.08, band[0]), (band[1], band[1] + 0.08)):
            m.fbox(F, 0.0, h.W, z0, z1, 0, 0.13, m.jit(frame, 0.05))
    if lit:
        glow_text(m, F, sign, h.W / 2, (band[0] + band[1]) / 2, size, 0.11, lit)
    else:
        m.text(F, sign, h.W / 2, (band[0] + band[1]) / 2, size, 0.1, letters)


def crossing_steps(m, F, a, w, rise, n, colour=CEMENT, deep=0.32):
    """Steps in front of a door, from the ground up to `rise`, wherever the frame of the wall begins."""
    F = Frame((F.o.x, F.o.y, 0), F.u)
    with m.made_of(CONCRETE):
        for i in range(n):
            m.fbox(F, a - w / 2, a + w / 2, -0.4, rise * (n - i) / (n + 1), 0, deep * (i + 1), m.jit(colour, 0.06))


def poster(m, F, a, z, words, paper, ink, w=0.62, h=0.9, d=0.006):
    with m.made_of(PLAIN):
        m.fbox(F, a - w / 2, a + w / 2, z - h / 2, z + h / 2, 0, d, m.jit(paper, 0.06))
        flat_ = m.rng.uniform(0.25, 0.42)
        m.fbox(F, a - w * 0.4, a + w * 0.4, z - h * 0.1, z - h * 0.1 + h * flat_, d - 0.001, d + 0.002, m.jit(ink, 0.2))
    for i, line in enumerate(words):
        m.text(F, line, a, z - h * (0.22 + 0.13 * i), min(0.11, w * 1.35 / max(4, len(line))), d + 0.002, ink, thick=0.001)


def drain(m, F, a, z0, z1, colour=STEEL):
    m.tube([F.pt(a, z1, 0.1), F.pt(a, z0 + 0.15, 0.1), F.pt(a, z0, 0.22)], 0.045, m.jit(colour), 7)
    for z in (z0 + (z1 - z0) * k for k in (0.2, 0.55, 0.9)):
        m.fbox(F, a - 0.08, a + 0.08, z, z + 0.04, 0, 0.16, m.jit(colour))


def fire_escape(m, F, a, z0, storeys, H, w=2.4):
    """Iron landings down the back of a house."""
    for i in range(storeys):
        z = z0 + i * H
        for k in range(8):
            m.fbox(F, a - w / 2, a + w / 2, z, z + 0.03, 0.05 + k * 0.13, 0.13 + k * 0.13, m.jit(BLACK, 0.2))
        for x in (a - w / 2, a + w / 2):
            m.tube([F.pt(x, z, 0.05), F.pt(x, z, 1.1), F.pt(x, z + 1.0, 1.1), F.pt(x, z + 1.0, 0.05)], 0.018, m.jit(BLACK), 5)
        m.tube([F.pt(a - w / 2, z + 1.0, 1.1), F.pt(a + w / 2, z + 1.0, 1.1)], 0.018, m.jit(BLACK), 5)
        for k in range(9):
            x = a - w / 2 + w * (k + 0.5) / 9
            m.tube([F.pt(x, z, 1.1), F.pt(x, z + 1.0, 1.1)], 0.008, m.jit(BLACK), 4)
        if i:
            ladder(m, F.pt(a + w / 2 - 0.35, z, 0.75), F.pt(a + w / 2 - 0.35, z - H, 0.75), F.u, 0.42, m.jit(BLACK))


def bench(m, x, y, turn=0.0, l=1.7, colour=PINE):
    with at(m, x, y, 0, turn):
        m.planks(-l / 2, l / 2, -0.2, 0.2, 0.44, colour, width=0.13, thick=0.04)
        for s in (-1, 1):
            m.box((s * (l / 2 - 0.2), 0, 0.21), (0.06, 0.34, 0.42), m.jit(colour))


def crate_stack(m, x, y, n=3, z=0.0):
    for i in range(n):
        a = m.rng.uniform(-0.2, 0.2)
        with at(m, x + m.rng.uniform(-0.05, 0.05), y, z + i * 0.36, a), m.made_of(BARE):
            m.box((0, 0, 0.17), (0.62, 0.46, 0.33), m.jit(DRY, 0.15))
            for s in (-1, 1):
                m.box((0, s * 0.235, 0.17), (0.64, 0.02, 0.1), m.jit(WET, 0.15))


def pallet_goods(m, F, a0, a1, rows, colours, depth=0.42):
    shelves(m, F, a0, a1, rows, depth, WALNUT, colours)


def gondola(m, x0, x1, y, colours, levels=(0.18, 0.62, 1.06), depth=0.34, colour=CEMENT):
    """Shelves in the middle of a shop, with goods to both sides."""
    for s in (-1, 1):
        F = Frame((x0 if s < 0 else x1, y + s * 0.015, 0), (1 if s < 0 else -1, 0, 0))
        m.fbox(F, 0, x1 - x0, 0, max(levels) + 0.36, -0.01, 0.0, m.jit(colour))
        for z in levels:
            m.fbox(F, 0, x1 - x0, z - 0.03, z, 0.0, depth, m.jit(colour, 0.05))
            goods(m, F, 0.05, x1 - x0 - 0.05, z, depth * 0.55, colours, (0.1, 0.27))
    for x in (x0, x1):
        m.box((x, y, (max(levels) + 0.36) / 2), (0.03, depth * 2 + 0.05, max(levels) + 0.36), m.jit(colour, 0.05))


def door_leaf(name, build, seed):
    """A door by itself. Its hinge is the origin, it runs along +X, and its outside is at -Y."""
    def make():
        m = Model(name, seed)
        build(m, Frame((0, 0.022, 0), (1, 0, 0)))
        return m.finish(sag=0, ground=False), 3.4, 1.05
    return make


def _wood(colour, glass=False, panels=True):
    def build(m, F):
        w, h = 1.04, 2.12
        with m.made_of(WOOD):
            stiles = ((0, 0.13, 0, h), (w - 0.13, w, 0, h), (0.13, w - 0.13, 0, 0.24), (0.13, w - 0.13, h - 0.14, h), (0.13, w - 0.13, 0.86, 1.0))
            for a0, a1, z0, z1 in stiles:
                m.fbox(F, a0, a1, z0, z1, 0, 0.044, m.jit(colour, 0.06))
            for a0, a1 in ((0.13, w / 2 - 0.04), (w / 2 + 0.04, w - 0.13)):
                m.fbox(F, a0, a1, 0.24, 0.86, 0.013, 0.031, m.jit(colour, 0.08))
                if not glass:
                    m.fbox(F, a0, a1, 1.0, h - 0.14, 0.013, 0.031, m.jit(colour, 0.08))
            m.fbox(F, w / 2 - 0.04, w / 2 + 0.04, 0.24, 0.86 if glass else h - 0.14, 0, 0.044, m.jit(colour, 0.06))
        if glass:
            m.fbox(F, 0.13, w - 0.13, 1.0, h - 0.14, 0.016, 0.028, rgb("26332F"), GLASS)
        for d in (-0.03, 0.074):
            m.box(F.pt(w - 0.075, 0.98, d), (0.055, 0.055, 0.055), MUSTARD)
    return build


def _shop(m, F):
    w, h = 1.04, 2.12
    for a0, a1, z0, z1 in ((0, 0.09, 0, h), (w - 0.09, w, 0, h), (0.09, w - 0.09, 0, 0.3), (0.09, w - 0.09, h - 0.1, h)):
        m.fbox(F, a0, a1, z0, z1, 0, 0.044, m.jit(CEMENT, 0.05))
    m.fbox(F, 0.09, w - 0.09, 0.3, h - 0.1, 0.016, 0.028, rgb("26332F"), GLASS)
    for d in (-0.05, 0.094):
        m.tube([F.pt(0.12, 1.02, d), F.pt(w - 0.12, 1.02, d)], 0.016, m.jit(STEEL), 6)
    with m.made_of(PLAIN):
        m.fbox(F, 0.4, 0.66, 1.42, 1.56, 0.044, 0.047, ENAMEL)
    m.text(F, "OPEN", 0.53, 1.49, 0.085, 0.049, RED, thick=0.001)


def _steel(m, F):
    w, h = 1.04, 2.12
    m.fbox(F, 0, w, 0, h, 0, 0.05, m.jit(SLATE, 0.04))
    m.fbox(F, 0.05, w - 0.05, 0.05, h - 0.05, -0.006, 0.056, m.jit(SLATE, 0.05))
    m.fbox(F, 0.66, 0.86, 1.3, 1.72, -0.009, 0.059, rgb("26332F"), GLASS)
    m.fbox(F, 0.06, w - 0.06, 0.06, 0.26, -0.01, 0.06, m.jit(STEEL))
    for d in (-0.05, 0.1):
        m.tube([F.pt(w - 0.1, 0.92, d), F.pt(w - 0.1, 1.14, d)], 0.014, m.jit(STEEL), 6)


def _ward(m, F):
    w, h = 1.04, 2.12
    m.fbox(F, 0, w, 0, h, 0, 0.044, m.jit(HOSPITAL, 0.04))
    m.fbox(F, 0.34, 0.7, 1.22, 1.78, -0.003, 0.047, rgb("26332F"), GLASS)
    m.fbox(F, 0.04, w - 0.04, 0.05, 0.42, -0.006, 0.05, m.jit(STEEL))
    m.fbox(F, w - 0.2, w - 0.06, 0.86, 1.2, -0.006, 0.05, m.jit(STEEL))


def _planks(m, F):
    w, h = 1.04, 2.12
    with m.made_of(WOOD):
        for i in range(6):
            m.fbox(F, w * i / 6, w * (i + 1) / 6 - 0.005, 0.02 + m.rng.uniform(0, 0.02), h, 0, 0.03, m.jit(OXIDE, 0.14))
        for z in (0.22, 1.72):
            m.fbox(F, 0.02, w - 0.02, z, z + 0.17, 0.03, 0.055, m.jit(OXIDE, 0.1))
        bar(m, F, 0.1, 0.4, w - 0.1, 1.72, 0.14, 0.03, 0.05, m.jit(OXIDE, 0.1))
    m.box(F.pt(w - 0.12, 1.0, 0.07), (0.03, 0.05, 0.2), m.jit(BLACK))


LEAVES = {
    "DoorWood": door_leaf("DoorWood", _wood(WALNUT), 901), "DoorWhite": door_leaf("DoorWhite", _wood(BONE, True), 902),
    "DoorGreen": door_leaf("DoorGreen", _wood(rgb("4E6656"), True), 903), "DoorGlass": door_leaf("DoorGlass", _shop, 904),
    "DoorSteel": door_leaf("DoorSteel", _steel, 905), "DoorWard": door_leaf("DoorWard", _ward, 906), "DoorPlanks": door_leaf("DoorPlanks", _planks, 907),
}
