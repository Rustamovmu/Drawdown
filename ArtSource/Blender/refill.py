"""What the third evening needs: the boat with water under her, her oars, and the landing stage at the foot of the dam with the wheel of gate two."""
from kit import *  # noqa: F401,F403
from parts import *  # noqa: F401,F403
from landmarks import hull

IRON = mix(STEEL, RUST, 0.45)
CHIPPED = mix(RED, RUST, 0.35)
LOCKS = (0.66, 0.63, 0.50)          # where the oars lie, on both sides


def rowboat_afloat():
    """PATIENCE again, with everything in her that somebody needs who is going out in her."""
    m = Model("RowboatAfloat", 101)
    hull(m)
    for s in (-1, 1):
        x, y, z = s * LOCKS[0], LOCKS[1], LOCKS[2]
        m.box((x - s * 0.02, y, z - 0.055), (0.075, 0.26, 0.05), m.jit(WET))
        m.tube([(x, y, z - 0.10), (x, y, z - 0.02)], 0.011, IRON, 6)
        for k in (-1, 1):
            m.tube([(x, y, z - 0.025), (x, y + k * 0.036, z - 0.005), (x, y + k * 0.04, z + 0.045)], 0.008, IRON, 5)
    # The rope lies coiled in the bow, and a tin to bail with has rolled against the ribs.
    for i, R in enumerate((0.15, 0.115, 0.145, 0.10)):
        ring(m, (0.02 * i, -1.22, 0.115 + 0.026 * i), (1, 0, 0), (0, 1, 0), R, 0.015, [m.jit(DRY)], 16, 5)
    m.tube([(0.12, -1.32, 0.20), (0.06, -1.55, 0.42), (0, -1.74, 0.66)], 0.013, m.jit(DRY), 5)
    m.tube([(0.24, 1.12, 0.10), (0.30, 1.25, 0.12)], [0.055, 0.058], m.jit(STEEL), 12, caps=False)
    m.tube([(0.24, 1.12, 0.10), (0.243, 1.127, 0.101)], 0.054, m.jit(STEEL), 12)
    m.tube([(0.24, 1.12, 0.10), (0.30, 1.25, 0.12)], [0.053, 0.056], m.jit(BLACK), 12, caps=False, inside=True)
    # Boards to put one's feet on.
    for k in range(5):
        m.box((-0.24 + k * 0.12, 0.45, 0.075 + 0.012 * abs(k - 2)), (0.10, 1.9, 0.016), m.jit(DRY, 0.12))
    m.box((0, 0.98, 0.14), (0.62, 0.05, 0.07), m.jit(WET), rot=(0.35, 0, 0))
    return m.finish(sag=0, ground=False, dirt_height=0.12, dirt_most=0.45), 6.0, 0.4


def rowboat_lid():
    """Nobody sees it. It keeps the lake out of the boat."""
    m = Model("RowboatLid", 1)
    N, Lh, up = 14, 3.5, 0.27
    rim = []
    for i in range(N + 1):
        t = i / N
        b = 0.02 + 0.66 * math.sin(math.pi * min(0.5, t * 0.86)) ** 0.75 * (1 - 0.32 * max(0, t - 0.6) / 0.4)
        sheer, keel = 0.46 + 0.24 * (1 - t) ** 2.2 + 0.05 * t * t, 0.14 * (1 - t) ** 5
        # How far out the planks are at this height.
        k = min(1.0, max(0.0, (up - keel) / (sheer - keel))) ** (1 / 0.85)
        u = math.acos(1 - k)
        rim.append((b * math.sin(u) ** 0.85 - 0.012, -Lh / 2 + t * Lh + (0.02 if i == 0 else -0.01 if i == N else 0)))
    for (x0, y0), (x1, y1) in zip(rim, rim[1:]):
        m.poly([(-x0, y0, up), (x0, y0, up), (x1, y1, up), (-x1, y1, up)], BLACK)
    return m.finish(sag=0, ground=False, dirt_most=0), 5.0, 0.3


