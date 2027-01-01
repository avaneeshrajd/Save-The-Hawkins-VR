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

import bpy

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


sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vc_mesh  # noqa: E402
from vc_mesh import Part  # noqa: E402

Part.colours = COLOURS
Part.uv_scale = UV_SCALE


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

WOOD_BEVEL = 0.007


def turned_leg(p, mat, x, z, height, r=0.03, sides=10):
    """Lathe-turned leg with a square block at the top."""
    h = height
    p.lathe(mat, (x, 0, z), [(r * 0.55, 0), (r * 0.8, h * 0.03), (r * 0.62, h * 0.07), (r * 0.7, h * 0.12), (r * 1.05, h * 0.42),
                             (r * 0.95, h * 0.56), (r * 0.6, h * 0.62), (r * 1.15, h * 0.67), (r * 0.7, h * 0.72), (r * 0.75, h * 0.76)], sides)
    p.box_c(mat, (x, h * 0.88, z), (r * 2.1, h * 0.24, r * 2.1))


def bun_foot(p, mat, x, z, height, r=0.045):
    p.lathe(mat, (x, 0, z), [(r * 0.6, 0), (r, height * 0.3), (r, height * 0.55), (r * 0.6, height * 0.8), (r * 0.75, height)], 10)


def moulded_top(p, mat, x0, x1, y0, y1, z0, z1, lip=0.014):
    """Table top with a stepped edge."""
    mid = y0 + (y1 - y0) * 0.45
    p.box(mat, x0 + lip, x1 - lip, y0, mid, z0 + lip, z1 - lip, bevel=0.004)
    p.box(mat, x0, x1, mid, y1, z0, z1, bevel=0.009)


def drawer_front(p, mat, knob, x0, x1, y0, y1, z):
    """Raised panel with a knob, facing +Z."""
    p.box(mat, x0, x1, y0, y1, z, z + 0.012, bevel=0.005)
    p.box(mat, x0 + 0.03, x1 - 0.03, y0 + 0.03, y1 - 0.03, z + 0.012, z + 0.022, bevel=0.006)
    if knob:
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        p.cushion('VC_Int_Brass', (cx, cy, z + 0.036), (0.03, 0.03, 0.028), radius=0.014, puff=0.0, cuts=1)


