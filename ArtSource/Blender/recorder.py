"""Wren's cassette recorder, its reels, and the boat Bosun sleeps in."""
from parts import *  # noqa: F401,F403

BIG = 10.0  # small things are built ten times too large, so the painted shadows have room to work


def shrink(ob):
    ob.data.transform(Matrix.Scale(1 / BIG, 4))
    return ob


def tape_recorder():
    """A shoebox recorder that has been dropped, repaired and named with masking tape. Lies on its back, keys towards -Y."""
    m = Model("TapeRecorder", 211)
    m.kind = PLAIN  # painted as it is, with no scanned surface over it
    m.M = Matrix.Rotation(math.radians(-90), 4, "X")
    W, H, D = 3.0, 1.9, 0.56
    F = Frame((-W / 2, -D, -H / 2), (1, 0, 0))
    case, plate = mix(MUSTARD, WET, 0.12), m.jit(BONE, 0.03)
    m.fbox(F, 0.0, W, 0.0, H, -D, -0.30, m.jit(mix(TAR, WET, 0.2)))
    m.fbox(F, 0.0, W, 0.0, H, -0.30, -0.06, m.jit(case, 0.04))
    m.hexa([F.pt(0, 0, -0.06), F.pt(W, 0, -0.06), F.pt(W, H, -0.06), F.pt(0, H, -0.06),
            F.pt(0.05, 0.05, 0), F.pt(W - 0.05, 0.05, 0), F.pt(W - 0.05, H - 0.05, 0), F.pt(0.05, H - 0.05, 0)], case)
    m.fbox(F, 0.10, W - 0.10, 0.56, H - 0.10, 0, 0.02, plate)

    # The back: four screws, a battery hatch held on with tape, and vents.
    R = Frame((W / 2, 0, -H / 2), (-1, 0, 0))
    shell = mix(TAR, WET, 0.2)
    m.fbox(R, 0.12, W - 0.12, 0.12, H - 0.12, 0, 0.03, m.jit(mix(shell, DRY, 0.22), 0.04))
    m.fbox(R, 0.40, 1.72, 0.30, 0.98, 0.03, 0.055, m.jit(mix(shell, DRY, 0.38), 0.05))
    m.fbox(R, 0.94, 1.18, 0.98, 1.05, 0.03, 0.06, m.jit(STEEL))
    bar(m, R, 0.30, 0.42, 0.72, 0.42, 0.15, 0.055, 0.063, mix(BONE, MUSTARD, 0.35))
    bar(m, R, 1.40, 0.80, 1.84, 0.76, 0.15, 0.055, 0.063, mix(BONE, MUSTARD, 0.35))
    for i in range(6):
        m.fbox(R, 1.98, 2.66, 0.42 + i * 0.17, 0.42 + i * 0.17 + 0.07, 0.03, 0.036, BLACK)
    for a, z in ((0.2, 0.2), (W - 0.2, 0.2), (0.2, H - 0.2), (W - 0.2, H - 0.2)):
        disc(m, R, a, z, 0.045, 0.036, STEEL, 8)
    m.fbox(R, 0.42, 1.30, 1.32, 1.60, 0.03, 0.036, m.jit(BONE, 0.04))
    m.fbox(R, 0.42, 1.30, 1.50, 1.60, 0.036, 0.04, RED)

    # Speaker: slats over a dark hole, one of them missing.
    m.fbox(F, 0.20, 1.30, 0.68, H - 0.20, 0.02, 0.028, BLACK)
    for i in range(9):
        if i != 6:
            z = 0.74 + i * 0.105
            m.fbox(F, 0.22, 1.28, z, z + 0.055, 0.028, 0.06, m.jit(mix(BONE, DRY, 0.35), 0.06))

    # The cassette behind its door. The turning reels are a model of their own.
    m.fbox(F, 1.42, 2.80, 0.68, H - 0.20, 0.02, 0.05, m.jit(TAR))
    m.fbox(F, 1.50, 2.72, 0.76, H - 0.28, 0.05, 0.062, m.jit(mix(ENAMEL, DRY, 0.2), 0.03))
    m.fbox(F, 1.50, 2.72, 1.42, 1.47, 0.062, 0.066, RED)
    m.fbox(F, 1.68, 2.54, 0.88, 1.26, 0.062, 0.07, BLACK)
    for a in (1.42, 2.76):
        m.fbox(F, a, a + 0.04, 0.68, H - 0.20, 0.05, 0.09, m.jit(STEEL))

    # Keys: record is the red one, and the only one with its paint worn through.
    for i, c in enumerate((RED, ENAMEL, ENAMEL, ENAMEL, ENAMEL)):
        a = 1.42 + i * 0.28
        low = 0.05 if i != 0 else 0.02
        m.fbox(F, a, a + 0.24, 0.14, 0.44, 0, 0.13 + low, m.jit(c, 0.05), d1_top=0.07 + low)
    m.fbox(F, 1.36, 2.84, 0.08, 0.13, 0, 0.05, m.jit(TAR))
    disc(m, F, 1.54, 0.33, 0.045, 0.121, mix(RED, ENAMEL, 0.5), 7)

    # Volume wheel and a round row of holes for the microphone.
    for a, r in ((0.34, 0.13), (0.68, 0.10)):
        p = F.pt(a, 0.30, 0)
        m.tube([p, p + Vector((0, -0.12, 0)), p + Vector((0, -0.14, 0))], [r, r, r * 0.8], m.jit(STEEL), 12)
        m.fbox(F, a - 0.012, a + 0.012, 0.30, 0.30 + r * 0.8, 0.14, 0.15, ENAMEL)
    for i in range(5):
        disc(m, F, 0.98 + (i % 3) * 0.09, 0.24 + (i // 3) * 0.09, 0.028, 0.006, BLACK, 8)

    # Masking tape with a name on it, and red tape where the corner cracked.
    bar(m, F, 0.24, H - 0.155, 1.24, H - 0.135, 0.15, 0.02, 0.028, mix(BONE, MUSTARD, 0.35))
    m.text(F, "WREN", 0.74, H - 0.145, 0.15, 0.031, BLACK, thick=0.003)
    bar(m, F, W - 0.42, 0.01, W + 0.01, 0.42, 0.14, -0.05, 0.012, m.jit(RED))

    # Carrying handle.
    grip = [F.pt(0.35, H - 0.02, -0.2), F.pt(0.35, H + 0.30, -0.18), F.pt(0.50, H + 0.42, -0.17), F.pt(W - 0.50, H + 0.42, -0.17), F.pt(W - 0.35, H + 0.30, -0.18), F.pt(W - 0.35, H - 0.02, -0.2)]
    m.tube(grip, 0.05, m.jit(STEEL), 6)
    m.tube([grip[2] + Vector((0.3, 0, 0)), grip[3] - Vector((0.3, 0, 0))], 0.085, m.jit(WET), 8)
    return shrink(m.finish(sag=0, reach=0.7, rays=16, ground=False)), 0.75, 0.05


def tape_reel():
    m = Model("TapeReel", 5)
    m.kind = PLAIN  # painted as it is, with no scanned surface over it
    m.M = Matrix.Rotation(math.radians(-90), 4, "X")
    F = Frame((0, 0, 0), (1, 0, 0))
    p = F.pt(0, 0, 0)
    m.tube([p, p + Vector((0, -0.03, 0))], 0.155, mix(WET, BLACK, 0.4), 14)
    m.tube([p + Vector((0, -0.03, 0)), p + Vector((0, -0.05, 0))], 0.085, ENAMEL, 12)
    for i in range(3):
        t = 2 * math.pi * i / 3
        bar(m, F, 0.02 * math.cos(t), 0.02 * math.sin(t), 0.078 * math.cos(t), 0.078 * math.sin(t), 0.026, 0.05, 0.058, BLACK)
    bar(m, F, 0.09, 0.0, 0.145, 0.0, 0.03, 0.03, 0.034, mix(WET, DRY, 0.6))
    return shrink(m.finish(sag=0, reach=0.2, ground=False)), 0.2, 0.0


def boat_kennel():
    """The front half of a dinghy, stood on its end. Nobody at the Farrows' throws a boat away."""
    m = Model("BoatKennel", 143)
    m.M = Matrix.Rotation(-0.035, 4, "Y") @ Matrix.Rotation(-0.05, 4, "X")
    H, N, K = 1.78, 9, 6

    def at(i, j, s=1, inside=0.0, lap=0.0):
        t, phi = i / N, j / K * math.pi / 2
        b = 0.60 * (1 - t ** 2.3) ** 0.75 + 0.012
        deep = 0.74 * (1 - t ** 2.0) ** 0.6 + 0.03
        lean = 0.10 * t * t - 0.16 * t ** 5
        return Vector((s * max(0, (b + lap - inside) * math.cos(phi) ** 0.62), (deep + lap - inside) * math.sin(phi) ** 0.8 - lean, t * H))
    hull = mix(BLUE, STONE, 0.1)
    for s in (-1, 1):
        for j in range(K):
            for i in range(N):
                paint = ENAMEL if j == 0 else (mix(OXIDE, STONE, 0.1) if j >= K - 2 else hull)
                q = [at(i, j, s), at(i, j + 1, s, lap=0.014), at(i + 1, j + 1, s, lap=0.014), at(i + 1, j, s)]
                w = [at(i, j, s, 0.03), at(i, j + 1, s, 0.03), at(i + 1, j + 1, s, 0.03), at(i + 1, j, s, 0.03)]
                m.poly(q if s > 0 else q[::-1], m.jit(paint, 0.1))
                m.poly(w[::-1] if s > 0 else w, m.jit(DRY, 0.13))
        m.tube([at(i, 0, s) + Vector((0, -0.01, 0)) for i in range(N + 1)], 0.03, m.jit(WET), 6)
        for i in (1, 3, 5, 7):
            m.tube([at(i, j, s, 0.045) for j in range(K + 1)], 0.014, m.jit(WET, 0.1), 4)
    m.tube([at(i, K, 1, -0.02) for i in range(N + 1)], 0.032, m.jit(WET), 6)

    # The old seat makes a shelf, and the board above the door has his name on it.
    y = at(5, 0).x - 0.03
    m.box((0, 0.16, 1.0), (2 * y, 0.26, 0.03), m.jit(DRY, 0.1))
    m.tube([(-0.16, 0.16, 1.02), (-0.16, 0.16, 1.17), (-0.16, 0.16, 1.20)], [0.045, 0.045, 0.03], m.jit(ENAMEL), 9)
    m.box((0.06, 0.15, 1.055), (0.2, 0.13, 0.08), m.jit(OXIDE), rot=(0, 0, 0.3))
    F = Frame((-0.42, -0.05, 1.10), (1, 0, 0))
    m.fbox(F, 0.0, 0.84, 0.10, 0.31, 0.0, 0.03, m.jit(BONE, 0.04), a_top=(0.02, 0.80))
    m.text(F, "BOSUN", 0.41, 0.20, 0.165, 0.034, BLACK, wobble=0.012)
    for a in (0.05, 0.77):
        disc(m, F, a, 0.2, 0.012, 0.032, RUST, 6)

    # Bed boards, a blanket that used to be a wetsuit, and things he has collected.
    for i in range(5):
        m.box((-0.44 + i * 0.22, 0.20, 0.05), (0.2, 0.66, 0.035), m.jit(WET, 0.14), rot=(0, 0, m.rng.uniform(-0.02, 0.02)))
    cols, rows = 14, 8

    def cloth(i, j):
        """A striped blanket, dug into a nest and left hanging over the edge."""
        a, b = i / cols * 2 - 1, j / rows
        nest = 0.075 * min(1.0, a * a + (b * 1.7 - 0.9) ** 2) + 0.02
        fold = 0.028 * math.sin(a * 7.0 + b * 3.1) * math.cos(b * 6.3 - a * 2.0) + 0.016 * math.sin(a * 15 + b * 9)
        hang = 0.12 * max(0.0, 0.18 - b) / 0.18
        return Vector((a * (0.47 - 0.07 * (1 - b)) + 0.02 * math.sin(b * 8), -0.17 + b * 0.62 + 0.02 * math.sin(a * 5), max(0.02, 0.085 + nest + fold - hang)))
    for i in range(cols):
        paint = RED if i in (2, 3, 10, 11) else (BONE if i in (4, 9) else mix(MUSTARD, WET, 0.25))
        for j in range(rows):
            q = [cloth(i, j), cloth(i + 1, j), cloth(i + 1, j + 1), cloth(i, j + 1)]
            for tri in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):
                both(m, tri, m.jit(paint, 0.07))
    m.M = Matrix.Identity(4)
    ring(m, (-0.62, -0.02, 0.10), (0, 1, 0), (0, 0, 1), 0.05, 0.009, [STEEL], 12, 5)
    bowl = Vector((0.50, -0.52, 0))
    m.tube([bowl + Vector((0, 0, h)) for h in (0.0, 0.02, 0.075, 0.08)], [0.11, 0.12, 0.10, 0.092], m.jit(ENAMEL, 0.03), 14)
    m.tube([bowl + Vector((0, 0, h)) for h in (0.062, 0.079)], [0.103, 0.101], BLUE, 14, caps=False)
    disc_top = [bowl + Vector((0.088 * math.cos(t), 0.088 * math.sin(t), 0.081)) for t in (2 * math.pi * i / 14 for i in range(14))]
    m.poly(disc_top, mix(BLUE, BLACK, 0.55), GLASS)
    ball = Vector((0.12, -0.75, 0.055))
    m.tube([ball + Vector((0, 0, h)) for h in (-0.055, -0.035, 0.0, 0.035, 0.055)], [0.012, 0.043, 0.055, 0.043, 0.012], m.jit(RED), 9)
    m.tube([ball + Vector((-0.004, 0, h)) for h in (-0.009, 0.009)], 0.0562, ENAMEL, 9, caps=False)
    bone = Vector((-0.2, -0.62, 0.02))
    m.tube([bone, bone + Vector((0.17, 0.05, 0))], 0.014, m.jit(BONE), 6)
    for e in (bone, bone + Vector((0.17, 0.05, 0))):
        for k in (-1, 1):
            m.box(e + Vector((0, 0.018 * k, 0)), (0.034, 0.03, 0.03), m.jit(BONE), rot=(0, 0, 0.5))
    return m.finish(sag=0, reach=0.9, dirt_height=0.2), 4.2, 0.85


MODELS = {"tape_recorder": tape_recorder, "tape_reel": tape_reel, "boat_kennel": boat_kennel}
