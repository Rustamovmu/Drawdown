"""Everything beyond Main Street: houses, the church, the hospital, the motel, the fair, the farm, the sawmill, the camp, the graves and what is inside the dam.

The middle of each building is the middle of its plot (Land.cs), and its front is at -Y.
"""
from places_kit import *  # noqa: F401,F403


# ---- houses with somebody's life in them ----

PALE, OCHRE, MOSS, DUSK = rgb("D8D0BC"), rgb("B79A5E"), rgb("77805E"), rgb("6C7C88")
# Who lives here: a girl with a cassette player, two old people, somebody who talks to other radios at night, a teacher, a farmer.
LIVING = [Walls(FLOWERS, below=WOOD, under=WALNUT, strip=WALNUT, crown=BONE), Walls(DAMASK, below=WOOD, under=rgb("4A3424"), strip=rgb("4A3424"), crown=BONE), Walls(CIRCLES, crown=BONE),
          Walls(STRIPES, below=WOOD, under=PALE, strip=PALE, crown=PALE), Walls(FLOWERS, rgb("D8C8A8"), crown=DRY)]
KITCHENS = [Walls(CIRCLES, below=TILES, under=CREAM, rail=1.25, strip=BONE), Walls(STRIPES, below=TILES, under=MINT, rail=1.25, strip=BONE), Walls(STUCCO, OCHRE, below=TILES, under=CREAM, rail=1.25, strip=BONE),
            Walls(FLOWERS, below=TILES, under=ENAMEL, rail=1.25, strip=BONE), Walls(STUCCO, PALE, below=WOOD, under=SAGE, rail=1.1, strip=SAGE)]
BEDROOMS = [Walls(STRIPES, crown=BONE), Walls(FLOWERS, crown=BONE), Walls(STUCCO, DUSK, crown=BONE), Walls(DAMASK, crown=PALE), Walls(STRIPES, rgb("E0D0B0"), crown=DRY)]
SPARE = [Walls(STUCCO, rgb("8E6A78"), crown=BONE), Walls(STRIPES, crown=BONE), Walls(WOOD, PINE, below=WOOD, under=PINE, rail=2.7), Walls(STUCCO, MOSS, crown=PALE), Walls(STUCCO, PALE, crown=DRY)]


def lived_in(m, k, px, s, y0, y1, lit):
    """The furniture of a family house, measured from the middle of its plot; `px` turns the plan round for the houses that are built the other way."""
    put = lambda name, x, y, turn=0.0, size=1.0, z=0.0: fit(m, name, px(x), y, z, turn * s, size)  # noqa: E731
    lay_ = lambda name, x, y, z, turn=0.0, size=1.0: small(m, name, px(x), y, z, turn * s, size)  # noqa: E731
    wall = lambda name, x, y, z, turn=0.0, size=1.0: hang(m, name, px(x), y, z, turn * s, size)  # noqa: E731
    print_ = lambda x, y, z, turn, which, w=0.56, tilt=0.0: printed(m, facing(px(x), y, turn * s), 0, z, which, w, tilt)  # noqa: E731
    fill = lambda x, y, turn, levels, wide, what, back=0.1: filled(m, px(x), y, turn * s, levels, wide, what, back)  # noqa: E731
    span = lambda a, b: (min(px(a), px(b)), max(px(a), px(b)))  # noqa: E731
    x0 = -4.83

    # ---- living room ----
    woven(m, (RUG_RED, RUG_BROWN, RUG_BLUE, RUG_BROWN, RUG_RED)[k], px(-2.6), -0.65, 2.1, 3.1, 90)
    put(("FlowerSofa", "LeatherSofa", "FlowerSofa", "LeatherSofa", "FlowerSofa")[k], -2.6, 0.9)
    put("LowTable", -2.6, -0.2)
    put("LowCabinet", -2.5, y0 + 0.24, 180, 1.3)
    thing(m, "Television", px(-2.5), y0 + 0.31, 0.532, 180)
    put(("LoungeChair", "GreenChair", "BlackChair", "Armchair", "RockingChair")[k], -4.15, -1.72, 128)
    floor_lamp(m, px(-4.5), 0.78, lit, 3.0, 6.0)
    thing(m, "SideTable", px(-1.2), 0.86)
    wall("Telephone", 0.83, 0.3, 1.45, -90)
    wall("OldTown", -3.95, 2.38, 1.6)
    wall("Landscape", -0.65, 2.38, 1.65)
    put("Plant1" if k % 2 else "Plant2", -4.4, 2.0)
    lay_(("Pillows", "TeaSet", "Binders", "Chess", "Bowl")[k], -2.5, -0.2, 0.41, 0, (0.6, 1, 0.9, 0.8, 1)[k])
    lay_("Photo2", -2.0, y0 + 0.24, 0.54, 190)
    if k in (1, 3):
        put("TallClock", 0.58, 1.5, -90)
        lay_("Basket", 0.45, 0.75, 0.0, 20)
    else:
        put("Bookshelf", 0.54, 1.5, -90)
        fill(0.54, 1.5, -90, (0.11, 0.39, 0.67, 0.96, 1.28, 1.66), 1.2, BOOKS)
    print_(-4.82, 1.25, 1.65, 90, "pikes", 0.5) if k == 2 else wall("Photo1", x0 + 0.05, 1.3, 1.6, 90)

    # ---- kitchen ----
    laid(m, CHECKED, *span(x0 - 0.01, 0.9), 2.55, y1 + 0.01)
    with at(m, px(-3.53), y1 - 0.33, 0):
        counter(m, -1.2, 1.2, -0.3, 0.3, 0.9, (SAGE, CREAM, TEAL, ENAMEL, DRY)[k], ENAMEL)
    shelves(m, facing(px(-3.53), y1, 0), -1.1, -0.62, (1.62, 1.98), 0.26, (SAGE, CREAM, TEAL, ENAMEL, DRY)[k])
    shelves(m, facing(px(-3.53), y1, 0), 0.66, 1.14, (1.62, 1.98), 0.26, (SAGE, CREAM, TEAL, ENAMEL, DRY)[k])
    lay_("Sink", -3.5, y1 - 0.33, 0.95)
    lay_("Microwave", -4.36, y1 - 0.27, 0.95)
    lay_("CuttingBoard", -2.62, y1 - 0.48, 0.95, 6)
    lay_("Food", -2.62, y1 - 0.16, 0.95, -3)
    lay_("Croissant", -2.6, y1 - 0.48, 1.0, 30)
    put("Fridge", x0 + 0.41, 3.12, 90)
    put("BlueDresser" if k in (0, 2, 4) else "WhiteCabinet", x0 + 0.33, 3.97, 90)
    lay_("Bowl", x0 + 0.47, 3.82, 0.97)
    lay_("Vase1", x0 + 0.45, 4.14, 0.97)
    put("Stove", x0 + 0.37, 4.7, 90)
    lay_("Pot", x0 + 0.3, 4.57, 0.9, 60)
    lay_("Kettle", x0 + 0.33, 4.84, 0.9, 110)
    thing(m, "RoundTable", px(-1.35), 3.68)
    for t, dx, dy in ((100, -0.72, 0.05), (-80, 0.72, -0.08)):  # not between the table and the walls: that is the way through
        thing(m, "Chair", px(-1.35) + dx, 3.68 + dy, 0, t)
    lay_(("Cake", "Vase2", "Apple", "Buns", "Vase2")[k], -1.3, 3.71, 0.79)
    lay_("Apple", -1.6, 3.53, 0.79)
    wall("WallClock", 0.83, 4.9, 2.0, -90)
    wall("Landscape", -1.6, 2.6, 1.7, 180)
    wall("Pan", x0 + 0.05, 4.7, 1.6, 90) if False else None
    put("TrashBag", 0.55, 2.85, 30)
    put("Broom", 0.58, 5.0, 70)

    # ---- bedroom ----
    if k in (0, 2, 4):
        laid(m, CARPET, *span(1.0, 4.84), 1.45, y1 + 0.01)
    woven(m, (RUG_BLUE, RUG_RED, RUG_BROWN, RUG_BLUE, RUG_BROWN)[k], px(2.15), 3.55, 1.2, 1.8, z=0.03)
    put("Bed", 3.9, 2.52, 180)
    thing(m, "Nightstand", px(2.8), 1.72, 0, 180)
    table_lamp(m, px(2.65), 1.66, 0.7, on=False)
    lay_("AlarmClock", 2.8, 1.85, 0.7, 170)
    thing(m, "DisplayShelves", px(1.9), 1.72, 0, 180)
    fill(1.9, 1.72, 180, (0.05, 0.41, 0.79, 1.16), 0.95, BOOKS[:6], 0.05)
    put("Wardrobe", 1.74, y1 - 0.48, 0, 0.9)
    lay_("Suitcase2", 1.74, y1 - 0.5, 1.84, 4)
    put("Commode", 4.54, 4.95, -90)
    lay_("Photo1", 4.55, 4.72, 1.03, -80)
    lay_(("OilLamp", "MantelClock", "Cactus", "Candles", "OilLamp")[k], 4.55, 5.2, 1.03, -95)
    wall("Mirror", 4.78, 4.95, 1.72, -90)
    wall(("Landscape", "OldTown", "Landscape", "OldTown", "Landscape")[k], 3.9, 1.52, 2.05, 180)

    # ---- the room at the front ----
    if k in (0, 2):
        laid(m, CARPET, *span(1.0, 4.84), y0 - 0.01, 1.35)
    if k < 4:
        thing(m, "Desk", px(3.5), y0 + 0.44, 0, 180, 0.86)
        put(("SchoolChair", "DiningChair", "WorkStool", "BlackChair")[k], 3.4, y0 + (1.15 if k < 3 else 1.4))
        put("Bookshelf", 4.53, -0.42, -90)
        fill(4.53, -0.42, -90, (0.11, 0.39, 0.67, 0.96, 1.28, 1.66), 1.2, BOOKS)
        table_lamp(m, px(4.1), y0 + 0.3, 0.68, on=False)
    if k in (0, 2):
        thing(m, "DayBed", px(3.2), 0.85)
        thing(m, "Carton", px(1.6), 0.7, 0, 30)
    if k == 0:
        lay_("Boombox", 3.2, y0 + 0.36, 0.69, 176)
        lay_("TapePlayer", 3.75, y0 + 0.5, 0.69, 150)
        lay_("Ukulele", 1.25, 1.1, 0.0, 20)
        lay_("Football", 2.1, -1.7, 0.0)
        for x, y, z, t, which, tilt in ((3.0, 1.33, 1.75, 0, "glass harbor", -2), (3.75, 1.33, 1.68, 0, "deep six", 3), (1.02, 0.35, 1.6, 90, "siren", 0), (4.82, 0.85, 1.7, -90, "fair", -3)):
            print_(x, y, z, t, which, 0.55, tilt)
    elif k == 1:
        put("GlassCabinet", 3.0, 1.0)
        for name, x in (("Candles", 2.6), ("Photo2", 3.0), ("Vase2", 3.35)):
            lay_(name, x, 0.83, 0.85)
        put("RockingChair", 2.2, -1.5, 150)
        woven(m, RUG_BLUE, px(2.6), -0.35, 1.5, 2.2, 90)
        wall("Landscape", 1.06, 0.5, 1.6, 90)
        lay_("Binders", 3.3, y0 + 0.4, 0.69, 170)
    elif k == 2:
        lay_("RadioSet", 3.3, y0 + 0.38, 0.69, 180)
        lay_("Notepads", 3.85, y0 + 0.52, 0.69, 100, 0.6)
        lay_("Toolbox", 1.4, -2.05, 0.0, 170)
        put("Crate", 2.0, -2.1, 180)
        print_(1.02, 0.45, 1.6, 90, "radio", 0.6)
        print_(3.2, 1.33, 1.7, 0, "visit", 0.6, 1)
    elif k == 3:
        lay_("Microscope", 3.0, y0 + 0.4, 0.69, 160)
        lay_("Bust", 3.45, y0 + 0.3, 0.69, 180)
        lay_("Notepads", 3.65, y0 + 0.55, 0.69, 88, 0.6)
        put("CardDrawers", 2.6, 0.88)
        lay_("Chess", 2.4, 0.86, 0.92, 8)
        lay_("Books", 3.0, 1.0, 0.92, 3)
        put("Chalkboard", 4.05, 0.72, -35)
        wall("Postcards", 2.6, 1.3, 1.6)
    else:
        for name, x, y, t in (("SeedBags", 3.9, 0.7, -12), ("Barrel", 4.4, -0.6, 0), ("Chest", 2.1, 1.08, 0), ("Rack", 4.5, -1.7, -90), ("Commode", 3.0, y0 + 0.28, 180), ("PlasticCrate", 2.9, 0.95, 10), ("WoodStool", 2.0, -1.9, 20)):
            put(name, x, y, t)
        fill(4.5, -1.7, -90, (0.43, 0.92, 1.41), 0.8, (("Jerrycan", 0.36), ("Pot", 0.28), ("Lantern", 0.24), ("Bowl", 0.24), ("Food", 0.54)), 0.0)
        lay_("PlasticCrate", 2.92, 0.95, 0.26, 4)
        lay_("Basket", 2.1, 1.06, 0.36, -5)
        lay_("OilLamp", 3.0, y0 + 0.28, 1.03, 0)
        print_(1.02, 0.45, 1.6, 90, "fair", 0.55, -2)


def family_house(name, seed, colour, trim, roofing, blanket, mirror=False, front_locked=False, lit=True, open_at="bedroom", W=10.0, D=8.4):
    """Four rooms and a porch. When the door is locked there is always a window somebody forgot."""
    def make():
        m = Model(name, seed)
        B, H, cy, rise = 0.46, 2.7, 1.6, 2.7
        h = House(m, W, D, B, H, 0, cy)
        X = (lambda v: W - v) if mirror else (lambda v: v)
        s = -1 if mirror else 1
        left, right = ("right", "left") if mirror else ("left", "right")
        Y = lambda side, y: y - h.y0 if side == "right" else h.y1 - y  # noqa: E731
        way_in(h, "front", X(5.0), "DoorWhite", trim, locked=front_locked)
        way_in(h, "back", W - X(3.6), "DoorWhite", trim, locked=not front_locked and seed % 2 == 0)
        crossing_steps(m, h.out["back"], W - X(3.6), 1.4, B, 2, DRY)
        sash(h, "front", X(2.4), 0.85, 1.5, 1.45, trim, curtain=0.24)
        sash(h, "front", X(7.9), 0.85, 1.1, 1.45, trim, curtain=0.3)
        sash(h, "back", W - X(1.5), 1.05, 1.0, 1.15, trim)
        sash(h, "back", W - X(7.9), 0.85, 1.1, 1.45, trim, up=open_at == "bedroom", curtain=0.2)
        sash(h, left, Y(left, cy - 2.0), 0.85, 1.1, 1.45, trim, up=open_at == "living", curtain=0.25)
        sash(h, right, Y(right, cy + 2.2), 0.85, 1.0, 1.45, trim, curtain=0.4)
        h.walls("clapboard", colour, PLASTER, trim=trim, rise=rise, lined=STUCCO)
        h.room(wood=PINE, ceiling=CREAM)
        roof(m, W, D, 0, 0.001, TAR) if False else None
        with at(m, 0, cy, 0):
            m.gable_roof(W, D, B + H, rise, roofing, trim, missing=0.02)
        m.chimney(s * -(W / 2 - 1.1), cy + 1.0, B + H + 0.8, B + H + rise + 0.8)
        porch(m, -W / 2 + 0.3, W / 2 - 0.3, h.y0 - 1.9, h.y0, B, 2.75, trim, roofing, X(5.0) - W / 2)
        crossing_steps(m, Frame((-W / 2, h.y0 - 1.9, 0), (1, 0, 0)), X(5.0), 1.4, B, 2, DRY)
        x0, x1, y0, y1 = h.x0 + T, h.x1 - T, h.y0 + T, h.y1 - T
        px = lambda v: s * v  # noqa: E731
        paper, paper2 = m.rng.choice((rgb("A89C78"), rgb("8E9C8A"), rgb("B09080"))), m.rng.choice((rgb("9AA0A8"), rgb("B8A088"), rgb("A8A078")))
        # The hall wall, and one across each half of the house.
        a, b = ((px(0.95), y0), (px(0.95), y1))
        doors = [(1.5, 0.96, 2.08, "DoorWood"), (6.2, 0.96, 2.08, "DoorWood")]
        inner(m, a, b, B, H, paper2, doors, trim=trim)
        left_x = (x0, px(0.89)) if s > 0 else (px(0.89), x1)
        inner(m, (left_x[0], cy + 0.9), (left_x[1], cy + 0.9), B, H, paper, [((1.6 if s > 0 else left_x[1] - left_x[0] - 1.6) + 1.0 * s, 1.5, 2.15, None)], trim=trim)
        right_x = (px(1.01), x1) if s > 0 else (x0, px(1.01))
        inner(m, (right_x[0], cy - 0.2), (right_x[1], cy - 0.2), B, H, paper2, (), trim=trim)
        with at(m, 0, 0, B):
            lived_in(m, min(seed - 485, 4), px, s, y0, y1, lit)
            bulb(m, px(-2.4), cy - 1.8, H, 0.5, on=lit, strength=4.5, reach=7, colour=CREAM)
            bulb(m, px(-1.5), cy + 2.4, H, 0.4, on=lit and seed % 2 == 1, strength=3.5, reach=5.5, colour=SAGE, bad=True)
            bulb(m, px(3.2), cy + 2.0, H, 0.4, on=not lit, strength=2.5, reach=5, bad=True)
            loot(m, ("Bandage", "Shells", "Knife", "Cartridges")[seed % 4], px(-1.2), 0.76, 0.58, 20)
            loot(m, ("Cartridges", "Bandage", "Bandage", "Hammer")[seed % 4], px(2.95), 1.76, 0.72, 60)
        yard_things(m, px(6.4), cy + 3.0) if seed % 3 else None
        k = min(seed - 485, 4)
        wide = lambda a, b: (min(px(a), px(b)), max(px(a), px(b)))  # noqa: E731
        papered(m, [(*wide(-W / 2 + T, 0.89), y0, cy + 0.84, B, B + H, LIVING[k]), (*wide(-W / 2 + T, 0.89), cy + 0.96, y1, B, B + H, KITCHENS[k]),
                    (*wide(1.01, W / 2 - T), cy - 0.14, y1, B, B + H, BEDROOMS[k]), (*wide(1.01, W / 2 - T), y0, cy - 0.26, B, B + H, SPARE[k])])
        return m.finish(sag=0.0, dirt_most=0.6), 21.0, 2.6
    return make


