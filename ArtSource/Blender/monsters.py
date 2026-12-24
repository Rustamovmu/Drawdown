"""Prepares what lives around Pell Lake: the stag at the bend, the hill that gets up, and the Drowned. Run fetch_people.py first.

blender --background --factory-startup --python monsters.py -- <download folder> <project folder> <preview folder>
PART=Weed, Stag, Giant, Drowned1..Drowned4 or DrownedMoves does only that one, so several can run side by side.

The stag is "Old Deer (Male)" and the hill is "Forest Monster", both made and animated by Čestmír Dammer (CC0). Their skeletons are rebuilt without
the helpers they were animated with, their skins are repainted from scanned mud, rock, moss and leaves, and everything they do in the game
is cut from the moves they came with. The Drowned are the coats of Old Pell (Microsoft Rocketbox, adults only) with somebody still in them.
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from people import *  # noqa: E402,F401,F403

MONSTERS = os.path.join(PROJECT, "Assets", "_Project", "Art", "Monsters")
RATE = 30
WEEDS = 4  # bundles side by side on Weed.png


# ---- pictures ----

def read(path, size=None):
    im = bpy.data.images.load(path)
    im.colorspace_settings.name = "Non-Color"  # the numbers in the file, as they are
    if size and im.size[0] != size:
        im.scale(size, size)
    w, h = im.size
    x = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(x)
    bpy.data.images.remove(im)
    return x.reshape(h, w, 4)


def write(name, x, quality=90):
    see_through = x.shape[2] == 4
    h, w = x.shape[:2]
    x = np.clip(x if see_through else np.dstack([x, np.ones((h, w), np.float32)]), 0, 1).astype(np.float32)
    im = bpy.data.images.new(name, w, h, alpha=see_through)
    im.colorspace_settings.name = "Non-Color"
    im.pixels.foreach_set(x.ravel())
    path = os.path.join(MONSTERS, name + (".png" if see_through else ".jpg"))
    im.filepath_raw, im.file_format = path, "PNG" if see_through else "JPEG"
    im.save() if see_through else im.save(quality=quality)
    bpy.data.images.remove(im)
    return path


def scan(name, size, times, kind="colour"):
    """A scanned surface, laid `times` times across a picture of that size."""
    x = read(os.path.join(DOWNLOADS, "tex", "%s_%s.jpg" % (name, kind)), size // times)[..., :3]
    return np.tile(x, (times, times, 1))


def grey(x):
    return x[..., 0] * 0.3 + x[..., 1] * 0.59 + x[..., 2] * 0.11


def ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def clouds(size, seed, rough=5):
    """Soft patches between 0 and 1 that repeat at the edges."""
    dice, out = np.random.default_rng(seed), np.zeros((size, size), np.float32)
    f = np.hypot(np.fft.fftfreq(size)[:, None], np.fft.fftfreq(size)[None]) * size
    wave = np.fft.fft2(dice.standard_normal((size, size))) / np.maximum(f, 1) ** 1.6 * (f < size / rough)
    wave[0, 0] = 0
    out = np.real(np.fft.ifft2(wave)).astype(np.float32)
    out = (out - out.mean()) / out.std()
    return ease(-1.6, 1.6, out)


def spread(x, there, steps):
    """Lets the paint run over the edges of its pieces, so no seam shows the bare sheet."""
    x, there = x.copy(), there.copy()
    for _ in range(steps):
        total, count = np.zeros_like(x), np.zeros(there.shape, np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            near = np.roll(there, (dy, dx), (0, 1))
            total += np.roll(x, (dy, dx), (0, 1)) * near[..., None]
            count += near
        new = ~there & (count > 0)
        x[new] = total[new] / count[new][:, None]
        there |= new
    return x


def carved(*maps):
    """Several bump maps in one: their slopes add up."""
    x = sum(m[..., 0] * 2 - 1 for m in maps)
    y = sum(m[..., 1] * 2 - 1 for m in maps)
    n = np.dstack([x, y, np.ones_like(x)])
    return n / np.linalg.norm(n, axis=2, keepdims=True) * 0.5 + 0.5


def upright(x):
    """Whether green means up can be worked out, because a real bump map agrees with itself."""
    nx, ny = x[..., 0] - 0.5, x[..., 1] - 0.5
    if float((np.gradient(nx, axis=0) * np.gradient(ny, axis=1)).sum()) < 0:
        x[..., 1] = 1 - x[..., 1]
    return x


def between(a, b, share):
    return a * (1 - share[..., None]) + b * share[..., None]


def paint_weed():
    """Water weed, as it hangs from things that have stood in a lake: four bundles of long wet strands."""
    w, h = 1024, 1024
    x = np.zeros((h, w, 4), np.float32)
    x[..., :3] = (0.085, 0.092, 0.050)
    dice = np.random.default_rng(1953)
    rows = np.arange(h)
    across = np.arange(w)
    for bundle in range(WEEDS):
        middle, room = (bundle + 0.5) * w / WEEDS, w / WEEDS * 0.40
        for k in range(58):
            length = h * (0.42 + 0.50 * dice.random() ** 0.7) * (1 - 0.25 * (k % 3 == 0))
            knot = dice.random() * 2 - 1
            top, end = middle + knot * room * 0.16, middle + (dice.random() * 2 - 1) * room
            begins = int(h * 0.05 * dice.random() + h * 0.02 * knot ** 2)
            thick, bend, turns = 1.4 + 3.6 * dice.random() ** 2, 7 + 20 * dice.random(), 1 + 2.5 * dice.random()
            phase, light = dice.random() * 6.28, 0.55 + 0.9 * dice.random()
            hue = np.array((0.115, 0.120, 0.058)) if dice.random() < 0.7 else np.array((0.150, 0.112, 0.062))
            for row in rows[:int(length)]:
                t = row / length
                centre = top + (end - top) * t ** 0.6 + bend * math.sin(t * turns * 6.28 + phase) * t
                wide = (thick * (1 - t) ** 0.45 + 0.4) * min(1, 0.35 + row / 40)
                a, b = max(int(centre - wide - 2), 0), min(int(centre + wide + 2), w - 1)
                d = np.abs(across[a:b] - centre)
                cover = np.clip(wide + 0.5 - d, 0, 1)
                shine = 0.62 + 0.38 * np.clip(1 - d / wide, 0, 1)
                y = h - 1 - row - begins
                if y < 0:
                    break
                x[y, a:b, :3] = x[y, a:b, :3] * (1 - cover[:, None]) + hue * light * shine[:, None] * cover[:, None]
                x[y, a:b, 3] = np.maximum(x[y, a:b, 3], cover)
    write("Weed", x)


# ---- skeletons ----

class Pose(dict):
    """Where every bone is, by name, in metres from where the animal stands."""


class Beast:
    """A model that somebody animated with helpers, turned into bones that simply move."""

    def __init__(self, arm, meshes, scale, keep, parents=None):
        self.arm, self.scale = arm, scale
        self.names = [b.name for b in arm.data.bones if keep(b.name)]
        up = {}
        for n in self.names:
            p = arm.data.bones[n].parent
            while p is not None and p.name not in self.names:
                p = p.parent
            up[n] = p.name if p else None
        up.update(parents or {})
        self.up = up
        order = []
        while len(order) < len(self.names):  # parents first
            order += [n for n in self.names if n not in order and (up[n] is None or up[n] in order)]
        self.names = order
        self.rest = {n: self.sized(arm.matrix_world @ arm.data.bones[n].matrix_local) for n in order}
        self.long = {n: arm.data.bones[n].length * scale for n in order}
        self.takes = {}
        self.meshes = meshes

    def sized(self, m):
        return Matrix.LocRotScale(m.translation * self.scale, turn(m), None)

    def at(self, action, frame):
        a = bpy.data.actions[action]
        data = self.arm.animation_data_create()
        data.action = a
        if a.slots and data.action_slot is None:
            data.action_slot = a.slots[0]
        bpy.context.scene.frame_set(int(math.floor(frame)), subframe=frame - math.floor(frame))
        return Pose((n, self.sized(self.arm.matrix_world @ self.arm.pose.bones[n].matrix)) for n in self.names)

    def local(self, pose):
        """How far every bone is turned and moved from where it rests on its parent."""
        out = {}
        for n in self.names:
            p = self.up[n]
            base = pose[p] @ self.rest[p].inverted() @ self.rest[n] if p else self.rest[n]
            out[n] = base.inverted() @ pose[n]
        return out

    def whole(self, local):
        pose = Pose()
        for n in self.names:
            p = self.up[n]
            pose[n] = (pose[p] @ self.rest[p].inverted() @ self.rest[n] if p else self.rest[n]) @ local[n]
        return pose

    def mixed(self, a, b, share, only_=None):
        la, lb = self.local(a), self.local(b)
        out = {}
        for n in self.names:
            s = share if only_ is None else only_.get(n, 0) * share
            qa, qb = la[n].to_quaternion(), lb[n].to_quaternion()
            if qa.dot(qb) < 0:
                qb.negate()
            out[n] = Matrix.LocRotScale(la[n].translation.lerp(lb[n].translation, s), qa.slerp(qb, s), None)
        return self.whole(out)

    def nudged(self, pose, turns):
        """Turns some bones a little about the world's axes: right (x), back (y), up (z), in degrees."""
        local = self.local(pose)
        for n, angles in turns.items():
            q = turn(pose[n])
            about = Quaternion((1, 0, 0), math.radians(angles[0])) @ Quaternion((0, 1, 0), math.radians(angles[1])) @ Quaternion((0, 0, 1), math.radians(angles[2]))
            local[n] = local[n] @ (q.inverted() @ about @ q).to_matrix().to_4x4()
        return self.whole(local)

    def reached(self, pose, limb, target, facing, bends=None, slack=0.0):
        """Puts the end of a limb of two bones on a spot. `facing` is how the last bone is turned, `bends` where its knee points if not where it did.
        A shoulder may glide a little (`slack`) before the limb falls short."""
        upper, lower, end = limb
        a, b, c = (pose[n].translation.copy() for n in limb)
        long, short = (b - a).length, (c - b).length
        way = target - a
        if bends is None:
            bends = (b - a) - (c - a) * ((b - a).dot(c - a) / (c - a).length_squared)
        a += way.normalized() * max(0.0, min(slack, way.length - (long + short) * 0.985))
        way = target - a
        far = max(abs(long - short) * 1.02, min(way.length, (long + short) * 0.998))
        way.normalize()
        out_ = (bends - way * bends.dot(way)).normalized()
        along = (long * long + far * far - short * short) / (2 * far)
        knee = a + way * along + out_ * math.sqrt(max(0.0, long * long - along * along))
        foot = a + way * far
        was = pose[upper].translation
        turned = {upper: (b - was).rotation_difference(knee - a) @ turn(pose[upper]), lower: (c - b).rotation_difference(foot - knee) @ turn(pose[lower]), end: facing}
        at = {upper: a, lower: knee, end: foot}
        local, new = self.local(pose), Pose(pose)
        for n in limb:
            new[n] = Matrix.LocRotScale(at[n], turned[n], None)
        fixed = self.local(new)
        for n in limb:
            local[n] = fixed[n]
        return self.whole(local)

    def standing(self, pose, moved):
        return Pose((n, Matrix.Translation(moved) @ m) for n, m in pose.items())

    def build(self, name):
        """A new skeleton and one mesh on it, with every take as an action."""
        data = bpy.data.armatures.new(name)
        rig = bpy.data.objects.new(name, data)
        bpy.context.scene.collection.objects.link(rig)
        only([rig], rig)
        bpy.ops.object.mode_set(mode="EDIT")
        for n in self.names:
            b = data.edit_bones.new(n)
            m = self.rest[n]
            b.head = m.translation
            b.tail = m.translation + (m.to_quaternion() @ Vector((0, 1, 0))) * max(self.long[n], 0.01)
            b.align_roll(m.to_quaternion() @ Vector((0, 0, 1)))
            if self.up[n]:
                b.parent = data.edit_bones[self.up[n]]
        bpy.ops.object.mode_set(mode="OBJECT")
        self.rest = {n: rig.data.bones[n].matrix_local.copy() for n in self.names}  # to the last digit
        rig.animation_data_create()
        for take, poses in self.takes.items():
            if take in bpy.data.actions:  # the downloaded one of the same name, or ours would become "Idle.001"
                bpy.data.actions[take].name = "Downloaded " + take
            action = bpy.data.actions.new(take)
            action.use_fake_user = True
            rig.animation_data.action = action
            locals_ = [self.local(p) for p in poses]
            for n in self.names:
                bone = rig.pose.bones[n]
                bone.rotation_mode = "QUATERNION"
                moves = max(l[n].translation.length for l in locals_) > 0.0008 * max(1, self.scale * 10) or self.up[n] is None
                was = None
                for f, l in enumerate(locals_):
                    q = l[n].to_quaternion().normalized()
                    if was is not None and was.dot(q) < 0:
                        q.negate()
                    was = q
                    bone.rotation_quaternion = q
                    bone.keyframe_insert("rotation_quaternion", frame=f)
                    if moves:
                        bone.location = l[n].translation
                        bone.keyframe_insert("location", frame=f)
        self.rig = rig
        return rig