def oar():
    """It lies in the lock at its origin, the blade towards -Y and upright, the handle where her hand is."""
    m = Model("Oar", 311)
    wood = mix(DRY, BONE, 0.25)
    with m.made_of(BARE):
        m.tube([(0, 0.55, 0), (0, 0.38, 0)], [0.0165, 0.0165], m.jit(mix(wood, WET, 0.35), 0.04), 10)
        m.tube([(0, 0.38, 0), (0, 0.33, 0), (0, 0, 0), (0, -0.9, 0), (0, -1.42, 0)], [0.0165, 0.025, 0.026, 0.023, 0.019], m.jit(wood, 0.05), 10)
        half = [(-1.18, 0.012), (-1.30, 0.045), (-1.48, 0.072), (-1.70, 0.080), (-1.86, 0.076), (-1.885, 0.062)]
        for (y0, h0), (y1, h1) in zip(half, half[1:]):
            t0, t1 = 0.012 - 0.004 * (y0 + 1.18) / -0.7, 0.012 - 0.004 * (y1 + 1.18) / -0.7
            m.hexa([(-t1, y1, -h1), (t1, y1, -h1), (t0, y0, -h0), (-t0, y0, -h0), (-t1, y1, h1), (t1, y1, h1), (t0, y0, h0), (-t0, y0, h0)], m.jit(ENAMEL if y1 < -1.6 else wood, 0.05))
        ring(m, (0, 0.075, 0), (1, 0, 0), (0, 0, 1), 0.030, 0.012, [mix(DRY, BLACK, 0.5)], 12, 6)
    with m.made_of(CLOTH):
        m.tube([(0, 0.07, 0), (0, -0.16, 0)], 0.0295, mix(DRY, BLACK, 0.55), 10)
    return m.finish(sag=0, ground=False, dirt_most=0), 3.0, 0.1


def chained(m, p, q, colour, sinks=0.12, links=22):
    """A chain between two posts."""
    p, q = Vector(p), Vector(q)
    along = (q - p).normalized()
    at = lambda t: p.lerp(q, t) - Vector((0, 0, sinks * 4 * t * (1 - t)))  # noqa: E731
    for i in range(links):
        a, b = at(i / links), at((i + 1) / links)
        side = along.cross(Vector((0, 0, 1))).normalized() if i % 2 else Vector((0, 0, 1))
        d = (b - a) * 0.66
        mid, w = (a + b) / 2, side * 0.010
        m.tube([mid - d + w * 0.4, mid - d * 0.5 + w, mid + d * 0.5 + w, mid + d + w * 0.4], 0.0032, colour, 4, caps=False)
        m.tube([mid - d - w * 0.4, mid - d * 0.5 - w, mid + d * 0.5 - w, mid + d - w * 0.4], 0.0032, colour, 4, caps=False)


