"""Builds the cars and the bicycle of Pell Lake. None of them is a real make.

blender --background --factory-startup --python vehicles.py -- <name> <project folder> <preview folder> [sky picture]

Lengths run forwards (u), to the driver's right (v) and up (z), in metres from the ground between the wheels.
Vertex alpha says what a piece is made of; Lifelike.shader knows how each of them shines.
"""
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from clean import forget_where  # noqa: E402
from kit import rgb  # noqa: E402
from parts import mix  # noqa: E402

PAINT, CHROME, RUBBER, BLACK, VINYL, WOODGRAIN, ENAMEL, STEEL, CARPET = range(9)
INK, SOOT, SILVER = rgb("14130F"), rgb("1D1C1A"), rgb("C9C8C4")


def smooth(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def lerp(a, b, k):
    return a + (b - a) * k


def place(u, v, z):
    """Into Blender: the front looks at -Y, and Unity mirrors x."""
    return Vector((-v, -u, z))


class Piece:
    """A mesh in the making. Everything that touches is joined, so light runs over it without a seam."""

    def __init__(self, name):
        self.name, self.v, self.f, self.c, self.s = name, [], [], [], []

    inner = 99.0

    def face(self, points, colour, kind=PAINT, away=None, rounded=True):
        """`away` is a point the face looks away from; without it, the middle line of the car."""
        p = [Vector(q) for q in points]
        mid = sum(p, Vector()) / len(p)
        n = Vector()
        for i in range(len(p)):
            a, b = p[i] - mid, p[(i + 1) % len(p)] - mid
            n += a.cross(b)
        if n.length < 1e-9:
            return
        if away is None:
            away = Vector((max(-self.inner, min(self.inner, mid.x)), 0, 0.62))
        # u, v, z is left-handed after `place`, so this also decides the winding there.
        if n.dot(mid - Vector(away)) > 0:
            p.reverse()
        k = len(self.v)
        self.v += [place(*q) for q in p]
        self.f.append(range(k, k + len(p)))
        self.c.append((*colour, kind / 15))
        self.s.append(rounded)

    def grid(self, at, us, ts, colour, kind=PAINT, away=None, rounded=True):
        """at(u, t) gives a point. The colour may be a function of the middle of each face: (u, v, z) -> colour, kind."""
        rows = [[Vector(at(u, t)) for t in ts] for u in us]
        for i in range(len(us) - 1):
            for j in range(len(ts) - 1):
                q = [rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1]]
                q = [p for n, p in enumerate(q) if (p - q[n - 1]).length > 1e-5]
                if len(q) < 3:
                    continue
                c, k = colour(sum(q, Vector()) / len(q)) if callable(colour) else (colour, kind)
                self.face(q, c, k, away, rounded)

    def pod(self, centre, size, colour, kind=PAINT, soft=0.03, steps=4):
        """A box rounded like a pebble: the shell of a door mirror."""
        c, h = Vector(centre), Vector(size) / 2
        r = min(soft, min(h) * 0.98)
        inner = Vector([x - r for x in h])
        marks = []
        for half in h:  # close together where it bends, one long step along the flat
            bend = [r * (1 - math.cos(math.pi / 2 * i / steps)) for i in range(steps + 1)]
            marks.append([-half + b for b in bend] + [half - b for b in reversed(bend)])

        def round_off(p):
            q = Vector([max(-i, min(i, x)) for i, x in zip(inner, p)])
            return c + q + (p - q).normalized() * r
        for ax in range(3):
            a, b = [i for i in range(3) if i != ax]
            for s in (-1, 1):
                def at(m, n):
                    p = Vector((0, 0, 0))
                    p[ax], p[a], p[b] = s * h[ax], m, n
                    return round_off(p)
                self.grid(at, marks[a], marks[b], colour, kind, c)

    def block(self, centre, size, colour, kind=PAINT, soft=0.012, turn=None):
        """A box with broken edges. `size` is along u, v, z."""
        c, h, b = Vector(centre), Vector(size) / 2, min(soft, min(size) * 0.45)
        turn = turn or Matrix()
        corners = {}
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    for ax in range(3):
                        p = [sx * (h.x - b), sy * (h.y - b), sz * (h.z - b)]
                        p[ax] += (sx, sy, sz)[ax] * b
                        corners[sx, sy, sz, ax] = c + turn @ Vector(p)

        def put(keys, rounded):
            self.face([corners[k] for k in keys], colour, kind, c, rounded)
        for ax in range(3):
            o = [i for i in range(3) if i != ax]
            for s in (-1, 1):
                ring = []
                for a, d in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    k = [0, 0, 0]
                    k[ax], k[o[0]], k[o[1]] = s, a, d
                    ring.append((*k, ax))
                put(ring, False)
        for ax in range(3):
            o = [i for i in range(3) if i != ax]
            for a in (-1, 1):
                for d in (-1, 1):
                    e = []
                    for s, on in ((-1, o[0]), (1, o[0]), (1, o[1]), (-1, o[1])):
                        k = [0, 0, 0]
                        k[ax], k[o[0]], k[o[1]] = s, a, d
                        e.append((*k, on))
                    put(e, True)
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    put([(sx, sy, sz, ax) for ax in range(3)], True)

    def rod(self, points, radius, colour, kind=CHROME, sides=8, caps=True):
        pts = [Vector(p) for p in points]
        rings = []
        up = Vector((0, 0, 1))
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            side = d.cross(up if abs(d.z) < 0.95 else Vector((1, 0, 0))).normalized()
            other = side.cross(d)
            r = radius[i] if isinstance(radius, (list, tuple)) else radius
            rings.append((p, [p + (side * math.cos(2 * math.pi * k / sides) + other * math.sin(2 * math.pi * k / sides)) * r for k in range(sides)]))
        for (p, a), (q, b) in zip(rings, rings[1:]):
            for k in range(sides):
                self.face([a[k], b[k], b[(k + 1) % sides], a[(k + 1) % sides]], colour, kind, (p + q) / 2)
        if caps:
            for (p, a), q in ((rings[0], rings[1][0]), (rings[-1], rings[-2][0])):
                self.face(a, colour, kind, q, False)

    def turned(self, centre, profile, sides=40, closed=False, inside=None):
        """Turned on a lathe about the axle: (radius, distance outwards, colour, kind) along the outline."""
        c = Vector(centre)
        n = len(profile)
        for i in range(n if closed else n - 1):
            r0, x0, colour, kind = profile[i]
            r1, x1 = profile[(i + 1) % n][:2]
            for k in range(sides):
                a, b = 2 * math.pi * k / sides, 2 * math.pi * (k + 1) / sides

                def p(r, x, t):
                    return c + Vector((r * math.cos(t), x, r * math.sin(t)))
                t = (a + b) / 2
                heart = c + Vector((inside[0] * math.cos(t), inside[1], inside[0] * math.sin(t))) if inside else c
                q = [p(r0, x0, a), p(r1, x1, a), p(r1, x1, b), p(r0, x0, b)]
                if r0 < 1e-5:
                    q = q[1:]
                elif r1 < 1e-5:
                    q = [q[0], q[1], q[3]]
                self.face(q, colour, kind, heart)

    def words(self, text, at, right, up, size, colour, kind=ENAMEL, narrow=1.0, wrap=lambda p: p):
        """Flat letters. Kept a hair in front of what they are painted on by whoever places them."""
        curve = bpy.data.curves.new("words", "FONT")
        curve.body, curve.size, curve.align_x, curve.align_y, curve.resolution_u = text, size, "CENTER", "CENTER", 3
        ob = bpy.data.objects.new("words", curve)
        bpy.context.scene.collection.objects.link(ob)
        bpy.context.view_layer.update()
        mesh = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        at, right, up = Vector(at), Vector(right).normalized(), Vector(up).normalized()
        out = right.cross(up) * -1  # u, v, z is left-handed
        for poly in mesh.polygons:
            self.face([wrap(at + right * (mesh.vertices[i].co.x * narrow) + up * mesh.vertices[i].co.y) for i in poly.vertices], colour, kind, at - out, False)
        bpy.data.objects.remove(ob)
        bpy.data.curves.remove(curve)
        bpy.data.meshes.remove(mesh)

    def build(self, material, shade=None, dirt=0.0, sharp=32):
        import bmesh
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.v, [], [list(f) for f in self.f])
        layer = mesh.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
        for poly in mesh.polygons:
            poly.use_smooth = self.s[poly.index]
            for loop in poly.loop_indices:
                p, n = mesh.vertices[mesh.loops[loop].vertex_index].co, poly.normal
                light = shade(p.lerp(poly.center, 0.1) + n * 0.01, n) if shade else 1.0
                layer.data[loop].color = (*(c * light for c in self.c[poly.index][:3]), self.c[poly.index][3])
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0004)
        for edge in bm.edges:
            edge.smooth = len(edge.link_faces) == 2 and edge.calc_face_angle(10) < math.radians(sharp)
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.append(material)
        ob = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(ob)
        return ob


def shading(pieces, rays=14, reach=0.55):
    """Soft shadow where things are close together: under the bumpers, behind the seats, inside the arches."""
    v, f = [], []
    for p in pieces:
        k = len(v)
        v += p.v
        f += [[i + k for i in g] for g in p.f]
    tree, dirs = BVHTree.FromPolygons(v, f), []
    for i in range(rays):
        t, r = 2 * math.pi * i * 0.618034, math.sqrt((i + 0.5) / rays)
        dirs.append((r * math.cos(t), r * math.sin(t), math.sqrt(1 - r * r)))

    def light(p, n):
        a = n.orthogonal().normalized()
        b, hit = n.cross(a), 0.0
        for x, y, z in dirs:
            d = a * x + b * y + n * z
            far = tree.ray_cast(p, d, reach)[3]
            if d.z < -0.05:
                g = max(p.z, 0) / -d.z
                far = g if far is None else min(far, g)
            if far is not None and far < reach:
                hit += 1 - far / reach
        return 1 - 0.72 * hit / rays
    return light


