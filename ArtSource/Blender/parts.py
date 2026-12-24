"""Pieces shared by several buildings."""
from kit import *  # noqa: F401,F403


def mix(a, b, k):
    return tuple(x * (1 - k) + y * k for x, y in zip(a, b))


def hole(a, z, w, h):
    """Where the siding stops around a window centred at (a, z)."""
    return (a - w / 2 - 0.08, a + w / 2 + 0.08, z - h / 2 - 0.05, z + h / 2 + 0.12)


def bar(m, F, a0, z0, a1, z1, w, d0, d1, colour, mat=PAINTED):
    """A flat strip nailed to a wall at any angle."""
    e = Vector((a1 - a0, z1 - z0)).normalized()
    p = Vector((-e.y, e.x)) * (w / 2)
    low = [(a0 - p.x, z0 - p.y), (a1 - p.x, z1 - p.y)]
    top = [(a0 + p.x, z0 + p.y), (a1 + p.x, z1 + p.y)]
    m.hexa([F.pt(*low[0], d1), F.pt(*low[1], d1), F.pt(*low[1], d0), F.pt(*low[0], d0),
            F.pt(*top[0], d1), F.pt(*top[1], d1), F.pt(*top[1], d0), F.pt(*top[0], d0)], colour, mat)


def beam(m, p0, p1, w, h, colour):
    """A timber between two points, on edge. Not for vertical posts."""
    p0, p1 = Vector(p0), Vector(p1)
    s = Vector((0, 0, 1)).cross(p1 - p0).normalized() * (w / 2)
    u = Vector((0, 0, h))
    m.hexa([p0 - s, p1 - s, p1 + s, p0 + s, p0 - s + u, p1 - s + u, p1 + s + u, p0 + s + u], colour)


def flat(m, F, points, d, colour, mat=PAINTED):
    """A cut-out shape on a wall, points anticlockwise seen from outside."""
    m.poly([F.pt(a, z, d) for a, z in points], colour, mat)


def disc(m, F, a, z, r, d, colour, sides=14, squash=1.0, mat=PAINTED):
    flat(m, F, [(a + r * math.cos(t), z + r * squash * math.sin(t)) for t in (2 * math.pi * i / sides for i in range(sides))], d, colour, mat)


def both(m, points, colour, mat=PAINTED):
    """A thin sheet you can see from either side."""
    m.poly(points, colour, mat)
    m.poly(points[::-1], colour, mat)


def shell(m, W, D, B, H, colour, holes=None, rise=0.0, ridge="x", trim=BONE, stone=True, profile=None, gable_top=None):
    """Four sided walls with a dark core behind them. Returns the wall frames."""
    x, y, holes = W / 2, D / 2, holes or {}
    F = {"front": Frame((-x, -y, B), (1, 0, 0)), "right": Frame((x, -y, B), (0, 1, 0)),
         "back": Frame((x, y, B), (-1, 0, 0)), "left": Frame((-x, y, B), (0, -1, 0))}
    ends = ("left", "right") if ridge == "x" else ("front", "back")
    m.core(-x, x, -y, y, -0.15, B + H)
    for side, L in (("front", W), ("right", D), ("back", W), ("left", D)):
        f, g = F[side], rise if side in ends else 0.0
        if stone:
            m.stones(Frame(f.o - Vector((0, 0, B)), f.u), L, B)
            m.fbox(f, -0.03, L + 0.03, -0.03, 0.13, 0, 0.055, m.jit(trim, 0.04))
        m.clapboard(f, L, H, colour, holes.get(side, ()), gable=g, profile=profile if g else None)
        if g:
            top = gable_top or [(L / 2, H + g - 0.04)]
            both(m, [f.pt(0.02, H, -0.015), f.pt(L - 0.02, H, -0.015)] + [f.pt(a, z, -0.015) for a, z in top], TAR)
    for cx in (-x, x):
        for cy in (-y, y):
            m.box((cx, cy, B + H / 2 - 0.06), (0.13, 0.13, H - 0.12), m.jit(trim, 0.05))
    return F


def roof(m, W, D, z, rise, colour, trim=BONE, ridge="x", **kw):
    keep = m.M
    if ridge == "y":
        m.M = keep @ Matrix.Rotation(math.pi / 2, 4, "Z")
        W, D = D, W
    m.gable_roof(W, D, z, rise, colour, trim, **kw)
    m.M = keep


