"""Old Pell, flooded in 1954 and now coming back up. Only the tops of things clear the mud."""
from kit import *  # noqa: F401,F403
from parts import *  # noqa: F401,F403
from houses import lancet

DEEP = -1.0  # everything carries on this far below the mud
SCUM = mix(SILT, LAKEBED, 0.8)


def drown(colour, k=0.42):
    """Thirty-three years under water takes most of the colour out."""
    return mix(colour, mix(STONE, WEED, 0.55), k)


def tilt(x, y, sink=0.0):
    return Matrix.Translation((0, 0, -sink)) @ Matrix.Rotation(x, 4, "X") @ Matrix.Rotation(y, 4, "Y")


def surface(m, **kw):
    m.c[:m.mud_from] = [drown(c, 0.3) for c in m.c[:m.mud_from]]  # chimneys and curtains fade with everything else
    return m.finish(dirt_height=0.9, dirt_colour=SCUM, dirt_most=0.8, **kw)


def body(m, W, D, H, rise, wall, roof, front_holes=(), back_holes=(), gable_windows=(), front=(), missing=0.06, boards=True):
    """Walls, gables and a holed roof with the ridge along X. Returns wall frames that start at DEEP."""
    x, y, k = W / 2, D / 2, rise / (D / 2)
    F = {"front": Frame((-x, -y, DEEP), (1, 0, 0)), "right": Frame((x, -y, DEEP), (0, 1, 0)),
         "back": Frame((x, y, DEEP), (-1, 0, 0)), "left": Frame((-x, y, DEEP), (0, -1, 0))}
    m.core(-x, x, -y, y, DEEP - 0.3, H)
    for side, L in (("front", W), ("right", D), ("back", W), ("left", D)):
        ends = side in ("left", "right")
        holes = list(gable_windows) if side == "left" else list(front) if side == "front" else []
        if boards:
            m.clapboard(F[side], L, H - DEEP - (0 if ends else 0.08), wall, holes, gable=rise if ends else 0.0, row=0.2)
        else:
            m.battens(F[side], L, H - DEEP - (0 if ends else 0.1), wall, holes, board=0.32)
            if ends:
                m.clapboard(Frame(F[side].o + Vector((0, 0, H - DEEP)), F[side].u), L, 0.02, wall,
                            [(a, b, c - H + DEEP, d - H + DEEP) for a, b, c, d in holes], gable=rise, row=0.24)
        if ends:
            both(m, [F[side].pt(0.02, H - DEEP, -0.02), F[side].pt(L - 0.02, H - DEEP, -0.02), F[side].pt(L / 2, H - DEEP + rise - 0.05, -0.02)], TAR)
    for cx in (-x, x):
        for cy in (-y, y):
            m.box((cx, cy, (H + DEEP) / 2 - 0.07), (0.15, 0.15, H - DEEP - 0.14), m.jit(drown(BONE), 0.06))
    ex, ey, ez, top = x + 0.3, y + 0.35, H - 0.35 * k, H + rise
    ruin_slope(m, (-ex, -ey, ez), (ex, -ey, ez), (-ex, 0, top), (ex, 0, top), roof, front_holes, missing)
    ruin_slope(m, (ex, ey, ez), (-ex, ey, ez), (ex, 0, top), (-ex, 0, top), roof, back_holes, missing)
    a = -ex
    while a < ex:  # ridge tiles, where they held
        b = min(a + m.rng.uniform(0.35, 0.5), ex)
        if m.rng.random() > 0.22:
            for s in (-1, 1):
                m.box(((a + b) / 2, s * 0.08, top + 0.015), (b - a - 0.015, 0.2, 0.035), m.jit(roof, 0.16), rot=(-s * math.atan(k), 0, 0))
        a = b
    for gx in (-ex, ex):
        for s in (-1, 1):
            beam(m, (gx, s * ey, ez - 0.16), (gx, 0, top - 0.16), 0.045, 0.16, m.jit(drown(BONE), 0.08))
    for _ in range(int(W * 1.6)):
        s, wx = m.rng.choice((-1, 1)), m.rng.uniform(-ex, ex)
        weed(m, (wx, s * (ey + 0.03), ez + 0.02), m.rng.uniform(0.2, 0.9), m.rng.uniform(-0.6, 0.6))
    return F