# ---- the shape of a car ----

class Car:
    def __init__(self, **shape):
        self.__dict__.update(dict(long=5.3, wide=1.96, base=2.95, nose=0.98, sill=0.27, crease=0.66, wheel=0.345, tyre=0.215, roof=1.42, corner=0.11,
                                  hood=((0, 0.80), (1, 0.94)), deck=((0, 0.93), (1, 0.86)), lean_in=0.14, crown=0.035, doors=4, breaks=()), **shape)
        self.front, self.back = self.base / 2 + self.nose, self.base / 2 + self.nose - self.long
        self.axles = (self.base / 2, -self.base / 2)
        self.body, self.glass = Piece("Body"), Piece("Glass")
        self.lamps, self.tails = Piece("Headlights"), Piece("Taillights")
        self.arch = self.wheel + 0.065
        self.body.inner = self.long / 2 - 0.55
        self.top_round = 0.045
        self.marks = ()

    # -- outline --

    def belt(self, u):
        """The height of the shoulder that runs from the headlights to the tail."""
        if u >= self.cowl:
            k = smooth(self.front, self.cowl, u)
            return lerp(self.hood[0][1], self.hood[1][1], k)
        if u <= self.boot:
            k = smooth(self.boot, self.back, u)
            return lerp(self.deck[0][1], self.deck[1][1], k)
        return lerp(self.hood[1][1], self.deck[0][1], (self.cowl - u) / (self.cowl - self.boot))

    def half(self, u, z):
        """Half the width at this place."""
        middle, reach = (self.front + self.back) / 2, self.long / 2
        w = self.wide / 2 * (1 - 0.052 * smooth(0.35, 1.0, abs(u - middle) / reach) - 0.012 * (abs(u - middle) / reach) ** 2)
        if z < self.crease:
            w -= 0.055 * ((self.crease - z) / (self.crease - self.sill)) ** 1.7
        else:
            w -= 0.032 * ((z - self.crease) / max(0.05, self.belt(u) - self.crease)) ** 1.4
        # A soft fold along the side catches the sky.
        w += 0.010 * math.exp(-((z - self.crease) / 0.035) ** 2)
        for end in (self.front - self.corner - u, u - (self.back + self.corner)):
            if end < 0:
                w -= self.corner * (1 - math.sqrt(max(0.0, 1 - (end / self.corner) ** 2)))
        for a in self.axles:  # the arches stand out a little
            d = math.hypot(u - a, z - self.wheel) - self.arch
            w += 0.018 * math.exp(-(max(0.0, d) / 0.045) ** 2)
        return w

    def foot(self, u):
        """The lower edge of the side: the sill, or the edge of a wheel arch."""
        for a in self.axles:
            d = self.arch ** 2 - (u - a) ** 2
            if d > 0:
                return max(self.sill, self.wheel + math.sqrt(d))
        k = smooth(self.front - 0.45, self.front, u) + smooth(self.back + 0.6, self.back, u)
        return self.sill + 0.10 * k

    def stations(self, a, b, step=0.09):
        """Places along the car, closer together round the arches and the corners."""
        marks = {a, b}
        n = max(2, round((b - a) / step))
        marks |= {a + (b - a) * i / n for i in range(n + 1)} | {m for m in self.marks if a < m < b}
        for c in self.axles:
            marks |= {c - self.arch * math.cos(math.pi * i / 22) for i in range(23)}
        for e, s in ((self.front, -1), (self.back, 1)):
            marks |= {e + s * self.corner * (1 - math.cos(math.pi / 2 * i / 7)) for i in range(8)}
        marks = sorted(m for m in marks if a - 1e-6 <= m <= b + 1e-6)
        kept = [marks[0]]
        for m in marks[1:-1]:
            if (m - kept[-1] > 0.004 and marks[-1] - m > 0.001) or m in self.marks:
                kept.append(m)
        return kept + [marks[-1]]

    # -- metal --

    def sides(self, colour):
        r = self.top_round
        flat = sorted({self.sill, *self.breaks, *(lerp(self.sill, self.crease + 0.10, i / 9) for i in range(10))})
        flat = [z for i, z in enumerate(flat) if i == 0 or z - flat[i - 1] > 0.012 or z in self.breaks]

        def at(u, t):
            z0, z1 = self.foot(u), self.belt(u) - r
            if t < len(flat):
                z = min(z1, max(z0, flat[t]))
                return u, self.half(u, z), z
            if t < len(flat) + 3:
                z = max(z0, lerp(flat[-1], z1, (t - len(flat) + 1) / 3))
                return u, self.half(u, z), z
            a = (t - len(flat) - 2) / 4 * math.pi / 2
            return u, self.half(u, z1) - r * (1 - math.cos(a)), z1 + r * math.sin(a)
        ts = list(range(len(flat) + 7))
        for s in (-1, 1):
            self.body.grid(lambda u, t: (at(u, t)[0], at(u, t)[1] * s, at(u, t)[2]), self.stations(self.back, self.front), ts, colour)
            for a in self.axles:  # the lip of the arch and the dark behind it
                def lip(k, d):
                    t = math.pi * k
                    u = a - self.arch * math.cos(t)
                    z = max(self.sill, self.wheel + self.arch * math.sin(t))
                    return u, (self.half(u, z) - d) * s, z
                ks = [i / 24 for i in range(25)]
                self.body.grid(lip, ks, [0, 0.03], colour, away=(a, 0, 2.0))
                self.body.grid(lip, ks, [0.03, 0.36], INK, BLACK, away=(a, 0, 2.0))
                self.body.face([lip(k, 0.36) for k in ks], INK, BLACK, (a, 0, self.wheel))
        # The floor.
        w = self.wide / 2 - 0.10
        ends = [self.back + 0.02, self.back + 0.35, self.back + 0.7, self.front - 0.55, self.front - 0.3, self.front - 0.02]
        self.body.grid(lambda u, v: (u, v * min(w, self.half(u, self.foot(u)) - 0.004), self.foot(u) + 0.012 if min(u - self.back, self.front - u) < 0.6 else self.sill + 0.02), ends, [-1, 1], INK, BLACK, away=(0, 0, 3))
        for u in (self.front, self.back):
            z0, z1 = self.foot(u), self.sill + 0.155
            self.body.grid(lambda z, v: (u, v * self.half(u, z), z), [z0, (z0 + z1) / 2, z1], [-1, -0.5, 0, 0.5, 1], INK, BLACK, away=(0, 0, 0.6))

    def shoulder(self, u):
        return self.half(u, self.belt(u) - self.top_round) - self.top_round

    def lid(self, a, b, colour, crown=None, kind=PAINT):
        """The hood, or the boot: from shoulder to shoulder, a little higher in the middle."""
        crown = self.crown if crown is None else crown
        vs = [-1, -0.9, -0.78, -0.6, -0.4, -0.2, 0, 0.2, 0.4, 0.6, 0.78, 0.9, 1]

        def at(u, v):
            rise = crown * (1 - abs(v) ** 2.6) + 0.012 * math.exp(-((abs(v) - 0.70) / 0.05) ** 2)
            ends = min(1, (self.front - u) / 0.10, (u - self.back) / 0.10) if min(self.front - u, u - self.back) < 0.10 else 1
            return u, v * self.shoulder(u), self.belt(u) + rise * smooth(-0.3, 1, ends)
        self.body.grid(at, self.stations(a, b), vs, colour, kind)

    def face_of(self, u, z0, colour, kind=PAINT, lean=0.0):
        """The flat front or back of the body, from edge to edge."""
        r = self.top_round
        z1 = self.belt(u)
        zs = [lerp(z0, z1 - r, i / 6) for i in range(7)] + [z1 - r * 0.3, z1]

        def at(z, v):
            w = self.half(u, min(z, z1 - r)) - (r * (1 - math.sqrt(max(0, 1 - ((z - z1 + r) / r) ** 2))) if z > z1 - r else 0)
            return u, v * w, z + (0 if z < z1 else self.crown * (1 - abs(v) ** 2.6) * smooth(-0.3, 1, 0))
        self.body.grid(at, zs, [-1, -0.9, -0.78, -0.6, -0.4, -0.2, 0, 0.2, 0.4, 0.6, 0.78, 0.9, 1], colour, kind, away=(0, 0, 0.6))

    # -- cabin --

    def side(self, u, t):
        """A place on the side of the cabin: t is 0 at the shoulder, 1 at the roof."""
        w0 = self.shoulder(u) - 0.004
        w = lerp(w0, w0 - self.lean_in, t) + 0.018 * math.sin(math.pi * t)
        return Vector((u, w, lerp(self.belt(u), self.rail, t)))

    def cabin(self, colour, windows, front, back, roof_colour=None, trim=CHROME):
        """`front` and `back` are the slanting ends: where they stand on the shoulder, and where they meet the roof."""
        roof_colour = roof_colour or colour
        self.rail = self.roof - 0.055
        ts = [0, 0.05, 0.25, 0.5, 0.75, 0.93, 1]

        def slant(e, t):
            return lerp(e[0], e[1], t)
        edges = [back] + [e for w in windows for e in w] + [front]
        for s in (1, -1):
            def flip(p, d=0.0):
                return (p[0], (p[1] - d) * s, p[2])
            for i in range(0, len(edges), 2):  # pillars
                a, b = edges[i], edges[i + 1]
                self.body.grid(lambda k, t: flip(self.side(lerp(slant(a, t), slant(b, t), k), t)), [0, 0.5, 1], ts, colour)
            for a, b in windows:
                for t0, t1 in ((0, 0.05), (0.93, 1)):
                    n = 8
                    self.body.grid(lambda k, t: flip(self.side(lerp(slant(a, t), slant(b, t), k), t)), [j / n for j in range(n + 1)], [t0, t1], colour)
                # The window sits back in a rubber frame.
                rim = [(a, t) for t in (0.05, 0.25, 0.5, 0.75, 0.93)] + [(b, t) for t in (0.93, 0.75, 0.5, 0.25, 0.05)]
                pts = [self.side(slant(e, t), t) for e, t in rim]
                heart = sum(pts, Vector()) / len(pts)
                for p, q in zip(pts, pts[1:] + pts[:1]):
                    self.body.face([flip(p), flip(q), flip(q, 0.022), flip(p, 0.022)], INK, RUBBER, Vector(flip(2 * p - heart)), False)
                self.glass.grid(lambda k, t: flip(self.side(lerp(slant(a, t), slant(b, t), k), t), 0.018), [0, 0.25, 0.5, 0.75, 1], [0.05, 0.25, 0.5, 0.75, 0.93], (0, 0, 0))
                border = [flip(self.side(slant(e, t), t), -0.003) for e, t in rim]
                self.body.rod(border + border[:2], 0.0065, SILVER, trim, 5, False)
        # The roof runs over the rails.
        us = [back[1], back[1] + 0.03, back[1] + 0.09, back[1] + 0.2] + [lerp(back[1] + 0.2, front[1] - 0.2, i / 6) for i in range(1, 7)] + [front[1] - 0.09, front[1] - 0.03, front[1]]
        vs = [-1, -0.985, -0.95, -0.88, -0.7, -0.45, -0.2, 0, 0.2, 0.45, 0.7, 0.88, 0.95, 0.985, 1]

        def over(u, v):
            w = self.side(u, 1)[1]
            end = min(u - back[1], front[1] - u) / 0.2
            high = (self.roof - self.rail) * (1 - abs(v) ** 7) ** 0.5 * math.sqrt(1 - (1 - min(1, max(0, end))) ** 2.4) + 0.028 * (1 - v * v) * smooth(0, 1, end)
            return u, v * w, self.rail + high
        self.body.grid(over, us, vs, roof_colour, away=(0, 0, 0.9))
        self.body.grid(lambda u, v: (u, v * (self.side(u, 1)[1] - 0.03), self.rail - 0.012), [back[1], 0.5 * (back[1] + front[1]), front[1]], [-1, 1], rgb("8C8272"), VINYL, away=(0, 0, 3))
        for s in (-1, 1):  # rain gutters
            self.body.rod([(u, self.side(u, 1)[1] * s + 0.008 * s, self.rail - 0.004) for u in us], 0.008, SILVER, trim, 5)
        for e, bow, sign in ((front, 0.10, 1), (back, 0.04, -1)):
            self.screen(colour, e, bow * sign, sign)

    def screen(self, colour, e, bow, sign):
        """The windscreen or the rear window, bowed outwards between two pillars."""
        def at(v, t, inset=0.0, out=0.0):
            p = self.side(lerp(e[0], e[1], t), t)
            w = p[1] - 0.052
            return p[0] + bow * (1 - v * v) * (1 - 0.35 * t) + sign * out, v * (w - inset), p[2] + (0.012 if t == 0 else 0)
        vs, ts = [-1, -0.8, -0.55, -0.28, 0, 0.28, 0.55, 0.8, 1], [0, 0.25, 0.5, 0.75, 1]
        self.glass.grid(lambda v, t: at(v, lerp(0.05, 0.95, t), 0.0, -0.006), vs, ts, (0, 0, 0), away=(0, 0, 0.7))
        for t0, t1 in ((0, 0.05), (0.95, 1)):
            self.body.grid(at, vs, [t0, t1], INK, RUBBER, away=(0, 0, 0.7))
        for s in (-1, 1):
            def pillar(t, k):
                p = self.side(lerp(e[0], e[1], t), t)
                q = p.lerp(Vector((*at(1, t)[:2], p.z)), k)
                return q.x, q.y * s, q.z
            self.body.grid(pillar, ts, [0, 0.6, 1.12], colour, away=(0, 0, 0.8))
            self.body.grid(lambda t, k: (pillar(t, k)[0] - sign * 0.03, pillar(t, k)[1] - s * 0.012, pillar(t, k)[2]), ts, [-0.35, 1.2], INK, VINYL, away=(sign * 9, 9 * s, 0.8))
            self.body.rod([(p[0] + sign * 0.004, p[1], p[2]) for p in (at(s, lerp(0.02, 0.98, t)) for t in ts)], 0.008, INK, RUBBER, 5)
        self.body.rod([(p[0] + sign * 0.004, p[1], p[2]) for p in (at(v, 0.045) for v in vs)], 0.008, SILVER, CHROME, 5)
        self.body.rod([(p[0] + sign * 0.004, p[1], p[2]) for p in (at(v, 0.955) for v in vs)], 0.008, SILVER, CHROME, 5)

    # -- details --

    def seam(self, points, wide=0.0055, colour=INK):
        """The gap round a door: a fine dark line lying on the side. Points are (u, z)."""
        for (u0, z0), (u1, z1) in zip(points, points[1:]):
            n = max(1, int(math.hypot(u1 - u0, z1 - z0) / 0.06))
            for s in (-1, 1):
                for i in range(n):
                    a, b = (lerp(u0, u1, i / n), lerp(z0, z1, i / n)), (lerp(u0, u1, (i + 1) / n), lerp(z0, z1, (i + 1) / n))
                    d = Vector((b[0] - a[0], b[1] - a[1])).normalized() * wide / 2
                    c = [(a[0] - d.y, a[1] + d.x), (a[0] + d.y, a[1] - d.x), (b[0] + d.y, b[1] - d.x), (b[0] - d.y, b[1] + d.x)]
                    self.body.face([(u, (self.half(u, z) + 0.0016) * s, z) for u, z in c], colour, BLACK)

    def strip(self, u0, u1, z, high=0.022, out=0.011, colour=SILVER, kind=CHROME, skip=True):
        """A moulding along the side. It stops at the arches."""
        us = [u for u in self.stations(u0, u1, 0.12)]
        for s in (-1, 1):
            for a, b in zip(us, us[1:]):
                m = (a + b) / 2
                if skip and any(math.hypot(m - x, z - self.wheel) < self.arch + 0.02 for x in self.axles):
                    continue
                for (da, za), (db, zb) in (((-0.9, -1), (1, -0.6)), ((1, -0.6), (1, 0.6)), ((1, 0.6), (-0.9, 1))):  # its edges lie under the paint
                    p = lambda u, d, h: (u, (self.half(u, z + h * high / 2) + d * out) * s, z + h * high / 2)
                    self.body.face([p(a, da, za), p(b, da, za), p(b, db, zb), p(a, db, zb)], colour, kind, (m, 0, z), False)

    def on_side(self, u, z, size, colour, kind=CHROME, out=0.012, soft=0.006):
        for s in (-1, 1):
            self.body.block((u, (self.half(u, z) + out) * s, z), size, colour, kind, soft)

    def bumper(self, end, z, high=0.16, deep=0.10, colour=SILVER, kind=CHROME, rubber=True):
        """Wraps round the corners. `end` is 1 in front, -1 behind."""
        u = self.front if end > 0 else self.back
        w = self.half(u - end * 0.12, z) + 0.035
        turn = 0.15
        path = [(u - end * 0.42, w - 0.004), (u - end * (turn - deep * 0.4), w)]
        path += [(u - end * (turn - deep * 0.4) + end * turn * math.sin(k * math.pi / 14), w - turn * (1 - math.cos(k * math.pi / 14))) for k in range(1, 7)]
        path += [(path[-1][0] + end * 0.014, w * 0.62), (path[-1][0] + end * 0.024, w * 0.3), (path[-1][0] + end * 0.026, 0)]
        path += [(a, -v) for a, v in reversed(path[:-1])]
        out = []
        for i in range(len(path)):
            (a0, v0), (a1, v1) = path[max(0, i - 1)], path[min(len(path) - 1, i + 1)]
            n = Vector((v1 - v0, -(a1 - a0), 0)).normalized()
            out.append(n if n.dot(Vector((path[i][0] - u + end * 0.6, path[i][1], 0))) > 0 else -n)
        prof = [(-0.5, 0), (-0.42, 0.028), (-0.12, 0.04), (0.12, 0.04), (0.42, 0.028), (0.5, 0)]

        def at(i, h, d):
            return path[i][0] + out[i].x * d, path[i][1] + out[i].y * d, z + h * high
        for i in range(len(path) - 1):
            for (h0, d0), (h1, d1) in zip(prof, prof[1:]):
                self.body.face([at(i, h0, d0), at(i + 1, h0, d0), at(i + 1, h1, d1), at(i, h1, d1)], colour, kind, (u - end * 0.6, 0, z))
            if rubber:
                self.body.face([at(i, -0.09, 0.0425), at(i + 1, -0.09, 0.0425), at(i + 1, 0.09, 0.0425), at(i, 0.09, 0.0425)], INK, RUBBER, (u - end * 0.6, 0, z))
        for i in (0, len(path) - 1):
            self.body.face([at(i, h, d) for h, d in prof], INK, BLACK, (u, 0, z), False)
        # What lies between the bumper and the body.
        self.body.block((u - end * 0.06, 0, z - 0.01), (0.26, 2 * w - 0.26, high * 0.7), INK, BLACK)

    def lamp(self, piece, u, v, z, wide, high, colour=(1, 1, 1), end=1, deep=0.03, bezel=SILVER, kind=CHROME):
        self.body.block((u, v, z), (deep, wide + 0.035, high + 0.035), bezel, kind, 0.008)
        piece.block((u + end * deep * 0.42, v, z), (deep * 0.6, wide, high), colour, ENAMEL, 0.01)

    def plate(self, u, z, text, end):
        self.body.block((u, 0, z), (0.012, 0.31, 0.155), rgb("E4DFCB"), ENAMEL, 0.004)
        self.body.words(text, (u + end * 0.008, 0, z - 0.012), (0, -end, 0), (0, 0, 1), 0.088, rgb("23405E"), ENAMEL, 0.92)
        self.body.words("PELL COUNTY", (u + end * 0.008, 0, z + 0.052), (0, -end, 0), (0, 0, 1), 0.026, rgb("7A2A20"), ENAMEL)

    def inside(self, colour, rows, wheel=None):
        """Benches, a dashboard, door panels, a carpet."""
        dark, up = mix(colour, INK, 0.45), self.sill - 0.27
        w = self.wide / 2 - 0.13
        a, b = self.cabin_back, self.cowl + 0.12
        self.body.grid(lambda u, v: (u, v * w, self.sill + 0.09), [a, b], [-1, 1], mix(dark, INK, 0.4), CARPET, away=(0, 0, -3))
        for s in (-1, 1):
            self.body.grid(lambda u, z: (u, (self.half(u, max(z, self.sill + 0.1)) - 0.075) * s, z), [lerp(a, b, i / 5) for i in range(6)], [self.sill + 0.08, 0.6 + up, self.belt(0)], colour, VINYL, away=(0, 5 * s, 0.6))
            for u in (rows[0] + 0.32,) if self.doors == 2 else (rows[0] + 0.32, rows[0] - 0.62):
                self.body.block((u, (self.half(u, 0.7) - 0.11) * s, 0.72 + up), (0.42, 0.06, 0.05), dark, VINYL, 0.02)
        self.body.grid(lambda z, v: (b, v * w, z), [self.sill + 0.08, self.belt(self.cowl) - 0.01], [-1, 1], INK, CARPET, away=(b + 1, 0, 0.6))
        self.body.grid(lambda z, v: (a, v * w, z), [self.sill + 0.08, self.belt(a) - 0.01], [-1, 1], dark, VINYL, away=(a - 1, 0, 0.6))
        # Dashboard: a padded top, a wooden face, dials, a radio, a glove box.
        top = self.belt(self.cowl) + 0.005
        self.body.block((self.cowl - 0.10, 0, top - 0.02), (0.42, 2 * w - 0.03, 0.055), dark, VINYL, 0.024)
        self.body.block((self.cowl - 0.12, 0, top - 0.13), (0.34, 2 * w - 0.04, 0.17), mix(rgb("5B3A22"), INK, 0.2), WOODGRAIN, 0.02)
        self.body.block((self.cowl - 0.29, -0.38, top - 0.115), (0.03, 0.46, 0.115), INK, BLACK, 0.01)
        for v in (-0.49, -0.38, -0.27):
            self.lamps_dial(self.cowl - 0.306, v, top - 0.113, 0.042)
        self.body.block((self.cowl - 0.29, 0.04, top - 0.12), (0.03, 0.22, 0.06), SOOT, BLACK, 0.006)
        for v in (-0.045, 0.125):
            self.body.rod([(self.cowl - 0.30, v, top - 0.12), (self.cowl - 0.325, v, top - 0.12)], 0.012, SILVER, CHROME, 10)
        self.body.block((self.cowl - 0.292, 0.45, top - 0.125), (0.02, 0.42, 0.11), mix(rgb("5B3A22"), INK, 0.35), WOODGRAIN, 0.008)
        for u in rows:
            self.body.block((u + 0.02, 0, 0.47 + up), (0.54, 2 * w - 0.10, 0.17), colour, VINYL, 0.05)
            lean = Matrix.Rotation(math.radians(-14), 3, "Y")
            self.body.block((u - 0.30, 0, 0.76 + up), (0.15, 2 * w - 0.10, 0.56), colour, VINYL, 0.05, lean)
            for i in range(-5, 6):  # pleats
                self.body.block((u + 0.02, i * 0.13, 0.557 + up), (0.46, 0.008, 0.008), dark, VINYL, 0.002)
                self.body.block((u - 0.222, i * 0.13, 0.78 + up), (0.008, 0.008, 0.44), dark, VINYL, 0.002, lean)
        if self.roof - 0.1 > 0:
            self.body.block((self.cowl - 0.36 - (self.roof - 1.42) * 0.2, 0, self.rail - 0.10), (0.02, 0.24, 0.06), INK, BLACK, 0.01)

    def lamps_dial(self, u, v, z, r):
        """A round dial that glows a little when the lights are on."""
        pts = [(u, v + r * math.cos(2 * math.pi * i / 16), z + r * math.sin(2 * math.pi * i / 16)) for i in range(16)]
        self.lamps.face(pts, rgb("16241C"), ENAMEL, (u + 1, v, z), False)
        self.body.rod([(u - 0.002, v, z), (u - 0.002, v + r * 0.6, z + r * 0.5)], 0.0018, rgb("C2452D"), ENAMEL, 4)

    def mirrors(self, colour, kind=CHROME):
        u = self.cowl - 0.30
        for s in (-1, 1):
            p = self.side(u, 0.06)
            self.body.rod([(u, p[1] * s, p[2]), (u + 0.02, (p[1] + 0.09) * s, p[2] + 0.055)], 0.011, SILVER, CHROME, 8)
            self.body.pod((u + 0.02, (p[1] + 0.15) * s, p[2] + 0.085), (0.085, 0.185, 0.115), colour, kind, 0.040)
            self.body.block((u - 0.024, (p[1] + 0.15) * s, p[2] + 0.085), (0.004, 0.155, 0.085), rgb("8FA0AA"), CHROME, 0.002)

    def wipers(self):
        for v in (-0.52, 0.12):
            self.body.rod([(self.cowl + 0.10, v, self.belt(self.cowl) + 0.030), (self.cowl + 0.03, v + 0.48, self.belt(self.cowl) + 0.055)], 0.006, INK, BLACK, 5)
        self.body.block((self.cowl + 0.13, 0, self.belt(self.cowl) + 0.026), (0.10, 1.3, 0.012), INK, BLACK, 0.004)

    def under(self):
        self.body.rod([(self.front - 0.7, 0.3, 0.24), (0, 0.32, 0.22), (self.back + 0.5, 0.5, 0.25), (self.back - 0.02, 0.52, 0.27)], 0.028, rgb("5E4A3A"), STEEL, 8)
        for a in self.axles:
            self.body.rod([(a, -self.wide / 2 + 0.2, self.wheel), (a, self.wide / 2 - 0.2, self.wheel)], 0.045, INK, BLACK, 8)

    def finish(self, steer=None):
        return [self.body, self.glass, self.lamps, self.tails]


