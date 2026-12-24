"""Low Town: Old Pell as it was on the night it flooded, stopped in the second the water arrived."""
from kit import *  # noqa: F401,F403
from parts import *  # noqa: F401,F403
from houses import lancet
from old_pell import lamp_post, tower

INK = mix(BLACK, STEEL, 0.25)
CLOTH = rgb("D9D3C4")


def night(m, **kw):
    """Every light in Low Town is the same green, and every wall is wet up to the knee."""
    m.m = [OLDGLOW if k == GLOW else k for k in m.m]
    return m.finish(dirt_height=0.7, dirt_colour=mix(MUD, BLACK, 0.4), dirt_most=0.8, **kw)


def torn_off(m, p, colour, n=14, reach=(1.2, 4.5), up=(0.3, 2.0), wind=(0.55, 0.0)):
    """Shingles the wind had just lifted. They never came down."""
    for i in range(n):
        t = (i + m.rng.random()) / n
        far = reach[0] + (reach[1] - reach[0]) * t
        c = Vector(p) + Vector((wind[0] * far + m.rng.uniform(-0.5, 0.5), wind[1] * far + m.rng.uniform(-0.7, 0.7), up[0] + (up[1] - up[0]) * t ** 0.7 + m.rng.uniform(-0.3, 0.3)))
        m.box(c, (m.rng.uniform(0.2, 0.36), 0.28, 0.02), m.jit(colour, 0.2), rot=[m.rng.uniform(-2, 2) for _ in range(3)])


def sheet(m, corner, along, drop, colour, flap, phase, wide=10, tall=7):
    """Washing in mid-flap: pinned along the top, thrown further out the lower you look."""
    corner, along, out = Vector(corner), Vector(along), Vector(flap)

    def at(i, j):
        u, v = i / wide, j / tall
        swing = v ** 1.4 * (1 + 0.28 * math.sin(u * 5.0 + phase) + 0.16 * math.sin(v * 6 - u * 7 + phase * 2))
        ripple = Vector((0, 0, 0.06 * v * math.sin(u * 9 + phase)))
        return corner + along * u + out * swing + Vector((0, 0, -drop * v * (1 - 0.42 * v))) + ripple
    for i in range(wide):
        for j in range(tall):
            both(m, [at(i, j + 1), at(i + 1, j + 1), at(i + 1, j), at(i, j)], m.jit(colour, 0.05))


def open_door(m, F, a, z, colour, trim, w=0.92, h=2.05, wide=1.9):
    """Left standing open, with the light still on inside."""
    l, r = a - w / 2, a + w / 2
    m.fbox(F, l, r, z, z + h, -0.02, 0.012, BLACK, GLASS)
    m.fbox(F, l + 0.06, r - 0.06, z + 0.05, z + h - 0.06, 0.012, 0.018, rgb("73FFB8"), OLDGLOW)
    for x0, x1 in ((l - 0.1, l), (r, r + 0.1)):
        m.fbox(F, x0, x1, z, z + h, -0.02, 0.06, m.jit(trim, 0.05))
    m.fbox(F, l - 0.13, r + 0.13, z + h, z + h + 0.14, -0.02, 0.075, m.jit(trim, 0.05))
    m.fbox(F, l - 0.1, r + 0.1, z - 0.05, z, -0.02, 0.14, m.jit(WET))
    D = Frame(F.pt(l, z, 0.07), F.u * math.cos(wide) + F.n * math.sin(wide))
    m.fbox(D, 0, w, 0.01, h, -0.022, 0.022, m.jit(colour, 0.04))
    for z0, z1 in ((0.18, 0.92), (1.1, 1.85)):
        for x0, x1 in ((0.1, w / 2 - 0.04), (w / 2 + 0.04, w - 0.1)):
            m.fbox(D, x0, x1, z0, z1, -0.034, 0.034, m.jit(colour, 0.12))


