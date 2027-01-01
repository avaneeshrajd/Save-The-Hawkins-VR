"""Shared modelling kit for the Chapter 1 generators (creel_interior, creel_bathroom, vecna_realms, hawkins_dressing).

A Part is one exported mesh. All methods take Unity axes (x right, y up, z forward) in metres.
Compared with plain boxes, parts get bevelled edges, weighted normals, rounded cushions, lathe-turned legs,
smooth organic tubes and UVs with the grain running along each piece.
"""
import math
import random

import bmesh
import bpy
from mathutils import Euler, Vector


def B(x, y, z):
    """Unity (x, y up, z) to Blender (x, y, z up)."""
    return Vector((x, z, y))


def smooth_path(points, steps):
    """Catmull-Rom curve through the points, with `steps` pieces per span."""
    if steps <= 1 or len(points) < 3:
        return [Vector(p) for p in points]
    p = [Vector(q) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1], p[i], p[i + 1], p[i + 2]
        for s in range(steps):
            t = s / steps
            out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out.append(p[-2])
    return out


class Part:
    """One module: a bmesh plus the materials it uses, added on first use."""
    colours = {}      # material name -> preview colour
    uv_scale = {}     # material name -> metres per UV unit (default 1)
    tris = 0

    def __init__(self, name, bevel=0.0):
        self.name = name
        self.bm = bmesh.new()
        self.mats = []
        self.bevel = bevel
        self.uv = self.bm.loops.layers.uv.new('UVMap')
        self.preset = self.bm.faces.layers.int.new('preset')   # 1: UVs already set
        self.grain = self.bm.faces.layers.int.new('grain')     # Blender axis the grain follows, plus one
        self.shift = self.bm.faces.layers.float.new('shift')
        self.rng = random.Random(name)

    def slot(self, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        return self.mats.index(mat)

    def _paint(self, faces, mat, grain=0, recalc=False):
        index, shift = self.slot(mat), self.rng.random()
        for f in faces:
            f.material_index = index
            f[self.grain] = grain
            f[self.shift] = shift
        if recalc:
            bmesh.ops.recalc_face_normals(self.bm, faces=faces)

    # ---- Boxes ----

    def box_c(self, mat, centre, size, yaw=0.0, pitch=0.0, roll=0.0, bevel=None, taper=None):
        """Box from centre and size, turned by yaw (about Y), pitch (X), roll (Z). taper: scale of the top end."""
        if min(size) < 1e-4:
            return
        verts = bmesh.ops.create_cube(self.bm, size=1.0)['verts']
        if taper:
            for v in verts:
                if v.co.z > 0:
                    v.co.x *= taper
                    v.co.y *= taper
        bmesh.ops.scale(self.bm, vec=Vector((size[0], size[2], size[1])), verts=verts)
        width = min(self.bevel if bevel is None else bevel, min(size) * 0.3)
        faces = list({f for v in verts for f in v.link_faces})
        grain = max(range(3), key=lambda i: (size[0], size[2], size[1])[i]) + 1
        self._paint(faces, mat, grain)
        # UVs in the piece's own axes, so turned boards keep their grain.
        self._box_uv(faces, grain, self.uv_scale.get(mat, 1.0))
        if width > 0.0005:
            edges = list({e for v in verts for e in v.link_edges})
            res = bmesh.ops.bevel(self.bm, geom=edges, offset=width, segments=2 if width > 0.014 else 1,
                                  profile=0.5, affect='EDGES', clamp_overlap=True)
            verts = list({v for f in res['faces'] for v in f.verts} | {v for v in verts if v.is_valid})
            for f in {f for v in verts for f in v.link_faces}:
                f[self.preset] = 1
        rot = Euler((math.radians(-pitch), math.radians(-roll), math.radians(-yaw)), 'YXZ').to_matrix()
        bmesh.ops.rotate(self.bm, cent=Vector((0, 0, 0)), matrix=rot, verts=verts)
        bmesh.ops.translate(self.bm, vec=B(*centre), verts=verts)

    def box(self, mat, x0, x1, y0, y1, z0, z1, bevel=None):
        """Axis-aligned box. Architecture (bevel 0) keeps world UVs so neighbours line up."""
        if x1 - x0 < 1e-4 or y1 - y0 < 1e-4 or z1 - z0 < 1e-4:
            return
        width = self.bevel if bevel is None else bevel
        if width > 0:
            self.box_c(mat, ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, z1 - z0), bevel=width)
            return
        verts = bmesh.ops.create_cube(self.bm, size=1.0)['verts']
        bmesh.ops.scale(self.bm, vec=Vector((x1 - x0, z1 - z0, y1 - y0)), verts=verts)
        bmesh.ops.translate(self.bm, vec=B((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), verts=verts)
        self._paint(list({f for v in verts for f in v.link_faces}), mat)

    def _box_uv(self, faces, grain, scale):
        off = self.rng.random() * 3
        for f in faces:
            f.normal_update()
            n = f.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            rest = [i for i in range(3) if i != ax]
            if grain and grain - 1 in rest and rest[0] != grain - 1:
                rest.reverse()
            elif not grain and ax != 2:
                rest = [0 if ax == 1 else 1, 2]
            for loop in f.loops:
                c = loop.vert.co
                loop[self.uv].uv = (c[rest[0]] / scale + off, c[rest[1]] / scale + off * 0.7)
            f[self.preset] = 1

    def cushion(self, mat, centre, size, radius=0.05, puff=0.03, yaw=0.0, pitch=0.0, roll=0.0, cuts=4, sag=0.0):
        """Soft rounded block. puff: how far the large faces swell; sag: a dip in the middle of the top."""
        n, found = cuts + 1, {}

        def vert(key):
            if key not in found:
                found[key] = self.bm.verts.new([2 * k / n - 1 for k in key])
            return found[key]

        faces = []
        for axis in range(3):
            for end in (0, n):
                for i in range(n):
                    for j in range(n):
                        quad = []
                        for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)):
                            key = [0, 0, 0]
                            key[axis], key[(axis + 1) % 3], key[(axis + 2) % 3] = end, a, b
                            quad.append(vert(tuple(key)))
                        faces.append(self.bm.faces.new(quad if end else quad[::-1]))
        verts = list(found.values())
        half = Vector((size[0] / 2, size[2] / 2, size[1] / 2))
        r = min(radius, min(half) * 0.95)
        for v in verts:
            p = Vector([math.copysign(abs(c) ** 0.55, c) for c in v.co])
            q = Vector([p[i] * half[i] for i in range(3)])
            core = Vector([max(-(half[i] - r), min(half[i] - r, q[i])) for i in range(3)])
            d = q - core
            q = core + d.normalized() * min(r, d.length * 1.0 if d.length < r else r) if d.length > 1e-6 else q
            swell = (1 - p.x ** 2) * (1 - p.y ** 2)
            q.z += puff * swell * (1 if p.z > 0 else -0.3) * abs(p.z) - (sag * swell if p.z > 0 else 0)
            q.x += puff * 0.4 * (1 - p.y ** 2) * (1 - p.z ** 2) * p.x
            q.y += puff * 0.4 * (1 - p.x ** 2) * (1 - p.z ** 2) * p.y
            v.co = q
        self._paint(faces, mat)
        self._box_uv(faces, 0, self.uv_scale.get(mat, 1.0))
        rot = Euler((math.radians(-pitch), math.radians(-roll), math.radians(-yaw)), 'YXZ').to_matrix()
        bmesh.ops.rotate(self.bm, cent=Vector((0, 0, 0)), matrix=rot, verts=verts)
        bmesh.ops.translate(self.bm, vec=B(*centre), verts=verts)

    # ---- Round things ----

    def loft(self, mat, rings, cap0=True, cap1=True, uv=None):
        """Skin over rings of Blender-space points (same count each). uv: (per length metre, per turn)."""
        scale = self.uv_scale.get(mat, 1.0)
        vs = [[self.bm.verts.new(p) for p in ring] for ring in rings]
        n = len(rings[0])
        faces, along, off = [], 0.0, self.rng.random() * 3
        for a in range(len(rings) - 1):
            c0 = sum(rings[a], Vector()) / n
            c1 = sum(rings[a + 1], Vector()) / n
            girth = sum((rings[a][k] - rings[a][(k + 1) % n]).length for k in range(n))
            around = max(1, round(girth / scale)) if uv is None else uv
            step = max((c1 - c0).length, (rings[a + 1][0] - rings[a][0]).length) / scale
            for k in range(n):
                f = self.bm.faces.new((vs[a][k], vs[a][(k + 1) % n], vs[a + 1][(k + 1) % n], vs[a + 1][k]))
                v0, v1 = k / n * around, (k + 1) / n * around
                for loop, q in zip(f.loops, ((along, v0), (along, v1), (along + step, v1), (along + step, v0))):
                    loop[self.uv].uv = (q[0] + off, q[1])
                f[self.preset] = 1
                faces.append(f)
            along += step
        for on, ring in ((cap0, list(reversed(vs[0]))), (cap1, vs[-1])):
            if on:
                faces.append(self.bm.faces.new(ring))
        self._paint(faces, mat, recalc=True)

    def lathe(self, mat, base, profile, sides=12, scale_x=1.0, scale_z=1.0):
        """Turned shape: profile is a list of (radius, height above base)."""
        rings = [[B(base[0] + math.cos(2 * math.pi * k / sides) * max(r, 0.0008) * scale_x, base[1] + y,
                    base[2] + math.sin(2 * math.pi * k / sides) * max(r, 0.0008) * scale_z) for k in range(sides)]
                 for r, y in profile]
        self.loft(mat, rings)

    def cylinder(self, mat, base, height, radius, sides=12, radius_top=None, bevel=0.0):
        top = radius if radius_top is None else radius_top
        b = min(bevel, height * 0.3, radius * 0.5)
        profile = [(radius, 0), (top, height)] if b <= 0 else [(radius - b, 0), (radius, b), (top, height - b), (top - b, height)]
        self.lathe(mat, base, profile, sides)

    def oval(self, mat, centre, layers, sides=24, power=2.4, cap0=True, cap1=True):
        """Loft of rounded ovals. layers: (half x, height, half z[, offset z])."""
        rings = []
        for layer in layers:
            hx, y, hz = layer[:3]
            oz = layer[3] if len(layer) > 3 else 0.0
            ring = []
            for k in range(sides):
                a = 2 * math.pi * k / sides
                c, s = math.cos(a), math.sin(a)
                ring.append(B(centre[0] + math.copysign(abs(c) ** (2 / power), c) * hx, centre[1] + y,
                              centre[2] + oz + math.copysign(abs(s) ** (2 / power), s) * hz))
            rings.append(ring)
        self.loft(mat, rings, cap0, cap1)

    def tube(self, mat, points, r0, r1, sides=8, caps=True, steps=1, lumps=0.0, closed=False, flare=0.0):
        """Tapered tube. steps: curve smoothing per span; lumps: organic swelling; flare: wider root."""
        pts = [B(*p) for p in smooth_path(points, steps)]
        rings, normal = [], None
        phase, count = self.rng.random() * 9, len(pts)
        for i, p in enumerate(pts):
            if closed:
                ahead = pts[(i + 1) % count] - pts[i - 1]
            else:
                ahead = pts[min(i + 1, count - 1)] - pts[max(i - 1, 0)]
            ahead = ahead.normalized()
            if normal is None:
                normal = ahead.orthogonal().normalized()
            normal = (normal - ahead * normal.dot(ahead)).normalized()   # no twisting along the curve
            side = ahead.cross(normal)
            t = i / max(1, count - 1)
            r = r0 + (r1 - r0) * t + flare * r0 * max(0.0, 1 - t * 6) ** 2
            ring = []
            for k in range(sides):
                a = 2 * math.pi * k / sides
                rr = r * (1 + lumps * (0.6 * math.sin(a * 3 + phase + i * 0.35) + 0.5 * math.sin(i * 1.1 + phase * 2) + self.rng.uniform(-0.3, 0.3)))
                ring.append(p + normal * math.cos(a) * rr + side * math.sin(a) * rr)
            rings.append(ring)
        if closed:
            rings.append([v.copy() for v in rings[0]])
        self.loft(mat, rings, caps and not closed, caps and not closed)

    def polygon(self, mat, points, uv=None):
        """Flat or bent sheet from a loop of points, fanned from its centre."""
        c = sum((Vector(p) for p in points), Vector()) / len(points)
        mid = self.bm.verts.new(B(*c))
        ring = [self.bm.verts.new(B(*p)) for p in points]
        faces = [self.bm.faces.new((mid, ring[k], ring[(k + 1) % len(ring)])) for k in range(len(ring))]
        self._paint(faces, mat)
        return faces

    # ---- Output ----

    def finish(self, smooth_angle=38):
        me = bpy.data.meshes.new(self.name)
        obj = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(obj)
        for m in self.mats:
            mat = bpy.data.materials.get(m) or bpy.data.materials.new(m)
            mat.diffuse_color = (*self.colours.get(m, (0.5, 0.5, 0.5)), 1)
            me.materials.append(mat)
        for f in self.bm.faces:
            f.smooth = True
            if f[self.preset]:
                continue
            f.normal_update()
            scale = self.uv_scale.get(self.mats[f.material_index], 1.0)
            ax = max(range(3), key=lambda i: abs(f.normal[i]))
            for loop in f.loops:
                c = loop.vert.co
                u, v = (c.x, c.y) if ax == 2 else (c.y, c.z) if ax == 0 else (c.x, c.z)
                loop[self.uv].uv = (u / scale, v / scale)
        self.bm.to_mesh(me)
        self.bm.free()
        for name in ('preset', 'grain', 'shift'):
            if name in me.attributes:
                me.attributes.remove(me.attributes[name])
        me.set_sharp_from_angle(angle=math.radians(smooth_angle))
        mod = obj.modifiers.new('Weighted', 'WEIGHTED_NORMAL')
        mod.keep_sharp = True
        mod.weight = 60
        t = sum(len(p.vertices) - 2 for p in me.polygons)
        Part.tris += t
        print(f'{self.name}: {t} triangles')
        return obj


