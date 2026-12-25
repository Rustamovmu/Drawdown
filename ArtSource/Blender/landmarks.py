"""The radio station, its mast, the jetty and the boat nobody came back for."""
from kit import *  # noqa: F401,F403
from parts import *  # noqa: F401,F403


@out_of(CONCRETE)
def blocks(m, F, length, height, low, high, holes=(), split=1.0, w=0.46, h=0.23):
    """Painted concrete blocks. Keep holes on multiples of `h`."""
    for row in range(round(height / h)):
        z, spans = row * h, [(0, length)]
        for a0, a1, z0, z1 in holes:
            if z0 < z + h / 2 < z1:
                spans = [s for lo, hi in spans for s in ((lo, min(hi, a0)), (max(lo, a1), hi)) if s[1] - s[0] > 0.02]
        for lo, hi in spans:
            a = -(row % 2) * w / 2
            while a < hi:
                a0, a1 = max(a, lo), min(a + w, hi)
                if a1 - a0 > 0.02:
                    m.fbox(F, a0, a1 - 0.009, z, z + h - 0.009, 0, 0.028 + m.rng.uniform(0, 0.007), m.jit(low if z + h / 2 < split else high, 0.055))
                a += w


@out_of(ENAMELLED)
def bicycle(m, colour):
    U, V = (1, 0, 0), (0, 0, 1)
    for wx in (-0.52, 0.52):
        ring(m, (wx, 0, 0.33), U, V, 0.31, 0.021, [BLACK], 18, 5)
        for i in range(7):
            t = i * 2 * math.pi / 7
            m.tube([(wx, 0, 0.33), (wx + 0.3 * math.cos(t), 0, 0.33 + 0.3 * math.sin(t))], 0.005, STEEL, 3, caps=False)
    bb, seat, head, rear, front = (-0.06, 0, 0.3), (-0.2, 0, 0.74), (0.36, 0, 0.72), (-0.52, 0, 0.33), (0.52, 0, 0.33)
    for p, q in ((bb, seat), (seat, head), (bb, head), (rear, bb), (rear, seat), (head, front)):
        m.tube([p, q], 0.017, m.jit(colour, 0.05), 6)
    m.tube([head, (0.31, 0, 0.93)], 0.014, STEEL, 5)
    m.tube([(0.22, -0.27, 0.93), (0.33, 0, 0.95), (0.22, 0.27, 0.93)], 0.014, STEEL, 5)
    m.tube([seat, (-0.23, 0, 0.83)], 0.012, STEEL, 5)
    m.box((-0.24, 0, 0.86), (0.26, 0.13, 0.05), BLACK)
    m.box((-0.56, 0, 0.80), (0.3, 0.3, 0.2), m.jit(DRY))