def porch(m, x0, x1, y, floor, deep, high, roof_c, trim, posts):
    """A deck, turned posts and a lean-to roof along the front."""
    m.planks(x0, x1, y - deep, y, floor - 0.04, DRY, along="y", width=0.13)
    m.box(((x0 + x1) / 2, y - deep / 2, (floor - 0.08) / 2 - 0.1), (x1 - x0 - 0.1, deep - 0.1, floor + 0.12), TAR)
    top = floor + high
    for i in range(posts):
        px = x0 + 0.12 + (x1 - x0 - 0.24) * i / (posts - 1)
        m.tube([(px, y - deep + 0.12, z) for z in (floor - 0.05, floor + 0.7, floor + 0.78, floor + 0.86, top)], [0.07, 0.07, 0.09, 0.055, 0.05], m.jit(trim, 0.05), 8)
    beam(m, (x0, y - deep + 0.12, top - 0.02), (x1, y - deep + 0.12, top - 0.02), 0.1, 0.16, m.jit(trim, 0.05))
    m.slope((x0 - 0.2, y - deep - 0.25, top + 0.1), (x1 + 0.2, y - deep - 0.25, top + 0.1), (x0 - 0.2, y + 0.02, top + 0.85), (x1 + 0.2, y + 0.02, top + 0.85), roof_c)


def railing(m, p0, p1, z, trim, step=0.16):
    p0, p1 = Vector((*p0, z)), Vector((*p1, z))
    n = max(1, round((p1 - p0).length / step))
    beam(m, p0 + Vector((0, 0, 0.78)), p1 + Vector((0, 0, 0.78)), 0.07, 0.06, m.jit(trim, 0.05))
    beam(m, p0 + Vector((0, 0, 0.1)), p1 + Vector((0, 0, 0.1)), 0.05, 0.05, m.jit(trim, 0.05))
    for i in range(n + 1):
        q = p0.lerp(p1, i / n)
        m.box(q + Vector((0, 0, 0.45)), (0.035, 0.035, 0.66), m.jit(trim, 0.08))


def picket(m, x0, x1, y, gap, colour):
    """A garden fence with the gate thrown open."""
    x = x0
    while x < x1:
        if not gap[0] < x < gap[1]:
            m.box((x, y, 0.42), (0.085, 0.022, 0.84), m.jit(colour, 0.08), rot=(m.rng.uniform(-0.03, 0.03), m.rng.uniform(-0.03, 0.03), 0))
        x += 0.155
    for a, b in ((x0, gap[0]), (gap[1], x1)):
        for z in (0.24, 0.62):
            m.box(((a + b) / 2, y + 0.03, z), (b - a, 0.03, 0.07), m.jit(colour, 0.06))
    for a in gap:
        m.box((a, y + 0.02, 0.5), (0.11, 0.11, 1.05), m.jit(colour, 0.06))
    for i in range(6):
        m.box((gap[0] + 0.05, y - 0.12 - i * 0.15, 0.42), (0.022, 0.085, 0.8), m.jit(colour, 0.08))


def teacher():
    """The schoolteacher's house, two lives before Old Pell's roof came through the mud."""
    m = Model("LowTownTeacher", 211)
    W, D, B, H, rise = 7.4, 5.8, 0.5, 2.9, 3.1
    x, y = W / 2, D / 2
    F = shell(m, W, D, B, H, BONE, {"front": [(2.0, 3.2, 0, 2.3), hole(5.4, 1.5, 1.2, 1.4), hole(0.95, 1.5, 0.8, 1.4)],
                                   "left": [hole(2.9, 4.1, 0.8, 1.1), hole(1.4, 1.5, 0.9, 1.3), hole(4.4, 1.5, 0.9, 1.3)],
                                   "right": [hole(2.9, 1.5, 0.9, 1.3), hole(2.9, 4.1, 0.8, 1.1)]}, rise, trim=mix(OXIDE, BONE, 0.15))
    trim = mix(OXIDE, BONE, 0.15)
    open_door(m, F["front"], 2.6, 0.05, SAGE, trim)
    m.window(F["front"], 5.4, 1.5, 1.2, 1.4, trim, bars=(2, 1), curtain=0.24)
    m.window(F["front"], 0.95, 1.5, 0.8, 1.4, trim, lit=False)
    m.window(F["left"], 2.9, 4.1, 0.8, 1.1, trim, curtain=0)
    m.window(F["left"], 1.4, 1.5, 0.9, 1.3, trim, lit=False)
    m.window(F["left"], 4.4, 1.5, 0.9, 1.3, trim)
    m.window(F["right"], 2.9, 1.5, 0.9, 1.3, trim, lit=False)
    m.window(F["right"], 2.9, 4.1, 0.8, 1.1, trim, curtain=0)
    roof(m, W, D, B + H, rise, OXIDE, trim, missing=0.02)
    porch(m, -x + 0.3, x - 0.3, -y, B, 1.7, 2.35, OXIDE, trim, 5)
    railing(m, (-0.4, -y - 1.58), (x - 0.42, -y - 1.58), B, trim)
    m.chimney(-1.9, 0.5, B + H + 1.3, B + H + rise + 0.75)
    stoop(m, -x + 2.6, -y - 1.7, B - 0.04, 1.5, depth=0.3)
    torn_off(m, (1.6, 0, B + H + rise), OXIDE)
    plot(m, -4.9, 4.45, -6.2, 3.8, -x + 2.6, -y - 2.3)
    # The school bell she rang by hand is still on the porch post.
    m.tube([(x - 0.42, -y - 1.75, B + 1.9), (x - 0.42, -y - 1.75, B + 1.78), (x - 0.42, -y - 1.75, B + 1.68)], [0.03, 0.07, 0.11], MUSTARD, 10)
    return night(m, sag=0.03), 15.0, 2.6