def wheel(radius, tyre, hub="cap", white=False, paint=None):
    """Lies on its axle, outside towards +v."""
    p = Piece("Wheel")
    rim, h = radius * 0.575, tyre / 2
    tread, side = rgb("1B1A18"), rgb("22211E")
    line = rgb("D8D3C4") if white else side
    outline = [(rim, -h * 0.72, side, RUBBER), (rim + 0.015, -h * 0.86, side, RUBBER), (lerp(rim, radius, 0.55), -h, side, RUBBER), (radius - 0.022, -h * 0.90, side, RUBBER), (radius - 0.004, -h * 0.70, tread, RUBBER),
               (radius, -h * 0.35, tread, RUBBER), (radius, h * 0.35, tread, RUBBER), (radius - 0.004, h * 0.70, tread, RUBBER), (radius - 0.022, h * 0.90, side, RUBBER), (lerp(rim, radius, 0.55), h, line, RUBBER),
               (lerp(rim, radius, 0.38), h * 0.985, side, RUBBER), (rim + 0.015, h * 0.86, side, RUBBER), (rim, h * 0.72, side, RUBBER)]
    p.turned((0, 0, 0), outline, 44, inside=(lerp(rim, radius, 0.5), 0))
    for g in (-0.22, 0.22):  # the grooves in the tread
        p.turned((0, 0, 0), [(radius + 0.0006, h * (g - 0.05), INK, BLACK), (radius + 0.0006, h * (g + 0.05), INK, BLACK)], 44)
    steel = paint or SILVER
    kind = PAINT if paint else CHROME
    if hub == "cap":
        prof = [(rim, h * 0.74, SILVER, CHROME), (rim - 0.012, h * 0.80, SILVER, CHROME), (rim - 0.022, h * 0.62, SILVER, CHROME), (rim * 0.80, h * 0.56, SILVER, CHROME), (rim * 0.72, h * 0.70, SILVER, CHROME),
                (rim * 0.40, h * 0.82, SILVER, CHROME), (rim * 0.36, h * 0.92, SILVER, CHROME), (rim * 0.18, h * 1.00, SILVER, CHROME), (0, h * 1.02, SILVER, CHROME)]
    else:
        prof = [(rim, h * 0.74, steel, kind), (rim - 0.012, h * 0.78, steel, kind), (rim - 0.020, h * 0.30, steel, kind), (rim * 0.76, h * 0.22, steel, kind), (rim * 0.62, h * 0.44, steel, kind), (rim * 0.42, h * 0.40, steel, kind),
                (rim * 0.40, h * 0.66, SILVER, CHROME), (rim * 0.30, h * 0.84, SILVER, CHROME), (0, h * 0.88, SILVER, CHROME)]
    p.turned((0, 0, 0), prof, 44, inside=(rim * 0.5, -h))
    p.turned((0, 0, 0), [(rim, -h * 0.72, INK, BLACK), (0, -h * 0.55, INK, BLACK)], 24, inside=(0.01, 1))
    n = 14 if hub == "cap" else 8
    for i in range(n):  # slots round the edge
        a = 2 * math.pi * i / n
        r = rim * (0.79 if hub == "cap" else 0.70)
        turn = Matrix.Rotation(-a, 3, "Y")
        p.block((r * math.cos(a), h * (0.60 if hub == "cap" else 0.34), r * math.sin(a)), (0.030, 0.02, 0.018 if hub == "cap" else 0.045), INK, BLACK, 0.004, turn)
    if hub != "cap":
        for i in range(5):
            a = 2 * math.pi * i / 5
            p.rod([(rim * 0.52 * math.cos(a), h * 0.40, rim * 0.52 * math.sin(a)), (rim * 0.52 * math.cos(a), h * 0.56, rim * 0.52 * math.sin(a))], 0.011, SILVER, CHROME, 6)
    return p


