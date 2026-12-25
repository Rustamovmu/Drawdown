"""The garage beside the Tamuras' house, where three people of fourteen and fifteen know more than the county does, and what lies about in the second chapter."""
from places_kit import *  # noqa: F401,F403
from places_kit import at, both, mix  # noqa: F401


def garage():
    """The town archive needed more room. The door has been stuck open since 1979."""
    m = Model("Garage", 701)
    W, D, B, H = 5.6, 6.4, 0.06, 2.62
    paint = mix(SAGE, BONE, 0.15)  # the same tin of paint as the house
    h = House(m, W, D, B, H)
    h.gap("front", W / 2, 0.0, 4.1, 2.22)
    h.lining("front", W / 2 - 2.05, W / 2 + 2.05, 0.0, 2.22, BONE)
    h.window("left", 4.2, 1.15, 1.0, 0.8, BONE, (1, 1))
    h.window("right", 2.2, 1.15, 1.0, 0.8, BONE, (1, 1))
    h.walls("clapboard", paint, PINE, "boards", BONE, rise=1.5, ridge="y", stone=False)
    h.room(ground=CONC, ceiling=rgb("6E5A42"))
    with at(m, 0, 0, 0, math.pi / 2):
        m.gable_roof(D, W, B + H, 1.5, mix(TAR, OXIDE, 0.25), BONE, missing=0.03)
    f, back = h.out["front"], h.inn["back"]
    m.fbox(f, W / 2 - 1.25, W / 2 + 1.25, 2.42, 2.78, 0.03, 0.06, m.jit(BONE, 0.03))
    m.text(f, "TOWN ARCHIVE", W / 2, 2.655, 0.17, 0.066, OLIVE)
    m.text(f, "OVERFLOW", W / 2, 2.49, 0.1, 0.066, OXIDE)
    # The door, rolled up under the ceiling on its two rails.
    with m.made_of(WOOD):
        for i in range(4):
            m.fbox(Frame((-2.0, -D / 2 + 0.35 + i * 0.62, B + 2.38), (1, 0, 0)), 0, 4.0, 0, 0.05, -0.6, 0, m.jit(BONE, 0.06))
    for s in (-1, 1):
        m.tube([(s * 2.08, -D / 2 + 0.22, B), (s * 2.08, -D / 2 + 0.22, B + 2.1), (s * 2.08, -D / 2 + 0.5, B + 2.34), (s * 2.08, 0.1, B + 2.36)], 0.022, m.jit(STEEL), 5)
    with m.made_of(CONCRETE):  # the drive, down to the pavement
        m.box((0, -D / 2 - 0.5, B - 0.135), (4.3, 1.3, 0.26), m.jit(CONC, 0.1))

    with at(m, 0, 0, B):
        # The board: cork in a frame of floorboards. What is pinned to it, Unity hangs there.
        F = Frame((-1.55, D / 2 - T, 0), (1, 0, 0))
        with m.made_of(WOOD):
            for a0, a1, z0, z1 in ((0, 2.7, 0.98, 1.05), (0, 2.7, 2.28, 2.35), (0, 0.07, 0.98, 2.35), (2.63, 2.7, 0.98, 2.35)):
                m.fbox(F, a0, a1, z0, z1, -0.01, 0.055, m.jit(WALNUT, 0.08))
        with m.made_of(BARE):
            m.fbox(F, 0.05, 2.65, 1.03, 2.3, -0.01, 0.034, rgb("A97C4C"))
        thing(m, "Desk", 0.55, D / 2 - 0.78, 0, 0)
        thing(m, "DeskLamp", -0.05, D / 2 - 0.52, 0.76, 28, 0.8)
        thing(m, "Chair", -0.95, D / 2 - 1.25, 0, 150)
        # Boxes, and more boxes.
        thing(m, "Bookshelf", -W / 2 + 0.52, 0.95, 0, 90)
        thing(m, "Bookshelf", -W / 2 + 0.52, 2.38, 0, 90)
        for x, y, z, t in ((-2.22, -0.62, 0, 4), (-2.18, -0.6, 0.34, -9), (-2.25, -0.63, 0.68, 12), (-2.2, -1.3, 0, 82), (-2.22, -1.28, 0.34, 95), (-1.62, -0.9, 0, 31), (2.2, 2.55, 0, 5), (2.16, 2.5, 0.34, -14), (2.2, 1.9, 0, 88)):
            thing(m, "Carton", x, y, z, t)
        with m.made_of(PLAIN):  # what is in the shelves
            for z in (0.24, 0.62, 1.0, 1.38, 1.74):
                for y in (0.42, 0.82, 1.22, 1.9, 2.3, 2.7):
                    if m.rng.random() < 0.82:
                        n = m.rng.uniform(0.20, 0.32)
                        m.box((-W / 2 + 0.52, y + m.rng.uniform(-0.03, 0.03), z + n / 2 - 0.03), (0.32, 0.31, n), m.jit((WET, DRY, rgb("9C8E6C"), OLIVE)[int(m.rng.random() * 4)], 0.12))
        with m.made_of(CLOTH):  # a carpet somebody's grandmother did not want back
            m.box((0.5, -0.35, 0.012), (2.5, 2.3, 0.016), m.jit(rgb("5E3432"), 0.05))
            m.box((0.5, -0.35, 0.018), (2.1, 1.9, 0.012), m.jit(rgb("8A6A48"), 0.05))
            m.box((0.5, -0.35, 0.024), (1.5, 1.3, 0.010), m.jit(rgb("5E3432"), 0.05))
        thing(m, "Sofa", 2.12, -0.35, 0, -90, 1.12)
        thing(m, "Crate", 0.95, -0.6, 0, 12)
        thing(m, "Tyre", 2.3, -2.35, 0, 0)
        thing(m, "Ladder", -2.42, -2.2, 0, 90)
        for y, z in ((0.92, 1.32), (1.42, 1.3)):
            thing(m, "LifeJacket", W / 2 - 0.29, y, z, -90, 0.62)
        for k in (0, 1):  # the Farrows' oars
            m.tube([(W / 2 - 0.26, -1.9 + k * 0.16, 0.06), (W / 2 - 0.19, -1.75 + k * 0.1, 2.05)], 0.021, m.jit(PINE, 0.08), 7)
            m.box((W / 2 - 0.185, -1.735 + k * 0.1, 2.22), (0.025, 0.15, 0.5), m.jit(OXIDE, 0.08))
        R = right_wall(W / 2 - T, D / 2 - T)
        m.fbox(R, 1.3, 2.35, 1.2, 1.24, 0, 0.05, m.jit(WALNUT))
        bulb(m, 0.35, 1.1, H, 0.34, strength=5.2, reach=6.4)
        bulb(m, 0.2, -1.9, H, 0.3, strength=3.6, reach=5.4)
    return m.finish(sag=0.02), 11.5, 1.7


