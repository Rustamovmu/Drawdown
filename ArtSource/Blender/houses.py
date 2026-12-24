"""The four houses on the street besides Wren's. Each one should give away who lives there."""
from kit import *  # noqa: F401,F403
from parts import *  # noqa: F401,F403


def lancet(m, F, a, z, w, h, trim, mat=GLOW):
    """A pointed window, far too grand for the wall it is in."""
    half, spring = w / 2, z - h / 2 + h * 0.52
    arch = [(a + half, spring)]
    for i in range(1, 6):
        t = i / 6
        arch.append((a + half * (1 - t ** 1.7), spring + (z + h / 2 - spring) * math.sin(t * math.pi / 2)))
    arch.append((a, z + h / 2))
    arch += [(2 * a - p, q) for p, q in arch[-2::-1]]
    outline = [(a - half, z - h / 2), (a + half, z - h / 2)] + arch
    m.fbox(F, a - half - 0.1, a + half + 0.1, z - h / 2 - 0.05, z + h / 2 + 0.12, -0.02, 0.008, m.jit(trim, 0.05))
    flat(m, F, outline, 0.014, rgb("FFB45C"), mat)
    for (a0, z0), (a1, z1) in zip(outline, outline[1:] + outline[:1]):
        if abs(a1 - a0) + abs(z1 - z0) > 0.01:
            bar(m, F, a0, z0, a1, z1, 0.085, 0.0, 0.075, m.jit(trim, 0.05))
    bar(m, F, a, z - h / 2, a, z + h / 2 - 0.04, 0.032, 0.012, 0.045, trim)
    for k in (0.28, 0.52):
        bar(m, F, a - half, z - h / 2 + h * k, a + half, z - h / 2 + h * k, 0.03, 0.012, 0.042, trim)


def laid_door(m, p0, p1, colour):
    """An old door on its long edge, used as a fence panel. Panelled on both faces."""
    p0, p1 = Vector(p0), Vector(p1)
    F, L = Frame(p0, p1 - p0), (p1 - p0).length
    m.fbox(F, 0, L, 0.05, 0.86, -0.022, 0.022, m.jit(colour, 0.05))
    for a0, a1 in ((0.13, 0.44), (0.52, 0.93)) if L > 1.2 else ((0.12, 0.88),):
        for z0, z1 in ((0.15, 0.42), (0.50, 0.77)):
            m.fbox(F, a0 * L if L > 1.2 else a0 * L, a1 * L, z0, z1, -0.035, 0.035, m.jit(colour, 0.14))
    if L > 1.2:
        m.tube([F.pt(L * 0.48, 0.77, -0.08), F.pt(L * 0.48, 0.77, 0.08)], 0.03, m.jit(MUSTARD), 7)
    for p in (p0, p1):
        m.box(p + Vector((0, 0, 0.36)), (0.09, 0.09, 1.2), m.jit(WET, 0.14), rot=(m.rng.uniform(-0.04, 0.04), m.rng.uniform(-0.04, 0.04), 0))