def radio_station():
    """The town's ferry office, until there was no ferry. Odell broadcasts through the old waiting room window."""
    m = Model("RadioStation", 83)
    W, D, B, H, P = 12.0, 7.5, 0.3, 3.45, 0.46
    x, y, top = W / 2, D / 2, B + H
    low, high = mix(BLUE, STONE, 0.1), mix(BONE, MUSTARD, 0.2)
    F = {"front": Frame((-x, -y, B), (1, 0, 0)), "right": Frame((x, -y, B), (0, 1, 0)),
         "back": Frame((x, y, B), (-1, 0, 0)), "left": Frame((-x, y, B), (0, -1, 0))}
    f, r = F["front"], F["right"]
    m.core(-x, x, -y, y, -0.15, top)
    m.box((0, 0, B / 2 - 0.4), (W + 0.18, D + 0.18, B + 0.8), m.jit(STONE, 0.05))
    holes = {"front": [(1.12, 2.08, 0.92, 2.07), (2.52, 3.48, 0.92, 2.07), (4.62, 8.18, 0.92, 2.53), (9.84, 10.96, 0, 2.3)],
             "right": [(1.42, 2.58, 1.84, 2.76)], "left": [(3.22, 4.28, 0.92, 2.07)], "back": [(5.47, 6.53, 0.92, 2.07)]}
    for side, L in (("front", W), ("right", D), ("back", W), ("left", D)):
        blocks(m, F[side], L, H + P, low, high, holes[side])
        for z0, z1, paint in ((0, 0.92, low), (0.92, H + P, high)):  # painted-over mortar
            m.fbox(F[side], 0, L, z0, z1, -0.012, 0.002, mix(paint, BLACK, 0.42))
        g, a = Frame(F[side].o + Vector((0, 0, H + P)), F[side].u), -0.08
        while a < L + 0.08:  # tile coping
            b = min(a + 0.62, L + 0.08)
            m.fbox(g, a, b - 0.012, -0.01, 0.07, -0.3, 0.09, m.jit(OXIDE, 0.12), d1_top=0.06)
            a = b
        m.fbox(F[side], 0.02, L - 0.02, H - 0.05, H + P - 0.01, -0.22, -0.002, TAR)
    m.box((0, 0, top + 0.02), (W - 0.4, D - 0.4, 0.05), m.jit(TAR))

    # The studio: a desk, a tape machine still turning, a microphone, and too many records.
    m.window(f, 6.4, 1.69, 3.4, 1.44, BONE, bars=(2, 0), curtain=0)
    m.fbox(f, 4.75, 7.15, 0.97, 1.26, 0.005, 0.008, BLACK)
    m.fbox(f, 4.95, 6.05, 1.26, 1.82, 0.005, 0.0065, m.jit(WET, 0.05))
    for a in (5.23, 5.77):
        disc(m, f, a, 1.56, 0.215, 0.0072, BLACK)
        disc(m, f, a, 1.56, 0.06, 0.0080, rgb("FFB45C"), mat=GLOW)
        for i in range(3):
            t = 0.4 + i * 2.094
            disc(m, f, a + 0.13 * math.cos(t), 1.56 + 0.13 * math.sin(t), 0.035, 0.0080, rgb("FFB45C"), 8, mat=GLOW)
    for (a0, z0), (a1, z1) in (((7.0, 1.26), (6.82, 1.92)), ((6.82, 1.92), (6.42, 1.78))):
        bar(m, f, a0, z0, a1, z1, 0.028, 0.005, 0.008, BLACK)
    disc(m, f, 6.38, 1.72, 0.085, 0.0082, BLACK, 10, squash=1.35)
    for row in range(2):
        a = 7.28
        while a < 8.04:
            b = a + m.rng.uniform(0.02, 0.05)
            m.fbox(f, a, b, 1.0 + row * 0.72, 1.0 + row * 0.72 + m.rng.uniform(0.44, 0.52), 0.005, 0.008, m.jit(BLACK if m.rng.random() < 0.6 else OXIDE, 0.3))
            a = b + 0.004
        m.fbox(f, 7.24, 8.1, 0.96 + row * 0.72, 0.995 + row * 0.72, 0.005, 0.009, BLACK)
    m.fbox(f, 5.85, 6.95, 2.72, 3.08, 0.02, 0.13, BLACK)
    m.fbox(f, 5.90, 6.90, 2.77, 3.03, 0.12, 0.136, rgb("FFB45C"), GLOW)
    m.text(f, "ON AIR", 6.4, 2.9, 0.25, 0.145, BLACK)

    # The front door and its little concrete canopy.
    m.door(f, 10.4, 0.04, m.jit(OXIDE, 0.04), BONE)
    m.fbox(f, 9.7, 11.1, 2.17, 2.34, -0.02, 0.07, m.jit(BONE, 0.05))
    m.fbox(f, 9.55, 11.25, 2.42, 2.54, 0, 1.15, m.jit(BONE, 0.05))
    for a in (9.7, 11.1):
        m.tube([f.pt(a, 2.54, 1.0), f.pt(a, 3.3, 0.03)], 0.014, STEEL, 5)
    stoop(m, -x + 10.4, -y, B - 0.03, 1.6)

    # What is left of the ferry company.
    for a in (1.6, 3.0):
        boarded(m, f, a, 1.46, 0.8, 0.98, BONE)
    m.fbox(f, 0.95, 3.65, 0.84, 0.9, 0, 0.36, m.jit(DRY))
    for a in (1.1, 2.3, 3.5):
        bar(m, f, a, 0.55, a, 0.84, 0.05, 0.03, 0.3, m.jit(WET))
    for k in range(3):
        m.fbox(f, 0.85, 3.75, 2.24 + k * 0.17, 2.4 + k * 0.17, 0.03, 0.055, m.jit(mix(ENAMEL, STONE, 0.25), 0.05))
    m.text(f, "FERRY TICKETS", 2.3, 2.49, 0.31, 0.062, mix(BLUE, STONE, 0.3))
    m.fbox(f, 3.86, 4.42, 1.15, 1.95, 0.03, 0.06, m.jit(WET))
    m.fbox(f, 3.90, 4.38, 1.19, 1.91, 0.055, 0.066, BLACK)
    for i, (words, size) in enumerate((("NEXT", 0.13), ("FERRY:", 0.13), ("WHEN IT", 0.1), ("RAINS", 0.13))):
        m.text(f, words, 4.14, 1.78 - i * 0.155, size, 0.073, mix(ENAMEL, STONE, 0.2), wobble=0.012)
    bx, by = -x + 2.3, -y - 0.72
    for k in range(3):
        m.box((bx, by - 0.02 + k * 0.13, 0.45), (1.9, 0.115, 0.04), m.jit(DRY, 0.16))
        m.box((bx, by + 0.33 + k * 0.03, 0.6 + k * 0.14), (1.9, 0.03, 0.11), m.jit(DRY, 0.16), rot=(-0.2, 0, 0))
    for s in (-0.8, 0.8):
        m.box((bx + s, by + 0.1, 0.2), (0.06, 0.4, 0.46), m.jit(WET))
        m.box((bx + s, by + 0.37, 0.52), (0.06, 0.05, 0.75), m.jit(WET), rot=(-0.2, 0, 0))
    ring(m, f.pt(8.95, 1.9, 0.1), (1, 0, 0), (0, 0, 1), 0.27, 0.07, [RED, ENAMEL] * 4, 24, 8)
    m.window(F["left"], 3.75, 1.46, 0.9, 0.98, BONE, lit=False)
    m.window(F["back"], 6.0, 1.46, 0.9, 0.98, BONE, lit=False)
    m.window(r, 2.0, 2.265, 1.0, 0.75, BONE, curtain=0.35)
    ghost = mix(BLUE, high, 0.35)
    m.text(r, "LAKE", 4.95, 2.92, 1.05, 0.04, ghost)
    m.text(r, "FERRY", 4.95, 2.02, 1.05, 0.04, ghost)
    m.text(r, "SINCE 1955", 4.95, 1.33, 0.42, 0.04, ghost)

    # Odell's bicycle, and records nobody wants.
    keep = m.M
    m.M = Matrix.Translation((-x + 8.95, -y - 0.34, 0)) @ Matrix.Rotation(-0.24, 4, "X") @ Matrix.Rotation(math.pi, 4, "Z")
    bicycle(m, MUSTARD)
    m.M = keep
    cx, cy = -x + 11.45, -y - 0.42
    m.box((cx, cy, 0.03), (0.5, 0.42, 0.03), m.jit(DRY))
    for s in (-1, 1):
        for k in range(3):
            m.box((cx, cy + s * 0.2, 0.08 + k * 0.1), (0.5, 0.02, 0.08), m.jit(DRY, 0.15))
            m.box((cx + s * 0.24, cy, 0.08 + k * 0.1), (0.02, 0.4, 0.08), m.jit(DRY, 0.15))
    for i in range(11):
        m.box((cx - 0.19 + i * 0.036, cy, 0.2), (0.012, 0.32, 0.32), m.jit((BLACK, BLUE, OXIDE, MUSTARD)[i * 7 % 4], 0.2), rot=(0, 0.12, 0))
    N = Frame((cx - 0.25, cy - 0.215, 0), (1, 0, 0))
    m.fbox(N, 0.06, 0.42, 0.1, 0.3, 0, 0.012, m.jit(ENAMEL), a_top=(0.05, 0.43))
    m.text(N, "FREE", 0.24, 0.2, 0.14, 0.018, OXIDE)

    # Roof letters on a scaffold. The I has been about to fall since spring.
    S = Frame((-x, -y + 0.55, top + P), (1, 0, 0))
    for h in (0.42, 1.52):
        m.tube([S.pt(2.2, h, -0.12), S.pt(9.7, h, -0.12)], 0.03, m.jit(RUST), 6)
    for a in (2.4, 4.8, 7.2, 9.5):
        m.tube([S.pt(a, -P, -0.12), S.pt(a, 1.9, -0.12)], 0.035, m.jit(RUST), 6)
        m.tube([S.pt(a, -P, -1.5), S.pt(a, 1.5, -0.14)], 0.028, m.jit(RUST), 6)
    for i, letter in enumerate("RADIO"):
        a, tilt = 2.75 + i * 1.55 - (0.12 if i == 4 else 0), (0.02, -0.015, 0.01, 0.17, -0.02)[i]
        p = S.pt(a, 1.02 - (0.1 if i == 3 else 0), 0)
        m.M = Matrix.Translation(p) @ Matrix.Rotation(tilt, 4, "Y") @ Matrix.Translation(-p)
        m.text(S, letter, a, 1.02 - (0.1 if i == 3 else 0), 1.95, -0.02, m.jit(mix(RED, RUST, 0.35), 0.1), thick=0.055)
    m.M = keep
    m.text(f, "PELL LAKE", 6.4, H + P - 0.36, 0.5, 0.05, mix(BLUE, BLACK, 0.35))

    # Satellite dish, bought second hand.
    c, axis = Vector((3.7, 1.3, top + 1.35)), Vector((0.3, -0.62, 0.72)).normalized()
    pts, radii = [c + axis * (0.4 * (i / 7) ** 2) for i in range(8)], [max(0.02, 1.2 * i / 7) for i in range(8)]
    m.tube(pts, radii, m.jit(mix(ENAMEL, STONE, 0.25)), 20, caps=False)
    m.tube([p + axis * 0.025 for p in pts], radii, m.jit(ENAMEL), 20, caps=False, inside=True)
    side = axis.cross(Vector((0, 0, 1))).normalized()
    up = side.cross(axis)
    for i in range(3):
        t = i * 2.094 + 0.5
        m.tube([c + axis * 0.38 + (side * math.cos(t) + up * math.sin(t)) * 1.12, c + axis * 1.0], 0.014, STEEL, 4)
    m.tube([c + axis * 0.92, c + axis * 1.12], 0.075, m.jit(STEEL), 8)
    m.tube([(c.x, c.y, top), tuple(c - axis * 0.02)], 0.06, m.jit(STEEL), 8)
    for s in (-0.5, 0.5):
        m.tube([(c.x + s, c.y + 0.35, top), (c.x, c.y, top + 0.95)], 0.025, m.jit(STEEL), 5)
    m.box((-2.6, 1.2, top + 0.42), (1.3, 1.0, 0.8), m.jit(STEEL, 0.06))
    for k in range(6):
        m.box((-2.6, 0.69, top + 0.15 + k * 0.11), (1.1, 0.03, 0.05), m.jit(BLACK, 0.2), rot=(0.4, 0, 0))
    m.tube([(-4.6, 1.8, top), (-4.6, 1.8, top + 1.0)], 0.09, m.jit(RUST), 8)
    m.tube([(-4.6, 1.8, top + 1.0), (-4.6, 1.8, top + 1.12)], [0.17, 0.03], m.jit(RUST), 8)
    plot(m, -6.6, 6.6, -6.4, 4.3, -x + 10.4, -y - 1.2, width=1.8, base=-1.1)
    return m.finish(sag=0.0, lean=(0.0, 0.0)), 19.5, 2.9


