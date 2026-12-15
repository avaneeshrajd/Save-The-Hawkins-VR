"""Generates the original modular kit for the Upside Down and Vecna's Mindscape (Milestones 8 and 9).
Some modules (Gate, ClockFace, VeinPatch, Pedestal) are also used in the Creel House rooms (Milestone 10).

Usage:
  Blender --background --factory-startup --python Tools/Blender/vecna_realms.py -- <project root> [preview dir]

Writes Assets/VecnaCurse/Environments/Realms/RealmsKit.fbx. Every object is one module. Geometry is
written in Unity axes (x right, y up, z forward) and converted on output, like creel_interior.py.
Module conventions (Unity space, metres):
  GiantTree_A, GiantTree_B: trunk base centred at the origin, growing up +Y.
  RootArch: a root that leaves the ground at z 0, arches over (apex about y 5) and lands at z 10.
  VineCarpet: creeping vines lying on the ground inside a 4 x 4 m square centred on the origin.
  Platform_Arena (radius 14), Platform_Small (radius 5): floating rock, walkable top at y 0, centre at the origin.
  Bridge_Root: walkable root-and-slab bridge, 2.2 m wide, deck top y 0, from z 0 to z 10.
  Bridge_Planks: broken plank bridge, 2.4 m wide, deck top y 0, from z 0 to z 16.
  Gate: rift portal 2.4 m wide and 3.2 m tall, base centre at the origin, opening faces +Z.
  ClockFace: clock 1.6 m across, centre of its back face at the origin, face toward +Z.
  VeinPatch: glowing veins spread over a 2 x 2 m wall area, x -1..1, y 0..2, standing out toward +Z.
  CrackGlow: glowing ground cracks inside a 6 x 6 m square, a few millimetres above y 0.
  Pedestal: stone column 1.05 m tall, base centre at the origin.
  Rock_A, Rock_B: debris rocks about 1 m across, centred on the origin.
  Plank: a broken board, centred on the origin.
  AxisMarker: a tiny box at Unity (1, 2, 3), used by the builder to check the axis conversion.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Euler, Vector

args = sys.argv[sys.argv.index('--') + 1:]
root = args[0]
preview = args[1] if len(args) > 1 else None
OUT_DIR = os.path.join(root, 'Assets/VecnaCurse/Environments/Realms')
OUT = os.path.join(OUT_DIR, 'RealmsKit.fbx')

# Material name -> preview colour. Names must match the remap table in VecnaCurseRealmKit.cs.
COLOURS = {
    'VC_Realm_Rock': (0.12, 0.1, 0.1), 'VC_Realm_RockTop': (0.2, 0.15, 0.14),
    'VC_Realm_Bark': (0.06, 0.04, 0.04), 'VC_Creel_VineFlesh': (0.16, 0.035, 0.04),
    'VC_Realm_Crack': (1.0, 0.15, 0.08), 'VC_Realm_GateCore': (1.0, 0.35, 0.2),
    'VC_Realm_Planks': (0.14, 0.1, 0.08), 'VC_Realm_ClockFace': (0.55, 0.5, 0.4),
    'VC_Realm_Brass': (0.4, 0.3, 0.13), 'VC_Realm_Dark': (0.03, 0.02, 0.02),
}
UV_SCALE = {'VC_Realm_RockTop': 3.0, 'VC_Realm_Rock': 2.0, 'VC_Realm_Planks': 1.0}


def B(x, y, z):
    """Unity (x, y up, z) to Blender (x, y, z up)."""
    return Vector((x, z, y))


class Part:
    """One module: a bmesh plus the materials it uses, added on first use."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.mats = []

    def slot(self, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        return self.mats.index(mat)

    def box_c(self, mat, centre, size, yaw=0.0, pitch=0.0, roll=0.0):
        """Box from centre and size in Unity space, turned by yaw (about Y), pitch (about X) and roll (about Z)."""
        verts = bmesh.ops.create_cube(self.bm, size=1.0)['verts']
        bmesh.ops.scale(self.bm, vec=Vector((size[0], size[2], size[1])), verts=verts)
        rot = Euler((math.radians(-pitch), math.radians(-roll), math.radians(-yaw)), 'YXZ').to_matrix()
        bmesh.ops.rotate(self.bm, cent=Vector((0, 0, 0)), matrix=rot, verts=verts)
        bmesh.ops.translate(self.bm, vec=B(*centre), verts=verts)
        self._tag(verts, mat)

    def cylinder(self, mat, base, height, radius, sides=8, radius_top=None):
        """Upright cylinder in Unity space, base centre at base."""
        r_top = radius if radius_top is None else radius_top
        ring0, ring1 = [], []
        for k in range(sides):
            a = 2 * math.pi * k / sides
            ring0.append(self.bm.verts.new(B(base[0] + math.cos(a) * radius, base[1], base[2] + math.sin(a) * radius)))
            ring1.append(self.bm.verts.new(B(base[0] + math.cos(a) * r_top, base[1] + height, base[2] + math.sin(a) * r_top)))
        faces = [self.bm.faces.new((ring0[k], ring0[(k + 1) % sides], ring1[(k + 1) % sides], ring1[k])) for k in range(sides)]
        faces.append(self.bm.faces.new(list(reversed(ring0))))
        faces.append(self.bm.faces.new(ring1))
        self._faces(faces, mat)

    def tube(self, mat, points, r0, r1, sides=5, caps=True):
        """Tapered tube through Unity-space points."""
        pts = [B(*p) for p in points]
        rings = []
        for i, p in enumerate(pts):
            ahead = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]
            rotation = ahead.normalized().to_track_quat('Z', 'Y')
            r = r0 + (r1 - r0) * i / max(1, len(pts) - 1)
            rings.append([self.bm.verts.new(p + rotation @ Vector((math.cos(2 * math.pi * k / sides) * r,
                                                                    math.sin(2 * math.pi * k / sides) * r, 0)))
                          for k in range(sides)])
        faces = []
        for a, b in zip(rings, rings[1:]):
            for k in range(sides):
                faces.append(self.bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k])))
        if caps:
            faces.append(self.bm.faces.new(list(reversed(rings[0]))))
            faces.append(self.bm.faces.new(rings[-1]))
        self._faces(faces, mat)

    def disc_z(self, mat, centre, radius, z0, z1, sides=24):
        """Flat disc facing +Z (a short cylinder along Z) in Unity space."""
        cx, cy = centre
        back, front = [], []
        for k in range(sides):
            a = 2 * math.pi * k / sides
            x, y = cx + math.cos(a) * radius, cy + math.sin(a) * radius
            back.append(self.bm.verts.new(B(x, y, z0)))
            front.append(self.bm.verts.new(B(x, y, z1)))
        faces = [self.bm.faces.new((back[k], back[(k + 1) % sides], front[(k + 1) % sides], front[k])) for k in range(sides)]
        faces.append(self.bm.faces.new(list(reversed(back))))
        faces.append(self.bm.faces.new(front))
        self._faces(faces, mat)

    def rock(self, mat, centre, size, seed, subdiv=1, top_flat=None, top_mat=None):
        """Lumpy rock: a noisy icosphere scaled to size. top_flat clamps everything above it (Unity y)."""
        rng = random.Random(seed)
        res = bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=0.5)
        verts = res['verts']
        for v in verts:
            v.co *= 1.0 + rng.uniform(-0.22, 0.22)
        bmesh.ops.scale(self.bm, vec=Vector((size[0], size[2], size[1])), verts=verts)
        bmesh.ops.translate(self.bm, vec=B(*centre), verts=verts)
        if top_flat is not None:
            for v in verts:
                if v.co.z > top_flat:
                    v.co.z = top_flat
        faces = list({f for v in verts for f in v.link_faces})
        self._faces(faces, mat)
        if top_mat is not None and top_flat is not None:
            for f in faces:
                if all(abs(v.co.z - top_flat) < 1e-4 for v in f.verts):
                    f.material_index = self.slot(top_mat)

    def fan_z(self, mat, pts2d, z):
        """Flat polygon in a Z plane, facing +Z, from a loop of (x, y) points."""
        centre = self.bm.verts.new(B(sum(p[0] for p in pts2d) / len(pts2d), sum(p[1] for p in pts2d) / len(pts2d), z))
        ring = [self.bm.verts.new(B(x, y, z)) for x, y in pts2d]
        faces = []
        for k in range(len(ring)):
            faces.append(self.bm.faces.new((centre, ring[k], ring[(k + 1) % len(ring)])))
        self._faces(faces, mat, recalc=False)
        # Unity +Z is Blender +Y: make the normals point that way.
        for f in faces:
            f.normal_update()
            if f.normal.y < 0:
                f.normal_flip()

    def _faces(self, faces, mat, recalc=True):
        for f in faces:
            f.material_index = self.slot(mat)
        if recalc:
            bmesh.ops.recalc_face_normals(self.bm, faces=faces)

    def _tag(self, verts, mat):
        index = self.slot(mat)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = index

    def finish(self):
        me = bpy.data.meshes.new(self.name)
        obj = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(obj)
        for m in self.mats:
            mat = bpy.data.materials.get(m) or bpy.data.materials.new(m)
            mat.diffuse_color = (*COLOURS[m], 1)
            me.materials.append(mat)
        uv = self.bm.loops.layers.uv.new('UVMap')
        for f in self.bm.faces:
            f.normal_update()
            scale = UV_SCALE.get(self.mats[f.material_index], 1.0)
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for loop in f.loops:
                c = loop.vert.co
                if ax == 2:
                    u, v = c.x, c.y
                elif ax == 0:
                    u, v = c.y, c.z
                else:
                    u, v = c.x, c.z
                loop[uv].uv = (u / scale, v / scale)
        self.bm.to_mesh(me)
        self.bm.free()
        return obj


