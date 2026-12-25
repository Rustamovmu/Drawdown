"""The watchman's round: a post with a lamp, an iron box, and the key that hangs in it on a chain.

The key turns and the lamp goes out, so the key and its glass are models of their own. The lamp itself is a scanned one (town_props.py).
"""
from places_kit import *  # noqa: F401,F403
from places_kit import tube  # noqa: F401

INK, IRON, BRASS, CASE = rgb("2A2724"), rgb("4A4B4A"), rgb("A8843C"), rgb("37514A")
HIGH, THICK = 2.46, 0.15          # the post
BOX, LAMP = 1.16, 2.02            # how high the box begins, and the lamp
WIDE, TALL, DEEP = 0.25, 0.33, 0.12


def key_post():
    """Its front is at -Y; it stands with its back to a wall or on its own."""
    m = Model("KeyPost", 1101)
    front = -THICK / 2
    with m.made_of(BARE):
        m.box((0, 0, HIGH / 2 - 0.1), (THICK, THICK, HIGH + 0.2), m.jit(WET))
        m.box((0, 0, 0.11), (THICK + 0.05, THICK + 0.05, 0.22), m.jit(DRY))
        F = Frame((-0.18, front, BOX - 0.10), (1, 0, 0))
        for i in range(3):  # three boards behind the box, and one above it for the number
            m.fbox(F, 0.0, 0.36, i * 0.18, i * 0.18 + 0.172, 0.0, 0.022, m.jit(DRY, 0.12))
        m.fbox(F, 0.05, 0.31, 0.58, 0.78, 0.0, 0.018, m.jit(DRY))
        m.fbox(F, 0.0, 0.36, 0.86, 0.94, 0.0, 0.022, m.jit(WET))
    with m.made_of(TIN):  # a little roof, so that the rain does not get into the box
        both(m, [(-0.22, front - 0.24, HIGH - 0.07), (0.22, front - 0.24, HIGH - 0.07), (0.22, THICK / 2 + 0.05, HIGH + 0.04), (-0.22, THICK / 2 + 0.05, HIGH + 0.04)], m.jit(RUST))
    with m.made_of(BARE):  # it lies on two arms
        for x in (-THICK / 2 - 0.02, THICK / 2 + 0.02):
            beam(m, (x, THICK / 2, HIGH + 0.0), (x, front - 0.20, HIGH - 0.11), 0.035, 0.05, m.jit(WET))
    with m.made_of(ENAMELLED):
        a, d, z = -WIDE / 2, front - 0.022, BOX
        G = Frame((a, d, z), (1, 0, 0))
        wall = 0.012
        m.fbox(G, 0, WIDE, 0, TALL, 0.0, wall, m.jit(CASE, 0.05))
        for x in (0, WIDE - wall):
            m.fbox(G, x, x + wall, 0, TALL, wall, DEEP, m.jit(CASE, 0.05))
        for up in (0, TALL - wall):
            m.fbox(G, 0, WIDE, up, up + wall, wall, DEEP, m.jit(CASE, 0.05))
        # Its door stands open: the last watchman has not come back to shut it.
        D = Frame((a, d - DEEP, z), (-0.42, -0.907, 0))
        m.fbox(D, 0, WIDE - 0.004, 0.004, TALL - 0.004, 0.0, 0.010, m.jit(CASE, 0.05))
    with m.made_of(RUSTED):
        for up in (0.07, 0.26):
            m.tube([(a, d - DEEP, z + up - 0.02), (a, d - DEEP, z + up + 0.02)], 0.008, m.jit(IRON), sides=6)
        # A hook for the key, and the lock it is turned in.
        m.tube([(-0.055, d - wall, z + 0.262), (-0.055, d - 0.045, z + 0.262), (-0.055, d - 0.052, z + 0.276)], 0.0042, m.jit(IRON), sides=5)
        m.tube([(0.055, d - wall, z + 0.135), (0.055, d - 0.034, z + 0.135)], 0.030, m.jit(BRASS), sides=14)
        m.fbox(Frame((0.055 - 0.0045, d - 0.0342, z + 0.121), (1, 0, 0)), 0, 0.009, 0, 0.026, 0, 0.0006, BLACK)
        for x in (-0.09, 0.09):
            m.tube([(x, front - 0.01, BOX - 0.055), (x, front - 0.028, BOX - 0.055)], 0.009, m.jit(IRON), sides=6)
    with m.made_of(ENAMELLED):  # the wire for the lamp comes up out of the ground
        m.tube([(0.052, front - 0.012, -0.05), (0.052, front - 0.012, BOX - 0.10)], 0.012, m.jit(STEEL), sides=7)
        m.tube([(0.105, front - 0.034, BOX + TALL), (0.105, front - 0.034, LAMP - 0.10), (0.03, front - 0.03, LAMP + 0.02)], 0.009, m.jit(STEEL), sides=7)
    return m.finish(sag=0.01), 4.2, 1.3


