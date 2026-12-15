"""Generates the original modular kit for the Creel House interior (Milestone 7).

Usage:
  Blender --background --factory-startup --python Tools/Blender/creel_interior.py -- <project root> [preview dir]

Writes Assets/VecnaCurse/Environments/CreelHouse/CreelInterior.fbx. Every object is one module.
Geometry is written in Unity axes (x right, y up, z forward) and converted on output, so the
C# builder can place modules without guessing. Module conventions (Unity space, metres):
  Wall_Plain, Wall_Door, Wall_Window: one 2 m wall segment along +X from x 0 to 2, base at y 0,
    back face at z 0, room face at z = WALL_T. The room is on the +Z side.
  Floor_Tile, Ceiling_Tile: 2 x 2 m from (0, 0) to (2, 2) on X and Z.
  Furniture: pivot on the floor at the back centre, front facing +Z.
  Chandelier: pivot at the ceiling attachment point, hanging down.
  Stairs: foot at z 0, rising toward +Z, centred on X, open (banister) side +X.
  DoorLeaf: hinge edge at x 0, 1.06 m wide, faces +Z.
  AxisMarker: a tiny box at Unity (1, 2, 3), used by the builder to check the axis conversion.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index('--') + 1:]
root = args[0]
preview = args[1] if len(args) > 1 else None
OUT = os.path.join(root, 'Assets/VecnaCurse/Environments/CreelHouse/CreelInterior.fbx')

SEG = 2.0       # wall segment length
HEIGHT = 3.2    # floor to ceiling
WALL_T = 0.12   # wall thickness behind the room face
WAINSCOT = 1.0  # top of the wainscot panels
DOOR_W, DOOR_H = 1.1, 2.3
WIN_X0, WIN_X1, WIN_Y0, WIN_Y1 = 0.5, 1.5, 0.9, 2.2

# Material name -> preview colour. Names must match the remap table in VecnaCurseCreelInteriorBuilder.cs.
COLOURS = {
    'VC_Int_Wallpaper': (0.22, 0.2, 0.13), 'VC_Int_Wainscot': (0.16, 0.09, 0.05),
    'VC_Int_Trim': (0.1, 0.055, 0.03), 'VC_Int_Plaster': (0.3, 0.28, 0.25),
    'VC_Int_Floor': (0.2, 0.12, 0.07), 'VC_Int_Ceiling': (0.34, 0.32, 0.29),
    'VC_Int_Boards': (0.24, 0.18, 0.12), 'VC_Int_MoonGlass': (0.35, 0.45, 0.7),
    'VC_Int_Fabric': (0.28, 0.07, 0.07), 'VC_Int_Wood': (0.14, 0.08, 0.045),
    'VC_Int_Brick': (0.3, 0.13, 0.09), 'VC_Int_Soot': (0.02, 0.02, 0.02),
    'VC_Int_Ember': (1.0, 0.35, 0.08), 'VC_Int_Brass': (0.45, 0.35, 0.15),
    'VC_Int_Glow': (1.0, 0.75, 0.4), 'VC_Int_Rug': (0.25, 0.08, 0.1),
    'VC_Int_Mirror': (0.08, 0.09, 0.1), 'VC_Creel_VineFlesh': (0.16, 0.035, 0.04),
    'VC_Int_Linen': (0.45, 0.42, 0.36), 'VC_Int_Metal': (0.12, 0.12, 0.13),
}
# Texture scale in metres per UV unit, for box-mapped UVs.
UV_SCALE = {'VC_Int_Wallpaper': 1.0, 'VC_Int_Floor': 2.0, 'VC_Int_Wainscot': 1.0, 'VC_Int_Rug': 3.0}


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

    def box(self, mat, x0, x1, y0, y1, z0, z1):
        """Axis-aligned box in Unity space."""
        if x1 - x0 < 1e-4 or y1 - y0 < 1e-4 or z1 - z0 < 1e-4:
            return
        verts = bmesh.ops.create_cube(self.bm, size=1.0)['verts']
        bmesh.ops.scale(self.bm, vec=Vector((x1 - x0, z1 - z0, y1 - y0)), verts=verts)
        bmesh.ops.translate(self.bm, vec=B((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), verts=verts)
        self._tag(verts, mat)

    def box_c(self, mat, centre, size, yaw=0.0, pitch=0.0, roll=0.0):
        """Box from centre and size in Unity space, turned by yaw (about Y), pitch (about X) and roll (about Z)."""
        verts = bmesh.ops.create_cube(self.bm, size=1.0)['verts']
        bmesh.ops.scale(self.bm, vec=Vector((size[0], size[2], size[1])), verts=verts)
        from mathutils import Euler
        # Unity yaw about +Y is Blender rotation about -Z (handedness change); pitch about X; roll about Unity Z = Blender Y.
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
        for f in faces:
            f.material_index = self.slot(mat)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)

    def tube(self, mat, points, r0, r1, sides=5):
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
        faces.append(self.bm.faces.new(list(reversed(rings[0]))))
        faces.append(self.bm.faces.new(rings[-1]))
        for f in faces:
            f.material_index = self.slot(mat)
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
            scale = UV_SCALE.get(self.mats[f.material_index], 1.0)
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for loop in f.loops:
                c = loop.vert.co
                # Blender axes: 0 = Unity X, 1 = Unity Z, 2 = Unity Y (up).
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


# ---------- Walls ----------

def wall_band(p, x0, x1, y0, y1):
    """Wall layers between x0..x1 and y0..y1: core, wallpaper, wainscot, rails."""
    t = WALL_T
    p.box('VC_Int_Plaster', x0, x1, y0, y1, 0.0, t - 0.012)
    p.box('VC_Int_Wallpaper', x0, x1, max(y0, WAINSCOT), y1, t - 0.012, t)
    p.box('VC_Int_Wainscot', x0, x1, y0, min(y1, WAINSCOT), t - 0.012, t + 0.012)
    if y0 <= 0.0:
        p.box('VC_Int_Trim', x0, x1, 0.0, min(y1, 0.18), t, t + 0.03)
    if y0 < WAINSCOT - 0.05 < y1:
        p.box('VC_Int_Trim', x0, x1, WAINSCOT - 0.05, min(y1, WAINSCOT + 0.03), t, t + 0.04)
    if y1 >= HEIGHT:
        p.box('VC_Int_Trim', x0, x1, HEIGHT - 0.14, HEIGHT, t, t + 0.06)
        p.box('VC_Int_Trim', x0, x1, HEIGHT - 0.2, HEIGHT - 0.14, t, t + 0.03)


def wainscot_panels(p, x0, x1):
    """Raised panels along the wainscot, spaced to fit the given span."""
    span = x1 - x0
    count = max(1, round(span / 0.9))
    width = span / count
    for i in range(count):
        a = x0 + i * width + 0.09
        b = x0 + (i + 1) * width - 0.09
        if b - a > 0.15:
            p.box('VC_Int_Wainscot', a, b, 0.3, WAINSCOT - 0.17, WALL_T + 0.012, WALL_T + 0.028)


def casing(p, x0, x1, y0, y1, w=0.09):
    """Moulded trim around an opening on the room face."""
    t = WALL_T
    p.box('VC_Int_Trim', x0 - w, x0, y0, y1 + w, t, t + 0.035)
    p.box('VC_Int_Trim', x1, x1 + w, y0, y1 + w, t, t + 0.035)
    p.box('VC_Int_Trim', x0 - w - 0.03, x1 + w + 0.03, y1 + w, y1 + w + 0.06, t, t + 0.05)
    # Jamb lining inside the opening.
    p.box('VC_Int_Trim', x0, x0 + 0.02, y0, y1, 0.0, t)
    p.box('VC_Int_Trim', x1 - 0.02, x1, y0, y1, 0.0, t)
    p.box('VC_Int_Trim', x0, x1, y1 - 0.02, y1, 0.0, t)


def build_walls():
    p = Part('Wall_Plain')
    wall_band(p, 0, SEG, 0, HEIGHT)
    wainscot_panels(p, 0, SEG)
    p.finish()

    p = Part('Wall_Door')
    d0 = (SEG - DOOR_W) / 2
    d1 = d0 + DOOR_W
    wall_band(p, 0, d0, 0, HEIGHT)
    wall_band(p, d1, SEG, 0, HEIGHT)
    wall_band(p, d0, d1, DOOR_H, HEIGHT)
    casing(p, d0, d1, 0, DOOR_H)
    p.finish()

    p = Part('Wall_Window')
    wall_band(p, 0, WIN_X0, 0, HEIGHT)
    wall_band(p, WIN_X1, SEG, 0, HEIGHT)
    wall_band(p, WIN_X0, WIN_X1, 0, WIN_Y0)
    wall_band(p, WIN_X0, WIN_X1, WIN_Y1, HEIGHT)
    wainscot_panels(p, 0, SEG)
    casing(p, WIN_X0, WIN_X1, WIN_Y0, WIN_Y1, w=0.08)
    p.box('VC_Int_Trim', WIN_X0 - 0.12, WIN_X1 + 0.12, WIN_Y0 - 0.05, WIN_Y0, 0.0, WALL_T + 0.07)  # sill
    # Moonlit glass at the back, mullions, then boards nailed across the room side.
    p.box('VC_Int_MoonGlass', WIN_X0, WIN_X1, WIN_Y0, WIN_Y1, 0.02, 0.03)
    p.box('VC_Int_Trim', 0.98, 1.02, WIN_Y0, WIN_Y1, 0.02, 0.05)
    p.box('VC_Int_Trim', WIN_X0, WIN_X1, 1.53, 1.57, 0.02, 0.05)
    rng = random.Random(7)
    for i, y in enumerate((1.12, 1.5, 1.92)):
        tilt = rng.uniform(-9, 9)
        p.box_c('VC_Int_Boards', (1.0 + rng.uniform(-0.05, 0.05), y, WALL_T + 0.02), (1.3, 0.16, 0.025), roll=tilt)
    p.finish()

    p = Part('Floor_Tile')
    p.box('VC_Int_Floor', 0, SEG, -0.1, 0.0, 0, SEG)
    p.finish()

    p = Part('Ceiling_Tile')
    p.box('VC_Int_Ceiling', 0, SEG, HEIGHT, HEIGHT + 0.1, 0, SEG)
    p.finish()


# ---------- Furniture ----------

def legs(p, mat, half_w, front, back, height, size=0.05):
    for x in (-half_w + size, half_w - size):
        for z in (back + size, front - size):
            p.box(mat, x - size / 2, x + size / 2, 0, height, z - size / 2, z + size / 2)


def build_furniture():
    p = Part('Sofa')
    legs(p, 'VC_Int_Wood', 1.0, 0.9, 0.0, 0.12)
    p.box('VC_Int_Fabric', -1.0, 1.0, 0.12, 0.45, 0.0, 0.9)
    p.box('VC_Int_Fabric', -0.82, 0.0, 0.45, 0.55, 0.22, 0.88)   # cushions
    p.box('VC_Int_Fabric', 0.0, 0.82, 0.45, 0.57, 0.22, 0.88)
    p.box('VC_Int_Fabric', -1.0, 1.0, 0.45, 0.95, 0.0, 0.22)     # back
    for x in (-1.0, 0.82):
        p.box('VC_Int_Fabric', x, x + 0.18, 0.45, 0.68, 0.0, 0.9)  # arms
    p.finish()

    p = Part('Armchair')
    legs(p, 'VC_Int_Wood', 0.45, 0.85, 0.0, 0.12)
    p.box('VC_Int_Fabric', -0.45, 0.45, 0.12, 0.45, 0.0, 0.85)
    p.box('VC_Int_Fabric', -0.3, 0.3, 0.45, 0.55, 0.2, 0.83)
    p.box_c('VC_Int_Fabric', (0, 0.8, 0.1), (0.9, 0.75, 0.2), pitch=-8)
    for x in (-0.45, 0.3):
        p.box('VC_Int_Fabric', x, x + 0.15, 0.45, 0.66, 0.05, 0.85)
    p.finish()

    p = Part('CoffeeTable')
    legs(p, 'VC_Int_Wood', 0.55, 0.6, 0.0, 0.4)
    p.box('VC_Int_Wood', -0.58, 0.58, 0.4, 0.45, -0.03, 0.63)
    p.finish()

    p = Part('SideTable')
    legs(p, 'VC_Int_Wood', 0.25, 0.45, 0.0, 0.68, size=0.04)
    p.box('VC_Int_Wood', -0.28, 0.28, 0.68, 0.72, -0.03, 0.48)
    p.box('VC_Int_Wood', -0.22, 0.22, 0.2, 0.23, 0.03, 0.42)
    p.finish()

    p = Part('Fireplace')
    p.box('VC_Int_Brick', -0.9, -0.45, 0.0, 1.25, 0.0, 0.45)
    p.box('VC_Int_Brick', 0.45, 0.9, 0.0, 1.25, 0.0, 0.45)
    p.box('VC_Int_Brick', -0.45, 0.45, 0.85, 1.25, 0.0, 0.45)
    p.box('VC_Int_Soot', -0.45, 0.45, 0.0, 0.85, 0.0, 0.08)        # firebox back
    p.box('VC_Int_Soot', -0.45, 0.45, 0.0, 0.02, 0.0, 0.45)        # firebox floor
    p.box('VC_Int_Trim', -1.05, 1.05, 1.25, 1.33, -0.02, 0.58)     # mantel
    p.box('VC_Int_Brick', -1.0, 1.0, -0.02, 0.05, 0.45, 0.85)      # hearth
    rng = random.Random(3)
    for i in range(5):
        x = -0.3 + i * 0.15
        p.box_c('VC_Int_Soot', (x, 0.07, 0.26), (0.08, 0.08, 0.36), yaw=rng.uniform(-25, 25))
    for i in range(7):
        p.box_c('VC_Int_Ember', (rng.uniform(-0.3, 0.3), 0.04, rng.uniform(0.15, 0.38)),
                (rng.uniform(0.05, 0.1), 0.04, rng.uniform(0.05, 0.1)), yaw=rng.uniform(0, 90))
    p.finish()

    p = Part('DiningTable')
    legs(p, 'VC_Int_Wood', 1.1, 0.95, 0.0, 0.72, size=0.08)
    p.box('VC_Int_Wood', -1.2, 1.2, 0.72, 0.77, -0.05, 1.0)
    p.box('VC_Int_Wood', -1.05, 1.05, 0.62, 0.72, 0.05, 0.9)
    p.finish()

    p = Part('DiningChair')
    legs(p, 'VC_Int_Wood', 0.22, 0.44, 0.0, 0.45, size=0.04)
    p.box('VC_Int_Fabric', -0.23, 0.23, 0.45, 0.5, 0.0, 0.45)
    for x in (-0.21, 0.17):
        p.box('VC_Int_Wood', x, x + 0.04, 0.45, 1.05, 0.0, 0.04)
    p.box('VC_Int_Wood', -0.21, 0.21, 0.88, 1.05, 0.0, 0.035)
    p.box('VC_Int_Wood', -0.06, 0.06, 0.5, 0.88, 0.005, 0.03)
    p.finish()

    p = Part('Sideboard')
    p.box('VC_Int_Wood', -0.8, 0.8, 0.1, 0.9, 0.0, 0.5)
    p.box('VC_Int_Trim', -0.84, 0.84, 0.9, 0.94, -0.01, 0.54)
    p.box('VC_Int_Trim', -0.78, 0.78, 0.0, 0.1, 0.02, 0.46)
    for x in (-0.75, -0.25, 0.25):
        p.box('VC_Int_Wainscot', x + 0.03, x + 0.47, 0.18, 0.82, 0.5, 0.515)
        p.box('VC_Int_Brass', x + 0.2, x + 0.27, 0.62, 0.66, 0.515, 0.535)
    p.finish()

    p = Part('Chandelier')
    p.cylinder('VC_Int_Brass', (0, -0.9, 0), 0.9, 0.012, 6)
    p.cylinder('VC_Int_Brass', (0, -1.05, 0), 0.16, 0.12, 8, radius_top=0.05)
    for k in range(6):
        a = 2 * math.pi * k / 6
        x, z = math.cos(a) * 0.42, math.sin(a) * 0.42
        p.tube('VC_Int_Brass', [(0, -1.0, 0), (x * 0.6, -1.06, z * 0.6), (x, -0.98, z)], 0.015, 0.015, 4)
        p.cylinder('VC_Int_Brass', (x, -0.99, z), 0.03, 0.035, 6)
        p.cylinder('VC_Int_Glow', (x, -0.96, z), 0.1, 0.018, 6, radius_top=0.012)
    p.finish()

    p = Part('FloorLamp')
    p.cylinder('VC_Int_Brass', (0, 0, 0), 0.03, 0.16, 8)
    p.cylinder('VC_Int_Brass', (0, 0.03, 0), 1.35, 0.015, 6)
    p.cylinder('VC_Int_Glow', (0, 1.3, 0), 0.28, 0.24, 8, radius_top=0.13)
    p.finish()

    p = Part('Rug')
    p.box('VC_Int_Rug', -1.5, 1.5, 0.0, 0.012, -1.0, 1.0)
    p.finish()

    p = Part('Mirror')
    p.box('VC_Int_Trim', -0.42, 0.42, 0.0, 1.1, 0.0, 0.04)
    p.box('VC_Int_Mirror', -0.34, 0.34, 0.08, 1.02, 0.04, 0.05)
    p.finish()

    p = Part('PictureFrame')
    p.box('VC_Int_Brass', -0.3, 0.3, 0.0, 0.42, 0.0, 0.03)
    p.box('VC_Int_Soot', -0.24, 0.24, 0.06, 0.36, 0.03, 0.035)
    p.finish()


def build_stairs():
    """Eight steps rising toward +Z, 1.1 m wide, with a stringer, newel post and banister."""
    p = Part('Stairs')
    rise, run, width, steps = 0.2, 0.28, 1.1, 8
    hw = width / 2
    for i in range(steps):
        y = (i + 1) * rise
        z0 = i * run
        p.box('VC_Int_Wainscot', -hw, hw, y - rise, y - 0.03, z0, z0 + 0.03)        # riser
        p.box('VC_Int_Floor', -hw, hw, 0.0, y - 0.03, z0 + 0.03, z0 + run)           # step body
        p.box('VC_Int_Trim', -hw - 0.02, hw + 0.02, y - 0.03, y, z0, z0 + run + 0.03)  # tread
    top = steps * rise
    length = steps * run
    p.box('VC_Int_Floor', -hw, hw, 0.0, top, length, length + 1.0)                    # landing
    p.box('VC_Int_Trim', -hw - 0.02, hw + 0.02, top, top + 0.03, length, length + 1.0)
    # The open side, with stringer, newel post and banister, is +X. The -X side goes against a wall.
    p.box('VC_Int_Trim', hw, hw + 0.06, 0.0, top + 0.02, 0.0, length + 1.0)            # open-side stringer
    p.box('VC_Int_Wood', hw - 0.03, hw + 0.07, 0.0, 1.15, 0.0, 0.1)                    # newel post
    p.box('VC_Int_Wood', hw - 0.05, hw + 0.09, 1.15, 1.22, -0.02, 0.12)
    for i in range(1, steps):
        y = i * rise + rise
        p.box('VC_Int_Wood', hw + 0.005, hw + 0.035, y, y + 0.88, i * run + 0.1, i * run + 0.13)  # balusters
    slope = math.degrees(math.atan2(top, length))
    mid = length / 2
    p.box_c('VC_Int_Wood', (hw + 0.02, 1.1 + top / 2, mid), (0.07, 0.06, math.hypot(top, length) + 0.1), pitch=-slope)
    p.finish()


def build_door_leaf():
    """Front door leaf, 1.06 x 2.27 m, hinge side at x 0, room face toward +Z, 0.05 m thick."""
    p = Part('DoorLeaf')
    w, h, t = 1.06, 2.27, 0.05
    p.box('VC_Int_Wood', 0.0, w, 0.0, h, 0.0, t)
    for y0, y1 in ((0.15, 0.95), (1.1, 1.75)):
        for x0, x1 in ((0.1, 0.48), (0.58, 0.96)):
            p.box('VC_Int_Wainscot', x0, x1, y0, y1, t, t + 0.012)
            p.box('VC_Int_Wainscot', x0, x1, y0, y1, -0.012, 0.0)
    p.box('VC_Int_MoonGlass', 0.2, 0.86, 1.88, 2.12, -0.002, t + 0.002)   # fanlight pane
    p.box('VC_Int_Trim', 0.51, 0.55, 1.88, 2.12, -0.006, t + 0.006)
    for z in (t + 0.01, -0.03):
        p.box('VC_Int_Brass', 0.88, 0.96, 0.98, 1.06, min(z, z + 0.02), max(z, z + 0.02))
    p.finish()


def build_vine_mass():
    """Tangle of fleshy vines that blocks the top of the stairs."""
    p = Part('VineMass')
    rng = random.Random(42)
    for i in range(16):
        x = rng.uniform(-0.7, 0.7)
        pts = []
        y = rng.uniform(-0.2, 0.1)
        z = rng.uniform(0.0, 0.5)
        for k in range(7):
            pts.append((x + math.sin(k * 0.9 + i) * 0.25, y + k * 0.42, z + math.cos(k * 1.3 + i) * 0.2))
            x += rng.uniform(-0.15, 0.15)
        p.tube('VC_Creel_VineFlesh', pts, rng.uniform(0.05, 0.09), 0.015, 5)
    for i in range(6):
        p.tube('VC_Creel_VineFlesh', [(rng.uniform(-0.9, 0.9), 0.0, rng.uniform(-0.2, 0.6)),
                                       (rng.uniform(-0.5, 0.5), rng.uniform(1.0, 2.2), rng.uniform(0.0, 0.4)),
                                       (rng.uniform(-1.0, 1.0), 2.8, rng.uniform(-0.1, 0.3))], 0.11, 0.04, 6)
    p.finish()


def build_room_furniture():
    """Milestone 10 furniture for the bedroom and basement. Same pivot rule: back centre on the floor, front +Z."""
    p = Part('Bed')
    p.box('VC_Int_Wood', -0.85, 0.85, 0.0, 1.25, 0.0, 0.08)            # headboard
    p.box('VC_Int_Trim', -0.9, 0.9, 1.25, 1.32, -0.02, 0.1)
    p.box('VC_Int_Wood', -0.85, 0.85, 0.0, 0.72, 2.02, 2.1)             # footboard
    p.box('VC_Int_Wood', -0.82, 0.82, 0.18, 0.36, 0.08, 2.02)           # frame
    p.box('VC_Int_Linen', -0.78, 0.78, 0.36, 0.56, 0.1, 2.0)            # mattress
    p.box_c('VC_Int_Linen', (-0.4, 0.62, 0.35), (0.6, 0.13, 0.36), roll=3)
    p.box_c('VC_Int_Linen', (0.4, 0.62, 0.35), (0.6, 0.13, 0.36), roll=-4)
    p.box_c('VC_Int_Fabric', (0.05, 0.58, 1.3), (1.62, 0.06, 1.35), yaw=4)  # blanket, pulled back
    p.box('VC_Int_Fabric', -0.82, -0.78, 0.25, 0.56, 0.7, 1.95)
    p.box('VC_Int_Fabric', 0.78, 0.82, 0.25, 0.56, 0.7, 1.95)
    p.finish()

    p = Part('Wardrobe')
    p.box('VC_Int_Wood', -0.6, 0.6, 0.1, 2.05, 0.0, 0.58)
    p.box('VC_Int_Trim', -0.64, 0.64, 2.05, 2.15, -0.02, 0.62)
    p.box('VC_Int_Trim', -0.6, 0.6, 0.0, 0.1, 0.02, 0.56)
    for x0 in (-0.56, 0.02):
        p.box('VC_Int_Wainscot', x0, x0 + 0.54, 0.2, 1.95, 0.58, 0.6)
        p.box('VC_Int_Wood', x0 + 0.07, x0 + 0.47, 1.2, 1.85, 0.6, 0.612)
        p.box('VC_Int_Wood', x0 + 0.07, x0 + 0.47, 0.3, 1.1, 0.6, 0.612)
    p.box('VC_Int_Brass', -0.07, -0.03, 1.0, 1.12, 0.6, 0.63)
    p.box('VC_Int_Brass', 0.03, 0.07, 1.0, 1.12, 0.6, 0.63)
    p.finish()

    p = Part('Crate')
    p.box('VC_Int_Boards', -0.3, 0.3, 0.0, 0.6, -0.3, 0.3)
    for y in (0.04, 0.54):
        p.box('VC_Int_Wood', -0.31, 0.31, y, y + 0.06, -0.31, 0.31)
    for x in (-0.31, 0.27):
        for z in (-0.31, 0.27):
            p.box('VC_Int_Wood', x, x + 0.04, 0.0, 0.6, z, z + 0.04)
    p.finish()

    p = Part('Shelf')
    for x in (-0.8, 0.76):
        p.box('VC_Int_Metal', x, x + 0.04, 0.0, 2.0, 0.0, 0.04)
        p.box('VC_Int_Metal', x, x + 0.04, 0.0, 2.0, 0.41, 0.45)
    rng = random.Random(12)
    for y in (0.1, 0.6, 1.1, 1.6):
        p.box('VC_Int_Boards', -0.8, 0.8, y, y + 0.03, 0.0, 0.45)
        x = -0.7
        while x < 0.6:
            w = rng.uniform(0.15, 0.35)
            h = rng.uniform(0.12, 0.35)
            if rng.random() < 0.7:
                mat = rng.choice(('VC_Int_Boards', 'VC_Int_Wood', 'VC_Int_Mirror', 'VC_Int_Linen'))
                p.box(mat, x, x + w, y + 0.03, y + 0.03 + h, 0.05, 0.05 + rng.uniform(0.2, 0.35))
            x += w + rng.uniform(0.03, 0.12)
    p.finish()

    p = Part('Furnace')
    p.cylinder('VC_Int_Metal', (0, 0, 0.55), 1.55, 0.52, 12)
    p.cylinder('VC_Int_Metal', (0, 1.55, 0.55), 0.18, 0.52, 12, radius_top=0.3)
    p.cylinder('VC_Int_Metal', (0, 1.73, 0.55), 1.5, 0.13, 8)              # flue to the ceiling
    p.box('VC_Int_Soot', -0.22, 0.22, 0.25, 0.6, 1.0, 1.08)               # firebox door frame
    p.box('VC_Int_Ember', -0.17, 0.17, 0.3, 0.38, 1.06, 1.09)             # glow under the door
    p.box('VC_Int_Metal', -0.2, 0.2, 0.38, 0.58, 1.07, 1.1)
    p.tube('VC_Int_Metal', [(0.4, 1.2, 0.55), (0.9, 1.4, 0.4), (1.2, 2.9, 0.25)], 0.08, 0.08, 6)
    p.tube('VC_Int_Metal', [(-0.4, 0.9, 0.55), (-0.9, 1.1, 0.35), (-1.0, 2.9, 0.2)], 0.07, 0.07, 6)
    p.finish()


def build_marker():
    p = Part('AxisMarker')
    p.box('VC_Int_Soot', 0.99, 1.01, 1.99, 2.01, 2.99, 3.01)
    p.finish()


bpy.ops.wm.read_factory_settings(use_empty=True)
build_walls()
build_furniture()
build_stairs()
build_door_leaf()
build_vine_mass()
build_room_furniture()
build_marker()

tris = 0
for o in bpy.context.scene.objects:
    t = sum(len(poly.vertices) - 2 for poly in o.data.polygons)
    tris += t
    print(f'{o.name}: {t} triangles')
print(f'kit total: {tris} triangles')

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
    scene.render.resolution_x, scene.render.resolution_y = 1400, 800
    scene.render.image_settings.file_format = 'PNG'
    objs = [o for o in scene.objects if o.name != 'AxisMarker']
    for i, o in enumerate(objs):
        o.location = Vector(((i % 7) * 2.6, (i // 7) * 3.2, 0))
    cam = bpy.data.objects.new('preview', bpy.data.cameras.new('preview'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    centre = Vector((7.8, 3.5, 1.0))
    cam.location = centre + Vector((-3, -17, 9))
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(preview, 'interior_kit.png')
    bpy.ops.render.render(write_still=True)
