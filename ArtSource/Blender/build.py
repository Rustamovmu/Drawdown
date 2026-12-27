"""Builds one Pell Lake model.

blender --background --factory-startup --python build.py -- <model> <project folder> <preview folder>
"""
import json
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402
from kit import *  # noqa: E402,F403
import country  # noqa: E402
import dog  # noqa: E402
import gun_club  # noqa: E402
import houses  # noqa: E402
import landmarks  # noqa: E402
import refill  # noqa: E402
import main_street  # noqa: E402
import low_town  # noqa: E402
import old_pell  # noqa: E402
import parts  # noqa: E402
import places  # noqa: E402
import den  # noqa: E402
import places_kit  # noqa: E402
import recorder  # noqa: E402
import vending  # noqa: E402
import watch  # noqa: E402


def wren_house():
    """The dam keeper's house: a low cottage with a gauge room looking at the water."""
    m = Model("WrenHouse", 11)
    W, D, H, B, rise = 8.0, 6.4, 2.65, 0.45, 2.1
    x, y = W / 2, D / 2
    front, right = Frame((-x, -y, B), (1, 0, 0)), Frame((x, -y, B), (0, 1, 0))
    back, left = Frame((x, y, B), (-1, 0, 0)), Frame((-x, y, B), (0, -1, 0))
    m.core(-x, x, -y, y, -0.1, B + H, rise)
    for F, L in ((front, W), (right, D), (back, W), (left, D)):
        m.stones(Frame(F.o - Vector((0, 0, B)), F.u), L, B)
        m.fbox(F, -0.03, L + 0.03, -0.03, 0.13, 0, 0.055, m.jit(BONE, 0.04))

    def hole(a, z, w, h):
        return (a - w / 2 - 0.08, a + w / 2 + 0.08, z - h / 2 - 0.05, z + h / 2 + 0.12)
    m.clapboard(front, W, H, BLUE, [hole(1.5, 1.45, 1.1, 1.25), (2.94, 4.08, 0, 2.2)])
    m.clapboard(right, D, H, BLUE, [hole(4.4, 1.5, 0.9, 1.1)], gable=rise)
    m.clapboard(back, W, H, BLUE, [hole(2.0, 1.5, 0.9, 1.1), hole(5.6, 1.6, 0.7, 0.8)])
    m.clapboard(left, D, H, BLUE, [hole(1.9, 1.5, 0.9, 1.1), hole(4.5, 1.5, 0.9, 1.1), hole(3.2, 3.35, 0.6, 0.75)], gable=rise)
    m.window(front, 1.5, 1.45, 1.1, 1.25, BONE)
    m.door(front, 3.5, 0.05, m.jit(MUSTARD), BONE)
    m.window(right, 4.4, 1.5, 0.9, 1.1, BONE, lit=False)
    m.window(back, 2.0, 1.5, 0.9, 1.1, BONE, lit=False)
    m.window(back, 5.6, 1.6, 0.7, 0.8, BONE, bars=(1, 0))
    m.window(left, 1.9, 1.5, 0.9, 1.1, BONE, lit=False, curtain=0.5)
    m.window(left, 4.5, 1.5, 0.9, 1.1, BONE)
    m.window(left, 3.2, 3.35, 0.6, 0.75, BONE, bars=(1, 1), curtain=0.15)
    for cx in (-x, x):
        for cy in (-y, y):
            m.box((cx, cy, B + H / 2), (0.13, 0.13, H), m.jit(BONE, 0.05))
    m.gable_roof(W, D, B + H, rise, TAR, BONE)

    # Gauge room: a wing pushed out at the right with a wide window, for watching the lake level.
    gw, gd, gr = 2.9, 1.7, 1.45
    gx = x - gw / 2 - 0.25
    gf = Frame((gx - gw / 2, -y - gd, B), (1, 0, 0))
    m.core(gx - gw / 2, gx + gw / 2, -y - gd, -y + 0.1, -0.1, B + H - 0.1)
    m.poly([gf.pt(0, H - 0.1, -0.02), gf.pt(gw, H - 0.1, -0.02), gf.pt(gw / 2, H - 0.1 + gr, -0.02)], TAR)
    m.stones(Frame((gx - gw / 2, -y - gd, 0), (1, 0, 0)), gw, B)
    m.clapboard(gf, gw, H - 0.1, BLUE, [hole(gw / 2, 1.5, 2.0, 1.2)], gable=gr)
    m.window(gf, gw / 2, 1.5, 2.0, 1.2, BONE, bars=(3, 1), curtain=0.1)
    for F in (Frame((gx + gw / 2, -y - gd, B), (0, 1, 0)), Frame((gx - gw / 2, -y, B), (0, -1, 0))):
        m.stones(Frame(F.o - Vector((0, 0, B)), F.u), gd, B)
        m.clapboard(F, gd, H - 0.1, BLUE)
    for cx in (gx - gw / 2, gx + gw / 2):
        m.box((cx, -y - gd, B + H / 2 - 0.05), (0.13, 0.13, H - 0.1), m.jit(BONE, 0.05))
    keep = m.M
    m.M = Matrix.Translation((gx, -y - gd / 2 + 0.45, 0)) @ Matrix.Rotation(math.pi / 2, 4, "Z")
    m.gable_roof(gd + 0.9, gw, B + H - 0.1, gr, TAR, BONE, eave=0.28, verge=0.25)
    m.M = keep

    # Porch across the rest of the front.
    px0, px1, py = -x - 0.05, gx - gw / 2 - 0.08, -y - 1.75
    m.planks(px0, px1, py, -y, B - 0.04, DRY, along="y", width=0.13)
    m.box(((px0 + px1) / 2, py + 0.03, B - 0.14), (px1 - px0, 0.05, 0.17), m.jit(BONE))
    posts = [px0 + 0.12, px0 + 1.75, px1 - 1.55, px1 - 0.12]
    for i, a in enumerate(posts):
        m.box((a, py + 0.12, B + 1.12), (0.105, 0.105, 2.24), m.jit(BONE, 0.06), rot=(0, 0.012 * (-1) ** i, 0))
        m.box((a, py + 0.12, B + 0.1), (0.15, 0.15, 0.2), m.jit(BONE, 0.06))
        m.box((a, py + 0.12, B / 2 - 0.1), (0.24, 0.24, B), m.jit(STONE, 0.12))
        for s in (-1, 1):
            m.box((a + s * 0.16, py + 0.12, B + 2.08), (0.36, 0.05, 0.05), m.jit(BONE), rot=(0, s * 0.78, 0))
    m.box(((px0 + px1) / 2, py + 0.12, B + 2.28), (px1 - px0, 0.11, 0.15), m.jit(BONE))
    m.slope((px0 - 0.2, py - 0.22, B + 2.27), (px1 + 0.02, py - 0.22, B + 2.27), (px0 - 0.2, -y + 0.02, B + 2.72), (px1 + 0.02, -y + 0.02, B + 2.72), OXIDE)
    for a0, a1 in ((posts[0], posts[1]), (posts[2], posts[3])):
        m.box(((a0 + a1) / 2, py + 0.12, B + 0.86), (a1 - a0, 0.07, 0.05), m.jit(BONE))
        m.box(((a0 + a1) / 2, py + 0.12, B + 0.16), (a1 - a0, 0.05, 0.05), m.jit(BONE))
        n = int((a1 - a0) / 0.15)
        for i in range(1, n):
            if (a0, i) == (posts[0], 6):
                continue
            m.box((a0 + (a1 - a0) * i / n, py + 0.12, B + 0.51), (0.032, 0.032, 0.66), m.jit(BONE, 0.08), rot=(0, m.rng.uniform(-0.03, 0.03), 0))
    sx = (posts[1] + posts[2]) / 2
    for i in range(3):
        m.box((sx, py - 0.14 - i * 0.27, B - 0.17 - i * 0.145), (1.35, 0.3, 0.045), m.jit(DRY, 0.15), rot=(0.01, 0.008 * (i - 1), 0))
    for s in (-1, 1):
        m.box((sx + s * 0.6, py - 0.4, B / 2 - 0.1), (0.045, 0.9, 0.2), m.jit(WET), rot=(0.48, 0, 0))

    m.chimney(-1.9, 0.9, B + H + 0.9, B + H + rise + 0.75)
    m.gutter(-x - 0.3, x + 0.3, y + 0.42, B + H - 0.28, x + 0.1)
    # Rooftop aerial, pointed at the only station in range.
    ax, ay, az = 1.3, 0.35, B + H + rise - 0.25
    m.tube([(ax, ay, az), (ax + 0.05, ay, az + 1.75)], 0.016, STEEL, 5)
    m.tube([(ax - 0.5, ay - 0.35, az + 1.66), (ax + 0.62, ay + 0.35, az + 1.7)], 0.01, STEEL, 4)
    for i in range(6):
        t, r = i / 5, 0.42 - i * 0.045
        c = Vector((ax - 0.45 + t * 1.0, ay - 0.32 + t * 0.62, az + 1.665 + t * 0.03))
        s = Vector((-0.53, 0.85, 0.12 if i == 4 else 0)) * r
        m.tube([c - s, c + s], 0.007, STEEL, 4)

    # The lake gauge: 4 m of numbered board that used to stand in deep water.
    G = Frame((posts[0] - 0.75, py - 0.35, 0), (1, 0, 0))
    m.box(G.pt(0.15, 1.75, -0.07), (0.12, 0.1, 3.9), m.jit(WET))
    m.fbox(G, 0, 0.3, 0.1, 3.6, 0, 0.03, ENAMEL)
    for i in range(35):
        big = i % 5 == 0
        m.fbox(G, 0 if i % 2 else 0.0, 0.17 if big else 0.09, 0.12 + i * 0.1, 0.17 + i * 0.1, 0.028, 0.036, RED if big else BLACK)
        if big:
            m.text(G, str(12 + i // 5), 0.235, 0.17 + i * 0.1, 0.13, 0.034, BLACK)
    # Firewood, stacked by someone careful.
    for row in range(6):
        for i in range(11 - row % 2):
            c = Vector((x + 0.42, -0.9 + i * 0.2 + (row % 2) * 0.1, 0.12 + row * 0.165))
            r = m.rng.uniform(0.075, 0.098)
            m.tube([c - Vector((0.24, 0, 0)), c + Vector((0.24 + m.rng.uniform(-0.05, 0.05), 0, 0))], r, m.jit(DRY, 0.22), 7)
    # Porch chair and a pair of rubber boots by the door.
    cx, cy = px0 + 1.0, -y - 0.75
    m.box((cx, cy, B + 0.42), (0.5, 0.46, 0.04), m.jit(SAGE), rot=(0.06, 0, 0.35))
    m.box((cx - 0.08, cy + 0.24, B + 0.76), (0.5, 0.04, 0.62), m.jit(SAGE), rot=(-0.22, 0, 0.35))
    for a, b in ((-0.2, -0.2), (0.22, -0.12), (-0.26, 0.14), (0.14, 0.26)):
        m.box((cx + a, cy + b, B + 0.2), (0.04, 0.04, 0.42), m.jit(SAGE))
    for i in (0, 1):
        bx = -x + 4.25 + i * 0.16
        m.tube([(bx, -y - 0.2, B), (bx + i * 0.03, -y - 0.2, B + 0.34)], [0.055, 0.07], m.jit(RED), 7)
        m.box((bx, -y - 0.27, B + 0.035), (0.1, 0.2, 0.07), m.jit(RED))
    parts.plot(m, -4.6, 4.6, -7.0, 5.0, -1.6, -4.6)
    return m.finish(sag=0.10, lean=(0.03, 0)), 13.5, 2.1


def bait_shop():
    """A shed on pilings that has had no lake for a month."""
    m = Model("BaitShop", 23)
    W, D, H, B = 6.4, 4.6, 2.7, 0.75
    x, y = W / 2, D / 2
    for px in (-x + 0.15, -1.0, 1.1, x - 0.15):
        for py in (-y - 1.3, -y + 0.2, y - 0.2):
            m.tube([(px, py, -0.4), (px + m.rng.uniform(-0.04, 0.04), py, B)], [0.13, 0.115], m.jit(WET, 0.15), 8)
    m.planks(-x - 0.15, x + 0.15, -y - 1.5, y + 0.05, B, DRY, along="y", width=0.17, gone=0.02)
    m.box((0, -y - 1.47, B - 0.13), (W + 0.3, 0.07, 0.2), m.jit(WET))
    z = B + 0.03
    front, right = Frame((-x, -y, z), (1, 0, 0)), Frame((x, -y, z), (0, 1, 0))
    back, left = Frame((x, y, z), (-1, 0, 0)), Frame((-x, y, z), (0, -1, 0))
    m.core(-x, x, -y, y, z, z + H - 0.35)
    hatch = (2.6, 5.2, 0.95, 2.05)
    m.battens(front, W, H + 0.25, SAGE, [(0.78, 1.92, 0, 2.2), hatch])
    m.battens(right, D, H - 0.2, SAGE, [(1.7, 2.8, 0.9, 1.9)])
    m.battens(back, W, H - 0.55, SAGE)
    m.battens(left, D, H - 0.2, SAGE)
    m.door(front, 1.35, 0.03, m.jit(OXIDE), BONE)
    m.window(right, 2.25, 1.4, 0.95, 0.9, BONE, bars=(1, 0))

    # Serving hatch, propped open with a broken oar.
    a0, a1, z0, z1 = hatch
    m.fbox(front, a0, a1, z0, z1, -0.05, 0.0, rgb("FFB45C"), GLOW)
    for i, (h, w) in enumerate(((0.3, 0.16), (0.42, 0.12), (0.24, 0.2), (0.36, 0.14), (0.46, 0.1), (0.28, 0.18))):
        m.fbox(front, a0 + 0.2 + i * 0.4, a0 + 0.2 + i * 0.4 + w, z0 + 0.04, z0 + 0.04 + h, 0.002, 0.02, BLACK)
    m.fbox(front, a0, a1, z0 + 0.72, z0 + 0.755, 0.002, 0.03, m.jit(WET))
    m.fbox(front, a0 - 0.12, a1 + 0.12, z0 - 0.07, z0, -0.02, 0.38, m.jit(DRY))
    for e0, e1 in ((a0 - 0.1, a0), (a1, a1 + 0.1)):
        m.fbox(front, e0, e1, z0, z1, -0.02, 0.07, m.jit(BONE))
    hinge, lip = z1 + 0.06, 1.05
    steps = 9
    for i in range(steps):
        s0, s1 = a0 - 0.1 + (a1 - a0 + 0.2) * i / steps, a0 - 0.1 + (a1 - a0 + 0.2) * (i + 1) / steps
        m.hexa([front.pt(s0, hinge + 0.42, lip), front.pt(s1, hinge + 0.42, lip), front.pt(s1, hinge, 0.05), front.pt(s0, hinge, 0.05),
                front.pt(s0, hinge + 0.46, lip), front.pt(s1, hinge + 0.46, lip), front.pt(s1, hinge + 0.04, 0.05), front.pt(s0, hinge + 0.04, 0.05)],
               m.jit(RED if i % 2 else ENAMEL, 0.1))
    m.tube([front.pt(a1 - 0.1, z0 - 0.02, 0.3), front.pt(a1 - 0.02, hinge + 0.4, lip - 0.06)], 0.022, m.jit(DRY), 6)

    # Corrugated roof in loose sheets, higher at the front and rusting from the low edge.
    zf, zb, yf, yb = z + H + 0.28, z + H - 0.52, -y - 0.45, y + 0.4
    sheet, px = 0.92, -x - 0.35
    while px < x + 0.3:
        dz, skew, base = m.rng.uniform(0, 0.03), m.rng.uniform(-0.05, 0.05), m.jit(STEEL, 0.14)
        n = 12
        for i in range(n):
            xa, xb = px + sheet * i / n, px + sheet * (i + 1) / n
            ha, hb = (0.022 if i % 2 else -0.022), (-0.022 if i % 2 else 0.022)
            for j in range(4):
                ya, yc = yf + skew + (yb - yf) * j / 4, yf + skew + (yb - yf) * (j + 1) / 4
                za, zc = zf + (zb - zf) * j / 4 + dz, zf + (zb - zf) * (j + 1) / 4 + dz
                k = min(1, max(0, (j - 0.6) / 3 + m.rng.uniform(-0.25, 0.3)))
                shade = tuple(base[c] * (1 - k) + RUST[c] * k for c in range(3))
                quad = [(xa, ya, za + ha), (xb, ya, za + hb), (xb, yc, zc + hb), (xa, yc, zc + ha)]
                m.poly(quad, shade)
                m.poly([Vector(p) - Vector((0, 0, 0.008)) for p in quad][::-1], shade)
        px += sheet - 0.06
    m.box((0, yf + 0.08, zf - 0.13), (W + 0.6, 0.05, 0.17), m.jit(BONE))
    # A tyre and two bricks hold the loose corner down.
    ring = [Vector((1.9 + 0.29 * math.cos(t), 0.7 + 0.29 * math.sin(t), 0)) for t in (2 * math.pi * i / 12 for i in range(13))]
    slope = (zb - zf) / (yb - yf)
    m.tube([p + Vector((0, 0, zf + (p.y - yf) * slope + 0.13)) for p in ring], 0.095, m.jit(BLACK), 7, caps=False)

    # Homemade sign: three boards on two posts, lettered by hand and starting to slide.
    S = Frame((-2.35, yf + 0.18, zf + 0.12), (1, 0, 0.0))
    for i in range(3):
        slip = 0.05 if i == 2 else 0
        shade, s0, s1 = m.jit(MUSTARD, 0.1), -0.06 * (i % 2), 4.5 + 0.09 * (i == 1)
        for k in range(12):
            m.fbox(S, s0 + (s1 - s0) * k / 12, s0 + (s1 - s0) * (k + 1) / 12, i * 0.29 - slip, i * 0.29 + 0.28 - slip, 0, 0.035, shade)
    for a in (0.5, 3.9):
        m.fbox(S, a, a + 0.09, -0.3, 0.98, -0.08, 0, m.jit(WET))
    m.text(S, "BAIT & LINE", 2.25, 0.44, 0.66, 0.046, BLACK, wobble=0.018)

    # Buoys nobody has needed since the water went down.
    for i, c in enumerate((RED, ENAMEL, MUSTARD, RED, SAGE, ENAMEL)):
        a, h = 0.55 + i * 0.66, 1.95 - (i % 3) * 0.24
        p = left.pt(a, h, 0.17)
        m.tube([p + Vector((0, 0, 0.45)), p + Vector((0, 0, 0.2))], 0.009, DRY, 4)
        m.tube([p + Vector((0, 0, 0.2)), p + Vector((0, 0, 0.1)), p - Vector((0, 0, 0.12)), p - Vector((0, 0, 0.2))], [0.03, 0.1, 0.1, 0.03], m.jit(c, 0.12), 9)
        m.tube([p + Vector((0, 0, 0.0)), p - Vector((0, 0, 0.06))], 0.104, m.jit(BLACK if c != BLACK else RED), 9, caps=False)
    # Ice chest, crates and a leaning rod rack.
    m.box((-x + 0.55, -y - 0.62, z + 0.42), (0.95, 0.62, 0.8), m.jit(ENAMEL), rot=(0, 0, 0.04))
    m.box((-x + 0.55, -y - 0.62, z + 0.86), (1.0, 0.67, 0.09), m.jit(BLUE), rot=(0.02, 0, 0.04))
    m.text(Frame((-x + 0.12, -y - 0.94, z), (1, 0.04, 0)), "ICE", 0.42, 0.45, 0.3, 0.012, RED)
    for i, (cx, cy, cz, r) in enumerate(((2.5, -2.9, 0, 0.1), (2.55, -2.85, 0.31, -0.14), (1.95, -3.05, 0, 0.5))):
        for s in (-1, 1):
            for k in range(3):
                off = Matrix.Rotation(r, 3, "Z") @ Vector((0, s * 0.17, 0))
                m.box((cx + off.x, cy + off.y, z + cz + 0.05 + k * 0.1), (0.5, 0.018, 0.075), m.jit(DRY, 0.2), rot=(0, 0, r))
                off = Matrix.Rotation(r, 3, "Z") @ Vector((s * 0.24, 0, 0))
                m.box((cx + off.x, cy + off.y, z + cz + 0.05 + k * 0.1), (0.018, 0.34, 0.075), m.jit(DRY, 0.2), rot=(0, 0, r))
    for i in range(5):
        bx = 0.02 + i * 0.09 - x + 2.15
        m.tube([(bx, -y - 0.3, z), (bx + 0.06 * i, -y - 0.07, z + 2.1 + 0.1 * (i % 2))], [0.014, 0.005], m.jit(WET, 0.3), 5)
    for i in range(4):
        m.box((-1.85, -y - 1.62 - i * 0.28, B - 0.13 - i * 0.18), (1.2, 0.3, 0.05), m.jit(DRY, 0.16), rot=(0, 0.01 * (i - 1), 0))
    for s in (-1, 1):
        a, b = Vector((-1.85 + s * 0.5, -y - 1.5, B - 0.16)), Vector((-1.85 + s * 0.5, -y - 2.62, -0.04))
        w, up = Vector((0.025, 0, 0)), Vector((0, 0, 0.2))
        m.hexa([b - w - up, b + w - up, a + w - up, a - w - up, b - w, b + w, a + w, a - w], m.jit(WET))
    return m.finish(sag=0.07, lean=(-0.09, 0.02)), 13.5, 2.5


def streetlamp():
    """A steel lamp bolted to a timber power pole. Wires are added in Unity between poles."""
    m = Model("Streetlamp", 5)
    pole = [(0, 0, -0.5), (0.02, 0, 2.2), (0.0, 0.03, 5.0), (0.05, 0.04, 7.6)]
    m.tube(pole, [0.165, 0.15, 0.13, 0.11], WET, 10)
    m.box((0.17, 0.04, 7.05), (0.09, 1.9, 0.12), m.jit(DRY), rot=(0.025, 0, 0))
    for s in (-1, 1):
        m.tube([(0.17, 0.04 + s * 0.55, 7.0), (0.17, 0.04, 6.45)], 0.018, STEEL, 5)
        for a in (0.45, 0.86):
            p = Vector((0.17, 0.04 + s * a, 7.1 + s * a * 0.025))
            m.tube([p, p + Vector((0, 0, 0.07)), p + Vector((0, 0, 0.1)), p + Vector((0, 0, 0.17))], [0.02, 0.05, 0.035, 0.045], m.jit(SAGE), 8)
    m.tube([(-0.30, 0.08, 5.55), (-0.30, 0.08, 5.62), (-0.30, 0.08, 6.28), (-0.30, 0.08, 6.34)], [0.17, 0.2, 0.2, 0.12], m.jit(STEEL), 12)
    # Lamp arm: comes out over the road (-Y) with a proper swan neck.
    arm = [(0, -0.12, 4.55), (0, -0.45, 4.98), (0, -0.95, 5.22), (0, -1.45, 5.2), (0, -1.72, 5.02), (0, -1.78, 4.86)]
    m.tube(arm, 0.027, m.jit(STEEL), 7)
    m.tube([(0, -0.12, 5.12), (0, -0.62, 5.08)], 0.014, STEEL, 5)
    for h in (4.55, 5.12):
        m.tube([(0.005, 0.02, h - 0.03), (0.005, 0.02, h + 0.03)], 0.155, m.jit(RUST), 10)
    c = Vector((0, -1.78, 4.8))
    shade = [(0.055, 0.1), (0.075, 0.03), (0.2, -0.03), (0.33, -0.12), (0.345, -0.145)]
    m.tube([c + Vector((0, 0, h)) for _, h in shade], [r for r, _ in shade], m.jit(BLUE), 16, caps=False)
    m.tube([c + Vector((0, 0, h - 0.006)) for _, h in shade[::-1]], [r * 0.97 for r, _ in shade[::-1]], ENAMEL, 16, caps=False, inside=True)
    m.tube([c + Vector((0, 0, h)) for h in (-0.02, -0.07, -0.15, -0.2)], [0.03, 0.075, 0.075, 0.03], rgb("FFB45C"), 10, mat=GLOW)
    # What people stapled to it.
    N = Frame((-0.12, -0.155, 0), (1, 0, 0))
    m.fbox(N, 0.02, 0.23, 1.42, 1.72, 0, 0.006, m.jit(ENAMEL), a_top=(0.03, 0.235))
    for i in range(4):
        m.fbox(N, 0.05, 0.2 - 0.03 * (i % 2), 1.48 + i * 0.05, 1.495 + i * 0.05, 0.006, 0.009, BLACK)
    m.fbox(N, 0.0, 0.15, 1.12, 1.33, 0, 0.012, m.jit(MUSTARD), a_top=(0.02, 0.17))
    for h in (2.3, 2.7, 3.1, 3.5):
        s = 1 if h in (2.3, 3.1) else -1
        m.tube([(s * 0.1, 0.02, h), (s * 0.28, 0.02, h), (s * 0.28, 0.02, h + 0.06)], 0.012, RUST, 5)
    return m.finish(sag=0, lean=(0.06, -0.05)), 13.0, 4.2


MODELS = {"wren_house": wren_house, "bait_shop": bait_shop, "streetlamp": streetlamp, **houses.MODELS, **landmarks.MODELS, **old_pell.MODELS, **low_town.MODELS,
          **dog.MODELS, **recorder.MODELS, **country.MODELS, **main_street.MODELS, **places.MODELS, **den.MODELS, **refill.MODELS, **gun_club.MODELS, **watch.MODELS, **vending.MODELS}


def preview(path, distance, height):
    scene = bpy.context.scene
    ground = bpy.data.meshes.new("Preview ground")
    ground.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)])
    gm = bpy.data.materials.new("Preview ground")
    gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*rgb("6B6048"), 1)
    ground.materials.append(gm)
    objects = [bpy.data.objects.new("Preview ground", ground)]
    sun = bpy.data.lights.new("Preview sun", "SUN")
    sun.energy, sun.color, sun.angle = 3.2, (1.0, 0.80, 0.60), 0.05
    objects.append(bpy.data.objects.new("Preview sun", sun))
    objects[-1].rotation_euler = (math.radians(58), 0, math.radians(-38))
    cam = bpy.data.objects.new("Preview camera", bpy.data.cameras.new("Preview camera"))
    cam.data.lens = 38
    cam.location = Vector((-0.55, -0.83, 0)).normalized() * distance + Vector((0, 0, max(1.7, height)))
    cam.rotation_euler = (Vector((0, 0, height)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    objects.append(cam)
    for ob in objects:
        scene.collection.objects.link(ob)
    scene.camera = cam
    world = bpy.data.worlds.new("Preview sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.42, 0.44, 0.48, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.75
    scene.world = world
    scene.render.engine = "BLENDER_EEVEE"
    scene.view_settings.view_transform = "AgX"
    scene.render.resolution_x, scene.render.resolution_y = 1280, 860
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    for ob in objects:
        bpy.data.objects.remove(ob)


def main():
    name, project, previews = sys.argv[sys.argv.index("--") + 1:]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ob, distance, height = MODELS[name]()
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    blend = os.path.join(project, "ArtSource", "Blender", ob.name + ".blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    rig = ob.find_armature()
    fbx = os.path.join(project, "Assets", "_Project", "Art", "PellLake", "Models", ob.name + ".fbx")
    options = dict(filepath=fbx, use_selection=True, colors_type="SRGB", apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE")
    if rig:  # anything that moves keeps its bones and its moves
        rig.select_set(True)
        bpy.ops.export_scene.fbx(object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                                 bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.2, **options)
        for move, frame in (("Bark", 3), ("Listen", 10)):
            rig.animation_data.action = bpy.data.actions[move]
            bpy.context.scene.frame_set(frame)
            preview(os.path.join(previews, "%s_%s.png" % (ob.name, move)), distance, height)
        rig.animation_data.action = bpy.data.actions["Idle"]
        bpy.context.scene.frame_set(0)
    else:
        bpy.ops.export_scene.fbx(object_types={"MESH"}, bake_space_transform=True, **options)
    preview(os.path.join(previews, ob.name + ".png"), distance, height)
    size = [round(d, 2) for d in ob.dimensions]
    forget_where(blend)
    forget_where(fbx)
    if ob.name in places_kit.NOTES:  # where its doors, panes and lamps are
        with open(fbx[:-4] + ".json", "w") as f:
            covers = [mat.name for mat in ob.data.materials][6:]  # the first six are in every model
            json.dump({**places_kit.NOTES[ob.name], **({"covers": covers} if covers else {})}, f, indent=0, sort_keys=True)
    print("[Drawdown] %s: %d triangles, size %s m, fbx %d KB" % (ob.name, tris, size, os.path.getsize(fbx) // 1024))


main()