def open_model(path):
    bpy.ops.wm.open_mainfile(filepath=path, load_ui=False, use_scripts=False)
    arm = bpy.data.objects["Armature"]
    meshes = [o for o in bpy.data.objects if o.type == "MESH" and o.parent == arm]
    for o in list(bpy.data.objects):
        if o is not arm and o not in meshes:
            bpy.data.objects.remove(o)
    for coll in bpy.data.collections:
        coll.hide_viewport = coll.hide_render = False
    for o in meshes + [arm]:
        o.hide_viewport = o.hide_render = False
        o.hide_set(False)
    if bpy.context.mode != "OBJECT":  # the files were saved while somebody was posing them
        bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.scene.render.fps = 24
    return arm, meshes


def one_mesh(meshes, arm, scale, name, keep_uv="UVMap", rounder=1):
    """Joins the pieces, makes them rounder, and puts them at the size they have in the game. They are in the pose they were built in."""
    for o in meshes:
        for m in list(o.modifiers):
            o.modifiers.remove(m)
        if o.data.shape_keys:
            o.shape_key_clear()
        for layer in [l.name for l in o.data.uv_layers if l.name != keep_uv]:
            o.data.uv_layers.remove(o.data.uv_layers[layer])
        world = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = world
    only(meshes, meshes[0])
    if len(meshes) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if rounder:
        smooth = ob.modifiers.new("Rounder", "SUBSURF")
        smooth.levels, smooth.boundary_smooth = rounder, "PRESERVE_CORNERS"
        bpy.ops.object.modifier_apply(modifier=smooth.name)
    ob.data.transform(Matrix.Scale(scale, 4))
    for p in ob.data.polygons:
        p.use_smooth = True
    ob.name = ob.data.name = name
    return ob


def dress(ob, beast_names, up_of, rig):
    """Weights only for bones that are still there; what hung on a helper hangs on the nearest bone above it."""
    for g in list(ob.vertex_groups):
        if g.name not in beast_names:
            heir = up_of(g.name)
            if heir:
                target = ob.vertex_groups.get(heir) or ob.vertex_groups.new(name=heir)
                for v in ob.data.vertices:
                    for e in v.groups:
                        if e.group == g.index:
                            target.add([v.index], e.weight, "ADD")
            ob.vertex_groups.remove(g)
    ob.parent = rig
    ob.modifiers.new("Bones", "ARMATURE").object = rig


# ---- weed ----