def tape_machine():
    """An open-reel machine out of the station's cellar. The reels are extra, because they turn."""
    m = Model("TapeMachine", 703)
    grey, face = rgb("4C5450"), rgb("C9C2AE")
    with m.made_of(ENAMELLED):
        m.hexa([(-0.24, -0.20, 0.0), (0.24, -0.20, 0.0), (0.24, 0.20, 0.0), (-0.24, 0.20, 0.0),
                (-0.24, -0.20, 0.10), (0.24, -0.20, 0.10), (0.24, 0.20, 0.21), (-0.24, 0.20, 0.21)], grey)
    slope = math.atan2(0.11, 0.40)
    up = Vector((0, math.cos(slope), math.sin(slope)))
    out = Vector((0, -math.sin(slope), math.cos(slope)))
    def on(a, b, d=0.0):
        return Vector((0, -0.20, 0.10)) + Vector((a, 0, 0)) + up * b + out * d
    def slab(a0, a1, b0, b1, d0, d1, colour, mat=PAINTED):
        m.hexa([on(a0, b0, d0), on(a1, b0, d0), on(a1, b1, d0), on(a0, b1, d0), on(a0, b0, d1), on(a1, b0, d1), on(a1, b1, d1), on(a0, b1, d1)], colour, mat)
    m.kind = ENAMELLED
    slab(-0.225, 0.225, 0.012, 0.402, 0.0, 0.006, face)
    slab(-0.09, 0.09, 0.085, 0.145, 0.006, 0.045, m.jit(BLACK))      # the heads under their cover
    for i, a in enumerate((-0.19, -0.145, -0.10, -0.055, -0.01)):
        slab(a, a + 0.036, 0.022, 0.062, 0.006, 0.026, OXIDE if i == 0 else m.jit(CREAM))
    slab(0.07, 0.19, 0.022, 0.07, 0.006, 0.012, rgb("20261F"))
    slab(0.08, 0.18, 0.030, 0.062, 0.012, 0.013, WARM, GLOW)          # its needle has a lamp of its own
    for a in (-0.115, 0.115):
        m.tube([on(a, 0.27, 0.004), on(a, 0.27, 0.036)], 0.012, m.jit(STEEL), 10)
    m.tube([on(-0.115, 0.20, 0.022), on(-0.085, 0.13, 0.022), on(0.085, 0.13, 0.022), on(0.115, 0.20, 0.022)], 0.0025, rgb("4A2C1E"), 4)
    for a in (-0.2, 0.2):
        m.box((a, 0.0, -0.006), (0.03, 0.3, 0.014), m.jit(BLACK))
    return m.finish(sag=0.0, ground=False), 1.1, 0.2