# ---------- Trees and roots ----------

def branch(p, rng, start, direction, length, radius, depth, mat):
    """Recursive gnarled branch as a tapered tube."""
    pts = [start]
    d = direction.normalized()
    pos = Vector(start)
    steps = 4
    for _ in range(steps):
        d = (d + Vector((rng.uniform(-0.35, 0.35), rng.uniform(-0.15, 0.2), rng.uniform(-0.35, 0.35)))).normalized()
        pos = pos + d * (length / steps)
        pts.append(tuple(pos))
    end_r = radius * 0.35
    p.tube(mat, pts, radius, end_r, 6 if depth > 1 else (4 if depth == 1 else 3), caps=depth > 0)
    if depth <= 0:
        return
    for _ in range(rng.randint(1, 2) if depth == 1 else rng.randint(2, 3)):
        k = rng.randint(2, steps)
        side = Vector((rng.uniform(-1, 1), rng.uniform(0.1, 0.8), rng.uniform(-1, 1)))
        branch(p, rng, pts[k], d + side, length * rng.uniform(0.45, 0.65), radius * 0.45, depth - 1, mat)


def build_trees():
    for name, seed, height in (('GiantTree_A', 11, 18.0), ('GiantTree_B', 23, 22.0)):
        rng = random.Random(seed)
        p = Part(name)
        trunk = [(0, 0, 0)]
        x = z = 0.0
        for k in range(1, 7):
            x += rng.uniform(-0.5, 0.5)
            z += rng.uniform(-0.5, 0.5)
            trunk.append((x, height * 0.55 * k / 6, z))
        p.tube('VC_Realm_Bark', trunk, 1.3, 0.55, 8)
        top = Vector(trunk[-1])
        for i in range(5):
            a = 2 * math.pi * i / 5 + rng.uniform(-0.3, 0.3)
            branch(p, rng, tuple(top - Vector((0, rng.uniform(0, 3), 0))),
                   Vector((math.cos(a), rng.uniform(0.6, 1.2), math.sin(a))), height * 0.45, 0.45, 2, 'VC_Realm_Bark')
        # Buttress roots spreading over the ground.
        for i in range(6):
            a = 2 * math.pi * i / 6 + rng.uniform(-0.2, 0.2)
            reach = rng.uniform(3.5, 5.5)
            p.tube('VC_Realm_Bark', [(0, 1.6, 0), (math.cos(a) * reach * 0.4, 0.5, math.sin(a) * reach * 0.4),
                                     (math.cos(a) * reach, -0.2, math.sin(a) * reach)], 0.55, 0.12, 5)
        # A few vines wound round the trunk.
        for i in range(3):
            pts = []
            for k in range(10):
                a = k * 0.9 + i * 2.1
                pts.append((math.cos(a) * 1.25, k * 0.9, math.sin(a) * 1.25))
            p.tube('VC_Creel_VineFlesh', pts, 0.12, 0.05, 5)
        p.finish()