def lantern(m, p):
    """Still lit, and nobody has been here to light it."""
    x, y, z = p
    m.tube([(x, y, z + 0.5), (x, y, z + 0.2)], 0.008, BLACK, 4)
    m.box((x, y, z), (0.15, 0.15, 0.22), rgb("73FFB8"), mat=OLDGLOW)
    for h, w in ((0.13, 0.21), (-0.13, 0.2)):
        m.box((x, y, z + h), (w, w, 0.045), BLACK)


def drowned_a():
    """The schoolteacher's house. The attic lamp is on."""
    m = Model("OldPellHouseA", 111)
    m.M = tilt(0.03, 0.055)
    F = body(m, 7.6, 6.0, 1.0, 3.1, drown(BONE, 0.35), drown(OXIDE), [(0.66, 0.52, 0.17, 0.34)], [(0.3, 0.7, 0.1, 0.2)],
             [hole(3.0, 2.95, 0.8, 1.1)])
    m.window(F["left"], 3.0, 2.95, 0.8, 1.1, drown(BONE, 0.3), glow=OLDGLOW, curtain=0)
    m.chimney(-1.9, 0.5, 2.6, 4.75)
    lantern(m, (1.3, -0.95, 2.15))
    m.M = Matrix.Identity(4)
    mound(m, 3.8, 3.0, 0.75)
    return surface(m, sag=0.14), 15.0, 1.8


def drowned_b():
    """The doctor's: broad, comfortable, and listing like a ship."""
    m = Model("OldPellHouseB", 112)
    m.M = tilt(0.05, -0.105, 0.1)
    W, D, H, rise = 9.0, 7.5, 0.35, 2.6
    x, y, k = W / 2, D / 2, 2.6 / 3.75
    wall, roof_c, trim = drown(SAGE, 0.3), drown(TAR, 0.35), drown(BONE, 0.35)
    m.core(-x, x, -y, y, DEEP - 0.3, H)
    for o, u, L in (((-x, -y, DEEP), (1, 0, 0), W), ((x, -y, DEEP), (0, 1, 0), D), ((x, y, DEEP), (-1, 0, 0), W), ((-x, y, DEEP), (0, -1, 0), D)):
        m.clapboard(Frame(o, u), L, H - DEEP, wall, row=0.2)
    hip_roof(m, W, D, H, rise, roof_c, trim, missing=0.11)
    # Two dormers. Somebody is awake in one of them.
    for dx, lit in ((-1.9, True), (1.9, False)):
        fy, z0, zw, zr, hw = -2.75, 0.95, 2.3, 2.9, 0.8
        back = lambda z: -y + (z - H) / k  # noqa: E731
        d = Frame((dx - hw, fy, z0), (1, 0, 0))
        m.hexa([(dx - hw + 0.02, fy + 0.01, z0), (dx + hw - 0.02, fy + 0.01, z0), (dx + hw - 0.02, back(zw), z0), (dx - hw + 0.02, back(zw), z0),
                (dx - hw + 0.02, fy + 0.01, zw), (dx + hw - 0.02, fy + 0.01, zw), (dx + hw - 0.02, back(zw), zw), (dx - hw + 0.02, back(zw), zw)], TAR)
        m.clapboard(d, 2 * hw, zw - z0, wall, [hole(hw, 0.68, 0.8, 0.9)], gable=zr - zw)
        both(m, [d.pt(0.02, zw - z0, -0.01), d.pt(2 * hw - 0.02, zw - z0, -0.01), d.pt(hw, zr - z0 - 0.03, -0.01)], TAR)
        m.window(d, hw, 0.68, 0.8, 0.9, trim, lit=lit, glow=OLDGLOW, curtain=0.25 if lit else 0)
        for s in (-1, 1):
            side = Frame((dx + s * hw, fy if s > 0 else back(zw), z0), (0, s, 0))
            m.clapboard(side, back(zw) - fy, zw - z0, wall)
            ex, ez = dx + s * (hw + 0.2), zw - 0.2 * (zr - zw) / hw
            low, high = [(ex, fy - 0.22, ez), (ex, back(ez), ez)], [(dx, fy - 0.22, zr), (dx, back(zr), zr)]
            if s < 0:
                low, high = low[::-1], high[::-1]
            m.slope(*low, *high, roof_c, missing=0.08)
    m.chimney(3.0, 1.1, 1.4, 3.7, w=0.9, d=0.6)
    for _ in range(16):
        wx = m.rng.uniform(-x, x)
        weed(m, (wx, -y - 0.45, H - 0.25), m.rng.uniform(0.2, 0.6), m.rng.uniform(-0.6, 0.6))
    m.M = Matrix.Identity(4)
    mound(m, x, y, 0.8)
    return surface(m, sag=0.1), 16.0, 1.5