class Weeds:
    """Strips of weed hanging from a skinned thing. They are hung while it stands in a pose, so that they hang straight down in that pose.
    With a second pose they get a second shape, which the game blends in as the animal goes from one to the other."""

    def __init__(self, ob, rest, poses, seed):
        self.ob, self.rest, self.poses, self.dice = ob, rest, poses, np.random.default_rng(seed)
        names = {g.index: g.name for g in ob.vertex_groups}
        self.first = len(ob.data.vertices)
        self.owner, self.points_, self.facings = [None] * self.first, [], []
        for pose in poses:
            moved = {n: pose[n] @ rest[n].inverted() for n in pose}
            points, facing = [], []
            for v in ob.data.vertices:
                total, p, d, best = 0.0, Vector(), Vector(), (0, "")
                for g in v.groups:
                    n = names[g.group]
                    if n in moved and g.weight > 0:
                        p += (moved[n] @ v.co) * g.weight
                        d += (moved[n].to_3x3() @ v.normal) * g.weight
                        total += g.weight
                        best = max(best, (g.weight, n))
                points.append(p / total if total else v.co.copy())
                facing.append(d.normalized() if total else v.normal.copy())
                self.owner[v.index] = best[1]
            self.points_.append(points)
            self.facings.append(facing)
        self.points, self.facing = self.points_[0], self.facings[0]
        self.shapes, self.faces, self.uvs, self.bones = [[] for _ in poses], [], [], []

    def spots(self, bones, count, where=lambda p, n: True, apart=0.0):
        found = [i for i, n in enumerate(self.owner) if n in bones and where(self.points[i], self.facing[i])]
        self.dice.shuffle(found)
        out = []
        for i in found:
            if len(out) == count:
                break
            if all((self.points[i] - self.points[j]).length > apart for j in out):
                out.append(i)
        return out

    def ribbon(self, sides, steps, bone, u0, flip):
        """`sides(pose, t)` gives the two edges of the strip at t, from 0 where it is caught to 1 at its end."""
        first = len(self.bones)
        for which, pose in enumerate(self.poses):
            back = self.rest[bone] @ pose[bone].inverted()
            for k in range(steps + 1):
                self.shapes[which] += [back @ p for p in sides(which, k / steps)]
        for k in range(steps + 1):
            for s in (0, 1):
                self.uvs.append((u0 + ((s == 1) != flip) / WEEDS, 1 - k / steps))
                self.bones.append(bone)
        for k in range(steps):
            a = first + k * 2
            self.faces.append((a, a + 1, a + 3, a + 2))

    def hang(self, i, long, wide, out=0.25, steps=5):
        """One strip and a second one across it, falling from vertex i."""
        for turned in (0.0, 1.35):
            def sides(which, t):
                n = self.facings[which][i]
                away = Vector((n.x, n.y, 0))
                away = away.normalized() if away.length > 0.2 else Vector((math.cos(i), math.sin(i), 0))
                side = Vector((-away.y, away.x, 0))
                across = (side * math.cos(turned) + away * math.sin(turned)) * wide * 0.5
                at = self.points_[which][i] - n * wide * 0.05 + Vector((0, 0, wide * 0.06)) + away * (wide * out * math.sin(min(t * 2.2, 1.57))) - Vector((0, 0, long * t))
                return at - across, at + across
            self.ribbon(sides, steps, self.owner[i], self.dice.integers(WEEDS) / WEEDS, self.dice.random() < 0.5)

    def add_to(self, material):
        me = bpy.data.meshes.new("Weed")
        me.from_pydata([tuple(v) for v in self.shapes[0]], [], self.faces)
        layer = me.uv_layers.new(name=self.ob.data.uv_layers[0].name)
        for loop in me.loops:
            layer.data[loop.index].uv = self.uvs[loop.vertex_index]
        me.materials.append(material)
        o = bpy.data.objects.new("Weed", me)
        bpy.context.scene.collection.objects.link(o)
        for n in set(self.bones):
            o.vertex_groups.new(name=n).add([i for i, b in enumerate(self.bones) if b == n], 1, "REPLACE")
        for p in me.polygons:
            p.use_smooth = True
        only([o, self.ob], self.ob)
        bpy.ops.object.join()

    def second_shape(self, name):
        self.ob.shape_key_add(name="Basis", from_mix=False)
        key = self.ob.shape_key_add(name=name, from_mix=False)
        for i, p in enumerate(self.shapes[1]):
            assert (self.ob.data.vertices[self.first + i].co - self.shapes[0][i]).length < 1e-3
            key.data[self.first + i].co = p


# ---- the way out ----

def material(name, picture_=None, rough=0.7, bump=None, glow=None):
    """What it looks like in the preview; Unity puts its own in place by name."""
    mat = bpy.data.materials.new(name)
    mat.name = name
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    nodes.clear()
    surface, out = nodes.new("ShaderNodeBsdfPrincipled"), nodes.new("ShaderNodeOutputMaterial")
    surface.inputs["Roughness"].default_value = rough
    links.new(surface.outputs["BSDF"], out.inputs["Surface"])
    if picture_:
        im = nodes.new("ShaderNodeTexImage")
        im.image = bpy.data.images.load(picture_)
        links.new(im.outputs["Color"], surface.inputs["Base Color"])
        if picture_.endswith(".png"):
            links.new(im.outputs["Alpha"], surface.inputs["Alpha"])
            mat.surface_render_method = "DITHERED"
    if bump:
        im, n = nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeNormalMap")
        im.image = bpy.data.images.load(bump)
        im.image.colorspace_settings.name = "Non-Color"
        links.new(im.outputs["Color"], n.inputs["Color"])
        links.new(n.outputs["Normal"], surface.inputs["Normal"])
    if glow:
        surface.inputs["Emission Color"].default_value = (*glow, 1)
        surface.inputs["Emission Strength"].default_value = 2
    return mat


def deliver(rig, ob, name, takes=True, weeds=None, second=None):
    bpy.context.scene.render.fps = RATE
    if ob is not None and (second or not ob.data.shape_keys):  # flat pieces only: Unity warns about anything that crosses itself
        only([ob], ob)
        cut = ob.modifiers.new("Triangles", "TRIANGULATE")
        while ob.modifiers[0] != cut:
            bpy.ops.object.modifier_move_up(modifier=cut.name)
        bpy.ops.object.modifier_apply(modifier=cut.name)
        if second:
            weeds.second_shape(second)
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis.identity()
    bpy.context.view_layer.update()
    only([o for o in (rig, ob) if o], rig)
    fbx = os.path.join(MONSTERS, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE",
                             use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=takes, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_simplify_factor=0.3, bake_anim_force_startend_keying=True, path_mode="STRIP")
    forget_where(fbx)
    print("[monsters] %s.fbx %d KB, %d triangles, %d bones" % (name, os.path.getsize(fbx) // 1024, len(ob.data.polygons) if ob else 0, len(rig.data.bones)))


def photographs(rig, ob, name, shots, size=(640, 520)):
    scene = bpy.context.scene
    for o in list(bpy.data.objects):
        if o not in (rig, ob):
            bpy.data.objects.remove(o)
    scene.render.engine, scene.view_settings.view_transform = "BLENDER_EEVEE", "AgX"
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = *size, 100
    s = scene.render.image_settings
    s.file_format, s.color_mode = "PNG", "RGB"
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.36, 0.40, 0.44, 1)
    scene.world = world
    sun, cam = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")), bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    sun.data.energy, sun.rotation_euler, cam.data.lens = 4, (0.9, 0.1, 0.7), 60
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam
    for i, (take, frame, at, angle, away, *second) in enumerate(shots):
        if ob.data.shape_keys:
            ob.data.shape_keys.key_blocks[1].value = second[0] if second else 0
        rig.animation_data.action = bpy.data.actions[take]
        scene.frame_set(frame)
        at = Vector(at)
        cam.location = at + Vector((math.sin(angle) * away, -math.cos(angle) * away, away * 0.12))
        cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(PREVIEWS, "%s_%d.png" % (name, i))
        bpy.ops.render.render(write_still=True)


def keep_blend(name):
    path = os.path.join(PROJECT, "ArtSource", "Blender", name + ".blend")
    for im in list(bpy.data.images):
        bpy.data.images.remove(im)
    bpy.context.scene.render.filepath = "_" * 1000  # or the end of the longer, older path stays in the file
    bpy.context.scene.render.filepath = "//"
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=path, compress=True)
    forget_where(path)