def build_roots():
    p = Part('RootArch')
    rng = random.Random(5)
    for strand, (ox, r) in enumerate(((0.0, 0.75), (0.5, 0.4), (-0.45, 0.35))):
        pts = []
        for k in range(11):
            t = k / 10
            pts.append((ox + math.sin(t * 6 + strand) * 0.3, math.sin(t * math.pi) * 5.2 - 0.4, t * 10 + rng.uniform(-0.1, 0.1)))
        p.tube('VC_Creel_VineFlesh' if strand else 'VC_Realm_Bark', pts, r, r * 0.6, 7 if strand == 0 else 5)
    p.finish()

    p = Part('VineCarpet')
    rng = random.Random(9)
    for i in range(9):
        a = rng.uniform(0, 2 * math.pi)
        x, z = rng.uniform(-1.6, 1.6), rng.uniform(-1.6, 1.6)
        pts = []
        for k in range(6):
            pts.append((x, 0.04 + abs(math.sin(k * 1.7 + i)) * 0.1, z))
            a += rng.uniform(-0.7, 0.7)
            x = max(-2, min(2, x + math.cos(a) * 0.7))
            z = max(-2, min(2, z + math.sin(a) * 0.7))
        p.tube('VC_Creel_VineFlesh', pts, rng.uniform(0.06, 0.11), 0.02, 5)
    p.finish()


