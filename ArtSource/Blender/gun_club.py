"""The Pell Lake Rod and Gun Club: a roof to shoot from under, and everything one shoots at.

A plate that swings, or a can that flies, is a model of its own. Their stands are not.
"""
from places_kit import *  # noqa: F401,F403
from places_kit import lamp, thing, loot, tube  # noqa: F401

LANES, LANE = 5, 2.6
PAPER, INK, PINE_GREEN = rgb("D9CDAE"), rgb("2A2724"), rgb("2C4632")


def range_shelter():
    """Five places to shoot from. It looks to -Y, down the range; one walks in from behind."""
    m = Model("RangeShelter", 911)
    W, D, H = LANES * LANE + 0.6, 4.2, 2.75
    front, back = -D / 2, D / 2
    m.planks(-W / 2, W / 2, front, back, 0.16, DRY, along="x", width=0.19, thick=0.05)
    m.box((0, 0, 0.05), (W - 0.1, D - 0.1, 0.12), m.jit(WET))
    with m.made_of(BARE):
        for i in range(LANES + 1):
            x = -W / 2 + 0.12 + (W - 0.24) * i / LANES
            m.box((x, front + 0.1, H / 2 + 0.1), (0.16, 0.16, H), m.jit(DRY))
            m.box((x, back - 0.1, H / 2 - 0.12), (0.16, 0.16, H - 0.44), m.jit(DRY))
            beam(m, (x, front - 0.55, H + 0.24), (x, back + 0.45, H - 0.40), 0.10, 0.18, m.jit(DRY))
            for s in (-1, 1):
                if 0 < i + s <= LANES or i + s == 0:
                    beam(m, (x, front + 0.1, H - 0.45), (x + s * 0.42, front + 0.1, H + 0.02), 0.07, 0.09, m.jit(DRY))
        beam(m, (-W / 2, front + 0.1, H + 0.08), (W / 2, front + 0.1, H + 0.08), 0.12, 0.2, m.jit(DRY))
        beam(m, (-W / 2, back - 0.1, H - 0.42), (W / 2, back - 0.1, H - 0.42), 0.12, 0.2, m.jit(DRY))
    n = 17
    for i in range(n):  # tin, one sheet newer than the others
        a, b = -W / 2 - 0.5 + (W + 1.0) * i / n, -W / 2 - 0.5 + (W + 1.0) * (i + 1) / n + 0.05
        m.whole = (0, 1, 0)
        with m.made_of(TIN):
            both(m, [(a, front - 0.65, H + 0.37), (b, front - 0.65, H + 0.37), (b, back + 0.55, H - 0.29), (a, back + 0.55, H - 0.29)],
                 m.jit(ENAMEL if i == 11 else RUST if m.rng.random() < 0.3 else STEEL, 0.1))
        m.whole = None
    for i in range(LANES):  # a bench to every place, with sandbags to rest a rifle on
        x = -W / 2 + 0.3 + LANE * (i + 0.5)
        with m.made_of(WOOD):
            m.box((x, front + 0.42, 1.0), (1.7, 0.62, 0.06), m.jit(PINE, 0.1))
            for s in (-1, 1):
                m.box((x + s * 0.74, front + 0.42, 0.58), (0.09, 0.5, 0.82), m.jit(DRY))
            m.box((x, front + 0.42, 0.42), (1.5, 0.07, 0.12), m.jit(DRY))
            m.fbox(Frame((x - 0.17, front - 0.02, H - 0.30), (1, 0, 0)), 0, 0.34, 0, 0.30, 0.0, 0.03, m.jit(MUSTARD))
        m.text(Frame((x - 0.17, front - 0.02, H - 0.30), (1, 0, 0)), str(i + 1), 0.17, 0.15, 0.22, 0.034, INK)
        m.text(Frame((x + 0.17, front + 0.02, H - 0.30), (-1, 0, 0)), str(i + 1), 0.17, 0.15, 0.22, 0.012, INK)
        if i != 2:
            with m.made_of(CLOTH):
                for k, (dx, dz) in enumerate(((-0.13, 0), (0.14, 0), (0.0, 0.11))):
                    m.box((x + dx + 0.30, front + 0.36, 1.09 + dz), (0.27, 0.20, 0.12), m.jit(PAPER, 0.12), rot=(0, 0, m.rng.uniform(-0.2, 0.2)), taper=0.8)
    # The rules, and whose place this is.
    F = Frame((2.4, back - 0.18, 1.05), (-1, 0, 0))
    m.fbox(F, 0, 1.5, 0, 1.0, -0.03, 0, m.jit(BONE))
    G = Frame((0.9, back - 0.15 - 0.06, 1.05), (1, 0, 0))
    m.fbox(G, 0, 1.5, 0, 1.0, 0.0, 0.03, m.jit(BONE))
    for k, words in enumerate(("RULES OF THE RANGE", "ONE. IT IS ALWAYS LOADED.", "TWO. LOOK BEHIND WHAT YOU SHOOT AT.", "THREE. NOBODY SHOOTS AFTER DARK.")):
        for side, d in ((F, 0.004), (G, 0.034)):  # one reads it on the way in, and again when one turns round
            m.text(side, words, 0.75, 0.84 - k * 0.22, 0.115 if k == 0 else 0.072, d, OXIDE if k == 0 else INK)
    for i in (1, 3):
        bulb(m, -W / 2 + 0.3 + LANE * (i + 0.5), 0.1, H - 0.02, 0.5, strength=4.5, reach=7.5, bad=i == 3)
    thing(m, "Crate", -W / 2 + 0.75, back - 0.6, 0.2, 12)
    thing(m, "Drum", W / 2 - 0.65, back - 0.55, 0.2, 0)
    loot(m, "Cartridges", -W / 2 + 0.3 + LANE * 0.5 - 0.4, front + 0.42, 1.04, 20)
    loot(m, "Shells", -W / 2 + 0.3 + LANE * 3.5 - 0.4, front + 0.42, 1.04, -15)
    return m.finish(sag=0.03), 15.0, 1.9