def drowned_c():
    """Tall and narrow, with most of the roof gone. The bones show best from the shore."""
    m = Model("OldPellHouseC", 113)
    m.M = tilt(-0.04, 0.085)
    wall = drown(BLUE, 0.3)
    F = body(m, 5.6, 5.4, 2.7, 2.7, wall, drown(TAR, 0.35), [(0.42, 0.62, 0.42, 0.55)], [(0.62, 0.6, 0.36, 0.5)],
             [hole(1.6, 2.4, 0.8, 1.3), hole(3.8, 2.4, 0.8, 1.3), hole(2.7, 4.6, 0.6, 0.8)], [hole(1.5, 2.4, 0.8, 1.3), hole(4.1, 2.4, 0.8, 1.3)])
    trim = drown(BONE, 0.35)
    m.window(F["left"], 1.6, 2.4, 0.8, 1.3, trim, lit=False, curtain=0)
    m.window(F["left"], 3.8, 2.4, 0.8, 1.3, trim, glow=OLDGLOW, curtain=0.3)
    m.window(F["left"], 2.7, 4.6, 0.6, 0.8, trim, lit=False, curtain=0)
    m.window(F["front"], 1.5, 2.4, 0.8, 1.3, trim, lit=False, curtain=0)
    m.window(F["front"], 4.1, 2.4, 0.8, 1.3, trim, lit=False, curtain=0)
    for side, a, s, off in (("left", 1.6, -1, 0.0), ("left", 1.6, 1, 0.22), ("left", 3.8, 1, 0.0), ("front", 1.5, -1, 0.0), ("front", 4.1, 1, -0.2)):
        e = a + s * 0.72  # shutters, some on one hinge
        bar(m, F[side], e - off / 2, 1.75, e + off / 2, 3.05, 0.38, 0.045, 0.075, m.jit(drown(OXIDE, 0.3), 0.1))
    m.chimney(1.7, 1.6, 2.7, 6.1, w=0.7, d=0.55)
    m.M = Matrix.Identity(4)
    mound(m, 2.8, 2.7, 0.8)
    return surface(m, sag=0.05), 15.0, 2.8