# ---------- Floating rock platforms ----------

def platform(name, radius, depth, seed):
    """Flat walkable top (y 0) on a jagged rock underside. Top polygon is a 24-gon of the given radius."""
    rng = random.Random(seed)
    p = Part(name)
    sides = 24
    top = []
    for k in range(sides):
        a = 2 * math.pi * k / sides
        top.append(p.bm.verts.new(B(math.cos(a) * radius, 0, math.sin(a) * radius)))
    mid, low = [], []
    for k in range(sides):
        a = 2 * math.pi * k / sides
        r1 = radius * rng.uniform(0.92, 1.06)
        mid.append(p.bm.verts.new(B(math.cos(a) * r1, -depth * rng.uniform(0.18, 0.3), math.sin(a) * r1)))
        r2 = radius * rng.uniform(0.45, 0.6)
        low.append(p.bm.verts.new(B(math.cos(a) * r2, -depth * rng.uniform(0.55, 0.75), math.sin(a) * r2)))
    tip = p.bm.verts.new(B(rng.uniform(-0.1, 0.1) * radius, -depth, rng.uniform(-0.1, 0.1) * radius))
    faces = [p.bm.faces.new(list(reversed(top)))]
    p._faces(faces, 'VC_Realm_RockTop', recalc=False)
    side = []
    for k in range(sides):
        n = (k + 1) % sides
        side.append(p.bm.faces.new((top[k], top[n], mid[n], mid[k])))
        side.append(p.bm.faces.new((mid[k], mid[n], low[n], low[k])))
        side.append(p.bm.faces.new((low[k], low[n], tip)))
    p._faces(side, 'VC_Realm_Rock', recalc=False)
    bmesh.ops.recalc_face_normals(p.bm, faces=list(p.bm.faces))
    # Rim boulders, sunk into the edge so the walkable top stays clear.
    for k in range(int(radius * 1.2)):
        a = rng.uniform(0, 2 * math.pi)
        s = rng.uniform(0.6, 1.4)
        p.rock('VC_Realm_Rock', (math.cos(a) * radius * 1.02, -0.35, math.sin(a) * radius * 1.02), (s, s * 0.8, s), seed + k)
    # Hanging roots under the rock.
    for k in range(5):
        a = rng.uniform(0, 2 * math.pi)
        r = radius * rng.uniform(0.3, 0.7)
        x, z = math.cos(a) * r, math.sin(a) * r
        p.tube('VC_Creel_VineFlesh', [(x, -depth * 0.4, z), (x * 0.9 + rng.uniform(-1, 1), -depth * 0.9, z * 0.9),
                                      (x * 0.8 + rng.uniform(-1, 1), -depth * 1.4, z * 0.8)], 0.2, 0.04, 5)
    p.finish()