def doctor():
    """The doctor's: broad and comfortable, every lamp lit, and nobody coming to the door."""
    m = Model("LowTownDoctor", 212)
    W, D, B, H, rise = 7.8, 7.0, 0.55, 5.2, 2.3
    x, y, trim = W / 2, D / 2, BONE
    ups = [1.4, 3.9, 6.4]
    F = shell(m, W, D, B, H, SAGE, {"front": [(3.3, 4.5, 0, 2.3), hole(1.4, 1.5, 1.1, 1.5), hole(6.4, 1.5, 1.1, 1.5)] + [hole(a, 4.15, 0.95, 1.35) for a in ups],
                                   "left": [hole(a, z, 0.95, 1.35) for a in (1.8, 5.2) for z in (1.5, 4.15)],
                                   "right": [hole(a, z, 0.95, 1.35) for a in (1.8, 5.2) for z in (1.5, 4.15)]})
    m.door(F["front"], 3.9, 0.05, OXIDE, trim)
    m.window(F["front"], 1.4, 1.5, 1.1, 1.5, trim, curtain=0.22)
    m.window(F["front"], 6.4, 1.5, 1.1, 1.5, trim, curtain=0.35)
    for a, lit in zip(ups, (False, True, False)):
        m.window(F["front"], a, 4.15, 0.95, 1.35, trim, lit=lit, curtain=0.2)
    for side in ("left", "right"):
        for a in (1.8, 5.2):
            for z in (1.5, 4.15):
                m.window(F[side], a, z, 0.95, 1.35, trim, lit=(a, z) == (1.8, 1.5))
    for a in ups:  # louvred shutters
        for s in (-1, 1):
            e = a + s * 0.82
            m.fbox(F["front"], e - 0.22, e + 0.22, 3.45, 4.85, 0.03, 0.07, m.jit(OXIDE, 0.08))
    hip_roof(m, W, D, B + H, rise, TAR, trim, missing=0.02)
    porch(m, -x + 0.2, x - 0.2, -y, B, 1.9, 2.4, TAR, trim, 6)
    railing(m, (-x + 0.35, -y - 1.78), (-0.85, -y - 1.78), B, trim)
    railing(m, (0.85, -y - 1.78), (x - 0.35, -y - 1.78), B, trim)
    m.chimney(2.6, 1.1, B + H + 0.6, B + H + rise + 0.8, w=0.9, d=0.6)
    stoop(m, 0.0, -y - 1.9, B - 0.04, 1.6, depth=0.3)
    m.box((1.75, -y - 1.95, B + 0.9), (0.62, 0.03, 0.3), ENAMEL)  # his plate
    m.box((1.75, -y - 1.97, B + 0.9), (0.44, 0.02, 0.05), INK)
    plot(m, -4.6, 4.6, -7.0, 5.0, 0.0, -y - 2.5)
    return night(m, sag=0.04), 18.0, 3.4