def drowned_d():
    """The dairy barn. Its back broke some time in the sixties, with nobody there to hear it."""
    m = Model("OldPellBarn", 114)
    m.M = tilt(0.02, 0.03)
    wall, roof_c = drown(OXIDE, 0.25), drown(STONE, 0.25)
    F = body(m, 11.0, 7.0, 0.8, 3.5, wall, roof_c, [(0.72, 0.5, 0.11, 0.3), (0.2, 0.75, 0.06, 0.16)], [(0.45, 0.6, 0.16, 0.3)],
             [(2.75, 4.25, 2.1, 3.75)], missing=0.09, boards=False)
    # Loft door, hanging open.
    L = F["left"]
    m.fbox(L, 2.75, 4.25, 2.1, 3.75, -0.03, -0.012, rgb("0E0D0C"))
    for a0, z0, a1, z1 in ((2.7, 2.05, 2.7, 3.85), (4.3, 2.05, 4.3, 3.85), (2.65, 3.8, 4.35, 3.8), (2.65, 2.08, 4.35, 2.08)):
        bar(m, L, a0, z0, a1, z1, 0.13, -0.02, 0.07, m.jit(drown(BONE), 0.08))
    hinge, out = L.pt(4.3, 2.1, 0.06), L.n * 1.25 + L.u * 0.75
    D = Frame(hinge, out)
    for i in range(6):
        m.fbox(D, i * 0.24, i * 0.24 + 0.225, 0.02, 1.62, -0.02, 0.02, m.jit(wall, 0.15))
    bar(m, D, 0.05, 0.15, 1.35, 1.5, 0.12, 0.02, 0.045, m.jit(drown(BONE), 0.08))
    bar(m, L, 3.5, 4.0, 3.5, 4.12, 0.1, -0.02, 0.95, m.jit(WET))
    m.tube([L.pt(3.5, 4.0, 0.85), L.pt(3.5, 3.45, 0.85)], 0.014, m.jit(DRY), 4)
    lantern(m, tuple(L.pt(3.5, 3.02, 0.85)))
    # Louvred cupola.
    m.M = m.M @ Matrix.Translation((1.4, 0, 4.1))
    m.box((0, 0, 0.35), (0.95, 0.95, 1.3), TAR)
    for i in range(4):
        q = Frame(((-0.5, -0.5, 0), (0.5, -0.5, 0), (0.5, 0.5, 0), (-0.5, 0.5, 0))[i], ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0))[i])
        m.fbox(q, -0.03, 0.09, -0.3, 1.0, -0.05, 0.03, m.jit(drown(BONE)))
        for h in range(6):
            if (i, h) != (0, 3):
                m.fbox(q, 0.09, 1.0, 0.3 + h * 0.115, 0.38 + h * 0.115, 0, 0.045, m.jit(drown(BONE), 0.12), d1_top=0.0)
    hip_roof(m, 1.0, 1.0, 1.0, 0.65, roof_c, drown(BONE), over=0.16, missing=0.05)
    m.M = Matrix.Identity(4)
    mound(m, 5.5, 3.5, 0.8)
    return surface(m, sag=0.55), 18.0, 1.9


def drowned_e():
    """A small house with the washing still out."""
    m = Model("OldPellCottage", 115)
    m.M = tilt(0.02, -0.05)
    F = body(m, 6.2, 5.0, 0.75, 2.4, drown(MUSTARD, 0.35), drown(OXIDE, 0.55), [(0.2, 0.6, 0.1, 0.25)], [(0.6, 0.5, 0.2, 0.3)],
             [hole(2.5, 2.55, 0.8, 0.85)])
    trim = drown(BONE, 0.35)
    m.window(F["left"], 2.5, 2.55, 0.8, 0.85, trim, glow=OLDGLOW, curtain=0.28)
    m.chimney(-2.3, 0.0, 2.7, 4.0, w=0.55, d=0.5)
    m.tube([(1.3, -0.7, 2.6), (1.3, -0.7, 3.55)], 0.06, m.jit(RUST), 8)
    m.M = Matrix.Identity(4)
    # The porch roof came down in one piece.
    ruin_slope(m, (-2.9, -4.9, 0.02), (0.6, -5.05, 0.10), (-2.7, -3.05, 0.62), (0.7, -3.1, 0.55), drown(OXIDE, 0.55), [(0.75, 0.4, 0.16, 0.4)], 0.12)
    m.tube([(0.9, -4.6, -0.3), (0.75, -4.4, 1.5)], 0.055, m.jit(drown(BONE)), 7)
    # Washing line. What hangs on it now is weed.
    p, q = Vector((-5.6, -3.4, 1.75)), Vector((-4.7, 2.6, 1.6))
    for c, lean in ((p, 0.12), (q, -0.08)):
        m.tube([(c.x + lean * 0.8, c.y, -0.5), (c.x, c.y, c.z + 0.05)], 0.05, m.jit(WET), 7)
        m.tube([(c.x - 0.5, c.y, c.z + 0.03), (c.x + 0.5, c.y, c.z - 0.02)], 0.03, m.jit(WET), 6)
    for off in (-0.4, 0.4):
        a, b, line = p + Vector((off, 0, 0)), q + Vector((off, 0, 0)), []
        for i in range(9):
            t = i / 8
            line.append(a.lerp(b, t) - Vector((0, 0, 0.35 * 4 * t * (1 - t))))
        m.tube(line, 0.007, m.jit(DRY), 4)
        for i in range(1, 8):
            if m.rng.random() < 0.8:
                for _ in range(3):
                    weed(m, line[i] + Vector((0, m.rng.uniform(-0.18, 0.18), 0)), m.rng.uniform(0.5, 1.05), m.rng.uniform(-0.3, 0.3))
    # The tips of a picket fence.
    for i in range(22):
        if m.rng.random() < 0.74:
            h = m.rng.uniform(0.12, 0.42)
            m.box((2.0 + i * 0.17, -4.4 + 0.06 * math.sin(i), h / 2 - 0.2), (0.085, 0.022, h + 0.4), m.jit(drown(BONE), 0.12),
                  rot=(m.rng.uniform(-0.2, 0.2), m.rng.uniform(-0.12, 0.12), 0))
    mound(m, 3.1, 2.5, 0.65)
    return surface(m, sag=0.1), 15.0, 1.3


