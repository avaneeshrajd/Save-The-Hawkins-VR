"""Generates the tiling surface textures used by Chapter 1 (colour + normal map per surface).

Usage (Blender's Python has numpy):
  Blender --background --factory-startup --python Tools/Textures/make_pbr.py -- <project root>

Writes Assets/VecnaCurse/Textures/Surfaces/VC_S_<name>_C.png (colour) and _N.png (OpenGL normal).
Everything is original, procedural and seamless. Colour maps are mid-bright, so the material tint sets the final
colour (see VecnaCurseSurfaceDetail.cs).
"""
import os
import struct
import sys
import zlib

import numpy as np

root = sys.argv[sys.argv.index('--') + 1]
OUT = os.path.join(root, 'Assets/VecnaCurse/Textures/Surfaces')
os.makedirs(OUT, exist_ok=True)


def png(path, rgb):
    a = (np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8)[::-1]
    h, w, _ = a.shape
    raw = np.concatenate([np.zeros((h, 1), np.uint8), a.reshape(h, -1)], axis=1).tobytes()
    chunk = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0))
                + chunk(b'IDAT', zlib.compress(raw, 6)) + chunk(b'IEND', b''))


def grid(n):
    v, u = np.mgrid[0:n, 0:n] / n
    return u, v


def noise(n, fu, fv=None, seed=0, slope=1.6):
    """Seamless noise, 0..1. fu, fv: lowest feature count across U and V; slope: how fast detail fades."""
    fv = fv or fu
    rng = np.random.default_rng(seed)
    spec = np.fft.rfft2(rng.standard_normal((n, n)))
    ky = np.fft.fftfreq(n)[:, None] * n / fv
    kx = np.fft.rfftfreq(n)[None, :] * n / fu
    k = np.sqrt(kx ** 2 + ky ** 2)
    amp = np.where(k < 0.6, 0, 1 / np.maximum(k, 0.6) ** slope)
    a = np.fft.irfft2(spec * amp, s=(n, n))
    lo, hi = np.percentile(a, [1, 99])
    return np.clip((a - lo) / (hi - lo), 0, 1)


def sample(a, u, v):
    """Bilinear wrapped lookup of a at uv (any range)."""
    n = a.shape[0]
    x, y = (u % 1) * n, (v % 1) * n
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - x0, y - y0
    g = lambda i, j: a[j % n, i % n]
    return (g(x0, y0) * (1 - fx) + g(x0 + 1, y0) * fx) * (1 - fy) + (g(x0, y0 + 1) * (1 - fx) + g(x0 + 1, y0 + 1) * fx) * fy


def worley(n, cells, seed=0):
    """Seamless cell noise: distance to the nearest and second nearest point, and the cell id."""
    rng = np.random.default_rng(seed)
    px = (np.arange(cells)[None, :] + rng.random((cells, cells))) / cells
    py = (np.arange(cells)[:, None] + rng.random((cells, cells))) / cells
    u, v = grid(n)
    cu, cv = np.floor(u * cells).astype(int), np.floor(v * cells).astype(int)
    d1 = np.full((n, n), 9.0)
    d2 = d1.copy()
    ids = np.zeros((n, n), int)
    for j in range(-2, 3):
        for i in range(-2, 3):
            a, b = (cu + i), (cv + j)
            x = px[b % cells, a % cells] + np.floor(a / cells)
            y = py[b % cells, a % cells] + np.floor(b / cells)
            d = np.hypot(u - x, v - y) * cells
            closer = d < d1
            d2 = np.where(closer, d1, np.minimum(d2, d))
            ids = np.where(closer, (b % cells) * cells + a % cells, ids)
            d1 = np.minimum(d1, d)
    return d1, d2, ids