def radio_mast():
    """Red and white so that no aeroplane hits it. No aeroplane has ever come here."""
    m = Model("RadioMast", 89)
    height, step, R = 24.0, 1.5, 0.42
    legs = [(R * math.cos(t), R * math.sin(t)) for t in (math.pi / 2, math.pi / 2 + 2.0944, math.pi / 2 + 4.18879)]
    m.box((0, 0, 0.0), (1.5, 1.5, 0.9), m.jit(STONE, 0.05))
    n = int(height / step)
    for i in range(n):
        z0, z1 = 0.45 + i * step, 0.45 + (i + 1) * step
        paint = mix(RED if (i // 2) % 2 == 0 else ENAMEL, RUST, 0.18)
        for k in range(3):
            (ax, ay), (bx, by) = legs[k], legs[(k + 1) % 3]
            m.tube([(ax, ay, z0), (ax, ay, z1)], 0.036, m.jit(paint), 5, caps=False)
            m.tube([(ax, ay, z1), (bx, by, z1)], 0.018, m.jit(paint), 4, caps=False)
            p, q = ((ax, ay), (bx, by)) if (i + k) % 2 else ((bx, by), (ax, ay))
            m.tube([(*p, z0), (*q, z1)], 0.016, m.jit(paint), 4, caps=False)
    topz = 0.45 + n * step
    m.tube([(0, 0, topz - 0.1), (0, 0, topz + 2.2)], 0.03, m.jit(STEEL), 6)
    m.box((0, 0, topz), (0.7, 0.7, 0.06), m.jit(STEEL))
    m.tube([(0.2, 0, topz + 0.03), (0.2, 0, topz + 0.12)], 0.13, BLACK, 10)
    m.tube([(0.2, 0, topz + h) for h in (0.12, 0.34, 0.46, 0.5)], [0.15, 0.16, 0.1, 0.02], rgb("FFB45C"), 12, mat=GLOW)
    for t in (math.pi / 2, math.pi / 2 + 2.0944, math.pi / 2 + 4.18879):
        e = Vector((math.cos(t), math.sin(t), 0))
        a = e * 8.0
        m.box(a + Vector((0, 0, -0.1)), (0.6, 0.6, 1.0), m.jit(STONE), rot=(0, 0, t))
        for h in (10.95, 21.45):
            m.tube([e * R + Vector((0, 0, h)), a * 0.52 + Vector((0, 0, h * 0.465)), a + Vector((0, 0, 0.42))], 0.012, BLACK, 4)
    # A fence to keep children off it. It has not worked.
    for i in range(4):
        F = Frame(((-1.6, -1.6, 0), (1.6, -1.6, 0), (1.6, 1.6, 0), (-1.6, 1.6, 0))[i], ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0))[i])
        m.tube([F.pt(0, -0.6, 0), F.pt(0, 1.85, 0)], 0.035, m.jit(STEEL), 6)
        for k in range(17):
            if (i, k) not in ((0, 11), (0, 12), (3, 5)):
                m.tube([F.pt(0.19 * k, -0.4, 0), F.pt(0.19 * k + m.rng.uniform(-0.03, 0.03), 1.75, 0)], 0.009, m.jit(STEEL), 3, caps=False)
        for h in (0.3, 1.7):
            m.tube([F.pt(0, h, 0), F.pt(3.2, h, 0)], 0.018, m.jit(STEEL), 5)
    F = Frame((-1.6, -1.6, 0), (1, 0, 0))
    m.fbox(F, 0.75, 1.65, 1.0, 1.5, 0.02, 0.035, m.jit(MUSTARD, 0.04))
    m.text(F, "DANGER", 1.2, 1.33, 0.2, 0.042, BLACK)
    m.text(F, "DO NOT CLIMB", 1.2, 1.13, 0.105, 0.042, BLACK)
    return m.finish(sag=0, lean=(0.05, 0.04), reach=0.8), 34.0, 11.0