def mercantile():
    """The shop on the main street, still open according to its sign."""
    m = Model("OldPellMercantile", 116)
    m.M = tilt(0.045, -0.025)
    W, D, H, face = 8.6, 8.0, 2.4, 4.5
    x, y = W / 2, D / 2
    wall, trim, front = drown(SAGE, 0.45), drown(BONE, 0.3), drown(BLUE, 0.3)
    m.core(-x, x, -y, y, DEEP - 0.3, H)
    for o, u, L in (((x, -y, DEEP), (0, 1, 0), D), ((x, y, DEEP), (-1, 0, 0), W), ((-x, y, DEEP), (0, -1, 0), D)):
        m.clapboard(Frame(o, u), L, H - DEEP, wall, row=0.2)
    for s in (-1, 1):
        both(m, [(s * x, -y, H), (s * x, y, H), (s * x, -y, 3.45)], m.jit(wall))
    ruin_slope(m, (x + 0.2, y + 0.3, H - 0.03), (-x - 0.2, y + 0.3, H - 0.03), (x + 0.2, -y + 0.1, 3.5), (-x - 0.2, -y + 0.1, 3.5),
               drown(TAR, 0.35), [(0.35, 0.45, 0.16, 0.28), (0.8, 0.75, 0.1, 0.15)], 0.1)
    F = Frame((-x, -y, DEEP), (1, 0, 0))
    m.box((0, -y + 0.12, (face + DEEP) / 2), (W - 0.02, 0.22, face - DEEP), TAR)
    m.battens(F, W, face - DEEP, front, [hole(2.0, 2.55, 0.95, 1.4), hole(6.6, 2.55, 0.95, 1.4)], board=0.3)
    m.window(F, 2.0, 2.55, 0.95, 1.4, trim, glow=OLDGLOW, curtain=0.32)
    m.window(F, 6.6, 2.55, 0.95, 1.4, trim, lit=False, curtain=0)
    m.fbox(F, -0.18, W + 0.18, 5.42, 5.62, -0.25, 0.4, m.jit(trim), d1_top=0.46)
    m.fbox(F, -0.08, W + 0.08, 5.24, 5.42, -0.02, 0.2, m.jit(trim))
    for i in range(9):
        if i != 6:
            a = 0.25 + i * (W - 0.5) / 8
            m.fbox(F, a - 0.07, a + 0.07, 4.98, 5.42, 0, 0.12, m.jit(trim, 0.1), d1_top=0.36)
    for k in range(3):
        m.fbox(F, 0.35, W - 0.35, 3.82 + k * 0.33, 4.135 + k * 0.33, 0.05, 0.085, m.jit(drown(OXIDE, 0.3), 0.07))
    m.text(F, "PELL MERCANTILE", W / 2, 4.31, 0.86, 0.092, drown(ENAMEL, 0.15), wobble=0.008)
    # The awning rotted off its frame.
    for i in range(6):
        a = 0.7 + i * 1.44
        m.tube([F.pt(a, 1.75, 0.03), F.pt(a + 0.03, 1.55, 1.1), F.pt(a + 0.04, 0.8, 1.9)], 0.022, m.jit(RUST), 5)
        weed(m, F.pt(a + 0.02, 1.6, 0.8), m.rng.uniform(0.3, 0.55), 0.3)
    for h, d in ((1.57, 1.1), (1.18, 1.5)):
        m.tube([F.pt(0.7, h, d), F.pt(7.95, h, d)], 0.02, m.jit(RUST), 5)
    m.M = Matrix.Translation((x + 2.1, -y + 1.0, 0)) @ Matrix.Rotation(0.2, 4, "Y") @ Matrix.Rotation(0.06, 4, "X")
    m.tube([(0, 0, -1.2), (0, 0, 6.9)], [0.15, 0.105], m.jit(drown(WET, 0.3)), 9)
    for h in (6.0, 6.5):
        m.box((0, -0.14, h), (1.9, 0.1, 0.12), m.jit(drown(WET, 0.3)), rot=(0, 0.05, 0))
        for a in (-0.82, -0.4, 0.4, 0.82):
            m.tube([(a, -0.14, h + 0.05), (a, -0.14, h + 0.2)], 0.035, m.jit(drown(ENAMEL, 0.3)), 6)
    m.M = Matrix.Identity(4)
    m.tube([(x + 2.6, -y + 0.6, 6.3), (x + 3.5, -y - 0.8, 3.0), (x + 4.1, -y - 2.2, 0.4), (x + 4.4, -y - 3.0, 0.02)], 0.012, BLACK, 4)
    # A barrel and a crate that floated out and settled.
    m.M = Matrix.Translation((-2.5, -y - 2.3, 0.18)) @ Matrix.Rotation(1.25, 4, "X") @ Matrix.Rotation(0.4, 4, "Y")
    m.tube([(0, 0, h) for h in (-0.45, -0.2, 0.2, 0.45)], [0.26, 0.32, 0.32, 0.26], m.jit(drown(WET, 0.3)), 12)
    for h in (-0.28, 0.28):
        m.tube([(0, 0, h - 0.025), (0, 0, h + 0.025)], 0.318, m.jit(RUST), 12, caps=False)
    m.M = Matrix.Identity(4)
    m.box((1.4, -y - 2.6, 0.12), (0.8, 0.55, 0.5), m.jit(drown(DRY, 0.4)), rot=(0.25, 0.3, 0.5))
    mound(m, x, y, 0.8)
    return surface(m, sag=0.12), 17.0, 2.3