def lancet_open(h, side, a, z, w, high, trim):
    """A pointed church window: glass below, coloured panes above."""
    glazed(h, side, a, z, w, high, trim, (1, 3))
    m, F = h.m, h.out[side]
    flat(m, F, [(a - w / 2 - 0.09, z + high + 0.1), (a + w / 2 + 0.09, z + high + 0.1), (a, z + high + 0.95)], 0.045, m.jit(trim))
    flat(m, F, [(a - w / 2 + 0.06, z + high + 0.16), (a + w / 2 - 0.06, z + high + 0.16), (a, z + high + 0.78)], 0.05, m.jit(rgb("3E5068")), GLASS)


def church():
    """St. Brendan's, moved up from the valley board by board in 1953. The bell stayed behind."""
    m = Model("Church", 503)
    W, D, B, H, cy, rise = 10.6, 19.0, 0.5, 4.8, 2.4, 4.4
    h = House(m, W, D, B, H, 0, cy)
    way_in(h, "front", W / 2, "DoorWood", BONE, 1.04, 2.2, double=True)
    for y in (-4.6, -1.2, 2.2, 5.6, 9.0):
        lancet_open(h, "left", h.y1 - y, 1.3, 1.0, 2.3, BONE)
        if y != 9.0:
            lancet_open(h, "right", y - h.y0, 1.3, 1.0, 2.3, BONE)
    way_in(h, "right", 16.4, "DoorWhite", BONE, locked=False)
    crossing_steps(m, h.out["right"], 16.4, 1.4, B, 2, CEMENT)
    h.walls("clapboard", BONE, PLASTER, trim=BONE, rise=rise, ridge="y", lined=STUCCO)
    h.room(wood=WALNUT, ceiling=CREAM)
    with at(m, 0, cy, 0, math.pi / 2):
        m.gable_roof(D, W, B + H, rise, SLATE, BONE, missing=0.015)
    # The tower stands astride the front door, and one walks in underneath it.
    tw, ty, top = 3.4, h.y0 - 1.75, 11.0
    for s in (-1, 1):
        for F, L in ((Frame((s * tw / 2, ty - s * tw / 2, B), (0, s, 0)), tw), (Frame((s * tw / 2 - s * 0.16, ty + s * tw / 2, B), (0, -s, 0)), tw)):
            m.clapboard(F, L, 3.4, BONE)
    G = Frame((-tw / 2, ty - tw / 2, B), (1, 0, 0))
    m.clapboard(G, tw, 3.4, BONE, [(0.62, tw - 0.62, 0, 2.75)])
    with m.made_of(WOOD):
        for a in (0.55, tw - 0.67):
            m.fbox(G, a, a + 0.12, 0, 2.75, -0.02, 0.08, m.jit(BONE))
        m.fbox(G, 0.5, tw - 0.5, 2.75, 2.9, -0.02, 0.1, m.jit(BONE))
    floor(m, -tw / 2, tw / 2, ty - tw / 2, h.y0 + 0.1, B - 0.01, CONC, kind=CONCRETE)
    m.box((0, ty, B - 0.4), (tw - 0.1, tw, 0.76), m.jit(CONC))
    floor(m, -tw / 2, tw / 2, ty - tw / 2, h.y0, B + 3.38, CREAM, down=True, kind=WOOD)
    m.core(-tw / 2, tw / 2, ty - tw / 2, ty + tw / 2, B + 3.4, top)
    for F in (G, Frame((tw / 2, ty - tw / 2, B), (0, 1, 0)), Frame((tw / 2, ty + tw / 2, B), (-1, 0, 0)), Frame((-tw / 2, ty + tw / 2, B), (0, -1, 0))):
        m.clapboard(Frame(F.pt(0, 3.4, 0), F.u), tw, top - B - 3.4, BONE)
        for i in range(8):  # louvres where the bell was
            m.fbox(F, 1.0, tw - 1.0, 8.3 + i * 0.2, 8.42 + i * 0.2, -0.05, 0.1, m.jit(SLATE), d1_top=0.02)
        m.fbox(F, 0.85, 1.0, 8.2, 10.0, 0, 0.12, m.jit(BONE))
        m.fbox(F, tw - 1.0, tw - 0.85, 8.2, 10.0, 0, 0.12, m.jit(BONE))
        m.fbox(F, -0.12, tw + 0.12, top - B, top - B + 0.24, 0, 0.16, m.jit(BONE))
        a, b, tip = F.pt(-0.18, top - B + 0.2, 0.18), F.pt(tw + 0.18, top - B + 0.2, 0.18), Vector((0, ty, top + 7.4))
        m.slope(a, b, tip + (a - tip) * 0.02, tip + (b - tip) * 0.02, SLATE, missing=0.01)
    m.tube([(0, ty, top + 7.2), (0, ty, top + 8.6)], 0.035, m.jit(MUSTARD), 6)
    m.box((0, ty, top + 8.15), (0.62, 0.05, 0.06), m.jit(MUSTARD))
    crossing_steps(m, G, tw / 2, 2.4, B, 2)
    with at(m, 0, 0, B):
        for i in range(9):
            y = -4.9 + i * 1.18
            for s in (-1, 1):
                with m.made_of(WOOD):
                    m.box((s * 2.75, y, 0.44), (3.5, 0.4, 0.05), m.jit(WALNUT))
                    m.box((s * 2.75, y - 0.22, 0.7), (3.5, 0.05, 0.62), m.jit(WALNUT), rot=(0.12, 0, 0))
                    for e in (s * 1.0, s * 4.5):
                        m.box((e, y - 0.04, 0.44), (0.06, 0.48, 0.88), m.jit(WALNUT))
        for i in range(4):
            woven(m, RUG_RED, 0, -5.3 + i * 3.12, 1.4, 3.1)
        for y in (-3.0, 0.5, 4.0):
            hang(m, "OldTown", -5.08, y, 1.95, 90)
            hang(m, "OldTown", 5.08, y, 1.95, -90)
        for x, y in ((-1.75, 10.15), (1.75, 10.15)):
            fit(m, "Candelabra", x, y, 0.3, 0, 1.7)
        for x in (-0.35, 0.35):
            small(m, "Candles", x, 10.2, 1.3)
        for x in (-1.05, 1.05):
            small(m, "Vase1", x, 10.1, 1.3)
        small(m, "Binders", 0, 9.9, 1.3, 0)
        for x, y, t in ((-2.7, 11.1, 20), (2.7, 11.1, -20)):
            fit(m, "GreenChair", x, y, 0.3, t)
        for x, y in ((-4.6, 11.2), (-4.6, 7.95)):
            fit(m, "Plant2", x, y, 0.3)
        for x, y in ((-3.4, -4.9), (2.0, -2.54), (3.6, 1.0), (-1.9, 3.36), (-2.9, -0.18)):
            small(m, "Binders", x, y, 0.48, 175, 0.55)
        fit(m, "TallTable", -1.7, -6.3)
        small(m, "Bowl", -1.7, -6.3, 0.77)
        fit(m, "Chest", 3.6, -6.6, 0, 180)
        small(m, "Candles", 3.5, -6.6, 0.36)
        fit(m, "TallClock", -4.4, -6.65, 0, 180)
        fit(m, "Bookshelf", 4.75, 6.6, 0, -90)
        filled(m, 4.75, 6.6, -90, (0.11, 0.39, 0.67, 0.96, 1.28), 1.2, BOOKS[:5])
        small(m, "Basket", 1.75, -6.3, 0.0, 15)
        m.box((-0.7, 9.6, 0.14), (W - 2 * T - 1.4, 4.2, 0.28), m.jit(WALNUT))  # not as far as the side door
        with m.made_of(WOOD):
            m.box((0, 10.1, 0.76), (2.3, 0.8, 0.96), m.jit(BONE))
        with m.made_of(CLOTH):
            m.box((0, 10.1, 1.26), (2.5, 0.92, 0.05), m.jit(ENAMEL))
        for s in (-1, 1):
            m.tube([(s * 0.8, 10.1, 1.28), (s * 0.8, 10.1, 1.62)], 0.028, m.jit(CREAM), 7)
            m.tube([(s * 0.8, 10.1, 1.62), (s * 0.8, 10.1, 1.68)], [0.014, 0.002], AMBER, 6, mat=GLOW)
        m.box((0, h.y1 - T - 0.06, 3.0), (0.16, 0.1, 2.5), m.jit(WALNUT))
        m.box((0, h.y1 - T - 0.06, 3.45), (1.4, 0.1, 0.16), m.jit(WALNUT))
        with at(m, -3.2, 8.6, 0.28, 0.4):  # the pulpit, with the last hymn still up beside it
            counter(m, -0.5, 0.5, -0.3, 0.3, 1.2, WALNUT, WALNUT)
        V = Frame((x_ := -W / 2 + T, h.y1 - T, 0), (1, 0, 0))
        m.fbox(V, 8.3, 9.2, 1.7, 2.9, 0, 0.04, m.jit(WALNUT))
        for i, n in enumerate(("114", "23", "10")):  # the twenty-third of October
            m.text(V, n, 8.75, 2.62 - i * 0.36, 0.3, 0.045, ENAMEL)
        for y in (-3.4, 1.6, 6.4):
            bulb(m, 0, y, H, 1.3, on=y != 1.6, strength=5, reach=9, colour=BLACK, bad=y == 6.4)
        lamp(m, 0, 9.6, 1.9, "lamp", 2.5, 4.5)
        loot(m, "Bandage", 1.6, 10.0, 0.3, 10)
        loot(m, "Shells", -4.2, 10.4, 0.3, 40)
    papered(m, [(-W / 2 + T, W / 2 - T, h.y0 + T, h.y1 - T, B, B + H, Walls(STUCCO, rgb("CFC6AE"), below=WOOD, under=WALNUT, rail=1.18, strip=WALNUT, crown=WALNUT))])
    return m.finish(sag=0.0, dirt_most=0.6), 34.0, 5.5


def iron_bed(m, x, y, turn=0.0, made=True):
    thing(m, "HospitalBed", x, y, 0, turn)
    if made:
        with at(m, x, y, 0, math.radians(turn)), m.made_of(CLOTH):
            m.box((0, 0, 0.56), (0.84, 1.86, 0.15), m.jit(ENAMEL, 0.05))
            m.box((0.02, -0.25, 0.645), (0.86, 1.2, 0.05), m.jit(HOSPITAL, 0.08))
            m.box((0, 0.7, 0.68), (0.55, 0.34, 0.1), m.jit(ENAMEL), taper=0.85)


def curtain_rail(m, x, y0, y1, z=2.1, drawn=0.6):
    m.tube([(x, y0, z), (x, y1, z)], 0.012, m.jit(STEEL), 5)
    n, L = 14, (y1 - y0) * drawn
    with m.made_of(CLOTH):
        for i in range(n):
            a, b = y0 + L * i / n, y0 + L * (i + 1) / n
            both(m, [(x + 0.05 * (i % 2), a, 0.35), (x + 0.05 * ((i + 1) % 2), b, 0.35), (x + 0.04 * ((i + 1) % 2), b, z), (x + 0.04 * (i % 2), a, z)], m.jit(HOSPITAL, 0.1))


PILLS = (("MedicalBox", 0.55), ("Cleaner", 0.18), ("Cleaner", 0.18), ("Bleach", 0.12), ("Bleach", 0.12), ("Bowl", 0.24), ("Carton", 0.42), ("Binders", 0.6))


def ward_things(m, x0, x1, y0, y1, south, north, cy):
    """What a hospital needs besides beds: somewhere to wait, somewhere to put the pills, and flowers nobody has watered."""
    # The hall.
    for x in (-4.5, 4.5):
        fit(m, "Plant1", x, y0 + 0.45)
    for x, t in ((-2.5, 90), (2.5, 90)):
        fit(m, "LowTable", x, y0 + 1.9, 0, t)
        small(m, "Binders", x, y0 + 1.8, 0.41, t, 0.8)
    small(m, "Vase2", 2.5, y0 + 2.3, 0.41)
    for name, x, y, t in (("Binders", -1.6, south - 2.0, 180), ("Notepads", 0.7, south - 2.05, 90), ("Vase2", 2.0, south - 2.05, 0), ("SmallTelevision", -0.6, south - 1.95, 180)):
        small(m, name, x, y, 1.15, t, 0.7 if name == "Notepads" else 1)
    fit(m, "WorkStool", -0.4, south - 1.1)
    fit(m, "Trolley", 3.9, south - 1.0, 0, 90)
    hang(m, "WallClock", -4.85, south - 2.2, 2.45, 90, 1.3)
    hang(m, "Telephone", 4.88, south - 2.6, 1.55, -90)
    printed(m, facing(4.94, south - 4.6, -90), 0, 1.85, "siren", 0.75)
    # The corridor.
    for x in (-10.7, -9.95, -9.2, 9.3, 10.05):
        fit(m, "PlasticChair", x, south + 0.45, 0, 180)
    fit(m, "Trolley", -14.7, north - 0.52)
    small(m, "Cleaner", -14.9, north - 0.5, 0.95)
    small(m, "Bucket", -13.4, north - 0.4, 0)
    fit(m, "WetFloor", 5.6, cy - 0.2, 0, 65)
    hang(m, "WallClock", 0.2, north - 0.1, 2.5, 0, 1.3)
    printed(m, facing(-15.9, south + 0.06, 180), 0, 1.9, "siren", 0.7)
    printed(m, facing(16.4, south + 0.06, 180), 0, 1.9, "visit", 0.7, 2)
    for x in (-4.6, 6.4, 18.0):
        hang(m, "Landscape", x, north - 0.1, 1.85, 0, 1.3)
    # Beside every bed a little table.
    for i, (x, y, t) in enumerate([(x + 0.72, y0 + 0.35, 180) for x in (-21.4, -19.4, 16.2, 18.2, 20.2)] + [(x + 0.8, y1 - 0.3, 0) for x in (-21.2, -18.8, -16.4)]):
        fit(m, "TallTable", x, y, 0, t)
        small(m, ("Vase2", "AlarmClock", "Bowl", "Photo2", "Vase1")[i % 5], x, y, 0.77, t)
    fit(m, "Plant2", x0 + 0.5, south - 1.6)
    fit(m, "WhiteCabinet", -14.95, south - 2.6, 0, -90)
    fit(m, "GreenChair", 15.2, south - 3.2, 0, 90)
    fit(m, "WhiteCabinet", x1 - 0.32, south - 2.4, 0, -90)
    small(m, "SmallTelevision", x1 - 0.32, south - 2.4, 0.98, -90)
    hang(m, "Landscape", x0 + 0.06, y0 + 3.6, 1.9, 90)
    # The doctor's room, and the store next to it.
    fit(m, "BlackChair", -12.4, y0 + 2.6)
    fit(m, "Bookshelf", -10.36, -5.2, 0, -90)
    filled(m, -10.36, -5.2, -90, (0.11, 0.39, 0.67, 0.96, 1.28, 1.66), 1.2, BOOKS)
    fit(m, "CardDrawers", -14.1, -3.6, 0, 90)
    small(m, "Bust", -14.1, -3.3, 0.93, 90)
    small(m, "Microscope", -12.0, y0 + 1.5, 0.8, 190)
    small(m, "Binders", -12.8, y0 + 1.6, 0.8, 170)
    table_lamp(m, -11.65, y0 + 1.4, 0.79, on=False)
    fit(m, "Plant1", -10.45, y0 + 0.5)
    for y in (-8.9, -7.7, -6.5):
        fit(m, "Rack", -9.58, y, 0, 90)
        filled(m, -9.58, y, 90, (0.43, 0.92, 1.41), 0.8, PILLS, 0.0)
    for x, y, z in ((-6.4, -9.1, 0), (-5.6, -9.1, 0), (-6.38, -9.1, 0.35)):
        fit(m, "Carton", x, y, z, x * 5)
    # The pharmacy.
    for i in range(3):
        filled(m, 6.0 + i * 1.3, y0 + 0.4, 180, (0.13, 0.64, 1.15, 1.65), 1.0, PILLS, 0.0, 0.1)
    fit(m, "WhiteCabinet", 5.34, -4.6, 0, 90)
    small(m, "Microscope", 5.36, -4.7, 0.98, 80)
    fit(m, "WoodStool", 6.6, -5.6)
    # Where one sits down and says A.
    fit(m, "Trolley", 13.9, y0 + 2.0, 0, 90)
    small(m, "MedicalBox", 13.9, y0 + 2.0, 0.95, 95)
    fit(m, "WorkStool", 11.2, y0 + 3.7)
    fit(m, "WhiteCabinet", 9.98, -4.4, 0, 90)
    small(m, "Cleaner", 9.98, -4.6, 0.98, 90)
    small(m, "Bowl", 9.98, -4.15, 0.98)
    hang(m, "Mirror", 9.7, -4.4, 1.75, 90)
    printed(m, facing(14.54, -6.6, -90), 0, 1.75, "siren", 0.6)
    # The theatre.
    for y in (4.0, 5.4):
        filled(m, -11.6, cy + y, 90, (0.13, 0.64, 1.15, 1.65), 1.0, PILLS, 0.0, 0.1)
    fit(m, "Trolley", -9.6, y1 - 0.6)
    fit(m, "WhiteCabinet", -2.94, cy + 5.6, 0, -90)
    fit(m, "WorkStool", -6.6, cy + 4.6)
    small(m, "Microscope", -3.2, y1 - 0.4, 0.93, 20)
    small(m, "Bucket", -8.3, cy + 6.9, 0)
    hang(m, "WallClock", -7.6, y1 - 0.05, 2.65, 0, 1.3)
    # The office with everybody's names, and a sofa for the night.
    fit(m, "LeatherSofa", 6.0, y1 - 0.46)
    fit(m, "LowTable", 6.0, y1 - 1.5)
    small(m, "TeaSet", 6.0, y1 - 1.5, 0.41)
    fit(m, "Bookshelf", 7.62, cy + 6.2, 0, -90)
    filled(m, 7.62, cy + 6.2, -90, (0.11, 0.39, 0.67, 0.96, 1.28, 1.66), 1.2, BOOKS)
    table_lamp(m, 1.9, y1 - 2.25, 0.79, on=False)
    small(m, "Binders", 2.4, y1 - 2.5, 0.8, 5)
    small(m, "Photo1", 3.4, y1 - 2.2, 0.8, 20)
    hang(m, "OldTown", 7.9, cy + 3.8, 1.9, -90)
    # The cold room.
    fit(m, "Trolley", 9.2, cy + 5.0, 0, 90)
    fit(m, "WhiteCabinet", 8.4, cy + 8.0, 0, 90)
    fit(m, "WorkStool", 13.2, cy + 5.2)
    small(m, "Bucket", 13.4, cy + 7.6, 0)
    hang(m, "Hose", 8.12, cy + 6.4, 1.3, 90, 1.2)
    small(m, "Binders", 8.45, cy + 8.0, 0.98, 90)