def landing_stage():
    """A steel stage bolted to the wet face of the dam. Its back is at y = 0, the water is at -Y, and one stands on it at z = 0."""
    m = Model("LandingStage", 312)
    W, D = 2.5, 3.0
    with m.made_of(RUSTED):
        # The frame, and the brackets it hangs on.
        for y in (-0.06, -D / 2, -D + 0.05):
            m.box((0, y, -0.11), (2 * W, 0.075, 0.15), m.jit(IRON, 0.12))
        for x in (-W + 0.04, -W / 3, W / 3, W - 0.04):
            m.box((x, -D / 2, -0.11), (0.07, D, 0.15), m.jit(IRON, 0.12))
        for x in (-W + 0.04, 0, W - 0.04):
            m.tube([(x, -D + 0.25, -0.18), (x, -0.02, -2.3)], 0.055, m.jit(mix(IRON, SILT, 0.35), 0.1), 8)
            m.box((x, -0.02, -2.3), (0.30, 0.04, 0.42), m.jit(IRON, 0.12))
            m.box((x, -0.02, -0.12), (0.26, 0.04, 0.34), m.jit(IRON, 0.12))
        # The grating: one sees the water through it.
        n = 74
        for i in range(n):
            x = -W + 0.08 + (2 * W - 0.16) * i / (n - 1)
            m.box((x, -D / 2, -0.016), (0.006, D - 0.1, 0.032), m.jit(mix(IRON, STEEL, 0.3), 0.14))
        for i in range(26):
            y = -0.12 - (D - 0.24) * i / 25
            m.box((0, y, -0.008), (2 * W - 0.1, 0.007, 0.012), m.jit(mix(IRON, STEEL, 0.3), 0.14))
    # A steel hatch over the grating, where somebody might stand who drips.
    with m.made_of(RUSTED):
        m.box((-1.62, -2.33, 0.006), (1.2, 1.1, 0.014), m.jit(mix(IRON, STEEL, 0.5), 0.05))
        for s_ in (-1, 1):
            m.box((-1.62 + s_ * 0.45, -1.80, 0.018), (0.16, 0.05, 0.014), m.jit(IRON))
    # Rails, with a gap where a boat comes alongside.
    gap = 0.85
    paint = mix(MUSTARD, RUST, 0.35)
    posts = [(-W + 0.05, -0.1), (-W + 0.05, -D / 2), (-W + 0.05, -D + 0.06), (-gap, -D + 0.06), (gap, -D + 0.06), (W - 0.05, -D + 0.06), (W - 0.05, -D / 2), (W - 0.05, -0.1)]
    with m.made_of(ENAMELLED):
        for x, y in posts:
            m.tube([(x, y, -0.05), (x, y, 1.08)], 0.024, m.jit(paint, 0.1), 8)
            m.box((x, y, 0.012), (0.12, 0.12, 0.012), m.jit(IRON))
        for a, b in zip(posts, posts[1:]):
            if a[0] == -gap:
                continue
            for z in (0.55, 1.08):
                m.tube([(*a, z), (*b, z)], 0.021, m.jit(paint, 0.12), 8)
            m.box(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 0.06), (abs(a[0] - b[0]) + 0.02, abs(a[1] - b[1]) + 0.02, 0.10) if a[0] != b[0] else (0.008, abs(a[1] - b[1]), 0.10), m.jit(paint, 0.12))
    # The chain that belonged across the gap hangs down on one side.
    chained(m, (-gap, -D + 0.03, 1.02), (-gap + 0.02, -D + 0.03, 0.06), IRON, 0.0, 18)
    # The ladder down to where the water used to be.
    for s in (-1, 1):
        m.tube([(s * 0.23, -D - 0.09, 0.0), (s * 0.23, -D - 0.09, -4.2)], 0.021, m.jit(IRON), 7)
        m.tube([(s * 0.23, -D - 0.09, 0.0), (s * 0.23, -D + 0.02, 0.02)], 0.021, m.jit(IRON), 7)
    for i in range(14):
        m.tube([(-0.23, -D - 0.09, -0.15 - i * 0.3), (0.23, -D - 0.09, -0.15 - i * 0.3)], 0.014, m.jit(IRON, 0.14), 6)
    # Tyres, so that no boat scrapes along the steel.
    for x in (-1.75, 1.7):
        ring(m, (x, -D - 0.10, -0.42), (1, 0, 0), (0, 0, 1), 0.24, 0.085, [BLACK], 18, 7)
        for s in (-1, 1):
            m.tube([(x + s * 0.12, -D - 0.10, -0.20), (x + s * 0.10, -D + 0.03, 0.05)], 0.012, m.jit(DRY), 5)
    # A cleat, with a turn of old rope round it.
    m.tube([(-1.32, -D + 0.22, 0.05), (-1.12, -D + 0.22, 0.05)], 0.018, IRON, 7)
    m.box((-1.22, -D + 0.22, 0.02), (0.07, 0.05, 0.05), IRON)
    for k in range(3):
        ring(m, (-1.22, -D + 0.22, 0.035 + k * 0.012), (1, 0, 0), (0, 1, 0), 0.055 + 0.012 * k, 0.009, [m.jit(DRY)], 12, 5)
    # A lifebelt nobody has thrown.
    lx = -W + 0.12
    ring(m, (lx, -0.95, 0.72), (0, 1, 0), (0, 0, 1), 0.25, 0.055, [m.jit(ENAMEL, 0.03), mix(RED, STONE, 0.2), m.jit(ENAMEL, 0.03), mix(RED, STONE, 0.2)], 24, 8)
    # What it is, on the wall behind.
    F = Frame((-2.05, 0, 0), (1, 0, 0))
    m.fbox(F, 0, 1.55, 1.42, 2.24, 0.015, 0.035, m.jit(ENAMEL, 0.03))
    for a0, a1, z0, z1 in ((0.03, 1.52, 1.45, 1.465), (0.03, 1.52, 2.195, 2.21), (0.03, 0.045, 1.45, 2.21), (1.505, 1.52, 1.45, 2.21)):
        m.fbox(F, a0, a1, z0, z1, 0.035, 0.038, mix(BLUE, BLACK, 0.4))
    m.text(F, "GATE 2", 0.775, 2.03, 0.24, 0.036, mix(BLUE, BLACK, 0.4))
    m.text(F, "LOWER OUTLET", 0.775, 1.78, 0.13, 0.036, mix(BLUE, BLACK, 0.4))
    m.text(F, "TRI-VALLEY WATER AUTHORITY", 0.775, 1.57, 0.075, 0.036, mix(BLUE, BLACK, 0.4))
    for a in (0.06, 1.49):
        for z in (1.48, 2.18):
            m.tube([F.pt(a, z, 0.03), F.pt(a, z, 0.045)], 0.012, RUST, 6)
    # A lamp in a cage over it, and the pipe its wire comes in.
    L = Vector((0.15, -0.16, 2.55))
    m.box((L.x, -0.03, L.z + 0.02), (0.16, 0.06, 0.2), m.jit(IRON))
    m.tube([(L.x, -0.05, L.z + 0.1), (L.x, -0.16, L.z + 0.1), (L.x, -0.16, L.z + 0.05)], 0.018, m.jit(IRON), 7)
    m.tube([L + Vector((0, 0, 0.05)), L + Vector((0, 0, 0.0))], [0.055, 0.075], m.jit(IRON), 12)
    m.tube([L, L - Vector((0, 0, 0.06)), L - Vector((0, 0, 0.13)), L - Vector((0, 0, 0.16))], [0.045, 0.052, 0.042, 0.012], ENAMEL, 12, mat=GLOW)
    for i in range(6):
        t = i * math.pi / 3
        c, s = math.cos(t), math.sin(t)
        m.tube([L + Vector((0.07 * c, 0.07 * s, 0)), L + Vector((0.072 * c, 0.072 * s, -0.11)), L + Vector((0.03 * c, 0.03 * s, -0.19)), L + Vector((0, 0, -0.195))], 0.004, IRON, 4, caps=False)
    m.tube([(L.x, -0.035, L.z + 0.12), (L.x, -0.035, 5.6)], 0.014, m.jit(IRON), 6)
    # The gearbox the wheel sits on, its long screw, and the rod that goes down to the gate.
    px, py = 1.15, -0.62
    with m.made_of(RUSTED):
        m.box((px, py, 0.02), (0.46, 0.46, 0.04), m.jit(IRON))
        m.box((px, py, 0.44), (0.30, 0.30, 0.82), m.jit(mix(SAGE, RUST, 0.45), 0.05), taper=0.78)
        m.box((px, py, 1.02), (0.30, 0.34, 0.36), m.jit(mix(SAGE, RUST, 0.4), 0.05), taper=0.9)
        for s in (-1, 1):
            for k in (-1, 1):
                m.tube([(px + s * 0.18, py + k * 0.18, 0.04), (px + s * 0.18, py + k * 0.18, 0.075)], 0.02, IRON, 6)
        m.tube([(px, py - 0.16, 1.02), (px, py - 0.25, 1.02)], [0.075, 0.055], IRON, 12)
    m.tube([(px, py, 1.18), (px, py, 1.95)], 0.026, m.jit(STEEL), 10)
    for i in range(26):
        ring(m, (px, py, 1.22 + i * 0.028), (1, 0, 0), (0, 1, 0), 0.026, 0.005, [m.jit(mix(STEEL, BLACK, 0.3))], 10, 4)
    m.tube([(px, py, -0.02), (px, py, -4.4)], 0.032, m.jit(IRON), 8)
    G = Frame((px - 0.11, py - 0.172, 0), (1, 0, 0))
    m.fbox(G, 0, 0.22, 0.60, 0.72, -0.05, -0.036, m.jit(ENAMEL, 0.03))
    m.text(G, "OPEN", 0.11, 0.665, 0.05, -0.035, RED)
    m.tube([G.pt(0.04, 0.625, -0.034), G.pt(0.17, 0.625, -0.034)], 0.004, RED, 4)
    m.poly([G.pt(0.165, 0.638, -0.033), G.pt(0.165, 0.612, -0.033), G.pt(0.19, 0.625, -0.033)], RED)
    # Somebody was here often enough to leave a tin of grease and a cup.
    m.tube([(px + 0.52, -0.22, 0.0), (px + 0.52, -0.22, 0.13)], 0.075, m.jit(mix(BLUE, RUST, 0.3)), 12)
    m.tube([(px + 0.52, -0.22, 0.131), (px + 0.535, -0.2, 0.26)], 0.006, m.jit(DRY), 5)
    for i in range(12):
        x = m.rng.choice((-W + 0.06, -0.9, 0.9, W - 0.06, m.rng.uniform(-2, 2)))
        weed(m, (x, -D - 0.02, -0.18), m.rng.uniform(0.25, 0.9), m.rng.uniform(-0.6, 0.6))
    return m.finish(sag=0, ground=False, dirt_most=0), 7.0, 0.9


