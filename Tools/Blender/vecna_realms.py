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
  TrapPatch, TrapVine: the vine trap's skin and one 1 m vine segment (see build_trap).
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


sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vc_mesh  # noqa: E402
from vc_mesh import B  # noqa: E402


class Part(vc_mesh.Part):
    """The shared kit plus the rock, disc and flat-polygon shapes used only by the realms."""
    colours = COLOURS
    uv_scale = UV_SCALE

    def disc_z(self, mat, centre, radius, z0, z1, sides=32):
        """Flat disc facing +Z (a short cylinder along Z)."""
        ring = lambda r, z: [B(centre[0] + math.cos(2 * math.pi * k / sides) * r, centre[1] + math.sin(2 * math.pi * k / sides) * r, z) for k in range(sides)]
        edge = min(0.012, (z1 - z0) * 0.4)
        self.loft(mat, [ring(radius, z0), ring(radius, z1 - edge), ring(radius - edge, z1)])

    def rock(self, mat, centre, size, seed, subdiv=2, top_flat=None, top_mat=None):
        """Craggy rock: an icosphere cut by random planes, then roughened. top_flat clamps everything above it."""
        rng = random.Random(seed)
        verts = bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=0.5)['verts']
        cuts = []
        for _ in range(9):
            d = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))).normalized()
            cuts.append((d, rng.uniform(0.3, 0.43)))
        for v in verts:
            for d, at in cuts:
                over = v.co.dot(d) - at
                if over > 0:
                    v.co -= d * over * 0.9
            v.co *= 1.0 + rng.uniform(-0.035, 0.035)
        bmesh.ops.scale(self.bm, vec=Vector((size[0], size[2], size[1])) * 1.12, verts=verts)
        bmesh.ops.translate(self.bm, vec=B(*centre), verts=verts)
        if top_flat is not None:
            for v in verts:
                v.co.z = min(v.co.z, top_flat)
        self._paint(list({f for v in verts for f in v.link_faces}), mat, recalc=True)

    def _faces(self, faces, mat, recalc=True):
        self._paint(faces, mat, recalc=recalc)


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
    p.tube(mat, pts, radius, end_r, 7 if depth > 1 else (5 if depth == 1 else 3), caps=depth > 0, lumps=0.1 if depth > 0 else 0, flare=0.4 if depth > 0 else 0)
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
        p.tube('VC_Realm_Bark', trunk, 1.3, 0.55, 14, steps=3, lumps=0.16, flare=0.5)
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
                                     (math.cos(a) * reach, -0.2, math.sin(a) * reach)], 0.55, 0.1, 8, steps=4, lumps=0.14)
        # A few vines wound round the trunk.
        for i in range(3):
            pts = []
            for k in range(10):
                a = k * 0.9 + i * 2.1
                pts.append((math.cos(a) * 1.25, k * 0.9, math.sin(a) * 1.25))
            p.tube('VC_Creel_VineFlesh', pts, 0.12, 0.05, 6, steps=2, lumps=0.14)
        p.finish()


def build_roots():
    p = Part('RootArch')
    rng = random.Random(5)
    for strand, (ox, r) in enumerate(((0.0, 0.75), (0.5, 0.4), (-0.45, 0.35))):
        pts = []
        for k in range(11):
            t = k / 10
            pts.append((ox + math.sin(t * 6 + strand) * 0.3, math.sin(t * math.pi) * 5.2 - 0.4, t * 10 + rng.uniform(-0.1, 0.1)))
        p.tube('VC_Creel_VineFlesh' if strand else 'VC_Realm_Bark', pts, r, r * 0.6, 14 if strand == 0 else 9, steps=3, lumps=0.15, flare=0.3)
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
        p.tube('VC_Creel_VineFlesh', pts, rng.uniform(0.06, 0.11), 0.015, 6, steps=2, lumps=0.18)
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
                                      (x * 0.8 + rng.uniform(-1, 1), -depth * 1.4, z * 0.8)], 0.2, 0.03, 7, steps=4, lumps=0.16)
    p.finish()