def tower(m, lean, base, stone, doorway, door, iron, brass, roof_c, missing):
    """Clock, belfry and spire. The ruin and the chapel of 1954 are the same tower, thirty-three years apart."""
    h, deck, FULL = 2.15, 10.2, 4.3
    m.M = lean
    m.core(-h, h, -h, h, base - 0.3, deck)
    sides = [Frame((-h, -h, 0), (1, 0, 0)), Frame((h, -h, 0), (0, 1, 0)), Frame((h, h, 0), (-1, 0, 0)), Frame((-h, h, 0), (0, -1, 0))]
    for i, F in enumerate(sides):
        holes = [(1.62, 2.68, 3.2, 5.35)] + ([doorway] if i == 0 else [])
        masonry(m, F, FULL, base, deck, stone, holes, h=(0.27, 0.4), w=(0.45, 0.95), depth=0.09)
        lancet(m, F, 2.15, 4.25, 0.78, 1.85, STONE, GLASS)
        for h0 in (2.6, 6.6):
            m.fbox(F, -0.1, FULL + 0.1, h0, h0 + 0.16, 0, 0.15, m.jit(STONE, 0.08), d1_top=0.11)
    lancet(m, sides[0], 2.15, *door, STONE, GLASS)
    # Eight minutes to midnight, on every face but the back.
    for F in (sides[0], sides[1], sides[3]):
        a, z = FULL / 2, 8.35
        disc(m, F, a, z, 1.12, 0.10, m.jit(STONE), 28)
        disc(m, F, a, z, 0.98, 0.115, rgb("73FFB8"), 28, mat=OLDGLOW)
        ring(m, F.pt(a, z, 0.11), F.u, (0, 0, 1), 1.05, 0.075, [iron], 28, 6)
        for k in range(12):
            t = k * math.pi / 6
            r0 = 0.72 if k % 3 == 0 else 0.8
            bar(m, F, a + r0 * math.sin(t), z + r0 * math.cos(t), a + 0.93 * math.sin(t), z + 0.93 * math.cos(t), 0.075 if k % 3 == 0 else 0.045, 0.11, 0.125, BLACK)
        for degrees, length, wide in ((52 * 6, 0.82, 0.06), ((11 + 52 / 60) * 30, 0.52, 0.09)):
            t = math.radians(degrees)
            bar(m, F, a - 0.14 * math.sin(t), z - 0.14 * math.cos(t), a + length * math.sin(t), z + length * math.cos(t), wide, 0.12, 0.14, BLACK)
        disc(m, F, a, z, 0.08, 0.145, BLACK, 10)
    # Open belfry.
    m.box((0, 0, deck + 0.1), (4.75, 4.75, 0.22), m.jit(STONE, 0.05))
    for sx in (-1, 1):
        for sy in (-1, 1):
            z = deck + 0.21
            while z < 12.75:
                b = min(z + m.rng.uniform(0.3, 0.42), 12.75)
                m.box((sx * 1.75, sy * 1.75, (z + b) / 2), (0.8 + m.rng.uniform(-0.02, 0.05), 0.8 + m.rng.uniform(-0.02, 0.05), b - z - 0.012), m.jit(STONE, 0.14))
                z = b
    for s in (-1, 1):
        m.box((0, s * 1.75, 13.0), (4.3, 0.8, 0.5), m.jit(STONE, 0.08))
        m.box((s * 1.75, 0, 13.0), (0.8, 2.7, 0.5), m.jit(STONE, 0.08))
        for e in (-1, 1):
            m.box((e * 1.22, s * 1.75, 12.6), (0.62, 0.7, 0.3), m.jit(STONE, 0.1), rot=(0, e * 0.785, 0))
            m.box((s * 1.75, e * 1.22, 12.6), (0.7, 0.62, 0.3), m.jit(STONE, 0.1), rot=(-e * 0.785, 0, 0))
    m.box((0, 0, 12.62), (3.2, 0.22, 0.24), m.jit(WET))
    # The bell, stuck in the middle of a swing.
    m.M = lean @ Matrix.Translation((0, 0, 12.5)) @ Matrix.Rotation(0.42, 4, "X")
    m.tube([(0, 0, -z) for z in (1.55, 1.47, 1.2, 0.7, 0.4, 0.26, 0.2)], [0.74, 0.70, 0.55, 0.43, 0.36, 0.2, 0.05], m.jit(brass), 18, caps=False)
    m.tube([(0, 0, -z) for z in (1.54, 1.2, 0.7, 0.45)], [0.70, 0.52, 0.40, 0.05], BLACK, 18, caps=False, inside=True)
    m.tube([(0, 0, -0.5), (0, 0.12, -1.55)], [0.03, 0.05], BLACK, 6)
    m.box((0, 0, -0.08), (1.3, 0.2, 0.3), m.jit(WET))
    ring(m, (0.95, 0, -0.05), (0, 1, 0), (0, 0, 1), 0.72, 0.035, [m.jit(WET)], 24, 5)
    m.M = lean
    m.box((0, 0, 13.34), (4.8, 4.8, 0.2), m.jit(STONE, 0.05))
    hip_roof(m, 4.5, 4.5, 13.5, 5.6, roof_c, STONE, over=0.2, missing=missing)
    m.tube([(0, 0, 18.9), (0.03, 0, 19.7), (0.2, 0.02, 20.5)], 0.035, BLACK, 6)
    V = Frame((0.12, 0.01, 20.05), (0.9, -0.45, 0))
    both(m, [V.pt(a, z, 0) for a, z in ((-0.62, 0.2), (-0.4, 0.04), (-0.1, 0.13), (0.3, 0.15), (0.6, 0.0), (0.3, -0.13), (-0.1, -0.13), (-0.4, -0.03), (-0.62, -0.18), (-0.52, 0.01))], BLACK)
    return h


