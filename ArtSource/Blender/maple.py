"""Two maples late in October, and a patch of what they have dropped, for the forest of Pell Lake.

Blender -b --python maple.py -- <any folder> <project folder>

They are grown here, bough by bough. Their leaves are pictures of real ones: see ArtSource/Materials/make_maple_leaves.py.
Like the firs they come out twice, near and middle, and use the same material: picture 0 is bark, picture 12 is leaves.
"""
import math
import os
import random
import sys

import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import forest  # noqa: E402

BARK, LEAVES = 0, 12
SPRAYS = ((0.0, 0.5), (0.5, 1.0))  # the lower half of the picture, left and right
SCAN = [(11, 4, 225, 122), (290, 26, 167, 84), (536, 14, 180, 95), (790, 8, 217, 111), (10, 133, 227, 109), (274, 142, 204, 96), (558, 159, 163, 73), (783, 139, 231, 105),
        (12, 264, 221, 113), (280, 260, 209, 112), (524, 271, 228, 97), (769, 265, 234, 111), (4, 387, 247, 117), (284, 394, 196, 100), (523, 389, 224, 109), (792, 392, 182, 111)]
UP = Vector((0, 0, 1))


class Maple:
    def __init__(self, seed, tall, wide, kept):
        self.dice, self.tall, self.wide, self.kept = random.Random(seed), tall, wide, kept
        self.boughs, self.twigs = [], []  # (points, radii, level), (place, direction)
        self.grow()

    def bough(self, start, way, length, radius, level, ends=0.25):
        """A line that wanders a little and turns towards the light."""
        d, steps = self.dice, max(3, int(length / (0.55 if level < 2 else 0.35)))
        points, radii, at, way = [start.copy()], [radius], start.copy(), way.normalized()
        for i in range(steps):
            lift = (0.0, 0.10, 0.06, 0.0)[level]
            way = (way + UP * lift + Vector((d.gauss(0, 1), d.gauss(0, 1), d.gauss(0, 0.6))) * (0.05, 0.11, 0.15, 0.2)[level]).normalized()
            at = at + way * (length / steps)
            points.append(at.copy())
            radii.append(radius * (1 - (1 - ends) * (i + 1) / steps))
        self.boughs.append((points, radii, level))
        return points, radii

    def along(self, points, radii, t):
        f = t * (len(points) - 1)
        i = min(int(f), len(points) - 2)
        return points[i].lerp(points[i + 1], f - i), (points[i + 1] - points[i]).normalized(), radii[i] + (radii[i + 1] - radii[i]) * (f - i)

    def grow(self):
        d = self.dice
        trunk, thick = self.bough(Vector((0, 0, -0.35)), Vector((d.uniform(-0.05, 0.05), d.uniform(-0.05, 0.05), 1)), self.tall * 0.8, self.tall * 0.024, 0, 0.16)
        turn, limbs = d.random() * 6.28, 12
        for i in range(limbs):
            t = 0.27 + 0.70 * (i / (limbs - 1)) ** 0.9
            at, way, r = self.along(trunk, thick, t)
            turn += 2.4 + d.uniform(-0.35, 0.35)
            # An oval crown, widest a little above its foot. The higher a bough starts, the steeper it stands.
            high = (t - 0.27) / 0.73
            length = self.wide * (0.62 + 0.75 * high - 1.05 * high * high) * d.uniform(0.85, 1.15) + 0.5
            lean = math.radians(58 - 34 * high + d.uniform(-7, 7))
            out = Vector((math.cos(turn), math.sin(turn), 0))
            limb = self.bough(at, out * math.sin(lean) + UP * math.cos(lean), length, min(r * 0.62, 0.03 + length * 0.02), 1, 0.2)
            self.fork(limb, 2, length)
        self.fork((trunk[-3:], thick[-3:]), 2, self.tall * 0.22)

    def fork(self, limb, level, length):
        d = self.dice
        many = max(2, round(length / (0.36 if level == 2 else 0.2)))
        turn = d.random() * 6.28
        for i in range(many):
            t = (0.28 if level == 2 else 0.2) + (0.98 - (0.28 if level == 2 else 0.2)) * i / max(many - 1, 1)
            at, way, r = self.along(*limb, t)
            turn += 2.4 + d.uniform(-0.5, 0.5)
            side = way.orthogonal().normalized()
            side.rotate(Matrix.Rotation(turn, 3, way))
            lean = math.radians(d.uniform(36, 60))
            to = way * math.cos(lean) + side * math.sin(lean) + UP * 0.12
            if level == 2:
                part = length * d.uniform(0.28, 0.46) * (1.12 - 0.5 * t)
                self.fork(self.bough(at, to, part, max(r * 0.5, 0.008), 2, 0.3), 3, part)
            else:
                self.twigs.append((at, to.normalized()))
        end, way, _ = self.along(*limb, 1.0)
        self.twigs.append((end, way))

    # ---- what is drawn of it ----

    def tube(self, plant, points, radii, sides, level):
        co, tri, uv = [], [], []
        frame = points[1] - points[0]
        x = frame.orthogonal().normalized()
        run = 0.0
        for i, (p, r) in enumerate(zip(points, radii)):
            way = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
            x = (x - way * x.dot(way)).normalized()
            y = way.cross(x)
            if i:
                run += (p - points[i - 1]).length
            for k in range(sides + 1):
                a = 2 * math.pi * k / sides
                flare = 1.0 + (0.55 * math.exp(-max(p.z, 0) * 3.2) * (0.75 + 0.25 * math.cos(a * 4 + 1)) if level == 0 else 0)
                co.append(p + (x * math.cos(a) + y * math.sin(a)) * r * flare)
                uv.append((k / sides * (1.0 if level == 0 else 0.4), run / 1.6))
        ring = sides + 1
        for i in range(len(points) - 1):
            for k in range(sides):
                a, b = i * ring + k, i * ring + k + 1
                tri += [(a, b, a + ring), (b, b + ring, a + ring)]
        co, tri, uv = np.array(co, np.float32), np.array(tri), np.array(uv, np.float32)
        n = np.zeros_like(co)
        for i, p in enumerate(points):
            n[i * ring:(i + 1) * ring] = co[i * ring:(i + 1) * ring] - np.array(p)
        n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6)
        sway = np.clip((co[tri][..., 2] - 1.5) / self.tall, 0, 1) ** 1.5 * (0.5, 0.7, 0.9)[min(level, 2)]
        plant.add(co[tri], uv[tri], n[tri], np.clip(0.45 + 0.55 * np.linalg.norm(co[tri][..., :2], axis=2) / self.wide, 0, 1), sway, 0.5, BARK)

    def light(self, p):
        """Leaves are lit like the outside of a cloud, and are darker the deeper they hang in it."""
        middle = Vector((0, 0, self.tall * 0.55))
        out = p - middle
        deep = min(1.0, math.sqrt((out.x / self.wide) ** 2 + (out.y / self.wide) ** 2 + (out.z / (self.tall * 0.5)) ** 2))
        return out.normalized(), 0.42 + 0.58 * deep ** 1.5

    def spray(self, plant, at, way, size, bent):
        d = self.dice
        u0, u1 = SPRAYS[d.randrange(2)]
        if d.random() < 0.5:
            u0, u1 = u1, u0
        # It hangs a little, and turns its face up and outwards.
        way = (way - UP * d.uniform(0.0, 0.5)).normalized()
        out, dark = self.light(at)
        face = (out + UP * 0.8 + Vector((d.gauss(0, 1), d.gauss(0, 1), d.gauss(0, 1))) * 0.55)
        across = way.cross(face)
        across = (across if across.length > 1e-3 else way.orthogonal()).normalized() * size * 0.5
        rows = [(0.0, at - way * size * 0.06)]
        for i in range(bent):
            rows.append(((i + 1) / bent, rows[-1][1] + way * size / bent))
            way = (way - UP * d.uniform(0.15, 0.55)).normalized()
        co, uv, no, sway = [], [], [], []
        rhythm = d.random()
        for (t0, a), (t1, b) in zip(rows, rows[1:]):
            q = [a - across, a + across, b + across, b - across]
            t = [(u0, t0 * 0.5), (u1, t0 * 0.5), (u1, t1 * 0.5), (u0, t1 * 0.5)]
            s = [t0, t0, t1, t1]
            for ids in ((0, 1, 2), (0, 2, 3)):
                co.append([q[i] for i in ids])
                uv.append([t[i] for i in ids])
                no.append([(self.light(q[i])[0] + face.normalized() * 0.5).normalized() for i in ids])
                sway.append([min(1.0, 0.35 + 0.5 * q[i].z / self.tall + 0.35 * s[i]) for i in ids])
        plant.add(np.array(co), np.array(uv), np.array(no), dark, np.array(sway), rhythm, LEAVES)

    def near(self):
        plant = forest.Plant()
        for points, radii, level in self.boughs:
            self.tube(plant, points, radii, (10, 6, 3)[level], level)
        for at, way in self.twigs:
            if self.dice.random() < self.kept:
                self.spray(plant, at, way, self.dice.uniform(0.62, 0.95), 2)
        return plant

    def middle(self):
        plant = forest.Plant()
        for points, radii, level in self.boughs:
            if level < 2:
                thin = list(range(0, len(points) - 1, 3 if level == 0 else 4)) + [len(points) - 1]
                self.tube(plant, [points[i] for i in thin], [radii[i] for i in thin], (6, 3)[level], level)
        few = 190
        for at, way in self.dice.sample(self.twigs, min(few, len(self.twigs))):
            if self.dice.random() < self.kept + 0.2:
                self.spray(plant, at, way, self.dice.uniform(1.05, 1.5), 1)
        return plant