def hip_roof(m, W, D, z, rise, colour, trim=BONE, over=0.42, missing=0.012):
    k = rise / (D / 2)
    ex, ey, ez, rx, zr = W / 2 + over, D / 2 + over, z - over * k, max(0.0, (W - D) / 2), z + rise
    a, b, c, d = (-ex, -ey, ez), (ex, -ey, ez), (ex, ey, ez), (-ex, ey, ez)
    l, r = (-rx, 0, zr), (rx, 0, zr)
    for e0, e1, r0, r1 in ((a, b, l, r), (b, c, r, r), (c, d, r, l), (d, a, l, l)):
        m.slope(e0, e1, r0, r1, colour, missing=missing)
    for p, q in ((a, b), (b, c), (c, d), (d, a)):
        beam(m, Vector(p) - Vector((0, 0, 0.15)), Vector(q) - Vector((0, 0, 0.15)), 0.04, 0.15, m.jit(trim, 0.06))
    for p, q in ((a, l), (b, r), (c, r), (d, l), (l, r)):
        p, q = Vector(p), Vector(q)
        n = max(1, int((q - p).length / 0.36))
        for i in range(n):
            s, e = p.lerp(q, i / n), p.lerp(q, (i + 0.96) / n)
            if (e - s).length > 0.05 and m.rng.random() > missing:
                beam(m, s + Vector((0, 0, 0.03)), e + Vector((0, 0, 0.03)), 0.2, 0.035, m.jit(colour, 0.16))
    return ez


def stoop(m, x, y, top, width, colour=STONE, depth=0.95):
    """Steps down to the ground from a door in a wall at `y`, solid enough to stand on."""
    n = max(1, math.ceil(top / 0.17))
    m.box((x, y - depth / 2, top / 2 - 0.2), (width, depth, top + 0.4), m.jit(colour, 0.08))
    for i in range(1, n):
        h = top - i * top / n
        m.box((x + m.rng.uniform(-0.02, 0.02), y - depth - i * 0.29 + 0.145, h / 2 - 0.2), (width, 0.3, h + 0.4), m.jit(colour, 0.12))


@out_of(BARE)
def boarded(m, F, a, z, w, h, trim):
    """A window somebody else has nailed shut, in a hurry."""
    m.window(F, a, z, w, h, trim, lit=False, curtain=0)
    n = max(2, round(h / 0.36))
    for i in range(n):
        y = z - h / 2 + (i + 0.5) * h / n
        bar(m, F, a - w / 2 - m.rng.uniform(0.08, 0.22), y + m.rng.uniform(-0.09, 0.09), a + w / 2 + m.rng.uniform(0.08, 0.22),
            y + m.rng.uniform(-0.09, 0.09), m.rng.uniform(0.17, 0.23), 0.07, 0.095, m.jit(DRY, 0.2))


@out_of(SOIL)
def weed(m, p, length, sway):
    """A strip of dried lakeweed left hanging when the water went down."""
    p, w = Vector(p), m.rng.uniform(0.03, 0.06)
    side = Vector((math.cos(sway * 9), math.sin(sway * 9), 0)) * w
    shade = m.jit(WEED, 0.2)
    for i in range(3):
        q = p + Vector((sway * 0.07, m.rng.uniform(-0.03, 0.03), -length / 3))
        both(m, [p - side, p + side, q + side * 0.8, q - side * 0.8], shade)
        p, side = q, side * 0.8


@out_of(SOIL)
def mound(m, hw, hd, height, spread=1.7, colour=LAKEBED):
    """Mud banked against something that has stood still for a long time."""
    n, rings = 40, []
    m.mud_from = len(m.c)
    for i in range(n):
        t = 2 * math.pi * i / n
        c, s = math.cos(t), math.sin(t)
        r = 1 / max(abs(c) / max(hw - 0.12, 0.05), abs(s) / max(hd - 0.12, 0.05))
        bump = 0.5 + 0.5 * noise.noise(Vector((c * 1.6 + hw, s * 1.6, hd)))
        h, out = height * (0.35 + 0.9 * bump), spread * (0.75 + 0.6 * bump)
        rings.append([Vector((c * (r + e * out), s * (r + e * out), z)) for e, z in ((0, h), (0.3, h * 0.66), (0.65, h * 0.22), (1.0, -0.1))])
    for i in range(n):
        a, b = rings[i], rings[(i + 1) % n]
        for k in range(3):
            m.poly([a[k + 1], b[k + 1], b[k], a[k]], m.jit(colour, 0.06))