def tall_house():
    """Tall and narrow. The lodgers' shutters were banging, and one is still on its way back."""
    m = Model("LowTownTallHouse", 213)
    W, D, B, H, rise = 5.6, 5.4, 0.45, 5.1, 2.7
    x, y, trim = W / 2, D / 2, BONE
    F = shell(m, W, D, B, H, BLUE, {"front": [(0.9, 2.1, 0, 2.3), hole(4.1, 1.5, 1.0, 1.4), hole(1.5, 4.1, 0.85, 1.3), hole(4.1, 4.1, 0.85, 1.3), hole(2.8, 6.3, 0.6, 0.8)],
                                   "left": [hole(1.6, 4.1, 0.8, 1.3), hole(3.8, 1.5, 0.8, 1.3)], "right": [hole(1.6, 1.5, 0.8, 1.3), hole(3.8, 4.1, 0.8, 1.3)]}, rise, "y")
    f = F["front"]
    open_door(m, f, 1.5, 0.05, MUSTARD, trim, wide=2.2)
    m.window(f, 4.1, 1.5, 1.0, 1.4, trim, lit=False)
    m.window(f, 1.5, 4.1, 0.85, 1.3, trim, curtain=0.4)
    m.window(f, 4.1, 4.1, 0.85, 1.3, trim, lit=False, curtain=0)
    m.window(f, 2.8, 6.3, 0.6, 0.8, trim, curtain=0)
    m.window(F["left"], 1.6, 4.1, 0.8, 1.3, trim, lit=False)
    m.window(F["left"], 3.8, 1.5, 0.8, 1.3, trim)
    m.window(F["right"], 1.6, 1.5, 0.8, 1.3, trim, lit=False)
    m.window(F["right"], 3.8, 4.1, 0.8, 1.3, trim)
    for a, s, swing in ((1.5, -1, 0.12), (1.5, 1, 0.9), (4.1, -1, 1.5), (4.1, 1, 0.3)):
        hinge = f.pt(a + s * 0.44, 3.42, 0.07)
        S = Frame(hinge, f.u * (s * math.cos(swing)) + f.n * math.sin(swing))
        m.fbox(S, 0, 0.44, 0, 1.36, -0.018, 0.018, m.jit(OXIDE, 0.06))
        for k in range(8):
            m.fbox(S, 0.05, 0.39, 0.08 + k * 0.155, 0.17 + k * 0.155, -0.03, 0.03, m.jit(OXIDE, 0.14))
    roof(m, W, D, B + H, rise, TAR, trim, "y", missing=0.05)
    m.chimney(1.5, 1.4, B + H + 0.6, B + H + rise + 0.6, w=0.7, d=0.55)
    stoop(m, -x + 1.5, -y, B - 0.03, 1.7)
    torn_off(m, (0.6, -1.0, B + H + rise), TAR, n=22, reach=(0.6, 5.0), wind=(0.7, -0.2))
    plot(m, -4.2, 4.9, -6.2, 3.9, -x + 1.5, -y - 1.6)
    picket(m, -4.1, 4.8, -5.95, (-x + 0.75, -x + 2.25), ENAMEL)
    return night(m, sag=0.0, lean=(0.05, 0)), 17.0, 3.6