def seconds(start, end, long):
    """The frames of an old move, read at the pace of the new one."""
    count = max(2, round(long * RATE))
    return [start + (end - start) * i / count for i in range(count + 1)]


def eased(frames):
    a, b, n = frames[0], frames[-1], len(frames) - 1
    return [a + (b - a) * (lambda t: t * t * (3 - 2 * t))(i / n) for i in range(n + 1)]


def through(points, t):
    """A smooth curve that comes round again: (when, value, how fast there or None) for each point."""
    n = len(points)
    fast = []
    for i, (at, value, given) in enumerate(points):
        a, b = points[i - 1], points[(i + 1) % n]
        fast.append(given if given is not None else (b[1] - a[1]) / (((b[0] - a[0]) % 1.0) or 1.0))
    t %= 1.0
    i = max(k for k in range(n) if points[k][0] <= t + 1e-9)
    j = (i + 1) % n
    long = (points[j][0] - points[i][0]) % 1.0 or 1.0
    u = (t - points[i][0]) / long
    return ((2 * u ** 3 - 3 * u * u + 1) * points[i][1] + (u ** 3 - 2 * u * u + u) * long * fast[i]
            + (3 * u * u - 2 * u ** 3) * points[j][1] + (u ** 3 - u * u) * long * fast[j])


def in_step(beast, poses, limb, metres, low):
    """While a foot is down it goes back exactly as fast as the ground does: `metres` in one round. What it does in the air is carried along."""
    count = len(poses) - 1
    ends = [poses[i][limb[2]].translation.copy() for i in range(count)]
    floor = min(p.z for p in ends)
    down = [p.z < floor + low for p in ends]
    first = next(i for i in range(count) if down[i] and not down[i - 1])
    long = next(k for k in range(1, count) if not down[(first + k) % count])
    slope = metres / count
    middle = sum(ends[(first + k) % count].y for k in range(long)) / long
    moved = [0.0] * count
    for k in range(long):
        i = (first + k) % count
        moved[i] = middle + (k - (long - 1) / 2) * slope - ends[i].y
    a, b = moved[(first + long - 1) % count], moved[first]
    for k in range(count - long):
        u = (k + 1) / (count - long + 1)
        moved[(first + long + k) % count] = a + (b - a) * u * u * (3 - 2 * u)
    out = []
    for i in range(count + 1):
        k = i % count
        spot = ends[k] + Vector((0, moved[k], 0))
        out.append(beast.reached(poses[i], limb, spot, turn(poses[i][limb[2]]), slack=0.15))
    print("[monsters] %s is down for %d of %d frames, moved by %.2f m at most" % (limb[2], long, count, max(abs(m) for m in moved)))
    return out, first / count


# ---- the stag ----

LEAP = 5.2     # metres in one round of its gallop
CONTACT = 0.23  # of that round each hoof is on the ground
DIES = os.environ.get("DIES", "Die.000")
STAG = 0.355  # two and a half metres to the tips: half as much again as a real one


def paint_stag():
    size, there = 1024, None
    pics = os.path.join(DOWNLOADS, "monsters", "deer", "pics")
    mud, bumps_ = scan("brown_mud_03", size, 2), scan("brown_mud_03", size, 2, "normal")
    wet = clouds(size, 7)
    for part, source, bump in (("Body", "body", "deer-body-normal"), ("Head", "head", "deer-head-normal")):
        x = read(os.path.join(pics, source + ".png"), size)[..., :3]
        blue = (x[..., 2] > x[..., 0] + 0.12) & (x[..., 2] > 0.3)
        there = ~blue & (x.max(2) > 0.03)
        for _ in range(3):  # the paint near the blue lines is blue as well
            there &= np.roll(there, 1, 0) & np.roll(there, -1, 0) & np.roll(there, 1, 1) & np.roll(there, -1, 1)
        x = spread(x, there, 40)
        light = grey(x)
        fur = light[..., None] ** 1.15 * np.array((0.56, 0.52, 0.47), np.float32) + 0.012
        fur = fur * 0.88 + x * 0.12 * 0.5
        dirt = mud * 0.52
        share = ease(0.45, 0.85, wet) * (0.62 if part == "Body" else 0.35)
        write("Stag_" + part, between(fur, dirt, share))
        n = upright(read(os.path.join(pics, bump + ".png"), size)[..., :3])
        write("Stag_%s_Normal" % part, carved(n, between(np.full_like(n, 0.5), bumps_, share * 0.8)))
    x = read(os.path.join(pics, "deer-antlers.png"), size)[..., :3]
    there = ~((x[..., 0] > 0.7) & (x[..., 1] > 0.6) & (x[..., 2] < 0.55))
    for _ in range(2):
        there &= np.roll(there, 1, 0) & np.roll(there, -1, 0) & np.roll(there, 1, 1) & np.roll(there, -1, 1)
    x = spread(x, there, 30)
    write("Stag_Antlers", grey(x)[..., None] * np.array((0.62, 0.56, 0.45), np.float32) * (0.55 + 0.6 * wet[..., None]))
    write("Stag_Antlers_Normal", upright(read(os.path.join(pics, "deer-antlers-normal.png"), size)[..., :3]))


def hoof(beast, meshes, stand, bone):
    """The point on which it stands: the lowest one the last bone of the leg carries."""
    lowest = None
    for ob in meshes:
        if bone not in ob.vertex_groups:
            continue
        group = ob.vertex_groups[bone].index
        for v in ob.data.vertices:
            if v.groups and max(v.groups, key=lambda g: g.weight).group == group:
                p = stand[bone] @ beast.rest[bone].inverted() @ ((ob.matrix_world @ v.co) * STAG)
                if lowest is None or p.z < lowest.z:
                    lowest = p
    return lowest


def gallop(beast, stand, pose, t, tips):
    """Its back moves as it was drawn. Its legs did not keep up with the ground, so they are led anew: hind legs, fore legs, and a long leap."""
    for limb, lands, middle, knee in ((("Frontleg_L", "Frontleg_L.001", "Frontleg_L.002"), 0.76, -0.16, -1), (("Frontleg_R", "Frontleg_R.001", "Frontleg_R.002"), 0.85, -0.16, -1),
                                      (("Backleg_L", "Backleg_L.001", "Backleg_L.002"), 0.00, 0.62, 1), (("Backleg_R", "Backleg_R.001", "Backleg_R.002"), 0.09, 0.62, 1)):
        d, half, u = CONTACT, CONTACT * LEAP / 2, t - lands
        y = through([(0, -half, LEAP), (d, half, LEAP), (d + 0.13, half + 0.20, None), (d + 0.34, 0.12, None), (d + 0.55, -half - 0.02, None), (0.92, -half - 0.20, None)], u)
        z = through([(0, 0, 0), (d, 0, 0), (d + 0.13, 0.26, None), (d + 0.34, 0.52, None), (d + 0.55, 0.40, None), (0.92, 0.10, None)], u)
        toe = through([(0, -24, None), (d * 0.5, 4, None), (d, 40, None), (d + 0.13, 78, None), (d + 0.34, 70, None), (d + 0.55, 18, None), (0.92, -30, None)], u)
        home, tip = stand[limb[2]], tips[limb[2]]
        about = Quaternion((1, 0, 0), math.radians(toe))
        spot = Vector((tip.x, middle + y, tip.z + z)) - about @ (tip - home.translation)
        pose = beast.reached(pose, limb, spot, about @ turn(home), Vector((0, knee, 0.15)), 0.16)
    return pose