def steering(colour=INK):
    """Seen from the driver's seat; its axle is +u."""
    p = Piece("SteeringWheel")
    n, r = 28, 0.195
    ring = [(0, r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n)) for i in range(n + 1)]
    for a, b in zip(ring, ring[1:]):
        p.rod([a, b], 0.0125, colour, VINYL, 7, False)
    for a in (math.radians(200), math.radians(-20), math.radians(90)):
        if a != math.radians(90):
            p.rod([(0.02, 0, 0), (0, r * math.cos(a), r * math.sin(a))], [0.016, 0.010], SILVER, CHROME, 6)
    p.block((0.02, 0, 0), (0.035, 0.15, 0.085), colour, VINYL, 0.014)
    p.rod([(0.02, 0, 0), (0.42, 0, 0)], 0.024, colour, VINYL, 8)
    p.rod([(0.10, -0.03, 0.02), (0.09, -0.17, 0.05)], 0.006, SILVER, CHROME, 6)
    return p


# ---- what they are ----

def grille(c, z, high, wide, bars, end=1, upright=False):
    c.body.block((c.front - 0.002, 0, z), (0.02, wide, high), INK, BLACK, 0.004)
    c.body.block((c.front + 0.012, 0, z + high / 2), (0.03, wide + 0.02, 0.016), SILVER, CHROME, 0.005)
    c.body.block((c.front + 0.012, 0, z - high / 2), (0.03, wide + 0.02, 0.016), SILVER, CHROME, 0.005)
    for i in range(bars):
        k = (i + 1) / (bars + 1) - 0.5
        if upright:
            c.body.block((c.front + 0.010, k * wide, z), (0.02, 0.008, high), SILVER, CHROME, 0.002)
        else:
            c.body.block((c.front + 0.010, 0, z + k * high), (0.02, wide, 0.008), SILVER, CHROME, 0.002)