def ladder(m, top, bottom, along, width, colour, gap=0.29, r=0.022):
    top, bottom, w = Vector(top), Vector(bottom), Vector(along).normalized() * (width / 2)
    for s in (-1, 1):
        m.tube([bottom + w * s, top + w * s], r, m.jit(colour), 6)
    n = int((top - bottom).length / gap)
    for i in range(1, n):
        p = bottom.lerp(top, i / n)
        m.tube([p - w, p + w], r * 0.8, m.jit(colour, 0.14), 5)


def jetty():
    """Built for deep water. As the lake went down, somebody kept tying on another ladder."""
    m = Model("Jetty", 97)
    top, L, w = 4.38, 28.0, 1.3
    y, skipped = -L, True
    while y < 0:
        b = min(y + m.rng.uniform(0.17, 0.215), 0)
        if not skipped and y < -8 and m.rng.random() < (0.11 if y < -17 else 0.04):
            skipped = True
        else:
            skipped = False
            e0, e1 = m.rng.uniform(-0.07, 0.05), m.rng.uniform(-0.05, 0.07)
            m.box(((e0 + e1) / 2, (y + b) / 2, top - 0.025 + m.rng.uniform(-0.007, 0.007)), (2 * w + e1 - e0, b - y - 0.014, 0.05),
                  m.jit(mix(DRY, STONE, 0.3), 0.17), rot=(m.rng.uniform(-0.014, 0.014), m.rng.uniform(-0.008, 0.008), m.rng.uniform(-0.008, 0.008)))
        y = b
    for sx in (-1.0, 0, 1.0):
        for k in range(7):
            m.box((sx + m.rng.uniform(-0.02, 0.02), -L + 2 + k * 4, top - 0.16), (0.11, 4.0, 0.21), m.jit(WET, 0.14))
    soaked = mix(WET, SILT, 0.5)
    rows = [-6, -10, -14, -18, -22, -27.4]
    for i, py in enumerate(rows):
        for s in (-1, 1):
            px, dx = s * 1.17, m.rng.uniform(-0.07, 0.07)
            above = m.rng.uniform(0.45, 0.85) if (i + (s > 0)) % 2 or i == 5 else -0.06
            m.tube([(px + dx, py + dx, -0.6), (px, py, 3.45)], [0.15, 0.135], m.jit(soaked, 0.08), 9)
            m.tube([(px, py, 3.45), (px, py, top + above)], [0.135, 0.125], m.jit(WET, 0.08), 9)
            for h in (3.45, 3.05, 2.5, 1.85, 1.1):  # one ring for every month of the drawdown
                k = (h + 0.6) / 4.05
                c = (px + dx * (1 - k), py + dx * (1 - k))
                m.tube([(*c, h - 0.02), (*c, h + 0.02 + m.rng.uniform(0, 0.03))], 0.146, m.jit(mix(SILT, ENAMEL, 0.35), 0.08), 9, caps=False)
        m.box((0, py, top - 0.34), (2.75, 0.16, 0.2), m.jit(WET, 0.1))
        if py < -11:
            a, b = (-1.17, 1.17) if i % 2 else (1.17, -1.17)
            beam(m, (a, py - 0.16, 0.7), (b, py - 0.16, 3.4), 0.05, 0.15, m.jit(soaked, 0.12))
            if i != 4:
                beam(m, (b, py + 0.12, 0.7), (a, py + 0.12, 3.4), 0.05, 0.15, m.jit(soaked, 0.12))
    for py, qy, s in ((-14, -18, 1), (-22, -18, -1), (-22, -27.4, 1)):
        beam(m, (s * 1.3, py, 0.9), (s * 1.3, qy, 3.3), 0.05, 0.15, m.jit(soaked, 0.12))
    for i in range(34):
        s, wy = m.rng.choice((-1, 1)), m.rng.uniform(-27, -9)
        z = m.rng.choice((top - 0.26, top - 0.26, 3.3, 2.4)) if any(abs(wy - r) < 0.5 for r in rows) else top - 0.26
        weed(m, (s * m.rng.uniform(1.0, 1.24), wy, z), m.rng.uniform(0.35, 1.3), m.rng.uniform(-0.7, 0.7))

    # Tyres for boats that used to come alongside.
    for ty, s in ((-12, 1), (-16.1, 1), (-20, 1), (-19.8, -1)):
        ring(m, (s * 1.44, ty, top - 0.62), (0, 1, 0), (0, 0, 1), 0.24, 0.095, [BLACK], 18, 7)
        m.tube([(s * 1.42, ty, top - 0.3), (s * 1.2, ty, top + 0.02)], 0.016, m.jit(DRY), 5)
    # Three ladders, three different owners.
    lx, ly = 1.42, -24.6
    ladder(m, (lx, ly, top + 0.95), (lx, ly, 2.75), (0, 1, 0), 0.46, STEEL)
    ladder(m, (lx + 0.07, ly + 0.02, 3.2), (lx + 0.22, ly + 0.03, 1.35), (0, 1, 0), 0.40, mix(DRY, MUSTARD, 0.3), r=0.03)
    ladder(m, (lx + 0.27, ly + 0.02, 1.8), (lx + 0.6, ly + 0.02, -0.1), (0, 1, 0), 0.36, ENAMEL, gap=0.24)
    for h, off in ((2.95, 0.05), (3.12, 0.05), (1.5, 0.25), (1.66, 0.24)):
        for s in (-1, 1):
            ring(m, (lx + off, ly + s * 0.2, h), (1, 0, 0), (0, 1, 0), 0.055, 0.014, [m.jit(RED if h < 2 else DRY)], 10, 5)
    # A handrail that gives up halfway.
    posts = [-0.6, -3.2, -5.8, -8.4, -11.0]
    for i, py in enumerate(posts):
        m.box((-1.24, py, top + 0.42), (0.085, 0.085, 1.05), m.jit(DRY, 0.12), rot=(m.rng.uniform(-0.04, 0.04), m.rng.uniform(-0.05, 0.03), 0))
    for p, q in zip(posts, posts[1:]):
        beam(m, (-1.24, p + 0.05, top + 0.86), (-1.24, q - 0.05, top + 0.86), 0.09, 0.045, m.jit(DRY, 0.12))
        beam(m, (-1.21, p, top + 0.42), (-1.21, q, top + 0.42), 0.03, 0.09, m.jit(DRY, 0.12))
    beam(m, (-1.24, -11.0, top + 0.86), (-1.32, -12.6, top + 0.03), 0.09, 0.045, m.jit(DRY))
    # The sign faces people walking out.
    S = Frame((-0.62, -27.5, top), (-1, 0, 0))
    m.box((-0.98, -27.56, top + 0.75), (0.09, 0.09, 1.7), m.jit(WET), rot=(0.02, 0.04, 0))
    m.fbox(S, 0, 0.78, 0.98, 1.5, 0, 0.03, m.jit(ENAMEL, 0.03), a_top=(0.02, 0.8))
    m.text(S, "NO", 0.39, 1.36, 0.2, 0.038, RED)
    m.text(S, "DIVING", 0.39, 1.14, 0.2, 0.038, RED)
    # Somebody still fishes here.
    cx, cy = 0.45, -26.6
    for k in range(4):
        m.box((cx, cy - 0.2 + k * 0.125, top + 0.43), (0.5, 0.112, 0.03), m.jit(BLUE, 0.1))
        m.box((cx, cy + 0.27 + k * 0.035, top + 0.56 + k * 0.125), (0.5, 0.025, 0.105), m.jit(BLUE, 0.1), rot=(-0.27, 0, 0))
    for s in (-1, 1):
        m.box((cx + s * 0.23, cy - 0.2, top + 0.2), (0.045, 0.045, 0.44), m.jit(BLUE))
        m.box((cx + s * 0.23, cy + 0.32, top + 0.47), (0.045, 0.045, 1.0), m.jit(BLUE), rot=(-0.14, 0, 0))
    tip = Vector((0.75, -29.5, top + 1.75))
    m.tube([(0.35, -27.0, top + 0.02), (0.42, -27.62, top + 0.52), (0.58, -28.6, top + 1.25), tuple(tip)], [0.018, 0.016, 0.011, 0.005], m.jit(OXIDE), 6)
    m.tube([tuple(tip), (0.76, -29.55, 0.05)], 0.004, mix(ENAMEL, STONE, 0.3), 3)
    m.tube([(0.76, -29.55, 0.0), (0.76, -29.55, 0.07), (0.76, -29.55, 0.14)], [0.01, 0.06, 0.02], RED, 8)
    m.tube([(1.0, -26.9, top + h) for h in (0.0, 0.3)], [0.12, 0.15], m.jit(STEEL), 12, caps=False)
    m.tube([(1.0, -26.9, top + h) for h in (0.01, 0.22)], [0.115, 0.14], m.jit(BLACK), 12, inside=False)
    ring(m, (1.17, -22, top + 0.33), (1, 0, 0), (0, 1, 0), 0.15, 0.022, [m.jit(DRY)], 14, 5)
    m.tube([(1.3, -22, top + 0.3), (1.52, -22.1, top - 0.5), (1.56, -22.2, 0.6), (1.9, -22.6, 0.03), (2.8, -23.2, 0.03)], 0.02, m.jit(DRY), 5)
    return m.finish(sag=0, lean=(0.07, 0), dirt_height=1.5, dirt_colour=mix(SILT, MUD, 0.5), dirt_most=0.6), 23.0, 2.6