def ring(m, centre, u, v, R, r, colours, n=20, k=6):
    """A hoop lying in the plane of `u` and `v`: tyres, wheels, lifebuoys, coils of rope."""
    c, u, v = Vector(centre), Vector(u).normalized(), Vector(v).normalized()
    w = u.cross(v)

    def at(i, j):
        t, p = 2 * math.pi * i / n, 2 * math.pi * j / k
        return c + (u * math.cos(t) + v * math.sin(t)) * (R + r * math.cos(p)) + w * (r * math.sin(p))
    for i in range(n):
        shade = m.jit(colours[i * len(colours) // n], 0.05)
        for j in range(k):
            m.poly([at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], shade, smooth=True)


@out_of(ROCK)
def masonry(m, F, length, z0, z1, colour, holes=(), h=(0.17, 0.27), w=(0.35, 0.75), depth=0.07):
    """Rough coursed stone. `colour` may be a function of height."""
    z = z0
    while z < z1 - 0.03:
        t = min(z + m.rng.uniform(*h), z1)
        mid, spans = (z + t) / 2, [(-0.03, length + 0.03)]
        for a0, a1, b0, b1 in holes:
            if b0 < mid < b1:
                spans = [s for lo, hi in spans for s in ((lo, min(hi, a0)), (max(lo, a1), hi)) if s[1] - s[0] > 0.03]
        shade = colour(mid) if callable(colour) else colour
        for lo, hi in spans:
            a = lo
            while a < hi - 0.02:
                b = min(a + m.rng.uniform(*w), hi)
                if hi - b < 0.15:
                    b = hi
                d = m.rng.uniform(0.35, 1.0) * depth
                m.fbox(F, a, b - 0.014, z, t - 0.012, -0.1, d, m.jit(shade, 0.17), d1_top=d * m.rng.uniform(0.7, 1.0))
                a = b
        z = t


def plot(m, x0, x1, y0, y1, gate, path_end, width=1.3, base=-0.85):
    """A garden levelled into the hill: dry-stone edge, a gap for the gate, and flagstones to the steps."""
    for F, L in ((Frame((x0, y0, 0), (1, 0, 0)), x1 - x0), (Frame((x1, y0, 0), (0, 1, 0)), y1 - y0),
                 (Frame((x1, y1, 0), (-1, 0, 0)), x1 - x0), (Frame((x0, y1, 0), (0, -1, 0)), y1 - y0)):
        gap = [(gate - x0 - width / 2, gate - x0 + width / 2, -0.03, 1)] if F.n.y < -0.5 else []
        masonry(m, F, L, base, 0.0, STONE, gap)
        masonry(m, F, L, 0.0, 0.07, STONE, gap, h=(0.07, 0.08), w=(0.45, 0.9), depth=0.1)
    m.box((gate, y0 - 0.33, -0.31), (width, 0.62, 0.42), m.jit(STONE, 0.08), rot=(0, 0, 0.02))
    y = y0 + 0.22
    while y < path_end:
        split = m.rng.uniform(-0.15, 0.15)
        for a, b in ((-width * 0.46, split), (split, width * 0.46)):
            m.box((gate + (a + b) / 2, y, -0.01), (b - a - 0.05, m.rng.uniform(0.36, 0.44), 0.07), m.jit(STONE, 0.16),
                  rot=(m.rng.uniform(-0.015, 0.015), m.rng.uniform(-0.02, 0.02), m.rng.uniform(-0.06, 0.06)))
        y += 0.47


@out_of(SHINGLE)
def ruin_slope(m, e0, e1, r0, r1, colour, holes=(), missing=0.06, course=0.34):
    """A roof the water got into. Holes are (across, up, half width, half height) as fractions, and show the rafters."""
    e0, e1, r0, r1 = (Vector(p) for p in (e0, e1, r0, r1))
    n, L = (e1 - e0).cross(r0 - e0).normalized(), (e1 - e0).length
    rows = max(1, round((r0 - e0).length / course))

    def gone(s, t, grow=1.0):
        return any(((s - cs) / rs) ** 2 + ((t - ct) / rt) ** 2 < grow + 0.6 * noise.noise(Vector((s * L * 0.9, t * 5, cs * 7)))
                   for cs, ct, rs, rt in holes)

    def at(s, t):
        return e0.lerp(e1, s).lerp(r0.lerp(r1, s), t)
    count = max(2, round(L / 0.65))
    for i in range(count + 1):
        s = i / count
        end = m.rng.uniform(0.25, 0.6) if gone(s, 0.55) and m.rng.random() < 0.35 else 1.0
        beam(m, at(s, 0) - n * 0.2, at(s, end) - n * 0.2, 0.06, 0.13, m.jit(WET, 0.18))
    for i in range(rows):
        t0, t1 = i / rows, min(1, (i + 1.22) / rows)
        s = 0.0
        while s < 1:
            e = min(1, s + m.rng.uniform(0.7, 1.5) / L)
            if not gone((s + e) / 2, (t0 + t1) / 2, 0.8):
                q = [at(s, t0), at(e, t0), at(e, min(1, (i + 0.94) / rows)), at(s, min(1, (i + 0.94) / rows))]
                m.hexa([p - n * 0.045 for p in q] + [p - n * 0.014 for p in q], m.jit(WET, 0.2))
            s = e + 0.008 / L
        x = -m.rng.uniform(0, 0.4)
        while x < L:
            step = m.rng.uniform(0.36, 0.62)
            s0, s1 = max(0, x) / L, min(L, x + step - 0.012) / L
            x += step
            if s1 - s0 < 0.004 or m.rng.random() < missing or gone((s0 + s1) / 2, (t0 + t1) / 2):
                continue
            lift = 0.036 + m.rng.uniform(0, 0.02) + (0.05 if m.rng.random() < 0.04 else 0)
            slip = (e0 - r0).normalized() * m.rng.uniform(0, 0.05)
            low = [at(s0, t0) + slip, at(s1, t0) + slip, at(s1, t1), at(s0, t1)]
            m.hexa([p - n * 0.012 for p in low] + [low[0] + n * lift, low[1] + n * lift, low[2] + n * 0.008, low[3] + n * 0.008],
                   m.jit(colour, 0.2))