def export(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'},
        apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF',
        use_mesh_modifiers=True, bake_anim=False, path_mode='STRIP', embed_textures=False)
    print(f'total: {Part.tris} triangles -> {path}')


def preview(path, textures, columns=7, cell=2.8, only=None, size=(1800, 1100)):
    """Contact sheet of every part, with the surface textures on. textures: material -> (surface, tint, metres)."""
    import os
    scene = bpy.context.scene
    for mat in bpy.data.materials:
        surf, tint = textures.get(mat.name, (None, mat.diffuse_color[:3]))
        mat.use_nodes = True
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        bsdf = nodes.get('Principled BSDF')
        bsdf.inputs['Roughness'].default_value = 0.65
        if not surf:
            bsdf.inputs['Base Color'].default_value = (*tint, 1)
            continue
        folder = os.path.join(preview.root, 'Assets/VecnaCurse/Textures/Surfaces')
        col, nrm = nodes.new('ShaderNodeTexImage'), nodes.new('ShaderNodeTexImage')
        col.image = bpy.data.images.load(f'{folder}/VC_S_{surf}_C.png', check_existing=True)
        nrm.image = bpy.data.images.load(f'{folder}/VC_S_{surf}_N.png', check_existing=True)
        nrm.image.colorspace_settings.name = 'Non-Color'
        mul = nodes.new('ShaderNodeVectorMath')
        mul.operation = 'MULTIPLY'
        mul.inputs[1].default_value = tint
        nm = nodes.new('ShaderNodeNormalMap')
        links.new(col.outputs['Color'], mul.inputs[0])
        links.new(mul.outputs[0], bsdf.inputs['Base Color'])
        links.new(nrm.outputs['Color'], nm.inputs['Color'])
        links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    objs = [o for o in scene.objects if o.type == 'MESH' and o.name != 'AxisMarker' and (only is None or o.name in only)]
    for o in scene.objects:
        o.hide_render = o not in objs
    rows = (len(objs) + columns - 1) // columns
    for i, o in enumerate(objs):
        big = max(o.dimensions)
        k = min(1.0, cell * 0.72 / big) if big > cell * 0.72 else min(2.2, cell * 0.6 / big)
        o.scale = (k, k, k)
        lo = Vector([min(v[j] for v in o.bound_box) for j in range(3)])
        hi = Vector([max(v[j] for v in o.bound_box) for j in range(3)])
        mid = (lo + hi) / 2
        o.rotation_euler = (0, 0, math.radians(180 + 28))
        o.location = Vector(((i % columns) * cell, 0, (rows - 1 - i // columns) * cell)) - (o.rotation_euler.to_matrix() @ (mid * k))
    cam = bpy.data.objects.new('preview', bpy.data.cameras.new('preview'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = 'ORTHO'
    w, h = columns * cell, rows * cell
    cam.data.ortho_scale = max(w, h * size[0] / size[1])
    centre = Vector((w / 2 - cell / 2, 0, h / 2 - cell / 2))
    cam.location = centre + Vector((0, -40, 12))
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy = 4
    sun.rotation_euler = (0.9, 0.2, -0.7)
    scene.collection.objects.link(sun)
    world = bpy.data.worlds.new('w')
    world.color = (0.5, 0.5, 0.55)
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.52, 0.6, 1)
    world.node_tree.nodes['Background'].inputs[1].default_value = 0.6
    scene.render.engine = 'BLENDER_EEVEE'
    scene.view_settings.view_transform = 'Standard'
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.image_settings.file_format = 'JPEG'
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