def hospital():
    """Pell County Hospital. The night shift is one nurse, and tonight nobody has seen her."""
    m = Model("Hospital", 509)
    W, D, B, H, cy = 46.0, 23.0, 0.3, 3.3, 1.5
    pale = rgb("B8AE98")
    h = House(m, W, D, B, H, 0, cy)
    mid = W / 2
    way_in(h, "front", mid, "DoorGlass", SLATE, 1.04, 2.2, double=True)
    way_in(h, "left", 11.5, "DoorSteel", SLATE, double=False)
    way_in(h, "right", 11.5, "DoorSteel", SLATE, locked=True)
    for i, a in enumerate((2.4, 5.4, 11.0, 14.6, 31.4, 35.0, 40.6, 43.6)):
        if i == 1:
            sash(h, "front", a, 0.9, 1.3, 1.5, SLATE, up=True)
        else:
            glazed(h, "front", a, 0.9, 1.9, 1.5, SLATE, (1, 0))
    for i, a in enumerate((3.0, 6.6, 11.5, 17.0, 22.5, 28.0, 34.0, 38.6, 43.0)):
        if i == 6:
            sash(h, "back", a, 0.9, 1.3, 1.5, SLATE, up=True)
        else:
            glazed(h, "back", a, 0.9, 1.7, 1.5, SLATE, (1, 0))
    for a in (mid - 2.6, mid + 2.6):
        glazed(h, "front", a, 0.3, 2.2, 2.3, SLATE, (1, 0))
    h.walls("redbrick", pale, HOSPITAL, corners=False, stone=False, lined=STUCCO, trim=SLATE)
    h.room(ceiling=CREAM)
    places = tuple(2.6 + i * 3.4 for i in range(13))
    upper(m, W, D, B + H, 3.3, pale, front=places, back=places, sides=(4, 9, 14, 19), lit={("f", 9), ("f", 2)}, trim=SLATE, win=(1.7, 1.5), blind={("f", 1), ("f", 5), ("f", 11), ("b", 3)}, cy=cy)
    f = h.out["front"]
    m.fbox(f, mid - 4.2, mid + 4.2, 2.75, 3.05, 0, 3.6, m.jit(SLATE))  # where the ambulance stops
    for a in (mid - 3.9, mid + 3.9):
        m.tube([f.pt(a, -0.3, 3.3), f.pt(a, 2.8, 3.3)], 0.1, m.jit(SLATE), 9)
    E = Frame(f.pt(0, 0, 3.6), f.u)
    m.fbox(E, mid - 2.5, mid + 2.5, 3.05, 3.6, -0.12, 0, m.jit(BLACK))
    glow_text(m, E, "EMERGENCY", mid, 3.33, 0.46, 0.01, NEON_RED)
    lamp(m, 0, h.y0 - 4.6, 2.6, "red", 6, 9)
    m.text(f, "PELL COUNTY HOSPITAL", mid, 5.0 - B, 0.01, 0.02, CREAM) if False else None
    S = Frame(f.pt(0, H, 0.02), f.u)
    with m.made_of(CONCRETE):
        m.fbox(S, mid - 5.6, mid + 5.6, 3.35, 3.95, 0, 0.06, m.jit(CEMENT))
    m.text(S, "PELL COUNTY HOSPITAL", mid, 3.64, 0.46, 0.07, rgb("4A463E"))
    crossing_steps(m, f, mid, 3.0, B, 1)
    x0, x1, y0, y1 = h.x0 + T, h.x1 - T, h.y0 + T, h.y1 - T
    south, north = cy - 1.5, cy + 1.5  # the corridor runs from one end to the other
    ward = HOSPITAL
    X = lambda x: x - x0  # noqa: E731
    inner(m, (x0, south), (-5.0, south), B, H, ward, [(X(-19.0), 1.1, 2.15, "DoorWard"), (X(-12.4), 1.1, 2.15, "DoorWard"), (X(-7.2), 1.1, 2.15, "DoorWard", True)], trim=SLATE)
    inner(m, (5.0, south), (x1, south), B, H, ward, [(2.2, 1.1, 2.15, "DoorWard"), (7.4, 1.1, 2.15, "DoorWard"), (14.0, 1.1, 2.15, "DoorWard")], trim=SLATE)
    inner(m, (x0, north), (x1, north), B, H, ward, [(X(-17.6), 2.1, 2.2, None), (X(-7.4), 1.1, 2.15, "DoorWard"), (X(2.6), 1.1, 2.15, "DoorWard"), (X(14.4), 1.1, 2.15, "DoorSteel")], trim=SLATE)
    for x in (-14.6, -10.0, -5.0, 5.0, 9.6, 14.6):
        inner(m, (x, y0), (x, south - 0.06), B, H, ward, trim=SLATE)
    for x in (-12.0, -2.6, 8.0):
        inner(m, (x, north + 0.06), (x, y1), B, H, ward, trim=SLATE)
    with at(m, 0, 0, B):
        floor(m, x0, x1, y0, y1, 0.006, rgb("B9B4A2"), None, 1.8, TILES)
        for F, L in ((Frame((x0, south, 0), (1, 0, 0)), 17.8), (Frame((5.1, south, 0), (1, 0, 0)), 17.7), (Frame((x1, north, 0), (-1, 0, 0)), W - 2 * T)):  # the green line to follow
            pass
        # The desk in the hall.
        counter(m, -2.3, 2.3, south - 2.4, south - 1.7, 1.1, SLATE, ENAMEL)
        for x in (-4.0, -3.3, 3.3, 4.0):
            thing(m, "Chair", x, y0 + 0.9 + abs(x) * 0.25, 0, 90 if x < 0 else -90, 1.0)
        thing(m, "Wheelchair", 2.9, south - 3.6, 0, 35)
        thing(m, "TrashCan", -4.5, south - 0.6, 0, 0)
        poster(m, left_wall(-4.94, y0), 2.6, 1.85, ("IS IT", "THE WATER"), CREAM, TEAL, 0.9, 1.2)
        ward_things(m, x0, x1, y0, y1, south, north, cy)
        # Two wards of beds, with curtains between them.
        for i, x in enumerate((-21.4, -19.4, -17.4, -15.6)):
            iron_bed(m, x, y0 + 1.25, 180, made=i != 2)
            if i:
                curtain_rail(m, x - 1.0, y0 + 0.2, y0 + 3.6, drawn=(0.9, 0.2, 0.6, 0.8)[i])
        thing(m, "Crutches", x0 + 0.3, south - 0.5, 0, 10)
        for i, x in enumerate((16.2, 18.2, 20.2, 22.0)):
            iron_bed(m, x, y0 + 1.25, 180, made=i != 0)
        thing(m, "Wheelchair", 17.3, south - 1.4, 0, 200)
        # Behind the corridor: more beds on the left, the theatre, the office, and the cold room.
        for i, (x, t) in enumerate(((-21.2, 0), (-18.8, 0), (-16.4, 0), (-14.0, 12))):
            iron_bed(m, x, y1 - 1.3, t, made=i < 3)
        for i in range(3):
            curtain_rail(m, -20.0 + i * 2.4, y1 - 3.4, y1 - 0.2, drawn=(0.4, 1.0, 0.7)[i])
        with at(m, -7.2, cy + 6.0, 0):  # the operating table and its lamp
            m.tube([(0, 0, 0), (0, 0, 0.8)], [0.32, 0.12], m.jit(STEEL), 12)
            m.box((0, 0, 0.88), (0.66, 2.0, 0.1), m.jit(BLACK))
            m.tube([(0.9, 0.3, 3.28), (0.9, 0.3, 2.5), (0.2, 0.1, 2.25)], 0.03, m.jit(STEEL), 7)
            m.tube([(0.1, 0, 2.3), (0.1, 0, 2.12)], [0.2, 0.46], m.jit(ENAMEL), 16)
            m.tube([(0.1, 0, 2.115), (0.1, 0, 2.11)], 0.36, WARM, 14, mat=GLOW)
            lamp(m, 0.1, 0, 1.95, "tube", 5, 6, True)
            for i in range(9):
                m.box((1.0 + 0.0 * i, -0.5 + i * 0.09, 0.865), (0.16, 0.015, 0.01), m.jit(STEEL))
            m.box((1.0, -0.1, 0.84), (0.5, 0.95, 0.03), m.jit(STEEL))
            m.tube([(1.0, -0.1, 0), (1.0, -0.1, 0.84)], 0.03, m.jit(STEEL), 6)
        thing(m, "SteelShelves", -11.6, cy + 4.0, 0, 90)
        thing(m, "SteelShelves", -11.6, cy + 5.4, 0, 90)
        thing(m, "MedicalBox", -4.0, y1 - 0.5, 0.92, 8)
        counter(m, -5.6, -2.8, y1 - 0.75, y1 - 0.15, 0.9, STEEL, ENAMEL)
        for i in range(5):
            thing(m, "Files", -2.2 + 0.05, north + 1.0 + i * 1.17, 0, 90)
        thing(m, "Desk", 2.6, y1 - 2.4, 0, 0)
        thing(m, "Chair", 2.6, y1 - 1.4, 0, 170)
        R = right_wall(x1, y1 - 0.1)  # twelve drawers. One of them is open.
        for i in range(6):
            for z in (0.35, 1.25):
                m.fbox(R, 0.6 + i * 1.3, 1.8 + i * 1.3, z, z + 0.82, 0, 0.06, m.jit(STEEL, 0.05))
                m.fbox(R, 1.1 + i * 1.3, 1.3 + i * 1.3, z + 0.5, z + 0.56, 0.06, 0.1, m.jit(BLACK))
        m.fbox(R, 3.25, 4.35, 0.45, 0.6, 0.06, 1.9, m.jit(STEEL))
        with at(m, 14.5, cy + 6.2, 0):
            m.box((0, 0, 0.88), (0.8, 2.1, 0.06), m.jit(STEEL))
            for sx in (-0.3, 0.3):
                for sy in (-0.9, 0.9):
                    m.tube([(sx, sy, 0), (sx, sy, 0.86)], 0.025, m.jit(STEEL), 6)
            with m.made_of(CLOTH):
                m.box((0, 0.05, 1.0), (0.62, 1.8, 0.24), m.jit(ENAMEL), taper=0.6)
        # The pharmacy.
        for i in range(3):
            thing(m, "SteelShelves", 6.0 + i * 1.3, y0 + 0.4, 0, 180)
        P = right_wall(9.54, y0 + 7.4)
        shelves(m, P, 0.8, 7.0, (0.5, 1.0, 1.5, 2.0), 0.3, ENAMEL, (ENAMEL, BLUE, MUSTARD, RED, rgb("9A5A28")))
        thing(m, "Desk", -12.4, y0 + 1.6, 0, 180)
        thing(m, "BarberChair", 12.2, y0 + 3.0, 0, 160)
        # What gives light, and what only tries.
        for x, on, bad in ((-19, False, False), (-13, True, True), (-7, False, False), (0, True, False), (7, True, True), (13, False, False), (19, True, True)):
            tube(m, x, cy, H, (1, 0, 0), on=on, bad=bad, strength=4.5, reach=7.5)
        for x, y, on, bad in ((0, -5.5, True, False), (-18.6, -5.4, True, True), (18.6, -5.4, False, False), (2.6, 8.4, True, True), (-17.4, 7.6, False, False), (7.2, -5.5, True, True), (15, 7.4, False, False)):
            tube(m, x, y, H, (0, 1, 0), on=on, bad=bad, strength=4, reach=7)
        glow_text(m, left_wall(x0 + 0.03, cy - 0.8), "EXIT", 0.8, 2.55, 0.3, 0.02, NEON_RED)
        lamp(m, x0 + 0.7, cy, 2.4, "red", 2, 4)
        loot(m, "Bandage", -4.7, y1 - 0.45, 0.93, 20)
        loot(m, "Bandage", 9.29, y0 + 2.4, 1.02, 0)
        loot(m, "Bandage", 9.29, y0 + 4.4, 1.02, 40)
        loot(m, "Cartridges", 2.9, y1 - 2.4, 0.8, 15)
    paint = Walls(STUCCO, rgb("C6CAB4"), below=STUCCO, under=rgb("66846F"), rail=1.38, strip=rgb("4E6656"))
    warm = Walls(STUCCO, rgb("CDBF9E"), below=STUCCO, under=rgb("8A6E50"), rail=1.38, strip=rgb("6A5238"))
    cold = Walls(TILES, rgb("B9C4BE"), below=TILES, under=rgb("8FA39C"), rail=1.6, strip=STEEL)
    e, s0, n0 = 0.06, south, north
    papered(m, [(x0, x1, s0 + e, n0 - e, B, B + H, paint), (-5.0 + e, 5.0 - e, y0, s0 + e, B, B + H, paint)]
            + [(a, b, y0, s0 - e, B, B + H, how) for a, b, how in ((x0, -14.6 - e, paint), (-14.6 + e, -10.0 - e, warm), (-10.0 + e, -5.0 - e, warm), (5.0 + e, 9.6 - e, warm), (9.6 + e, 14.6 - e, cold), (14.6 + e, x1, paint))]
            + [(a, b, n0 + e, y1, B, B + H, how) for a, b, how in ((x0, -12.0 - e, paint), (-12.0 + e, -2.6 - e, cold), (-2.6 + e, 8.0 - e, warm), (8.0 + e, x1, cold))])
    return m.finish(sag=0, dirt_most=0.4), 46.0, 4.5