def build_platforms():
    platform('Platform_Arena', 14.0, 12.0, 101)
    platform('Platform_Small', 5.0, 6.0, 202)


# ---------- Bridges ----------

def build_bridges():
    p = Part('Bridge_Root', bevel=0.04)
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
        p.tube('VC_Creel_VineFlesh' if side == 0 else 'VC_Realm_Bark', pts, r, r, 10, steps=2, lumps=0.14)
    p.finish()

    p = Part('Bridge_Planks', bevel=0.008)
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
        p.tube('VC_Creel_VineFlesh', [(x * 1.4, -3.0, zc - 0.5), (x, -0.3, zc), (x * 0.4, 0.02, zc + 0.6)], 0.14, 0.03, 7, steps=4, lumps=0.16)
    p.finish()


# ---------- Gate, clock, veins, cracks, pedestal ----------

def build_gate():
    """A wound in the wall: a concave glowing membrane inside a thick fleshy lip, with torn strands and roots."""
    p = Part('Gate')
    rng = random.Random(66)
    w, h = 1.2, 1.6   # half width, half height of the opening
    sides = 40
    jag = [1 + 0.05 * math.sin(k * 2 * math.pi / sides * 3 + 1) + 0.035 * math.sin(k * 2 * math.pi / sides * 7) + rng.uniform(-0.02, 0.02) for k in range(sides)]
    # Membrane: rings sinking back towards the middle. U is the angle, V the distance from the centre (for the shader).
    rings = []
    for r, z in ((1.0, 0.02), (0.82, -0.05), (0.6, -0.1), (0.35, -0.135), (0.02, -0.15)):
        rings.append([p.bm.verts.new(B(math.cos(2 * math.pi * k / sides) * w * jag[k] * r, h + math.sin(2 * math.pi * k / sides) * h * jag[k] * r, z)) for k in range(sides)])
    faces = []
    radii = (1.0, 0.82, 0.6, 0.35, 0.0)
    for a in range(4):
        for k in range(sides):
            n = (k + 1) % sides
            f = p.bm.faces.new((rings[a][k], rings[a][n], rings[a + 1][n], rings[a + 1][k]))
            for loop, uv in zip(f.loops, ((k / sides, radii[a]), ((k + 1) / sides, radii[a]), ((k + 1) / sides, radii[a + 1]), (k / sides, radii[a + 1]))):
                loop[p.uv].uv = uv
            f[p.preset] = 1
            f.normal_update()
            if f.normal.y < 0:
                f.normal_flip()
            faces.append(f)
    p._paint(faces, 'VC_Realm_GateCore')
    # Lip: two thick coils and a thinner one twisting over them.
    at = lambda a, k, z: (math.cos(a) * w * k, h + math.sin(a) * h * k, z)
    for radius, out, z, wob, ph in ((0.15, 1.07, 0.0, 0.03, 0), (0.1, 0.97, 0.07, 0.04, 2), (0.07, 1.14, 0.1, 0.07, 4)):
        pts = []
        for k in range(sides):
            a = 2 * math.pi * k / sides
            pts.append(at(a, (out + wob * math.sin(a * 5 + ph)) * jag[k], z + wob * math.cos(a * 4 + ph)))
        p.tube('VC_Creel_VineFlesh', pts, radius, radius, 9, closed=True, lumps=0.16)
    # Strands of torn membrane across the opening's rim.
    for k in range(14):
        a = 2 * math.pi * k / 14 + rng.uniform(-0.15, 0.15)
        b = a + rng.uniform(0.25, 0.6)
        mid = (a + b) / 2
        p.tube('VC_Creel_VineFlesh', [at(a, 1.0, 0.05), at(mid, rng.uniform(0.72, 0.85), 0.0), at(b, 1.0, 0.05)], 0.028, 0.012, 6, steps=5, lumps=0.2)
    # Roots gripping the wall and floor round the gate.
    for k in range(16):
        a = 2 * math.pi * k / 16 + rng.uniform(-0.15, 0.15)
        pts, out, drift = [at(a, 1.05, 0.04)], 0.0, rng.uniform(-0.5, 0.5)
        reach = rng.uniform(0.7, 1.5)
        for s_ in range(1, 5):
            out = reach * s_ / 4
            aa = a + drift * (s_ / 4) ** 2 * 0.6
            x, y, _ = at(a, 1.05, 0)
            pts.append((x + math.cos(aa) * out, max(0.03, y + math.sin(aa) * out), 0.06 * math.sin(s_ * 1.8 + k) + 0.05))
        p.tube('VC_Creel_VineFlesh', pts, rng.uniform(0.07, 0.11), 0.012, 7, steps=3, lumps=0.18, flare=0.5)
    p.finish(70)