def hand_wheel():
    """The wheel itself, so that it can turn. Whoever turns it stands at -Y."""
    m = Model("HandWheel", 313)
    R = 0.33
    with m.made_of(ENAMELLED):
        for i in range(8):
            ring_ = [mix(CHIPPED, RUST, m.rng.choice((0, 0, 0.5, 0.8))) for _ in range(24)] if i == 0 else None
            if ring_:
                ring(m, (0, 0, 0), (1, 0, 0), (0, 0, 1), R, 0.0175, ring_, 36, 8)
        for i in range(5):
            t = i * 2 * math.pi / 5 + 0.3
            u, v = Vector((math.cos(t), 0, math.sin(t))), Vector((-math.sin(t), 0, math.cos(t)))
            m.tube([u * 0.04 + Vector((0, 0.05, 0)), u * 0.15 + v * 0.03 + Vector((0, 0.035, 0)), u * 0.26 + v * 0.02 + Vector((0, 0.008, 0)), u * (R - 0.005)], [0.018, 0.013, 0.012, 0.013], m.jit(CHIPPED, 0.1), 7)
    with m.made_of(RUSTED):
        m.tube([(0, 0.09, 0), (0, 0.02, 0)], 0.045, m.jit(IRON), 12)
        m.tube([(0, 0.02, 0), (0, -0.01, 0)], 0.022, m.jit(STEEL), 6)
        m.tube([(R * 0.95, 0.0, 0.05), (R * 0.95, -0.03, 0.05)], 0.012, IRON, 7)
        m.tube([(R * 0.95, -0.03, 0.05), (R * 0.95, -0.12, 0.05)], [0.016, 0.019], m.jit(IRON), 9)
    return m.finish(sag=0, ground=False, dirt_most=0), 1.4, 0.0


MODELS = {"rowboat_afloat": rowboat_afloat, "rowboat_lid": rowboat_lid, "oar": oar, "landing_stage": landing_stage, "hand_wheel": hand_wheel}