def motel():
    """The Lakeview Motel. There has been no lake to view since August, and the sign still says so."""
    m = Model("Motel", 521)
    W, D, B, H, cy = 44.0, 6.6, 0.2, 2.75, 6.2
    skin = rgb("A8785C")
    h = House(m, W, D, B, H, 0, cy)
    rooms = [(-22.0 + 7.4 + i * 6.1, i) for i in range(6)]
    f = h.out["front"]
    way_in(h, "front", 2.0, "DoorGlass", BONE)
    h.gap("front", 5.0, 0.6, 3.0, 1.8)
    h.lining("front", 3.5, 6.5, 0.6, 2.4, BONE)
    pane(m, f, 5.0, 0.6, 3.0, 1.8)
    for x, i in rooms:
        a = x + 22.0
        way_in(h, "front", a + 1.1, "DoorGreen", BONE, locked=i not in (1, 4))
        if i == 2:
            sash(h, "front", a + 3.8, 0.8, 1.6, 1.5, BONE, up=True, curtain=0.2)
        else:
            glazed(h, "front", a + 3.8, 0.8, 1.9, 1.4, BONE, (1, 0), curtain=0.16)
        glazed(h, "back", W - (a + 4.8), 1.5, 0.7, 0.6, BONE)
    h.walls("blockwork", skin, PLASTER, corners=False, stone=False, lined=STUCCO)
    h.room(ground=rgb("6E5A48"), ceiling=CREAM)
    with m.made_of(CONCRETE):
        m.box((0, h.y0 - 0.95, 0.02), (W, 1.9, 0.3), m.jit(CEMENT))
    z = B + H
    for y0_, y1_, z0_, z1_ in ((h.y0 - 2.3, h.y1 + 0.5, z + 0.02, z + 0.5),):  # one flat slope, like a cap pulled down
        m.hexa([(-W / 2 - 0.5, y0_, z0_), (W / 2 + 0.5, y0_, z0_), (W / 2 + 0.5, y1_, z0_), (-W / 2 - 0.5, y1_, z0_),
                (-W / 2 - 0.5, y0_, z0_ + 0.22), (W / 2 + 0.5, y0_, z0_ + 0.22), (W / 2 + 0.5, y1_, z1_ + 0.2), (-W / 2 - 0.5, y1_, z1_ + 0.2)], m.jit(TAR))
        m.box((0, y0_ - 0.02, z0_ + 0.1), (W + 1.0, 0.05, 0.3), m.jit(TEAL))
    for i in range(12):
        m.tube([(-21.6 + i * 3.93, h.y0 - 1.95, 0), (-21.6 + i * 3.93, h.y0 - 1.95, z + 0.04)], 0.045, m.jit(TEAL), 8)
    x0, x1, y0, y1 = h.x0 + T, h.x1 - T, h.y0 + T, h.y1 - T
    for x, i in rooms:
        inner(m, (x - 0.1, y0), (x - 0.1, y1), B, H, (MINT, PLASTER, rgb("B8A078"))[i % 3])
    with at(m, 0, 0, B):
        # The office: a bell, a board of keys, one of them gone.
        counter(m, -19.6, -16.4, cy - 0.3, cy + 0.3, 1.05, WALNUT, TEAL)
        till(m, -17.0, cy, 1.07, 0) if False else thing(m, "CashRegister", -17.0, cy, 1.07, 0)
        K = Frame((x0, y1, 0), (1, 0, 0))
        m.fbox(K, 2.4, 4.6, 1.3, 2.0, 0, 0.03, m.jit(WALNUT))
        for i in range(6):
            if i != 4:
                m.box(K.pt(2.7 + i * 0.32, 1.6, 0.05), (0.07, 0.02, 0.2), m.jit(TEAL))
        thing(m, "Armchair", -21.0, y0 + 0.8, 0, 130)
        printed(m, facing(x0, 6.6, 90), 0, 1.65, "visit", 0.85)
        printed(m, facing(-14.82, 5.0, -90), 0, 1.6, "fair", 0.7, -2)
        woven(m, RUG_BROWN, -18.3, 4.7, 1.8, 2.8, 90)
        hang(m, "Postcards", -16.0, y1 - 0.05, 1.65, 0, 1.3)
        hang(m, "WallClock", -18.3, y1 - 0.05, 2.35)
        hang(m, "Telephone", -20.6, y1 - 0.05, 1.45)
        for name, x, y, t in (("Plant2", x0 + 0.5, y1 - 0.5, 0), ("BlackChair", -15.5, y0 + 0.8, -140), ("Stool", -18.4, y1 - 1.5, 0), ("Suitcase1", -16.3, y0 + 0.35, 175), ("CardDrawers", -15.9, y1 - 0.5, 0)):
            fit(m, name, x, y, 0, t)
        for name, x, y, t in (("SmallTelevision", -19.2, cy + 0.02, 180), ("Notepads", -18.0, cy, 95), ("Binders", -18.4, cy + 0.1, 180)):
            small(m, name, x, y, 1.1, t, 0.6 if name == "Notepads" else 1)
        table_lamp(m, -16.3, y1 - 0.45, 0.92, strength=1.6)
        tube(m, -18.4, cy - 1.2, H, on=True, strength=4.5)
        lamp(m, -18.0, h.y0 - 1.2, 2.3, "lamp", 4, 7)
        for x, i in rooms:
            laid(m, CARPET, x - 0.03, x + 5.94, y0 - 0.01, y1 + 0.01, 0.014, (rgb("D8A080"), rgb("9FC0A0"), rgb("E0C080"))[i % 3])
            woven(m, (RUG_RED, RUG_BROWN, RUG_BLUE)[i % 3], x + 2.6, y1 - 2.0, 1.1, 1.7, z=0.032)
            fit(m, "Bed", x + 4.6, y1 - 1.05)
            fit(m, ("GreenChair", "LoungeChair", "BlackChair")[i % 3], x + 5.25, y0 + 0.75, 0, -145)
            fit(m, "TallTable", x + 4.45, y0 + 0.4, 0, 180)
            small(m, ("Cactus", "TapePlayer", "OilLamp")[i % 3], x + 4.45, y0 + 0.4, 0.77, 170)
            fit(m, ("Suitcase1", "Suitcase2")[i % 2], x + 2.75, y1 - 0.25, 0, 3)
            table_lamp(m, x + 3.22, y1 - 0.26, 0.7, on=i in (0, 3), strength=1.8, reach=4)
            hang(m, "Landscape", x + 5.9, 6.3, 1.65, -90, 1.2)
            hang(m, "Mirror", x + 0.0, 5.0, 1.6, 90)
            hang(m, "Telephone", x + 2.2, y1 - 0.05, 1.35)
            thing(m, "Nightstand", x + 3.4, y1 - 0.35, 0, 0)
            if i in (0, 1, 2, 4):
                thing(m, "Television", x + 0.55, y1 - 1.6, 0.72, 90)
                m.box((x + 0.5, y1 - 1.6, 0.36), (0.5, 1.2, 0.72), m.jit(WALNUT))
            bulb(m, x + 2.4, cy - 0.6, H, 0.35, on=i in (0, 4), strength=3.2, reach=6, bad=i == 4, colour=CREAM)
            m.text(Frame((x, h.y0, 0), (1, 0, 0)), str(i + 1), 1.85, 1.55, 0.26, 0.012, ENAMEL)
            m.box((x + 1.1, h.y0 - 0.3, 2.42), (0.16, 0.16, 0.16), WARM, mat=GLOW if i in (0, 3, 4) else GLASS)
            if i in (0, 3):
                lamp(m, x + 1.1, h.y0 - 1.0, 2.2, "lamp", 3, 5.5)
        loot(m, "Pistol", rooms[4][0] + 3.45, y1 - 0.35, 0.72, 30)
        loot(m, "Cartridges", rooms[4][0] + 3.3, y1 - 0.5, 0.72, 80)
        loot(m, "Bandage", rooms[1][0] + 3.4, y1 - 0.35, 0.72, 0)
        loot(m, "Shells", rooms[2][0] + 0.5, y1 - 2.0, 0.74, 0)
    with at(m, -17.0, -9.6):  # the sign one sees from the road
        for x in (-2.0, 2.0):
            m.tube([(x, 0, -0.4), (x, 0, 7.6)], 0.11, m.jit(STEEL), 9)
        m.box((0, 0, 5.6), (5.4, 0.36, 1.5), m.jit(TEAL))
        m.box((0, 0, 4.2), (3.6, 0.3, 0.62), m.jit(BLACK))
        for s in (-1, 1):
            F = Frame((-s * 2.7, -s * 0.18, 0), (s, 0, 0))
            glow_text(m, F, "LAKEVIEW", 2.7, 5.86, 0.72, 0.02, WARM)
            glow_text(m, F, "MOTEL", 2.7, 5.2, 0.44, 0.02, NEON_RED)
            glow_text(m, F, "VACANCY", 2.7, 4.2, 0.4, 0.02, NEON_RED)
            pts = [(4.5, 7.6), (5.3, 7.2), (4.8, 7.0), (5.4, 6.3), (4.2, 6.5), (3.9, 7.0)]
            flat(m, F, [(1.0, 6.42), (4.6, 6.42), (4.3, 6.9), (3.4, 7.35), (2.2, 7.4), (1.3, 7.0)], 0.1, m.jit(MUSTARD))
        lamp(m, 0, -1.6, 5.4, "red", 6, 11, True)
        lamp(m, 0, 1.6, 5.4, "red", 5, 10)
    beds = [Walls(FLOWERS, crown=BONE), Walls(WOOD, below=WOOD, under=rgb("7A5A3C"), rail=2.75), Walls(STRIPES, below=WOOD, under=WALNUT, strip=WALNUT), Walls(CIRCLES, crown=BONE), Walls(DAMASK, below=WOOD, under=WALNUT, strip=WALNUT),
            Walls(FLOWERS, rgb("D0C8B0"), crown=BONE)]
    papered(m, [(x0, rooms[0][0] - 0.16, y0, y1, B, B + H, Walls(STUCCO, rgb("A8B08E"), below=WOOD, under=rgb("7A5A3C"), rail=1.05, strip=WALNUT))]
            + [(x - 0.04, x + 5.94, y0, y1, B, B + H, beds[i]) for x, i in rooms])
    return m.finish(sag=0, dirt_most=0.5), 38.0, 3.2


# ---- the fair that never packed up ----

def ferris_stand():
    m = Model("FerrisStand", 541)
    hub = 11.2
    for s in (-1, 1):
        for x in (-4.6, 4.6):
            m.tube([(x, s * 1.9, -0.2), (0, s * 1.15, hub)], 0.17, m.jit(TEAL, 0.05), 8)
            m.box((x, s * 1.9, 0.1), (1.1, 1.1, 0.5), m.jit(CEMENT))
        for z, w in ((3.2, 3.3), (6.6, 1.9)):
            y = s * (1.9 - 0.75 * z / hub)
            m.tube([(-w, y, z), (w, y, z)], 0.07, m.jit(TEAL), 6)
        for a, b in (((-4.6, 0.0), (3.3, 3.2)), ((4.6, 0.0), (-3.3, 3.2))):
            m.tube([(a[0], s * 1.9, a[1]), (b[0], s * 1.68, b[1])], 0.045, m.jit(TEAL), 6)
    m.tube([(0, -1.35, hub), (0, 1.35, hub)], 0.26, m.jit(STEEL), 12)
    with m.made_of(BARE):
        m.box((0, -3.4, 0.35), (4.4, 2.6, 0.7), m.jit(DRY))
    for i in range(3):
        m.box((0, -4.9 - i * 0.3, 0.27 - i * 0.2), (2.0, 0.3, 0.54 - i * 0.05), m.jit(DRY))
    m.box((3.0, -3.0, 0.9), (0.9, 0.8, 1.8), m.jit(RED))
    m.tube([(3.0, -3.45, 1.3), (3.0, -3.75, 1.75)], 0.03, m.jit(STEEL), 6)
    lamp(m, 0, -2.6, 2.6, "lamp", 4, 8, True)
    note(m, "turns", (0, 0, hub), name="FerrisWheel", kind="wheel", speed=1.6)
    return m.finish(sag=0), 30.0, 8.0


def ferris_wheel():
    """Its hub is the origin and it turns round Y."""
    m = Model("FerrisWheel", 547)
    n, R, r = 12, 9.2, 5.4
    for s in (-1, 1):
        y = s * 0.85
        pts = [(math.cos(2 * math.pi * i / n), math.sin(2 * math.pi * i / n)) for i in range(n + 1)]
        for i in range(n):
            (a, b), (c, d) = pts[i], pts[i + 1]
            for k, w in ((R, 0.06), (r, 0.045)):
                m.tube([(a * k, y, b * k), (c * k, y, d * k)], w, m.jit(ENAMEL, 0.05), 6)
            m.tube([(a * 0.3, y, b * 0.3), (a * R, y, b * R)], 0.05, m.jit((RED, ENAMEL)[i % 2], 0.06), 6)
            m.tube([(a * r, y, b * r), (c * R, y, d * R)], 0.022, m.jit(STEEL), 5)
            for t in (0.25, 0.5, 0.75):
                x, z = (a + (c - a) * t) * R, (b + (d - b) * t) * R
                on = m.rng.random() < 0.42
                m.tube([(x, y + s * 0.05, z), (x, y + s * 0.15, z)], 0.06, WARM if on else CEMENT, 6, mat=GLOW if on else PAINTED)
        m.tube([(0, y - 0.1, 0), (0, y + 0.1, 0)], 0.5, m.jit(RED), 14)
    for i in range(n):
        a, b = math.cos(2 * math.pi * i / n) * R, math.sin(2 * math.pi * i / n) * R
        m.tube([(a, -0.85, b), (a, 0.85, b)], 0.045, m.jit(STEEL), 6)
        note(m, "cars", (a, 0, b))
    return m.finish(sag=0, ground=False), 30.0, 0.0


def ferris_car():
    """Hangs from its origin. Somebody left a scarf in one of them."""
    m = Model("FerrisCar", 557)
    c = m.jit(MUSTARD, 0.02)
    for s in (-1, 1):
        m.tube([(0, s * 0.66, 0), (0, s * 0.66, -0.9)], 0.03, m.jit(STEEL), 6)
        m.box((0, s * 0.66, -1.35), (1.2, 0.05, 0.86), c)
    with m.made_of(WOOD):
        m.box((0, 0, -1.76), (1.2, 1.3, 0.06), m.jit(WET))
        m.box((0.32, 0, -1.36), (0.42, 1.2, 0.05), m.jit(DRY))
        m.box((0.55, 0, -1.0), (0.05, 1.2, 0.7), m.jit(DRY), rot=(0, 0.14, 0))
    m.box((-0.58, 0, -1.5), (0.04, 1.3, 0.55), c)
    m.tube([(-0.3, -0.62, -0.98), (-0.3, 0.62, -0.98)], 0.02, m.jit(STEEL), 6)
    for i in range(6):  # its little roof
        a, b = -0.75 + i * 0.25, -0.5 + i * 0.25
        h0, h1 = -0.02 - abs(a) * 0.35, -0.02 - abs(b) * 0.35
        with m.made_of(CLOTH):
            both(m, [(a, -0.78, h0), (b, -0.78, h1), (b, 0.78, h1), (a, 0.78, h0)], m.jit(RED if i % 2 else ENAMEL))
    return m.finish(sag=0, ground=False), 5.0, -0.9


def carousel():
    """The part that turns. Its horses stand on poles; Unity puts them there."""
    m = Model("Carousel", 563)
    n, R = 20, 5.2
    ring_ = [(math.cos(2 * math.pi * i / n), math.sin(2 * math.pi * i / n)) for i in range(n + 1)]
    for i in range(n):
        (a, b), (c, d) = ring_[i], ring_[i + 1]
        with m.made_of(WOOD):
            m.poly([(a * 1.3, b * 1.3, 0.42), (a * R, b * R, 0.42), (c * R, d * R, 0.42), (c * 1.3, d * 1.3, 0.42)], m.jit(DRY, 0.12))
            m.poly([(a * R, b * R, 0.42), (a * R, b * R, 0.18), (c * R, d * R, 0.18), (c * R, d * R, 0.42)][::-1], m.jit(RED if i % 2 else CREAM))
        with m.made_of(CLOTH):  # the tent over it
            both(m, [(a * (R + 0.5), b * (R + 0.5), 3.7), (c * (R + 0.5), d * (R + 0.5), 3.7), (c * 0.5, d * 0.5, 5.6), (a * 0.5, b * 0.5, 5.6)], m.jit(RED if i % 2 else CREAM, 0.08))
        F = Frame((a * (R + 0.5), b * (R + 0.5), 0), (c - a, d - b, 0))
        L = (Vector((c, d)) - Vector((a, b))).length * (R + 0.5)
        with m.made_of(WOOD):
            m.fbox(F, 0, L, 3.35, 3.75, -0.04, 0.04, m.jit(MUSTARD if i % 2 else TEAL))
        p = F.pt(L / 2, 3.55, 0.05)
        on = i % 3 != 1
        m.tube([p, p + F.n * 0.07], 0.06, WARM if on else CEMENT, 7, mat=GLOW if on else PAINTED)
        # The drum in the middle, with mirrors that have gone blind.
        G = Frame((a * 1.3, b * 1.3, 0), (c - a, d - b, 0))
        l = (Vector((c, d)) - Vector((a, b))).length * 1.3
        m.fbox(G, 0, l, 0.4, 3.9, -0.02, 0, m.jit(CREAM if i % 2 else MUSTARD))
        if i % 2:
            m.fbox(G, 0.04, l - 0.04, 1.2, 2.6, 0, 0.012, rgb("26332F"), GLASS)
    m.tube([(0, 0, 5.5), (0, 0, 6.6)], [0.08, 0.02], m.jit(MUSTARD), 7)
    for i in range(12):
        t = 2 * math.pi * i / 12
        k = 2.55 if i % 2 else 4.1
        x, y = math.cos(t) * k, math.sin(t) * k
        m.tube([(x, y, 0.4), (x, y, 3.75 + (R - k) * 0.35)], 0.028, m.jit(MUSTARD), 7)
        high = 0.2 + 0.28 * (0.5 + 0.5 * math.sin(i * 2.1))
        thing(m, "CarouselHorse", x, y, 0.42 + high, math.degrees(t) + 90, 1.0)
    for i in range(3):
        t = 2 * math.pi * i / 3
        lamp(m, math.cos(t) * 3.4, math.sin(t) * 3.4, 3.1, "lamp", 4, 6.5, i == 1)
    return m.finish(sag=0, ground=False), 17.0, 2.6


def ticket_booth():
    m = Model("TicketBooth", 569)
    with m.made_of(WOOD):
        for i in range(8):
            t0, t1 = 2 * math.pi * (i + 0.5) / 8, 2 * math.pi * (i + 1.5) / 8
            a, b = Vector((math.cos(t0) * 1.1, math.sin(t0) * 1.1, 0)), Vector((math.cos(t1) * 1.1, math.sin(t1) * 1.1, 0))
            F = Frame(a, b - a)
            L = (b - a).length
            c = m.jit(RED if i % 2 else CREAM, 0.05)
            m.fbox(F, 0, L, 0, 1.05, -0.05, 0, c)
            m.fbox(F, 0, L, 2.05, 2.5, -0.05, 0, c)
            m.fbox(F, 0, 0.08, 1.05, 2.05, -0.05, 0.01, m.jit(MUSTARD))
            if i != 5:
                m.fbox(F, 0.08, L, 1.05, 2.05, -0.03, -0.02, rgb("26332F"), GLASS)
            e0, e1 = a * 1.25 + Vector((0, 0, 2.45)), b * 1.25 + Vector((0, 0, 2.45))
            with m.made_of(CLOTH):
                both(m, [e0, e1, Vector((0, 0, 3.7))], m.jit(MUSTARD if i % 2 else RED))
        m.box((0, 0, 0.98), (1.7, 1.7, 0.06), m.jit(WALNUT))
    m.text(Frame((-0.42, -1.1 * math.cos(math.pi / 8), 0), (1, 0, 0)), "TICKETS", 0.42, 2.28, 0.17, 0.012, BLACK)
    lamp(m, 0, -0.4, 1.9, "lamp", 2.5, 4.5, True)
    return m.finish(sag=0), 8.0, 1.6