def build_platforms():
    platform('Platform_Arena', 14.0, 12.0, 101)
    platform('Platform_Small', 5.0, 6.0, 202)


# ---------- Bridges ----------

def build_bridges():
    p = Part('Bridge_Root')
    rng = random.Random(31)
    z = 0.0
    while z < 10.0:
        length = rng.uniform(0.9, 1.4)
        length = min(length, 10.0 - z)
        p.box_c('VC_Realm_RockTop', (rng.uniform(-0.05, 0.05), -0.15, z + length / 2), (2.1, 0.3, length - 0.04),
                yaw=rng.uniform(-3, 3), roll=rng.uniform(-2, 2))
        z += length
    for side, r in ((-1.0, 0.32), (1.0, 0.3), (0.0, 0.45)):
        pts = []
        for k in range(9):
            t = k / 8
            sag = math.sin(t * math.pi) * 0.35
            pts.append((side * 0.85 + math.sin(t * 7 + side) * 0.15, -0.35 - sag - (0.2 if side == 0 else 0), t * 10))
        p.tube('VC_Creel_VineFlesh' if side == 0 else 'VC_Realm_Bark', pts, r, r, 6)
    p.finish()

    p = Part('Bridge_Planks')
    rng = random.Random(47)
    z = 0.15
    i = 0
    while z < 15.9:
        i += 1
        broken = i in (9, 17, 26)
        if not broken:
            p.box_c('VC_Realm_Planks', (rng.uniform(-0.06, 0.06), -0.04, z), (2.4 * rng.uniform(0.85, 1.0), 0.06, 0.24),
                    yaw=rng.uniform(-4, 4), roll=rng.uniform(-3, 3))
        z += 0.3
    for x in (-0.8, 0.8):
        p.box_c('VC_Realm_Planks', (x, -0.16, 8.0), (0.16, 0.16, 16.0))                     # stringers
    for k, zp in enumerate((0.1, 4.0, 8.0, 12.0, 15.9)):
        for x in (-1.15, 1.15):
            h = 1.1 if (k + (x > 0)) % 3 else 0.55                                         # some posts snapped
            p.box_c('VC_Realm_Planks', (x, h / 2 - 0.1, zp), (0.12, h, 0.12), roll=rng.uniform(-6, 6))
    for x, z0, z1 in ((-1.15, 0.1, 8.0), (1.15, 4.0, 12.0), (-1.15, 12.0, 15.9)):
        p.box_c('VC_Realm_Planks', (x, 0.95, (z0 + z1) / 2), (0.07, 0.07, z1 - z0), pitch=rng.uniform(-3, 3))
    # Vines grabbing the bridge.
    for k in range(4):
        x = rng.choice((-1.2, 1.2))
        zc = rng.uniform(2, 14)
        p.tube('VC_Creel_VineFlesh', [(x * 1.4, -3.0, zc - 0.5), (x, -0.3, zc), (x * 0.4, 0.02, zc + 0.6)], 0.14, 0.04, 5)
    p.finish()