def cottage():
    """A small house with the washing out. It was drying weather until it wasn't."""
    m = Model("LowTownCottage", 214)
    W, D, B, H, rise = 6.2, 5.0, 0.4, 2.5, 2.2
    x, y, trim = W / 2, D / 2, BONE
    F = shell(m, W, D, B, H, MUSTARD, {"front": [(3.9, 5.1, 0, 2.25), hole(1.8, 1.4, 1.2, 1.2)], "left": [hole(2.5, 1.4, 0.9, 1.1), hole(2.5, 3.3, 0.6, 0.7)],
                                      "right": [hole(2.5, 1.4, 0.9, 1.1)]}, rise)
    m.door(F["front"], 4.5, 0.05, BLUE, trim)
    m.window(F["front"], 1.8, 1.4, 1.2, 1.2, trim, bars=(2, 1), curtain=0.28)
    m.window(F["left"], 2.5, 1.4, 0.9, 1.1, trim, lit=False)
    m.window(F["left"], 2.5, 3.3, 0.6, 0.7, trim, curtain=0)
    m.window(F["right"], 2.5, 1.4, 0.9, 1.1, trim)
    roof(m, W, D, B + H, rise, OXIDE, trim, missing=0.025)
    m.chimney(-2.2, 0.0, B + H + 1.6, B + H + rise + 0.6, w=0.55, d=0.5)
    # A small hood over the door.
    m.slope((0.6, -y - 0.95, 2.62), (2.2, -y - 0.95, 2.62), (0.6, -y + 0.02, 3.05), (2.2, -y + 0.02, 3.05), OXIDE)
    for bx in (0.7, 2.1):
        m.tube([(bx, -y - 0.85, 2.58), (bx, -y - 0.03, 1.95)], 0.03, m.jit(trim), 6)
    stoop(m, 1.4, -y, B - 0.03, 1.5, depth=0.7)
    p, q = Vector((-4.2, -5.1, 2.0)), Vector((0.2, -4.7, 2.05))
    for c in (p, q):
        m.tube([(c.x, c.y, -0.4), (c.x, c.y, c.z + 0.05)], 0.05, m.jit(WET), 7)
        m.tube([(c.x, c.y - 0.45, c.z), (c.x, c.y + 0.45, c.z)], 0.03, m.jit(WET), 6)
    for off, things in ((-0.38, ((0.05, 0.40, CLOTH), (0.46, 0.92, mix(BLUE, CLOTH, 0.5)))), (0.38, ((0.12, 0.30, mix(OXIDE, CLOTH, 0.3)), (0.36, 0.56, CLOTH), (0.62, 0.95, mix(MUSTARD, CLOTH, 0.6))))):
        a, b = p + Vector((0, off, 0)), q + Vector((0, off, 0))
        at = lambda t: a.lerp(b, t) - Vector((0, 0, 0.18 * 4 * t * (1 - t)))  # noqa: E731,B023
        m.tube([at(i / 10) for i in range(11)], 0.008, m.jit(DRY), 4)
        for k, (t0, t1, c) in enumerate(things):
            sheet(m, at(t0), at(t1) - at(t0), 1.45, c, (0.28, 0.72, 0.62), k * 2.1 + off)
    plot(m, -4.65, 4.65, -6.2, 4.0, 1.4, -y - 1.4)
    picket(m, -4.5, 4.5, -5.95, (0.65, 2.15), ENAMEL)
    return night(m, sag=0.08), 14.0, 2.0