def gaps(c, a, b, v):
    """The gap beside the hood or the boot lid."""
    us = [lerp(a, b, i / 14) for i in range(15)]
    for s in (-1, 1):
        for u, w in zip(us, us[1:]):
            def p(x, d):
                y = v * c.shoulder(x)
                return x, (y + d) * s, c.belt(x) + c.crown * (1 - v ** 2.6) + 0.0022
            c.body.face([p(u, -0.003), p(w, -0.003), p(w, 0.003), p(u, 0.003)], INK, BLACK, (u, 0, 0))


def big_car(body, roof, seat, number, estate=False, law=False):
    """A long American car of the late seventies: the saloon, the estate and the sheriff's."""
    c = Car(long=5.62 if estate else 5.46, nose=0.99, base=2.96, wide=1.98, roof=1.45 if estate else 1.43, hood=((0, 0.815), (1, 0.935)), deck=((0, 0.945), (1, 0.945 if estate else 0.875)), breaks=(0.315, 0.40, 0.845) if estate else (0.315, 0.34))
    c.cowl = 1.02
    c.boot = c.back + 0.05 if estate else -1.42
    c.cabin_back = c.back + 0.16 if estate else -1.36
    front = (1.02, 0.44)
    c.marks = (-1.05, 0.83) if law else (c.back + 0.12, c.front - 0.30) if estate else ()
    wood = rgb("6B4226")

    def paint(p):
        if law and -1.05 < p.x < 0.83 and p.z > 0.34 and abs(p.y) > 0.7:
            return rgb("D9D3C0"), PAINT
        if estate and 0.40 < p.z < 0.845 and abs(p.y) > 0.6 and c.back + 0.12 < p.x < c.front - 0.30:
            return wood, WOODGRAIN
        return (mix(body, INK, 0.55), PAINT) if p.z < 0.315 else (body, PAINT)
    c.sides(paint)
    c.lid(c.cowl, c.front, body)
    gaps(c, c.cowl, c.front - 0.05, 0.93)
    c.face_of(c.front, 0.40, body)
    windows = [((-1.04, -0.84), (-0.29, -0.29)), ((-0.15, -0.15), (0.84, 0.32))]
    if estate:
        back = (c.back + 0.07, c.back + 0.42)
        windows = [((c.back + 0.30, c.back + 0.52), (-1.16, -1.16))] + [((-1.04, -1.04), (-0.29, -0.29)), windows[1]]
    else:
        back = (-1.42, -0.92)
        c.lid(c.back, c.boot, body)
        gaps(c, c.back + 0.03, c.boot - 0.02, 0.88)
    c.cabin(body, windows, front, back, roof)
    if estate:
        c.body.grid(lambda z, v: (c.back + 0.0005, v * (c.half(c.back + 0.11, z) - 0.14), z), [0.52, 0.66, 0.80], [-1, 0, 1], wood, WOODGRAIN, away=(0, 0, 0.6))
        for z in (0.52, 0.80):
            c.body.rod([(c.back - 0.004, -0.78, z), (c.back - 0.004, 0.78, z)], 0.008, rgb("B48A56"), PAINT, 6)
        c.body.grid(lambda u, v: (u, v * 0.70, 0.56), [c.back + 0.1, -1.45], [-1, 1], INK, CARPET, away=(0, 0, -3))
        for s in (-1, 1):  # a rack on the roof
            c.body.rod([(-0.2, s * 0.52, c.roof + 0.075), (-2.0, s * 0.52, c.roof + 0.075)], 0.010, SILVER, CHROME, 8)
            for u in (-0.2, -0.8, -1.4, -2.0):
                c.body.rod([(u, s * 0.52, c.roof), (u, s * 0.52, c.roof + 0.075)], 0.010, SILVER, CHROME, 6)
        for u in (-0.2, -0.8, -1.4, -2.0):
            c.body.rod([(u, -0.52, c.roof + 0.075), (u, 0.52, c.roof + 0.075)], 0.009, SILVER, CHROME, 6)
        c.strip(c.back + 0.12, c.front - 0.30, 0.845, 0.020, 0.010, rgb("B48A56"), PAINT)
        c.strip(c.back + 0.12, c.front - 0.30, 0.40, 0.020, 0.010, rgb("B48A56"), PAINT)
    c.face_of(c.back, 0.42, body)
    for line in ([(0.83, 0.34), (0.83, 0.90)], [(0.83, 0.34), (-0.22, 0.34), (-0.22, 0.90)], [(-0.22, 0.34), (-0.99, 0.34), (-1.05, 0.66), (-1.05, 0.90)]):
        c.seam(line)
    for u in (-0.10, -0.92):
        c.on_side(u, 0.86, (0.15, 0.02, 0.022), SILVER)
    if not estate:
        c.strip(c.back + 0.13, c.front - 0.13, 0.62, 0.030, 0.012, INK if law else SILVER, RUBBER if law else CHROME)
    c.strip(c.back + 0.6, c.front - 0.6, 0.30, 0.035, 0.006)
    c.bumper(1, 0.49)
    c.bumper(-1, 0.50)
    grille(c, 0.70, 0.17, 0.74, 5 if estate else 13, upright=not estate)
    for s in (-1, 1):
        for v in (0.475, 0.685):
            c.lamp(c.lamps, c.front + 0.004, s * v, 0.70, 0.175, 0.115, rgb("F4EBD2"))
        c.body.block((c.front - 0.16, (c.half(c.front - 0.16, 0.70) + 0.004) * s, 0.70), (0.12, 0.012, 0.06), rgb("C97A22"), ENAMEL, 0.004)
        if estate:
            c.lamp(c.tails, c.back - 0.004, s * 0.845, 0.68, 0.10, 0.26, rgb("B3180F"), -1)
        else:
            c.lamp(c.tails, c.back - 0.004, s * 0.60, 0.70, 0.46, 0.13, rgb("B3180F"), -1)
            c.body.block((c.back - 0.022, s * 0.44, 0.70), (0.012, 0.09, 0.10), rgb("D9D6CC"), ENAMEL, 0.004)
    c.plate(c.back - 0.012, 0.67 if not estate else 0.60, number, -1)
    c.plate(c.front + 0.118, 0.485, number, 1)
    c.mirrors(body if law else SILVER, PAINT if law else CHROME)
    c.wipers()
    c.under()
    c.inside(seat, (0.10, -0.92))
    extra = []
    if law:
        for s in (-1, 1):
            u, right = -0.10, (s, 0, 0)
            def on(p):
                return Vector((p.x, (c.half(p.x, p.z) + 0.003) * s, p.z))
            c.body.words("SHERIFF", (u, s, 0.735), right, (0, 0, 1), 0.185, rgb("3A2A17"), ENAMEL, 1.12, on)
            c.body.words("PELL COUNTY", (u, s, 0.535), right, (0, 0, 1), 0.075, rgb("3A2A17"), ENAMEL, 1.1, on)
            heart = Vector((-0.72, s, 0.70))
            tips = [heart + Vector((math.sin(math.pi * i / 5), 0, math.cos(math.pi * i / 5))) * (0.115 if i % 2 == 0 else 0.046) for i in range(10)]
            for i in range(10):
                c.body.face([on(heart), on(tips[i]), on(tips[(i + 1) % 10])], rgb("B98A2E") if i % 2 else rgb("D9AE4C"), CHROME, (-0.7, 0, 0.7), False)
        red, blue = Piece("BeaconRed"), Piece("BeaconBlue")
        c.body.block((-0.12, 0, c.roof + 0.055), (0.30, 1.16, 0.035), SILVER, CHROME, 0.01)
        for s in (-1, 1):
            c.body.rod([(-0.12, s * 0.46, c.roof - 0.01), (-0.12, s * 0.46, c.roof + 0.05)], 0.02, INK, BLACK, 8)
        red.block((-0.12, -0.36, c.roof + 0.125), (0.25, 0.42, 0.105), rgb("C21A12"), ENAMEL, 0.03)
        blue.block((-0.12, 0.36, c.roof + 0.125), (0.25, 0.42, 0.105), rgb("1C49C2"), ENAMEL, 0.03)
        c.body.block((-0.12, 0, c.roof + 0.115), (0.20, 0.24, 0.085), INK, BLACK, 0.015)
        extra = [red, blue]
        c.body.rod([(c.cowl - 0.02, -0.99, 1.02), (c.cowl + 0.02, -1.05, 1.08)], 0.012, SILVER, CHROME, 8)
        c.lamp(c.lamps, c.cowl + 0.05, -1.07, 1.09, 0.13, 0.13, rgb("F4EBD2"), 1, 0.09)
        c.body.rod([(c.back + 0.35, 0.3, c.belt(c.back + 0.35) + 0.02), (c.back + 0.28, 0.3, 1.95)], [0.006, 0.003], INK, BLACK, 5)
    return c, extra, wheel(c.wheel, c.tyre, "steel" if law else "cap", white=not law, paint=rgb("2A2622") if law else None), (c.cowl - 0.44, -0.38, 0.92, 24)