def hull(m):
    """The boat herself, 3.5 metres long, her bow at -Y."""
    N, K, Lh = 10, 5, 3.5

    def at(i, j, inside=0.0, lap=0.0):
        t, u = i / N, j / K
        b = 0.02 + 0.66 * math.sin(math.pi * min(0.5, t * 0.86)) ** 0.75 * (1 - 0.32 * max(0, t - 0.6) / 0.4)
        sheer, keel = 0.46 + 0.24 * (1 - t) ** 2.2 + 0.05 * t * t, 0.14 * (1 - t) ** 5
        return Vector((max(0.0, b * math.sin(u * math.pi / 2) ** 0.85 + lap - inside), -Lh / 2 + t * Lh,
                       keel + (sheer - keel) * (1 - math.cos(u * math.pi / 2)) ** 0.85 + inside * 0.6))

    def mirror(p, s):
        return Vector((p.x * s, p.y, p.z))
    planks, trim = mix(OXIDE, STONE, 0.12), ENAMEL
    for s in (-1, 1):
        for j in range(K):
            for i in range(N):
                shade = m.jit(trim if j == K - 1 else planks, 0.1)
                q = [mirror(at(i, j, lap=0.014), s), mirror(at(i + 1, j, lap=0.014), s), mirror(at(i + 1, j + 1), s), mirror(at(i, j + 1), s)]
                w = [mirror(at(i, j, 0.03), s), mirror(at(i + 1, j, 0.03), s), mirror(at(i + 1, j + 1, 0.03), s), mirror(at(i, j + 1, 0.03), s)]
                m.poly(q if s > 0 else q[::-1], shade)
                m.poly(w[::-1] if s > 0 else w, m.jit(DRY, 0.13))
        m.tube([mirror(at(i, K, -0.012), s) + Vector((0, 0, 0.01)) for i in range(N + 1)], 0.026, m.jit(WET), 6)
        for i in range(2, N, 1):
            m.tube([mirror(at(i, j, 0.045), s) for j in range(K + 1)], 0.013, m.jit(WET, 0.1), 4)
    stern = [at(N, j) for j in range(K + 1)]
    both(m, [mirror(p, -1) for p in stern[::-1]] + stern[1:], m.jit(trim, 0.05))
    T = Frame((0.5, Lh / 2, 0), (-1, 0, 0))
    m.text(T, "PATIENCE", 0.5, 0.36, 0.16, 0.012, BLACK)
    m.tube([(0, -Lh / 2 - 0.03, 0.12), (0, -Lh / 2 - 0.05, 0.76)], 0.03, m.jit(WET), 6)
    m.tube([(0, -Lh / 2 + 0.3, -0.02), (0, Lh / 2, -0.03)], 0.03, m.jit(WET), 5)
    for i in (3, 6, 9):
        p = at(i, K)
        side = [at(i, j / 8, 0.05) for j in range(8 * K + 1)]
        wide = 2 * min(side, key=lambda q: abs(q.z - 0.29)).x - 0.02
        m.box((0, p.y, 0.31), (wide, 0.24, 0.03), m.jit(DRY, 0.1))