def stag():
    paint_stag()
    arm, meshes = open_model(os.path.join(DOWNLOADS, "monsters", "deer", "deer1.blend"))
    beast = Beast(arm, meshes, STAG, lambda n: not n.startswith("IK"))
    neck = {"Backbone.002": 0.75, "Head": 0.75, "Backbone.001": 0.12}
    down = beast.at("Eat.001", 25)

    beast.takes["Idle"] = [beast.at("Idle.000", f) for f in seconds(0, 160, 6.6)]
    beast.takes["Look"] = [beast.at("LookAround.000", f) for f in seconds(0, 140, 5.8)]
    stand = beast.at("Eat.001", 0)
    # A warning: the antlers come down, and it stamps twice with one foot.
    warn, count = [], round(1.3 * RATE)
    for i in range(count + 1):
        t = i / count
        pose = beast.mixed(stand, down, min(1, (t / 0.42)) ** 2 * (3 - 2 * min(1, t / 0.42)), {**{n: 0 for n in beast.names}, **{k: 0.86 for k in neck}})
        stamp = max(0.0, math.sin((t - 0.38) / 0.62 * 2 * 2 * math.pi)) if t > 0.38 else 0.0
        pose = beast.nudged(pose, {"Frontleg_L": (38 * stamp, 0, 0), "Frontleg_L.001": (-62 * stamp, 0, 0), "Frontleg_L.002": (-24 * stamp, 0, 0)})
        warn.append(pose)
    beast.takes["Warn"], count_warn = warn, count
    tips = {leg + ".002": hoof(beast, meshes, stand, leg + ".002") for leg in ("Frontleg_L", "Frontleg_R", "Backleg_L", "Backleg_R")}
    run = [gallop(beast, stand, beast.at("Run", f), i / round(0.52 * RATE), tips) for i, f in enumerate(seconds(0, 14, 0.52))]
    beast.takes["Run"] = run
    beast.takes["Charge"] = [beast.mixed(p, down, 0.62, neck) for p in run]

    # It has run into something. Its head hangs, and its legs are not sure of the ground.
    low_, sway, count = {**neck, "Backbone": 0.0}, [], round(2.4 * RATE)
    for i in range(count + 1):
        t = 2 * math.pi * i / count
        pose = beast.mixed(stand, down, 0.58 + 0.10 * math.sin(t), low_)
        side = 5.5 * math.sin(t)
        sway.append(beast.nudged(pose, {"Backbone.002": (3 * math.sin(2 * t), 0, 9 * math.sin(t + 0.6)), "Head": (4 * math.sin(2 * t + 1), 7 * math.sin(t + 1.1), 0), "Backbone": (0, side * 0.5, 0),
                                        "Frontleg_L": (0, -7, 0), "Frontleg_R": (0, 7, 0), "Backleg_L": (0, -5, 0), "Backleg_R": (0, 5, 0)}))
    beast.takes["Dazed"] = sway
    falls = [beast.at(DIES, f) for f in eased(seconds(0, 16, 1.0))]
    for i in range(10):
        falls[i] = beast.mixed(sway[0], falls[i], (i / 10) ** 2 * (3 - 2 * i / 10))
    under_ = [min((p[n] @ Vector((0, beast.long[n], 0))).z for n in beast.names) for p in falls]
    print("[monsters] dying, its lowest joint is at", [round(z, 2) for z in under_[::5]])
    beast.takes["Die"] = falls + [falls[-1]] * 6

    ob = one_mesh(meshes, arm, STAG, "Stag", rounder=1)
    names = {"Head": "Stag_Head", "Body": "Stag_Body", "Antlers": "Stag_Antlers", "Eye": "Stag_Eyes"}
    for slot in ob.material_slots:
        new = names[slot.material.name.split(".")[0]]
        slot.material = material(new, os.path.join(MONSTERS, new + ".jpg"), 0.55, os.path.join(MONSTERS, new + "_Normal.jpg")) if new != "Stag_Eyes" else material(new, glow=(0.45, 0.8, 0.55))
    rig = beast.build("Rig")
    dress(ob, set(beast.names), lambda n: "Hip", rig)

    # Weed: a ragged mane, something under the belly, and what the antlers brought up out of the lake.
    lowered = beast.takes["Warn"][round(0.42 * count_warn)]
    weeds = Weeds(ob, beast.rest, [stand, lowered], 11)
    under = lambda p, n: n.z < 0.35  # noqa: E731
    for i in weeds.spots({"Backbone.002", "Backbone.001"}, 60, lambda p, n: n.z < 0.45 and p.y < -0.25, 0.055):
        weeds.hang(i, 0.18 + 0.26 * weeds.dice.random(), 0.17, 0.10, 3)
    for i in weeds.spots({"Backbone", "Hip", "Backbone.001"}, 20, under, 0.10):
        weeds.hang(i, 0.10 + 0.16 * weeds.dice.random(), 0.15, 0.08, 3)
    tips = [v.index for v in ob.data.vertices if weeds.owner[v.index] == "Head" and weeds.points[v.index].z > 1.72]
    weeds.dice.shuffle(tips)
    done = []
    for i in tips:
        p = weeds.points[i]
        if len(done) < 30 and all((p - weeds.points[j]).length > 0.12 for j in done):
            done.append(i)
            weeds.hang(i, 0.22 + 0.62 * weeds.dice.random() ** 1.6, 0.20, 0.02, 5)
    weeds.add_to(material("Weed", os.path.join(MONSTERS, "Weed.png"), 0.45))
    deliver(rig, ob, "Stag", weeds=weeds, second="Lowered")
    eye = max((v.co for v in ob.data.vertices), key=lambda p: p.z)
    print("[monsters] the stag is %.2f m tall" % eye.z)
    photographs(rig, ob, "Stag", [("Idle", 20, (0, -0.1, 1.3), 0.9, 6.5), ("Look", 80, (0, -0.4, 1.5), 0.25, 5), ("Warn", 20, (0, -0.4, 1.0), 1.1, 6, 1),
                                  ("Charge", 6, (0, -0.3, 1.1), 1.35, 6.5, 0.45), ("Idle", 0, (0, -1.1, 1.75), 0.35, 2.3), ("Dazed", 18, (0, -0.2, 1.0), 1.1, 6.5), ("Dazed", 54, (0, -0.2, 1.0), 0.4, 6.5)]
                                + [("Die", f, (0, -0.1, 0.8), 1.1, 7.5) for f in (6, 14, 22, 30)]
                + [("Run", f, (0, 0, 1.1), 1.5, 6.5) for f in range(0, 16, 2)])
    keep_blend("Stag")


# ---- the hill ----

GIANT = 0.375
PACE = 5.46  # metres in two of its steps