def barn():
    """The dairy barn, back unbroken, doors wide. The cows had the sense to leave at noon."""
    m = Model("LowTownBarn", 215)
    W, D, B, H, rise = 10.6, 7.2, 0.0, 3.5, 3.3
    x, y, trim = W / 2, D / 2, BONE
    gate = (3.6, 7.0, 0, 2.9)
    F = {"front": Frame((-x, -y, 0), (1, 0, 0)), "right": Frame((x, -y, 0), (0, 1, 0)), "back": Frame((x, y, 0), (-1, 0, 0)), "left": Frame((-x, y, 0), (0, -1, 0))}
    m.core(-x, x, -y, y, -0.15, H)
    for side, L in (("front", W), ("right", D), ("back", W), ("left", D)):
        end = side in ("left", "right")
        m.battens(F[side], L, H - (0 if end else 0.1), OXIDE, [gate] if side == "front" else [hole(D / 2, 1.6, 0.9, 0.9)] if end else [], board=0.3)
        if end:
            m.clapboard(Frame(F[side].o + Vector((0, 0, H)), F[side].u), L, 0.02, OXIDE, [(D / 2 - 0.7, D / 2 + 0.7, 0.35, 1.75)], gable=rise, row=0.24)
            both(m, [F[side].pt(0.02, H, -0.015), F[side].pt(L - 0.02, H, -0.015), F[side].pt(L / 2, H + rise - 0.04, -0.015)], TAR)
            m.window(F[side], D / 2, 1.6, 0.9, 0.9, trim, lit=side == "left", curtain=0)
            m.window(F[side], D / 2, H + 1.05, 1.1, 1.2, trim, lit=side == "left", curtain=0)
    f = F["front"]
    m.fbox(f, gate[0], gate[1], 0, 2.9, -0.012, 0.004, tuple(c * 0.25 for c in BLACK))
    for a0, z0, a1, z1 in ((gate[0] - 0.06, 0, gate[0] - 0.06, 3.0), (gate[1] + 0.06, 0, gate[1] + 0.06, 3.0), (gate[0] - 0.12, 2.98, gate[1] + 0.12, 2.98)):
        bar(m, f, a0, z0, a1, z1, 0.14, -0.02, 0.08, m.jit(trim, 0.06))
    for hinge, s, swing in ((gate[0], -1, 0.35), (gate[1], 1, 0.75)):
        D_ = Frame(f.pt(hinge, 0.05, 0.1), f.u * (s * math.cos(swing)) + f.n * math.sin(swing))
        for i in range(7):
            m.fbox(D_, i * 0.24, i * 0.24 + 0.228, 0, 2.8, -0.02, 0.02, m.jit(OXIDE, 0.14))
        for a0, z0, a1, z1 in ((0.05, 0.2, 1.63, 2.6), (0.05, 2.6, 1.63, 0.2), (0, 0.12, 1.68, 0.12), (0, 2.68, 1.68, 2.68)):
            for d0, d1 in ((0.02, 0.05), (-0.05, -0.02)):
                bar(m, D_, a0, z0, a1, z1, 0.13, d0, d1, m.jit(trim, 0.06))
    roof(m, W, D, H, rise, mix(STONE, TAR, 0.4), trim, missing=0.02)
    # Louvred cupola.
    top = H + rise
    m.box((1.2, 0, top + 0.2), (0.95, 0.95, 1.3), TAR)
    for i in range(4):
        q = Frame(((0.7, -0.5, 0), (1.7, -0.5, 0), (1.7, 0.5, 0), (0.7, 0.5, 0))[i], ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0))[i])
        m.fbox(q, -0.03, 0.09, top - 0.4, top + 0.85, -0.05, 0.03, m.jit(trim))
        for h in range(6):
            m.fbox(q, 0.09, 1.0, top + 0.12 + h * 0.115, top + 0.2 + h * 0.115, 0, 0.045, m.jit(trim, 0.12), d1_top=0.0)
    keep, m.M = m.M, m.M @ Matrix.Translation((1.2, 0, 0))
    hip_roof(m, 1.0, 1.0, top + 0.85, 0.65, mix(STONE, TAR, 0.4), trim, over=0.16)
    m.M = keep
    for i in range(9):  # hay the draught had pulled out of the door
        c = (m.rng.uniform(-2.2, 1.8), -y - m.rng.uniform(0.3, 2.2), m.rng.uniform(0.02, 0.05))
        m.box(c, (m.rng.uniform(0.3, 0.7), m.rng.uniform(0.2, 0.5), 0.06), m.jit(mix(MUSTARD, DRY, 0.5), 0.2), rot=(0, 0, m.rng.uniform(0, 3)))
    for hx, hy, r in ((3.6, -y - 0.75, 0.2), (4.55, -y - 0.9, -0.15)):
        m.box((hx, hy, 0.26), (0.85, 0.5, 0.5), m.jit(mix(MUSTARD, DRY, 0.4), 0.1), rot=(0, 0, r))
        for k in (-0.2, 0.2):
            m.box((hx, hy, 0.26), (0.02, 0.515, 0.515), m.jit(DRY), rot=(0, 0, r)) if k < 0 else None
    for F_, L in ((Frame((-6.6, -6.4, 0), (1, 0, 0)), 13.2), (Frame((6.6, -6.4, 0), (0, 1, 0)), 10.7), (Frame((6.6, 4.3, 0), (-1, 0, 0)), 13.2), (Frame((-6.6, 4.3, 0), (0, -1, 0)), 10.7)):
        gap = [(5.0, 8.2, -0.03, 1)] if F_.n.y < -0.5 else []
        masonry(m, F_, L, -1.1, 0.0, STONE, gap)
        masonry(m, F_, L, 0.0, 0.07, STONE, gap, h=(0.07, 0.08), w=(0.45, 0.9), depth=0.1)
    m.box((0, -6.9, -0.42), (3.0, 1.1, 0.6), m.jit(STONE, 0.08), rot=(0.12, 0, 0))
    return night(m, sag=0.06), 19.0, 2.6


