"""Bathroom fittings for the Creel House upper floor.

Usage:
  Blender --background --factory-startup --python Tools/Blender/creel_bathroom.py -- <project root> [preview dir]

Writes Assets/VecnaCurse/Environments/CreelHouse/CreelBathroom.fbx: Tub, Sink, Toilet. Base centre on the floor at the
origin; the sink and toilet face +Z. Sizes match the colliders in VecnaCurseUpperFloorBuilder.
"""
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vc_mesh  # noqa: E402
from vc_mesh import Part  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:]
root = args[0]
OUT = os.path.join(root, 'Assets/VecnaCurse/Environments/CreelHouse/CreelBathroom.fbx')
EN, IRON, CHROME, WATER = 'VC_Enamel', 'VC_CastIron', 'VC_Chrome', 'VC_TubWater'
Part.colours = {EN: (0.8, 0.78, 0.72), IRON: (0.1, 0.1, 0.1), CHROME: (0.6, 0.6, 0.62), WATER: (0.08, 0.06, 0.04),
                'VC_ToiletSeat': (0.25, 0.15, 0.08), 'VC_ToiletTank': (0.26, 0.16, 0.09)}


def cross_tap(p, x, y, z, height=0.05):
    p.lathe(CHROME, (x, y, z), [(0.018, 0), (0.018, 0.01), (0.009, 0.014), (0.009, height - 0.01), (0.014, height), (0.006, height + 0.008)], 10)
    for a in (0, 90):
        dx, dz = math.cos(math.radians(a)) * 0.03, math.sin(math.radians(a)) * 0.03
        p.tube(CHROME, [(x - dx, y + height - 0.006, z - dz), (x + dx, y + height - 0.006, z + dz)], 0.006, 0.006, 6)


bpy.ops.wm.read_factory_settings(use_empty=True)

p = Part('Tub')
p.oval(EN, (0, 0, 0), [(0.5, 0.115, 0.19), (0.58, 0.13, 0.235), (0.66, 0.2, 0.275), (0.715, 0.34, 0.305), (0.745, 0.52, 0.32), (0.76, 0.655, 0.33),
                       (0.785, 0.672, 0.35), (0.8, 0.69, 0.362), (0.797, 0.71, 0.36), (0.775, 0.722, 0.345), (0.75, 0.715, 0.322), (0.735, 0.69, 0.308),
                       (0.72, 0.5, 0.295), (0.68, 0.32, 0.272), (0.6, 0.2, 0.225), (0.45, 0.165, 0.15), (0.05, 0.16, 0.03)], 36, 2.3)
p.oval(WATER, (0, 0, 0), [(0.7, 0.395, 0.282), (0.02, 0.397, 0.01)], 36, 2.3, cap0=False)
for x in (-1, 1):
    for z in (-1, 1):
        p.tube(IRON, [(x * 0.52, 0.24, z * 0.235), (x * 0.6, 0.17, z * 0.285), (x * 0.57, 0.08, z * 0.27), (x * 0.62, 0.03, z * 0.3)], 0.045, 0.026, 9, steps=4)
        for t in (-0.5, 0, 0.5):
            a = math.atan2(z, x) + t
            p.tube(IRON, [(x * 0.62, 0.032, z * 0.3), (x * 0.62 + math.cos(a) * 0.045, 0.028, z * 0.3 + math.sin(a) * 0.045),
                          (x * 0.62 + math.cos(a) * 0.065, 0.004, z * 0.3 + math.sin(a) * 0.065)], 0.016, 0.006, 6, steps=2)
for z in (-0.09, 0.09):
    p.tube(CHROME, [(0.84, 0.0, z), (0.84, 0.6, z), (0.83, 0.82, z), (0.76, 0.84, z)], 0.013, 0.013, 9, steps=3)
    cross_tap(p, 0.83, 0.83, z)
p.tube(CHROME, [(0.8, 0.83, -0.09), (0.78, 0.84, 0.0), (0.8, 0.83, 0.09)], 0.015, 0.015, 9, steps=3)
p.tube(CHROME, [(0.78, 0.84, 0), (0.7, 0.85, 0), (0.65, 0.82, 0), (0.645, 0.77, 0)], 0.018, 0.016, 10, steps=3)
p.finish(50)

