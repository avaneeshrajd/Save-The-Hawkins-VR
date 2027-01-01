"""Generates original low-poly set dressing for the Hawkins street.

Usage:
  Blender --background --factory-startup --python Tools/Blender/hawkins_dressing.py -- <project root> [preview dir]

Writes Assets/VecnaCurse/Environments/Hawkins/Dressing.fbx with one mesh per prop:
Sedan, Bicycle, TelephonePole, RoadBarrier, FlasherLamp, LeafCluster.
Every mesh stands on y = 0 with its base centred on the origin.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vc_mesh  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:]
root = args[0]
preview = args[1] if len(args) > 1 else None
OUT = os.path.join(root, 'Assets/VecnaCurse/Environments/Hawkins/Dressing.fbx')


def material(name, colour):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*colour, 1)
    return mat


def new_object(name, materials):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    for m in materials:
        mesh.materials.append(m)
    return obj


def add_box(bm, centre, size, slot):
    result = bmesh.ops.create_cube(bm, size=1.0)
    verts = result['verts']
    bmesh.ops.scale(bm, vec=Vector(size), verts=verts)
    bmesh.ops.translate(bm, vec=Vector(centre), verts=verts)
    for f in {f for v in verts for f in v.link_faces}:
        f.material_index = slot
    return verts


def add_tube(bm, start, end, radius, sides, slot, cap=False):
    start, end = Vector(start), Vector(end)
    rotation = (end - start).normalized().to_track_quat('Z', 'Y')
    rings = []
    for centre in (start, end):
        rings.append([bm.verts.new(centre + rotation @ Vector((math.cos(2 * math.pi * i / sides) * radius,
                                                                 math.sin(2 * math.pi * i / sides) * radius, 0)))
                      for i in range(sides)])
    for i in range(sides):
        j = (i + 1) % sides
        f = bm.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
        f.material_index = slot
        f.smooth = True
    if cap:
        for ring, flip in ((rings[0], True), (rings[1], False)):
            f = bm.faces.new(list(reversed(ring)) if flip else ring)
            f.material_index = slot


def add_wheel(bm, centre, radius, width, sides, slot):
    """A capped cylinder whose axis runs along X."""
    centre = Vector(centre)
    add_tube(bm, centre - Vector((width / 2, 0, 0)), centre + Vector((width / 2, 0, 0)), radius, sides, slot, cap=True)


def add_ring(bm, centre, radius, thickness, segments, slot):
    """A thin hoop in the YZ plane, built from short tubes."""
    centre = Vector(centre)
    points = [centre + Vector((0, math.cos(2 * math.pi * i / segments) * radius, math.sin(2 * math.pi * i / segments) * radius))
              for i in range(segments)]
    for i in range(segments):
        add_tube(bm, points[i], points[(i + 1) % segments], thickness, 3, slot)


def finish(obj, bm):
    bm.normal_update()
    uv = bm.loops.layers.uv.new('UVMap')
    for f in bm.faces:
        ax = max(range(3), key=lambda i: abs(f.normal[i]))
        for loop in f.loops:
            c = loop.vert.co
            loop[uv].uv = (c.x, c.y) if ax == 2 else (c.y, c.z) if ax == 0 else (c.x, c.z)
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    obj.data.calc_loop_triangles()
    print(obj.name, len(obj.data.loop_triangles), 'triangles, size', [round(v, 2) for v in obj.dimensions])


def build_sedan():
    paint = material('VC_CarPaint', (0.35, 0.08, 0.06))
    glass = material('VC_CarGlass', (0.02, 0.03, 0.04))
    rubber = material('VC_CarRubber', (0.02, 0.02, 0.02))
    chrome = material('VC_CarTrim', (0.45, 0.45, 0.45))
    obj = new_object('Sedan', [paint, glass, rubber, chrome])
    bm = bmesh.new()
    # Boxy 1980s sedan, length along Y.
    add_box(bm, (0, 0, 0.62), (1.76, 4.7, 0.62), 0)
    cabin = add_box(bm, (0, -0.15, 1.15), (1.6, 2.5, 0.48), 1)
    for v in cabin:  # Narrow the roof and slope the screens.
        if v.co.z > 1.2:
            v.co.x *= 0.86
            v.co.y = v.co.y * 0.72 - 0.05
    add_box(bm, (0, -0.15, 1.4), (1.38, 1.8, 0.04), 0)  # Roof skin.
    add_box(bm, (0, 2.38, 0.5), (1.8, 0.1, 0.16), 3)  # Front bumper.
    add_box(bm, (0, -2.38, 0.5), (1.8, 0.1, 0.16), 3)  # Rear bumper.
    for x in (-0.82, 0.82):
        for y in (-1.45, 1.45):
            add_wheel(bm, (x, y, 0.33), 0.33, 0.22, 8, 2)
    finish(obj, bm)


def build_bicycle():
    frame = material('VC_BikeFrame', (0.08, 0.18, 0.32))
    rubber = material('VC_CarRubber', (0.02, 0.02, 0.02))
    obj = new_object('Bicycle', [frame, rubber])
    bm = bmesh.new()
    rear, front = Vector((0, -0.52, 0.34)), Vector((0, 0.55, 0.34))
    add_ring(bm, rear, 0.33, 0.02, 14, 1)
    add_ring(bm, front, 0.33, 0.02, 14, 1)
    seat, head, crank = Vector((0, -0.22, 0.9)), Vector((0, 0.42, 0.92)), Vector((0, 0.0, 0.32))
    for a, b in ((rear, seat), (seat, head), (head, crank), (crank, seat), (rear, crank), (head, front)):
        add_tube(bm, a, b, 0.018, 4, 0)
    add_tube(bm, head, head + Vector((0, -0.02, 0.14)), 0.016, 4, 0)
    add_tube(bm, head + Vector((-0.27, -0.04, 0.14)), head + Vector((0.27, -0.04, 0.14)), 0.014, 4, 0)  # Handlebar.
    add_box(bm, seat + Vector((0, -0.02, 0.06)), (0.12, 0.26, 0.05), 0)
    finish(obj, bm)


def build_telephone_pole():
    wood, glaze, steel = 'VC_PoleWood', 'VC_Insulator', 'VC_PoleWood'
    p = vc_mesh.Part('TelephonePole', bevel=0.008)
    p.tube(wood, [(0, -0.1, 0), (0.02, 3, 0.01), (-0.01, 6, -0.01), (0, 9.0, 0)], 0.15, 0.11, 12, steps=2, lumps=0.03)
    p.box_c(wood, (0, 8.6, 0.0), (2.2, 0.12, 0.11))                     # crossbar across X; wires run along Z
    for x in (-1, 1):
        p.box_c(wood, (x * 0.35, 8.36, 0.07), (0.78, 0.045, 0.02), roll=x * 33)
    for x in (-0.95, 0.0, 0.95):
        p.lathe(glaze, (x, 8.64, 0), [(0.02, 0), (0.02, 0.03), (0.05, 0.035), (0.05, 0.06), (0.03, 0.075), (0.042, 0.085), (0.04, 0.12), (0.022, 0.15)], 10)
    for k in range(9):                                                  # climbing steps
        side = -1 if k % 2 else 1
        y = 2.6 + k * 0.5
        p.tube(steel, [(side * 0.1, y, 0), (side * 0.26, y + 0.005, 0), (side * 0.265, y + 0.035, 0)], 0.009, 0.009, 5)
    p.finish()


def build_road_barrier():
    """Two-rail wooden barricade with slanted red bands, on splayed A legs."""
    white, red = 'VC_BarrierWhite', 'VC_BarrierRed'
    p = vc_mesh.Part('RoadBarrier', bevel=0.006)
    p.slot(white)
    p.slot(red)
    for x in (-1.0, 1.0):
        for z in (-1, 1):
            p.box_c(white, (x, 0.5, z * 0.15), (0.085, 1.06, 0.035), pitch=-z * 16)
        p.box_c(white, (x, 0.3, 0), (0.06, 0.07, 0.4))
        for y in (0.55, 0.85):                                          # bolts
            p.lathe(white, (x, y, 0.0), [(0.012, -0.012), (0.012, 0.012)], 6)
    bands, half, slant = 8, 1.3, 0.09
    for y, h in ((0.57, 0.19), (0.87, 0.19)):
        front, back = [], []
        for k in range(bands + 1):
            x = -half + 2 * half * k / bands
            s0 = 0 if k in (0, bands) else slant
            for z, store in ((0.055, front), (0.03, back)):
                store.append((p.bm.verts.new(vc_mesh.B(x - s0, y - h / 2, z)), p.bm.verts.new(vc_mesh.B(x + s0, y + h / 2, z))))
        for k in range(bands):
            mat = red if k % 2 else white
            (a0, a1), (b0, b1), (c0, c1), (d0, d1) = front[k], front[k + 1], back[k], back[k + 1]
            faces = [p.bm.faces.new(q) for q in ((a0, b0, b1, a1), (d0, c0, c1, d1), (a1, b1, d1, c1), (b0, a0, c0, d0))]
            if k == 0:
                faces.append(p.bm.faces.new((c0, a0, a1, c1)))
            if k == bands - 1:
                faces.append(p.bm.faces.new((b0, d0, d1, b1)))
            p._paint(faces, mat)
    bmesh.ops.recalc_face_normals(p.bm, faces=list(p.bm.faces))
    p.finish()


def build_flasher_lamp():
    housing = material('VC_FlasherHousing', (0.05, 0.05, 0.05))
    lens = material('VC_FlasherLens', (0.9, 0.05, 0.03))
    obj = new_object('FlasherLamp', [housing, lens])
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.04), (0.14, 0.1, 0.08), 0)
    add_tube(bm, (0, -0.06, 0.15), (0, 0.06, 0.15), 0.08, 8, 1, cap=True)
    finish(obj, bm)


def build_leaf_cluster():
    leaf = material('VC_DeadLeaves', (0.3, 0.15, 0.05))
    obj = new_object('LeafCluster', [leaf])
    bm = bmesh.new()
    rng = random.Random(11)
    for _ in range(36):
        angle, distance = rng.uniform(0, 2 * math.pi), 1.1 * math.sqrt(rng.random())
        centre = Vector((math.cos(angle) * distance, math.sin(angle) * distance, rng.uniform(0.012, 0.03)))
        spin = rng.uniform(0, 2 * math.pi)
        size = rng.uniform(0.05, 0.09)
        corners = [centre + Matrix.Rotation(spin + k * 2.1, 3, 'Z') @ Vector((size, 0, 0)) for k in range(3)]
        f = bm.faces.new([bm.verts.new(c) for c in corners])
        f.material_index = 0
    finish(obj, bm)


bpy.ops.wm.read_factory_settings(use_empty=True)
build_sedan()
build_bicycle()
build_telephone_pole()
build_road_barrier()
build_flasher_lamp()
build_leaf_cluster()

vc_mesh.export(OUT)

if preview:
    vc_mesh.preview.root = root
    vc_mesh.preview(os.path.join(preview, 'dressing.jpg'), {
        'VC_BarrierWhite': ('PaintWood', (1, 1, 0.96)), 'VC_BarrierRed': ('PaintWood', (0.85, 0.12, 0.1)),
        'VC_PoleWood': ('Bark', (0.45, 0.34, 0.25))}, columns=3)