def paint_giant():
    size, pics = 2048, os.path.join(DOWNLOADS, "monsters", "giant", "pics")
    x = read(os.path.join(pics, "forest-monster-skin1.png"), size)[..., :3]
    light, colour = grey(x), x.max(2) - x.min(2)
    sheet = (np.abs(x - np.array((0.216, 0.216, 0.216))).max(2) < 0.03)
    # What the painter meant each spot to be.
    blur = average(x, 5)
    bl, bc = grey(blur), blur.max(2) - blur.min(2)
    stone = ease(0.27, 0.42, bl) * ease(0.27, 0.15, bc)
    for x0, y0, x1, y1 in ((0.72, 0.0, 1.0, 0.25), (0.49, 0.20, 0.77, 0.42), (0.72, 0.40, 1.0, 1.0), (0.0, 0.70, 0.7, 1.0)):  # hands, feet and legs are bright too, but not stone
        stone[int((1 - y1) * size):int((1 - y0) * size), int(x0 * size):int(x1 * size)] = 0
    stone = average(stone[..., None], 3)[..., 0]
    moss = ease(0.02, 0.09, blur[..., 1] - np.maximum(blur[..., 0], blur[..., 2] + 0.12)) * (1 - stone * 0.6)
    fur = ease(0.36, 0.22, bl) * (1 - stone) * (1 - moss)
    hollow = np.clip(light / np.maximum(average(light[..., None], 34)[..., 0], 0.02), 0.25, 1.5)  # the dark lines between its stones

    rock, leaves, mud = scan("rock_boulder_dry", size, 4), scan("dry_decay_leaves", size, 4), scan("brown_mud_03", size, 4)
    grass, floor = scan("forrest_ground_01", size, 4), scan("forest_leaves_03", size, 4)
    green = grey(grass)[..., None] ** 1.25 * np.array((0.40, 0.46, 0.17), np.float32)
    patches = clouds(size, 3)
    skin = between(mud * 0.80, leaves * 0.52, ease(0.52, 0.72, patches) * 0.75)
    skin = between(skin, floor * 0.6, fur * 0.7)
    out = between(skin, rock * np.array((0.36, 0.37, 0.35), np.float32), stone)
    # Moss begins in the gaps and climbs: what is low in the scanned rock is green first.
    climbs = clouds(size, 5) * 0.75 + clouds(size, 9, 24) * 0.25 + moss * 0.35 + (1 - np.clip(hollow, 0, 1)) * 0.25
    ragged = grey(rock) - average(grey(rock)[..., None], 20)[..., 0]
    grown = ease(0.47, 0.62, climbs - ragged * 1.1) * np.clip(stone + 0.55 * fur, 0, 1)
    out = between(out, green, grown)
    out = out * (0.30 + 0.70 * hollow[..., None] ** 1.2)
    face = 0.5 + 0.5 * ease(0.05, 0.16, light)  # its eyes and mouth stay as dark as they were
    out = spread(out * face[..., None], ~sheet, 24)
    write("Giant", out, 88)

    n = upright(read(os.path.join(pics, "forest-monster-norm.png"), size)[..., :3])
    flat = np.full_like(n, 0.5)
    fine = between(scan("brown_mud_03", size, 4, "normal"), scan("rock_boulder_dry", size, 4, "normal"), stone)
    fine = between(fine, scan("forrest_ground_01", size, 4, "normal"), grown)
    write("Giant_Normal", spread(carved(n, fine, between(flat, fine, np.full(light.shape, 0.4, np.float32))), ~sheet, 24), 88)


def strides(beast, poses, longer):
    """The same walk with longer steps: every thigh swings further about the middle of its swing, and the feet stay as flat as they were."""
    for side in ("_L", "_R"):
        swings = [(p["Leg" + side].translation - p["Thigh" + side].translation) for p in poses]
        angles = [math.degrees(math.atan2(s.y, -s.z)) for s in swings]
        middle = sum(angles[:-1]) / (len(angles) - 1)
        for i, a in enumerate(angles):
            flat = poses[i]["Foot" + side].copy()
            p = beast.nudged(poses[i], {"Thigh" + side: ((a - middle) * (longer - 1), 0, 0)})
            local = beast.local(p)
            base = p["Foot" + side]
            level = Matrix.LocRotScale(base.translation, turn(flat), None)
            local["Foot" + side] = local["Foot" + side] @ (base.inverted() @ level)
            poses[i] = beast.whole(local)
    return poses


FISTS = 3.6, 1.15          # how far in front of it they come down, and how far apart: MossGiant.Reaches
LANDS, STUCK = 0.97, 1.25  # seconds: MossGiant.Lands and MossGiant.Stuck


def slam(beast, stand):
    """Both fists over its head, down into the ground, and stuck there with its back bent open. Its feet never leave their place."""
    sides = {"_L": 1, "_R": -1}
    sides = {s: 1 if stand["Hand" + s].translation.x > 0 else -1 for s in sides}

    def feet(pose):
        for s in sides:
            pose = beast.reached(pose, ("Thigh" + s, "Leg" + s, "Foot" + s), stand["Foot" + s].translation, turn(stand["Foot" + s]), Vector((0.15 * sides[s], -1, 0)))
        return pose

    def hands(pose, where, bends, straight=True):
        for s in sides:
            limb, spot = ("Arm" + s, "Forearm" + s, "Hand" + s), Vector((where[0] * sides[s], where[1], where[2]))
            out_ = Vector((bends[0] * sides[s], bends[1], bends[2]))
            tried = beast.reached(pose, limb, spot, turn(pose[limb[2]]), out_, slack=0.5)
            along = (tried[limb[2]].translation - tried[limb[1]].translation).normalized()
            held = turn(tried[limb[2]])
            pose = beast.reached(pose, limb, spot, (held @ Vector((0, 1, 0))).rotation_difference(along) @ held, out_, slack=0.5)
        return pose

    def bent(k, lower=0.0):
        p = beast.nudged(stand, {"Hips": (26 * k, 0, 0), "Spine1": (15 * k, 0, 0), "Spine2": (15 * k, 0, 0), "Spine3": (14 * k, 0, 0), "Neck": (-14 * k, 0, 0), "Head": (-20 * k, 0, 0)})
        return feet(beast.standing(p, Vector((0, 0.35 * k, -1.25 * k - lower))))

    deep = beast.long["Hand_L"] * 0.45  # they go into the earth
    down = lambda k, lower=0.0: hands(bent(k, lower), (FISTS[1], -FISTS[0], deep), (1.0, 0.5, 0.35))  # noqa: E731
    up = feet(beast.nudged(beast.standing(stand, Vector((0, 0.15, -0.25))), {"Spine1": (-9, 0, 0), "Spine2": (-9, 0, 0), "Spine3": (-8, 0, 0), "Neck": (6, 0, 0)}))
    neck = up["Neck"].translation
    up = hands(up, (1.0, neck.y - 0.5, neck.z + 2.6), (1.0, 0.2, -0.1))
    struck = down(1.0)
    print("[monsters] a fist reaches %s, it wants %s" % (tuple(round(c, 2) for c in struck["Hand_L"].translation), (FISTS[1], -FISTS[0], round(deep, 2))))

    soft = lambda u: u * u * (3 - 2 * u)  # noqa: E731
    out = []
    for i in range(round(2.2 * RATE) + 1):
        t = i / RATE
        if t < 0.55:
            out.append(beast.mixed(stand, up, soft(t / 0.55)))
        elif t < LANDS:
            u = (t - 0.55) / (LANDS - 0.55)
            out.append(beast.mixed(up, struck, u ** 2.4))
        elif t < STUCK + 0.4:  # it sinks after its fists, and heaves
            u = (t - LANDS) / (STUCK - LANDS)
            out.append(down(1.0 + 0.10 * math.sin(min(u, 1.0) * math.pi * 0.5) - (0.22 * soft((t - STUCK) / 0.4) if t > STUCK else 0), 0.12 * math.exp(-3 * u) * math.sin(u * 5)))
        else:
            u = (t - STUCK - 0.4) / (2.2 - STUCK - 0.4)
            out.append(beast.mixed(down(0.88), stand, soft(u)))
    return out


