"""The machine that takes coins: enamelled steel, a lit glass front with boxes and rolls behind it, a slot, and a tray."""
import math

from kit import *  # noqa: F401,F403
from kit import BLACK, ENAMEL, ENAMELLED, GLOW, MUSTARD, OXIDE, PLAIN, RED, SAGE, STEEL, Frame, Model, rgb

W, D, H = 1.04, 0.82, 1.92
GREEN, CREAM = rgb("2F4A3C"), rgb("E9DFC2")
SHELL, BRASS, WHITE = rgb("A83A26"), rgb("B08A3C"), rgb("E8E2D2")


def machine():
    m = Model("VendingMachine", 907)
    x, y = W / 2, D / 2
    F = Frame((-x, -y, 0), (1, 0, 0))
    with m.made_of(ENAMELLED):
        # Feet, body, a cap that stands out a little, and a dark kick plate.
        for fx in (-x + 0.08, x - 0.08):
            for fy in (-y + 0.08, y - 0.08):
                m.box((fx, fy, 0.03), (0.07, 0.07, 0.06), m.jit(STEEL))
        m.box((0, 0.03, 0.06 + (H - 0.06) / 2), (W, D - 0.06, H - 0.06), m.jit(GREEN, 0.04))
        m.box((0, 0.0, H + 0.02), (W + 0.05, D + 0.05, 0.05), m.jit(CREAM, 0.04))
        m.fbox(F, 0.0, W, 0.06, 0.20, -0.03, 0.02, m.jit(BLACK, 0.1))
        # A frame round the glass, and round the lit sign over it.
        for a0, a1, z0, z1 in ((0.0, W, 1.56, 1.60), (0.0, W, 1.86, 1.90), (0.0, 0.05, 0.20, 1.90), (0.70, 0.75, 0.20, 1.60), (W - 0.05, W, 0.20, 1.90), (0.0, W, 0.44, 0.49)):
            m.fbox(F, a0, a1, z0, z1, -0.03, 0.035, m.jit(CREAM, 0.05))
    # The sign: letters that stand dark before a lamp.
    m.fbox(F, 0.05, W - 0.05, 1.60, 1.86, -0.03, 0.012, rgb("FFE0A8"), mat=GLOW)
    m.text(F, "ROUNDS & BANDAGES", W / 2, 1.765, 0.088, 0.018, SHELL)
    m.text(F, "COIN OPERATED   NO CHANGE GIVEN", W / 2, 1.655, 0.034, 0.018, BLACK)
    # Behind the glass it is lit. Five shelves, wire coils, and what lies in them.
    m.fbox(F, 0.05, 0.70, 0.49, 1.56, -0.028, -0.020, rgb("FFE8BC"), mat=GLOW)
    kinds = (("box", OXIDE), ("roll", WHITE), ("box", MUSTARD), ("shell", SHELL), ("box", SAGE))
    for row in range(5):
        z = 0.52 + row * 0.21
        with m.made_of(ENAMELLED):
            m.fbox(F, 0.05, 0.70, z - 0.012, z, -0.028, 0.012, m.jit(STEEL, 0.1))
            m.fbox(F, 0.05, 0.70, z - 0.030, z - 0.004, 0.010, 0.014, m.jit(CREAM, 0.05))
        what, colour = kinds[(row * 2 + 1) % 5]
        for k in range(4):
            a = 0.13 + k * 0.163
            what, colour = kinds[(row * 3 + k * 2) % 5]
            if (row, k) in ((1, 2), (3, 0)):
                continue  # sold out
            if what == "box":
                m.fbox(F, a - 0.052, a + 0.052, z, z + 0.105, -0.026, 0.004, m.jit(colour, 0.1))
                m.fbox(F, a - 0.040, a + 0.040, z + 0.035, z + 0.080, 0.004, 0.006, m.jit(CREAM, 0.05))
            elif what == "roll":
                p = [F.pt(a - 0.036, z + 0.045, -0.006), F.pt(a + 0.036, z + 0.045, -0.006)]
                m.tube(p, 0.044, m.jit(WHITE, 0.05), 12)
            else:
                for s in (-0.036, -0.012, 0.012, 0.036):
                    m.tube([F.pt(a + s, z, -0.004), F.pt(a + s, z + 0.018, -0.004)], 0.0105, m.jit(BRASS, 0.05), 8)
                    m.tube([F.pt(a + s, z + 0.018, -0.004), F.pt(a + s, z + 0.075, -0.004)], 0.0100, m.jit(SHELL, 0.08), 8)
        m.text(F, "A" if row == 4 else "BCDE"[3 - row], 0.075, z - 0.017, 0.022, 0.015, BLACK)
    # The right side: a slot, keys, a button to get it back, and a slip of paper somebody has taped on.
    with m.made_of(ENAMELLED):
        m.fbox(F, 0.75, W - 0.05, 0.49, 1.56, -0.03, 0.004, m.jit(GREEN, 0.05))
        m.fbox(F, 0.795, 0.945, 1.33, 1.47, 0.004, 0.016, m.jit(STEEL, 0.05))
        m.fbox(F, 0.866, 0.874, 1.365, 1.435, 0.016, 0.018, BLACK)
        m.fbox(F, 0.795, 0.945, 0.98, 1.24, 0.004, 0.014, m.jit(STEEL, 0.05))
        for r in range(4):
            for c in range(3):
                m.fbox(F, 0.808 + c * 0.045, 0.842 + c * 0.045, 1.182 - r * 0.058, 1.222 - r * 0.058, 0.014, 0.024, m.jit(CREAM if (r, c) != (3, 2) else SHELL, 0.06))
        m.fbox(F, 0.81, 0.93, 0.62, 0.74, 0.004, 0.010, BLACK)
        m.fbox(F, 0.80, 0.94, 0.60, 0.62, 0.004, 0.035, m.jit(STEEL, 0.05))
        # The tray, with a flap that hangs crooked.
        m.fbox(F, 0.10, 0.66, 0.235, 0.415, -0.03, 0.006, BLACK)
        m.fbox(F, 0.11, 0.65, 0.29, 0.41, 0.010, 0.020, m.jit(STEEL, 0.05), d1_top=0.012)
    m.text(F, "COINS", 0.87, 1.495, 0.036, 0.008, CREAM)
    m.text(F, "PUSH", 0.38, 0.35, 0.05, 0.021, CREAM)
    m.fbox(F, 0.80, 0.93, 0.79, 0.93, 0.004, 0.006, m.jit(CREAM, 0.03))
    m.text(F, "KICK IT\nTWICE", 0.865, 0.862, 0.032, 0.008, BLACK)
    m.finish(sag=0.0, dirt_height=0.16)
    import bpy
    return bpy.data.objects["VendingMachine"], 4.2, 1.1


MODELS = {"VendingMachine": machine}