def chapel():
    """The tower you can see from the street. The clock stopped when the water reached it."""
    m = Model("OldPellChapel", 117)
    stone = lambda z: mix(mix(STONE, BONE, 0.12), WEED, max(0.08, min(0.6, 0.62 - z * 0.055)))  # noqa: E731
    # Only the head of the door is above the mud.
    h = tower(m, tilt(-0.02, 0.032), DEEP, stone, (1.2, 3.1, -1, 1.45), (0.1, 1.6, 2.4), mix(BLACK, WEED, 0.3),
              mix(mix(MUSTARD, RUST, 0.3), WEED, 0.4), drown(TAR, 0.35), 0.1)

    # The nave, sunk to its eaves behind the tower.
    m.M = tilt(0.035, -0.03)
    a, y0, y1, ez, top = 4.3, 1.9, 14.4, -0.1, 3.4
    roof_c = drown(STONE, 0.3)
    ruin_slope(m, (a, y0, ez), (a, y1, ez), (0, y0, top), (0, y1, top), roof_c, [(0.55, 0.55, 0.16, 0.36), (0.88, 0.8, 0.07, 0.15)], 0.08)
    ruin_slope(m, (-a, y1, ez), (-a, y0, ez), (0, y1, top), (0, y0, top), roof_c, [(0.3, 0.5, 0.13, 0.4), (0.68, 0.72, 0.11, 0.2)], 0.08)
    E = Frame((3.95, y1 - 0.3, DEEP), (-1, 0, 0))
    m.clapboard(E, 7.9, 1.1, drown(BONE, 0.35), gable=3.05, row=0.2)
    both(m, [E.pt(0.02, 1.1, -0.02), E.pt(7.88, 1.1, -0.02), E.pt(3.95, 4.1, -0.02)], TAR)
    for ty in (4.6, 7.4, 10.2, 12.6):
        beam(m, (-2.6, ty, 1.2), (2.6, ty, 1.2), 0.12, 0.18, m.jit(WET))
    lantern(m, (0.0, 7.4, 0.75))
    for _ in range(26):
        s = m.rng.choice((-1, 1))
        t = m.rng.uniform(0.1, 0.5)
        weed(m, (s * a * (1 - t) + s * 0.1, m.rng.uniform(y0, y1), ez + (top - ez) * t + 0.05), m.rng.uniform(0.2, 0.5), m.rng.uniform(-0.6, 0.6))
    m.M = Matrix.Identity(4)
    mound(m, h, h, 0.8, 2.0)
    return surface(m, sag=0), 31.0, 8.6