def giant():
    paint_giant()
    arm, meshes = open_model(os.path.join(DOWNLOADS, "monsters", "giant", "forest-monster-final.blend"))
    crown = next(o for o in meshes if o.name == "Tree")
    meshes = [o for o in meshes if o is not crown]
    beast = Beast(arm, meshes, GIANT, lambda n: not n.startswith("IK") and not n.startswith("Tree"), {"Foot_L": "Leg_L", "Foot_R": "Leg_R"})

    def low(pose):
        return min((pose[n] @ Vector((0, beast.long[n], 0))).z for n in beast.names)

    lying = beast.at("Dying", 35)
    # It breathes, very slowly.
    sleep, count = [], round(7.0 * RATE)
    for i in range(count + 1):
        b = 0.5 - 0.5 * math.cos(2 * math.pi * i / count)
        sleep.append(beast.nudged(lying, {"Spine1": (-1.1 * b, 0, 0), "Spine2": (-1.3 * b, 0, 0), "Spine3": (0.9 * b, 0, 0), "Neck": (1.5 * b, 0, 0), "Shoulder_L": (-1.0 * b, 0, 0), "Shoulder_R": (-1.0 * b, 0, 0)}))
    beast.takes["Sleep"] = sleep
    stand = beast.at("Idle", 0)
    rise = [beast.at("Dying", f) for f in eased(seconds(35, 0, 5.0))]
    tail = 24
    for i in range(tail):
        k = (i + 1) / tail
        rise[-tail + i] = beast.mixed(rise[-tail + i], stand, k * k * (3 - 2 * k))
    beast.takes["Rise"] = rise
    beast.takes["LieDown"] = rise[::-1]
    beast.takes["Idle"] = [beast.at("Idle", f) for f in seconds(0, 191, 11.0)]
    walk = strides(beast, [beast.at("Walk", f) for f in seconds(0, 40, 2.1)], 1.5)
    for side in ("_L", "_R"):
        walk, lands = in_step(beast, walk, ("Thigh" + side, "Leg" + side, "Foot" + side), PACE, 0.16)
        print("[monsters] Foot%s lands at %.3f of the round" % (side, lands))
        walk, _ = in_step(beast, walk, ("Arm" + side, "Forearm" + side, "Hand" + side), PACE, 0.22)
    beast.takes["Walk"] = walk
    beast.takes["Smash"] = slam(beast, stand)

    walk = beast.takes["Walk"]
    for foot in ("Foot_L", "Foot_R"):
        ys, zs = [p[foot].translation.y for p in walk], [p[foot].translation.z for p in walk]
        planted = [(ys[i + 1] - ys[i]) * RATE for i in range(len(ys) - 1) if zs[i] < min(zs) + 0.12 and zs[i + 1] < min(zs) + 0.12]
        lands = [i / RATE for i in range(1, len(zs)) if zs[i] < min(zs) + 0.12 <= zs[i - 1]]
        print("[monsters] %s on the ground slides at %.2f m/s, lands at %s s of %.2f" % (foot, sum(planted) / max(len(planted), 1), [round(l, 2) for l in lands], (len(walk) - 1) / RATE))
    strikes = next(i for i, p in enumerate(beast.takes["Smash"]) if i > 10 and max(p[h].translation.z for h in ("Hand_L", "Hand_R")) < 1.0)
    print("[monsters] the blow lands at %.2f s" % (strikes / RATE))

    ob = one_mesh(meshes, arm, GIANT, "Giant", rounder=1)
    ob.data.materials.clear()
    ob.data.materials.append(material("Giant", os.path.join(MONSTERS, "Giant.jpg"), 0.8, os.path.join(MONSTERS, "Giant_Normal.jpg")))
    rig = beast.build("Rig")

    def heir(n):
        b = arm.data.bones.get(n)
        while b is not None and b.name not in beast.names:
            b = b.parent
        return b.name if b else "Hips"
    dress(ob, set(beast.names), heir, rig)

    weeds = Weeds(ob, beast.rest, [walk[0], lying], 23)
    down = lambda p, n: n.z < 0.1  # noqa: E731
    for bones, many, long, apart in (({"Arm_L", "Forearm_L"}, 13, 1.5, 0.35), ({"Arm_R", "Forearm_R"}, 13, 1.5, 0.35), ({"Head", "Mouth", "Neck"}, 12, 1.3, 0.28),
                                     ({"Spine1", "Spine2", "Hips", "Spine3"}, 22, 1.7, 0.45), ({"Shoulder_L", "Shoulder_R"}, 10, 1.6, 0.4), ({"Thigh_L", "Thigh_R"}, 8, 1.0, 0.4)):
        for i in weeds.spots(bones, many, down, apart):
            weeds.hang(i, long * (0.45 + 0.75 * weeds.dice.random()), 0.75, 0.12, 5)
    weeds.add_to(material("Weed", os.path.join(MONSTERS, "Weed.png"), 0.6))
    deliver(rig, ob, "Giant", weeds=weeds, second="Lying")

    # Where the back is while it sleeps, for the firs that grow there.
    names = {g.index: g.name for g in ob.vertex_groups}
    moved = {n: lying[n] @ beast.rest[n].inverted() for n in beast.names}
    top, all_ = [], []
    for v in ob.data.vertices:
        g = max(v.groups, key=lambda g: g.weight)
        p = moved[names[g.group]] @ v.co
        all_.append(p)
        if names[g.group] in ("Spine1", "Spine2", "Spine3") and (moved[names[g.group]].to_3x3() @ v.normal).z > 0.75:
            top.append((names[g.group], p))
    print("[monsters] asleep: x %.1f..%.1f y %.1f..%.1f z %.2f..%.2f" % tuple(f([p[i] for p in all_]) for i in range(3) for f in (min, max)))
    tall = [max(p[n].translation.z for n in beast.names) for p in (stand, walk[0])]
    print("[monsters] standing %.1f m to the highest joint, walking %.1f m" % tuple(tall))
    top.sort(key=lambda t: -t[1].z)
    for bone, p in top[:4]:
        print("[monsters]   back at %s %s" % (bone, tuple(round(c, 2) for c in p)))
    middle = Vector((0, -1.5, 1.5))
    photographs(rig, ob, "Giant", [("Sleep", 0, middle, 0.9, 26, 1), ("Sleep", 60, middle, 2.6, 26, 1), ("Rise", 60, (0, 0, 4), 0.9, 26, 0.5), ("Walk", 0, (0, -1, 4.6), 0.7, 24),
                                   ("Smash", 30, (0, -1, 4.6), 0.8, 26), ("Walk", 20, (0, -3.6, 5.6), 0.3, 11), ("Idle", 60, (0, 0, 4.6), 3.6, 24), ("Walk", 39, (0, -1, 4.6), 1.55, 24)]
                + [("Smash", f, (0, -1, 3.8), 1.25, 26) for f in (9, 16, 22, 26, 29, 37, 48, 56)] + [("Smash", 37, (0, -1, 3.8), a, 26) for a in (0.2, 3.6)])
    keep_blend("Giant")


# ---- the Drowned ----

# whose coat, the number of its picture, how tall, and where its weed is thickest
DROWNED = {"Drowned1": ("Business_Male_02", 1.03, 5), "Drowned2": ("Female_Adult_15", 1.0, 6), "Drowned3": ("Male_Adult_03", 1.06, 9), "Drowned4": ("Business_Female_03", 1.02, 12)}
DROWNED_MOVES = {"Walk": "walk_bruised", "Hurry": "run_injured"}


def coat(who):
    things = bring_in(os.path.join(DOWNLOADS, "rocketbox", who + ".fbx"))
    arm, ob = next(o for o in things if o.type == "ARMATURE"), next(o for o in things if o.type == "MESH")
    if ob.data.shape_keys:
        ob.shape_key_clear()
    for o in (arm, ob):
        o.animation_data_clear()
    for old in list(bpy.data.actions):
        bpy.data.actions.remove(old)
    only([arm, ob], arm)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    arm.name = arm.data.name = "Rig"
    return arm, ob