def ada_house():
    """Ada Lindqvist left Old Pell last, and took as much of it with her as she could carry."""
    m = Model("AdaHouse", 31)
    W, D, B, H, rise = 5.6, 7.0, 0.35, 2.5, 3.0
    x, y = W / 2, D / 2
    F = shell(m, W, D, B, H, mix(BONE, SAGE, 0.18), {
        "front": [(0.93, 2.57, 0, 2.25), hole(4.2, 1.4, 0.9, 1.2), (2.3, 3.3, 2.75, 4.42)],
        "left": [hole(1.6, 1.45, 0.7, 1.2), hole(3.6, 1.6, 1.1, 0.8), hole(5.5, 1.4, 0.6, 1.3)],
        "right": [hole(2.0, 1.5, 0.9, 1.1), hole(5.0, 1.6, 0.7, 0.7)],
        "back": [hole(2.8, 1.5, 0.8, 0.9)]}, rise, "y")
    for a, flip in ((1.41, 0), (2.09, 1)):
        m.door(F["front"], a, 0.04, m.jit(OXIDE, 0.04), BONE, w=0.66)
    lancet(m, F["front"], 2.8, 3.57, 0.78, 1.5, STONE)
    m.window(F["front"], 4.2, 1.4, 0.9, 1.2, BONE, curtain=0.36)
    # No two windows match, because they came from different houses.
    m.window(F["left"], 1.6, 1.45, 0.7, 1.2, MUSTARD, lit=False)
    m.window(F["left"], 3.6, 1.6, 1.1, 0.8, BONE, bars=(2, 1))
    m.window(F["left"], 5.5, 1.4, 0.6, 1.3, BLUE, bars=(0, 2))
    m.window(F["right"], 2.0, 1.5, 0.9, 1.1, BLUE)
    m.window(F["right"], 5.0, 1.6, 0.7, 0.7, OXIDE, lit=False, bars=(1, 0))
    m.window(F["back"], 2.8, 1.5, 0.8, 0.9, BONE, lit=False)
    roof(m, W, D, B + H, rise, OXIDE, BONE, "y", eave=0.32, verge=0.34)
    m.chimney(0.95, 2.1, B + H + 1.2, B + H + rise + 0.45)
    dx = -x + 1.75
    stoop(m, dx, -y, B - 0.03, 1.9)

    # The fence of rescued doors, with the gate gap lined up with her own.
    fy, colours = -y - 2.5, (BLUE, MUSTARD, OXIDE, SAGE, ENAMEL, RED)
    runs = [((-4.45, fy), (-3.75, fy)), ((-3.75, fy), (dx - 0.72, fy)), ((dx + 0.72, fy), (1.70, fy)), ((1.70, fy), (3.72, fy)),
            ((3.72, fy), (4.45, fy)), ((-4.45, -y - 0.45), (-4.45, fy)), ((4.45, fy), (4.45, -y - 0.45))]
    for i, (p, q) in enumerate(runs):
        lift = m.rng.uniform(-0.02, 0.03)
        laid_door(m, (*p, lift), (*q, lift + m.rng.uniform(-0.03, 0.03)), colours[(i * 5 + 1) % 6])

    # Bean poles and a bed edged with bricks.
    for i in range(6):
        t = i * math.pi / 3
        m.tube([(3.1 + 0.42 * math.cos(t), -4.65 + 0.42 * math.sin(t), -0.05), (3.1 - 0.05 * math.cos(t), -4.65 - 0.05 * math.sin(t), 2.05)], 0.016, m.jit(DRY, 0.2), 5)
    for i in range(16):
        t = i * math.pi / 8
        m.box((3.1 + 0.72 * math.cos(t), -4.65 + 0.72 * math.sin(t), 0.03), (0.22, 0.1, 0.12), m.jit(BRICK, 0.2), rot=(0.3, 0, t + math.pi / 2))
    # Rain barrel under a downpipe.
    bx, by = -x - 0.42, -y + 0.5
    m.tube([(bx, by, 0), (bx, by, 0.25), (bx, by, 0.62), (bx, by, 0.88)], [0.27, 0.32, 0.32, 0.28], m.jit(WET), 12)
    for h in (0.2, 0.68):
        m.tube([(bx, by, h), (bx, by, h + 0.05)], 0.33, m.jit(RUST), 12, caps=False)
    m.tube([(bx + 0.1, by, B + H - 0.3), (bx + 0.1, by, 1.0)], 0.036, m.jit(STEEL), 6)
    plot(m, -4.65, 4.65, -6.2, 4.0, dx, -y - 1.2)
    return m.finish(sag=0.12, lean=(0.06, 0)), 15.0, 2.4


@out_of(CLOTH)
def wetsuit(m, F, a, z, d, stripe):
    """Hung up to dry by the shoulders. From a distance it is a person."""
    def part(a0, a1, z0, z1, colour=BLACK, thick=0.045, top=None):
        m.fbox(F, a + a0, a + a1, z + z0, z + z1, d - thick, d + thick, m.jit(colour, 0.12), a_top=top and (a + top[0], a + top[1]))
    part(-0.17, 0.17, -0.62, 0, top=(-0.23, 0.23))
    part(-0.05, 0.05, 0, 0.09)
    for s in (-1, 1):
        part(min(s * 0.24, s * 0.36), max(s * 0.24, s * 0.36), -0.62, -0.02, top=tuple(sorted((s * 0.19, s * 0.31))))
        part(min(s * 0.03, s * 0.18), max(s * 0.03, s * 0.18), -1.38, -0.62, top=tuple(sorted((s * 0.01, s * 0.17))))
        part(min(s * 0.13, s * 0.17), max(s * 0.13, s * 0.17), -0.60, -0.06, stripe, 0.052)
    m.tube([F.pt(a, z + 0.08, d), F.pt(a, z + 0.2, d)], 0.008, STEEL, 4)