def watch_key():
    """An old key with a brass tag. The origin is where the hook holds it; it hangs down. Turned in the lock it lies along -Y."""
    m = Model("WatchKey", 1102)
    with m.made_of(RUSTED):
        ring = [(0.017 * math.sin(t / 12 * 2 * math.pi), 0, -0.017 + 0.017 * math.cos(t / 12 * 2 * math.pi)) for t in range(13)]
        m.tube(ring, 0.0034, m.jit(IRON), sides=6, caps=False)
        m.tube([(0, 0, -0.033), (0, 0, -0.112)], 0.0044, m.jit(IRON), sides=7)
        m.tube([(0, 0, -0.035), (0, 0, -0.043)], 0.0072, m.jit(IRON), sides=8)
        for up in (-0.094, -0.107):
            m.box((0.010, 0, up), (0.017, 0.0035, 0.0075), m.jit(IRON))
        # Its chain, link by link, down over the edge of the box.
        at = [(0.004, -0.004, -0.036), (-0.012, -0.014, -0.10), (-0.018, -0.028, -0.17), (-0.012, -0.050, -0.235), (0.004, -0.066, -0.262), (0.016, -0.062, -0.20), (0.022, -0.050, -0.14)]
        for i in range(len(at) - 1):
            p, q = Vector(at[i]), Vector(at[i + 1])
            n = max(2, int((q - p).length / 0.0125))
            for k in range(n):
                c, along = p.lerp(q, (k + 0.5) / n), (q - p).normalized() * 0.0085
                side = Vector((0.0032, 0, 0)) if k % 2 else Vector((0, 0.0032, 0))
                m.tube([c - along, c - along * 0.4 + side, c + along * 0.4 + side, c + along, c + along * 0.4 - side, c - along * 0.4 - side, c - along], 0.0011, m.jit(STEEL), sides=4, caps=False)
    with m.made_of(ENAMELLED):
        m.tube([(0.010, -0.007, -0.052), (0.010, -0.0095, -0.052)], 0.013, m.jit(BRASS), sides=12)
    return m.finish(sag=0.0, ground=False), 0.5, -0.12


def watch_glass():
    """The glass of the lamp: ribbed, and as deep as a hand. It shines, or it does not. Its back is the origin."""
    m = Model("WatchGlass", 1103)
    sides, rows = 20, 5
    def rim(r):
        k = math.cos(r / rows * math.pi / 2)
        out = -0.052 * math.sin(r / rows * math.pi / 2)
        points = []
        for i in range(sides):
            t = i / sides * 2 * math.pi
            up = 0.066 if math.sin(t) >= 0 else -0.066
            points.append(Vector((0.082 * k * math.cos(t), out, up * (0.35 + 0.65 * k) + 0.082 * k * math.sin(t))))
        return points
    rings = [rim(r) for r in range(rows)]
    for r in range(rows - 1):
        for i in range(sides):
            j = (i + 1) % sides
            m.poly([rings[r][i], rings[r][j], rings[r + 1][j], rings[r + 1][i]], rgb("FFB45C"), mat=GLOW, smooth=True)
    m.poly(rings[-1], rgb("FFB45C"), mat=GLOW, smooth=True)
    return m.finish(sag=0.0, ground=False), 0.7, 0.0


def key_plate(n):
    """A little enamel plate with the number of the key on it. The origin is the middle of its back."""
    def make():
        m = Model("KeyPlate%d" % n, 1110 + n)
        F = Frame((-0.065, 0, -0.075), (1, 0, 0))
        with m.made_of(ENAMELLED):
            m.fbox(F, 0, 0.13, 0, 0.15, 0, 0.005, m.jit(INK, 0.03))
            m.fbox(F, 0.007, 0.123, 0.007, 0.143, 0.005, 0.006, m.jit(ENAMEL, 0.03))
        m.text(F, str(n), 0.065, 0.075, 0.115, 0.0063, INK)
        return m.finish(sag=0.0, ground=False), 0.5, 0.0
    return make


MODELS = {"KeyPost": key_post, "WatchKey": watch_key, "WatchGlass": watch_glass, **{"KeyPlate%d" % n: key_plate(n) for n in range(1, 7)}}