def lamp_post(m, iron, foot):
    """Cast iron, with a lantern on top and a bar to lean the ladder on."""
    m.tube([(0, 0, z) for z in (foot, 0.32, 0.36, 0.5, 0.55, 2.5, 2.54, 2.62, 2.66, 2.9)],
           [0.15, 0.14, 0.17, 0.17, 0.085, 0.06, 0.1, 0.1, 0.055, 0.07], m.jit(iron), 10)
    m.tube([(-0.36, 0, 2.7), (0.36, 0, 2.7)], 0.02, m.jit(iron), 6)
    m.box((0, 0, 2.93), (0.3, 0.3, 0.05), m.jit(iron))
    m.box((0, 0, 3.2), (0.23, 0.23, 0.5), rgb("73FFB8"), mat=OLDGLOW, taper=1.55)
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.tube([(sx * 0.12, sy * 0.12, 2.94), (sx * 0.186, sy * 0.186, 3.46)], 0.016, m.jit(iron), 5)
    m.box((0, 0, 3.49), (0.46, 0.46, 0.06), m.jit(iron))
    m.box((0, 0, 3.61), (0.4, 0.4, 0.2), m.jit(iron), taper=0.35)
    m.tube([(0, 0, 3.7), (0, 0, 3.78), (0, 0, 3.84), (0, 0, 3.95)], [0.03, 0.06, 0.03, 0.008], m.jit(iron), 8)


def old_lamp():
    """The streetlamps burned gas until the last night. Nobody has worked out what they burn now."""
    m = Model("OldPellLamp", 118)
    m.M = tilt(0.05, 0.09)
    iron = mix(BLACK, WEED, 0.4)
    lamp_post(m, iron, -1.4)
    for a, l in ((-0.3, 0.7), (-0.18, 0.4), (0.27, 0.95), (0.33, 0.5)):
        weed(m, (a, 0.0, 2.7), l, m.rng.uniform(-0.5, 0.5))
    m.M = Matrix.Identity(4)
    mound(m, 0.25, 0.25, 0.25, 0.8)
    return surface(m, sag=0), 7.0, 1.9


MODELS = {"old_pell_a": drowned_a, "old_pell_b": drowned_b, "old_pell_c": drowned_c, "old_pell_barn": drowned_d,
          "old_pell_cottage": drowned_e, "mercantile": mercantile, "chapel": chapel, "old_lamp": old_lamp}