def build_furniture():
    fab = 'VC_Int_Fabric'
    p = Part('Sofa', WOOD_BEVEL)
    for x in (-0.9, 0.9):
        for z in (0.08, 0.8):
            bun_foot(p, 'VC_Int_Wood', x, z, 0.12)
    p.box('VC_Int_Wood', -0.98, 0.98, 0.12, 0.17, 0.02, 0.88)
    p.cushion(fab, (0, 0.3, 0.45), (1.96, 0.28, 0.86), 0.05, 0.0)
    for x in (-0.41, 0.41):
        p.cushion(fab, (x, 0.49, 0.55), (0.8, 0.16, 0.68), 0.06, 0.035, sag=0.02, roll=x * 2)
    p.cushion(fab, (0, 0.66, 0.13), (1.9, 0.62, 0.22), 0.09, 0.0, pitch=-6)
    for i in range(3):                                              # tufted back pads
        p.cushion(fab, (-0.54 + i * 0.54, 0.72, 0.24), (0.52, 0.4, 0.14), 0.065, 0.02, pitch=-10)
    p.tube('VC_Int_Wood', [(-0.95, 0.93, 0.05), (-0.5, 0.965, 0.045), (0, 1.0, 0.04), (0.5, 0.965, 0.045), (0.95, 0.93, 0.05)], 0.026, 0.026, 8, steps=3)
    for x in (-0.91, 0.91):                                         # rolled arms with a wood scroll
        p.cushion(fab, (x, 0.47, 0.46), (0.16, 0.34, 0.84), 0.05, 0.0)
        p.tube(fab, [(x, 0.64, 0.05), (x, 0.64, 0.45), (x, 0.64, 0.86)], 0.095, 0.095, 14, steps=2)
        p.cushion('VC_Int_Wood', (x, 0.64, 0.87), (0.13, 0.13, 0.04), 0.018, 0.0, cuts=2)
    p.finish(50)

    p = Part('Armchair', WOOD_BEVEL)
    for x in (-0.38, 0.38):
        for z in (0.08, 0.76):
            bun_foot(p, 'VC_Int_Wood', x, z, 0.12)
    p.box('VC_Int_Wood', -0.43, 0.43, 0.12, 0.17, 0.02, 0.83)
    p.cushion(fab, (0, 0.3, 0.43), (0.86, 0.28, 0.82), 0.05, 0.0)
    p.cushion(fab, (0, 0.49, 0.52), (0.6, 0.16, 0.64), 0.06, 0.04, sag=0.02)
    p.cushion(fab, (0, 0.78, 0.13), (0.84, 0.82, 0.2), 0.09, 0.0, pitch=-8)
    p.cushion(fab, (0, 0.78, 0.25), (0.56, 0.6, 0.14), 0.065, 0.02, pitch=-10)
    for x in (-0.37, 0.37):
        p.cushion(fab, (x, 0.87, 0.24), (0.12, 0.52, 0.24), 0.055, 0.0, pitch=-8)   # wings
        p.cushion(fab, (x, 0.46, 0.46), (0.14, 0.32, 0.78), 0.05, 0.0)
        p.tube(fab, [(x, 0.62, 0.12), (x, 0.62, 0.45), (x, 0.62, 0.82)], 0.082, 0.082, 14, steps=2)
        p.cushion('VC_Int_Wood', (x, 0.62, 0.83), (0.11, 0.11, 0.035), 0.016, 0.0, cuts=2)
    p.finish(50)

    p = Part('CoffeeTable', WOOD_BEVEL)
    for x in (-0.5, 0.5):
        for z in (0.05, 0.55):
            turned_leg(p, 'VC_Int_Wood', x, z, 0.4, 0.03)
    p.box('VC_Int_Wood', -0.49, 0.49, 0.32, 0.4, 0.035, 0.06)
    p.box('VC_Int_Wood', -0.49, 0.49, 0.32, 0.4, 0.54, 0.565)
    for x in (-0.515, 0.49):
        p.box('VC_Int_Wood', x, x + 0.025, 0.32, 0.4, 0.06, 0.54)
    p.box('VC_Int_Wood', -0.48, 0.48, 0.1, 0.12, 0.07, 0.53)
    moulded_top(p, 'VC_Int_Wood', -0.58, 0.58, 0.4, 0.45, -0.03, 0.63)
    p.finish()

    p = Part('SideTable', WOOD_BEVEL)
    for x in (-0.22, 0.22):
        for z in (0.03, 0.42):
            turned_leg(p, 'VC_Int_Wood', x, z, 0.68, 0.024)
    p.box('VC_Int_Wood', -0.215, 0.215, 0.53, 0.68, 0.02, 0.42)
    drawer_front(p, 'VC_Int_Wood', True, -0.18, 0.18, 0.55, 0.665, 0.42)
    moulded_top(p, 'VC_Int_Wood', -0.28, 0.28, 0.68, 0.72, -0.03, 0.48, 0.01)
    p.box('VC_Int_Wood', -0.22, 0.22, 0.2, 0.22, 0.03, 0.42)
    p.finish()

    p = Part('Fireplace', WOOD_BEVEL)
    p.box('VC_Int_Brick', -0.9, -0.45, 0.0, 1.25, 0.0, 0.45, bevel=0.012)
    p.box('VC_Int_Brick', 0.45, 0.9, 0.0, 1.25, 0.0, 0.45, bevel=0.012)
    p.box('VC_Int_Brick', -0.45, 0.45, 0.95, 1.25, 0.0, 0.45, bevel=0.012)
    for i in range(9):                                              # arch of voussoirs
        a = math.pi * (i + 0.5) / 9
        p.box_c('VC_Int_Brick', (math.cos(a) * 0.49, 0.72 + math.sin(a) * 0.27, 0.45), (0.085, 0.15, 0.05), roll=-(90 - math.degrees(a)), bevel=0.008)
    p.box('VC_Int_Soot', -0.45, 0.45, 0.0, 0.95, 0.0, 0.08, bevel=0)
    p.box('VC_Int_Soot', -0.45, 0.45, 0.0, 0.02, 0.0, 0.45, bevel=0)
    for x in (-0.96, 0.96):                                         # pilasters and corbels
        p.box_c('VC_Int_Trim', (x * 0.99, 0.6, 0.44), (0.13, 1.1, 0.08))
        p.box_c('VC_Int_Trim', (x * 0.99, 0.08, 0.45), (0.17, 0.16, 0.11))
        p.box_c('VC_Int_Trim', (x * 0.99, 1.18, 0.47), (0.17, 0.12, 0.14))
    p.box('VC_Int_Trim', -1.0, 1.0, 1.19, 1.25, 0.0, 0.5)
    p.box('VC_Int_Trim', -1.05, 1.05, 1.25, 1.33, -0.02, 0.58, bevel=0.016)
    p.box('VC_Int_Brick', -1.0, 1.0, -0.02, 0.05, 0.45, 0.85, bevel=0.012)
    for x in (-0.25, 0.25):                                         # andirons
        p.tube('VC_Int_Brass', [(x, 0.02, 0.42), (x, 0.2, 0.43), (x, 0.3, 0.42)], 0.014, 0.01, 8)
        p.cushion('VC_Int_Brass', (x, 0.32, 0.42), (0.05, 0.05, 0.05), 0.024, 0.0, cuts=2)
        p.box_c('VC_Int_Soot', (x, 0.07, 0.25), (0.025, 0.025, 0.34))
    rng = random.Random(3)
    for i in range(5):
        x = -0.24 + i * 0.12
        y = 0.1 + (i % 2) * 0.09
        t = rng.uniform(-0.12, 0.12)
        p.tube('VC_Int_Soot', [(x - t, y, 0.1), (x, y + 0.01, 0.25), (x + t, y, 0.42)], 0.045, 0.038, 9, lumps=0.12, steps=2)
    for i in range(12):
        p.cushion('VC_Int_Ember', (rng.uniform(-0.3, 0.3), 0.035, rng.uniform(0.14, 0.38)),
                  (rng.uniform(0.04, 0.08), 0.04, rng.uniform(0.04, 0.08)), 0.018, 0.0, yaw=rng.uniform(0, 90), cuts=1)
    p.finish()

    p = Part('DiningTable', WOOD_BEVEL)
    for x in (-1.06, 1.06):
        for z in (0.05, 0.9):
            turned_leg(p, 'VC_Int_Wood', x, z, 0.72, 0.045, 12)
    for z in (0.04, 0.885):
        p.box('VC_Int_Wood', -1.02, 1.02, 0.6, 0.72, z, z + 0.025)
    for x in (-1.075, 1.05):
        p.box('VC_Int_Wood', x, x + 0.025, 0.6, 0.72, 0.09, 0.86)
    for i in range(4):                                              # planked top, so the grain and joints read
        z0 = -0.05 + i * 0.2625
        p.box('VC_Int_Wood', -1.2, 1.2, 0.735, 0.77, z0, z0 + 0.2615, bevel=0.006)
    p.box('VC_Int_Wood', -1.17, 1.17, 0.715, 0.737, -0.025, 0.975)
    p.finish()

    p = Part('DiningChair', 0.005)
    wood = 'VC_Int_Wood'
    for x in (-0.195, 0.195):
        turned_leg(p, wood, x, 0.405, 0.45, 0.021)
        p.tube(wood, [(x, 0, -0.03), (x, 0.25, 0.015), (x, 0.47, 0.022), (x, 0.8, 0.012), (x * 1.02, 1.07, -0.035)], 0.019, 0.017, 8, steps=3)
        p.cushion(wood, (x * 1.02, 1.085, -0.038), (0.04, 0.05, 0.04), 0.018, 0.0, cuts=2)
        p.tube(wood, [(x, 0.17, 0.0), (x, 0.18, 0.2), (x, 0.17, 0.4)], 0.011, 0.011, 8)
    p.tube(wood, [(-0.195, 0.18, 0.2), (0, 0.18, 0.2), (0.195, 0.18, 0.2)], 0.011, 0.011, 8)
    p.box(wood, -0.215, 0.215, 0.4, 0.455, 0.0, 0.43, bevel=0.008)
    p.cushion('VC_Int_Fabric', (0, 0.475, 0.225), (0.43, 0.06, 0.42), 0.028, 0.018)
    p.tube(wood, [(-0.2, 0.97, -0.01), (-0.1, 1.0, -0.03), (0, 1.015, -0.036), (0.1, 1.0, -0.03), (0.2, 0.97, -0.01)], 0.028, 0.028, 8, steps=2)
    p.tube(wood, [(-0.19, 0.6, 0.018), (0, 0.6, 0.0), (0.19, 0.6, 0.018)], 0.014, 0.014, 8, steps=2)
    for x in (-0.12, -0.06, 0.0, 0.06, 0.12):
        p.lathe(wood, (x, 0.6, 0.0), [(0.007, 0), (0.012, 0.1), (0.008, 0.16), (0.013, 0.2), (0.007, 0.26), (0.008, 0.4)], 7)
    p.finish()

    p = Part('Sideboard', WOOD_BEVEL)
    p.box(wood, -0.8, 0.8, 0.1, 0.9, 0.0, 0.5)
    moulded_top(p, 'VC_Int_Trim', -0.84, 0.84, 0.9, 0.94, -0.01, 0.54)
    p.box('VC_Int_Trim', -0.78, 0.78, 0.0, 0.1, 0.02, 0.46)
    for x in (-0.77, -0.25, 0.27):
        drawer_front(p, wood, True, x + 0.01, x + 0.49, 0.68, 0.86, 0.5)
        drawer_front(p, wood, False, x + 0.01, x + 0.49, 0.15, 0.65, 0.5)
    p.finish()

    p = Part('Chandelier', 0.0)
    br = 'VC_Int_Brass'
    p.tube(br, [(0, -0.7, 0), (0, 0, 0)], 0.008, 0.008, 6)
    p.lathe(br, (0, -0.04, 0), [(0.06, 0.04), (0.055, 0.02), (0.012, 0)], 12)
    p.lathe(br, (0, -1.12, 0), [(0.002, 0), (0.022, 0.02), (0.012, 0.05), (0.06, 0.1), (0.075, 0.14), (0.05, 0.19), (0.018, 0.24),
                                (0.03, 0.29), (0.045, 0.33), (0.02, 0.38), (0.01, 0.44)], 14)
    for k in range(6):
        a = 2 * math.pi * k / 6
        c, s = math.cos(a), math.sin(a)
        p.tube(br, [(c * r, y, s * r) for r, y in ((0.05, -0.96), (0.14, -1.06), (0.27, -1.1), (0.39, -1.05), (0.42, -0.98))], 0.011, 0.009, 7, steps=3)
        p.tube(br, [(c * r, y, s * r) for r, y in ((0.03, -0.8), (0.1, -0.78), (0.15, -0.86), (0.12, -0.92))], 0.007, 0.004, 6, steps=3)
        p.lathe(br, (c * 0.42, -0.99, s * 0.42), [(0.008, 0), (0.045, 0.012), (0.048, 0.02), (0.016, 0.022), (0.018, 0.04)], 10)
        p.lathe('VC_Int_Linen', (c * 0.42, -0.955, s * 0.42), [(0.013, 0), (0.013, 0.07), (0.009, 0.075)], 8)
        p.lathe('VC_Int_Glow', (c * 0.42, -0.882, s * 0.42), [(0.004, 0), (0.011, 0.014), (0.007, 0.034), (0.001, 0.055)], 7)
    p.finish(60)

    p = Part('FloorLamp', 0.0)
    p.lathe(br, (0, 0, 0), [(0.16, 0), (0.165, 0.012), (0.12, 0.03), (0.04, 0.045), (0.018, 0.07), (0.014, 0.4), (0.028, 0.44), (0.014, 0.48),
                            (0.013, 0.95), (0.024, 0.98), (0.012, 1.01), (0.012, 1.36)], 14)
    p.lathe('VC_Int_Glow', (0, 1.3, 0), [(0.24, 0), (0.225, 0.05), (0.18, 0.15), (0.14, 0.23), (0.13, 0.28)], 20)
    p.lathe('VC_Int_Fabric', (0, 1.29, 0), [(0.243, 0), (0.246, 0.012), (0.236, 0.024)], 20)
    p.lathe('VC_Int_Fabric', (0, 1.568, 0), [(0.137, 0), (0.14, 0.01), (0.13, 0.018)], 20)
    p.finish(60)

    p = Part('Rug', 0.0)                                            # one sheet, UV 0..1, with a fringe
    n = 12
    grid = [[p.bm.verts.new(vc_mesh.B(-1.5 + 3 * i / n, 0.012 + 0.003 * math.sin(i * 1.7 + j), -1 + 2 * j / 8)) for i in range(n + 1)] for j in range(9)]
    faces = []
    for j in range(8):
        for i in range(n):
            f = p.bm.faces.new((grid[j][i], grid[j + 1][i], grid[j + 1][i + 1], grid[j][i + 1]))
            for loop, (a, b) in zip(f.loops, ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))):
                loop[p.uv].uv = (a / n, b / 8)
            f[p.preset] = 1
            f.normal_update()
            if f.normal.z < 0:
                f.normal_flip()
            faces.append(f)
    p._paint(faces, 'VC_Int_Rug')
    for i in range(50):
        z = -0.98 + i * 0.04
        for x, d in ((-1.5, -1), (1.5, 1)):
            p.box_c('VC_Int_Linen', (x + d * 0.03, 0.006, z), (0.06, 0.006, 0.012), yaw=p.rng.uniform(-14, 14), bevel=0)
    p.finish()

    p = Part('Mirror', WOOD_BEVEL)
    for x0, x1, y0, y1 in ((-0.42, -0.33, 0, 1.1), (0.33, 0.42, 0, 1.1), (-0.33, 0.33, 0, 0.09), (-0.33, 0.33, 1.01, 1.1)):
        p.box('VC_Int_Trim', x0, x1, y0, y1, 0.0, 0.035, bevel=0.01)
    for x0, x1, y0, y1 in ((-0.35, -0.33, 0.07, 1.03), (0.33, 0.35, 0.07, 1.03), (-0.35, 0.35, 0.07, 0.09), (-0.35, 0.35, 1.01, 1.03)):
        p.box(br, x0, x1, y0, y1, 0.03, 0.045, bevel=0.004)
    p.cushion('VC_Int_Trim', (0, 1.12, 0.02), (0.3, 0.09, 0.04), 0.018, 0.02, cuts=3)
    p.box('VC_Int_Mirror', -0.34, 0.34, 0.08, 1.02, 0.02, 0.03, bevel=0)
    p.finish()

    p = Part('PictureFrame', 0.006)
    for x0, x1, y0, y1 in ((-0.3, -0.24, 0, 0.42), (0.24, 0.3, 0, 0.42), (-0.24, 0.24, 0, 0.06), (-0.24, 0.24, 0.36, 0.42)):
        p.box(br, x0, x1, y0, y1, 0.0, 0.03, bevel=0.01)
    p.box('VC_Int_Linen', -0.245, 0.245, 0.055, 0.365, 0.005, 0.012, bevel=0)
    p.box('VC_Int_Soot', -0.19, 0.19, 0.1, 0.32, 0.012, 0.016, bevel=0)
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
        p.tube('VC_Creel_VineFlesh', pts, rng.uniform(0.05, 0.09), 0.012, 6, steps=2, lumps=0.16, flare=0.8)
    for i in range(6):
        p.tube('VC_Creel_VineFlesh', [(rng.uniform(-0.9, 0.9), 0.0, rng.uniform(-0.2, 0.6)),
                                       (rng.uniform(-0.5, 0.5), rng.uniform(1.0, 2.2), rng.uniform(0.0, 0.4)),
                                       (rng.uniform(-1.0, 1.0), 2.8, rng.uniform(-0.1, 0.3))], 0.11, 0.035, 7, steps=5, lumps=0.14, flare=1.0)
    for i in range(7):                                              # pods
        p.cushion('VC_Creel_VineFlesh', (rng.uniform(-0.6, 0.6), rng.uniform(0.3, 2.0), rng.uniform(0.0, 0.5)),
                  (0.16, 0.24, 0.16), 0.078, 0.01, roll=rng.uniform(-40, 40), cuts=3)
    p.finish(70)