def spool(name, seed, full):
    """A reel of tape, lying flat round its own middle: seven inches, three holes."""
    def make():
        m = Model(name, seed)
        rim, hub = 0.089, 0.030
        clear, brown = rgb("B9B4A2"), rgb("4A2C1E")
        m.kind = PLAIN
        for z in (0.0, 0.0085):
            m.tube([(0, 0, z), (0, 0, z + 0.0015)], hub, m.jit(clear), 20)
            for k in range(3):
                a0 = k * 2 * math.pi / 3
                pts = [(math.cos(a0 + t) * r, math.sin(a0 + t) * r, z + 0.0008) for r, ts in ((hub * 0.9, (-0.62, 0.0, 0.62)), (rim, (0.62, 0.3, 0.0, -0.3, -0.62))) for t in ts]
                both(m, pts, m.jit(clear))
            n = 30
            for i in range(n):
                b0, b1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
                both(m, [(math.cos(b) * r, math.sin(b) * r, z + 0.001) for b, r in ((b0, rim - 0.012), (b1, rim - 0.012), (b1, rim), (b0, rim))], clear)
        m.tube([(0, 0, 0.0016), (0, 0, 0.0084)], hub + (rim - 0.014 - hub) * full, brown, 28)
        for k in range(3):
            a = k * 2 * math.pi / 3 + 1.05
            m.box((math.cos(a) * 0.015, math.sin(a) * 0.015, 0.0105), (0.007, 0.007, 0.0012), m.jit(BLACK))
        return m.finish(sag=0.0, ground=False), 0.5, 0.05
    return make


def ledger():
    """The gate book, open at its last page. What is written in it lies on top as a picture."""
    m = Model("Ledger", 709)
    m.box((0, 0, 0.006), (0.60, 0.42, 0.012), rgb("3A2A24"))
    for s in (-1, 1):
        n = 7
        for i in range(n):  # the pages bend down into the middle
            x0, x1 = 0.285 * i / n, 0.285 * (i + 1) / n
            z0, z1 = (0.012 + 0.030 * math.sin(min(1.0, x / 0.075) * math.pi / 2) - 0.012 * (x / 0.285) ** 2 for x in (x0, x1))
            if s < 0:
                x0, x1, z0, z1 = x1, x0, z1, z0
            m.hexa([(s * x0, -0.195, 0.012), (s * x1, -0.195, 0.012), (s * x1, 0.195, 0.012), (s * x0, 0.195, 0.012),
                    (s * x0, -0.195, z0), (s * x1, -0.195, z1), (s * x1, 0.195, z1), (s * x0, 0.195, z0)], m.jit(rgb("CFC39F"), 0.03))
    return m.finish(sag=0.0, ground=False), 1.2, 0.1


def reel_box():
    m = Model("ReelBox", 719)
    with m.made_of(PLAIN):
        m.box((0, 0, 0.011), (0.19, 0.19, 0.022), rgb("8C7A52"))
        m.box((0, 0, 0.0225), (0.186, 0.186, 0.002), rgb("A08C60"))
    return m.finish(sag=0.0, ground=False), 0.8, 0.06


def puddle():
    """What Mr. Crewe leaves behind. It is only a shape; the water is Unity's."""
    m = Model("Puddle", 727)
    n = 40
    rim = []
    for i in range(n):
        a = 2 * math.pi * i / n
        r = 0.46 + 0.10 * math.sin(2 * a + 0.7) + 0.06 * math.sin(3 * a + 2.1) + 0.035 * math.sin(7 * a)
        rim.append((math.cos(a) * r * 1.2, math.sin(a) * r * 0.9))
    for i in range(n):
        (x0, y0), (x1, y1) = rim[i], rim[(i + 1) % n]
        m.poly([(0, 0, 0.006), (x0, y0, 0.004), (x1, y1, 0.004)], BLACK, smooth=True)
    return m.finish(sag=0.0, ground=False), 2.2, 0.1


MODELS = {"Garage": garage, "Puddle": puddle, "TapeMachine": tape_machine, "SpoolFull": spool("SpoolFull", 705, 0.95), "SpoolEmpty": spool("SpoolEmpty", 706, 0.25), "Ledger": ledger, "ReelBox": reel_box}