p = Part('Sink', 0.01)
p.lathe(EN, (0, 0, -0.03), [(0.15, 0), (0.155, 0.03), (0.13, 0.05), (0.1, 0.09), (0.078, 0.2), (0.072, 0.4), (0.08, 0.58), (0.11, 0.68), (0.15, 0.74)], 20)
p.oval(EN, (0, 0, 0.0), [(0.14, 0.72, 0.1, -0.02), (0.22, 0.75, 0.15, -0.01), (0.26, 0.79, 0.19), (0.275, 0.825, 0.208), (0.275, 0.85, 0.21), (0.265, 0.862, 0.2),
                         (0.215, 0.86, 0.14, 0.03), (0.2, 0.845, 0.125, 0.03), (0.17, 0.79, 0.1, 0.03), (0.1, 0.755, 0.06, 0.03), (0.02, 0.75, 0.012, 0.03)], 32, 3.0)
p.box(EN, -0.27, 0.27, 0.84, 0.95, -0.21, -0.185, bevel=0.01)
p.lathe(CHROME, (0, 0.751, 0.03), [(0.024, 0), (0.022, 0.004), (0.004, 0.003)], 12)
for x in (-0.11, 0.11):
    cross_tap(p, x, 0.858, -0.145)
p.tube(CHROME, [(0, 0.855, -0.145), (0, 0.93, -0.145), (0, 0.955, -0.1), (0, 0.93, -0.055)], 0.013, 0.01, 10, steps=4)
p.finish(50)

p = Part('Toilet', 0.008)
p.oval(EN, (0, 0, 0), [(0.13, 0, 0.2), (0.13, 0.025, 0.2), (0.105, 0.05, 0.17), (0.095, 0.13, 0.15), (0.11, 0.2, 0.17, 0.02), (0.155, 0.29, 0.215, 0.05),
                       (0.18, 0.37, 0.235, 0.06), (0.185, 0.395, 0.24, 0.06), (0.175, 0.402, 0.23, 0.06), (0.135, 0.395, 0.18, 0.07), (0.12, 0.32, 0.15, 0.07), (0.05, 0.22, 0.06, 0.05), (0.01, 0.215, 0.01, 0.05)], 28, 2.1)
p.oval('VC_ToiletSeat', (0, 0, 0), [(0.128, 0.404, 0.172, 0.07), (0.185, 0.404, 0.24, 0.06), (0.192, 0.416, 0.247, 0.06), (0.182, 0.428, 0.236, 0.06), (0.135, 0.427, 0.178, 0.07), (0.128, 0.416, 0.172, 0.07)],
       28, 2.1, cap0=False, cap1=False)
p.cushion('VC_ToiletSeat', (0, 0.62, -0.205), (0.36, 0.42, 0.022), 0.01, 0.0, pitch=8, cuts=4)   # raised lid
p.box('VC_ToiletTank', -0.21, 0.21, 1.63, 1.86, -0.33, -0.15, bevel=0.01)
p.box('VC_ToiletTank', -0.225, 0.225, 1.86, 1.885, -0.335, -0.135, bevel=0.008)
for x in (-0.15, 0.15):
    p.box(IRON, x - 0.015, x + 0.015, 1.5, 1.63, -0.33, -0.315)
    p.box_c(IRON, (x, 1.57, -0.24), (0.014, 0.014, 0.2), pitch=-32)
p.tube(CHROME, [(0, 1.63, -0.24), (0, 1.0, -0.24), (0, 0.45, -0.24), (0, 0.33, -0.22), (0, 0.3, -0.14)], 0.018, 0.018, 10, steps=3)
p.tube(CHROME, [(0.17, 1.84, -0.14), (0.2, 1.84, -0.1), (0.205, 1.5, -0.1), (0.2, 1.15, -0.1)], 0.003, 0.003, 5, steps=2)
p.lathe('VC_ToiletSeat', (0.2, 1.05, -0.1), [(0.006, 0.1), (0.014, 0.08), (0.016, 0.03), (0.008, 0)], 10)
p.finish(50)

vc_mesh.export(OUT)
if len(args) > 1:
    vc_mesh.preview.root = root
    vc_mesh.preview(os.path.join(args[1], 'bathroom.jpg'), {EN: ('Ceramic', (1, 1, 0.96)), IRON: ('Metal', (0.25, 0.24, 0.23)),
                    'VC_ToiletSeat': ('Wood', (0.6, 0.42, 0.3)), 'VC_ToiletTank': ('Wood', (0.6, 0.42, 0.3))}, columns=3, size=(1800, 700))
