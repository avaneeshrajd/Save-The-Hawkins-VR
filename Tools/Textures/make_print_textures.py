"""Draws original printed textures for Vecna's Curse: a missing-person poster and a newspaper page.

Usage: python3 Tools/Textures/make_print_textures.py <project root>
All names, text and the silhouette are invented for the game.
"""
import os
import random
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

root = sys.argv[1]
out = os.path.join(root, 'Assets/VecnaCurse/Textures')
FONTS = '/System/Library/Fonts/Supplemental/'


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


def age(image, seed):
    """Stains, fading and grain so the prints look weathered."""
    rng = random.Random(seed)
    stains = Image.new('L', image.size, 0)
    d = ImageDraw.Draw(stains)
    for _ in range(14):
        x, y = rng.randrange(image.width), rng.randrange(image.height)
        r = rng.randrange(20, 90)
        d.ellipse((x - r, y - r, x + r, y + r), fill=rng.randrange(20, 60))
    stains = stains.filter(ImageFilter.GaussianBlur(25))
    brown = Image.new('RGB', image.size, (120, 90, 50))
    image = Image.composite(brown, image, stains)
    grain = Image.effect_noise(image.size, 18).convert('RGB')
    return Image.blend(image, grain, 0.06)


def centred(d, y, text, f, fill, width):
    w = d.textlength(text, font=f)
    d.text(((width - w) / 2, y), text, font=f, fill=fill)


def missing_poster():
    w, h = 512, 682
    img = Image.new('RGB', (w, h), (226, 219, 196))
    d = ImageDraw.Draw(img)
    centred(d, 22, 'MISSING', font('Arial Bold.ttf', 104), (25, 22, 20), w)
    centred(d, 132, 'HAVE YOU SEEN THIS PERSON?', font('Arial Bold.ttf', 28), (25, 22, 20), w)
    # Photo frame with a plain head-and-shoulders silhouette.
    d.rectangle((136, 180, 376, 440), fill=(150, 146, 136), outline=(25, 22, 20), width=4)
    d.ellipse((211, 215, 301, 320), fill=(52, 48, 44))
    d.pieslice((161, 300, 351, 500), 180, 360, fill=(52, 48, 44))
    d.rectangle((140, 400, 372, 436), fill=(150, 146, 136))
    body = font('Courier New Bold.ttf', 20)
    lines = ['NAME: DANA WHITLOCK', 'AGE: 17   HEIGHT: 5\'6"', 'LAST SEEN: MAPLE ST., MARCH 21, 1986',
             'NEAR THE OLD CREEL PROPERTY']
    for i, line in enumerate(lines):
        centred(d, 462 + i * 32, line, body, (30, 26, 22), w)
    centred(d, 604, 'CALL HAWKINS POLICE  555-0186', font('Arial Bold.ttf', 26), (130, 20, 18), w)
    age(img, 3).save(os.path.join(out, 'VC_Poster_Missing.png'))


def newspaper():
    w, h = 512, 512
    img = Image.new('RGB', (w, h), (205, 200, 186))
    d = ImageDraw.Draw(img)
    centred(d, 14, 'THE HAWKINS POST', font('Georgia Bold.ttf', 40), (20, 20, 20), w)
    d.line((20, 74, w - 20, 74), fill=(20, 20, 20), width=3)
    centred(d, 80, 'MARCH 24, 1986          TEN CENTS', font('Georgia.ttf' if os.path.exists(FONTS + 'Georgia.ttf') else 'Georgia Bold.ttf', 16), (40, 40, 40), w)
    centred(d, 108, 'FOURTH TEEN VANISHES', font('Georgia Bold.ttf', 32), (15, 15, 15), w)
    centred(d, 156, 'Clocks stop across town as police search', font('Georgia Bold Italic.ttf', 20), (30, 30, 30), w)
    rng = random.Random(9)
    for col in range(3):
        x0 = 22 + col * 160
        for row in range(26):
            y = 196 + row * 11
            length = rng.randrange(90, 145) if row % 7 != 6 else rng.randrange(40, 90)
            d.rectangle((x0, y, x0 + length, y + 4), fill=(85, 85, 82))
    age(img, 5).save(os.path.join(out, 'VC_Newspaper.png'))


os.makedirs(out, exist_ok=True)
missing_poster()
newspaper()
print('print textures saved')