def step(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    a, b = np.asarray(a, float), np.asarray(b, float)
    return a * (1 - t[..., None]) + b * t[..., None]


def save(name, colour, height, strength):
    """strength: height range in pixels of slope, larger is rougher."""
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    nrm = np.stack([-gx, -gy, np.ones_like(gx)], -1)
    nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    png(f'{OUT}/VC_S_{name}_C.png', colour)
    png(f'{OUT}/VC_S_{name}_N.png', nrm * 0.5 + 0.5)
    print('surface', name, colour.shape[0], 'mean', np.round(colour.mean((0, 1)), 2))


def wood(name, n=1024, seed=1, boards=0, dark=(0.36, 0.25, 0.17), light=(0.86, 0.7, 0.53), wear=0.25):
    """Long grain along U."""
    u, v = grid(n)
    warp = noise(n, 2, 3, seed) * 0.06
    bid = np.floor(v * boards) if boards else np.zeros_like(v)
    shift = bid * 0.37
    fine = sample(noise(n, 3, 110, seed + 1, 1.1), u + shift, v + warp * 0.3)
    bands = sample(noise(n, 1, 14, seed + 2, 1.5), u + shift, v + warp)
    rings = 0.5 + 0.5 * np.sin((bands * 9 + fine * 0.8) * 2 * np.pi)
    pores = step(0.72, 0.95, sample(noise(n, 12, 220, seed + 3, 0.7), u + shift, v))
    t = np.clip(0.15 + rings * 0.35 + fine * 0.5, 0, 1)
    c = mix(dark, light, t)
    h = fine * 0.5 + rings * 0.2 - pores * 0.5
    grime = noise(n, 3, 3, seed + 4)
    c *= (1 - 0.4 * pores)[..., None] * (0.78 + 0.3 * grime)[..., None]
    scr = step(0.8, 0.97, noise(n, 5, 60, seed + 5, 1.0)) * wear
    c = mix(c, (0.9, 0.8, 0.66), scr)
    if boards:
        rng = np.random.default_rng(seed)
        c *= rng.uniform(0.75, 1.1, boards)[bid.astype(int) % boards][..., None]
        edge = np.abs((v * boards) % 1 - 0.5) * 2
        gap = step(0.95, 0.985, edge)
        c *= (1 - 0.8 * gap)[..., None]
        h = h * 0.6 - gap * 2.5
    save(name, c, h, 2.2)


def plaster(name, n=1024, seed=10, base=(0.8, 0.77, 0.71), cracks=True, strength=2.0):
    big, mid, fine = noise(n, 2, seed=seed), noise(n, 8, seed=seed + 1), noise(n, 60, seed=seed + 2, slope=0.8)
    c = mix(np.array(base) * 0.72, base, np.clip(big * 0.7 + mid * 0.3, 0, 1))
    stain = step(0.62, 0.9, noise(n, 2, 2, seed + 3, 2.2))
    c = mix(c, np.array(base) * (0.62, 0.5, 0.36), stain * 0.65)
    rim = np.exp(-((noise(n, 2, 2, seed + 3, 2.2) - 0.66) / 0.02) ** 2)
    c *= (1 - 0.25 * rim)[..., None]
    c *= (0.92 + 0.12 * fine)[..., None]
    h = mid * 0.6 + fine * 0.35
    if cracks:
        u, v = grid(n)
        d1, d2, _ = worley(n, 4, seed + 5)
        w = noise(n, 6, seed=seed + 6) * 0.16
        line = sample(d2 - d1, u + w, v + w * 0.7)
        mask = step(0.45, 0.7, noise(n, 3, seed=seed + 7))
        crack = (1 - step(0.0, 0.03, line)) * mask
        c *= (1 - 0.75 * crack)[..., None]
        h = h - crack * 1.6
    save(name, c, h, strength)


def masonry(name, n=1024, seed=20, cols=4, rows=12, gap=0.05, a=(0.72, 0.4, 0.3), b=(0.5, 0.27, 0.22),
            mortar=(0.55, 0.52, 0.47), strength=3.0):
    u, v = grid(n)
    w = (noise(n, 8, seed=seed) - 0.5) * 0.012
    y = (v + w) * rows
    row = np.floor(y)
    x = (u + w) * cols + (row % 2) * 0.5
    col = np.floor(x)
    fx, fy = np.abs(x % 1 - 0.5) * 2, np.abs(y % 1 - 0.5) * 2
    aspect = rows / cols
    edge = np.minimum((1 - fx) * aspect, 1 - fy)
    body = step(gap, gap * 3.2, edge + (noise(n, 40, seed=seed + 1) - 0.5) * 0.06)
    rng = np.random.default_rng(seed)
    tone = rng.random((rows, cols))[(row % rows).astype(int), (col % cols).astype(int)]
    fine, mid = noise(n, 70, seed=seed + 2, slope=0.8), noise(n, 10, seed=seed + 3)
    c = mix(b, a, np.clip(tone * 0.7 + mid * 0.4, 0, 1)) * (0.8 + 0.3 * fine)[..., None]
    c = mix(np.array(mortar) * (0.75 + 0.35 * fine)[..., None], c, body)
    soot = step(0.55, 0.95, noise(n, 2, seed=seed + 4))
    c *= (1 - 0.35 * soot)[..., None]
    pits = step(0.8, 0.95, noise(n, 30, seed=seed + 5)) * body
    save(name, c * (1 - 0.3 * pits)[..., None], body * 1.5 + mid * 0.4 + fine * 0.35 - pits * 0.6, strength)


def concrete(name, n=1024, seed=30):
    big, mid, fine = noise(n, 2, seed=seed), noise(n, 9, seed=seed + 1), noise(n, 80, seed=seed + 2, slope=0.6)
    c = mix((0.5, 0.49, 0.47), (0.8, 0.78, 0.74), np.clip(big * 0.55 + mid * 0.45, 0, 1)) * (0.86 + 0.2 * fine)[..., None]
    wet = step(0.6, 0.72, noise(n, 2, seed=seed + 3, slope=2.0))
    c *= (1 - 0.14 * wet)[..., None]
    d1, d2, _ = worley(n, 3, seed + 4)
    u, v = grid(n)
    w = noise(n, 7, seed=seed + 5) * 0.2
    crack = (1 - step(0, 0.022, sample(d2 - d1, u + w, v + w))) * step(0.4, 0.6, noise(n, 3, seed=seed + 6))
    pits = step(0.86, 0.97, noise(n, 50, seed=seed + 7, slope=1.0))
    save(name, c * (1 - 0.7 * crack - 0.35 * pits)[..., None], mid * 0.5 + fine * 0.3 - crack * 2 - pits, 2.2)


def fabric(name, n=512, seed=40, threads=64, damask=True):
    u, v = grid(n)
    over = (np.floor(u * threads) + np.floor(v * threads)) % 2
    a, b = np.abs(np.sin(np.pi * u * threads)), np.abs(np.sin(np.pi * v * threads))
    weave = np.where(over > 0, a, b)
    wear = noise(n, 3, seed=seed)
    lum = 0.52 + 0.2 * weave + 0.16 * (noise(n, 50, seed=seed + 1, slope=0.5) - 0.5)
    h = weave * 0.8
    if damask:
        x, y = (u * 4) % 1 - 0.5, (v * 4) % 1 - 0.5
        s = np.where((np.floor(u * 4) + np.floor(v * 4)) % 2 > 0, -1, 1)
        r, t = np.hypot(x, y), np.arctan2(y * s, x)
        petal = step(0.0, 0.03, 0.3 + 0.12 * np.cos(4 * t) + 0.04 * np.cos(12 * t) - r) - step(0.0, 0.03, 0.18 + 0.07 * np.cos(4 * t) - r) * 0.7
        lum += 0.16 * petal
        h = h + petal * 0.5
    lum *= 0.72 + 0.42 * wear
    c = np.repeat(lum[..., None], 3, -1)
    thread = step(0.78, 0.95, noise(n, 6, seed=seed + 3)) * 0.4
    c = mix(c, np.array((0.82, 0.76, 0.66)) * (0.7 + 0.3 * weave)[..., None], thread)
    save(name, c, h, 1.6)


def rug(name, n=1024, seed=50):
    """One whole rug (not tiled): border, medallion and a worn middle. Mapped 0..1 over the top."""
    u, v = grid(n)
    x, y = (u - 0.5) * 3, (v - 0.5) * 2
    red, blue, cream = np.array((0.62, 0.16, 0.14)), np.array((0.13, 0.17, 0.3)), np.array((0.82, 0.7, 0.5))
    edge = np.minimum(1.5 - np.abs(x), 1 - np.abs(y))
    c = np.tile(red, (n, n, 1))
    fx, fy = np.abs((x * 3.2) % 1 - 0.5), np.abs((y * 3.2) % 1 - 0.5)
    motif = 1 - step(0.10, 0.13, np.abs(fx + fy - 0.28))
    c = mix(c, cream * 0.8, motif * 0.7)
    r = np.abs(x) / 0.85 + np.abs(y) / 0.62 + 0.06 * np.cos(np.arctan2(y, x) * 12)
    c = mix(c, blue, 1 - step(0.98, 1.0, r))
    c = mix(c, cream, (1 - step(0.025, 0.04, np.abs(r - 0.96))))
    c = mix(c, red * 1.1, 1 - step(0.58, 0.6, r))
    c = mix(c, cream, (1 - step(0.02, 0.035, np.abs(r - 0.56))) + (1 - step(0.14, 0.16, r)))
    band = step(0.24, 0.245, edge)
    bx = np.where(1.5 - np.abs(x) < 1 - np.abs(y), y, x)
    bmotif = 1 - step(0.16, 0.2, np.abs((bx * 6) % 1 - 0.5) + np.abs(edge - 0.14) * 4)
    border = mix(np.tile(blue, (n, n, 1)), cream, bmotif)
    c = mix(border, c, band)
    for e in (0.04, 0.235):
        c = mix(c, cream, 1 - step(0.008, 0.014, np.abs(edge - e)))
    knots = noise(n, 160, seed=seed, slope=0.2)
    wear = step(0.35, 0.85, noise(n, 2, seed=seed + 1))
    c = mix(c, np.array((0.45, 0.36, 0.28)), wear * 0.35) * (0.72 + 0.4 * knots)[..., None]
    save(name, c, knots * 0.7 + bmotif * 0.2, 1.4)


def metal(name, n=512, seed=60, rust=0.5, base=(0.74, 0.74, 0.75), rusty=(0.5, 0.26, 0.13)):
    brush = noise(n, 3, 120, seed, 0.8)
    mid, fine = noise(n, 6, seed=seed + 1), noise(n, 50, seed=seed + 2, slope=0.8)
    c = np.array(base) * (0.72 + 0.25 * brush + 0.15 * mid)[..., None]
    r = step(1 - rust, 1.12 - rust, mid * 0.75 + fine * 0.3)
    c = mix(c, np.array(rusty) * (0.55 + 0.9 * fine)[..., None], r)
    save(name, c, brush * 0.15 + r * (0.5 + fine), 1.8)


def chipped(name, n=512, seed=70, paint=(0.88, 0.87, 0.82), under=(0.42, 0.3, 0.2), amount=0.3):
    """Paint chipped down to what is underneath (wood or iron)."""
    a = noise(n, 5, seed=seed) * 0.65 + noise(n, 30, seed=seed + 1, slope=1.0) * 0.4
    chip = step(1 - amount, 1.02 - amount, a)
    fine = noise(n, 60, seed=seed + 2, slope=0.7)
    grime = noise(n, 2, seed=seed + 3)
    grain = noise(n, 3, 70, seed + 4, 1.0)
    c = np.array(paint) * (0.74 + 0.22 * grime + 0.08 * fine)[..., None]
    drips = step(0.72, 0.95, noise(n, 24, 2, seed + 5, 1.2)) * 0.35
    c = mix(c, np.array((0.5, 0.36, 0.22)), drips)
    c = mix(c, np.array(under) * (0.55 + 0.8 * grain)[..., None], chip)
    save(name, c, (1 - chip) * 1.6 + grain * chip * 0.6 + fine * 0.1, 1.8)


def cardboard(name, n=512, seed=80):
    u, v = grid(n)
    flute = 0.5 + 0.5 * np.sin(2 * np.pi * u * 48)
    fine, mid = noise(n, 90, seed=seed, slope=0.4), noise(n, 4, seed=seed + 1)
    c = np.array((0.84, 0.7, 0.52)) * (0.76 + 0.07 * flute + 0.16 * fine + 0.14 * mid)[..., None]
    damp = step(0.6, 0.85, noise(n, 2, seed=seed + 2, slope=2.0))
    c *= (1 - 0.3 * damp)[..., None]
    edge = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v))
    c *= (0.72 + 0.28 * step(0, 0.05, edge + (fine - 0.5) * 0.02))[..., None]
    tape = (1 - step(0.055, 0.06, np.abs(v - 0.5)))
    c = mix(c, np.array((0.78, 0.62, 0.38)) * (0.85 + 0.15 * mid)[..., None], tape * 0.8)
    save(name, c, flute * 0.3 + fine * 0.2 + tape * 0.5, 1.2)