def drowned(name):
    who, taller, seed = DROWNED[name]
    new_file()
    arm, ob = coat(who)
    ob.name = ob.data.name = name
    size = 1024
    # The coat, after thirty years at the bottom.
    x = read(os.path.join(DOWNLOADS, "rocketbox", who + "_body.tga"), size)[..., :3]
    mud, silt = scan("brown_mud_03", size, 2), scan("plastered_wall_05", size, 2)
    light = grey(x)
    pale = (x[..., 0] > 0.30) & (x[..., 0] > 1.15 * x[..., 1]) & (x[..., 0] - x[..., 2] > 0.10)  # hands and legs go the colour of clay
    cloth = (light * 0.55 + 0.045)[..., None] * np.array((0.80, 0.86, 0.72), np.float32) * 0.72 + x * 0.10
    clay = (0.30 + 0.35 * light)[..., None] * np.array((0.52, 0.55, 0.46), np.float32)
    share = 0.25 + 0.62 * ease(0.30, 0.75, clouds(size, seed))
    out = between(np.where(pale[..., None], clay, cloth), mud * 0.70, share)
    out = between(out, silt * np.array((0.42, 0.45, 0.34), np.float32), ease(0.62, 0.86, clouds(size, seed + 40)) * 0.55)
    write(name + "_Body", out)
    write(name + "_Body_Normal", scan("brown_mud_03", size, 2, "normal"))
    if name == "Drowned1":  # one head for all of them, because nobody has a face any more
        smear = clouds(size, 77)
        head = between(mud * 0.92, silt * np.array((0.50, 0.53, 0.42), np.float32), ease(0.35, 0.8, smear) * 0.7)
        write("Drowned_Head", head)
        write("Drowned_Head_Normal", scan("brown_mud_03", size, 2, "normal"))

    # Hair and glasses are gone, and the face has closed like a footprint in mud.
    mats = [m.name for m in ob.data.materials]
    print("[monsters] %s wears %s" % (name, mats))
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    thin = [f for f in bm.faces if not (mats[f.material_index].endswith("_body") or mats[f.material_index].endswith("_head"))]
    bmesh.ops.delete(bm, geom=thin, context="FACES")
    skull = arm.data.bones["Bip01 Head"].head_local
    face = [v for v in bm.verts if v.co.z > skull.z - 0.01]
    bmesh.ops.remove_doubles(bm, verts=[v for v in face if v.is_valid], dist=0.0004)
    face = [v for v in bm.verts if v.co.z > skull.z - 0.01]
    middle = Vector((skull.x, sum(v.co.y for v in face) / len(face), skull.z + 0.085))
    for _ in range(26):
        spots = {}
        for v in face:
            near = [e.other_vert(v).co for e in v.link_edges]
            if near:
                spots[v] = v.co.lerp(sum(near, Vector()) / len(near), 0.55)
        for v, p in spots.items():
            v.co = p
    for v in face:  # smoothing shrinks it, and mud is thick: back out to the shape of a head
        way = v.co - middle
        if way.length < 1e-5:
            continue
        d = way.normalized()
        egg = 1 / math.sqrt((d.x / 0.080) ** 2 + (d.y / 0.102) ** 2 + (d.z / 0.128) ** 2)
        up = min(1, max(0, (v.co.z - skull.z) / 0.05))
        v.co = v.co.lerp(middle + d * egg, 0.80 * up)
    bm.to_mesh(ob.data)
    bm.free()
    for p in ob.data.polygons:
        p.use_smooth = True
    for slot in ob.material_slots:
        head_ = slot.material.name.split(".")[0].endswith("_head")
        if slot.material.name.split(".")[0].endswith("_body") or head_:
            new = "Drowned_Head" if head_ else name + "_Body"
            slot.material = material(new, os.path.join(MONSTERS, new + ".jpg"), 0.4, os.path.join(MONSTERS, new + "_Normal.jpg"))
    only([ob], ob)
    bpy.ops.object.material_slot_remove_unused()
    only([arm, ob], arm)
    arm.scale = (taller,) * 3
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    arm.animation_data_create()
    for clip, source in DROWNED_MOVES.items():
        borrow(arm, clip, os.path.join(DOWNLOADS, "rocketbox", "m_%s.max.fbx" % source))
    bpy.context.scene.frame_set(12)
    arm.animation_data.action = bpy.data.actions["Walk"]
    bpy.context.scene.frame_set(12)
    pose = {b.name: Matrix.LocRotScale(b.matrix.translation, turn(b.matrix), None) for b in arm.pose.bones}
    rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    weeds = Weeds(ob, rest, [pose], seed)
    B_ = "Bip01 "
    head = pose[B_ + "Head"].translation
    for i in weeds.spots({B_ + "Head"}, 30, lambda p, n: p.z > head.z + 0.09 and n.z > -0.3 and n.y > -0.42, 0.024):
        weeds.hang(i, 0.22 + 0.34 * weeds.dice.random(), 0.13, 0.22, 4)
    for i in weeds.spots({B_ + "L Clavicle", B_ + "R Clavicle", B_ + "L UpperArm", B_ + "R UpperArm", B_ + "Neck", B_ + "Spine2"}, 16, lambda p, n: n.z > 0.05, 0.07):
        weeds.hang(i, 0.25 + 0.45 * weeds.dice.random(), 0.16, 0.18, 4)
    for i in weeds.spots({B_ + "L Forearm", B_ + "R Forearm", B_ + "L Hand", B_ + "R Hand"}, 12, lambda p, n: n.z < 0.2, 0.06):
        weeds.hang(i, 0.16 + 0.30 * weeds.dice.random(), 0.12, 0.06, 4)
    for i in weeds.spots({B_ + "Pelvis", B_ + "Spine", B_ + "L Thigh", B_ + "R Thigh"}, 9, lambda p, n: abs(n.z) < 0.6, 0.10):
        weeds.hang(i, 0.18 + 0.28 * weeds.dice.random(), 0.14, 0.10, 4)
    weeds.add_to(material("Weed", os.path.join(MONSTERS, "Weed.png"), 0.45))
    keep = {n: bpy.data.actions[n] for n in DROWNED_MOVES}
    deliver(arm, ob, name, takes=False)
    arm.animation_data.action = keep["Walk"]
    at = Vector((0, pose[B_ + "Pelvis"].translation.y, 0.95))
    photographs(arm, ob, name, [("Walk", 12, at, 0.5, 5.2), ("Walk", 12, at, 2.7, 5.2), ("Walk", 12, at + Vector((0, 0, 0.75)), 0.3, 1.5)], (380, 640))
    if name == "Drowned1":
        keep_blend("Drowned")


def drowned_moves():
    """How they walk: two recordings of somebody who is hurt, with the head hanging."""
    new_file()
    arm, ob = coat(DROWNED["Drowned1"][0])
    bpy.data.objects.remove(ob)
    for clip, source in DROWNED_MOVES.items():
        borrow(arm, clip, os.path.join(DOWNLOADS, "rocketbox", "m_%s.max.fbx" % source))
        action = bpy.data.actions[clip]
        arm.animation_data.action = action
        for f in range(int(action.frame_range[0]), int(action.frame_range[1]) + 1):
            bpy.context.scene.frame_set(f)
            for bone, angle, tilt in (("Bip01 Neck", 13, 5), ("Bip01 Head", 17, 9)):
                p = arm.pose.bones[bone]
                q = turn(p.matrix)
                about = Quaternion((1, 0, 0), math.radians(angle)) @ Quaternion((0, 1, 0), math.radians(tilt))
                p.rotation_quaternion = p.rotation_quaternion @ (q.inverted() @ about @ q)
                p.keyframe_insert("rotation_quaternion", frame=f)
                bpy.context.view_layer.update()
    deliver(arm, None, "DrownedMoves")


if __name__ == "__main__":
    os.makedirs(MONSTERS, exist_ok=True)
    os.makedirs(PREVIEWS, exist_ok=True)
    parts = {"Weed": paint_weed, "Stag": stag, "Giant": giant, "DrownedMoves": drowned_moves}
    parts.update({n: (lambda n=n: drowned(n)) for n in DROWNED})
    order = ["Weed", "Stag", "Giant", *DROWNED, "DrownedMoves"]
    for part in ([os.environ["PART"]] if os.environ.get("PART") else order):
        parts[part]()