def shop():
    """Pell Mercantile, open late."""
    m = Model("LowTownMercantile", 216)
    W, D, B, H, face = 8.2, 7.4, 0.3, 3.3, 5.6
    x, y, trim, front = W / 2, D / 2, BONE, mix(BLUE, SAGE, 0.3)
    m.core(-x, x, -y, y, -0.15, H)
    for o, u, L in (((x, -y, 0), (0, 1, 0), D), ((x, y, 0), (-1, 0, 0), W), ((-x, y, 0), (0, -1, 0), D)):
        m.clapboard(Frame(o, u), L, H, SAGE, row=0.17)
    for s in (-1, 1):
        both(m, [(s * x, -y, H), (s * x, y, H), (s * x, -y, H + 1.05)], m.jit(SAGE))
    m.slope((x + 0.2, y + 0.3, H - 0.03), (-x - 0.2, y + 0.3, H - 0.03), (x + 0.2, -y + 0.1, H + 1.1), (-x - 0.2, -y + 0.1, H + 1.1), TAR)
    F = Frame((-x, -y, 0), (1, 0, 0))
    m.box((0, -y + 0.12, face / 2), (W - 0.02, 0.22, face), TAR)
    m.battens(F, W, face, front, [hole(1.75, 1.65, 2.3, 1.75), hole(6.45, 1.65, 2.3, 1.75), (3.45, 4.75, 0, 2.6)], board=0.28)
    for a in (1.75, 6.45):
        m.window(F, a, 1.65, 2.3, 1.75, trim, bars=(3, 1), curtain=0)
        for k in range(7):  # the window display
            h = m.rng.uniform(0.12, 0.42)
            m.fbox(F, a - 1.0 + k * 0.28, a - 0.8 + k * 0.28, 0.79, 0.79 + h, 0.012, 0.03, m.jit(BLACK, 0.3))
    open_door(m, F, 4.1, B, OXIDE, trim, w=1.05, h=2.15, wide=2.0)
    m.fbox(F, -0.18, W + 0.18, face - 0.2, face, -0.25, 0.4, m.jit(trim), d1_top=0.46)
    m.fbox(F, -0.08, W + 0.08, face - 0.38, face - 0.2, -0.02, 0.2, m.jit(trim))
    for i in range(9):
        a = 0.25 + i * (W - 0.5) / 8
        m.fbox(F, a - 0.07, a + 0.07, face - 0.62, face - 0.2, 0, 0.12, m.jit(trim, 0.1), d1_top=0.36)
    m.fbox(F, 0.3, W - 0.3, 3.75, 4.75, 0.04, 0.08, m.jit(OXIDE, 0.05))
    m.text(F, "PELL MERCANTILE", W / 2, 4.25, 0.82, 0.088, ENAMEL)
    # A striped awning over a boardwalk.
    n = 20
    for i in range(n):
        a0, a1 = 0.25 + (W - 0.5) * i / n, 0.25 + (W - 0.5) * (i + 1) / n
        c = m.jit(ENAMEL if i % 2 else mix(OXIDE, RED, 0.3), 0.05)
        both(m, [F.pt(a0, 2.85, 1.75), F.pt(a1, 2.85, 1.75), F.pt(a1, 3.45, 0.06), F.pt(a0, 3.45, 0.06)], c)
        lift = 0.05 * math.sin(i * 0.9)  # the fringe is mid-flutter
        both(m, [F.pt(a0, 2.6 + lift, 1.75 + lift), F.pt(a1, 2.6 + lift, 1.75 + lift), F.pt(a1, 2.85, 1.75), F.pt(a0, 2.85, 1.75)], c)
    m.planks(-x, x, -y - 1.95, -y, B - 0.04, DRY, along="y", width=0.16)
    m.box((0, -y - 0.98, 0.05), (W - 0.1, 1.85, 0.42), TAR)
    for a in (0.3, 2.85, 5.35, W - 0.3):
        m.tube([F.pt(a, B - 0.05, 1.72), F.pt(a, 2.86, 1.72)], 0.05, m.jit(trim, 0.05), 8)
    for bx in (-3.45, -2.8):
        m.tube([(bx, -y - 0.55, B + h) for h in (0, 0.25, 0.6, 0.85)], [0.24, 0.3, 0.3, 0.25], m.jit(WET), 12)
        for h in (0.18, 0.64):
            m.tube([(bx, -y - 0.55, B + h), (bx, -y - 0.55, B + h + 0.045)], 0.305, m.jit(RUST), 12, caps=False)
    for i, (bx, bz) in enumerate(((2.7, 0.2), (3.3, 0.2), (3.0, 0.6))):
        m.box((bx, -y - 0.5, B + bz), (0.55, 0.45, 0.38), m.jit(DRY, 0.12), rot=(0, 0, 0.1 * i))
    for i in range(3):
        m.box((0.05, -y - 2.1 - i * 0.29, B * (2 - i) / 3 - 0.1), (1.9, 0.3, 0.3), m.jit(DRY, 0.1))
    for F_, L in ((Frame((-4.3, -7.4, 0), (1, 0, 0)), 8.6), (Frame((4.3, -7.4, 0), (0, 1, 0)), 11.4), (Frame((4.3, 4.0, 0), (-1, 0, 0)), 8.6), (Frame((-4.3, 4.0, 0), (0, -1, 0)), 11.4)):
        gap = [(3.0, 5.6, -0.03, 1)] if F_.n.y < -0.5 else []
        masonry(m, F_, L, -0.85, 0.0, STONE, gap)
        masonry(m, F_, L, 0.0, 0.07, STONE, gap, h=(0.07, 0.08), w=(0.45, 0.9), depth=0.1)
    m.box((0, -7.73, -0.31), (2.6, 0.62, 0.42), m.jit(STONE, 0.08))
    return night(m, sag=0.05), 17.0, 2.7