def build_trap():
    """Vine trap pieces. TrapPatch: a torn, veined skin on the ground (radius about 0.85). TrapVine: one segment, base at
    the origin, 1 m tall along +Y, slightly barbed."""
    p = Part('TrapPatch')
    rng = random.Random(91)
    sides, prev = 28, None
    edge = [0.85 * (1 + 0.1 * math.sin(k * 2 * math.pi / sides * 4) + rng.uniform(-0.07, 0.07)) for k in range(sides)]
    rings = [[B(math.cos(2 * math.pi * k / sides) * edge[k] * r, y + (0.008 * math.sin(k * 1.9 + r * 9) if 0.1 < r < 1 else 0), math.sin(2 * math.pi * k / sides) * edge[k] * r)
              for k in range(sides)] for r, y in ((1.0, 0.0), (0.93, 0.025), (0.7, 0.035), (0.45, 0.05), (0.2, 0.02), (0.01, -0.005))]
    p.loft('VC_Creel_VineFlesh', rings, cap0=False)
    for k in range(11):
        a = 2 * math.pi * k / 11 + rng.uniform(-0.2, 0.2)
        pts = [(math.cos(a + 0.1 * i * math.sin(k)) * r, 0.045 if i < 3 else 0.015, math.sin(a + 0.1 * i * math.sin(k)) * r) for i, r in enumerate((0.12, 0.4, 0.7, 1.0, 1.25))]
        p.tube('VC_Realm_Crack' if k % 2 else 'VC_Creel_VineFlesh', pts, 0.02 if k % 2 else 0.05, 0.006, 6, steps=2, lumps=0.15)
    p.finish(70)

    p = Part('TrapVine')
    p.tube('VC_Creel_VineFlesh', [(0, 0, 0), (0.06, 0.34, 0.03), (-0.05, 0.67, -0.03), (0, 1.0, 0)], 0.5, 0.42, 9, steps=3, lumps=0.14)
    p.tube('VC_Realm_Crack', [(0.5, 0.02, 0.05), (0.5, 0.34, 0.15), (0.38, 0.67, 0.2), (0.4, 0.98, 0.1)], 0.06, 0.05, 5, steps=2)
    for k in range(5):
        a = k * 2.4
        y = 0.12 + k * 0.18
        x, z = math.cos(a), math.sin(a)
        p.tube('VC_Realm_Dark', [(x * 0.4, y, z * 0.4), (x * 0.75, y + 0.03, z * 0.75), (x * 0.98, y + 0.09, z * 0.98)], 0.1, 0.01, 5)
    p.finish(70)