def build_room_furniture():
    """Milestone 10 furniture for the bedroom and basement. Same pivot rule: back centre on the floor, front +Z."""
    wood, linen = 'VC_Int_Wood', 'VC_Int_Linen'
    p = Part('Bed', WOOD_BEVEL)
    for z, h in ((0.04, 1.3), (2.06, 0.76)):                        # posts
        for x in (-0.84, 0.84):
            p.lathe(wood, (x, 0, z), [(0.03, 0), (0.045, h * 0.05), (0.032, h * 0.12), (0.042, h * 0.3), (0.042, h * 0.6), (0.028, h * 0.68),
                                      (0.046, h * 0.74), (0.03, h * 0.8), (0.036, h * 0.88), (0.05, h * 0.93), (0.036, h * 0.98), (0.004, h * 1.01)], 12)
    p.box(wood, -0.82, 0.82, 0.35, 1.12, 0.02, 0.06)
    for i in range(3):
        p.box(wood, -0.76 + i * 0.52, -0.28 + i * 0.52, 0.5, 1.03, 0.06, 0.076, bevel=0.012)
    p.tube(wood, [(-0.82, 1.12, 0.04), (-0.45, 1.19, 0.04), (0, 1.26, 0.04), (0.45, 1.19, 0.04), (0.82, 1.12, 0.04)], 0.032, 0.032, 10, steps=3)
    p.box(wood, -0.82, 0.82, 0.25, 0.62, 2.04, 2.08)
    p.tube(wood, [(-0.82, 0.64, 2.06), (0, 0.69, 2.06), (0.82, 0.64, 2.06)], 0.028, 0.028, 10, steps=4)
    for x in (-0.82, 0.79):
        p.box(wood, x, x + 0.03, 0.18, 0.36, 0.06, 2.04)
    p.cushion(linen, (0, 0.45, 1.05), (1.56, 0.22, 1.92), 0.06, 0.01, sag=0.01)
    for x, r in ((-0.4, 3), (0.4, -4)):
        p.cushion(linen, (x, 0.625, 0.33), (0.64, 0.15, 0.4), 0.07, 0.035, roll=r, pitch=-7)
    # Blanket: a draped, rumpled sheet, pulled back at the pillows.
    n, m = 18, 16
    rows = []
    for j in range(m + 1):
        row = []
        for i in range(n + 1):
            u, v = i / n * 2 - 1, j / m
            x = u * 0.98
            over = max(0.0, abs(x) - 0.79)
            y = 0.585 + 0.012 * math.sin(i * 1.3 + j * 0.7) + 0.01 * math.sin(j * 1.9 + i * 0.4) - 0.0 * v
            if v < 0.12:
                y += 0.045 * math.sin(v / 0.12 * math.pi)           # folded edge
            if over > 0:
                y -= over * 1.75 + 0.02
                x = math.copysign(0.845 + 0.012 * math.sin(j * 1.7), x)
            row.append(p.bm.verts.new(vc_mesh.B(x, y, 0.64 + v * 1.36 + 0.03 * u)))
        rows.append(row)
    faces = []
    for j in range(m):
        for i in range(n):
            f = p.bm.faces.new((rows[j][i], rows[j + 1][i], rows[j + 1][i + 1], rows[j][i + 1]))
            for loop, (a, b) in zip(f.loops, ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))):
                loop[p.uv].uv = (a / n * 2.2, b / m * 1.5)
            f[p.preset] = 1
            f.normal_update()
            if f.normal.z < -0.01 or (abs(f.normal.z) <= 0.01 and f.normal.x * f.calc_center_median().x < 0):
                f.normal_flip()
            faces.append(f)
    p._paint(faces, 'VC_Int_Fabric')
    p.finish(60)

    p = Part('Wardrobe', WOOD_BEVEL)
    p.box(wood, -0.6, 0.6, 0.1, 2.05, 0.0, 0.58)
    p.box('VC_Int_Trim', -0.64, 0.64, 2.05, 2.15, -0.02, 0.62, bevel=0.02)
    p.box('VC_Int_Trim', -0.6, 0.6, 0.0, 0.1, 0.02, 0.56)
    for x0 in (-0.56, 0.02):
        p.box(wood, x0, x0 + 0.54, 0.2, 1.95, 0.58, 0.6)
        drawer_front(p, wood, False, x0 + 0.05, x0 + 0.49, 1.15, 1.87, 0.6)
        drawer_front(p, wood, False, x0 + 0.05, x0 + 0.49, 0.28, 1.08, 0.6)
    for x in (-0.05, 0.05):
        p.tube('VC_Int_Brass', [(x, 1.0, 0.6), (x, 1.02, 0.63), (x, 1.1, 0.63), (x, 1.12, 0.6)], 0.007, 0.007, 7, steps=2)
    p.finish()

    p = Part('Crate', 0.006)
    boards = 'VC_Int_Boards'
    p.box(boards, -0.27, 0.27, 0.02, 0.58, -0.27, 0.27, bevel=0)
    for i in range(4):                                              # slats on every side, gaps between
        y = 0.075 + i * 0.15
        for z in (-0.285, 0.285):
            p.box_c(boards, (p.rng.uniform(-0.004, 0.004), y, z), (0.6, 0.138, 0.024), roll=p.rng.uniform(-0.7, 0.7))
        for x in (-0.285, 0.285):
            p.box_c(boards, (x, y, 0), (0.024, 0.138, 0.55), pitch=p.rng.uniform(-0.7, 0.7))
        p.box_c(boards, (-0.225 + i * 0.15, 0.588, 0), (0.138, 0.024, 0.58), yaw=p.rng.uniform(-0.8, 0.8))
    for x in (-0.255, 0.255):
        for z in (-0.303, 0.303):
            p.box_c(wood, (x, 0.3, z), (0.07, 0.6, 0.018))
            for y in (0.07, 0.22, 0.37, 0.52):
                p.box_c('VC_Int_Metal', (x, y, z + math.copysign(0.01, z)), (0.013, 0.013, 0.006), bevel=0.002)
    for z in (-0.303, 0.303):
        p.box_c(wood, (0, 0.3, z), (0.06, 0.7, 0.014), roll=52)
    p.finish()

    p = Part('Shelf', 0.004)
    metal = 'VC_Int_Metal'
    for x in (-0.8, 0.765):
        for z in (0.0, 0.415):
            p.box(metal, x, x + 0.035, 0.0, 2.0, z, z + 0.035)
        p.box_c(metal, (x + 0.0175, 1.0, 0.225), (0.008, 1.2, 0.02), pitch=20)
    p.box_c(metal, (0, 1.0, 0.012), (0.02, 2.2, 0.006), roll=46)
    rng = random.Random(12)
    for y in (0.1, 0.6, 1.1, 1.6):
        p.box(boards, -0.8, 0.8, y, y + 0.03, 0.0, 0.45)
        x = -0.7
        while x < 0.55:
            w = rng.uniform(0.13, 0.3)
            h = rng.uniform(0.12, 0.34)
            kind = rng.random()
            top = y + 0.03
            if kind < 0.3:                                          # paint tins and jars
                r = min(w, 0.18) / 2
                for c in range(2 if w > 0.2 else 1):
                    cx = x + r + c * (r * 2.1)
                    hh = h * rng.uniform(0.45, 0.7)
                    p.lathe(metal if rng.random() < 0.6 else 'VC_Int_Mirror', (cx, top, 0.24), [(r * 0.92, 0), (r * 0.95, 0.006), (r * 0.93, hh * 0.9), (r, hh * 0.94), (r, hh), (r * 0.8, hh)], 12)
            elif kind < 0.55:                                       # stack of books
                yy = top
                for c in range(rng.randint(2, 5)):
                    t = rng.uniform(0.025, 0.05)
                    p.box_c(rng.choice((wood, 'VC_Int_Fabric', boards)), (x + w / 2, yy + t / 2, 0.22), (w, t, 0.2), yaw=rng.uniform(-12, 12))
                    yy += t
            elif kind < 0.85:                                       # lidded box
                d = rng.uniform(0.2, 0.33)
                p.box(boards, x, x + w, top, top + h * 0.8, 0.06, 0.06 + d)
                p.box(boards, x - 0.006, x + w + 0.006, top + h * 0.7, top + h * 0.83, 0.054, 0.066 + d)
            x += w + rng.uniform(0.03, 0.12)
    p.finish()

    p = Part('Furnace', 0.006)
    c = (0, 0, 0.55)
    p.lathe(metal, c, [(0.5, 0), (0.54, 0.02), (0.54, 0.08), (0.515, 0.1), (0.515, 0.7), (0.535, 0.71), (0.535, 0.77), (0.515, 0.78), (0.515, 1.45),
                       (0.54, 1.47), (0.54, 1.55), (0.5, 1.58), (0.34, 1.7), (0.18, 1.76), (0.14, 1.78)], 24)
    p.lathe(metal, (0, 1.73, 0.55), [(0.13, 0), (0.13, 0.5), (0.145, 0.51), (0.145, 0.55), (0.13, 0.56), (0.13, 1.5)], 14)
    for k in range(16):                                             # rivets
        a = 2 * math.pi * k / 16
        for y in (0.74, 1.51):
            p.cushion(metal, (math.cos(a) * 0.538, y, 0.55 + math.sin(a) * 0.538), (0.022, 0.022, 0.022), 0.01, 0, cuts=0)
    p.box('VC_Int_Soot', -0.24, 0.24, 0.23, 0.63, 1.0, 1.08, bevel=0.014)
    p.box('VC_Int_Ember', -0.17, 0.17, 0.3, 0.38, 1.06, 1.086, bevel=0)
    for i in range(6):
        p.box_c('VC_Int_Soot', (-0.14 + i * 0.056, 0.34, 1.088), (0.014, 0.09, 0.012))
    p.box(metal, -0.2, 0.2, 0.39, 0.59, 1.07, 1.1, bevel=0.01)
    p.tube('VC_Int_Brass', [(0.14, 0.46, 1.1), (0.14, 0.48, 1.135), (0.14, 0.53, 1.135), (0.14, 0.55, 1.1)], 0.01, 0.01, 8, steps=2)
    p.lathe('VC_Int_Brass', (0.3, 1.1, 0.98), [(0.05, 0), (0.05, 0.02)], 14)
    p.tube(metal, [(0.4, 1.2, 0.55), (0.9, 1.4, 0.4), (1.15, 2.1, 0.3), (1.2, 2.9, 0.25)], 0.08, 0.08, 12, steps=4)
    p.tube(metal, [(-0.4, 0.9, 0.55), (-0.9, 1.1, 0.35), (-1.0, 1.9, 0.25), (-1.0, 2.9, 0.2)], 0.07, 0.07, 12, steps=4)
    p.finish(45)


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