def pickup(body, second, seat, number):
    c = Car(long=5.35, nose=0.86, base=3.02, wide=2.0, sill=0.46, crease=0.86, wheel=0.385, tyre=0.245, roof=1.82, breaks=(0.50, 0.595, 0.935), hood=((0, 1.03), (1, 1.125)), deck=((0, 1.125), (1, 1.125)), lean_in=0.13, corner=0.08, doors=2, crown=0.045)
    c.cowl, c.boot = 1.02, -0.62
    c.cabin_back = -0.56

    def paint(p):
        if 0.595 < p.z < 0.935 and abs(p.y) > 0.6:
            return second, PAINT
        return (mix(body, INK, 0.6), PAINT) if p.z < 0.50 else (body, PAINT)
    c.sides(paint)
    c.lid(c.cowl, c.front, body)
    gaps(c, c.cowl, c.front - 0.04, 0.92)
    c.face_of(c.front, 0.60, body)
    c.face_of(c.back, 0.60, body)
    c.cabin(body, [((-0.44, -0.40), (0.84, 0.44))], (1.02, 0.56), (-0.62, -0.54), second)
    # The bed.
    a, b, floor = c.back + 0.055, -0.70, 0.70
    w = 0.80
    c.body.grid(lambda u, v: (u, v * w, floor + (0.012 if round(abs(v) * 20) % 2 else 0)), [a, (a + b) / 2, b], [i / 20 for i in range(-20, 21)], mix(second, INK, 0.35), STEEL, away=(0, 0, -5), rounded=False)
    for s in (-1, 1):
        c.body.grid(lambda u, z: (u, s * w, z), [a, (a + b) / 2, b], [floor, 0.9, 1.10], mix(second, INK, 0.15), PAINT, away=(-1.6, 5 * s, 0.9))
        c.body.grid(lambda u, k: (u, s * lerp(w, c.shoulder(u) + 0.01, k), 1.10 + 0.03 * math.sin(math.pi * min(1, k + 0.3))), [a, lerp(a, b, 0.33), lerp(a, b, 0.66), b], [0, 0.3, 0.7, 1], body, PAINT, away=(-1.6, 0, 0))
        r = c.arch + 0.01
        ks = [i / 14 for i in range(15)]
        def tub(k, d):
            return -c.base / 2 - r * math.cos(math.pi * k), s * (w - d), max(floor, c.wheel + r * math.sin(math.pi * k) * 0.92)
        c.body.grid(tub, ks, [0, 0.20], mix(second, INK, 0.3), PAINT, away=(-c.base / 2, 0, 0.2))
        c.body.face([tub(k, 0.20) for k in ks], mix(second, INK, 0.3), PAINT, (-c.base / 2, 3 * s, 0.8), False)
    for u, d in ((a, 9), (b, -9)):
        c.body.grid(lambda z, v: (u, v * w, z), [floor, 0.9, 1.115], [-1, 1], mix(second, INK, 0.2), PAINT, away=(u - d, 0, 0.9))
    c.body.block((b + 0.03, 0, 1.115), (0.07, 1.78, 0.03), body, PAINT, 0.008)
    c.body.block((c.back + 0.03, 0, 1.12), (0.065, 1.62, 0.035), body, PAINT, 0.01)
    c.body.block((c.back - 0.004, 0, 0.90), (0.012, 1.46, 0.26), second, PAINT, 0.005)
    c.body.words("DELVER", (c.back - 0.012, 0, 0.895), (0, 1, 0), (0, 0, 1), 0.20, body, ENAMEL, 1.5)
    # What somebody left in it: a spare wheel, a coil of rope, a crate.
    spare = wheel(c.wheel, c.tyre, "steel", paint=rgb("8E8A80"))
    k = len(c.body.v)
    for q in spare.v:  # laid flat behind the cab
        c.body.v.append(place(-1.08, 0.36, floor + 0.13) + Vector((q.x * 0 + q.z, q.y, -q.x)))
    c.body.f += [[i + k for i in g] for g in spare.f]
    c.body.c += spare.c
    c.body.s += spare.s
    for z in range(4):
        n = 26
        ring = [(-1.05 + 0.17 * math.cos(2 * math.pi * i / n), -0.42 + 0.17 * math.sin(2 * math.pi * i / n), floor + 0.03 + z * 0.026) for i in range(n + 1)]
        c.body.rod(ring, 0.014, rgb("A58C5A"), CARPET, 5, False)
    for line in ([(0.86, 0.52), (0.86, 1.08)], [(0.86, 0.52), (-0.42, 0.52), (-0.46, 1.08)], [(-0.66, 0.50), (-0.66, 1.10)]):
        c.seam(line)
    c.on_side(-0.28, 1.03, (0.16, 0.022, 0.024), SILVER)
    c.strip(c.back + 0.10, c.front - 0.10, 0.935, 0.020, 0.010)
    c.strip(c.back + 0.10, c.front - 0.10, 0.595, 0.020, 0.010)
    c.bumper(1, 0.60, 0.17)
    c.bumper(-1, 0.60, 0.15, rubber=False)
    grille(c, 0.86, 0.23, 1.02, 3)
    for s in (-1, 1):
        c.lamp(c.lamps, c.front + 0.004, s * 0.68, 0.87, 0.21, 0.16, rgb("F4EBD2"))
        c.body.block((c.front + 0.012, s * 0.68, 0.735), (0.02, 0.22, 0.055), rgb("C97A22"), ENAMEL, 0.006)
        c.lamp(c.tails, c.back - 0.004, s * 0.845, 0.86, 0.12, 0.30, rgb("B3180F"), -1)
        for u in (0.52, -1.9):  # mud flaps behind the wheels
            c.body.block((c.axles[0 if u > 0 else 1] - c.arch - 0.02, s * 0.84, 0.40), (0.012, 0.26, 0.30), INK, RUBBER, 0.004)
    c.plate(c.back - 0.10, 0.60, number, -1)
    c.plate(c.front + 0.118, 0.60, number, 1)
    c.mirrors(SILVER)
    c.wipers()
    c.under()
    c.inside(seat, (0.10,))
    # A gun rack in the rear window, as every truck here has one. Empty.
    for s in (-1, 1):
        c.body.rod([(-0.50, s * 0.42, 1.18), (-0.48, s * 0.42, 1.62)], 0.012, rgb("5B3A22"), WOODGRAIN, 6)
        for z in (1.28, 1.46):
            c.body.rod([(-0.49, s * 0.42, z), (-0.41, s * 0.42, z), (-0.40, s * 0.42, z + 0.035)], 0.010, rgb("5B3A22"), WOODGRAIN, 6)
    return c, [], wheel(c.wheel, c.tyre, "steel", paint=rgb("D9D3C0")), (c.cowl - 0.42, -0.40, 1.13, 28)


CARS = {"Saloon": lambda: big_car(rgb("7A1F1C"), rgb("E4DCC6"), rgb("7D2A22"), "4K 7712"),
        "Estate": lambda: big_car(rgb("C9B68C"), rgb("C9B68C"), rgb("7A5232"), "2B 3094", estate=True),
        "Cruiser": lambda: big_car(rgb("4A2F1B"), rgb("D9D3C0"), rgb("3B332B"), "PELL 02", law=True),
        "Pickup": lambda: pickup(rgb("1F4C63"), rgb("DAD2BC"), rgb("5A4B3C"), "7T 1956")}