def range_sign():
    """By the lane: whoever comes by car has to find it."""
    m = Model("RangeSign", 912)
    with m.made_of(BARE):
        for x in (-1.35, 1.35):
            m.box((x, 0, 1.15), (0.13, 0.13, 2.5), m.jit(DRY))
    F = Frame((-1.6, -0.07, 0.95), (1, 0, 0))
    with m.made_of(WOOD):
        for i in range(5):
            m.fbox(F, 0, 3.2, i * 0.25, i * 0.25 + 0.245, -0.02, 0.03, m.jit(CREAM, 0.06))
    m.text(F, "PELL LAKE", 1.6, 0.98, 0.26, 0.035, PINE_GREEN, wobble=0.012)
    m.text(F, "ROD AND GUN CLUB", 1.6, 0.62, 0.27, 0.035, PINE_GREEN, wobble=0.012)
    m.text(F, "MEMBERS ONLY. DOGS ON A LEAD.", 1.6, 0.24, 0.115, 0.035, OXIDE)
    return m.finish(sag=0.02), 4.5, 1.2


def range_target():
    """A round of paper on boards, shot at for years."""
    m = Model("RangeTarget", 913)
    with m.made_of(BARE):
        for s in (-1, 1):
            m.box((s * 0.42, 0.0, 0.78), (0.07, 0.07, 1.7), m.jit(DRY))
            beam(m, (s * 0.42, 0.04, 0.9), (s * 0.42, 0.72, -0.05), 0.06, 0.06, m.jit(DRY))
        F = Frame((-0.45, 0.02, 0.72), (1, 0, 0))
        for i in range(5):
            m.fbox(F, 0.0, 0.9, i * 0.19, i * 0.19 + 0.185, 0.0, 0.03, m.jit(PINE, 0.12))
    P = Frame((-0.36, -0.015, 0.80), (1, 0, 0))
    m.fbox(P, 0.0, 0.72, 0.0, 0.78, 0.0, 0.004, m.jit(PAPER, 0.04), mat=PAINTED)
    for r, colour in ((0.31, INK), (0.255, PAPER), (0.20, INK), (0.145, PAPER), (0.09, RED)):
        disc(m, P, 0.36, 0.39, r, 0.0055 + (0.31 - r) * 0.012, colour, sides=26)
    for k in range(17):
        a, r = m.rng.uniform(0, 6.28), abs(m.rng.gauss(0, 0.17))
        disc(m, P, 0.36 + math.cos(a) * min(r, 0.33), 0.39 + math.sin(a) * min(r, 0.36), 0.0055, 0.0095, BLACK, sides=6)
    return m.finish(sag=0.0, ground=False), 2.4, 0.8