def flesh(name, n=1024, seed=90, glow=False):
    """Wet fibrous vine skin, strands along U, with swollen veins."""
    u, v = grid(n)
    w = (noise(n, 3, seed=seed) - 0.5) * 0.14
    strands = sample(noise(n, 2, 26, seed + 1, 1.2), u, v + w)
    fine = noise(n, 20, 90, seed + 2, 0.8)
    d1, d2, _ = worley(n, 7, seed + 3)
    vein = 1 - step(0.02, 0.16, sample(d2 - d1, u + w, v + w * 1.5))
    h = strands * 1.3 + fine * 0.3 + vein * 0.9
    t = np.clip(strands * 0.8 + fine * 0.25, 0, 1)
    if glow:
        c = mix((0.28, 0.02, 0.01), (1.0, 0.42, 0.26), np.clip(t ** 2 * 0.9 + vein * 0.45, 0, 1))
    else:
        c = mix((0.3, 0.17, 0.17), (0.88, 0.6, 0.56), t)
        c = mix(c, (0.9, 0.32, 0.3), vein * 0.55)
        pus = step(0.8, 0.95, noise(n, 9, seed=seed + 5))
        c = mix(c, (0.8, 0.68, 0.5), pus * 0.4)
    save(name, c, h, 3.0)