# ---------- Gate, clock, veins, cracks, pedestal ----------

def build_gate():
    p = Part('Gate')
    rng = random.Random(66)
    w, h = 1.2, 1.6   # half width, half height of the opening
    pts = []
    sides = 28
    for k in range(sides):
        a = 2 * math.pi * k / sides
        jag = rng.uniform(0.9, 1.08)
        pts.append((math.cos(a) * w * jag, h + math.sin(a) * h * jag))
    p.fan_z('VC_Realm_GateCore', pts, 0.0)
    # One-sided core: the Unity material draws both sides (cull off).
    rim = [(x * 1.04, h + (y - h) * 1.03, 0.0) for x, y in pts]
    rim.append(rim[0])
    rim.append(rim[1])
    p.tube('VC_Creel_VineFlesh', rim, 0.16, 0.16, 6, caps=False)
    # Torn tendrils reaching out from the rim.
    for k in range(12):
        a = 2 * math.pi * k / 12 + rng.uniform(-0.2, 0.2)
        x0, y0 = math.cos(a) * w * 1.04, h + math.sin(a) * h * 1.03
        out = rng.uniform(0.5, 1.2)
        x1, y1 = x0 + math.cos(a) * out, max(0.0, y0 + math.sin(a) * out)
        p.tube('VC_Creel_VineFlesh', [(x0, y0, 0.0), ((x0 + x1) / 2, (y0 + y1) / 2, rng.uniform(0.1, 0.4)), (x1, y1, rng.uniform(-0.2, 0.3))],
               0.1, 0.02, 5)
    p.finish()


def build_clock():
    p = Part('ClockFace')
    p.disc_z('VC_Realm_Brass', (0.0, 0.0), 0.8, 0.0, 0.08, 28)
    p.disc_z('VC_Realm_ClockFace', (0.0, 0.0), 0.7, 0.08, 0.1, 28)
    for k in range(12):
        a = math.pi / 2 - 2 * math.pi * k / 12
        big = k % 3 == 0
        p.box_c('VC_Realm_Dark', (math.cos(a) * 0.6, math.sin(a) * 0.6, 0.105), (0.03 if not big else 0.05, 0.12 if big else 0.07, 0.01),
                roll=math.degrees(a) - 90)
    p.box_c('VC_Realm_Dark', (0.0, 0.18, 0.12), (0.04, 0.4, 0.015))                  # minute hand at 12
    p.box_c('VC_Realm_Dark', (0.12, -0.06, 0.13), (0.05, 0.3, 0.015), roll=-110)     # hour hand near 4
    p.disc_z('VC_Realm_Brass', (0.0, 0.0), 0.05, 0.1, 0.14, 10)
    p.finish()