def bicycle():
    """A boy's bicycle with a long seat, somebody's pride in 1981. Everything that moves is a piece of its own."""
    red, tyre = rgb("B2301F"), rgb("22211E")
    base, r = 1.02, 0.305
    f, b = base / 2, -base / 2
    frame, bars, crank = Piece("Frame"), Piece("Handlebars"), Piece("Crank")
    hub, bracket = Vector((b, 0, r)), Vector((-0.07, 0, 0.285))
    head_low, head_high = Vector((f - 0.17, 0, 0.60)), Vector((f - 0.215, 0, 0.72))
    seat_tube = Vector((-0.23, 0, 0.66))
    for a, c, w in ((head_high, seat_tube, 0.016), (head_low, bracket, 0.019), (seat_tube, bracket, 0.016), (head_low + (head_high - head_low) * 1.12, head_low - (head_high - head_low) * 0.12, 0.022)):
        frame.rod([a, c], w, red, PAINT, 12)
    for s in (-1, 1):
        frame.rod([bracket + Vector((0, 0.03 * s, 0)), Vector((b + 0.10, 0.055 * s, r - 0.004)), hub + Vector((0, 0.062 * s, 0))], 0.0095, red, PAINT, 8)
        frame.rod([seat_tube + Vector((0.0, 0.016 * s, -0.03)), Vector((b + 0.12, 0.055 * s, r + 0.165)), hub + Vector((0, 0.062 * s, 0))], 0.0085, red, PAINT, 8)
        frame.rod([hub + Vector((-0.02, 0.05 * s, 0.10)), Vector((-0.50, 0.075 * s, 0.86))], 0.007, SILVER, CHROME, 8)
    frame.rod([seat_tube, Vector((-0.292, 0, 0.850))], 0.0125, SILVER, CHROME, 10)
    frame.block((-0.292, 0, 0.835), (0.07, 0.05, 0.03), INK, BLACK, 0.008)
    # The long seat.
    n = 14
    def cushion(k, v):
        u = lerp(-0.62, -0.13, k)
        w = lerp(0.115, 0.055, smooth(0.35, 1, k)) * math.sqrt(max(0.05, 1 - (2 * k - 1) ** 8))
        z = 0.845 + 0.075 * (1 - k) ** 2.2
        return u, v * w, z + 0.032 * (1 - abs(v) ** 3)
    frame.grid(cushion, [i / n for i in range(n + 1)], [-1, -0.8, -0.4, 0, 0.4, 0.8, 1], rgb("E8E1CE"), VINYL, away=(-0.35, 0, 0.6))
    frame.grid(lambda k, v: (cushion(k, v)[0], cushion(k, v)[1], cushion(k, 1)[2] - 0.03), [i / n for i in range(n + 1)], [-1, 1], INK, VINYL, away=(-0.35, 0, 3))
    for s in (-1, 1):
        frame.grid(lambda k, t: (cushion(k, s)[0], cushion(k, s)[1], cushion(k, 1)[2] - 0.03 * t), [i / n for i in range(n + 1)], [0, 1], red, VINYL, away=(-0.35, 0, 0.85))
    for k in (0, 1):  # its two ends
        frame.face([cushion(k, v) for v in (-1, -0.8, -0.4, 0, 0.4, 0.8, 1)] + [(cushion(k, v)[0], cushion(k, v)[1], cushion(k, 1)[2] - 0.03) for v in (1, -1)], red, VINYL, (-0.35, 0, 0.85), False)
    for axle in (b,):  # a mudguard
        ks = [i / 16 for i in range(17)]
        frame.grid(lambda k, v: (axle + (r + 0.028) * math.cos(lerp(0.25, 2.75, k)), v * 0.030, r + (r + 0.028) * math.sin(lerp(0.25, 2.75, k)) + 0.006 * (1 - v * v)), ks, [-1, -0.5, 0, 0.5, 1], SILVER, CHROME, away=(axle, 0, r))
    frame.rod([(b, -0.09, r), (b, 0.09, r)], 0.008, SILVER, CHROME, 8)
    back = Vector((b + (r + 0.030) * math.cos(2.45), 0, r + (r + 0.030) * math.sin(2.45)))
    frame.block(back + Vector((-0.012, 0, 0.006)), (0.018, 0.045, 0.045), rgb("B3180F"), ENAMEL, 0.008, Matrix.Rotation(math.radians(-30), 3, "Y"))
    # The chain and its guard, on the right.
    rim = [(bracket.x + 0.095 * math.cos(math.radians(d)), bracket.z + 0.095 * math.sin(math.radians(d))) for d in range(-60, 101, 20)]
    rim += [(b + 0.045 * math.cos(math.radians(d)), r + 0.045 * math.sin(math.radians(d))) for d in range(95, 200, 20)]
    for x in (0.066, 0.076):
        frame.face([(u, x, z) for u, z in rim], red, PAINT, (-0.2, 0.071, 0.3), False)
    for p0, p1 in zip(rim, rim[1:] + rim[:1]):
        frame.face([(p0[0], 0.066, p0[1]), (p1[0], 0.066, p1[1]), (p1[0], 0.076, p1[1]), (p0[0], 0.076, p0[1])], red, PAINT, (-0.27, 0.071, 0.30))
    frame.words("SKYLARK", (-0.27, 0.0775, 0.326), (1, 0.0, 0.03), (-0.03, 0, 1), 0.046, rgb("E8E1CE"), ENAMEL, 1.1)
    for z in (0.045, -0.05):
        frame.rod([(bracket.x, 0.06, bracket.z + z * 1.9), (b, 0.06, r + z)], 0.0045, rgb("5E5850"), STEEL, 5)
    # A stand.
    frame.rod([(-0.14, -0.05, 0.27), (-0.23, -0.17, 0.02)], 0.007, SILVER, CHROME, 7)

    # Fork and handlebars turn about the head tube; that axis is their upright.
    lean = (head_high - head_low).normalized()
    top = head_high + lean * 0.02
    bars.origin = top
    for s in (-1, 1):
        bars.rod([head_low + Vector((0.005, 0.045 * s, -0.02)), Vector((f - 0.05, 0.052 * s, r + 0.10)), Vector((f, 0.052 * s, r))], [0.012, 0.011, 0.008], SILVER, CHROME, 8)
        bars.rod([top + lean * 0.03, top + lean * 0.05 + Vector((0.02, 0.06 * s, 0.01)), top + Vector((0.0, 0.16 * s, 0.24)), top + Vector((-0.05, 0.24 * s, 0.31)), top + Vector((-0.22, 0.30 * s, 0.30))], 0.0110, SILVER, CHROME, 9)
        bars.rod([top + Vector((-0.12, 0.275 * s, 0.305)), top + Vector((-0.235, 0.304 * s, 0.299))], 0.0165, red, RUBBER, 9)
        bars.rod([top + Vector((-0.06, 0.25 * s, 0.29)), top + Vector((-0.13, 0.285 * s, 0.262))], 0.005, SILVER, CHROME, 6)
        bend = [top + Vector(q) for q in ((-0.07, 0.25 * s, 0.30), (0.13, 0.22 * s, 0.30), (0.13, 0.02 * s, 0.12), (0.03, 0.02 * s, -0.10))]
        bars.rod([bend[0] * (1 - t) ** 3 + bend[1] * 3 * t * (1 - t) ** 2 + bend[2] * 3 * t * t * (1 - t) + bend[3] * t ** 3 for t in (i / 10 for i in range(11))], 0.003, INK, RUBBER, 5)
    bars.rod([head_low + Vector((0.005, -0.05, -0.02)), head_low + Vector((0.005, 0.05, -0.02))], 0.015, SILVER, CHROME, 8)
    bars.rod([head_low - lean * 0.03, top + lean * 0.05], 0.014, SILVER, CHROME, 10)
    bars.block(top + Vector((0.10, 0, 0.10)), (0.10, 0.09, 0.09), SILVER, CHROME, 0.03)
    bars.rod([top + lean * 0.05, top + Vector((0.09, 0, 0.09))], 0.008, SILVER, CHROME, 6)
    lamp = Piece("Headlights")
    lamp.origin = top
    lamp.block(top + Vector((0.152, 0, 0.10)), (0.012, 0.074, 0.074), rgb("F4EBD2"), ENAMEL, 0.006)
    ks = [i / 14 for i in range(15)]
    bars.grid(lambda k, v: (f + (r + 0.026) * math.cos(lerp(0.75, 2.45, k)), v * 0.030, r + (r + 0.026) * math.sin(lerp(0.75, 2.45, k)) + 0.006 * (1 - v * v)), ks, [-1, -0.5, 0, 0.5, 1], SILVER, CHROME, away=(f, 0, r))

    def spokes(name):
        w = Piece(name)
        n = 40
        for i in range(n):
            a, c = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
            for j in range(9):
                p0, p1 = 2 * math.pi * j / 9, 2 * math.pi * (j + 1) / 9
                def q(t, p, R=r - 0.021, k=0.021):
                    return (R + k * math.cos(p)) * math.cos(t), k * math.sin(p), (R + k * math.cos(p)) * math.sin(t)
                pale = 0.18 < (((p0 + p1) / 2) / (2 * math.pi) % 0.5) < 0.40
                m = (a + c) / 2
                w.face([q(a, p0), q(c, p0), q(c, p1), q(a, p1)], rgb("D8CFB6") if pale else tyre, RUBBER, ((r - 0.021) * math.cos(m), 0, (r - 0.021) * math.sin(m)))
        w.turned((0, 0, 0), [(r - 0.040, -0.014, SILVER, CHROME), (r - 0.048, -0.010, SILVER, CHROME), (r - 0.048, 0.010, SILVER, CHROME), (r - 0.040, 0.014, SILVER, CHROME)], 40, True, inside=(r - 0.043, 0))
        w.rod([(0, -0.045, 0), (0, 0.045, 0)], 0.016, SILVER, CHROME, 10)
        for i in range(28):
            a = 2 * math.pi * i / 28
            c = a + (0.32 if i % 4 < 2 else -0.32)
            w.rod([(0.015 * math.cos(c), 0.034 * (1 if i % 2 else -1), 0.015 * math.sin(c)), ((r - 0.045) * math.cos(a), 0, (r - 0.045) * math.sin(a))], 0.0013, SILVER, CHROME, 3, False)
        return w
    front, rear = spokes("WheelFront"), spokes("WheelRear")
    front.at, rear.at = (f, 0, r), (b, 0, r)
    crank.at = tuple(bracket)
    crank.turned((0, 0.060, 0), [(0.078, 0.003, SILVER, CHROME), (0.078, -0.003, SILVER, CHROME), (0.058, -0.003, SILVER, CHROME), (0.058, 0.003, SILVER, CHROME)], 30, True, inside=(0.068, 0))
    for i in range(5):
        a = 2 * math.pi * i / 5
        crank.rod([(0, 0.060, 0), (0.06 * math.cos(a), 0.060, 0.06 * math.sin(a))], 0.006, SILVER, CHROME, 5)
    crank.rod([(0, -0.075, 0), (0, 0.085, 0)], 0.014, SILVER, CHROME, 10)
    crank.rod([(0, 0.088, 0), (0, 0.098, -0.150)], 0.009, SILVER, CHROME, 7)
    crank.rod([(0, -0.078, 0), (0, -0.098, 0.150)], 0.009, SILVER, CHROME, 7)
    pedals = []
    for name, s in (("PedalRight", 1), ("PedalLeft", -1)):
        p = Piece(name)
        p.at = tuple(bracket + Vector((0, 0.098 * s, -0.150 * s)))
        for u in (-0.032, 0.032):
            p.block((u, 0.052 * s, 0), (0.020, 0.088, 0.022), INK, RUBBER, 0.005)
        p.rod([(0, 0, 0), (0, 0.10 * s, 0)], 0.007, SILVER, CHROME, 7)
        pedals.append(p)
    return [frame, bars, lamp, front, rear, crank, *pedals]