def bark(name, n=1024, seed=100):
    u, v = grid(n)
    w = (noise(n, 4, seed=seed) - 0.5) * 0.1
    ridge = np.abs(sample(noise(n, 2, 18, seed + 1, 1.3), u, v + w) - 0.5) * 2
    plates = step(0.05, 0.4, ridge)
    fine = noise(n, 12, 70, seed + 2, 0.9)
    c = mix((0.24, 0.2, 0.18), (0.82, 0.72, 0.64), np.clip(plates * 0.55 + fine * 0.45, 0, 1))
    moss = step(0.62, 0.85, noise(n, 3, seed=seed + 3)) * plates
    c = mix(c, (0.5, 0.5, 0.42), moss * 0.35)
    save(name, c, plates * 1.5 + fine * 0.6, 3.6)


def rock(name, n=1024, seed=110, cracks=7):
    u, v = grid(n)
    w = (noise(n, 4, seed=seed) - 0.5) * 0.2
    d1, d2, ids = worley(n, cracks, seed + 1)
    line = sample(d2 - d1, u + w, v - w)
    split = 1 - step(0.0, 0.09, line)
    mid, fine = noise(n, 6, seed=seed + 2, slope=1.3), noise(n, 50, seed=seed + 3, slope=0.9)
    c = mix((0.42, 0.37, 0.36), (0.84, 0.77, 0.73), np.clip(mid * 0.75 + fine * 0.3, 0, 1)) * (1 - 0.7 * split)[..., None]
    save(name, c, mid * 1.6 + fine * 0.6 - split * 1.6, 3.4)