def ghost_train():
    """A shed one can walk through, painted by somebody who had never seen a ghost."""
    m = Model("GhostTrain", 571)
    W, D, H = 16.0, 11.0, 3.4
    h = House(m, W, D, 0.12, H)
    h.gap("front", 4.0, 0.0, 1.9, 2.5)
    h.gap("front", 12.0, 0.0, 1.9, 2.5)
    way_in(h, "back", 8.0, "DoorPlanks", BLACK, ajar=True)
    h.walls("tin", rgb("4A4450"), rgb("1E1C22"), corners=False, stone=False, trim=BLACK, lined=WOOD)
    h.room(ground=rgb("26242A"), ceiling=rgb("1A181C"))
    f = h.out["front"]
    h.flat_roof(0.2, rgb("4A4450"), STEEL, TIN)
    # The front is a painted board higher than the shed.
    outline = [(-0.6, 0.0), (3.05, 0.0), (3.05, 2.5), (4.95, 2.5), (4.95, 0.0), (11.05, 0.0), (11.05, 2.5), (12.95, 2.5), (12.95, 0.0), (16.6, 0.0), (16.6, 3.6)]
    peaks = [(15.2, 5.2), (14.0, 4.2), (12.0, 6.4), (10.6, 4.9), (8.0, 7.6), (5.4, 4.9), (4.0, 6.4), (2.0, 4.2), (0.8, 5.2), (-0.6, 3.6)]
    for a0, a1, z1 in ((-0.6, 3.05, 3.6), (4.95, 11.05, 3.6), (12.95, 16.6, 3.6)):
        for i in range(round((a1 - a0) / 0.5)):
            b0, b1 = a0 + i * 0.5, min(a1, a0 + (i + 1) * 0.5)
            with m.made_of(WOOD):
                m.fbox(f, b0, b1 - 0.008, -0.1, z1, 0.02, 0.06, m.jit(PLUM, 0.12))
    for a0, a1 in ((3.05, 4.95), (11.05, 12.95)):
        with m.made_of(WOOD):
            m.fbox(f, a0, a1, 2.5, 3.6, 0.02, 0.06, m.jit(PLUM, 0.12))
    top = [(16.6, 3.6)] + peaks
    for (a, z), (b, y) in zip(top, top[1:]):
        both(m, [f.pt(b, 3.6, 0.05), f.pt(a, 3.6, 0.05), f.pt(a, max(z, 3.601), 0.05), f.pt(b, max(y, 3.601), 0.05)], m.jit(PLUM, 0.1)) if abs(a - b) > 0.01 else None
    for x, z, k in ((8.0, 5.2, 1.0), ):  # a face
        disc(m, f, x, z, 1.25 * k, 0.07, m.jit(CREAM), 20, 1.15)
        for s in (-1, 1):
            disc(m, f, x + s * 0.45, z + 0.25, 0.3, 0.08, BLACK, 14, 1.3)
            disc(m, f, x + s * 0.45, z + 0.2, 0.09, 0.09, NEON_RED, 8, mat=NEONRED)
        flat(m, f, [(x - 0.62, z - 0.55), (x - 0.2, z - 0.85), (x + 0.25, z - 0.86), (x + 0.62, z - 0.5), (x + 0.2, z - 0.62), (x - 0.2, z - 0.62)], 0.08, BLACK)
    glow_text(m, f, "GHOST", 5.8, 3.05, 0.62, 0.08, NEON_RED)
    glow_text(m, f, "TRAIN", 10.0, 3.05, 0.62, 0.08, NEON_RED)
    lamp(m, 0, -D / 2 - 1.6, 3.4, "red", 6, 9, True)
    for y in (-0.72, 0.72):  # rails, in at the left and out at the right
        pts = [(-4.0 + y * 0.5, -D / 2 - 2.6, 0.16), (-4.0 + y * 0.5, 0.4 - y, 0.16), (-2.4, 3.2 + y * -0.7, 0.16), (2.4, 3.2 + y * -0.7, 0.16), (4.0 - y * 0.5, 0.4 - y, 0.16), (4.0 - y * 0.5, -D / 2 - 2.6, 0.16)]
        m.tube(pts, 0.035, m.jit(RUST), 5)
    with at(m, 0, 0, 0.12):
        inner(m, (-1.9, -D / 2 + T), (-1.9, 1.6), 0, H, rgb("1E1C22"), (), WOOD, BLACK)
        inner(m, (1.9, -D / 2 + T), (1.9, 1.6), 0, H, rgb("1E1C22"), (), WOOD, BLACK)
        with at(m, -4.0, -D / 2 - 1.2, 0.0):  # one of its cars never went back in
            m.box((0, 0, 0.4), (1.1, 1.5, 0.5), m.jit(BLACK))
            m.box((0, 0.62, 0.85), (1.1, 0.12, 0.7), m.jit(RED))
            for s in (-1, 1):
                m.box((s * 0.52, 0, 0.7), (0.08, 1.4, 0.35), m.jit(RED))
        for x, y, t in ((-7.0, 0.2, -90), (-4.0, 4.7, 180), (4.4, 4.7, 180), (7.0, 0.4, 90)):  # what jumps out, if somebody pays
            with at(m, x, y, 0, math.radians(t)):
                with m.made_of(CLOTH):
                    m.tube([(0, 0, 0.3), (0, 0, 1.2), (0, -0.05, 1.6)], [0.42, 0.24, 0.12], m.jit(ENAMEL if x < 0 else SLATE), 10)
                m.tube([(0, -0.05, 1.58), (0, -0.05, 1.75), (0, -0.05, 1.9)], [0.09, 0.14, 0.06], m.jit(CREAM), 9)
                for s in (-1, 1):
                    m.box((s * 0.05, -0.185, 1.76), (0.04, 0.02, 0.05), BLACK)
        lamp(m, -5.4, 2.8, 1.6, "red", 2.2, 5, True)
        lamp(m, 5.6, 2.6, 1.6, "blue", 1.8, 5, True)
        loot(m, "Bat", 0.2, 4.6, 0.05, 80)
        loot(m, "Shells", 6.6, -3.6, 0.03, 10)
    return m.finish(sag=0, dirt_most=0.5), 26.0, 3.4


def stall(name, seed, words, stripe, prizes):
    def make():
        m = Model(name, seed)
        W, D = 4.4, 2.8
        for sx in (-1, 1):
            for sy in (-1, 1):
                m.box((sx * (W / 2 - 0.05), sy * (D / 2 - 0.05), 1.25), (0.09, 0.09, 2.5), m.jit(BONE))
        F = Frame((-W / 2, -D / 2, 0), (1, 0, 0))
        with m.made_of(WOOD):
            for i in range(12):
                m.fbox(F, W * i / 12, W * (i + 1) / 12 - 0.01, 0, 0.98, -0.04, 0, m.jit(stripe if i % 2 else BONE, 0.07))
            m.box((0, -D / 2 + 0.16, 1.0), (W + 0.1, 0.5, 0.05), m.jit(WALNUT))
            m.box((0, D / 2 - 0.04, 1.25), (W, 0.05, 2.5), m.jit(stripe, 0.08))
        n = 10
        for i in range(n):
            a, b = -W / 2 - 0.25 + (W + 0.5) * i / n, -W / 2 - 0.25 + (W + 0.5) * (i + 1) / n
            with m.made_of(CLOTH):
                c = m.jit(stripe if i % 2 else CREAM, 0.08)
                both(m, [(a, -D / 2 - 0.6, 2.45), (b, -D / 2 - 0.6, 2.45), (b, D / 2 + 0.1, 3.1), (a, D / 2 + 0.1, 3.1)], c)
                both(m, [(a, -D / 2 - 0.6, 2.45), (b, -D / 2 - 0.6, 2.45), ((a + b) / 2, -D / 2 - 0.6, 2.15)][::-1], c)
        m.fbox(F, 0.4, W - 0.4, 2.55, 3.0, 0.4, 0.45, m.jit(BONE))
        m.text(F, words, W / 2, 2.78, 0.32, 0.455, OXIDE)
        shelves(m, Frame((-W / 2, D / 2 - 0.07, 0), (1, 0, 0)), 0.2, W - 0.2, (0.8, 1.35, 1.9), 0.3, BONE, prizes)
        lamp(m, 0, -0.4, 2.2, "lamp", 2.5, 4.5, True)
        loot(m, "Bandage", 0.9, -D / 2 + 0.2, 1.04, 0) if seed % 2 else loot(m, "Shells", -1.0, -D / 2 + 0.2, 1.04, 0)
        return m.finish(sag=0.02), 8.0, 1.6
    return make


# ---- the farm ----

def barn():
    m = Model("FarmBarn", 577)
    W, D, B, H, rise = 13.0, 19.0, 0.08, 4.4, 4.6
    h = House(m, W, D, B, H, 0, 0)
    h.gap("front", W / 2, 0.0, 3.6, 3.5)
    h.gap("back", W / 2, 0.0, 3.2, 3.2)
    h.gap("left", 5.0, 1.0, 1.2, 1.2)
    h.gap("right", 13.0, 1.0, 1.2, 1.2)
    h.walls("battens", OXIDE, rgb("6A5442"), "boards", BONE, rise=rise, ridge="y", stone=True)
    with at(m, 0, 0, 0, math.pi / 2):
        m.gable_roof(D, W, B + H, rise, SLATE, BONE, missing=0.05)
    f = h.out["front"]
    for F, a, w, z in ((f, W / 2, 3.6, 3.5), (h.out["back"], W / 2, 3.2, 3.2)):
        with m.made_of(WOOD):
            for a0, a1 in ((a - w / 2 - 0.16, a - w / 2), (a + w / 2, a + w / 2 + 0.16)):
                m.fbox(F, a0, a1, 0, z, -T, 0.08, m.jit(BONE))
            m.fbox(F, a - w / 2 - 0.16, a + w / 2 + 0.16, z, z + 0.18, -T, 0.08, m.jit(BONE))
    for s in (-1, 1):  # its doors, open since the harvest
        G = Frame(f.pt(W / 2 + s * 1.85, 0, 0.1), f.u * s)
        with m.made_of(WOOD):
            for i in range(9):
                m.fbox(G, i * 0.2, i * 0.2 + 0.19, 0.05, 3.45, -0.03 if s > 0 else 0.0, 0.0 if s > 0 else 0.03, m.jit(OXIDE, 0.12)) if s > 0 else m.fbox(f, W / 2 - 1.85 - (i + 1) * 0.2, W / 2 - 1.86 - i * 0.2, 0.05, 3.45, 0.08, 0.11, m.jit(OXIDE, 0.12))
    flat(m, f, [(W / 2 - 0.7, H + 1.0), (W / 2 + 0.7, H + 1.0), (W / 2 + 0.7, H + 2.4), (W / 2 - 0.7, H + 2.4)], 0.045, BLACK)
    x0, x1, y0, y1 = h.x0 + T, h.x1 - T, h.y0 + T, h.y1 - T
    with m.made_of(SOIL):
        floor(m, x0, x1, y0, y1, B, mix(MUD, DRY, 0.45), tile=1.5, kind=SOIL)
        m.box((0, 0, B - 0.25), (W - 0.1, D - 0.1, 0.46), m.jit(MUD))
    # A loft over the back half, with a stair somebody trusted.
    z = B + 2.75
    with m.made_of(BARE):
        m.planks(x0, x1, 1.0, y1, z, DRY, "x", 0.2, 0.06)
        for y in (1.1, 4.0, 7.0):
            beam(m, (x0, y, z - 0.26), (x1, y, z - 0.26), 0.16, 0.22, m.jit(DRY))
        for y in (1.1, 4.0, 7.0):
            for x in (-3.2, 3.2):
                m.box((x, y, z / 2), (0.2, 0.2, z), m.jit(DRY))
        for y in (-7, -3.6, 1.1, 4.0, 7.0):
            for x in (x0 + 0.1, x1 - 0.1):
                m.box((x, y, (B + H) / 2), (0.2, 0.2, H), m.jit(DRY))
            beam(m, (x0, y, B + H - 0.25), (x1, y, B + H - 0.25), 0.18, 0.24, m.jit(DRY))
        for i in range(13):
            m.box((x0 + 0.65, -2.6 + i * 0.29, B + (i + 1) * 0.105), (1.1, 0.29, (i + 1) * 0.21), m.jit(DRY, 0.12))
    m.tube([(x0 + 1.25, 1.05, z + 0.95), (x1, 1.05, z + 0.95)], 0.04, m.jit(DRY), 6)
    for x in [x0 + 1.25 + i * 1.6 for i in range(7)]:
        m.box((x, 1.05, z + 0.5), (0.08, 0.08, 1.0), m.jit(DRY))
    hay = rgb("B49A58")
    for i, (x, y, k, t) in enumerate(((4.6, 6.8, 0, 0.1), (4.7, 5.6, 0, -0.1), (4.6, 6.3, 1, 0.3), (3.2, 7.4, 0, 1.4), (-4.6, 6.0, 0, 0.2), (-3.4, 7.6, 0, 1.5), (-4.4, 7.4, 1, 0.5))):
        fit(m, "HayBale", x, y, z + 0.06 + k * 0.47, math.degrees(t))
    for x, y, k, t in ((4.8, -6.9, 0, 0), (4.8, -5.7, 0, 0.06), (4.8, -6.3, 1, 0.1), (3.6, -7.4, 0, 1.5), (4.8, -2.6, 0, 0.2)):
        fit(m, "HayBale", x, y, B + 0.02 + k * 0.47, 90 + math.degrees(t))
    for name, x, y, t in (("Barrel", 5.6, -8.4, 0), ("Barrel", 4.8, -8.7, 0), ("SeedBags", -5.3, -8.7, 6), ("RustyDrum", 5.8, -0.6, 0), ("HandTruck", 5.6, -4.3, -100), ("Rack", -5.9, 8.6, 90), ("Chest", 5.6, 8.6, -90), ("WoodStool", 4.0, 2.7, 0),
                          ("Barrel", -5.6, 6.0, 0), ("Trolley", 2.7, 8.7, 4), ("SeedBags", 5.3, 5.9, -90), ("HayBale", -5.4, 3.2, 80)):
        fit(m, name, x, y, B, t)
    filled(m, -5.9, 8.6, 90, (B + 0.43, B + 0.92, B + 1.41), 0.8, (("Jerrycan", 0.36), ("Toolbox", 0.42), ("Lantern", 0.24), ("SprayCans", 0.18), ("WateringCan", 0.24), ("Pot", 0.28)), 0.0)
    for name, x, y, up, t in (("Bucket", 4.5, 3.1, 0, 0), ("Bucket", -4.6, -8.2, 0, 30), ("WateringCan", 3.9, -8.5, 0, 60), ("Basket", 4.8, -8.7, 0.9, 10), ("Toolbox", -5.3, -4.6, 0.66, 85), ("Broom", 5.9, 1.2, 0, 70), ("Jerrycan", -5.7, -5.4, 0, 80),
                              ("Lantern", 5.6, 8.6, 0.36, 0), ("PlasticCrate", 2.85, 8.7, 0.9, 5), ("Apple", 4.75, -8.65, 1.0, 0), ("Vice", 2.4, 8.55, 0.95, 160)):
        small(m, name, x, y, B + up, t)
    for name, x, y, up, t in (("Spade", x0, -7.9, 1.3, 90), ("Sledge", x0, -7.55, 1.4, 90), ("Handsaw", x0, -7.2, 1.6, 90), ("Hose", x1, -1.4, 1.5, -90), ("Crowbar", x0, -6.9, 1.5, 90), ("Spade", x1, -4.9, 1.4, -90), ("Hose", x0, -5.8, 1.6, 90)):
        hang(m, name, x, y, B + up, t)
    for y0_, y1_ in ((1.6, 4.0), (4.2, 6.8)):  # stalls
        for s in (-1, 1):
            for yy in (y0_, y1_):
                for zz in (0.5, 0.9, 1.3):
                    m.box((s * 4.8, yy, B + zz), (3.0, 0.05, 0.18), m.jit(DRY, 0.12))
    bulb(m, 0, -4.0, B + H - 0.1, 0.9, strength=4, reach=8, bad=True)
    bulb(m, 0, 5.2, z - 0.2, 0.3, on=False)
    lamp(m, 0, -D / 2 - 1.5, 3.9, "lamp", 3, 7)
    thing(m, "Drum", -5.4, -7.4, B, 0)
    thing(m, "Tyre", -5.0, -6.3, B, 70)
    thing(m, "Ladder", 5.0, 0.0, B, 80)
    thing(m, "ToolChest", -5.3, -4.6, B, 90)
    loot(m, "Shotgun", -4.4, 7.0, z + 0.09, 30)
    loot(m, "Shells", -3.6, 6.7, z + 0.05, 0)
    loot(m, "Hatchet", 5.2, -4.2, B + 0.03, 120)
    return m.finish(sag=0.0), 32.0, 4.6


def silo():
    m = Model("Silo", 587)
    n, R, H = 18, 2.5, 12.6
    pts = [(R * math.cos(2 * math.pi * i / n), R * math.sin(2 * math.pi * i / n)) for i in range(n + 1)]
    for i in range(n):
        a, b = Vector((*pts[i], -0.3)), Vector((*pts[i + 1], -0.3))
        z = -0.3
        while z < H:
            top = min(z + 1.6, H)
            with m.made_of(BLOCKWORK):
                m.poly([(a.x, a.y, z), (b.x, b.y, z), (b.x, b.y, top), (a.x, a.y, top)], m.jit(CEMENT, 0.06))
            z = top
        for k, (r0, z0, r1, z1) in enumerate(((1.04, H, 0.8, H + 1.0), (0.8, H + 1.0, 0.42, H + 1.7), (0.42, H + 1.7, 0.02, H + 1.95))):
            with m.made_of(TIN):
                m.poly([(a.x * r0, a.y * r0, z0), (b.x * r0, b.y * r0, z0), (b.x * r1, b.y * r1, z1), (a.x * r1, a.y * r1, z1)], m.jit(STEEL, 0.06))
    for z in [0.6 + i * 1.0 for i in range(12)]:
        m.tube([(x * 1.012, y * 1.012, z) for x, y in pts], 0.022, m.jit(RUST), 5, caps=False)
    ladder(m, (0, -R - 0.12, H), (0, -R - 0.12, 1.6), (1, 0, 0), 0.44, m.jit(RUST))
    return m.finish(sag=0), 26.0, 6.5


# ---- the sawmill ----

def log_(m, x0, x1, y, z, r):
    with m.made_of(BARE):
        m.tube([(x0, y, z), ((x0 + x1) / 2, y + m.rng.uniform(-0.05, 0.05), z + 0.02), (x1, y, z)], [r, r * 0.97, r * 0.9], m.jit(WET, 0.16), 9)