# ---- out of Blender ----

SHINE = {PAINT: (0.0, 0.26), CHROME: (1.0, 0.12), RUBBER: (0, 0.85), BLACK: (0, 0.75), VINYL: (0, 0.45), WOODGRAIN: (0, 0.42), ENAMEL: (0, 0.4), STEEL: (0.9, 0.5), CARPET: (0, 1.0)}


def material(name):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shader = nodes["Principled BSDF"]
    if name == "Glass":
        shader.inputs["Base Color"].default_value = (0.25, 0.3, 0.3, 1)
        shader.inputs["Alpha"].default_value = 0.22
        shader.inputs["Roughness"].default_value = 0.03
        mat.surface_render_method = "BLENDED"
        return mat
    paint = nodes.new("ShaderNodeVertexColor")
    paint.layer_name = "Col"
    links.new(paint.outputs["Color"], shader.inputs["Base Color"])
    for i, slot in enumerate(("Metallic", "Roughness")):
        ramp = nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.interpolation = "CONSTANT"
        while len(ramp.color_ramp.elements) < len(SHINE):
            ramp.color_ramp.elements.new(0.5)
        for e, (k, v) in zip(ramp.color_ramp.elements, sorted(SHINE.items())):
            e.position, e.color = max(0, (k - 0.5) / 15), (v[i],) * 3 + (1,)
        links.new(paint.outputs["Alpha"], ramp.inputs["Fac"])
        links.new(ramp.outputs["Color"], shader.inputs[slot])
    if name in ("Headlights", "Taillights", "BeaconRed", "BeaconBlue"):
        links.new(paint.outputs["Color"], shader.inputs["Emission Color"])
        shader.inputs["Emission Strength"].default_value = 0.5
    return mat


def show(path, sky, spots):
    scene = bpy.context.scene
    extra = []
    ground = bpy.data.meshes.new("Preview ground")
    ground.from_pydata([(-40, -40, 0), (40, -40, 0), (40, 40, 0), (-40, 40, 0)], [], [(0, 1, 2, 3)])
    gm = bpy.data.materials.new("Preview ground")
    gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.05, 0.048, 0.045, 1)
    gm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.55
    ground.materials.append(gm)
    extra.append(bpy.data.objects.new("Preview ground", ground))
    sun = bpy.data.lights.new("Preview sun", "SUN")
    sun.energy, sun.color, sun.angle = 3.0, (1.0, 0.72, 0.48), 0.04
    extra.append(bpy.data.objects.new("Preview sun", sun))
    extra[-1].rotation_euler = (math.radians(62), 0, math.radians(-50))
    cam = bpy.data.objects.new("Preview camera", bpy.data.cameras.new("Preview camera"))
    extra.append(cam)
    for ob in extra:
        scene.collection.objects.link(ob)
    scene.camera = cam
    world = bpy.data.worlds.new("Preview sky")
    world.use_nodes = True
    back = world.node_tree.nodes["Background"]
    if sky and os.path.exists(sky):
        image = world.node_tree.nodes.new("ShaderNodeTexEnvironment")
        image.image = bpy.data.images.load(sky)
        world.node_tree.links.new(image.outputs["Color"], back.inputs["Color"])
        back.inputs["Strength"].default_value = 0.9
    scene.world = world
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.use_raytracing = True
    scene.eevee.taa_render_samples = 24
    scene.view_settings.view_transform = "AgX"
    scene.render.resolution_x, scene.render.resolution_y = 960, 600
    for i, (at, to, lens) in enumerate(spots):
        cam.location, cam.data.lens, cam.data.clip_start = place(*at), lens, 0.02
        cam.rotation_euler = (place(*to) - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = "%s_%d.png" % (path, i)
        bpy.ops.render.render(write_still=True)
    for ob in extra:
        bpy.data.objects.remove(ob)


def main():
    name, project, previews = sys.argv[sys.argv.index("--") + 1:][:3]
    sky = (sys.argv[sys.argv.index("--") + 1:] + [None])[3]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    random.seed(name)
    made, stands = [], {}
    if name == "Bicycle":
        pieces = bicycle()
        for p in pieces:
            p.at = getattr(p, "at", None)
        spots = [((1.5, 1.5, 0.9), (0, 0, 0.5), 45), ((-1.7, -1.1, 1.0), (0, 0, 0.5), 45), ((0.3, 1.0, 0.6), (-0.05, 0, 0.42), 45)]
    else:
        car, more, tyre, (u, v, z, tilt) = CARS[name]()
        pieces = car.finish() + more
        rim = steering()
        rim.at, rim.tilt = (u, v, z), tilt
        pieces.append(rim)
        spots = [((4.9, 3.6, 1.55), (0.15, 0, 0.62), 42), ((-5.1, -3.3, 1.8), (-0.1, 0, 0.62), 42), ((0.25, 7.2, 1.1), (-0.1, 0, 0.7), 46), ((-0.45, -0.36, 1.25 + car.sill - 0.27), (1.4, -0.12, 0.93 + car.sill - 0.27), 22)]
    still = [p for p in pieces if getattr(p, "at", None) is None and p.name != "Glass"]
    dim = shading(still)
    paints = {}
    for p in pieces:
        kind = p.name if p.name in ("Glass", "Headlights", "Taillights", "BeaconRed", "BeaconBlue") else "Vehicle"
        paints[kind] = paints.get(kind) or material(kind)
        origin = getattr(p, "origin", None)
        if origin is not None:  # modelled where it sits, turned about its own point
            p.v = [q - place(*origin) for q in p.v]
        ob = p.build(paints[kind], dim if p in still and origin is None and kind == "Vehicle" else None)
        where = getattr(p, "at", None) or origin
        if where is not None:
            ob.location = place(*where)
        ob.rotation_euler.x = math.radians(getattr(p, "tilt", 0))
        made.append(ob)
    if name != "Bicycle":
        first = None
        for tag, a, s in (("FL", 0, -1), ("FR", 0, 1), ("RL", 1, -1), ("RR", 1, 1)):
            ob = first and bpy.data.objects.new("Wheel" + tag, first.data)
            if ob:
                bpy.context.scene.collection.objects.link(ob)
            else:
                ob = first = tyre.build(paints["Vehicle"], shading([tyre], reach=0.12))
            ob.name = "Wheel" + tag
            ob.location = place(car.axles[a], s * (car.wide / 2 - car.tyre / 2 - 0.045), car.wheel)
            ob.rotation_euler.z = 0 if s > 0 else math.pi
            made.append(ob)
    folder = os.path.join(project, "Assets", "_Project", "Art", "Vehicles")
    os.makedirs(folder, exist_ok=True)
    blend = os.path.join(project, "ArtSource", "Blender", name + ".blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in made:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = made[0]
    fbx = os.path.join(folder, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH"}, colors_type="SRGB", apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", bake_space_transform=True)
    if previews != "-":
        show(os.path.join(previews, name), sky, spots)
    forget_where(blend)
    forget_where(fbx)
    count = {ob.name: sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in made}
    print("[Drawdown] %s: %d triangles %s, fbx %d KB" % (name, sum(count.values()), count, os.path.getsize(fbx) // 1024))


main()
