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
    wood = material('VC_PoleWood', (0.16, 0.11, 0.07))
    porcelain = material('VC_Insulator', (0.5, 0.5, 0.48))
    obj = new_object('TelephonePole', [wood, porcelain])
    bm = bmesh.new()
    add_tube(bm, (0, 0, 0), (0, 0, 9.0), 0.13, 6, 0, cap=True)
    add_box(bm, (0, 0, 8.6), (2.2, 0.12, 0.12), 0)  # Crossbar across X; wires run along Y.
    for x in (-0.95, 0.0, 0.95):
        add_box(bm, (x, 0, 8.72), (0.07, 0.07, 0.14), 1)
    finish(obj, bm)


def build_road_barrier():
    white = material('VC_BarrierWhite', (0.75, 0.75, 0.72))
    red = material('VC_BarrierRed', (0.6, 0.06, 0.05))
    obj = new_object('RoadBarrier', [white, red])
    bm = bmesh.new()
    for x in (-1.1, 1.1):
        for y in (-0.25, 0.25):
            add_box(bm, (x, y * 0.5, 0.5), (0.06, 0.06, 1.0), 0)
    for index, z in enumerate((0.55, 0.85)):
        for segment in range(4):
            x = -0.975 + segment * 0.65
            add_box(bm, (x, 0, z), (0.65, 0.04, 0.18), 1 if (segment + index) % 2 == 0 else 0)
    finish(obj, bm)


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
    scene.render.resolution_x, scene.render.resolution_y = 900, 450
    scene.render.image_settings.file_format = 'PNG'
    x = 0.0
    for name in ('Sedan', 'Bicycle', 'RoadBarrier', 'TelephonePole', 'FlasherLamp', 'LeafCluster'):
        o = bpy.data.objects[name]
        o.location.x = x
        x += max(o.dimensions.x, 1.0) + 1.5
    cam = bpy.data.objects.new('preview', bpy.data.cameras.new('preview'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    centre = Vector((x / 2 - 1, 0, 2))
    cam.location = centre + Vector((4, -16, 5))
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(preview, 'dressing.png')
    bpy.ops.render.render(write_still=True)