def farrow_house():
    """The diver's house: tall, salt-stained, and there is always something dripping."""
    m = Model("FarrowHouse", 47)
    W, D, B, H, rise = 6.4, 6.4, 0.45, 5.3, 1.6
    x, y = W / 2, D / 2
    F = shell(m, W, D, B, H, mix(MUSTARD, BONE, 0.22), {
        "front": [(0.72, 1.88, 0, 2.2), hole(4.3, 1.5, 1.6, 1.3), hole(1.5, 4.15, 0.9, 1.2), hole(4.6, 4.15, 0.9, 1.2)],
        "right": [hole(1.6, 4.2, 0.9, 1.1), (4.42, 5.58, 2.7, 4.95)],
        "left": [hole(1.7, 1.5, 0.9, 1.1), hole(4.7, 1.5, 0.9, 1.1), hole(3.2, 4.15, 0.9, 1.1)],
        "back": [hole(2.0, 1.5, 0.9, 1.0), hole(4.4, 4.1, 0.9, 1.1)]}, rise)
    f, r = F["front"], F["right"]
    m.door(f, 1.3, 0.05, m.jit(BLUE, 0.04), BONE)
    m.window(f, 4.3, 1.5, 1.6, 1.3, BONE, bars=(2, 1))
    m.window(f, 1.5, 4.15, 0.9, 1.2, BONE, lit=False)
    m.window(f, 4.6, 4.15, 0.9, 1.2, BONE, curtain=0.4)
    m.window(r, 1.6, 4.2, 0.9, 1.1, BONE)
    m.door(r, 5.0, 2.75, m.jit(OXIDE, 0.04), BONE)
    m.window(F["left"], 1.7, 1.5, 0.9, 1.1, BONE)
    m.window(F["left"], 4.7, 1.5, 0.9, 1.1, BONE, lit=False)
    m.window(F["left"], 3.2, 4.15, 0.9, 1.1, BONE, curtain=0.45)
    m.window(F["back"], 2.0, 1.5, 0.9, 1.0, BONE, lit=False)
    m.window(F["back"], 4.4, 4.1, 0.9, 1.1, BONE, lit=False)
    for side, L in (("front", W), ("right", D), ("back", W), ("left", D)):
        m.fbox(F[side], -0.04, L + 0.04, 2.58, 2.72, 0, 0.065, m.jit(BONE, 0.05))
    roof(m, W, D, B + H, rise, TAR, BONE, eave=0.38, verge=0.3)

    # Outside stairs up to the second floor, built later and by a different hand.
    n = 17
    for i in range(n):
        a, z = 0.2 + i * 0.255, -B + (i + 1) * (B + 2.7) / n
        m.fbox(r, a - 0.15, a + 0.15, z - 0.045, z, 0.1, 1.12, m.jit(DRY, 0.16))
    for d in (0.13, 1.09):
        beam(m, r.pt(0.0, -B - 0.05, d), r.pt(4.42, 2.44, d), 0.05, 0.24, m.jit(WET))
    m.fbox(r, 4.36, 5.92, 2.6, 2.7, 0.03, 1.25, m.jit(DRY, 0.1))
    for a in (4.42, 5.84):
        m.fbox(r, a - 0.05, a + 0.05, -B - 0.3, 3.72, 1.13, 1.23, m.jit(WET, 0.1))
    for i in range(0, n, 4):
        a, z = 0.2 + i * 0.255, -B + (i + 1) * (B + 2.7) / n
        m.fbox(r, a - 0.03, a + 0.03, z, z + 0.95, 1.05, 1.11, m.jit(DRY, 0.1))
    m.tube([r.pt(0.2, 0.68, 1.08), r.pt(4.42, 3.62, 1.15)], 0.03, m.jit(DRY), 6)
    for h in (3.15, 3.66):
        m.fbox(r, 4.4, 5.86, h, h + 0.05, 1.15, 1.2, m.jit(DRY))
        m.fbox(r, 5.81, 5.86, h, h + 0.05, 0.05, 1.18, m.jit(DRY))
    wetsuit(m, r, 4.82, 2.38, 1.18, MUSTARD)
    wetsuit(m, r, 5.42, 2.38, 1.18, RED)

    # Air tanks in a rack under the stairs.
    for i, c in enumerate((ENAMEL, BLUE, ENAMEL, MUSTARD, BLUE)):
        p = r.pt(3.05 + i * 0.235, -B, 0.42)
        m.tube([p, p + Vector((0, 0, 0.6)), p + Vector((0, 0, 0.69)), p + Vector((0, 0, 0.72))], [0.092, 0.092, 0.055, 0.03], m.jit(c, 0.1), 10)
        m.tube([p + Vector((0, 0, 0.7)), p + Vector((0, 0, 0.8))], 0.022, STEEL, 6)
    for h in (0.16, 0.5):
        m.fbox(r, 2.9, 4.15, -B + h, -B + h + 0.05, 0.53, 0.57, m.jit(WET))
    # Small roof over the front door.
    dx = -x + 1.3
    stoop(m, dx, -y, B - 0.03, 1.7, DRY, 1.15)
    for s in (-1, 1):
        m.box((dx + s * 0.76, -y - 1.05, B + 1.13), (0.09, 0.09, 2.3), m.jit(BONE, 0.06))
    m.slope((dx - 1.05, -y - 1.32, B + 2.26), (dx + 1.05, -y - 1.32, B + 2.26), (dx - 1.05, -y + 0.02, B + 2.62), (dx + 1.05, -y + 0.02, B + 2.62), TAR)
    # An old brass diving helmet keeps the door company.
    c = Vector((dx + 1.35, -y - 0.5, 0.0))
    m.box(c + Vector((0, 0, 0.24)), (0.46, 0.46, 0.52), m.jit(DRY, 0.14), rot=(0, 0, 0.2))
    brass = mix(MUSTARD, RUST, 0.25)
    m.tube([c + Vector((0, 0, h)) for h in (0.50, 0.56, 0.60, 0.68, 0.80, 0.91, 0.98, 1.0)], [0.24, 0.23, 0.14, 0.19, 0.215, 0.18, 0.09, 0.02], m.jit(brass), 14)
    for d in (Vector((0, -1, 0)), Vector((1, -0.3, 0)).normalized(), Vector((-1, -0.3, 0)).normalized()):
        p = c + Vector((0, 0, 0.8)) + d * 0.17
        m.tube([p, p + d * 0.07], 0.085, m.jit(brass), 10)
        m.tube([p + d * 0.068, p + d * 0.075], 0.062, BLACK, 10, mat=GLASS)
    # Swim fins drying on nails.
    for i, col in enumerate((BLACK, BLACK, BLUE, BLUE, RED, RED)):
        a, z = 2.15 + i * 0.15 + (i // 2) * 0.09, 1.72 - (i % 2) * 0.02
        m.fbox(f, a - 0.065, a + 0.065, z - 0.52, z - 0.14, 0.045, 0.07, m.jit(col, 0.1), a_top=(a - 0.04, a + 0.04))
        m.fbox(f, a - 0.045, a + 0.045, z - 0.14, z, 0.045, 0.11, m.jit(col, 0.1))

    # Lookout on the ridge, where somebody used to watch for his boat.
    top, w, d = B + H + rise + 0.12, 2.5, 1.9
    for s in (-1, 1):
        for e in (-1, 1):
            m.box((s * (w / 2 - 0.08), e * (d / 2 - 0.08), top - 0.35), (0.1, 0.1, 0.95), m.jit(BONE))
            m.box((s * (w / 2 - 0.05), e * (d / 2 - 0.05), top + 0.47), (0.085, 0.085, 0.98), m.jit(BONE, 0.06))
    m.planks(-w / 2, w / 2, -d / 2, d / 2, top, DRY, along="y", width=0.16)
    for e in (-1, 1):
        for h in (0.18, 0.9):
            m.box((0, e * (d / 2 - 0.05), top + h), (w, 0.055, 0.055), m.jit(BONE))
            m.box((e * (w / 2 - 0.05), 0, top + h), (0.055, d, 0.055), m.jit(BONE))
        for i in range(1, 12):
            if (e, i) != (-1, 7):
                m.box((-w / 2 + w * i / 12, e * (d / 2 - 0.05), top + 0.54), (0.03, 0.03, 0.7), m.jit(BONE, 0.08))
        for i in range(1, 9):
            m.box((e * (w / 2 - 0.05), -d / 2 + d * i / 9, top + 0.54), (0.03, 0.03, 0.7), m.jit(BONE, 0.08))
    for t in (0.3, 2.4, 4.5):
        m.tube([(-0.55 + 0.32 * math.cos(t), 0.32 * math.sin(t), top), (-0.55, 0, top + 1.05)], 0.018, m.jit(WET), 5)
    m.tube([(-0.2, -0.04, top + 1.0), (-0.75, 0.0, top + 1.12), (-1.2, 0.03, top + 1.2)], [0.035, 0.045, 0.06], m.jit(brass), 9)
    plot(m, -4.2, 4.9, -6.2, 3.9, dx, -y - 1.7)
    return m.finish(sag=0.08, lean=(-0.07, 0.03)), 18.0, 3.9


def tamura_house():
    """Gus's family keeps the town's papers. The papers are winning."""
    m = Model("TamuraHouse", 59)
    W, D, B, H = 7.0, 7.0, 0.4, 2.6
    r1, i1, r2 = 2.1, 0.85, 1.05
    x, y, rise = W / 2, D / 2, r1 + r2

    def profile(h):
        if h <= H:
            return 0.0
        return i1 * (h - H) / r1 if h <= H + r1 else i1 + (x - i1) * (h - H - r1) / r2
    colour = mix(SAGE, BONE, 0.15)
    F = shell(m, W, D, B, H, colour, {
        "front": [(0, W, 0, 2.45), hole(2.3, 4.0, 0.9, 1.2), hole(4.7, 4.0, 0.9, 1.2)],
        "left": [hole(2.0, 1.5, 0.9, 1.1), hole(5.0, 1.5, 0.9, 1.1)],
        "right": [hole(2.0, 1.5, 0.9, 1.1), hole(4.8, 1.5, 0.9, 1.1)],
        "back": [hole(3.5, 1.5, 0.9, 1.1), hole(3.5, 4.0, 0.9, 1.1)]}, rise, "y", profile=profile,
        gable_top=[(W - i1, H + r1), (W / 2, H + rise - 0.04), (i1, H + r1)])
    m.window(F["front"], 2.3, 4.0, 0.9, 1.2, BONE, curtain=0.2)
    m.window(F["front"], 4.7, 4.0, 0.9, 1.2, BONE, lit=False)
    for side, a, lit in (("left", 2.0, True), ("left", 5.0, True), ("right", 2.0, False), ("right", 4.8, True), ("back", 3.5, False)):
        m.window(F[side], a, 1.5, 0.9, 1.1, BONE, lit=lit, curtain=0)
        for k in range(7):  # boxes stacked against the glass
            b0 = a - 0.45 + k * 0.128
            m.fbox(F[side], b0, b0 + 0.118, 0.95, 1.05 + m.rng.uniform(0.05, 0.62), 0.005, 0.012, m.jit(WET, 0.25))
    m.window(F["back"], 3.5, 4.0, 0.9, 1.1, BONE, lit=False)

    # Barn roof: steep below the knuckle, shallow above it.
    e, v = 0.16, y + 0.34
    eave, knee, top = (x + e, B + H - e * r1 / i1), (x - i1 + 0.03, B + H + r1 + 0.02), (0.0, B + H + rise + 0.03)
    for s in (-1, 1):
        for (xa, za), (xb, zb) in ((eave, knee), ((knee[0] + 0.12, knee[1] - 0.045), top)):
            q = [(s * xa, -s * v, za), (s * xa, s * v, za), (s * xb, -s * v, zb), (s * xb, s * v, zb)]
            m.slope(*q, mix(TAR, OXIDE, 0.25))
        for g in (-1, 1):
            for p, q in ((eave, knee), (knee, top)):
                m.tube([(s * p[0], g * (v + 0.01), p[1] - 0.04), (s * q[0], g * (v + 0.01), q[1] - 0.04)], 0.07, m.jit(BONE, 0.05), 4)
    a = -v
    while a < v:
        for s in (-1, 1):
            m.box((s * 0.075, a + 0.18, top[1] + 0.04), (0.19, 0.35, 0.03), m.jit(TAR, 0.15), rot=(0, s * 0.37, 0))
        a += 0.36

    # The glass porch, given over to boxes.
    pd = 1.8
    P = Frame((-x, -y - pd, B), (1, 0, 0))
    m.core(-x, x, -y - pd, -y + 0.05, -0.15, B + 2.3)
    m.stones(Frame((-x, -y - pd, 0), (1, 0, 0)), W, B)
    door_a = 5.95
    bays = [0.8 + i * 1.22 for i in range(4)]
    m.clapboard(P, W, 2.32, colour, [hole(b, 1.52, 1.0, 1.3) for b in bays] + [(door_a - 0.56, door_a + 0.56, 0, 2.2)])
    for b in bays:
        m.window(P, b, 1.52, 1.0, 1.3, BONE, bars=(1, 2), curtain=0)
    m.door(P, door_a, 0.04, m.jit(MUSTARD, 0.04), BONE, h=1.98)
    piles = [(0.34, 0.3, 0.95), (0.66, 0.26, 0.55), (0.94, 0.3, 1.1), (1.62, 0.44, 0.7), (2.1, 0.34, 0.98), (2.82, 0.3, 0.42),
             (3.14, 0.36, 1.18), (4.02, 0.5, 0.62), (4.5, 0.34, 0.88)]
    for a0, w, h in piles:
        z, lean = 0.87, 0.0
        while z < 0.87 + h:
            step = m.rng.uniform(0.07, 0.17)
            lean += m.rng.uniform(-0.018, 0.018)
            m.fbox(P, a0 + lean, a0 + w + lean, z, z + step - 0.008, 0.005, 0.011, m.jit(BLACK if m.rng.random() < 0.6 else WET, 0.25))
            z += step
    for ends in (Frame((x, -y - pd, B), (0, 1, 0)), Frame((-x, -y, B), (0, -1, 0))):
        m.stones(Frame(ends.o - Vector((0, 0, B)), ends.u), pd, B)
        m.clapboard(ends, pd, 2.32, colour, [hole(pd / 2, 1.52, 1.0, 1.3)])
        m.window(ends, pd / 2, 1.52, 1.0, 1.3, BONE, bars=(1, 2), curtain=0)
        peak = pd if ends.u.y > 0 else 0  # board up the triangle under the porch roof
        both(m, [ends.pt(0, 2.27, 0.02), ends.pt(pd, 2.27, 0.02), ends.pt(peak, 2.75, 0.02)], m.jit(colour))
    for cx in (-x, x):
        m.box((cx, -y - pd, B + 1.16), (0.13, 0.13, 2.32), m.jit(BONE, 0.05))
    m.slope((-x - 0.2, -y - pd - 0.28, B + 2.27), (x + 0.2, -y - pd - 0.28, B + 2.27), (-x - 0.2, -y + 0.02, B + 2.82), (x + 0.2, -y + 0.02, B + 2.82), mix(TAR, OXIDE, 0.25))
    stoop(m, -x + door_a, -y - pd, B - 0.03, 1.5)

    # Signs: one painted properly, one written in annoyance.
    S = Frame((-x + 0.45, -y - pd - 0.2, B + 2.42), (1, 0, 0))
    for k in range(10):
        m.fbox(S, k * 0.34, (k + 1) * 0.34, 0, 0.52, 0, 0.035, m.jit(BONE, 0.03))
    m.text(S, "TOWN ARCHIVE", 1.7, 0.26, 0.4, 0.042, BLACK, wobble=0.004)
    for a in (0.35, 2.9):
        m.fbox(S, a, a + 0.07, -0.2, 0.5, -0.07, 0, m.jit(WET))
    N = Frame((-x + door_a - 1.1, -y - pd, B), (1, 0, 0))
    m.fbox(N, 0.02, 0.44, 1.12, 1.42, 0.045, 0.06, m.jit(ENAMEL), a_top=(0.0, 0.43))
    for i, words in enumerate(("KNOCK", "LOUDLY")):
        m.text(N, words, 0.225, 1.335 - i * 0.12, 0.105, 0.066, OXIDE)
    # Bundles of newspaper that did not fit.
    for i, (bx, by, h) in enumerate(((3.25, -5.75, 3), (3.28, -6.12, 2), (0.75, -5.6, 4), (0.36, -5.62, 2), (0.7, -5.95, 1))):
        for k in range(h):
            r = m.rng.uniform(-0.12, 0.12)
            m.box((bx, by, 0.07 + k * 0.135), (0.36, 0.28, 0.125), m.jit(ENAMEL, 0.12), rot=(0, 0, r))
            m.box((bx, by, 0.07 + k * 0.135), (0.02, 0.288, 0.131), m.jit(DRY), rot=(0, 0, r))
    # Weathervane: a rowing boat, still pointing at the water.
    vz = top[1] + 0.05
    m.tube([(0, -2.2, vz), (0, -2.2, vz + 0.95)], 0.016, BLACK, 5)
    V = Frame((0.0, -2.2, vz + 0.72), (-0.97, 0.24, 0))
    both(m, [V.pt(a, z, 0) for a, z in ((-0.36, 0.1), (-0.24, 0), (0.24, 0), (0.42, 0.13), (0.3, 0.1), (-0.3, 0.09))], BLACK)
    for s in (-0.1, 0.12):
        bar(m, V, s, 0.06, s - 0.17, -0.12, 0.016, -0.005, 0.005, BLACK)
    plot(m, -4.3, 4.3, -7.4, 4.0, -x + door_a, -y - pd - 1.5)
    return m.finish(sag=0.10, lean=(0.05, -0.02)), 17.5, 3.0


@out_of(RUSTED)
def corrugated(m, p, u, v, colour, waves=12, rows=4, rust=0.5):
    """One loose sheet of roofing. `u` runs across the waves and `v` along them."""
    p, u, v = Vector(p), Vector(u), Vector(v)
    n = u.cross(v).normalized()
    for i in range(waves):
        ha, hb = (0.02 if i % 2 else -0.02), (-0.02 if i % 2 else 0.02)
        for j in range(rows):
            k = min(1, max(0, rust + m.rng.uniform(-0.4, 0.4)))
            q = [p + u * (i / waves) + v * (j / rows) + n * ha, p + u * ((i + 1) / waves) + v * (j / rows) + n * hb,
                 p + u * ((i + 1) / waves) + v * ((j + 1) / rows) + n * hb, p + u * (i / waves) + v * ((j + 1) / rows) + n * ha]
            shade = mix(colour, RUST, k)
            m.poly(q, shade)
            m.poly([c - n * 0.006 for c in q][::-1], shade)


def empty_house():
    """Bought by the Water Authority, boarded up, and left to fall down."""
    m = Model("EmptyHouse", 71)
    W, D, B, H, rise = 8.4, 6.0, 0.4, 2.5, 1.7
    x, y = W / 2, D / 2
    colour, trim = mix(OXIDE, STONE, 0.5), mix(BONE, STONE, 0.35)
    F = shell(m, W, D, B, H, colour, {
        "front": [hole(1.7, 1.45, 1.5, 1.2), (4.02, 5.18, 0, 2.2), hole(6.9, 1.45, 1.1, 1.2)],
        "right": [hole(3.0, 1.5, 0.9, 1.1)], "left": [hole(3.0, 1.5, 0.9, 1.1)], "back": [hole(2.4, 1.5, 0.9, 1.1), hole(6.0, 1.5, 0.9, 1.1)]}, trim=trim)
    f = F["front"]
    boarded(m, f, 1.7, 1.45, 1.5, 1.2, trim)
    boarded(m, f, 6.9, 1.45, 1.1, 1.2, trim)
    boarded(m, F["right"], 3.0, 1.5, 0.9, 1.1, trim)
    boarded(m, F["left"], 3.0, 1.5, 0.9, 1.1, trim)
    for a in (2.4, 6.0):
        boarded(m, F["back"], a, 1.5, 0.9, 1.1, trim)
    m.door(f, 4.6, 0.04, m.jit(mix(BLUE, STONE, 0.5), 0.05), trim, pane=False)
    for z0, z1 in ((0.75, 0.98), (1.55, 1.36)):
        bar(m, f, 3.92, z0, 5.3, z1, 0.2, 0.07, 0.095, m.jit(DRY, 0.18))
    m.fbox(f, 4.42, 4.76, 1.66, 2.0, 0.03, 0.04, m.jit(ENAMEL), a_top=(4.40, 4.75))
    for i in range(4):
        m.fbox(f, 4.47, 4.7 - 0.05 * (i % 2), 1.72 + i * 0.055, 1.735 + i * 0.055, 0.04, 0.044, BLACK)
    stoop(m, 0.4, -y, B - 0.03, 1.6)
    ez = hip_roof(m, W, D, B + H, rise, mix(TAR, STONE, 0.3), trim, missing=0.085)

    # A tarpaulin over the worst of it, held down with bricks.
    e0, e1, top0, top1 = Vector((1.3, -y - 0.42, ez)), Vector((3.9, -y - 0.42, ez)), Vector((0.75, 0, B + H + rise)), Vector((1.2, 0, B + H + rise))
    n = (e1 - e0).cross(top0 - e0).normalized()

    def tarp(i, j):
        s, t = i / 6, 0.14 + 0.6 * j / 5
        return e0.lerp(e1, s).lerp(top0.lerp(top1, s), t) + n * (0.075 + 0.045 * abs(noise.noise(Vector((i * 0.9, j * 0.8, 4.2)))))
    for i in range(6):
        for j in range(5):
            both(m, [tarp(i, j), tarp(i + 1, j), tarp(i + 1, j + 1), tarp(i, j + 1)], m.jit(BLUE, 0.07))
    for i, j in ((0, 0), (3, 0), (6, 0), (0, 5), (6, 5), (6, 3)):
        m.box(tarp(i, j) + n * 0.05, (0.21, 0.1, 0.07), m.jit(BRICK, 0.2), rot=(0.5, 0, 0.3 * i))
    # The gutter let go at one end.
    m.tube([(-x - 0.35, -y - 0.45, ez - 0.05), (-0.8, -y - 0.46, ez - 0.09)], 0.05, m.jit(STEEL), 6)
    m.tube([(-0.75, -y - 0.46, ez - 0.1), (-3.3, -y - 1.0, 0.04)], 0.05, m.jit(RUST), 6)
    m.chimney(-2.1, 0.8, B + H + 0.6, B + H + rise - 0.1)
    for i in range(9):
        m.box((-2.6 + m.rng.uniform(-0.9, 0.9), -y - 0.75 + m.rng.uniform(-0.35, 0.5), 0.035), (0.21, 0.1, 0.07), m.jit(BRICK, 0.2), rot=(0, 0, m.rng.uniform(0, 3)))

    # Carport on the uphill side, down on its knees. The ground rises that way, so it starts below zero.
    for i in range(5):
        slide = m.rng.uniform(-0.12, 0.12)
        corrugated(m, (x + 3.25 + slide, -2.45 + i * 0.93, 0.34 + 0.05 * (i % 2)), (0, 0.98, 0), (-3.2, 0, 2.05), m.jit(STEEL, 0.12), rust=0.62)
    m.tube([(x + 1.7, -2.5, -0.1), (x + 1.55, -2.45, 1.38)], 0.06, m.jit(WET), 7)
    m.tube([(x + 1.9, 2.2, -0.1), (x + 1.6, 2.15, 1.3)], 0.06, m.jit(WET), 7)
    m.tube([(x + 3.5, -2.9, 0.22), (x + 1.1, -3.5, 0.1)], 0.06, m.jit(WET), 7)

    # Survey stakes and the Authority's sign.
    for sx, sy in ((-3.6, -y - 1.6), (-1.2, -y - 2.3), (2.0, -y - 2.0), (3.9, -y - 1.2)):
        r = (m.rng.uniform(-0.1, 0.1), m.rng.uniform(-0.1, 0.1), m.rng.uniform(0, 1))
        m.box((sx, sy, 0.22), (0.045, 0.045, 0.6), m.jit(DRY), rot=r)
        m.box((sx + r[1] * 0.3, sy - r[0] * 0.3, 0.53), (0.05, 0.05, 0.12), m.jit(RED), rot=r)
    S = Frame((-3.75, -y - 2.55, 0.75), (1, 0, 0))
    for a in (0.2, 1.75):
        m.fbox(S, a, a + 0.09, -1.1, 1.0, -0.09, 0, m.jit(WET))
    for k in range(6):
        m.fbox(S, k * 0.34, (k + 1) * 0.34, 0, 1.05, 0, 0.025, m.jit(ENAMEL, 0.02))
    m.fbox(S, 0, 2.04, 0.74, 1.05, 0.02, 0.032, m.jit(BLUE))
    m.text(S, "TRI-VALLEY WATER", 1.02, 0.89, 0.19, 0.04, ENAMEL)
    m.text(S, "NO ENTRY", 1.02, 0.48, 0.33, 0.034, RED)
    m.text(S, "PROPERTY OF THE AUTHORITY", 1.02, 0.17, 0.115, 0.034, BLACK)
    plot(m, -4.9, 4.45, -6.2, 3.8, 0.4, -y - 1.5)
    return m.finish(sag=0.17, lean=(0.05, 0.03)), 17.5, 2.1


MODELS = {"ada_house": ada_house, "farrow_house": farrow_house, "tamura_house": tamura_house, "empty_house": empty_house}
