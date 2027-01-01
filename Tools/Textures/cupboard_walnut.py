"""Recolours the cupboard's grey-brown map as walnut with visible grain (run with python3 and Pillow).
Usage: python3 Tools/Textures/cupboard_walnut.py <project root>   (after make_pbr.py)"""
import sys
from PIL import Image, ImageChops, ImageOps

root = sys.argv[1]
src = root + '/Assets/VecnaCurse/Models/Furniture/Source/cupboard/textures/'
out = root + '/Assets/VecnaCurse/Textures/Surfaces/'
grain = Image.open(out + 'VC_S_Wood_C.png').convert('RGB').resize((512, 512))
for n in (1, 2):
    base = ImageOps.autocontrast(Image.open(f'{src}table_{n}_Base_Color.jpg').convert('L').resize((1024, 1024)), cutoff=1)
    base = base.point(lambda v: 110 + v * 145 // 255)            # keep the painted wear, lift the darks
    tiled = Image.new('RGB', (1024, 1024))
    for x in (0, 512):
        for y in (0, 512):
            tiled.paste(grain, (x, y))
    img = ImageChops.multiply(tiled, Image.merge('RGB', (base,) * 3))
    img.save(f'{out}VC_S_Cupboard{n}_C.png')
    print(n, [round(c / 255, 2) for c in img.resize((1, 1)).getpixel((0, 0))])