def build_clock():
    p = Part('ClockFace', bevel=0.002)
    p.disc_z('VC_Realm_Brass', (0.0, 0.0), 0.8, 0.0, 0.06, 40)
    for r, z, t in ((0.755, 0.075, 0.035), (0.7, 0.085, 0.014)):
        pts = [(math.cos(2 * math.pi * k / 40) * r, math.sin(2 * math.pi * k / 40) * r, z) for k in range(40)]
        p.tube('VC_Realm_Brass', pts, t, t, 8, closed=True)
    p.disc_z('VC_Realm_ClockFace', (0.0, 0.0), 0.7, 0.06, 0.082, 40)
    numerals = ('XII', 'I', 'II', 'III', 'IIII', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI')
    for k, text in enumerate(numerals):
        a = math.pi / 2 - 2 * math.pi * k / 12
        widths = {'I': 0.022, 'V': 0.05, 'X': 0.055}
        x = -sum(widths[c] for c in text) / 2
        spin = math.degrees(a) - 90
        cs, sn = math.cos(math.radians(spin)), math.sin(math.radians(spin))
        for c in text:
            cx = x + widths[c] / 2
            x += widths[c]
            for dx, tilt in {'I': ((0, 0),), 'V': ((-0.011, 14), (0.011, -14)), 'X': ((0, 22), (0, -22))}[c]:
                lx, ly = cx + dx, 0.57
                p.box_c('VC_Realm_Dark', (lx * cs - ly * sn, lx * sn + ly * cs, 0.084), (0.011, 0.1, 0.006), roll=spin + tilt)
    for k in range(60):
        a = 2 * math.pi * k / 60
        p.box_c('VC_Realm_Dark', (math.cos(a) * 0.665, math.sin(a) * 0.665, 0.084), (0.005 if k % 5 else 0.012, 0.022, 0.004), roll=math.degrees(a) - 90, bevel=0)
    p.box_c('VC_Realm_Dark', (0.0, 0.2, 0.108), (0.024, 0.46, 0.01), taper=0.3)                    # minute hand at 12
    p.cushion('VC_Realm_Dark', (0.0, 0.27, 0.108), (0.055, 0.1, 0.012), 0.006, 0.0, cuts=2)
    p.box_c('VC_Realm_Dark', (0.12, -0.06, 0.12), (0.032, 0.3, 0.01), roll=-110)                   # hour hand near 4
    p.disc_z('VC_Realm_Brass', (0.0, 0.0), 0.035, 0.1, 0.14, 14)
    p.finish()


def build_veins():
    p = Part('VeinPatch')
    rng = random.Random(77)
    # Main veins climb and split; the flesh swells round the roots so they look grown into the wall.
    for i in range(6):
        x, y = rng.uniform(-0.7, 0.7), rng.uniform(0.0, 0.3)
        a = math.pi / 2 + rng.uniform(-0.5, 0.5)
        pts = []
        for k in range(8):
            pts.append((x, y, 0.012 + 0.012 * math.sin(k * 1.3 + i)))
            a += rng.uniform(-0.5, 0.5)
            x = max(-1, min(1, x + math.cos(a) * 0.27))
            y = max(0, min(2, y + math.sin(a) * 0.27))
        r = rng.uniform(0.02, 0.032)
        p.tube('VC_Creel_VineFlesh', pts[:6], r * 2.1, 0.008, 7, steps=2, lumps=0.2, flare=0.6)
        p.tube('VC_Realm_Crack', [(q[0] + 0.01, q[1], q[2] + r * 1.3 * (1 - k / 9)) for k, q in enumerate(pts)], r * 0.85, 0.004, 6, steps=2, lumps=0.22)
        for k in (2, 4, 5):
            bx, by = pts[k][0], pts[k][1]
            b = a + rng.choice((-1, 1)) * rng.uniform(0.6, 1.2)
            twig = [(bx, by, pts[k][2] + r * 0.6)]
            for _ in range(3):
                bx, by = bx + math.cos(b) * 0.13, max(0, by + math.sin(b) * 0.13)
                twig.append((bx, by, 0.01))
                b += rng.uniform(-0.6, 0.6)
            p.tube('VC_Realm_Crack', twig, r * 0.45, 0.002, 5, steps=2, lumps=0.2)
    p.finish(70)

    p = Part('CrackGlow')
    rng = random.Random(88)
    for i in range(6):
        x, z = rng.uniform(-1.0, 1.0), rng.uniform(-1.0, 1.0)
        a = rng.uniform(0, 2 * math.pi)
        pts = [(x, z)]
        for k in range(9):
            length = rng.uniform(0.25, 0.5)
            nx, nz = x + math.cos(a) * length, z + math.sin(a) * length
            if abs(nx) > 3 or abs(nz) > 3:
                break
            x, z = nx, nz
            pts.append((x, z))
            a += rng.uniform(-0.9, 0.9)
        if len(pts) < 3:
            continue
        left, right = [], []                                        # a jagged ribbon, widest in the middle
        for k, (px, pz) in enumerate(pts):
            q, r_ = pts[max(0, k - 1)], pts[min(len(pts) - 1, k + 1)]
            d = Vector((r_[0] - q[0], r_[1] - q[1])).normalized()
            half = (0.008 + 0.05 * math.sin(math.pi * k / (len(pts) - 1))) * rng.uniform(0.6, 1.3)
            left.append(p.bm.verts.new(B(px - d.y * half, 0.008, pz + d.x * half)))
            right.append(p.bm.verts.new(B(px + d.y * half, 0.008, pz - d.x * half)))
        faces = [p.bm.faces.new((left[k], left[k + 1], right[k + 1], right[k])) for k in range(len(pts) - 1)]
        for f in faces:
            f.normal_update()
            if f.normal.z < 0:
                f.normal_flip()
        p._paint(faces, 'VC_Realm_Crack')
    p.finish()

    p = Part('Pedestal', bevel=0.018)
    p.box_c('VC_Realm_Rock', (0, 0.06, 0), (0.75, 0.12, 0.75))
    p.lathe('VC_Realm_Rock', (0, 0.12, 0), [(0.3, 0), (0.31, 0.04), (0.25, 0.08), (0.22, 0.14), (0.19, 0.4), (0.2, 0.62), (0.25, 0.7), (0.29, 0.76), (0.28, 0.79)], 20)
    p.box_c('VC_Realm_RockTop', (0, 0.95, 0), (0.6, 0.1, 0.6))
    p.lathe('VC_Realm_Crack', (0, 1.0, 0), [(0.13, 0), (0.12, 0.012), (0.05, 0.02), (0.01, 0.022)], 16)
    for a in (0.5, 2.3, 4.0):
        c, s_ = math.cos(a), math.sin(a)
        p.tube('VC_Creel_VineFlesh', [(c * 0.5, 0.02, s_ * 0.5), (c * 0.33, 0.2, s_ * 0.33), (math.cos(a + 1) * 0.24, 0.5, math.sin(a + 1) * 0.24),
                                      (math.cos(a + 1.7) * 0.33, 0.85, math.sin(a + 1.7) * 0.33), (math.cos(a + 2) * 0.2, 1.02, math.sin(a + 2) * 0.2)],
               0.055, 0.012, 8, steps=4, lumps=0.16)
    p.finish()


def build_debris():
    p = Part('Rock_A')
    p.rock('VC_Realm_Rock', (0, 0, 0), (1.1, 0.8, 0.9), 301)
    p.finish()
    p = Part('Rock_B')
    p.rock('VC_Realm_Rock', (0, 0, 0), (0.7, 1.0, 0.8), 302)
    p.finish()
    p = Part('Plank', bevel=0.005)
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
build_trap()
build_debris()
build_marker()

os.makedirs(OUT_DIR, exist_ok=True)
vc_mesh.Part.tris = Part.tris = sum(sum(len(f.vertices) - 2 for f in o.data.polygons) for o in bpy.context.scene.objects)
vc_mesh.export(OUT)

if preview:
    vc_mesh.preview.root = root
    vc_mesh.preview(os.path.join(preview, 'realms_kit.jpg'), {
        'VC_Creel_VineFlesh': ('Flesh', (0.55, 0.26, 0.26)), 'VC_Realm_Crack': ('FleshGlow', (1.6, 1.2, 1.1)),
        'VC_Realm_GateCore': ('FleshGlow', (1.8, 1.5, 1.3)), 'VC_Realm_Rock': ('Rock', (0.5, 0.45, 0.43)),
        'VC_Realm_RockTop': ('Ground', (0.55, 0.48, 0.45)), 'VC_Realm_Bark': ('Bark', (0.4, 0.33, 0.31)),
        'VC_Realm_Planks': ('Boards', (0.5, 0.4, 0.33)), 'VC_Realm_Brass': ('Brass', (0.7, 0.65, 0.5)),
        'VC_Realm_ClockFace': ('Plaster', (0.95, 0.9, 0.75))}, columns=6)