def rowboat():
    """Tied up properly by somebody who thought the lake would still be there in the morning."""
    m = Model("Rowboat", 101)
    m.M = Matrix.Translation((0, 0, 0.0)) @ Matrix.Rotation(0.25, 4, "Y") @ Matrix.Rotation(-0.05, 4, "X")
    hull(m)
    m.tube([(0.42, -1.25, 0.2), (0.1, 1.15, 0.45)], 0.022, m.jit(DRY), 6)
    m.box((0.07, 1.42, 0.475), (0.13, 0.62, 0.02), m.jit(DRY), rot=(0.1, 0, 0.13))
    m.M = Matrix.Identity(4)
    m.tube([(1.15, -0.9, 0.05), (1.5, 1.0, 0.04)], 0.022, m.jit(DRY), 6)
    m.box((1.555, 1.3, 0.035), (0.13, 0.62, 0.02), m.jit(DRY), rot=(0, 0, -0.18))
    for R in (0.2, 0.15, 0.1):
        ring(m, (-0.65, -2.35, 0.03 + (0.2 - R) * 0.3), (1, 0, 0), (0, 1, 0), R, 0.017, [m.jit(DRY)], 16, 5)
    m.tube([(0.1, -1.82, 0.72), (-0.05, -2.05, 0.3), (-0.3, -2.25, 0.03), (-0.47, -2.36, 0.04)], 0.016, m.jit(DRY), 5)
    mound(m, 0.35, 1.35, 0.14, spread=0.75)
    return m.finish(sag=0, dirt_height=0.16, dirt_most=0.7), 6.5, 0.4


MODELS = {"radio_station": radio_station, "radio_mast": radio_mast, "jetty": jetty, "rowboat": rowboat}
