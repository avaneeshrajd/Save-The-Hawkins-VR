"""Generates original Creel House grounds props and facade vines.

Usage:
  Blender --background --factory-startup --python Tools/Blender/creel_grounds.py -- <project root> [preview dir]

Reads Assets/VecnaCurse/Environments/CreelHouse/CreelHouse.fbx so the vines hug the real facade,
and writes Assets/VecnaCurse/Environments/CreelHouse/CreelGrounds.fbx with:
  FenceSegment (2.5 m along +X), FencePillar, Shrub_0..2, GrassClump, DebrisPlank, DebrisRock
  CreelHouse_Vines, in the same space as the CreelHouse model, so it lines up at identity.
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
HOUSE = os.path.join(root, 'Assets/VecnaCurse/Environments/CreelHouse/CreelHouse.fbx')
OUT = os.path.join(root, 'Assets/VecnaCurse/Environments/CreelHouse/CreelGrounds.fbx')
VINE_COUNT = 26
MAX_FACADE_JUMP = 0.6


def material(name, colour):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*colour, 1)
    return mat


def new_object(name, materials):
    obj = bpy.data.objects.new(name, bpy.data.meshes.new(name))
    bpy.context.scene.collection.objects.link(obj)
    for m in materials:
        obj.data.materials.append(m)
    return obj


def add_box(bm, centre, size, slot=0):
    verts = bmesh.ops.create_cube(bm, size=1.0)['verts']
    bmesh.ops.scale(bm, vec=Vector(size), verts=verts)
    bmesh.ops.translate(bm, vec=Vector(centre), verts=verts)
    for f in {f for v in verts for f in v.link_faces}:
        f.material_index = slot


def add_path_tube(bm, points, radius_start, radius_end, sides, slot=0):
    """Tapered tube along a polyline, with rings turned to follow the path."""
    rings = []
    for i, p in enumerate(points):
        ahead = points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]
        rotation = ahead.normalized().to_track_quat('Z', 'Y')
        r = radius_start + (radius_end - radius_start) * i / max(1, len(points) - 1)
        rings.append([bm.verts.new(p + rotation @ Vector((math.cos(2 * math.pi * k / sides) * r,
                                                          math.sin(2 * math.pi * k / sides) * r, 0)))
                      for k in range(sides)])
    for a, b in zip(rings, rings[1:]):
        for k in range(sides):
            f = bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
            f.material_index = slot
            f.smooth = True


def finish(obj, bm):
    bm.normal_update()
    bm.normal_update()
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:                                              # box-mapped, one metre per UV unit
        ax = max(range(3), key=lambda i: abs(f.normal[i]))
        for loop in f.loops:
            c = loop.vert.co
            loop[uv].uv = (c.x, c.y) if ax == 2 else (c.y, c.z) if ax == 0 else (c.x, c.z)
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    obj.data.calc_loop_triangles()
    print(obj.name, len(obj.data.loop_triangles), 'triangles, size', [round(v, 2) for v in obj.dimensions])


def build_fence():
    iron = material('VC_Iron', (0.03, 0.03, 0.03))
    obj = new_object('FenceSegment', [iron])
    bm = bmesh.new()
    length, height = 2.5, 1.8
    for z in (0.25, 1.45):
        add_box(bm, (length / 2, 0, z), (length, 0.04, 0.05))
    bars = 10
    for i in range(bars):
        x = (i + 0.5) * length / bars
        add_box(bm, (x, 0, height / 2), (0.025, 0.025, height))
        # Spear tip.
        tip = bm.verts.new((x, 0, height + 0.16))
        base = [bm.verts.new((x + dx, dy, height)) for dx, dy in ((-0.035, -0.035), (0.035, -0.035), (0.035, 0.035), (-0.035, 0.035))]
        for k in range(4):
            bm.faces.new((base[k], base[(k + 1) % 4], tip))
    finish(obj, bm)

    stone = material('VC_PillarStone', (0.2, 0.19, 0.18))
    pillar = new_object('FencePillar', [stone])
    bm = bmesh.new()
    add_box(bm, (0, 0, 1.1), (0.5, 0.5, 2.2))
    add_box(bm, (0, 0, 2.27), (0.62, 0.62, 0.14))
    finish(pillar, bm)


def branch(bm, start, direction, length, radius, depth, rng):
    end = start + direction * length
    add_path_tube(bm, [start, end], radius, radius * 0.6, 3)
    if depth == 0:
        return
    for _ in range(3):
        twist = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(0.2, 0.9)))
        branch(bm, end, (direction + twist).normalized(), length * rng.uniform(0.55, 0.8), radius * 0.6, depth - 1, rng)


def build_vegetation():
    twig = material('VC_ShrubTwig', (0.08, 0.06, 0.045))
    for index, seed in enumerate((3, 14, 29)):
        rng = random.Random(seed)
        obj = new_object(f'Shrub_{index}', [twig])
        bm = bmesh.new()
        for _ in range(4):
            d = Vector((rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), 1)).normalized()
            branch(bm, Vector((rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15), 0)), d, rng.uniform(0.35, 0.5), 0.03, 2, rng)
        finish(obj, bm)

    grass = material('VC_DryGrass', (0.32, 0.27, 0.15))
    obj = new_object('GrassClump', [grass])
    bm = bmesh.new()
    rng = random.Random(8)
    for _ in range(18):
        angle = rng.uniform(0, 2 * math.pi)
        base = Vector((math.cos(angle), math.sin(angle), 0)) * rng.uniform(0, 0.18)
        lean = Vector((math.cos(angle) * rng.uniform(0.1, 0.3), math.sin(angle) * rng.uniform(0.1, 0.3), rng.uniform(0.45, 0.8)))
        side = Vector((-math.sin(angle), math.cos(angle), 0)) * 0.025
        # Two faces with their own vertices, so the blade shows from both sides without a two-sided shader.
        for corners in ((base - side, base + side, base + lean), (base + side, base - side, base + lean)):
            bm.faces.new([bm.verts.new(c) for c in corners])
    finish(obj, bm)


def build_debris():
    wood = material('VC_RottenWood', (0.12, 0.08, 0.05))
    obj = new_object('DebrisPlank', [wood])
    bm = bmesh.new()
    add_box(bm, (0, 0, 0), (1.1, 0.18, 0.04))
    finish(obj, bm)

    rock = material('VC_DebrisRock', (0.14, 0.12, 0.12))
    obj = new_object('DebrisRock', [rock])
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.3)
    rng = random.Random(5)
    for v in bm.verts:
        v.co *= rng.uniform(0.7, 1.15)
    finish(obj, bm)


def build_vines():
    """Vines climb the facade by ray casting against the reduced house, then grow tendrils over the lawn."""
    bpy.ops.import_scene.fbx(filepath=HOUSE)
    house = bpy.data.objects['CreelHouse_LOD0']
    imported = [o for o in bpy.context.scene.objects if o.name.startswith('CreelHouse')]
    depsgraph = bpy.context.evaluated_depsgraph_get()
    scene = bpy.context.scene

    flesh = material('VC_VineFlesh', (0.14, 0.03, 0.035))
    obj = new_object('CreelHouse_Vines', [flesh])
    bm = bmesh.new()
    rng = random.Random(1986)

    def facade_hit(y, z):
        # Under the porch roof, start between the rail and the wall so the rail does not catch the ray.
        under_porch = 1.75 < z < 4.55 and abs(y) < 6.1
        origin_x = 3.7 if under_porch else 14
        hit, location, normal, *_ = scene.ray_cast(depsgraph, Vector((origin_x, y, z)), Vector((-1, 0, 0)))
        return (location, normal) if hit else (None, None)

    climbed = 0
    for _ in range(VINE_COUNT * 3):
        if climbed == VINE_COUNT:
            break
        y = rng.uniform(-6.3, 6.3)
        z = rng.choice((0.05, 1.75, 1.75, 4.9))  # Ground, porch deck, or above the porch roof.
        points, last_x = [], None
        top = z + rng.uniform(2.0, 5.5)
        while z < top:
            location, normal = facade_hit(y, z)
            if location is None or (last_x is not None and abs(location.x - last_x) > MAX_FACADE_JUMP):
                break
            points.append(location + normal * 0.05)
            last_x = location.x
            z += 0.3
            y += rng.uniform(-0.18, 0.18)
        if len(points) >= 5:
            add_path_tube(bm, points, rng.uniform(0.05, 0.07), 0.012, 4)
            climbed += 1

    # Ground tendrils spreading from the porch toward the gate.
    for _ in range(12):
        start = Vector((rng.uniform(4.3, 7.5), rng.uniform(-6.5, 6.5), 0.03))
        heading = rng.uniform(-0.7, 0.7)
        points = [start]
        for step in range(rng.randint(10, 22)):
            heading += rng.uniform(-0.35, 0.35)
            points.append(points[-1] + Vector((math.cos(heading), math.sin(heading), 0)) * 0.45)
        add_path_tube(bm, points, 0.06, 0.015, 4)

    finish(obj, bm)
    print('vines climbed', climbed)
    for o in imported:
        bpy.data.objects.remove(o)


bpy.ops.wm.read_factory_settings(use_empty=True)
build_fence()
build_vegetation()
build_debris()
build_vines()

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(
    filepath=OUT, use_selection=True, object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
    axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
    use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP', embed_textures=False)

if preview:
    bpy.ops.import_scene.fbx(filepath=HOUSE)
    for o in list(bpy.context.scene.objects):
        if o.name.startswith('CreelHouse_LOD') and o.name != 'CreelHouse_LOD0':
            bpy.data.objects.remove(o)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x, scene.render.resolution_y = 900, 600
    scene.render.image_settings.file_format = 'PNG'
    for name in ('FenceSegment', 'FencePillar', 'Shrub_0', 'Shrub_1', 'Shrub_2', 'GrassClump', 'DebrisPlank', 'DebrisRock'):
        bpy.data.objects[name].location = (10, (list(bpy.data.objects).index(bpy.data.objects[name]) - 4) * 1.6, 0)
    cam = bpy.data.objects.new('preview', bpy.data.cameras.new('preview'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    centre = Vector((3, 0, 4))
    cam.location = centre + Vector((20, -9, 4))
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(preview, 'grounds.png')
    bpy.ops.render.render(write_still=True)