def build_veins():
    p = Part('VeinPatch')
    rng = random.Random(77)
    for i in range(7):
        x, y = rng.uniform(-0.8, 0.8), rng.uniform(0.0, 0.4)
        a = math.pi / 2 + rng.uniform(-0.6, 0.6)
        pts = []
        for k in range(7):
            pts.append((x, y, 0.025))
            a += rng.uniform(-0.6, 0.6)
            x = max(-1, min(1, x + math.cos(a) * 0.3))
            y = max(0, min(2, y + math.sin(a) * 0.3))
        p.tube('VC_Realm_Crack', pts, rng.uniform(0.02, 0.035), 0.008, 4)
    p.finish()

    p = Part('CrackGlow')
    rng = random.Random(88)
    for i in range(6):
        x, z = rng.uniform(-1.0, 1.0), rng.uniform(-1.0, 1.0)
        a = rng.uniform(0, 2 * math.pi)
        for k in range(6):
            length = rng.uniform(0.4, 0.8)
            nx, nz = x + math.cos(a) * length, z + math.sin(a) * length
            if abs(nx) > 3 or abs(nz) > 3:
                break
            p.box_c('VC_Realm_Crack', ((x + nx) / 2, 0.006, (z + nz) / 2), (0.05 + rng.uniform(0, 0.04), 0.012, length),
                    yaw=-math.degrees(math.atan2(nz - z, nx - x)) + 90)
            x, z = nx, nz
            a += rng.uniform(-0.8, 0.8)
    p.finish()

    p = Part('Pedestal')
    p.box_c('VC_Realm_Rock', (0, 0.06, 0), (0.75, 0.12, 0.75))
    p.cylinder('VC_Realm_Rock', (0, 0.12, 0), 0.78, 0.26, 8, radius_top=0.2)
    p.box_c('VC_Realm_RockTop', (0, 0.95, 0), (0.6, 0.1, 0.6))
    p.cylinder('VC_Realm_Crack', (0, 1.0, 0), 0.05, 0.12, 8)
    p.tube('VC_Creel_VineFlesh', [(0.3, 0.0, 0.2), (0.25, 0.5, 0.1), (0.1, 0.95, 0.28)], 0.06, 0.02, 5)
    p.finish()


def build_debris():
    p = Part('Rock_A')
    p.rock('VC_Realm_Rock', (0, 0, 0), (1.1, 0.8, 0.9), 301)
    p.finish()
    p = Part('Rock_B')
    p.rock('VC_Realm_Rock', (0, 0, 0), (0.7, 1.0, 0.8), 302)
    p.finish()
    p = Part('Plank')
    p.box_c('VC_Realm_Planks', (0, 0, 0), (0.22, 0.04, 1.6))
    p.box_c('VC_Realm_Planks', (0.02, 0.0, 0.95), (0.18, 0.04, 0.3), yaw=12)
    p.finish()


def build_marker():
    p = Part('AxisMarker')
    p.box_c('VC_Realm_Dark', (1, 2, 3), (0.02, 0.02, 0.02))
    p.finish()


bpy.ops.wm.read_factory_settings(use_empty=True)
build_trees()
build_roots()
build_platforms()
build_bridges()
build_gate()
build_clock()
build_veins()
build_debris()
build_marker()

tris = 0
for o in bpy.context.scene.objects:
    t = sum(len(poly.vertices) - 2 for poly in o.data.polygons)
    tris += t
    print(f'{o.name}: {t} triangles')
print(f'kit total: {tris} triangles')

os.makedirs(OUT_DIR, exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(
    filepath=OUT, use_selection=True, object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
    axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
    use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP', embed_textures=False)

if preview:
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x, scene.render.resolution_y = 1600, 900
    scene.render.image_settings.file_format = 'PNG'
    objs = [o for o in scene.objects if o.name != 'AxisMarker']
    spacing = {'Platform_Arena': 32, 'GiantTree_A': 14, 'GiantTree_B': 14, 'Bridge_Planks': 8}
    x = 0.0
    for o in objs:
        w = spacing.get(o.name, 6)
        o.location = Vector((x + w / 2, 0, 0))
        x += w
    cam = bpy.data.objects.new('preview', bpy.data.cameras.new('preview'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    centre = Vector((x / 2, 0, 2))
    cam.location = centre + Vector((0, -70, 30))
    cam.data.lens = 22
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(preview, 'realms_kit.png')
    bpy.ops.render.render(write_still=True)
