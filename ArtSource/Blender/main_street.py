"""Main Street, 1987: brick fronts from before the first war, half of them closed, and the lights that are still on.

The middle of each building is the middle of its plot (Land.cs). The street is at -Y.
"""
from places_kit import *  # noqa: F401,F403

F0 = 0.04   # the floors are level with the pavement
TOUGH = (RED, MUSTARD, SAGE, ENAMEL, BLUE, OXIDE, CREAM, STEEL)


def stacked(m, F, words, a, z, size, d, colour, gap=1.02, dead=()):
    """A name from top to bottom, letter by letter."""
    for i, c in enumerate(words):
        if i in dead:
            m.text(F, c, a, z - i * size * gap, size, d, CEMENT, thick=0.02)
        else:
            glow_text(m, F, c, a, z - i * size * gap, size, d, colour)


def till(m, x, y, z, turn=0.0):
    thing(m, "CashRegister", x, y, z, turn)


def hardware():
    m = Model("Hardware", 401)
    W, D, H = 12.9, 15.7, 3.4
    h = House(m, W, D, F0, H)
    shop_front(h, [(2.9, 4.4), (10.0, 4.4)], 6.45, "HOLLIS HARDWARE", rgb("2F4A3C"), CREAM, rgb("2F4A3C"), 0.44, "DoorGreen", ajar=False)
    way_in(h, "back", 3.2, "DoorSteel", CEMENT)
    sash(h, "back", 8.6, 0.95, 1.1, 1.5, CEMENT, up=True)
    h.walls("redbrick", BRICKRED, PLASTER, corners=False, stone=False, lined=STUCCO, trim=rgb("2F4A3C"))
    h.room(wood=WALNUT, ceiling=CREAM)
    f, I = h.out["front"], h.inn
    upper(m, W, D, F0 + H, 3.3, BRICKRED, front=(1.7, 4.0, 6.45, 8.9, 11.2), back=(2.6, 6.4, 10.2), lit={("f", 1)}, arch=True, blind={("f", 3), ("f", 4)})
    cornice(m, Frame(f.pt(0, H, 0), f.u), W, 3.42, rgb("2F4A3C"))
    for a in (0.24, W - 0.24):
        pilaster(m, f, a, 0, 2.8, BRICKRED)
    drain(m, f, W - 0.12, 0.0, 7.4)
    with at(m, 0, 0, F0):
        for x in (-4.4, -1.6, 1.4):
            for y0, y1 in ((-4.6, -1.0), (0.4, 4.0)):
                with at(m, x, (y0 + y1) / 2, 0, math.pi / 2):
                    gondola(m, y0 - (y0 + y1) / 2, y1 - (y0 + y1) / 2, 0, TOUGH, (0.18, 0.62, 1.06, 1.46), 0.36, WALNUT)
        shelves(m, Frame((W / 2 - T, 7.2, 0), (0, -1, 0)), 0.2, 9.0, (0.3, 0.85, 1.4, 1.95, 2.45), 0.42, WALNUT, TOUGH)
        shelves(m, Frame((-W / 2 + T, -6.4, 0), (0, 1, 0)), 0.2, 9.4, (0.3, 0.85, 1.4, 1.95, 2.45), 0.38, WALNUT, TOUGH)
        with at(m, 3.9, -5.2, 0):
            counter(m, -1.3, 1.3, -0.35, 0.35, 0.98, WALNUT, PINE)
            till(m, 0.75, 0.0, 1.0, 180)
        # Saws and spades on the back wall.
        G = Frame((-1.45, D / 2 - T, 0), (1, 0, 0))
        m.fbox(G, 0, 3.95, 0.95, 2.6, 0, 0.03, m.jit(PINE))
        for i, name in enumerate(("Spade", "Sledge", "Handsaw", "Crowbar", "Spade", "Hose", "Handsaw", "Sledge", "Spade")):
            hang(m, name, -1.2 + i * 0.44, D / 2 - T - 0.05, 1.75 if name != "Handsaw" else 1.95)
        x0, x1, y0, y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
        for i, (x, y) in enumerate(((-3.35, 7.2), (-3.35, 7.2), (-3.35, 7.2), (-2.8, 7.22), (-2.8, 7.22))):
            fit(m, "Cement", x, y, (i if i < 3 else i - 3) * 0.18, (3, -4, 2, -2, 5)[i])
        for name, x, y, t in (("SeedBags", -5.7, 4.35, 90), ("Barrel", 0.75, 7.1, 0), ("Trolley", 5.5, 3.55, 90), ("Chalkboard", -1.05, -6.9, 12), ("Rack", -5.9, 7.1, 90), ("WoodStool", 4.5, -6.75, 0)):
            fit(m, name, x, y, 0, t)
        filled(m, -5.9, 7.1, 90, (0.43, 0.92, 1.41), 0.8, (("Jerrycan", 0.36), ("Toolbox", 0.42), ("SprayCans", 0.18), ("Lantern", 0.24)), 0.0, 0.08)
        for i in range(4):  # what shows in the windows
            fit(m, "Crate", (-5.3, -3.9, -2.5, 5.45)[i], y0 + 0.32, 0, 180)
        for name, x, t in (("Toolbox", -5.55, 185), ("Lantern", -5.1, 0), ("WateringCan", -4.15, 70), ("SprayCans", -3.75, 180), ("SprayCans", -3.55, 175), ("OilLamp", -2.75, 0), ("Kettle", -2.35, 60), ("Jerrycan", 5.25, 190), ("Lantern", 5.7, 20)):
            small(m, name, x, y0 + 0.34, 0.47, t)
        for name, x, y, z, t in (("Vice", 2.85, -5.2, 1.0, 200), ("SprayCans", 3.05, -5.38, 1.0, 175), ("Notepads", 3.75, -5.15, 1.0, 95), ("Broom", 1.75, 7.35, 0, 80), ("Broom", 0.4, 7.4, 0, 60), ("Basket", 1.95, -5.2, 0, 85), ("Basket", 1.95, -5.2, 0.16, 80), ("Toolbox", 5.5, 3.4, 0.95, 80), ("WateringCan", 0.75, 7.1, 0.9, 30)):
            small(m, name, x, y, z, t, 0.6 if name == "Notepads" else 1)
        hang(m, "WallClock", 5.0, y1 - 0.05, 2.5, 0, 1.3)
        printed(m, facing(x0, 4.4, 90), 0, 1.75, "fair", 0.65, 2)
        printed(m, facing(x0, 5.7, 90), 0, 1.7, "pikes", 0.6, -1)
        above(m, "CeilingFan", 3.9, -3.4, H - 0.02)
        for x, y in ((-3.0, -2.8), (0, 2.2), (-3.0, 2.2), (0, -2.8), (3.6, 0.4)):
            tube(m, x, y, H, (0, 1, 0), on=(x, y) in ((-3.0, -2.8), (3.6, 0.4)), bad=(x, y) == (3.6, 0.4))
        for name, x, y, t in (("Ladder", 3.2, 3.4, 14), ("ToolChest", 4.6, 6.4, 8), ("HandTruck", 2.2, 6.9, -160), ("Crate", -0.4, 6.7, 4), ("Carton", -5.2, 5.6, 22), ("Carton", -4.7, 6.2, -9), ("Drum", 5.4, 5.2, 40)):
            thing(m, name, x, y, 0, t)
        thing(m, "Carton", -5.15, 5.65, 0.34, 50)
        loot(m, "Hatchet", 3.35, -5.2, 1.02, 70)
        loot(m, "Shells", -0.35, 6.7, 0.47, 20)
    awning(m, f, 0.5, W - 0.5, 2.86, rgb("2F4A3C"))
    papered(m, [(-W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T, F0, F0 + H, Walls(STUCCO, rgb("C0B38E"), below=WOOD, under=rgb("4E6656"), rail=1.05, strip=rgb("2F4A3C"), crown=rgb("2F4A3C")))])
    return m.finish(sag=0, dirt_most=0.5), 24.0, 3.6