def saw_shed():
    """Pell Lumber. The blade came to rest in the middle of a cut."""
    m = Model("SawShed", 593)
    W, D, H = 24.0, 11.0, 4.6
    with m.made_of(BARE):
        for x in [-W / 2 + i * W / 5 for i in range(6)]:
            for y in (-D / 2, 0.0 if abs(x) > 11 else None, D / 2):
                if y is not None:
                    m.box((x, y, H / 2 - 0.2), (0.28, 0.28, H + 0.4), m.jit(DRY))
            for y in (-D / 2, D / 2):
                beam(m, (x, y, H - 0.1), (x, 0, H + 1.9), 0.14, 0.24, m.jit(DRY)) if y < 0 else beam(m, (x, 0, H + 1.9), (x, y, H - 0.1), 0.14, 0.24, m.jit(DRY))
            beam(m, (x, -D / 2, H - 0.2), (x, D / 2, H - 0.2), 0.16, 0.26, m.jit(DRY))
        for y in (-D / 2, D / 2):
            beam(m, (-W / 2, y, H - 0.02), (W / 2, y, H - 0.02), 0.18, 0.26, m.jit(DRY))
    for s in (-1, 1):
        n = 16
        for i in range(n):  # tin on the roof, two sheets gone
            if (s, i) in ((-1, 5), (1, 11), (1, 12)):
                continue
            a, b = -W / 2 - 0.6 + (W + 1.2) * i / n, -W / 2 - 0.6 + (W + 1.2) * (i + 1) / n + 0.05
            m.whole = (0, 1, 0)
            with m.made_of(TIN):
                both(m, [(a, s * (D / 2 + 0.7), H - 0.02), (b, s * (D / 2 + 0.7), H - 0.02), (b, 0, H + 2.24), (a, 0, H + 2.24)], m.jit(RUST if m.rng.random() < 0.25 else STEEL, 0.1))
            m.whole = None
    m.whole = (0, 0, 1)
    sheet(m, Frame((W / 2, D / 2, 0), (-1, 0, 0)), W, 0, H, STEEL, [(9, 12, 0, 3.2)], TIN)
    sheet(m, Frame((-W / 2, D / 2 - 0.03, 0), (1, 0, 0)), W, 0, H, STEEL, [(12, 15, 0, 3.2)], TIN)
    m.whole = None
    # The carriage, a log on it, and the blade.
    for y in (-0.5, 0.5):
        m.box((-1.0, y, 0.32), (17.0, 0.12, 0.14), m.jit(RUST))
        for i in range(12):
            m.box((-9.0 + i * 1.45, y, 0.12), (0.2, 0.3, 0.28), m.jit(DRY))
    m.box((-3.4, 0, 0.55), (5.2, 1.3, 0.24), m.jit(RUST))
    log_(m, -6.0, -0.4, 0.05, 1.08, 0.42)
    n, R, cx, cz = 28, 0.86, 0.1, 1.05
    ring_ = []
    for i in range(n * 2):
        t, r = math.pi * i / n, R if i % 2 else R - 0.07
        ring_.append((cx + r * math.cos(t), cz + r * math.sin(t)))
    for y, flip in ((-0.34, False), (-0.33, True)):
        for i in range(n * 2):
            p, q = ring_[i], ring_[(i + 1) % (n * 2)]
            tri = [(cx, y, cz), (p[0], y, p[1]), (q[0], y, q[1])]
            m.poly(tri[::-1] if flip else tri, m.jit(STEEL, 0.05))
    m.box((0.1, -0.9, 0.7), (0.5, 1.0, 1.1), m.jit(OLIVE))
    m.box((1.6, -1.9, 0.7), (1.4, 0.9, 1.4), m.jit(OLIVE))
    m.tube([(1.6, -1.9, 1.4), (1.6, -1.9, 5.8)], 0.09, m.jit(RUST), 8)
    with m.made_of(SOIL):
        for i in range(5):
            m.tube([(1.6 + i * 0.7, 0.3 * (i % 2), 0.0), (1.6 + i * 0.7, 0.3 * (i % 2), 0.55 - 0.08 * i)], [1.1, 0.12], m.jit(rgb("A88858")), 10)
    for x in (6.4, 9.6):  # boards, stacked with laths between them
        for k in range(7):
            for j in range(6):
                with m.made_of(BARE):
                    m.box((x, 2.6 + j * 0.27, 0.22 + k * 0.13), (2.9, 0.25, 0.07), m.jit(DRY, 0.14))
        for lx in (-1.1, 0, 1.1):
            m.box((x + lx, 3.3, 0.09), (0.1, 1.7, 0.18), m.jit(WET))
    bulb(m, -4.0, 0, H - 0.2, 0.7, strength=5, reach=9, bad=True)
    bulb(m, 7.4, 0, H - 0.2, 0.7, on=False)
    thing(m, "Drum", 11.0, 4.2, 0, 0)
    thing(m, "Drum", 10.3, 4.7, 0, 60)
    thing(m, "HandTruck", 4.4, 4.6, 0, 170)
    thing(m, "ToolChest", -10.6, 4.4, 0, 0)
    loot(m, "Hatchet", -8.6, 3.0, 0.03, 50)
    loot(m, "Bandage", 11.0, 4.2, 0.9, 0)
    return m.finish(sag=0.0), 30.0, 2.6


def burner():
    """Where the sawdust went. In a wind it still smells of smoke."""
    m = Model("Burner", 599)
    n, H = 20, 11.0
    for i in range(n):
        t0, t1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        z = 0.0
        while z < H - 0.01:
            top = z + H / 6
            r0, r1 = 4.6 - 3.0 * z / H, 4.6 - 3.0 * top / H
            if not (i in (14, 15) and z < 1.8):
                q = [(r0 * math.cos(t0), r0 * math.sin(t0), z), (r0 * math.cos(t1), r0 * math.sin(t1), z), (r1 * math.cos(t1), r1 * math.sin(t1), top), (r1 * math.cos(t0), r1 * math.sin(t0), top)]
                with m.made_of(RUSTED):
                    both(m, q, m.jit(RUST, 0.16))
            z = top
        with m.made_of(RUSTED):
            both(m, [(1.6 * math.cos(t0), 1.6 * math.sin(t0), H), (1.6 * math.cos(t1), 1.6 * math.sin(t1), H), (0.9 * math.cos(t1), 0.9 * math.sin(t1), H + 1.1), (0.9 * math.cos(t0), 0.9 * math.sin(t0), H + 1.1)], m.jit(TAR)) if i % 2 else None
    for k in range(6):
        r, z = 4.62 - 3.0 * k / 6, H * k / 6
        ring(m, (0, 0, z + 0.05), (1, 0, 0), (0, 1, 0), r, 0.06, [m.jit(RUST)], 20, 5)
    with m.made_of(SOIL):
        m.tube([(0, 0, 0.0), (0, 0, 0.35)], [3.6, 0.6], m.jit(BLACK), 14)
    lamp(m, 0, 0, 0.9, "lamp", 1.6, 4.5, True)
    m.tube([(0.4, 0.2, 0.32), (0.4, 0.2, 0.38)], [0.5, 0.2], AMBER, 9, mat=GLOW)
    loot(m, "Knife", -1.6, 1.4, 0.2, 40)
    return m.finish(sag=0), 24.0, 5.0


def log_pile():
    m = Model("LogPile", 601)
    r = 0.3
    for row in range(5):
        for i in range(9 - row):
            log_(m, -3.2 + m.rng.uniform(-0.3, 0.2), 3.2 + m.rng.uniform(-0.2, 0.3), (i - (8 - row) / 2) * 0.62, r + row * 0.53, r * m.rng.uniform(0.92, 1.06))
    for s in (-1, 1):
        for x in (-2.2, 2.2):
            m.box((x, s * 2.95, 0.6), (0.16, 0.16, 1.5), m.jit(DRY), rot=(s * 0.12, 0, 0))
    return m.finish(sag=0), 13.0, 1.2


# ---- those who were carried up the hill ----

def graves():
    """Moved here from the valley in the summer of 1954. Where nobody knew the name, there is only a number."""
    m = Model("Graves", 607)
    W, D = 50.0, 38.0
    names = ("LINDQVIST", "HARROW", "PELL", "FARROW", "CASTELLAN", "MARSH", "KLINE", "HOLT", "TAMURA", "BOYD", "CREWE", "ASHBY")
    number, k = 1, 0
    for row in range(8):
        y = -D / 2 + 5.0 + row * 4.2
        for col in range(15):
            x = -W / 2 + 3.4 + col * 3.1 + m.rng.uniform(-0.25, 0.25)
            if abs(x) < 1.9 or m.rng.random() < 0.10:
                continue
            tilt, lean, turn = m.rng.uniform(-0.12, 0.06), m.rng.uniform(-0.07, 0.07), m.rng.uniform(-0.08, 0.08)
            grey = m.jit(mix(STONE, CEMENT, m.rng.random()), 0.12)
            known = row >= 5
            with at(m, x, y, 0, turn):
                keep = m.M
                m.M = keep @ Matrix.Rotation(tilt, 4, "X") @ Matrix.Rotation(lean, 4, "Y")
                w, h_, d = (m.rng.uniform(0.62, 0.8), m.rng.uniform(0.8, 1.15), 0.14) if known else (0.42, m.rng.uniform(0.42, 0.52), 0.13)
                F = Frame((-w / 2, -d / 2, 0), (1, 0, 0))
                with m.made_of(ROCK if known else CONCRETE):
                    shape = m.rng.random() if known else 1.0
                    m.fbox(F, 0, w, -0.3, h_ - (0.2 if shape < 0.7 else 0), -d, 0, grey)
                    if shape < 0.7:
                        arc = [(w / 2 + w / 2 * math.cos(math.pi * i / 8), h_ - 0.2 + (0.26 if shape < 0.4 else 0.16) * math.sin(math.pi * i / 8)) for i in range(9)]
                        m.poly([F.pt(a, z, 0) for a, z in arc], grey)
                        m.poly([F.pt(a, z, -d) for a, z in arc][::-1], grey)
                        for (a, z), (b, y_) in zip(arc, arc[1:]):
                            m.poly([F.pt(a, z, 0), F.pt(a, z, -d), F.pt(b, y_, -d), F.pt(b, y_, 0)], grey)
                if known:
                    if m.rng.random() < 0.55:
                        m.text(F, names[k % len(names)], w / 2, h_ * 0.62, 0.105, 0.003, rgb("3A3834"), thick=0.001)
                        m.text(F, "1954", w / 2, h_ * 0.44, 0.1, 0.003, rgb("3A3834"), thick=0.001)
                    k += 1
                else:
                    m.text(F, str(number), w / 2, h_ * 0.62, 0.17, 0.003, rgb("3A3834"), thick=0.001)
                    number += 1
                m.M = keep
                if known or m.rng.random() < 0.4:
                    with m.made_of(SOIL):
                        m.box((0, -1.0, 0.0), (0.8, 1.8, 0.16), m.jit(MUD, 0.1), taper=0.86)
                if m.rng.random() < 0.06:  # somebody still comes here
                    m.tube([(0.2, -0.3, 0), (0.2, -0.3, 0.16)], 0.045, m.jit(rgb("8A3A2A")), 7)
                    m.tube([(0.2, -0.3, 0.16), (0.2, -0.3, 0.2)], [0.02, 0.004], AMBER, 6, mat=GLOW)
                    lamp(m, 0.2, -0.5, 0.35, "lamp", 1.2, 3.0)
    # An open one at the end of the third row.
    with at(m, 22.6, -D / 2 + 13.4):
        with m.made_of(SOIL):
            m.box((1.2, 0, 0.3), (1.0, 2.3, 0.75), m.jit(MUD), taper=0.4)
            m.poly([(-0.55, -1.05, 0.02), (0.55, -1.05, 0.02), (0.55, 1.05, 0.02), (-0.55, 1.05, 0.02)], rgb("0A0806"))
        for x, y, sx, sy in ((-0.62, 0, 0.14, 2.3), (0.62, 0, 0.14, 2.3), (0, -1.12, 1.3, 0.14), (0, 1.12, 1.3, 0.14)):
            m.box((x, y, 0.05), (sx, sy, 0.12), m.jit(DRY))
    # The house of the family the lake was named after.
    with at(m, 0, D / 2 - 3.0):
        for z, w, d, h_ in ((0.0, 4.6, 4.2, 0.4), (0.4, 4.0, 3.6, 3.0), (3.4, 4.6, 4.2, 0.3)):
            for F, L in ((Frame((-w / 2, -d / 2, 0), (1, 0, 0)), w), (Frame((w / 2, -d / 2, 0), (0, 1, 0)), d), (Frame((w / 2, d / 2, 0), (-1, 0, 0)), w), (Frame((-w / 2, d / 2, 0), (0, -1, 0)), d)):
                sheet(m, F, L, z - (0.4 if z == 0 else 0), z + h_, rgb("8A867A"), (), CONCRETE)
            floor(m, -w / 2, w / 2, -d / 2, d / 2, z + h_, rgb("8A867A"), kind=CONCRETE, tile=2.0)
        for s in (-1, 1):
            m.hexa([(-2.3, s * 2.1 if s > 0 else -2.1, 3.7), (2.3, -2.1 if s < 0 else 2.1, 3.7), (2.3, 0, 3.7), (-2.3, 0, 3.7), (-2.3, 0, 4.7), (2.3, 0, 4.7), (2.3, 0.0, 4.7), (-2.3, 0.0, 4.7)], m.jit(rgb("7C786C"))) if False else None
        F = Frame((-2.0, -1.8, 0), (1, 0, 0))
        m.door(F, 2.0, 0.4, SLATE, CEMENT, 1.1, 2.2, pane=False)
        m.text(F, "PELL", 2.0, 3.05, 0.42, 0.01, rgb("3A3834"))
    # Iron railings, and the place where a car went through them.
    x, y = W / 2 + 1.0, D / 2 + 1.0
    for F, L, gaps in ((Frame((-x, -y, 0), (1, 0, 0)), 2 * x, [(x - 1.6, x + 1.6), (x + 9.0, x + 12.4)]), (Frame((x, -y, 0), (0, 1, 0)), 2 * y, []), (Frame((x, y, 0), (-1, 0, 0)), 2 * x, [(x - 14, x - 11)]), (Frame((-x, y, 0), (0, -1, 0)), 2 * y, [])):
        a = 0.0
        while a < L - 0.01:
            b = min(a + 2.45, L)
            if any(g0 < (a + b) / 2 < g1 or (g0 < a < g1) or (g0 < b < g1) for g0, g1 in gaps):
                a = b
                continue
            m.box(F.pt(a, 0.75, 0), (0.09, 0.09, 1.7), m.jit(BLACK))
            for z in (0.25, 1.3):
                m.fbox(F, a, b, z, z + 0.04, -0.02, 0.02, m.jit(BLACK))
            for i in range(9):
                p = F.pt(a + (b - a) * (i + 0.5) / 9, 0, 0)
                m.tube([p + Vector((0, 0, 0.1)), p + Vector((0, 0, 1.42)), p + Vector((0, 0, 1.56))], [0.011, 0.011, 0.001], m.jit(BLACK), 4, caps=False)
            a = b
    for s in (-1, 1):
        for z0, z1, w in ((-0.3, 2.9, 0.62), (2.9, 3.1, 0.78)):
            with m.made_of(ROCK):
                m.box((s * 1.95, -y, (z0 + z1) / 2), (w, w, z1 - z0), m.jit(STONE))
    thing(m, "IronGate", 0, -y, 0.02, 0)
    thing(m, "GothicStatue", -9.4, 2.0, 0.0, 20)
    thing(m, "GothicStatue", 14.2, -8.6, 0.0, -40)
    note(m, "keeper", (4.0, -y - 2.0, 0))
    return m.finish(sag=0, dirt_most=0.6), 40.0, 1.2


# ---- Camp Stillwater ----

LOG = rgb("6E5238")