def chapel_1954():
    """The bell had started to ring the warning. It is still on its first swing."""
    m = Model("LowTownChapel", 217)
    clean = mix(STONE, BONE, 0.2)
    h = tower(m, Matrix.Identity(4), 0.0, lambda z: mix(clean, INK, max(0.0, 0.25 - z * 0.1)), (1.05, 3.25, -1, 2.95), (1.45, 1.75, 2.9),
              INK, mix(MUSTARD, RUST, 0.3), TAR, 0.01)
    m.M = Matrix.Identity(4)
    W, y0, y1, H, rise = 8.0, 1.9, 13.6, 3.6, 3.7
    D, mid = y1 - y0, (y0 + y1) / 2
    m.M = Matrix.Translation((0, mid, 0))
    F = shell(m, W, D, 0.5, H, BONE, {s: [(a - 0.55, a + 0.55, 0.45, 2.95) for a in (2.4, 5.2, 8.0, 10.2)] for s in ("left", "right")}, rise, "y", trim=STONE)
    for s in ("left", "right"):
        for a in (2.4, 5.2, 8.0, 10.2):
            lancet(m, F[s], a, 1.65, 0.8, 2.3, STONE, OLDGLOW)
    roof(m, W, D, 0.5 + H, rise, TAR, STONE, "y")
    m.M = Matrix.Identity(4)
    for i in range(3):
        m.box((0, -h - 0.35 - i * 0.34, (0.34 - i * 0.12) / 2 - 0.2), (3.2 + i * 0.5, 0.72, 0.34 - i * 0.12 + 0.4), m.jit(STONE, 0.08))
    return night(m, sag=0), 34.0, 8.6


def gas_lamp():
    """The Lamplighter lit these at dusk, one by one, on the last evening."""
    m = Model("LowTownLamp", 218)
    lamp_post(m, INK, -0.4)
    m.tube([(0, 0, 0.0), (0, 0, 0.09)], [0.26, 0.2], m.jit(STONE), 12)
    return night(m, sag=0), 7.0, 1.9


MODELS = {"low_teacher": teacher, "low_doctor": doctor, "low_tall": tall_house, "low_cottage": cottage, "low_barn": barn, "low_shop": shop,
          "low_chapel": chapel_1954, "low_lamp": gas_lamp}