def records():
    """Two shops under one roof: the barber who closes at four, and the only place that sells tapes."""
    m = Model("Records", 409)
    W, D, H = 13.9, 12.8, 3.4
    h = House(m, W, D, F0, H)
    f = h.out["front"]
    shop_front(h, [(1.55, 2.2), (5.35, 2.4), (9.0, 2.7), (12.45, 2.1)], 3.45, "", rgb("33415A"), CREAM, BONE, kind="DoorWhite", locked=False)
    way_in(h, "front", 10.95, "DoorGlass", BONE, w=1.0)
    way_in(h, "back", 2.6, "DoorSteel", CEMENT, locked=True)
    sash(h, "back", 10.4, 0.95, 1.1, 1.5, BONE, up=False)
    h.walls("redbrick", BUFF, PLASTER, corners=False, stone=False, lined=STUCCO)
    h.room(ceiling=CREAM)
    neon(m, f, "RECORDS & TAPES", 3.6, 3.16, 0.42, 0.13, WARM)
    m.text(f, "JOE'S BARBER SHOP", 10.4, 3.16, 0.36, 0.1, CREAM)
    upper(m, W, D, F0 + H, 3.2, BUFF, front=(1.6, 4.2, 6.95, 9.7, 12.3), back=(3, 7, 11), lit={("f", 4)}, blind={("f", 0), ("f", 2)})
    cornice(m, Frame(f.pt(0, H, 0), f.u), W, 3.3, rgb("33415A"), 0.28)
    for a in (0.22, 7.1, W - 0.22):
        pilaster(m, f, a, 0, 2.8, BUFF, 0.36)
    # A barber's pole, still turning in somebody's memory.
    for i in range(8):
        m.tube([f.pt(12.0 - 0.32, 1.75 + i * 0.1, 0.2), f.pt(12.0 - 0.32, 1.85 + i * 0.1, 0.2)], 0.07, m.jit((RED, ENAMEL, BLUE, ENAMEL)[i % 4], 0.04), 10)
    x0, x1, y0, y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
    inner(m, (0.15, y0), (0.15, y1), F0, H, PLASTER, [(D - 3.4, 0.98, 2.1, "DoorWood")])
    with at(m, 0, 0, F0):
        laid(m, CARPET, x0, 0.09, y0, y1, 0.012, rgb("C08A98"))
        floor(m, 0.21, x1, y0, y1, 0.006, ENAMEL, None, kind=TILES, tile=1.4)
        # Bins of records to flick through.
        sleeves = (RED, MUSTARD, BLUE, SAGE, ENAMEL, BLACK, OXIDE, TEAL, PLUM)
        for y in (-2.9, -0.6, 1.7):
            for x in (-5.2, -3.7, -2.2):
                m.box((x, y, 0.42), (1.4, 1.1, 0.8), m.jit(PINE, 0.06))
                for r in (-0.27, 0.27):
                    for i in range(16):
                        s = m.rng.uniform(-0.25, 0.1)
                        with m.made_of(PLAIN):
                            m.box((x - 0.63 + i * 0.084, y + r, 0.95 + s * 0.05), (0.012, 0.31, 0.31), m.jit(m.rng.choice(sleeves), 0.2), rot=(0, s, 0))
        L = left_wall(x0, y0)
        for i, (words, paper, ink) in enumerate(((("THE", "SIRENS"), rgb("1F2A3A"), rgb("D86A4A")), (("NIGHT", "SWIM"), rgb("2A5A66"), CREAM))):
            poster(m, L, y1 - y0 - 1.4 - i * 5.2, 1.95, words, paper, ink, 0.8, 1.15)
        for i, (which, tilt) in enumerate((("glass harbor", 0), ("ferry", 1), ("radio", -1), ("glass harbor", 2), ("fair", -2))):
            printed(m, facing(x0, (3.1, 1.4, -2.1, -3.7, -5.3)[i], 90), 0, 1.95, which, 0.8, tilt)
        for i, which in enumerate(("deep six", "ferry", "glass harbor")):
            printed(m, facing(0.09, -4.9 + i * 1.5, -90), 0, 1.95, which, 0.78, i - 1)
        for y in (-4.4, -2.2):
            fit(m, "LowCabinet", -0.17, y, 0, -90, 1.4)
        for name, y in (("Boombox", -4.8), ("Boombox", -4.0), ("Boombox", -2.6), ("SmallTelevision", -1.75)):
            small(m, name, -0.2, y, 0.58, -90)
        for name, x, y, t in (("Plant2", -6.3, -5.75, 0), ("BlackChair", -0.6, 0.6, -80), ("Ottoman", -1.55, 0.5, -80), ("Stool", -3.3, 5.35, 0), ("Rack", -0.4, 5.55, -90), ("PlasticCrate", -4.9, 5.8, 3), ("PlasticCrate", -4.9, 5.8, -4)):
            fit(m, name, x, y, 0.26 if t == -4 else 0, t)
        filled(m, -0.4, 5.55, -90, (0.43, 0.92, 1.41), 0.8, (("TapePlayer", 0.16), ("TapePlayer", 0.16), ("Binders", 0.6), ("Books", 0.44)), 0.0)
        for name, x, y, z, t in (("TapePlayer", -2.35, 4.5, 1.05, 170), ("TapePlayer", -2.15, 4.45, 1.05, 185), ("Notepads", -4.0, 4.5, 1.05, 85), ("Bust", -5.15, 4.55, 1.05, 180), ("Ukulele", -6.4, -4.2, 0.0, 90), ("Ukulele", -6.4, -4.6, 0.0, 80), ("PlasticCrate", -4.9, 5.8, 0.55, 2)):
            small(m, name, x, y, z, t, 0.6 if name == "Notepads" else 1)
        hang(m, "WallClock", -1.6, y1 - 0.05, 2.3)
        hang(m, "OldTown", -0.95, y1 - 0.05, 1.7, 0, 1.2)
        hang(m, "Telephone", -2.3, y1 - 0.05, 1.5)
        floor_lamp(m, -6.35, 3.95, True, 2.5, 5.0, rgb("D88A5A"))
        for row in range(3):  # tapes on the wall behind the counter
            K = Frame((x0, y1, 0), (1, 0, 0))
            for i in range(26):
                with m.made_of(PLAIN):
                    m.fbox(K, 0.12 + i * 0.1, 0.212 + i * 0.1, 1.3 + row * 0.2, 1.46 + row * 0.2, 0.0, 0.03, m.jit(m.rng.choice(sleeves), 0.2))
        with at(m, -3.6, 4.5, 0):
            counter(m, -1.7, 1.7, -0.32, 0.32, 1.0, PINE, WALNUT)
            till(m, -1.1, 0, 1.02, 180)
            with m.made_of(WOOD):  # a turntable
                m.box((0.7, 0, 1.09), (0.46, 0.36, 0.12), m.jit(WALNUT))
            m.tube([(0.65, 0, 1.15), (0.65, 0, 1.16)], 0.15, BLACK, 16)
        thing(m, "Armchair", -5.9, 4.9, 0, 140)
        bulb(m, -3.7, -2.0, H, 0.7, strength=5, reach=8, colour=MUSTARD)
        bulb(m, -3.6, 4.2, H, 0.9, strength=4, reach=6, colour=MUSTARD, bad=True)
        # Three chairs, three mirrors.
        R = right_wall(x1, y1)
        for y in (-3.4, -1.2, 1.0):
            thing(m, "BarberChair", x1 - 1.6, y, 0, -90)
            a = y1 - y
            m.fbox(R, a - 0.75, a + 0.75, 0.86, 0.92, 0, 0.42, m.jit(ENAMEL))
            m.fbox(R, a - 0.6, a + 0.6, 1.1, 2.2, 0, 0.03, m.jit(STEEL))
            mirror(m, R, a - 0.55, a + 0.55, 1.15, 2.15, (y + 0.55 + 3.95) / 5.5, 0.505, (y - 0.55 + 3.95) / 5.5, 0.995)
            goods(m, R, a - 0.6, a + 0.6, 0.92, 0.2, (TEAL, ENAMEL, MUSTARD, STEEL), (0.1, 0.22))
        for y in (-4.2, -3.4, -2.6):
            thing(m, "Chair", 0.75, y, 0, 90)
        poster(m, Frame((0.21, y0, 0), (0, 1, 0)), 5.4, 1.95, ("CUT 5", "SHAVE 3"), CREAM, RED)
        for y in (-3.4, -1.2, 1.0):
            small(m, "SprayCans", x1 - 0.2, y + 0.55, 0.93, -90)
            small(m, ("Cleaner", "Bowl", "Vase2")[int(y + 3.4) // 2], x1 - 0.24, y - 0.62, 0.93, -90)
            fit(m, "WorkStool", x1 - 1.55, y + 0.95)
        for name, x, y, t in (("WhiteCabinet", 0.5, 1.2, 90), ("Plant1", 6.35, -5.7, 0), ("Trolley", 5.9, 3.6, 90), ("WhiteCabinet", 2.4, y1 - 0.3, 0), ("TrashCan", 6.35, 5.75, 0), ("Plant2", 0.7, 5.7, 0)):
            fit(m, name, x, y, 0, t)
        for name, x, y, z, t in (("Boombox", 0.5, 1.2, 0.98, 90), ("Basket", 2.3, y1 - 0.3, 0.98, 3), ("Cleaner", 2.75, y1 - 0.3, 0.98, 0), ("Binders", 0.7, -5.4, 0.71, 90), ("Broom", 1.3, 5.9, 0, 70), ("Bowl", 5.9, 3.5, 0.95, 0), ("SprayCans", 5.9, 3.9, 0.95, -90)):
            small(m, name, x, y, z, t, 0.8 if name == "Binders" else 1)
        hang(m, "WallClock", x1 - 0.05, 2.3, 2.3, -90, 1.3)
        hang(m, "Landscape", 0.26, -3.4, 1.85, 90, 1.3)
        hang(m, "Telephone", 0.26, 2.1, 1.5, 90)
        printed(m, facing(0.21, -5.4, 90), 0, 1.85, "pikes", 0.6)
        above(m, "CeilingFan", 3.4, 0.2, H - 0.02)
        thing(m, "Nightstand", 0.7, -5.4, 0, 90)
        tube(m, 3.6, -2.2, H, (0, 1, 0), on=True, bad=False, strength=4)
        tube(m, 3.6, 2.6, H, (0, 1, 0), on=False)
        loot(m, "Bandage", x1 - 0.33, 0.95, 0.94, 30)
        loot(m, "Knife", x1 - 0.22, -1.4, 0.94, 80)
    awning(m, f, 7.5, W - 0.4, 2.84, RED, ENAMEL)
    papered(m, [(x0, 0.09, y0, y1, F0, F0 + H, Walls(CIRCLES, crown=WALNUT)), (0.21, x1, y0, y1, F0, F0 + H, Walls(STUCCO, rgb("CFC8B0"), below=TILES, under=MINT, rail=1.3, strip=BONE, crown=BONE))])
    return m.finish(sag=0, dirt_most=0.5), 24.0, 3.4


def seat(m, x, y, colour):
    with m.made_of(CLOTH):
        m.box((x, y, 0.42), (0.48, 0.44, 0.1), m.jit(colour, 0.12))
        m.box((x, y - 0.24, 0.72), (0.48, 0.08, 0.62), m.jit(colour, 0.12), rot=(0.12, 0, 0))
    m.box((x - 0.27, y, 0.34), (0.04, 0.46, 0.62), m.jit(BLACK))


def cinema():
    """The Lantern. It shows one film a week, and lately always the same one."""
    m = Model("Cinema", 419)
    W, D, H, L1 = 17.9, 26.8, 6.6, 3.2
    h = House(m, W, D, F0, H)
    f, I = h.out["front"], h.inn
    x0, x1, y0, y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
    way_in(h, "front", 6.0, "DoorGlass", OXIDE, double=True)
    way_in(h, "front", 11.9, "DoorGlass", OXIDE, double=True, locked=True)
    way_in(h, "left", 3.4, "DoorSteel", CEMENT)
    for a in (2.4, 15.5):  # what is on this week
        m.fbox(f, a - 0.95, a + 0.95, 0.75, 2.6, 0, 0.12, m.jit(MUSTARD))
        poster(m, Frame(f.pt(0, 0, 0.12), f.u), a, 1.68, ("THE", "VALLEY", "BELOW"), rgb("20343C"), rgb("E0C080"), 1.5, 1.6)
    for a, w in ((7.2, 0), ):
        pass
    h.walls("redbrick", rgb("7A4034"), rgb("6A3A34"), corners=False, stone=False, lined=STUCCO, trim=OXIDE)
    h.room(ground=PLUM, ceiling=rgb("4A3A38"))
    upper(m, W, D, F0 + H, 1.6, rgb("7A4034"), front=(), parapet=0.9, trim=CREAM)
    # The booth in the middle where one pays.
    with at(m, 0, -D / 2 - 0.1, F0):
        m.box((0, 0, 0.55), (1.7, 1.1, 1.1), m.jit(OXIDE))
        m.box((0, 0, 1.75), (1.6, 1.0, 1.25), rgb("26332F"), mat=GLASS)
        m.box((0, 0, 2.5), (1.8, 1.2, 0.3), m.jit(MUSTARD))
        m.text(Frame((-0.85, -0.6, 0), (1, 0, 0)), "TICKETS", 0.85, 2.5, 0.2, 0.005, BLACK)
    # The canopy over the pavement, with the bulbs that still burn.
    z0, z1, out = 3.05, 3.95, 2.5
    m.fbox(f, 2.4, W - 2.4, z0, z0 + 0.12, 0, out, m.jit(ENAMEL))
    m.fbox(f, 2.4, W - 2.4, z0 + 0.12, z1, 0, out - 0.02, m.jit(OXIDE))
    for F, L, a0 in ((Frame(f.pt(2.4, 0, out), f.u), W - 4.8, 0), (Frame(f.pt(W - 2.4, 0, out), -f.n), out, 0), (Frame(f.pt(2.4, 0, 0), f.n), out, 0)):
        m.fbox(F, 0.1, L - 0.1, z0 + 0.18, z1 - 0.1, 0, 0.03, rgb("FFE2B0"), GLOW)
        n = round(L / 0.33)
        for i in range(n):
            for z in (z0 + 0.1, z1 - 0.02):
                p = F.pt(L * (i + 0.5) / n, z, 0.05)
                on = m.rng.random() > 0.3
                m.tube([p - F.n * 0.03, p + F.n * 0.05], 0.032, WARM if on else CEMENT, 6, mat=GLOW if on else PAINTED)
    G = Frame(f.pt(2.4, 0, out + 0.032), f.u)
    m.text(G, "THE VALLEY BELOW", (W - 4.8) / 2, 3.66, 0.36, 0, BLACK, thick=0.004)
    m.text(G, "HELD OVER     5TH WEEK", (W - 4.8) / 2, 3.28, 0.24, 0, RED, thick=0.004)
    for x in (4.6, 9.0, 13.3):
        lamp(m, -W / 2 + x, -D / 2 - out * 0.6, 2.8, "lamp", 9, 9, bad=x == 13.3)
    # LANTERN, from top to bottom.
    S0 = f.pt(W / 2, 0, 0)
    m.box((0, -D / 2 - 0.75, 7.0), (0.36, 1.3, 5.6), m.jit(OXIDE))
    m.box((0, -D / 2 - 0.75, 9.95), (0.5, 1.5, 0.3), m.jit(MUSTARD))
    for s in (-1, 1):
        stacked(m, Frame((s * 0.18, -D / 2 - 0.75 - s * 0.65, 0), (0, s, 0)), "LANTERN", 0.65, 9.25, 0.74, 0.02, NEON_RED, 1.0, dead=(4,))
    lamp(m, 0, -D / 2 - 2.0, 7.0, "red", 7, 11, bad=True)
    for a in (0.3, W - 0.3):
        pilaster(m, f, a, 0, H + 1.2, rgb("7A4034"), 0.5, 0.12, cap=CREAM)
    for a in (3.6, 6.4, W - 6.4, W - 3.6):
        pilaster(m, f, a, 4.1, H + 1.2, rgb("7A4034"), 0.4, 0.08, cap=CREAM)
    cornice(m, Frame(f.pt(0, H, 0), f.u), W, 1.35, CREAM, 0.4)
    wall = -7.4
    red = rgb("7C2F2C")
    inner(m, (x0, wall), (x1, wall), F0, H, rgb("6A3A34"), [(4.2, 2.0, 2.2, None), (W - 2 * T - 4.2, 2.0, 2.2, None), (8.78, 0.7, L1 + 1.75, None, False, L1 + 1.25)], trim=OXIDE)
    with at(m, 0, 0, F0):
        laid(m, CARPET, x0, x1, y0, wall, 0.014, rgb("C0504A"))
        for s in (-1, 1):  # the way to the seats
            laid(m, CARPET, s * 4.58 - 0.9, s * 4.58 + 0.9, wall, -6.0, 0.012, rgb("C0504A"))
        laid(m, CARPET, -0.75, 0.75, -6.0, 11.0, 0.012, rgb("C0504A"))
        fit(m, "LeatherSofa", x1 - 0.45, -9.75, 0, -90)
        for name, x, y, t in (("Ottoman", 6.6, -10.3, 15), ("Ottoman", -5.6, -9.9, 80), ("Plant2", 0.0, y0 + 0.6, 0), ("Plant2", 8.3, y0 + 0.6, 0), ("Plant1", -6.9, wall - 0.5, 0), ("Chalkboard", 1.35, y0 + 0.75, 200), ("TallTable", -0.95, y0 + 0.45, 0), ("LowTable", 7.2, -11.9, 0), ("BarStool", -1.0, -7.8, 0)):
            fit(m, name, x, y, 0, t)
        for name, x, y, z, t in (("FilmCamera", -0.95, y0 + 0.45, 0.77, 200), ("Bowl", -0.35, -8.6, 1.08, 0), ("Binders", 7.2, -11.9, 0.41, 5), ("TrashBag", 2.1, -7.75, 0, 0), ("PlasticCrate", -2.1, -7.75, 0, 3), ("PlasticCrate", -2.1, -7.75, 0.26, -5), ("Food", 2.2, -8.35, 1.08, 180)):
            small(m, name, x, y, z, t)
        hang(m, "WallClock", 0, wall - 0.1, 2.65, 0, 1.4)
        printed(m, facing(-1.6, wall - 0.06), 0, 1.85, "ferry", 0.8)
        printed(m, facing(1.6, wall - 0.06), 0, 1.85, "ferry", 0.8)
        hang(m, "OldTown", 6.9, wall - 0.1, 1.8)
        hang(m, "Telephone", x1 - 0.05, -8.2, 1.5, -90)
        for name, x, y, t in (("Stool", 1.35, wall - 1.9, 0), ("Rack", -4.6, wall - 0.36, 0), ("PlasticCrate", -3.4, wall - 0.4, 0), ("PlasticCrate", -3.4, wall - 0.4, 6)):  # up in the projection room
            fit(m, name, x, y, L1 + (0.26 if t == 6 else 0), t)
        filled(m, -4.6, wall - 0.36, 0, (L1 + 0.43, L1 + 0.92, L1 + 1.41), 0.8, (("FilmCamera", 0.1), ("Binders", 0.6), ("Carton", 0.42), ("Toolbox", 0.42)), 0.0)
        for name, x, y, t in (("Kettle", 5.2, y0 + 0.75, 20), ("Notepads", 4.75, y0 + 0.6, 85), ("FilmCamera", 3.9, y0 + 0.55, 190)):
            small(m, name, x, y, L1 + 0.8, t, 0.6 if name == "Notepads" else 1)
        # The floor of the projection room, with the stairs coming up through it.
        z = L1
        for a0, a1, b0, b1 in ((-7.5, x1, y0, wall - 0.06), (x0, -7.5, y0, -12.75), (x0, -7.5, -8.2, wall - 0.06)):
            m.box(((a0 + a1) / 2, (b0 + b1) / 2, z - 0.08), (a1 - a0, b1 - b0, 0.16), m.jit(WALNUT))
        floor(m, -7.5, x1, y0, wall - 0.07, z - 0.165, CREAM, tile=1.4, kind=STUCCO, down=True)
        for i in range(16):
            m.box((-8.14, -12.6 + (i + 0.5) * 0.275, (i + 1) * 0.1), (1.16, 0.275, (i + 1) * 0.2), m.jit(WALNUT, 0.05))
        for y in [-12.7 + i * 0.5 for i in range(10)]:
            m.box((-7.5, y, z + 0.45), (0.04, 0.04, 0.9), m.jit(OXIDE))
        m.box((-7.5, -10.45, z + 0.92), (0.07, 4.6, 0.06), m.jit(OXIDE))
        m.box((-7.5, -10.45, z / 2), (0.06, 4.6, 0.0001 + z - 0.2), m.jit(rgb("6A3A34")))
        for i in range(2):
            thing(m, "Projector", -1.2 + i * 2.4, wall - 0.9, z + 0.86, 180)
            small(m, "FilmCamera", -1.0 + i * 2.4, wall - 1.4, z + 0.87, 150) if False else None
            m.box((-1.2 + i * 2.4, wall - 0.95, z + 0.43), (0.62, 1.1, 0.86), m.jit(STEEL))
        shelves(m, Frame((x1, wall - 0.2, z), (0, -1, 0)), 0.3, 4.4, (0.3, 0.8, 1.3, 1.8), 0.4, WALNUT, (STEEL, BLACK, CEMENT, RUST))
        thing(m, "Chair", 2.9, wall - 1.6, z, 205)
        thing(m, "Desk", 4.6, y0 + 0.7, z, 180)
        loot(m, "Cartridges", 4.3, y0 + 0.7, z + 0.8, 20)
        bulb(m, 2.4, -10.4, H, 0.7, strength=3.5, reach=7)
        # Sweets, and corn that went soft in September.
        counter(m, -2.6, 2.6, -8.9, -8.2, 1.05, OXIDE, WALNUT)
        m.box((-1.4, -8.55, 1.3), (1.7, 0.5, 0.42), rgb("26332F"), mat=GLASS)
        till(m, 1.6, -8.55, 1.07, 0)
        m.box((0.4, -8.5, 1.42), (0.62, 0.52, 0.7), m.jit(RED))
        m.box((0.4, -8.77, 1.45), (0.5, 0.01, 0.46), WARM, mat=GLOW)
        lamp(m, 0.4, -9.2, 1.7, "lamp", 2.5, 4)
        G = right_wall(x1, -7.0)
        for i, words in enumerate((("NIGHT", "TRAIN"), ("SHE", "WAITS"))):
            poster(m, G, 1.6 + i * 2.2, 1.75, words, (PLUM, TEAL)[i], CREAM, 1.0, 1.4)
        bulb(m, 4.6, -10.3, L1 - 0.15, 0.35, strength=5, reach=8, colour=MUSTARD)
        bulb(m, -4.2, -10.3, L1 - 0.15, 0.35, on=False)
        thing(m, "TrashCan", 7.9, -8.1, 0, 20)
        # Rows of seats, and what they look at.
        for r in range(11):
            y = -5.2 + r * 1.22
            for side in (-1, 1):
                for i in range(9):
                    if (r, side, i) in ((3, 1, 4), (7, -1, 6)):
                        continue
                    seat(m, side * (1.15 + i * 0.6), y, red)
        S = Frame((-6.2, y1 - 0.5, 0), (1, 0, 0))
        m.fbox(S, 0, 12.4, 1.0, 5.9, -0.02, 0.0, rgb("C8CCD0"))
        for a in (-0.5, 12.9):
            for i in range(5):
                with m.made_of(CLOTH):
                    m.tube([S.pt(a - 0.5 + i * 0.25, 0.1, 0.15), S.pt(a - 0.5 + i * 0.25, 6.3, 0.15)], 0.14, m.jit(red, 0.1), 7)
        m.box((0, y1 - 1.0, 0.45), (14.4, 1.9, 0.9), m.jit(WALNUT))
        lamp(m, 0, y1 - 3.4, 3.4, "screen", 7, 13, bad=True)
        for y in (-3.0, 3.0, 8.4):
            for s in (-1, 1):
                X = left_wall(x0, y) if s < 0 else right_wall(x1, y)
                m.tube([X.pt(0, 2.2, 0.1), X.pt(0, 2.55, 0.1)], [0.05, 0.14], m.jit(MUSTARD), 8)
        glow_text(m, left_wall(x0, y1 - 4.8), "EXIT", 1.6, 2.5, 0.26, 0.03, NEON_RED)
        lamp(m, x0 + 0.6, y1 - 3.2, 2.4, "red", 2, 4)
    dark = rgb("5A3426")
    papered(m, [(x0, x1, y0, wall - 0.06, F0, F0 + L1, Walls(DAMASK, rgb("E89A8A"), below=WOOD, under=dark, rail=1.1, strip=MUSTARD, crown=MUSTARD)),
                (x0, x1, wall + 0.06, y1, F0, F0 + H, Walls(STUCCO, rgb("7A3A36"), below=WOOD, under=dark, rail=1.4, strip=MUSTARD, crown=dark))])
    return m.finish(sag=0, dirt_most=0.45), 32.0, 4.6


def cabinet(m, x, y, turn, colour, screen, name):
    """An arcade game, 1981 to 1986. Nobody has emptied the coin box since the bridge closed."""
    with at(m, x, y, 0, turn):
        side = [(-0.42, 0.05), (0.40, 0.05), (0.40, 1.80), (-0.16, 1.80), (-0.34, 1.52), (-0.12, 1.30), (-0.12, 0.98), (-0.50, 0.90), (-0.50, 0.72), (-0.36, 0.62)]
        for s in (-1, 1):
            pts = [(s * 0.34, b, z) for b, z in side]
            for k, flip in ((0.0, s > 0), (-0.025 * s, s < 0)):
                ring_ = [(px + k, b, z) for px, b, z in pts]
                m.poly(ring_ if flip else ring_[::-1], m.jit(colour, 0.05))
        def face(b0, z0, b1, z1, c, mat=PAINTED, w=0.33):
            m.poly([(-w, b0, z0), (w, b0, z0), (w, b1, z1), (-w, b1, z1)], c, mat)
        face(-0.36, 0.05, -0.36, 0.62, m.jit(BLACK))
        face(-0.36, 0.62, -0.50, 0.72, m.jit(BLACK))
        face(-0.50, 0.72, -0.50, 0.90, m.jit(colour))
        face(-0.50, 0.90, -0.12, 0.98, m.jit(BLACK))
        face(-0.12, 0.98, -0.12, 1.02, BLACK)
        face(-0.12, 1.02, -0.02, 1.46, screen, light(screen) if screen != BLACK else GLASS, 0.27)
        face(-0.115, 1.0, -0.005, 1.5, BLACK)
        face(-0.02, 1.46, -0.34, 1.52, BLACK)
        face(-0.34, 1.52, -0.16, 1.80, WARM if screen != BLACK else m.jit(colour), GLOW if screen != BLACK else PAINTED)
        face(-0.16, 1.80, 0.40, 1.80, m.jit(BLACK))
        m.poly([(0.33, 0.40, 0.05), (-0.33, 0.40, 0.05), (-0.33, 0.40, 1.8), (0.33, 0.40, 1.8)], m.jit(BLACK))
        along = Vector((0, 0.18, 0.28)).normalized()
        N = Frame((-0.33, -0.255, 0), (1, 0, 0))
        m.text(N, name, 0.33, 1.655, min(0.1, 0.8 / len(name)), 0.012, BLACK, thick=0.001)
        for sx, c in ((-0.16, RED), (0.1, MUSTARD), (0.2, RED)):
            m.tube([(sx, -0.32, 0.94), (sx, -0.33, 1.02 if sx < 0 else 0.965)], 0.014 if sx < 0 else 0.022, BLACK if sx < 0 else m.jit(c), 7)
        m.tube([(-0.16, -0.33, 1.02), (-0.16, -0.332, 1.06)], 0.026, m.jit(RED), 8)
        for s in (-0.1, 0.1):
            m.box((s, -0.366, 0.4), (0.09, 0.012, 0.13), m.jit(STEEL))


GAMES = (("DEEP SIX", TEAL, rgb("4AB8FF")), ("MOTH", PLUM, rgb("C070FF")), ("LANTERN MAN", BLACK, rgb("60FF9A")), ("ROAD RUIN", RED, rgb("FF8040")), ("STARFALL", NAVY, rgb("7090FF")), ("SILT", OXIDE, rgb("E0A050")), ("HEX", SAGE, rgb("FF60A0")), ("NIGHT BUS", MUSTARD, rgb("FFD060")))


def arcade():
    m = Model("Arcade", 431)
    W, D, H = 11.9, 15.7, 3.5
    h = House(m, W, D, F0, H)
    shop_front(h, [(2.8, 4.2), (9.1, 4.2)], 5.95, "COIN DROP", BLACK, NEON_BLUE, rgb("3A3440"), 0.52, lit=NEON_BLUE)
    way_in(h, "back", 2.6, "DoorSteel", CEMENT)
    sash(h, "right", 11.4, 0.95, 1.0, 1.5, CEMENT, up=True)
    h.walls("redbrick", rgb("6E4A42"), rgb("3A3548"), corners=False, stone=False, lined=STUCCO, trim=rgb("3A3440"))
    h.room(ground=rgb("2E2A3C"), ceiling=rgb("2A2830"))
    f = h.out["front"]
    upper(m, W, D, F0 + H, 3.0, rgb("6E4A42"), front=(1.8, 4.6, 7.3, 10.1), back=(3, 9), sides=(3, 8), blind={("f", 0), ("f", 1), ("f", 3)})
    cornice(m, Frame(f.pt(0, H, 0), f.u), W, 3.1, rgb("3A3440"), 0.26)
    neon(m, f, "GAMES", 9.1, 4.3, 0.5, 0.16, NEON_RED, BLACK)
    lamp(m, 0, -D / 2 - 1.4, 3.0, "blue", 6, 9)
    lamp(m, 3.2, -D / 2 - 1.4, 4.2, "red", 4, 7, bad=True)
    x0, x1, y0, y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
    with at(m, 0, 0, F0):
        laid(m, CARPET, x0, x1, y0, y1, 0.012, rgb("7A62B8"))
        for x, y in ((-4.25, -3.4), (-4.3, 1.1), (4.3, -2.2), (4.25, 2.25), (0.0, -1.85), (0.9, 1.05)):
            fit(m, "BarStool", x, y)
        for name, x, y, t in (("Fridge", -1.5, y1 - 0.42, 0), ("BarStool", 0.2, 6.6, 0), ("PlasticChair", -5.2, y0 + 0.6, 140), ("PlasticChair", -4.3, y0 + 0.55, 175), ("LowTable", -4.0, y0 + 1.6, 5), ("PlasticCrate", -2.5, 7.2, 4), ("PlasticCrate", -2.5, 7.2, -5), ("Plant1", 4.9, y0 + 0.6, 0), ("Rack", 1.0, y1 - 0.34, 0)):
            fit(m, name, x, y, 0.26 if t == -5 else 0, t)
        filled(m, 1.0, y1 - 0.34, 0, (0.43, 0.92, 1.41), 0.8, (("Duck", 0.12), ("Duck", 0.12), ("Football", 0.24), ("Pillows", 0.9), ("Boombox", 0.74)), 0.0, 0.05)
        for i in range(7):  # what one can win
            small(m, "Duck", -1.6 + i * 0.17, 5.5, 1.07, 180 + i * 17 % 40 - 20)
        for name, x, y, z, t in (("SmallTelevision", -0.1, 5.75, 1.07, 180), ("Boombox", -1.2, 5.8, 1.07, 175), ("Food", -4.0, y0 + 1.6, 0.41, 5), ("TrashBag", 2.2, 7.3, 0, 0), ("Football", 0.5, 5.55, 1.07, 0)):
            small(m, name, x, y, z, t)
        hang(m, "WallClock", 2.5, y1 - 0.05, 2.5, 0, 1.4)
        printed(m, facing(-3.35, y1), 0, 1.9, "deep six", 0.8, -2)
        printed(m, facing(4.85, y1), 0, 1.9, "glass harbor", 0.8, 3)
        for x, y, t, which in ((x0, 5.0, 90, "deep six"), (x0, 6.4, 90, "radio"), (x1, 5.4, -90, "deep six"), (x1, 6.7, -90, "fair")):
            printed(m, facing(x, y, t), 0, 1.85, which, 0.75, t / 45)
        k = 0
        for i in range(9):
            y = -5.6 + i * 1.12
            for s in (-1, 1):
                if s > 0 and 3.0 < y1 - y < 5.6 and False:
                    continue
                n, c, scr = GAMES[(k * 3 + i) % len(GAMES)]
                k += 1
                cabinet(m, s * (W / 2 - T - 0.46), y, math.pi / 2 * (1 if s > 0 else -1) * -1, c, scr if (i * 2 + (s > 0)) % 5 != 3 else BLACK, n)
        for i in range(5):  # two rows back to back in the middle
            for s in (-1, 1):
                n, c, scr = GAMES[(i * 5 + (s > 0) * 2) % len(GAMES)]
                cabinet(m, -1.7 + i * 0.86, -0.4 + s * 0.42, 0 if s < 0 else math.pi, c, scr if (i + (s > 0)) % 4 != 2 else BLACK, n)
        counter(m, -1.8, 1.8, 5.3, 6.0, 1.02, PLUM, STEEL)
        till(m, 1.1, 5.65, 1.04, 0)
        with at(m, -4.2, 6.6, 0):  # a change machine
            m.box((0, 0, 0.8), (0.7, 0.5, 1.6), m.jit(RED))
            m.box((0, -0.26, 1.2), (0.5, 0.01, 0.3), WARM, mat=GLOW)
        B0 = Frame((x0, y1, 0), (1, 0, 0))
        for i, words in enumerate((("NO", "SMOKING"), ("HIGH", "SCORE", "GUS 88120"))):
            poster(m, B0, 4.4 + i * 1.3, 1.8, words, (CREAM, BLACK)[i], (RED, rgb("60FF9A"))[i], 0.9, 1.1)
        for x, y, kind, bad in ((-4.0, -3.4, "blue", False), (4.0, -1.0, "red", True), (0, 1.6, "blue", False), (-3.6, 3.2, "screen", True), (0, 5.4, "lamp", False)):
            lamp(m, x, y, 1.9, kind, 4, 5.5, bad)
        thing(m, "Carton", 5.3, 7.1, 0, 12)
        loot(m, "Bat", 0.2, 6.25, 0.05, 90)
    papered(m, [(x0, x1, y0, y1, F0, F0 + H, Walls(STUCCO, rgb("4E3E70"), below=WOOD, under=rgb("2C2634"), rail=1.0, strip=rgb("8A3A6A"), crown=rgb("8A3A6A")))])
    return m.finish(sag=0, dirt_most=0.4), 24.0, 3.4


def washer(m, x, y, turn, open_=False, dryer=False):
    with at(m, x, y, 0, turn):
        with m.made_of(ENAMELLED):
            top = 1.75 if dryer else 1.02
            m.box((0, 0, top / 2), (0.74, 0.72, top), m.jit(ENAMEL, 0.05))
            m.box((0, -0.35, top - 0.09), (0.7, 0.04, 0.14), m.jit(CEMENT))
        F = Frame((-0.37, -0.362, 0), (1, 0, 0))
        z = 1.05 if dryer else 0.5
        disc(m, F, 0.37, z, 0.27, 0.006, m.jit(STEEL), 18)
        disc(m, F, 0.37, z, 0.21, 0.012, rgb("26332F"), 18, mat=GLASS)
        for i in range(3):
            m.box((0.12 + i * 0.09, -0.375, top - 0.09), (0.035, 0.03, 0.035), m.jit((BLACK, RED, BLACK)[i]))


def launderette():
    m = Model("Launderette", 433)
    W, D, H = 10.9, 12.8, 3.3
    h = House(m, W, D, F0, H)
    shop_front(h, [(2.6, 3.9), (8.3, 3.9)], 5.45, "WASH-O-MAT", TEAL, CREAM, ENAMEL, 0.46)
    way_in(h, "back", 7.6, "DoorSteel", CEMENT, ajar=True)
    h.walls("blockwork", CREAM, MINT, corners=False, stone=False, lined=TILES, trim=ENAMEL)
    h.room(ceiling=CREAM)
    f = h.out["front"]
    h.flat_roof(0.75, CREAM, CEMENT, BLOCKWORK)
    m.fbox(f, 0.4, 1.0, 3.7, 4.0, 0.0, 0.05, m.jit(TEAL))
    neon(m, f, "OPEN 24 HOURS", 5.45, 3.86, 0.26, 0.12, NEON_BLUE, BLACK)
    lamp(m, 0, -D / 2 - 1.2, 3.2, "blue", 3, 6)
    x0, x1, y0, y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
    with at(m, 0, 0, F0):
        floor(m, x0, x1, y0, y1, 0.006, ENAMEL, None, 1.6, TILES)
        for i in range(9):
            washer(m, x0 + 0.42, -4.6 + i * 0.78, math.pi / 2)
            if i < 8:
                washer(m, x1 - 0.42, -4.6 + i * 0.78, -math.pi / 2, dryer=True)
        for i in range(6):
            washer(m, -2.05 + i * 0.78, -0.35, 0)
            washer(m, -2.05 + i * 0.78, 0.39, math.pi)
        inner(m, (x0, 4.0), (x1, 4.0), 0, H, MINT, [(2.0, 0.98, 2.1, "DoorSteel", True)], TILES, ENAMEL)
        bench(m, 0, -3.6, 0.1, 2.4, TEAL)
        fit(m, "LowTable", 0.1, -2.6, 0, 5)
        for i in range(4):
            fit(m, "PlasticChair", (-1.15, -0.4, 0.35, 1.1)[i], 3.55, 0, (4, -5, 2, 9)[i])
        for name, x, y, t in (("WetFloor", 0.8, 1.55, 40), ("Plant1", 4.85, -5.75, 0), ("Plant2", -4.75, -5.7, 0), ("TrashCan", 1.55, -5.8, 0), ("Rack", -4.9, 5.6, 90), ("WhiteCabinet", 0.6, 5.85, 0), ("Trolley", 3.6, 5.6, 5), ("Bucket", -0.6, 5.7, 0), ("Stool", 2.1, 5.3, 0)):
            fit(m, name, x, y, 0, t)
        filled(m, -4.9, 5.6, 90, (0.43, 0.92, 1.41), 0.8, (("Cleaner", 0.18), ("Bleach", 0.12), ("Cleaner", 0.18), ("Carton", 0.42), ("Basket", 0.54)), 0.0, 0.05)
        for name, x, y, z, t in (("Binders", 0.1, -2.6, 0.41, 5), ("Basket", -1.3, -0.35, 1.03, 4), ("Basket", 1.05, 0.4, 1.03, 170), ("Cleaner", -0.5, -0.4, 1.03, 10), ("Bleach", 0.3, -0.42, 1.03, 0), ("Cleaner", x0 + 0.4, -3.1, 1.03, 90), ("Basket", x0 + 0.45, 0.1, 1.03, 85), ("Bleach", x0 + 0.42, -1.5, 1.03, 90),
                                 ("Basket", -2.3, 1.4, 0, 30), ("Broom", -1.3, 5.95, 0, 80), ("TrashBag", 1.4, 5.9, 0, 0), ("Duck", 1.85, 0.4, 1.03, 160), ("Basket", 3.6, 5.6, 0.95, 5), ("Cleaner", 0.4, 5.85, 0.98, 0)):
            small(m, name, x, y, z, t)
        hang(m, "WallClock", 0.0, 3.88, 2.55, 0, 1.4)
        hang(m, "Telephone", -1.95, 3.88, 1.5)
        printed(m, facing(2.6, 3.94), 0, 1.8, "siren", 0.7, 1)
        printed(m, facing(3.6, 3.94), 0, 1.8, "visit", 0.7, -2)
        for x in (-1.9, 1.9):
            with at(m, x, 2.6, 0):  # a basket on wheels
                with m.made_of(CLOTH):
                    m.box((0, 0, 0.55), (0.8, 0.55, 0.5), m.jit(CREAM), taper=1.12)
                for sx in (-0.34, 0.34):
                    for sy in (-0.2, 0.2):
                        m.tube([(sx, sy, 0.04), (sx, sy, 0.34)], 0.015, STEEL, 5)
        for x, y, on in ((-2.4, -3.0, True), (2.4, -3.0, True), (0, 2.6, False), (2.4, 2.0, True)):
            tube(m, x, y, H, (1, 0, 0), on=on, bad=(x, y) == (2.4, 2.0), strength=5)
        thing(m, "WetFloor", 0.6, 1.6, 0, 40) if False else None
        thing(m, "TrashCan", 4.0, 3.4, 0, 0)
        thing(m, "Carton", -4.4, 5.2, 0, 12)
        loot(m, "Bandage", 1.2, 0.05, 1.04, 0)
    white = Walls(TILES, rgb("D2CDB8"), below=TILES, under=rgb("6FA09A"), rail=1.4, strip=TEAL)
    papered(m, [(x0, x1, y0, 3.94, F0, F0 + H, white), (x0, x1, 4.06, y1, F0, F0 + H, Walls(STUCCO, rgb("A8A48E")))])
    return m.finish(sag=0, dirt_most=0.45), 22.0, 2.4


def authority():
    """The Tri-Valley Water Authority built this in 1953, before it built the dam."""
    m = Model("Authority", 439)
    W, D, H = 19.8, 15.7, 3.7
    stone = rgb("A9A292")
    h = House(m, W, D, 0.55, H)
    f = h.out["front"]
    way_in(h, "front", W / 2, "DoorWood", CEMENT, 1.04, 2.12, double=True)
    for a in (2.4, 5.4, W - 5.4, W - 2.4):
        glazed(h, "front", a, 0.9, 1.3, 2.0, CEMENT, (1, 1))
    for a in (3.0, 9.9, 16.4):
        sash(h, "back", a, 0.9, 1.15, 1.7, CEMENT, up=a == 16.4)
    way_in(h, "back", 5.6, "DoorSteel", CEMENT, locked=True)
    crossing_steps(m, h.out["back"], 5.6, 1.4, 0.55, 3, CEMENT)
    h.walls("panels", stone, PLASTER, corners=False, stone=False, lined=STUCCO, trim=CEMENT)
    for side, L in h.long.items():  # big blocks of cast stone
        for z in (0.0, 0.62, 1.24, 1.86, 2.48, 3.1):
            holes = sorted(h.outer(side))
            a = 0.0
            while a < L - 0.05:
                b = min(a + 1.24, L)
                if not any(x0 < (a + b) / 2 + 0.55 and x1 > (a + b) / 2 - 0.55 and z0 < z + 0.6 and z1 > z for x0, x1, z0, z1 in holes):
                    with m.made_of(CONCRETE):
                        m.fbox(h.out[side], a + 0.012, b - 0.012, z + 0.012, z + 0.608, 0, 0.04, m.jit(stone, 0.08))
                a = b
    h.room(ceiling=CREAM)
    upper(m, W, D, 0.55 + H, 3.5, stone, CONCRETE, (2.4, 5.4, 9.9, W - 5.4, W - 2.4), (3, 7, 12, 17), (3, 8, 13), CEMENT, {("f", 3)}, 0.9, win=(1.2, 1.9), blind={("f", 0), ("f", 4)})
    for a in (W / 2 - 3.0, W / 2 - 1.75, W / 2 + 1.75, W / 2 + 3.0):  # four flat columns up to the roof
        pilaster(m, f, a, 0, H + 3.3, stone, 0.62, 0.24, CONCRETE, CEMENT)
    cornice(m, Frame(f.pt(0, H, 0), f.u), W, 3.45, CEMENT, 0.5, 0.6)
    with m.made_of(CONCRETE):
        m.fbox(f, W / 2 - 3.5, W / 2 + 3.5, 3.05, 3.85, 0.0, 0.34, m.jit(CEMENT))
    m.text(f, "TRI-VALLEY", W / 2, 3.62, 0.27, 0.345, rgb("4A463E"))
    m.text(f, "WATER AUTHORITY", W / 2, 3.28, 0.27, 0.345, rgb("4A463E"))
    crossing_steps(m, f, W / 2, 6.2, 0.55, 3, CEMENT)
    for s in (-1, 1):
        lamp(m, s * 2.4, -D / 2 - 0.7, 3.0, "lamp", 5, 8)
        m.box((s * 2.4, -D / 2 - 0.42, 3.0), (0.26, 0.26, 0.5), WARM, mat=GLOW)
        m.box((s * 2.4, -D / 2 - 0.42, 3.3), (0.36, 0.36, 0.1), m.jit(BLACK))
    x0, x1, y0, y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
    B = 0.55
    inner(m, (-3.4, y0), (-3.4, y1), B, H, PLASTER, [(3.2, 1.0, 2.1, "DoorWood"), (11.8, 1.0, 2.1, "DoorWood")], trim=WALNUT)
    inner(m, (3.4, y0), (3.4, y1), B, H, PLASTER, [(3.2, 1.0, 2.1, "DoorWood"), (11.8, 1.0, 2.1, "DoorWood", True)], trim=WALNUT)
    inner(m, (x0, 0.4), (-3.46, 0.4), B, H, PLASTER, (), trim=WALNUT)
    inner(m, (3.46, 0.4), (x1, 0.4), B, H, PLASTER, [(4.6, 1.0, 2.1, "DoorWood")], trim=WALNUT)
    with at(m, 0, 0, B):
        floor(m, -3.34, 3.34, y0, y1, 0.006, CREAM, None, 1.7, TILES)
        for a, b in ((x0, -3.46), (3.46, x1)):
            m.planks(a, b, y0, y1, 0.0, WALNUT, "y", 0.16, 0.02)
        counter(m, -1.9, 1.9, 1.4, 2.1, 1.08, WALNUT, WALNUT)
        m.text(Frame((-1.9, 1.4, 0), (1, 0, 0)), "ENQUIRIES", 1.9, 0.62, 0.24, 0.02, MUSTARD)
        # The dam under glass, as it was meant to look.
        with at(m, 0, -3.2, 0):
            m.box((0, 0, 0.4), (2.6, 1.5, 0.8), m.jit(WALNUT))
            with m.made_of(SOIL):
                for i in range(6):
                    m.box((-0.95 + i * 0.36, 0.5 - 0.05 * (i % 2), 0.86 + 0.02 * (i % 3)), (0.4, 0.4, 0.12), m.jit(SAGE, 0.1), taper=0.7)
                    m.box((-0.95 + i * 0.36, -0.5 + 0.04 * (i % 2), 0.86), (0.4, 0.36, 0.12), m.jit(SAGE, 0.1), taper=0.7)
            m.box((-0.3, 0, 0.81), (1.6, 0.6, 0.02), rgb("2E4450"), mat=GLASS)
            m.box((0.55, 0, 0.92), (0.1, 0.8, 0.22), m.jit(ENAMEL))
        V = Frame((-2.5, y1, 0), (1, 0, 0))  # the valley, before and after
        m.fbox(V, 0.2, 4.8, 1.2, 2.9, 0, 0.04, m.jit(WALNUT))
        m.fbox(V, 0.3, 4.7, 1.3, 2.8, 0.03, 0.045, m.jit(CREAM))
        flat(m, V, [(0.8, 1.7), (2.2, 1.55), (3.6, 1.7), (4.2, 2.1), (3.4, 2.45), (1.7, 2.4), (0.9, 2.15)], 0.05, m.jit(TEAL))
        m.text(V, "PELL LAKE RESERVOIR 1954", 2.5, 2.64, 0.13, 0.05, BLACK, thick=0.001)
        for s in (-1, 1):
            bench(m, s * 2.75, -6.3, math.pi / 2, 2.0, WALNUT)
        bulb(m, 0, -3.2, H, 0.9, strength=6, reach=9, colour=ENAMEL)
        bulb(m, 0, 4.4, H, 0.9, on=False)
        # Behind the doors: people who count water. Mr. Crewe has the big desk.
        for x, y, t in ((-6.6, -4.4, 0), (-6.6, -1.6, 0), (6.6, -4.0, 0)):
            thing(m, "Desk", x, y, 0, t)
            thing(m, "Chair", x + 0.1, y + 0.95, 0, 185)
        for i in range(4):
            thing(m, "Files", x0 + 0.32, -5.8 + i * 1.18, 0, 90)
            thing(m, "Files", x1 - 0.32, 2.0 + i * 1.18, 0, -90)
        for i in range(3):
            thing(m, "SteelShelves", -8.6 + i * 1.5, 6.9, 0, 0)
            thing(m, "SteelShelves", -8.6 + i * 1.5, 3.2, 0, 0)
        for x, y, z, t in ((-8.2, 5.0, 0, 9), (-7.4, 5.2, 0, -20), (-8.0, 5.05, 0.34, 40), (4.1, 1.2, 0, 30), (4.15, 1.75, 0, -8)):
            thing(m, "Carton", x, y, z, t)
        thing(m, "Desk", 6.55, 6.7, 0, 0)  # where the gate book lies, clear of the back door
        thing(m, "DeskLamp", 5.87, 6.98, 0.76, 34, 0.8)
        thing(m, "Chair", 7.55, 5.9, 0, 128)
        woven(m, RUG_RED, 6.6, -3.6, 2.7, 4.0, 90)
        # The hall.
        woven(m, RUG_BLUE, 0, -5.75, 2.0, 2.9, 90)
        for name, x, y, t in (("Plant1", -1.75, y0 + 0.45, 0), ("Plant1", 1.75, y0 + 0.45, 0), ("TallTable", -3.05, -2.3, 90), ("TallTable", 3.05, -2.3, -90), ("TallClock", -3.08, 0.9, 90), ("CardDrawers", -1.7, y1 - 0.44, 0), ("CardDrawers", 1.7, y1 - 0.44, 0), ("WorkStool", 0.4, 2.7, 0),
                              ("Plant2", 2.9, 1.3, 0)):
            fit(m, name, x, y, 0, t)
        for name, x, y, z, t in (("Bust", -3.05, -2.3, 0.77, 90), ("Vase1", 3.05, -2.3, 0.77, 0), ("Binders", -0.9, 1.7, 1.13, 175), ("Notepads", 0.6, 1.75, 1.13, 85), ("Binders", -1.7, y1 - 0.44, 0.92, 0), ("Books", 1.5, y1 - 0.4, 0.92, 0), ("Photo2", 2.1, y1 - 0.4, 0.92, 10)):
            small(m, name, x, y, z, t, 0.6 if name == "Notepads" else 1)
        table_lamp(m, 1.45, 1.75, 1.12, strength=2.0)
        printed(m, facing(-3.34, -3.35, 90), 0, 1.95, "siren", 0.7)
        printed(m, facing(3.34, -3.35, -90), 0, 1.95, "visit", 0.7)
        hang(m, "OldTown", -3.3, 2.4, 2.0, 90, 1.3)
        hang(m, "Landscape", 3.3, 2.4, 2.0, -90, 1.5)
        # Where the water is counted.
        for name, x, y, t in (("CardDrawers", -7.6, y0 + 0.46, 180), ("CardDrawers", -5.6, y0 + 0.46, 180), ("Plant2", -3.95, -0.15, 0), ("WhiteCabinet", -9.0, 0.02, 0), ("GreenChair", -4.1, -7.1, 140)):
            fit(m, name, x, y, 0, t)
        for name, x, y, z, t in (("Binders", -7.1, -4.4, 0.8, 5), ("Notepads", -6.5, -4.5, 0.8, 95), ("Photo1", -5.9, -4.3, 0.8, -170), ("Books", -7.2, -1.75, 0.8, 0), ("TapePlayer", -6.65, -1.55, 0.8, 10), ("Vase2", -5.75, -1.4, 0.8, 0), ("Kettle", -9.0, 0.0, 0.98, 30), ("Bowl", -8.7, 0.0, 0.98, 0), ("Cactus", -5.4, y0 + 0.45, 0.92, 0), ("Binders", -7.7, y0 + 0.45, 0.92, 180)):
            small(m, name, x, y, z, t, 0.6 if name == "Notepads" else 1)
        table_lamp(m, -7.4, -4.15, 0.79, on=False)
        table_lamp(m, -6.0, -1.85, 0.79, strength=1.8)
        hang(m, "WallClock", -6.6, 0.3, 2.6, 0, 1.4)
        hang(m, "Postcards", -7.6, 0.3, 1.75, 0, 1.2)
        printed(m, facing(-3.46, -6.2, -90), 0, 1.9, "visit", 0.65)
        # The archive.
        for y in (6.9, 3.2):
            for i in range(3):
                filled(m, -8.6 + i * 1.5, y, 0, (0.13, 0.64, 1.15, 1.65), 1.0, (("Binders", 0.6), ("Books", 0.44), ("Carton", 0.42), ("Books", 0.44)), 0.0, 0.12)
        for name, x, y, t in (("Ladder", -4.6, 5.2, 100), ("WorkStool", -5.9, 5.1, 0), ("HandTruck", -9.2, 1.3, -160), ("Files", -6.6, 0.78, 180)):
            fit(m, name, x, y, 0, t)
        # Mr. Crewe's room.
        for name, x, y, t in (("GlassCabinet", x1 - 0.34, -0.75, -90), ("LeatherSofa", x1 - 0.44, -6.1, -90), ("LowTable", 8.35, -6.1, 90), ("TallClock", 5.3, 0.1, 0), ("Plant1", 3.95, -0.1, 0), ("Bookshelf", 6.55, 0.02, 0)):
            fit(m, name, x, y, 0, t)
        filled(m, 6.55, 0.02, 0, (0.11, 0.39, 0.67, 0.96, 1.28, 1.66), 1.2, BOOKS)
        for name, x, y, z, t in (("Chess", 8.35, -5.9, 0.41, 80), ("Binders", 6.4, -4.1, 0.8, 4), ("Photo2", 5.95, -3.75, 0.8, 200), ("Candles", x1 - 0.5, -1.2, 0.85, -90), ("Vase2", x1 - 0.5, -0.3, 0.85, 0)):
            small(m, name, x, y, z, t, 0.8 if name == "Chess" else 1)
        table_lamp(m, 5.85, -4.2, 0.79, strength=2.0)
        hang(m, "OldTown", 4.4, 0.3, 1.9, 0, 1.3)
        # The room with the gate book.
        for name, x, y, t in (("Rack", 5.6, 0.82, 180), ("CardDrawers", 3.98, 2.72, 90), ("Plant2", 9.3, 7.2, 0), ("BlackChair", 5.0, 5.2, 40)):
            fit(m, name, x, y, 0, t)
        filled(m, 5.6, 0.82, 180, (0.43, 0.92, 1.41), 0.8, (("Binders", 0.6), ("Books", 0.44), ("Carton", 0.42)), 0.0, 0.05)
        small(m, "Bust", 3.98, 2.5, 0.92, 90)
        hang(m, "WallClock", 6.4, 0.5, 2.5, 180, 1.3)
        hang(m, "Landscape", 5.4, y1 - 0.05, 2.0, 0, 1.3)
        thing(m, "Armchair", 4.6, -6.2, 0, 60)
        hang(m, "Landscape", x1 - 0.05, -3.4, 1.95, -90, 2.0)
        bulb(m, 6.6, -3.6, H, 0.8, strength=5, reach=7.5, colour=rgb("4E6656"))
        tube(m, -6.6, -3.0, H, on=False)
        tube(m, -6.6, 4.6, H, on=True, strength=3, bad=True)
        loot(m, "Pistol", 7.2, -3.95, 0.8, 60)
        loot(m, "Bandage", -6.2, -1.7, 0.8, 10)
    oak = rgb("6A4A30")
    office = Walls(STUCCO, rgb("B9BE9E"), below=WOOD, under=oak, rail=1.05, strip=oak, crown=BONE)
    papered(m, [(-3.34, 3.34, y0, y1, B, B + H, Walls(STUCCO, rgb("CFC4A2"), below=WOOD, under=WALNUT, rail=1.45, strip=WALNUT, crown=WALNUT)), (x0, -3.46, y0, 0.34, B, B + H, office), (x0, -3.46, 0.46, y1, B, B + H, Walls(STUCCO, rgb("A9A48C"))),
                (3.46, x1, y0, 0.34, B, B + H, Walls(DAMASK, rgb("C8D8B8"), below=WOOD, under=WALNUT, rail=1.2, strip=WALNUT, crown=WALNUT)), (3.46, x1, 0.46, y1, B, B + H, office)])
    return m.finish(sag=0, dirt_most=0.5), 30.0, 4.2


def drugstore():
    m = Model("Drugstore", 443)
    W, D, H = 11.9, 13.7, 3.4
    h = House(m, W, D, F0, H)
    shop_front(h, [(2.7, 4.0), (9.2, 4.0)], 5.95, "PELL DRUG", rgb("5A2F2C"), CREAM, CREAM, 0.5, "DoorWhite")
    way_in(h, "back", 8.8, "DoorSteel", CEMENT)
    sash(h, "back", 3.2, 0.95, 1.1, 1.5, CEMENT, up=False)
    h.walls("redbrick", rgb("94604A"), MINT, corners=False, stone=False, lined=STUCCO, trim=CREAM)
    h.room(ceiling=CREAM)
    f = h.out["front"]
    upper(m, W, D, F0 + H, 3.2, rgb("94604A"), front=(1.8, 4.6, 7.3, 10.1), back=(3, 9), lit={("f", 2)}, arch=True, blind={("f", 0)})
    cornice(m, Frame(f.pt(0, H, 0), f.u), W, 3.3, CREAM)
    for s in (-1, 1):  # a cross in blue light
        S = Frame((s * 0.08, -D / 2 - 0.9 - s * 0.6, 0), (0, s, 0))
        if s < 0:
            m.box((0, -D / 2 - 0.9, 4.4), (0.16, 1.2, 1.2), m.jit(ENAMEL))
        for w, z in ((0.5, 4.3), (0.38, 4.15)):
            m.fbox(S, 0.6 - w, 0.6 + w, z, z + 0.14, 0, 0.02, NEON_BLUE, NEONBLUE)
        m.fbox(S, 0.52, 0.68, 4.0, 4.9, 0, 0.022, NEON_BLUE, NEONBLUE)
    x0, x1, y0, y1 = -W / 2 + T, W / 2 - T, -D / 2 + T, D / 2 - T
    pills = (ENAMEL, rgb("D8A0A0"), MINT, BLUE, CREAM, MUSTARD, RED)
    with at(m, 0, 0, F0):
        floor(m, x0, x1, y0, y1, 0.006, ENAMEL, None, 1.7, TILES)
        for y in (-3.6, -1.6, 0.4):
            gondola(m, -4.4, 0.4, y, pills, (0.18, 0.56, 0.94), 0.32, ENAMEL)
        shelves(m, Frame((x0, y0 + 0.4, 0), (0, 1, 0)), 0.2, 8.6, (0.3, 0.75, 1.2, 1.65, 2.1), 0.32, ENAMEL, pills)
        # The soda fountain: six stools and a mirror.
        counter(m, 3.0, 3.6, -4.8, 1.6, 1.02, rgb("5A2F2C"), ENAMEL)
        for y in (-4.4, -3.32, -2.24, -1.16, -0.08, 1.0):
            fit(m, "BarStool", 2.45, y)
        for name, y, t in (("Cake", -4.5, 0), ("Buns", -3.95, 80), ("Croissant", -3.6, 40), ("Bowl", -2.6, 0), ("TeaSet", -1.6, 88), ("Food", -0.6, 92), ("Vase2", 0.2, 0), ("Cake", 0.9, 0)):
            small(m, name, 3.32, y, 1.07, t)
        small(m, "Apple", 3.32, -2.6, 1.15)
        for name, x, y, t in (("DiningChair", 5.42, 4.55, -90), ("DiningChair", 5.42, 5.65, -90), ("TallTable", 5.5, 5.1, -90), ("Plant2", 5.3, y1 - 0.5, 0), ("Chalkboard", 1.5, y0 + 0.7, 190), ("WorkStool", -0.9, 4.4, 0), ("WhiteCabinet", 2.75, y1 - 0.3, 0), ("PlasticCrate", 1.75, y1 - 0.3, 4), ("PlasticCrate", 1.75, y1 - 0.3, -5),
                              ("Rack", 4.6, y0 + 0.38, 180)):
            fit(m, name, x, y, 0.26 if t == -5 else 0, t)
        filled(m, 4.6, y0 + 0.38, 180, (0.43, 0.92, 1.41), 0.8, (("Food", 0.54), ("Cleaner", 0.18), ("Bleach", 0.12), ("Basket", 0.54)), 0.0, 0.05)
        for name, x, y, z, t in (("Binders", 5.5, 5.1, 0.77, -90), ("Basket", -0.95, y0 + 0.4, 0, 0), ("Basket", -0.95, y0 + 0.4, 0.16, 6), ("Microscope", -5.0, 3.0, 1.2, 170), ("Bowl", -4.6, 2.95, 1.2, 0), ("Notepads", -1.6, 3.0, 1.2, 88), ("Binders", -2.2, 3.05, 1.2, 178), ("Cactus", 1.1, 3.0, 1.2, 0), ("Kettle", 2.65, y1 - 0.3, 0.98, 40),
                                 ("Microscope", 3.0, y1 - 0.3, 0.98, 10), ("Food", -3.6, y0 + 0.3, 0, 180), ("TrashBag", 3.7, y1 - 0.4, 0, 0)):
            small(m, name, x, y, z, t, 0.6 if name in ("Notepads",) else 0.7 if name == "Binders" else 1)
        hang(m, "WallClock", -1.75, y1 - 0.4, 2.75, 0, 1.3)
        hang(m, "Telephone", x1 - 0.05, 6.1, 1.5, -90)
        printed(m, facing(x1, 5.1, -90), 0, 1.9, "siren", 0.7, 1)
        printed(m, facing(1.7, y1), 0, 1.85, "visit", 0.65)
        above(m, "CeilingFan", 4.3, -1.6, H - 0.02)
        R = right_wall(x1, y1 - 0.6)
        m.fbox(R, 1.9, 8.2, 1.2, 2.3, 0, 0.03, m.jit(WALNUT))
        mirror(m, R, 2.0, 8.1, 1.28, 2.22, 0.999, 0.005, 0.001, 0.495)
        shelves(m, R, 2.0, 8.1, (0.95,), 0.34, WALNUT, (rgb("26332F"), ENAMEL, MUSTARD, RED))
        # The dispensary, behind its counter.
        counter(m, -5.6, 1.4, 2.7, 3.3, 1.15, WALNUT, ENAMEL)
        till(m, 0.6, 3.0, 1.17, 0)
        shelves(m, Frame((x0, y1, 0), (1, 0, 0)), 0.3, 1.9, (0.4, 0.8, 1.2, 1.6, 2.0), 0.3, WALNUT, pills)
        shelves(m, Frame((x0, y1, 0), (1, 0, 0)), 3.7, 7.2, (0.4, 0.8, 1.2, 1.6, 2.0, 2.4), 0.3, WALNUT, pills)
        m.text(Frame((-5.6, 2.7, 0), (1, 0, 0)), "PRESCRIPTIONS", 3.5, 0.72, 0.26, 0.02, CREAM)
        thing(m, "MedicalBox", -3.0, 3.0, 1.17, 14)
        for x, y, on, bad in ((-2.0, -2.6, True, False), (-2.0, 1.4, False, False), (3.0, -1.6, True, True), (-2.6, 4.8, True, False)):
            tube(m, x, y, H, on=on, bad=bad, strength=4.5)
        loot(m, "Bandage", -3.7, 3.0, 1.17, 0)
        loot(m, "Bandage", -0.6, 2.95, 1.17, 50)
    papered(m, [(x0, x1, y0, y1, F0, F0 + H, Walls(STUCCO, rgb("A9C4B0"), below=TILES, under=rgb("D6D2C0"), rail=1.2, strip=rgb("5A2F2C"), crown=CREAM))])
    awning(m, f, 0.5, W - 0.5, 2.84, rgb("8C3A34"))
    return m.finish(sag=0, dirt_most=0.45), 22.0, 3.4


def front_of(name, seed, build):
    """A house one cannot get into: walls, a dark core and what hangs on it."""
    def make():
        m = Model(name, seed)
        return build(m)
    return make


def _bank(m):
    """Pell Savings and Loan. It closed the week the lake began to fall."""
    W, D, H = 17.9, 12.7, 4.6
    stone = rgb("B0A792")
    x, y = W / 2, D / 2
    m.core(-x, x, -y, y, 0, H + 2.2, inset=0.05)
    faces = [(Frame((-x, -y, 0), (1, 0, 0)), W), (Frame((x, -y, 0), (0, 1, 0)), D), (Frame((x, y, 0), (-1, 0, 0)), W), (Frame((-x, y, 0), (0, -1, 0)), D)]
    for F, L in faces:
        for z0, z1, d in ((-0.6, 0.9, 0.08), (0.9, H + 2.2, 0.0)):
            sheet(m, F, L, z0, z1, stone, (), CONCRETE, d, 1.5, 0.05)
        with m.made_of(CONCRETE):
            m.fbox(F, -0.1, L + 0.1, H + 0.5, H + 0.75, 0, 0.3, m.jit(CEMENT))
            m.fbox(F, -0.1, L + 0.1, H + 2.2, H + 2.4, -0.3, 0.12, m.jit(CEMENT))
    f = faces[0][0]
    for a in (2.6, 6.0, W - 6.0, W - 2.6):
        for z0, z1, r in ((0.5, 0.75, 0.46), (0.75, H, 0.36), (H, H + 0.25, 0.44)):
            with m.made_of(CONCRETE):
                m.tube([f.pt(a, z0, 0.62), f.pt(a, z1, 0.62)], [r, r * (0.88 if z1 == H else 1)], m.jit(stone, 0.04), 16)
    with m.made_of(CONCRETE):
        m.fbox(f, 1.6, W - 1.6, H + 0.2, H + 1.0, 0, 1.2, m.jit(stone))
        for i in range(3):
            m.fbox(f, 1.6 - i * 0.3, W - 1.6 + i * 0.3, -0.4, 0.5 - i * 0.16, 0, 1.2 + i * 0.32, m.jit(CEMENT))
    m.text(f, "PELL SAVINGS & LOAN", W / 2, H + 0.6, 0.46, 1.205, rgb("4A463E"))
    m.door(f, W / 2, 0.5, WALNUT, CEMENT, 1.9, 2.7, pane=False)
    boarded(m, f, W / 2, 1.8, 1.7, 2.2, CEMENT)
    poster(m, Frame(f.pt(0, 0, 0.14), f.u), W / 2 + 0.2, 1.9, ("CLOSED", "SEPT 30"), CREAM, RED, 0.7, 0.8)
    for a in (4.3, W - 4.3):
        m.window(f, a, 2.4, 1.5, 2.6, CEMENT, False, (2, 3), 0.0)
        for i in range(6):
            m.tube([f.pt(a - 0.62 + i * 0.25, 1.1, 0.08), f.pt(a - 0.62 + i * 0.25, 3.7, 0.08)], 0.014, BLACK, 5)
    r = faces[1][0]
    for a in (3.4, 9.0):
        m.window(r, a, 2.4, 1.4, 2.4, CEMENT, False, (1, 2), 0.0)
        m.window(Frame(faces[3][0].o, faces[3][0].u), a, 2.4, 1.4, 2.4, CEMENT, False, (1, 2), 0.0)
    disc(m, f, W / 2, H + 1.62, 0.46, 0.05, m.jit(ENAMEL), 20)  # its clock stopped at 9:40
    bar(m, f, W / 2, H + 1.62, W / 2 - 0.2, H + 1.42, 0.035, 0.05, 0.065, BLACK)
    bar(m, f, W / 2, H + 1.62, W / 2 - 0.33, H + 1.74, 0.03, 0.05, 0.07, BLACK)
    lamp(m, 0, -D / 2 - 2.2, 3.4, "lamp", 3, 7, True)
    floor(m, -x + 0.2, x - 0.2, -y + 0.2, y - 0.2, H + 2.24, mix(TAR, STONE, 0.3), tile=1.6, kind=CONCRETE)
    return m.finish(sag=0), 27.0, 3.6


def _hotel(m):
    """Four storeys and one guest."""
    W, D = 14.9, 14.7
    x, y, H = W / 2, D / 2, 3.6
    brick = rgb("70443A")
    m.core(-x, x, -y, y, 0, H + 9.6, inset=0.05)
    faces = [(Frame((-x, -y, 0), (1, 0, 0)), W), (Frame((x, -y, 0), (0, 1, 0)), D), (Frame((x, y, 0), (-1, 0, 0)), W), (Frame((-x, y, 0), (0, -1, 0)), D)]
    for F, L in faces:
        sheet(m, F, L, -0.6, H, CEMENT, (), CONCRETE, 0.03, 1.5, 0.05)
    f = faces[0][0]
    lit = {("f", 1)}
    for i in range(3):
        upper(m, W, D, H + i * 3.2, 3.2, brick, front=(1.7, 4.4, 7.45, 10.5, 13.2), back=(3, 7.4, 12), sides=(3.0, 7.3, 11.6), lit={("f", (1, 9, 3)[i]), ("r", (9, 1, 9)[i])}, parapet=0.9 if i == 2 else 0.0, blind={("f", (0, 2, 4)[i]), ("f", (3, 4, 0)[i]), ("b", i)}, trim=CEMENT, arch=i == 2)
    cornice(m, Frame(f.pt(0, H + 9.6, 0), f.u), W, 0.35, CEMENT, 0.5, 0.55)
    for a in (2.6, 12.3):
        m.window(f, a, 1.75, 2.8, 2.0, WALNUT, False, (2, 0), 0.0)
        m.fbox(f, a - 1.35, a + 1.35, 1.4, 2.7, 0.006, 0.014, m.jit(CREAM, 0.08))
    m.door(f, 7.45, 0.05, WALNUT, WALNUT, 1.7, 2.4, pane=False)
    m.fbox(f, 5.2, 9.7, 2.75, 2.95, 0, 1.9, m.jit(WALNUT))  # a canopy
    for a in (5.35, 9.55):
        m.tube([f.pt(a, 2.95, 1.8), f.pt(a, 4.2, 0.05)], 0.015, BLACK, 5)
    m.text(Frame(f.pt(0, 0, 1.9), f.u), "HOTEL PELL", 7.45, 2.85, 0.2, 0.004, MUSTARD)
    m.box((-x + 1.0, -y - 0.75, 8.2), (0.32, 1.2, 5.6), m.jit(NAVY))
    for s in (-1, 1):
        stacked(m, Frame((-x + 1.0 + s * 0.16, -y - 0.75 - s * 0.6, 0), (0, s, 0)), "HOTEL", 0.6, 10.2, 0.92, 0.02, NEON_BLUE, 1.02, dead=(3,))
    lamp(m, -x + 1.0, -y - 1.9, 8.2, "blue", 7, 11, True)
    lamp(m, 0, -y - 1.4, 2.4, "lamp", 4, 6)
    fire_escape(m, faces[2][0], 5.2, H + 0.6, 3, 3.2)
    drain(m, faces[1][0], 1.4, 0, 12.6)
    return m.finish(sag=0), 34.0, 6.0


# ---- on the pavement ----

def traffic_light():
    """After ten at night it only blinks. It has blinked by day as well since September."""
    m = Model("TrafficLight", 449)
    m.tube([(0, 0, -0.3), (0, 0, 5.6)], [0.11, 0.08], m.jit(SLATE), 10)
    m.tube([(0, 0, 0), (0, 0, 0.35)], 0.17, m.jit(SLATE), 10)
    m.tube([(0, 0, 5.35), (2.2, 0, 5.85), (5.4, 0, 5.95)], [0.07, 0.06, 0.045], m.jit(SLATE), 8)
    m.tube([(5.2, 0, 5.95), (5.2, 0, 5.6)], 0.03, m.jit(SLATE), 6)
    m.box((5.2, 0, 5.05), (0.34, 0.34, 1.08), m.jit(MUSTARD, 0.05))
    for s in (-1, 1):
        for F in (Frame((5.2 - s * 0.17, -s * 0.17, 0), (s, 0, 0)), Frame((5.2 + s * 0.17, -s * 0.17, 0), (0, s, 0))):
            for z, c in ((5.38, rgb("3A1512")), (5.05, rgb("FFA030")), (4.72, rgb("12301E"))):
                disc(m, F, 0.17, z, 0.115, 0.012, c if z == 5.05 else m.jit(c), 14, mat=GLASS)
                m.tube([F.pt(0.17, z + 0.02, 0.0), F.pt(0.17, z + 0.02, 0.17)], 0.13, m.jit(BLACK), 10, caps=False)
    note(m, "blinks", (5.2, 0, 5.05))
    return m.finish(sag=0), 9.0, 3.4


def parking_meter():
    m = Model("ParkingMeter", 457)
    m.tube([(0, 0, -0.2), (0, 0, 1.08)], 0.032, m.jit(STEEL), 8)
    m.box((0, 0, 1.22), (0.17, 0.12, 0.28), m.jit(SLATE))
    m.tube([(0, -0.06, 1.36), (0, 0.06, 1.36)], 0.085, m.jit(SLATE), 12)
    F = Frame((-0.085, -0.06, 0), (1, 0, 0))
    disc(m, F, 0.085, 1.36, 0.066, 0.004, ENAMEL, 12)
    m.fbox(F, 0.03, 0.14, 1.32, 1.36, 0.004, 0.008, m.jit(RED))
    return m.finish(sag=0), 2.6, 0.8


def news_box():
    m = Model("NewsBox", 461)
    for sx in (-0.2, 0.2):
        for sy in (-0.16, 0.16):
            m.box((sx, sy, 0.2), (0.04, 0.04, 0.4), m.jit(STEEL))
    m.box((0, 0, 0.75), (0.5, 0.42, 0.72), m.jit(RED, 0.05))
    m.box((0, 0.02, 1.15), (0.5, 0.36, 0.1), m.jit(RED, 0.05), taper=0.9)
    F = Frame((-0.25, -0.21, 0), (1, 0, 0))
    m.fbox(F, 0.05, 0.45, 0.62, 1.04, 0, 0.012, m.jit(CREAM))
    m.text(F, "VALLEY NEWS", 0.25, 0.98, 0.052, 0.014, BLACK, thick=0.001)
    for i in range(5):
        m.fbox(F, 0.08, 0.42 - 0.05 * (i % 2), 0.67 + i * 0.045, 0.685 + i * 0.045, 0.012, 0.014, m.jit(CEMENT))
    m.fbox(F, 0.08, 0.42, 0.905, 0.945, 0.012, 0.0145, BLACK)
    m.fbox(F, 0.05, 0.45, 0.44, 0.56, 0, 0.012, m.jit(ENAMEL))
    m.text(F, "25 CENTS", 0.25, 0.5, 0.06, 0.014, RED, thick=0.001)
    return m.finish(sag=0), 2.8, 0.7


def telephone():
    m = Model("PhoneBox", 463)
    booth(m)
    lamp(m, 0, -0.2, 1.95, "tube", 3, 4.5)
    return m.finish(sag=0), 5.0, 1.2


def bandstand():
    """On the green. They played here on the Fourth of July, and the night before the water came."""
    m = Model("Bandstand", 467)
    R, n = 3.6, 8
    pts = [(R * math.cos(math.pi / n + 2 * math.pi * i / n), R * math.sin(math.pi / n + 2 * math.pi * i / n)) for i in range(n)]
    with m.made_of(BARE):
        m.poly([(x, y, 0.7) for x, y in pts], m.jit(DRY))
        for i in range(-16, 17):
            y = i * 0.21
            half = min(R * math.cos(math.pi / n), 99)
            if abs(y) < half - 0.05:
                w = min(half, R * math.cos(math.pi / n) * 1.0 + 0.0, (R * (1 + 0.0)) * math.sqrt(max(0.01, 1 - (y / (R * 1.0)) ** 2)))
                m.box((0, y, 0.72), (2 * min(w, half), 0.2, 0.03), m.jit(DRY, 0.14))
    for i, (p, q) in enumerate(zip(pts, pts[1:] + pts[:1])):
        a, b = Vector((*p, 0)), Vector((*q, 0))
        F = Frame(a, b - a)
        L = (b - a).length
        for k in range(12):
            with m.made_of(WOOD):
                m.fbox(F, L * k / 12 + 0.01, L * (k + 1) / 12 - 0.02, 0, 0.68, -0.05, 0, m.jit(BONE, 0.08))
        m.box((*p, 1.95), (0.14, 0.14, 2.6), m.jit(BONE, 0.05))
        gate = i == 5
        if not gate:
            for z in (0.92, 1.55):
                m.fbox(F, 0, L, z, z + 0.07, -0.05, 0.03, m.jit(BONE, 0.05))
            for k in range(14):
                m.fbox(F, L * (k + 0.5) / 14 - 0.015, L * (k + 0.5) / 14 + 0.015, 0.95, 1.56, -0.03, 0.0, m.jit(BONE, 0.08))
        else:
            crossing_steps(m, F, L / 2, L - 0.3, 0.7, 3, DRY)
        m.fbox(F, 0, L, 3.05, 3.3, -0.07, 0.05, m.jit(BONE, 0.05))
        e0, e1 = a * 1.12 + Vector((0, 0, 3.24)), b * 1.12 + Vector((0, 0, 3.24))
        m.slope(e0, e1, Vector((0, 0, 4.95)) + a * 0.03, Vector((0, 0, 4.95)) + b * 0.03, SAGE, missing=0.03)
    m.tube([(0, 0, 4.9), (0, 0, 5.3), (0, 0, 5.7)], [0.12, 0.05, 0.01], m.jit(BONE), 8)
    bulb(m, 0, 0, 3.6, 0.4, strength=6, reach=8, bad=True)
    return m.finish(sag=0.02), 13.0, 2.2


MODELS = {**LEAVES, "Hardware": hardware, "Records": records, "Cinema": cinema, "Arcade": arcade, "Launderette": launderette, "Authority": authority, "Drugstore": drugstore,
          "Bank": front_of("Bank", 471, _bank), "HotelPell": front_of("HotelPell", 479, _hotel), "TrafficLight": traffic_light, "ParkingMeter": parking_meter,
          "NewsBox": news_box, "PhoneBox": telephone, "Bandstand": bandstand}