def rift(name, n=512, seed=120):
    """Membrane of the gate: glowing webbing. Seamless, so the shader can scroll two layers of it."""
    u, v = grid(n)
    w = (noise(n, 3, seed=seed) - 0.5) * 0.25
    d1, d2, _ = worley(n, 6, seed + 1)
    web = np.exp(-sample(d2 - d1, u + w, v + w) * 9)
    cloud = noise(n, 3, seed=seed + 2)
    c = np.stack([web, cloud, noise(n, 24, seed=seed + 3, slope=1.0)], -1)
    save(name, c, web + cloud * 0.5, 2.0)


wood('Wood', seed=1)
wood('Boards', seed=5, boards=6, wear=0.45, dark=(0.34, 0.29, 0.24), light=(0.82, 0.75, 0.65))
wood('Panel', seed=8, wear=0.15)
plaster('Plaster')
plaster('Ceramic', n=512, seed=14, base=(0.9, 0.89, 0.85), strength=0.35)
masonry('Brick')
masonry('Stone', seed=24, cols=3, rows=6, gap=0.045, a=(0.78, 0.74, 0.68), b=(0.5, 0.48, 0.45), strength=3.4)
concrete('Concrete')
fabric('Fabric')
fabric('Linen', seed=44, threads=96, damask=False)
rug('Rug')
metal('Metal', rust=0.45)
metal('Brass', seed=64, rust=0.3, base=(0.9, 0.76, 0.45), rusty=(0.32, 0.26, 0.14))
chipped('PaintWood')
chipped('PaintIron', seed=75, under=(0.4, 0.22, 0.12), amount=0.22)
cardboard('Cardboard')
flesh('Flesh')
flesh('FleshGlow', seed=95, glow=True)
bark('Bark')
rock('Rock')
rock('Ground', seed=115, cracks=12)
rift('Rift')