def fallen(seed, radius, many, size):
    """Single leaves on the ground: curled ones stand up a little."""
    dice, plant = random.Random(seed), forest.Plant()
    co, uv, no = [], [], []
    for i in range(many):
        r, a = radius * math.sqrt(dice.random()), dice.random() * 6.283
        lx, ly, w, h = SCAN[dice.randrange(16)]
        long = size * dice.uniform(0.8, 1.25) * w / 220
        turn = dice.random() * 6.283
        x, y = Vector((math.cos(turn), math.sin(turn), dice.gauss(0, 0.12))), Vector((-math.sin(turn), math.cos(turn), dice.gauss(0, 0.16)))
        at = Vector((r * math.cos(a), r * math.sin(a), 0.012 + dice.random() * 0.02))
        side = y * long * h / w * 0.5
        curl = UP * long * dice.uniform(-0.02, 0.16)
        # A fold along the middle vein: the two halves stand up from it.
        u0, u1, v0, v1 = lx / 1024, (lx + w) / 1024, 1 - ly / 1024, 1 - (ly + h) / 1024
        line = [(at, (u0, (v0 + v1) / 2)), (at + x * long, (u1, (v0 + v1) / 2))]
        for way, v in ((1, v0), (-1, v1)):
            edge = [(at + side * way + curl, (u0, v)), (at + x * long + side * way + curl, (u1, v))]
            q = [line[0], line[1], edge[1], edge[0]] if way > 0 else [line[1], line[0], edge[0], edge[1]]
            for ids in ((0, 1, 2), (0, 2, 3)):
                co.append([q[k][0] for k in ids])
                uv.append([q[k][1] for k in ids])
                no.append([(UP * 1.6 + x * dice.gauss(0, 0.2) + y * dice.gauss(0, 0.2)).normalized()] * 3)
    plant.add(np.array(co), np.array(uv), np.array(no), 0.9, 0.0, 0.5, LEAVES)
    return plant


if __name__ == "__main__":
    import bpy
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob)
    for name, tree in (("MapleOld", Maple(5, 9.2, 3.5, 0.86)), ("MapleHalfBare", Maple(12, 7.6, 2.8, 0.5))):
        forest.save(name, tree.near(), tree.middle())
    forest.save("LeavesFallen", fallen(3, 1.15, 70, 0.155), fallen(4, 1.15, 34, 0.21))