def camp_lodge():
    m = Model("CampLodge", 613)
    W, D, B, H, cy, rise = 16.0, 10.4, 0.5, 3.0, 1.4, 3.3
    h = House(m, W, D, B, H, 0, cy)
    way_in(h, "front", 8.0, "DoorPlanks", WET, 1.04, 2.12, double=True)
    way_in(h, "back", 3.0, "DoorPlanks", WET)
    for a in (2.0, 4.9, 11.1, 14.0):
        sash(h, "front", a, 0.9, 1.2, 1.4, WET, up=a == 14.0)
    for a in (6.5, 9.6, 13.0):
        sash(h, "back", a, 0.9, 1.2, 1.4, WET)
    h.walls("clapboard", LOG, PINE, "boards", WET, rise=rise)
    h.room(wood=PINE, ceiling=rgb("8A7050"))
    with at(m, 0, cy, 0):
        m.gable_roof(W, D, B + H, rise, rgb("4A5244"), WET, missing=0.03)
    porch(m, -W / 2 + 0.2, W / 2 - 0.2, h.y0 - 2.3, h.y0, B, 3.05, WET, rgb("4A5244"), 0.0)
    crossing_steps(m, Frame((-W / 2, h.y0 - 2.3, 0), (1, 0, 0)), W / 2, 1.8, B, 2, DRY)
    S = Frame((-2.8, h.y0 - 2.86, 0), (1, 0, 0))
    m.fbox(S, 0, 5.6, 2.78, 3.32, 0, 0.06, m.jit(WET))
    m.text(S, "CAMP STILLWATER", 2.8, 3.05, 0.42, 0.065, CREAM)
    m.chimney(W / 2 - 0.2, cy + 1.0, 0, B + H + rise + 0.6, 1.5, 0.9)
    x0, x1, y0, y1 = h.x0 + T, h.x1 - T, h.y0 + T, h.y1 - T
    inner(m, (-4.6, y0), (-4.6, y1), B, H, PINE, [(6.6, 1.0, 2.1, "DoorPlanks"), (3.0, 2.2, 1.9, None, False, 1.0)], WOOD, WET)
    with at(m, 0, 0, B):
        for y in (cy - 1.9, cy + 1.7):
            with at(m, 1.6, y, 0):
                table(m, 7.6, 0.85, 0.76, PINE)
            for s in (-1, 1):
                bench(m, 1.6, y + s * 0.75, 0, 7.4, PINE)
        with at(m, x1 - 0.5, cy + 0.9, 0, -math.pi / 2):  # the fireplace
            with m.made_of(ROCK):
                m.box((-0.95, 0.1, 1.0), (0.6, 0.8, 2.0), m.jit(STONE))
                m.box((0.95, 0.1, 1.0), (0.6, 0.8, 2.0), m.jit(STONE))
                m.box((0, 0.1, 2.3), (2.5, 0.8, 0.8), m.jit(STONE))
            m.box((0, 0.35, 0.9), (1.5, 0.1, 1.8), BLACK)
            m.box((0, -0.3, 1.86), (2.7, 0.3, 0.1), m.jit(WET))
            for i in range(4):
                log_(m, -0.5, 0.5, -0.1 + i * 0.12, 0.12 + 0.1 * (i % 2), 0.07)
        antlers(m, right_wall(x1, y1), 6.0, 2.62)
        counter(m, x0 + 0.1, -6.0, y0 + 0.2, y0 + 0.9, 0.92, SAGE, ENAMEL)
        with at(m, x0 + 0.5, cy + 0.6, 0, math.pi / 2):
            iron_stove(m, H)
        fit(m, "Fridge", x0 + 0.41, cy + 2.7, 0, 90)
        fit(m, "WhiteCabinet", x0 + 0.3, 0.3, 0, 90)
        small(m, "Kettle", x0 + 0.32, 0.5, 0.98, 70)
        small(m, "Bowl", x0 + 0.32, 0.12, 0.98)
        small(m, "Pot", x0 + 0.5, cy + 0.6, 1.0, 40)
        small(m, "Sink", x0 + 0.62, y0 + 0.55, 0.97)
        fit(m, "BlueDresser", -5.0, 5.0, 0, -90)
        small(m, "Pot", -5.2, 5.0, 0.97, 200)
        fit(m, "TrashBag", -5.05, 1.6, 0, 10)
        fit(m, "PlasticCrate", -7.3, y1 - 0.4, 0, 5)
        fit(m, "PlasticCrate", -7.3, y1 - 0.4, 0.26, -6)
        small(m, "Food", -6.4, y1 - 0.45, 0.47, 5)
        hang(m, "WallClock", -4.75, 0.9, 2.2, -90)
        # In the hall: what fifty children leave behind.
        woven(m, RUG_BROWN, 6.55, cy + 0.9, 1.5, 2.3)
        fit(m, "RockingChair", 6.55, 0.35, 0, 165)
        fit(m, "Bookshelf", -4.2, 4.95, 0, 90)
        filled(m, -4.2, 4.95, 90, (0.11, 0.39, 0.67, 0.96, 1.28, 1.66), 1.2, (("Books", 0.44), ("Books", 0.44), ("Football", 0.24), ("Basket", 0.54), ("Duck", 0.12), ("Lantern", 0.24)))
        fit(m, "Chest", 7.4, -1.6, 0, -90)
        fit(m, "Chest", 7.4, -2.6, 0, -90)
        small(m, "Football", 7.4, -1.5, 0.36)
        for x, y in ((-1.4, cy - 1.9), (3.9, cy - 1.9), (0.4, cy + 1.7), (4.4, cy + 1.7)):
            small(m, "Lantern", x, y, 0.8, x * 50)
        small(m, "Chess", 2.4, cy - 1.9, 0.8, 4)
        small(m, "Bowl", 2.6, cy + 1.7, 0.8)
        small(m, "Apple", 3.0, cy + 1.62, 0.8)
        small(m, "Ukulele", -3.9, -3.3, 0.0, 170)
        small(m, "OldBat", -4.3, -3.3, 0.0)
        small(m, "Basket", 7.4, -2.6, 0.36, 90)
        hang(m, "Dartboard", -4.45, 1.35, 1.75, 90)
        hang(m, "Postcards", 3.3, y1 - 0.05, 1.7, 0, 1.3)
        printed(m, facing(x1, -2.1, -90), 0, 1.75, "pikes", 0.6, 1)
        printed(m, facing(x1, 5.4, -90), 0, 1.7, "visit", 0.65, -2)
        hang(m, "OldTown", -0.05, y1 - 0.05, 1.8)
        hang(m, "Landscape", 6.4, y1 - 0.05, 1.8)
        hang(m, "Hose", x0, 1.2, 1.4, 90)
        shelves(m, left_wall(x0, y0), 0.15, 2.4, (1.6, 2.0), 0.3, PINE)
        L = Frame((-4.54, y0, 0), (1, 0, 0))
        V = Frame((-4.54, y1, 0), (0, -1, 0)) if False else Frame((-4.6 + 0.07, y0, 0), (0, 1, 0))
        N = Frame((-3.9, y1, 0), (1, 0, 0))  # every summer in a frame. The last one hangs crooked.
        for i, year in enumerate(("1979", "1980", "1981", "1982", "1983", "1984")):
            picture(m, N, 0.6 + i * 1.2 + (0.0 if i < 2 else 1.4 if i < 4 else 2.4), 1.75, 0.62, 0.44, rgb("8A8068")) if i in (0, 1) else None
        bulb(m, 1.6, cy - 0.2, H, 0.7, strength=4.5, reach=8, bad=True)
        bulb(m, -6.2, cy, H, 0.5, on=False)
        thing(m, "Lifebuoy", -3.0, y1 - 0.12, 1.5, 0)
        thing(m, "Lifebuoy", 3.6, y1 - 0.12, 1.5, 0) if False else None
        thing(m, "Crate", -6.4, y1 - 0.5, 0, 0)
        loot(m, "Rifle", x1 - 1.0, cy + 0.9, 0.05, 0) if False else None
        loot(m, "Shells", 1.0, cy - 1.9, 0.8, 0)
        loot(m, "Bandage", x0 + 1.0, y0 + 0.5, 0.96, 0)
        loot(m, "Bat", 5.4, cy + 3.6, 0.05, 20)
    crossing_steps(m, h.out["back"], 3.0, 1.4, B, 2, DRY)
    return m.finish(sag=0.0), 26.0, 2.8


def cabin(name, seed, words, up):
    def make():
        m = Model(name, seed)
        W, D, B, H, cy, rise = 6.0, 6.6, 0.42, 2.5, 0.5, 2.0
        h = House(m, W, D, B, H, 0, cy)
        way_in(h, "front", 3.0, "DoorPlanks", WET, ajar=seed % 2 == 0)
        sash(h, "left", 3.3, 0.9, 1.1, 1.2, WET, up=up)
        sash(h, "right", 3.3, 0.9, 1.1, 1.2, WET)
        h.walls("clapboard", mix(LOG, m.jit(OXIDE), 0.25), PINE, "boards", WET, rise=rise, ridge="y")
        h.room(wood=PINE, ceiling=rgb("8A7050"))
        with at(m, 0, cy, 0, math.pi / 2):
            m.gable_roof(D, W, B + H, rise, rgb("4A5244"), WET, missing=0.05)
        crossing_steps(m, h.out["front"], 3.0, 1.5, B, 2, DRY)
        m.text(h.out["front"], words, 3.0, 2.42, 0.26, 0.06, CREAM)
        with at(m, 0, 0, B):
            for sx in (-1, 1):
                for y in (cy + 1.9, cy - 1.7) if sx < 0 else (cy + 1.9,):
                    with at(m, sx * 2.2, y, 0):
                        for z in (0.45, 1.55):  # bunks
                            m.box((0, 0, z), (0.95, 2.0, 0.08), m.jit(DRY))
                            with m.made_of(CLOTH):
                                m.box((0, 0, z + 0.12), (0.88, 1.92, 0.16), m.jit((OLIVE, NAVY, CREAM)[int(z * 10 + y) % 3], 0.1))
                                m.box((0, 0.7 * (1 if y > cy else -1), z + 0.24), (0.55, 0.32, 0.1), m.jit(CREAM), taper=0.85)
                        for px in (-0.45, 0.45):
                            for py in (-0.98, 0.98):
                                m.box((px, py, 1.05), (0.08, 0.08, 2.1), m.jit(DRY))
            thing(m, "Crate", 1.9, cy - 1.2, 0, 90)
            k = seed % 4
            woven(m, (RUG_RED, RUG_BLUE, RUG_BROWN, RUG_BLUE)[k], 0.0, cy + 0.3, 1.3, 2.0)
            fit(m, "Chest", 0.0, h.y1 - T - 0.26)
            fit(m, ("Suitcase1", "Suitcase2")[k % 2], 2.35, cy - 2.3, 0, 150)
            fit(m, ("WoodStool", "Stool", "WoodStool", "SchoolChair")[k], 1.0, cy + 2.4, 0, 30)
            small(m, "Lantern", 1.9, cy - 1.58, 0.47, 20)
            small(m, "Pillows", -2.2, cy + 2.5, 0.7, 4, 0.8)
            small(m, ("Football", "Boombox", "Basket", "Duck")[k], 0.1, h.y1 - T - 0.26, 0.36, 8)
            small(m, ("Ukulele", "OldBat", "TapePlayer", "OldBat")[k], -1.4, cy + 2.95, 0.0, 10)
            small(m, ("Books", "Duck", "Chess", "Books")[k], -2.2, cy - 1.7, 0.7, 80)
            hang(m, ("Dartboard", "Postcards", "Mirror", "Postcards")[k], 0.35, h.y1 - T - 0.03, 1.55)
            printed(m, facing(h.x1 - T, cy - 1.7, -90), 0, 1.55, ("fair", "deep six", "pikes", "glass harbor")[k], 0.5, 2 - k)
            bulb(m, 0, cy, H, 0.4, on=seed % 3 == 0, strength=3, reach=5.5, bad=True)
            loot(m, ("Bandage", "Knife", "Shells", "Cartridges")[seed % 4], 1.9, cy - 1.2, 0.47, 30)
            m.text(Frame((h.x1 - T, h.y0 + T, 0), (0, 1, 0)) if False else Frame((h.x0 + T, h.y1 - T, 0), (1, 0, 0)), ("MOLLY WAS HERE", "3 MORE DAYS", "WHO KEEPS KNOCKING", "GO HOME")[seed % 4], 2.8, 2.1, 0.13, 0.008, ENAMEL, thick=0.001)
        return m.finish(sag=0.0), 14.0, 1.8
    return make


# ---- inside the dam ----