def range_frame():
    """What a steel plate hangs from."""
    m = Model("RangeFrame", 914)
    with m.made_of(RUSTED):
        for s in (-1, 1):
            m.tube([(s * 0.42, 0.34, 0.0), (s * 0.36, 0.0, 1.5)], 0.024, m.jit(RUST))
            m.tube([(s * 0.42, -0.34, 0.0), (s * 0.36, 0.0, 1.5)], 0.024, m.jit(RUST))
        m.tube([(-0.44, 0, 1.5), (0.44, 0, 1.5)], 0.026, m.jit(RUST))
    return m.finish(sag=0.0, ground=False), 2.4, 0.8


def steel_plate():
    """Hangs from its middle, 30 cm below the pipe. The origin is the pipe."""
    m = Model("SteelPlate", 915)
    for s in (-1, 1):
        m.tube([(s * 0.13, 0, 0.0), (s * 0.13, -0.012, -0.34)], 0.007, m.jit(STEEL), sides=5)
    F = Frame((-0.3, 0.012, -0.9), (1, 0, 0))
    with m.made_of(ENAMELLED):
        for d in (0.0, 0.024):
            disc(m, F, 0.3, 0.42, 0.245, d + 0.001 if d else -0.001, ENAMEL if d else STEEL, sides=24)
        m.tube([(0, 0.012, -0.48), (0, -0.012, -0.48)], 0.245, m.jit(STEEL), sides=24)
    dice = m.rng
    for _ in range(22):  # where the paint has gone
        a, r = dice.uniform(0, 6.28), 0.22 * math.sqrt(dice.random())
        disc(m, F, 0.3 + math.cos(a) * r, 0.42 + math.sin(a) * r, dice.uniform(0.008, 0.02), 0.0262, STEEL, sides=7)
    return m.finish(sag=0.0, ground=False), 1.4, 0.0


def range_rail():
    """A trunk on two others, for tins."""
    m = Model("RangeRail", 916)
    with m.made_of(BARE):
        for x in (-1.5, 1.5):
            m.tube([(x, -0.05, -0.1), (x, 0, 0.86)], 0.10, m.jit(WET), sides=9)
        m.box((0, 0, 0.93), (3.7, 0.24, 0.12), m.jit(DRY))
    return m.finish(sag=0.02, ground=False), 4.2, 0.6


def tin(name, seed, colour, band, words):
    def make():
        m = Model(name, seed)
        with m.made_of(ENAMELLED):
            m.tube([(0, 0, 0.0), (0, 0, 0.115)], 0.036, m.jit(STEEL), sides=14)
            m.tube([(0, 0, 0.008), (0, 0, 0.107)], 0.0372, m.jit(colour), sides=14, caps=False)
            m.tube([(0, 0, 0.040), (0, 0, 0.074)], 0.0378, m.jit(band), sides=14, caps=False)
        return m.finish(sag=0.0, ground=False), 0.35, 0.05
    return make


MODELS = {
    "RangeShelter": range_shelter, "RangeSign": range_sign, "RangeTarget": range_target, "RangeFrame": range_frame, "SteelPlate": steel_plate, "RangeRail": range_rail,
    "TinRed": tin("TinRed", 921, RED, BONE, ""), "TinBlue": tin("TinBlue", 922, TEAL, MUSTARD, ""), "TinGreen": tin("TinGreen", 923, SAGE, CREAM, "")}