vc_mesh.export(OUT)

if preview:
    vc_mesh.preview.root = root
    vc_mesh.preview(os.path.join(preview, 'interior_kit.jpg'), {
        'VC_Int_Wallpaper': ('Plaster', (0.4, 0.42, 0.28)), 'VC_Int_Floor': ('Boards', (0.6, 0.4, 0.28)),
        'VC_Int_Wainscot': ('Panel', (0.5, 0.32, 0.22)), 'VC_Int_Trim': ('Wood', (0.38, 0.24, 0.17)),
        'VC_Int_Plaster': ('Plaster', (0.7, 0.7, 0.7)), 'VC_Int_Ceiling': ('Plaster', (0.7, 0.7, 0.7)),
        'VC_Int_Boards': ('Boards', (0.75, 0.65, 0.5)), 'VC_Int_Fabric': ('Fabric', (0.6, 0.13, 0.12)),
        'VC_Int_Wood': ('Wood', (0.6, 0.38, 0.26)), 'VC_Int_Brick': ('Brick', (0.9, 0.8, 0.75)),
        'VC_Int_Brass': ('Brass', (0.8, 0.75, 0.6)), 'VC_Int_Rug': ('Rug', (0.9, 0.9, 0.9)),
        'VC_Int_Linen': ('Linen', (0.9, 0.85, 0.72)), 'VC_Int_Metal': ('Metal', (0.4, 0.4, 0.42)),
        'VC_Creel_VineFlesh': ('Flesh', (0.6, 0.3, 0.3))},
        only=('Sofa', 'Armchair', 'CoffeeTable', 'SideTable', 'Fireplace', 'DiningTable', 'DiningChair', 'Chandelier', 'FloorLamp', 'Rug',
              'Mirror', 'PictureFrame', 'Bed', 'Crate', 'Shelf', 'Furnace', 'VineMass', 'Wall_Window', 'Wall_Door', 'DoorLeaf', 'Wardrobe'))