def dam_tunnels():
    """The galleries in the wall. One went in to listen for cracks. Two doors onto the lakebed, a hall of valves in the middle.

    Its floor is z = 0, its middle is the middle of the dam, and the lake is at +Y.
    """
    m = Model("DamTunnels", 617)
    wall_ = rgb("6E6A60")
    y1, y0, H = -0.7, -2.9, 2.5  # the long gallery
    L = 38.0
    doors = (-31.5, 31.5)
    hall = (-9.0, 9.0, -5.3, 4.3)
    m.whole = None
    E = 0.06  # every piece runs on a little behind its neighbour, or the sky comes through the corners as small bright dots

    def skin(F, length, z0, z1, colour, holes=(), before=E, after=E, amount=0.03, cell=1.3, head=E):
        """A wall that runs on behind its neighbours at both ends, below and above. An opening is a little smaller than what is behind it."""
        G = Frame(F.pt(-before, 0, 0), F.u)
        sheet(m, G, before + length + after, z0 - E, z1 + head, colour, [(a + before, b + before, c if c > z0 else z0 - E, d_) for a, b, c, d_ in holes], CONCRETE, 0.0, cell, amount)

    def tunnel_wall(p, q, holes=(), h_=H, before=E, after=E):
        skin(Frame((*p, 0), (q[0] - p[0], q[1] - p[1], 0)), (Vector(q) - Vector(p)).length, 0, h_, wall_, holes, before, after, 0.08, 1.6)
    # Lake side of the gallery (faces -Y), then the other side.
    tunnel_wall((-L, y1), (-9.0, y1), [(-31.5 + L - 0.72, -31.5 + L + 0.72, 0, 2.22)], after=0)
    tunnel_wall((9.0, y1), (L, y1), [(31.5 - 9.0 - 0.72, 31.5 - 9.0 + 0.72, 0, 2.22)], before=0)
    tunnel_wall((L, y0), (9.0, y0), [(L - 23.98, L - 22.02, 0, 2.08)], after=0)
    tunnel_wall((-9.0, y0), (-L, y0), [(-9.0 + 21.0 - 0.98, -9.0 + 21.0 + 0.98, 0, 2.08)], before=0)
    skin(Frame((-L, y0, 0), (0, 1, 0)), 2.2, 0, H, wall_)
    skin(Frame((L, y1, 0), (0, -1, 0)), 2.2, 0, H, wall_)
    for x in (-9.0, 9.0):  # behind the seam where the gallery ends and the hall begins
        sheet(m, Frame((x - 0.15, y1 + 0.02, 0), (1, 0, 0)), 0.3, -E, hall[3], wall_, (), CONCRETE)
    for a, b in ((-L, -9.0), (9.0, L)):
        floor(m, a - (E if a < 0 else 0), b + (E if b > 0 else 0), y0 - E, y1 + E, 0.0, rgb("5A564C"), tile=1.6, kind=CONCRETE)
        floor(m, a - (E if a < 0 else 0), b + (E if b > 0 else 0), y0 - E, y1 + E, H, rgb("5A564C"), tile=1.6, kind=CONCRETE, down=True)
        n = round((b - a) / 3.6)
        for i in range(n + 1):  # ribs
            x = a + (b - a) * i / n
            if min(abs(x - d) for d in doors) < 1.2 or abs(x - 23) < 1.3 or abs(x + 21) < 1.3:
                continue
            with m.made_of(CONCRETE):
                m.box((x, y1 - 0.07, H / 2), (0.3, 0.14, H), m.jit(wall_))
                m.box((x, y0 + 0.07, H / 2), (0.3, 0.14, H), m.jit(wall_))
                m.box((x, (y0 + y1) / 2, H - 0.07), (0.3, y1 - y0, 0.14), m.jit(wall_))
        for z, r, c, kind in ((2.1, 0.09, RUST, RUSTED), (1.86, 0.05, OLIVE, ENAMELLED)):  # pipes along the wall
            with m.made_of(kind):
                m.tube([(a, y0 + 0.28, z), ((a + b) / 2, y0 + 0.28, z), (b, y0 + 0.28, z)], r, m.jit(c), 8)
    for x in doors:  # from the lakebed in
        for s in (-1, 1):
            F = Frame((x - 0.75, y1, 0), (0, 1, 0)) if s < 0 else Frame((x + 0.75, 2.42, 0), (0, -1, 0))
            skin(F, 2.42 - y1, 0, 2.25, wall_, before=0 if s < 0 else 0.02, after=0.02 if s < 0 else 0)
        floor(m, x - 0.75 - E, x + 0.75 + E, y1 + E, 2.44, 0.0, rgb("5A564C"), kind=CONCRETE, tile=1.0)
        floor(m, x - 0.75 - E, x + 0.75 + E, y1, 2.44, 2.25, rgb("5A564C"), kind=CONCRETE, tile=1.0, down=True)
        G = Frame((x + 1.0, 2.42, 0), (-1, 0, 0))
        with m.made_of(RUSTED):
            for a0, a1, z0, z1 in ((0.05, 0.25, 0, 2.4), (1.75, 1.95, 0, 2.4), (0.05, 1.95, 2.25, 2.45)):
                m.fbox(G, a0, a1, z0, z1, -0.1, 0.06, m.jit(RUST))
        leaf(m, Frame((x + 0.75, 2.42, 0), (-1, 0, 0)), 0.75, 0.0, 1.42, 2.2, "DoorSteel", False, ajar=x < 0, d=-0.35)
        m.text(G, "GALLERY " + ("A" if x < 0 else "B"), 1.0, 2.62, 0.24, 0.01, ENAMEL)
        lamp(m, x, 3.0, 2.7, "lamp", 2.5, 6, True)
        m.box((x, 2.5, 2.95), (0.2, 0.14, 0.2), WARM, mat=GLOW)
        with m.made_of(CONCRETE):  # steps down to the mud
            for k in range(5):
                m.box((x, 2.75 + 0.36 * k, -0.7 - 0.24 * k), (2.4 + 0.24 * k, 0.9, 1.4), m.jit(CONC))
    # The hall of valves.
    hx0, hx1, hy0, hh = hall
    for F, l, holes, before, after in ((Frame((hx0, y1 + 0.0, 0), (1, 0, 0)), 18.0, (), 0, 0), (Frame((hx1, hy0, 0), (-1, 0, 0)), 18.0, (), E, E),
                                       (Frame((hx0, hy0, 0), (0, 1, 0)), y1 - hy0, [(y0 - hy0 + 0.03, y1 - hy0 + E, 0, H - 0.03)], E, E),
                                       (Frame((hx1, y1, 0), (0, -1, 0)), y1 - hy0, [(-E, y1 - y0 - 0.03, 0, H - 0.03)], E, E)):
        skin(F, l, 0, hh, wall_, holes, before, after, 0.08, 1.6)
    for a, b, c, d in ((hx0, hx1, -2.92, y1 + E), (hx0 - E, -4.18, hy0 - E, -2.9), (4.18, hx1 + E, hy0 - E, -2.9)):
        floor(m, a, b, c, d, 0.0, rgb("5A564C"), tile=1.6, kind=CONCRETE)
    floor(m, hx0 - E, hx1 + E, hy0 - E, y1 + E, hh, rgb("5A564C"), tile=1.8, kind=CONCRETE, down=True)
    for x, y, way_, l, head in ((-4.2, -2.9, (1, 0), 8.4, 0), (4.2, hy0 - 0.01, (-1, 0), 8.4, E), (-4.2, hy0, (0, 1), 2.4, 0), (4.2, -2.9, (0, -1), 2.4, 0)):  # the sump, and what is left of the lake in it
        skin(Frame((x, y, 0), (*way_, 0)), l, -0.9, 0, mix(wall_, WEED, 0.5), head=head)
    m.poly([(-4.2, hy0, -0.28), (4.2, hy0, -0.28), (4.2, -2.9, -0.28), (-4.2, -2.9, -0.28)], rgb("0C1210"), GLASS)
    floor(m, -4.2 - E, 4.2 + E, hy0 - E, -2.9 + E, -0.62, MUD, kind=SOIL, tile=1.4)
    for x in [-4.2 + i * 1.4 for i in range(7)]:
        m.tube([(x, -2.85, 0), (x, -2.85, 1.0)], 0.022, m.jit(MUSTARD), 6)
    m.tube([(-4.2, -2.85, 1.0), (4.2, -2.85, 1.0)], 0.024, m.jit(MUSTARD), 6)
    for i, x in enumerate((-2.8, 0.0, 2.8)):
        pipe(m, [(x, y1 - 0.02, 3.2), (x, -2.4, 3.2), (x, -3.6, 3.2), (x, -4.2, 2.6), (x, -4.2, 0.6), (x, -4.2, -0.6)], 0.42, TEAL if i != 1 else RUST)
        m.tube([(x, -2.0, 3.2), (x, -2.0, 2.1)], 0.05, m.jit(STEEL), 7)
        ring(m, (x, -2.0, 2.1), (1, 0, 0), (0, 1, 0), 0.36, 0.028, [RED if i != 1 else MUSTARD], 18, 5)
        for t in range(3):
            c, s = math.cos(t * 2.094), math.sin(t * 2.094)
            m.tube([(x, -2.0, 2.1), (x + 0.36 * c, -2.0 + 0.36 * s, 2.1)], 0.016, m.jit(RED), 5)
    with at(m, 7.8, y1 - 0.36, 0, 0):  # the board: which gate is open, and since when
        with m.made_of(ENAMELLED):
            m.box((0, 0, 1.0), (2.0, 0.6, 2.0), m.jit(OLIVE))
        F = Frame((-1.0, -0.302, 0), (1, 0, 0))
        for i in range(10):
            on = i in (2, 7)
            disc(m, F, 0.2 + (i % 5) * 0.4, 1.7 - (i // 5) * 0.3, 0.055, 0.01, AMBER if on else m.jit(BLACK), 10, mat=GLOW if on else PAINTED)
        for i in range(3):
            disc(m, F, 0.35 + i * 0.65, 0.95, 0.2, 0.012, ENAMEL, 14)
            bar(m, F, 0.35 + i * 0.65, 0.95, 0.35 + i * 0.65 + 0.12 * (i - 1), 1.1, 0.012, 0.012, 0.018, RED)
        lamp(m, 0, -0.9, 1.5, "lamp", 2.0, 4)
    # A store on one side, and a corner on the other where somebody has been living.
    for x, w in ((-21.0, 5.0), (23.0, 5.0)):
        rx0, rx1, ry0 = x - w / 2, x + w / 2, -5.0
        skin(Frame((rx1, ry0, 0), (-1, 0, 0)), w, 0, 2.3, wall_)
        skin(Frame((rx0, y0 - 0.3, 0), (1, 0, 0)), w, 0, 2.3, wall_, [(w / 2 - 0.98, w / 2 + 0.98, 0, 2.08)])
        skin(Frame((rx0, ry0, 0), (0, 1, 0)), y0 - 0.3 - ry0, 0, 2.3, wall_)
        skin(Frame((rx1, y0 - 0.3, 0), (0, -1, 0)), y0 - 0.3 - ry0, 0, 2.3, wall_)
        for s in (-1, 1):
            F = Frame((x - 1.0, y0 - 0.3, 0), (0, 1, 0)) if s < 0 else Frame((x + 1.0, y0, 0), (0, -1, 0))
            skin(F, 0.3, 0, 2.1, wall_, before=0, after=0)
        floor(m, x - 1.0 - E, x + 1.0 + E, y0 - 0.3 + E, y0 - E, 0.0, rgb("5A564C"), kind=CONCRETE)
        floor(m, x - 1.0 - E, x + 1.0 + E, y0 - 0.3, y0, 2.1, rgb("5A564C"), kind=CONCRETE, down=True)
        floor(m, rx0 - E, rx1 + E, ry0 - E, y0 - 0.3 + E, 0.0, rgb("5A564C"), kind=CONCRETE, tile=1.4)
        floor(m, rx0 - E, rx1 + E, ry0 - E, y0 - 0.3 + E, 2.3, rgb("5A564C"), kind=CONCRETE, tile=1.4, down=True)
    for i in range(2):
        thing(m, "SteelShelves", -22.6 + i * 1.3, -4.7, 0, 0)
    thing(m, "Drum", -19.2, -4.5, 0, 0)
    thing(m, "ToolChest", -23.0, -3.7, 0, 80)
    with at(m, 24.4, -4.3, 0, math.pi / 2):
        with m.made_of(CLOTH):
            m.box((0, 0, 0.09), (0.85, 1.9, 0.18), m.jit(OLIVE))
            m.box((0.05, -0.2, 0.22), (0.9, 1.3, 0.08), m.jit(SLATE), rot=(0.02, 0.03, 0.05))
    for i in range(9):  # lanterns, nine of them, and none of them his
        m.tube([(21.0 + (i % 5) * 0.28, -4.75 + (i // 5) * 0.3, 0), (21.0 + (i % 5) * 0.28, -4.75 + (i // 5) * 0.3, 0.26)], 0.07, m.jit(RUST), 8)
    C = Frame((25.5, -5.0, 0), (-1, 0, 0))
    m.text(C, "114 WENT IN", 2.5, 1.7, 0.3, 0.006, ENAMEL, 0.02, 0.001)
    m.text(C, "I COUNTED", 2.5, 1.3, 0.3, 0.006, ENAMEL, 0.02, 0.001)
    m.text(Frame((-L, y1, 0), (1, 0, 0)), "DO NOT ANSWER IT", 12.5, 1.5, 0.26, 0.006, ENAMEL, 0.03, 0.001)
    for x, on, bad in ((-35, False, False), (-26.5, True, True), (-16, False, False), (-12, True, False), (14, True, True), (19, False, False), (27.5, True, True), (35.5, False, False)):
        thing(m, "Sconce", x, y1, 1.75, 0, 0.8)
        if on:
            lamp(m, x, y1 - 0.45, 1.95, "lamp", 2.6, 5.5, bad)
            m.tube([(x + 0.12, y1 - 0.2, 2.0), (x + 0.12, y1 - 0.2, 2.1)], 0.035, WARM, 7, mat=GLOW)
    lamp(m, 0, -1.8, 3.4, "lamp", 4, 8, True)
    lamp(m, 0, -4.4, 0.4, "old", 3.0, 5.5, False)  # there is a light down in the water
    lamp(m, 23.6, -4.2, 0.7, "lamp", 1.6, 3.5, True)
    m.tube([(23.4, -4.7, 0), (23.4, -4.7, 0.14)], 0.04, m.jit(CREAM), 8)
    m.tube([(23.4, -4.7, 0.14), (23.4, -4.7, 0.19)], [0.014, 0.002], AMBER, 6, mat=GLOW)
    loot(m, "Shells", 24.9, -3.6, 0.03, 0)
    loot(m, "Bandage", -22.4, -4.65, 0.72, 0)
    loot(m, "Cartridges", -21.0, -4.65, 0.72, 0)
    return m.finish(sag=0, ground=False), 34.0, 1.5


# ---- beside the roads ----

def barrier():
    """The county closed the road at both ends."""
    m = Model("Barrier", 619)
    for x in (-1.5, 1.5):
        for s in (-1, 1):
            m.box((x, s * 0.32, 0.55), (0.1, 0.06, 1.2), m.jit(BONE), rot=(s * 0.5, 0, 0))
    for z in (0.5, 0.95):
        for i in range(9):
            with m.made_of(WOOD):
                m.box((-1.76 + i * 0.44, -0.02, z), (0.44, 0.05, 0.24), m.jit(OXIDE if i % 2 else BONE, 0.07))
    m.box((0, -0.03, 1.5), (1.9, 0.05, 0.7), m.jit(MUSTARD))
    F = Frame((-0.95, -0.056, 0), (1, 0, 0))
    m.text(F, "ROAD CLOSED", 0.95, 1.62, 0.25, 0.002, BLACK)
    m.text(F, "TRI-VALLEY WATER", 0.95, 1.33, 0.16, 0.002, BLACK)
    for x in (-1.5, 1.5):
        m.box((x, 0, 1.2), (0.16, 0.12, 0.14), m.jit(BLACK))
        m.tube([(x, -0.07, 1.34), (x, 0.07, 1.34)], 0.1, AMBER, 10, mat=GLOW)
    note(m, "blinks", (1.5, 0, 1.34))
    return m.finish(sag=0), 6.0, 1.0


def corn_stalk(m, x, y, h, leaves, turn, lean):
    """October corn: dry, taller than anybody, and nobody has come to cut it."""
    dry = (rgb("A58A52"), rgb("8F7442"), rgb("B79A60"), rgb("7A6236"))
    top = (x + math.cos(lean) * 0.16, y + math.sin(lean) * 0.16, h)
    with m.made_of(PLAIN):
        m.tube([(x, y, -0.35), top], [0.021, 0.009], m.jit(dry[1]), 3, caps=False)
        for i in range(leaves):
            z = h * (0.16 + 0.72 * i / leaves)
            a = turn + i * 2.5
            c, s, w, long_ = math.cos(a), math.sin(a), 0.052, 0.52 + 0.2 * ((i * 7) % 3) / 2
            t = z / h
            p = (x + (top[0] - x) * t, y + (top[1] - y) * t)
            colour = m.jit(dry[(i * 5 + int(turn * 3)) % 4], 0.12)
            spine = ((0.0, 0.0, 0.5), (long_ * 0.42, 0.24, 1.0), (long_, -0.26, 0.1))
            for (r0, z0, w0), (r1, z1, w1) in zip(spine, spine[1:]):
                q = [(p[0] + c * r - s * w * k * e, p[1] + s * r + c * w * k * e, z + dz) for r, dz, k, e in ((r0, z0, w0, -1), (r0, z0, w0, 1), (r1, z1, w1, 1), (r1, z1, w1, -1))]
                m.poly(q, colour)
                m.poly(q[::-1], colour)
        for i in range(4):  # the tassel
            a = turn + i * 1.6
            tip = (top[0] + math.cos(a) * 0.13, top[1] + math.sin(a) * 0.13, h + 0.2 + 0.03 * i)
            c, s = math.cos(a + 1.57) * 0.014, math.sin(a + 1.57) * 0.014
            q = [(top[0] - c, top[1] - s, h - 0.04), (top[0] + c, top[1] + s, h - 0.04), tip]
            m.poly(q, dry[3])
            m.poly(q[::-1], dry[3])
        if int(turn * 10) % 3 == 0:
            m.box((x + 0.05, y, h * 0.52), (0.055, 0.055, 0.2), m.jit(dry[2]), rot=(0.0, 0.5, turn), taper=0.4)


def corn(seed):
    """Four metres by four: four rows, and room to walk between them."""
    m = Model("Corn%d" % seed, 700 + seed)
    for row in range(4):
        for i in range(10):
            if m.rng.random() < 0.08:
                continue
            corn_stalk(m, -1.5 + row + m.rng.uniform(-0.07, 0.07), -1.8 + i * 0.4 + m.rng.uniform(-0.09, 0.09), m.rng.uniform(2.05, 2.75), 8, m.rng.uniform(0, 6.28), m.rng.uniform(0, 6.28))
    return m.finish(sag=0, ground=False, dirt_most=0.0), 9.0, 1.4


def corn_far():
    """The same from far away: a few leaves standing for many."""
    m = Model("CornFar", 709)
    dry = (rgb("8F7442"), rgb("7A6236"), rgb("9A8048"))
    with m.made_of(PLAIN):
        for row in range(4):
            x = -1.5 + row
            for i in range(15):
                y, h, a = -1.9 + i * 0.27, m.rng.uniform(1.95, 2.8), m.rng.uniform(-0.8, 0.8)
                w, b = m.rng.uniform(0.07, 0.13), m.rng.uniform(-0.14, 0.14)
                for spread, top in ((w, h), (w * 2.6, h * 0.7)):
                    q = [(x + b - a * spread, y - spread, -0.3), (x + b + a * spread, y + spread, -0.3), (x + b * 1.6, y + b, top)]
                    c = m.jit(dry[(i + row) % 3], 0.12)
                    m.poly(q, c)
                    m.poly(q[::-1], c)
    return m.finish(sag=0, ground=False, dirt_most=0.0), 9.0, 1.4


def scarecrow():
    """It wears a coat somebody in Old Pell would have known."""
    m = Model("Scarecrow", 711)
    m.tube([(0, 0, -0.4), (0.03, 0, 2.5)], 0.045, m.jit(WET), 7)
    m.tube([(-0.95, 0, 1.92), (0.95, 0.02, 2.0)], 0.035, m.jit(WET), 7)
    with m.made_of(CLOTH):
        m.box((0, 0, 1.55), (0.56, 0.3, 0.86), m.jit(rgb("3A3B34")), taper=0.86)
        m.box((0, 0, 0.92), (0.66, 0.34, 0.62), m.jit(rgb("33342E")), taper=0.86)
        for s in (-1, 1):
            m.tube([(s * 0.2, 0, 1.94), (s * 0.62, 0, 1.94), (s * 0.84, 0, 1.78)], [0.12, 0.09, 0.075], m.jit(rgb("3A3B34")), 8)
        m.tube([(0.03, 0, 2.0), (0.03, -0.01, 2.1), (0.05, -0.03, 2.28), (0.08, -0.03, 2.43)], [0.06, 0.13, 0.145, 0.05], m.jit(rgb("8B7A58")), 9)
        m.tube([(0.03, 0, 2.02), (0.03, 0, 2.06)], 0.1, m.jit(WET), 8)
        m.tube([(0.07, -0.02, 2.36), (0.075, -0.02, 2.39)], 0.29, m.jit(rgb("2A241C")), 14)
        m.tube([(0.075, -0.02, 2.38), (0.09, -0.02, 2.56)], [0.16, 0.12], m.jit(rgb("2A241C")), 12)
    for s in (-1, 1):
        m.tube([(0.045 + s * 0.055, -0.17, 2.25), (0.045 + s * 0.055, -0.155, 2.25)], 0.024, BLACK, 8)
        for i in range(5):
            a = -0.5 + i * 0.25
            m.tube([(s * 0.84, 0, 1.78), (s * (0.95 + 0.04 * i), 0.1 * a, 1.62 - 0.02 * i)], [0.008, 0.004], m.jit(MUSTARD), 3)
    return m.finish(sag=0), 6.0, 1.6


def wire_fence():
    m = Model("WireFence", 631)
    L = 4.0
    for x in (-L / 2,):
        m.tube([(x, 0, -0.4), (x, 0, 2.1), (x, 0.3, 2.45)], 0.035, m.jit(STEEL), 6)
    for z in (0.06, 2.05):
        m.tube([(-L / 2, 0, z), (L / 2, 0, z)], 0.02, m.jit(STEEL), 5)
    n = 26
    for i in range(-13, n):
        for s in (-1, 1):
            a0 = -L / 2 + i * L / n * 1.0
            pts = [(a0 + s * 0.0, 0.05), (a0 + 2.0, 2.05)] if s > 0 else [(a0 + 2.0, 0.05), (a0, 2.05)]
            (xa, za), (xb, zb) = pts
            if xa > xb:
                xa, za, xb, zb = xb, zb, xa, za
            if xb < -L / 2 or xa > L / 2:
                continue
            k = (zb - za) / (xb - xa)
            ca, cb = max(xa, -L / 2), min(xb, L / 2)
            both(m, [(ca, 0, za + (ca - xa) * k - 0.006), (cb, 0, za + (cb - xa) * k - 0.006), (cb, 0, za + (cb - xa) * k + 0.006), (ca, 0, za + (ca - xa) * k + 0.006)], m.jit(STEEL))
    for d in (0.1, 0.2, 0.3):
        m.tube([(-L / 2, d, 2.12 + d), (L / 2, d, 2.12 + d)], 0.006, m.jit(RUST), 4)
    return m.finish(sag=0), 7.0, 1.2


def _hospital_sign(m):
    m.tube([(0, 0, -0.3), (0, 0, 2.5)], 0.04, m.jit(STEEL), 7)
    m.box((0, -0.04, 2.15), (0.76, 0.03, 0.76), m.jit(NAVY))
    m.text(Frame((-0.38, -0.057, 0), (1, 0, 0)), "H", 0.38, 2.15, 0.62, 0.002, ENAMEL)


def arrow_sign(name, seed, rows):
    """A post with boards that say where things are."""
    def make():
        m = Model(name, seed)
        for x in (-1.0, 1.0):
            m.box((x, 0, 1.2), (0.1, 0.1, 2.9), m.jit(DRY))
        for i, (words, way_) in enumerate(rows):
            z = 2.4 - i * 0.42
            m.box((0, -0.07, z), (2.5, 0.05, 0.37), m.jit(rgb("2F4A3C"), 0.05))
            F = Frame((-1.25, -0.097, 0), (1, 0, 0))
            m.text(F, words, 1.25 + 0.12 * way_ * -1, z, 0.21, 0.002, ENAMEL)
            a = 1.25 + way_ * 1.08
            flat(m, F, [(a - 0.1 * way_, z - 0.09), (a + 0.09 * way_, z), (a - 0.1 * way_, z + 0.09)][::way_], 0.004, ENAMEL)
        return m.finish(sag=0), 6.0, 1.4
    return make


MODELS = {
    "HouseA": family_house("HouseA", 485, SAGE, BONE, TAR, NAVY),
    "HouseB": family_house("HouseB", 486, rgb("C2B48E"), BONE, rgb("5A3E34"), OXIDE, mirror=True, front_locked=True, lit=False, open_at="living"),
    "HouseC": family_house("HouseC", 487, BLUE, BONE, SLATE, MUSTARD, mirror=True),
    "HouseD": family_house("HouseD", 488, OXIDE, BONE, TAR, TEAL, front_locked=True, lit=False),
    "FarmHouse": family_house("FarmHouse", 491, BONE, SAGE, SLATE, SAGE, lit=False, open_at="living"),
    "Church": church, "Hospital": hospital, "Motel": motel, "FerrisStand": ferris_stand, "FerrisWheel": ferris_wheel, "FerrisCar": ferris_car, "Carousel": carousel,
    "TicketBooth": ticket_booth, "GhostTrain": ghost_train, "StallRings": stall("StallRings", 573, "RING TOSS", RED, (RED, MUSTARD, TEAL, ENAMEL)),
    "StallCorn": stall("StallCorn", 574, "POPCORN", MUSTARD, (CREAM, ENAMEL, RED)), "StallDucks": stall("StallDucks", 575, "HOOK A DUCK", TEAL, (MUSTARD, MUSTARD, ENAMEL)),
    "FarmBarn": barn, "Silo": silo, "SawShed": saw_shed, "Burner": burner, "LogPile": log_pile, "Graves": graves, "CampLodge": camp_lodge,
    "Cabin1": cabin("Cabin1", 614, "HERON", False), "Cabin2": cabin("Cabin2", 615, "LOON", True), "Cabin3": cabin("Cabin3", 616, "OTTER", False), "Cabin4": cabin("Cabin4", 618, "MOTH", True),
    "DamTunnels": dam_tunnels, "Barrier": barrier, "WireFence": wire_fence, "SignHospital": road_sign("SignHospital", 641, _hospital_sign),
    "SignTown": arrow_sign("SignTown", 643, (("MAIN STREET", 1), ("HOSPITAL", 1), ("PELL LAKE", -1))),
    "SignCamp": arrow_sign("SignCamp", 647, (("CAMP STILLWATER", 1), ("SAWMILL", -1), ("CEMETERY", -1))),
    "SignFair": arrow_sign("SignFair", 653, (("COUNTY FAIR", -1), ("MOTEL", 1))),
          "Corn1": lambda: corn(1), "Corn2": lambda: corn(2), "Corn3": lambda: corn(3), "CornFar": corn_far, "Scarecrow": scarecrow}
