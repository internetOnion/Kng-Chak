"""Draws the effects sheet (#85): 8 frames across, 6 rows of 256 px cells. White, so Unity can tint it.

Row 0: burst. Row 1: ring. Row 2: dust puff. Row 3: spark, then one plate shard.
Row 4: curved slash. Row 5: cone, opening to the right.
Run from the project folder: python Docs/vfx/source/build_vfx.py   (needs Pillow and numpy)
"""
import math
import random

import numpy as np
from PIL import Image, ImageChops, ImageDraw

CELL, FRAMES, ROWS, K = 256, 8, 6, 4  # K: drawn 4 times bigger, then scaled down for smooth edges
S = CELL * K
C = S / 2
MAX = S / 2 - 6 * K  # 6 px of padding, so neighbouring cells never bleed in
OUT = "Assets/_Game/Art/VFX/kc_vfx_sheet.png"


def cell():
    im = Image.new("L", (S, S), 0)
    return im, ImageDraw.Draw(im)


def star(rng_seed, spikes, inner, outer):
    """Points of a ragged star; radii are 0-1 of the cell."""
    rng = random.Random(rng_seed)
    pts = []
    for i in range(spikes):
        a = 2 * math.pi * (i + rng.uniform(-.22, .22)) / spikes
        b = 2 * math.pi * (i + .5) / spikes
        r = outer * rng.uniform(.68, 1)
        pts += [(C + math.cos(a) * r * MAX, C + math.sin(a) * r * MAX),
                (C + math.cos(b) * inner * MAX, C + math.sin(b) * inner * MAX)]
    return pts


def burst(t):
    """A spiky flash that opens from the middle until only the tips are left."""
    im, d = cell()
    grow = 1 - (1 - t) ** 3
    d.polygon(star(5, 13, .18 + .42 * grow, .5 + .5 * grow), fill=255)
    if t > .2:
        hole = (t - .2) / .8
        d.polygon(star(9, 11, .62 * hole ** .8, .97 * hole ** .7), fill=0)
    return im


def ring(t):
    """A shock ring: grows fast, gets thinner, then breaks into dashes."""
    im, d = cell()
    r = (.3 + .7 * (1 - (1 - t) ** 2.2)) * MAX
    w = (.17 * (1 - t) ** 1.2 + .015) * MAX
    d.ellipse((C - r, C - r, C + r, C + r), fill=255)
    d.ellipse((C - r + w, C - r + w, C + r - w, C + r - w), fill=0)
    if t > .5:
        rng, gap = random.Random(3), (t - .5) * 2 * 30
        for i in range(9):
            a = i * 40 + rng.uniform(-9, 9)
            d.pieslice((-S, -S, 2 * S, 2 * S), a - gap / 2, a + gap / 2, fill=0)
    return im


def puff(t):
    """A dust cloud that spreads and shrinks away. The darker side is bottom right, like all our art."""
    im, d = cell()
    rng, grow = random.Random(8), 1 - (1 - t) ** 2
    balls = []
    for i in range(9):
        a = 2 * math.pi * i / 9 + rng.uniform(-.25, .25)
        far = (.16 + .5 * grow) * rng.uniform(.8, 1.1) * MAX
        size = (.34 * rng.uniform(.75, 1.1)) * (1 - t ** 2.2) * MAX
        balls.append((C + math.cos(a) * far, C + math.sin(a) * far, size))
    if t < .45:
        balls.append((C, C, .42 * (1 - t) * MAX))
    for x, y, r in balls:
        d.ellipse((x - r, y - r, x + r, y + r), fill=255)
    light, dl = cell()
    for x, y, r in balls:
        o, q = r * .16, r * .86
        dl.ellipse((x - o - q, y - o - q, x - o + q, y - o + q), fill=255)
    return im, light


def slash(t):
    """A curved cut, like the front of the flame. Drawn from left to right, then it gets thinner from the start."""
    im, d = cell()
    half = math.radians(50)     # the arc, to each side of the top
    r = MAX / math.sin(half)    # its circle; the top of the arc is in the middle of the cell
    head = min(1, .45 + t / .5)  # -1 to 1 along the arc
    head = -1 + 2 * head
    late = max(0, (t - .4) / .6)
    tail = -1 + .9 * late ** 1.5
    thick = .09 * MAX * (1 - .8 * late)
    outer, inner = [], []
    for i in range(81):
        k = i / 80
        a = (tail + (head - tail) * k) * half
        w = thick * (1 - (2 * k ** 1.3 - 1) ** 2)  # pointed at both ends, widest near the head
        for side, pts in ((w, outer), (-w, inner)):
            pts.append((C + math.sin(a) * (r + side), C + r - math.cos(a) * (r + side)))
    d.polygon(outer + inner[::-1], fill=255)
    return im


def cone(t):
    """A shock wave in the flame's shape: an open cone with a round front. Grows, gets thinner, and lets go of its tip."""
    im, d = cell()
    half = 30                   # degrees to each side; the flame has 25
    tip = C - MAX
    grow = 1 - (1 - t) ** 2.2
    r = (.35 + .65 * grow) * 2 * MAX
    w = (.065 * (1 - t) ** 1.2 + .01) * 2 * MAX

    def fan(x, radius, angle, fill):
        d.pieslice((x - radius, C - radius, x + radius, C + radius), -angle, angle, fill=fill)

    fan(tip, r, half, 255)
    # the hole: the same cone, moved in by the line's width on every side
    hole, dh = cell()
    x = tip + w / math.sin(math.radians(half))
    dh.pieslice((x - 4 * S, C - 4 * S, x + 4 * S, C + 4 * S), -half, half, fill=255)
    front, df = cell()
    df.ellipse((tip - r + w, C - r + w, tip + r - w, C + r - w), fill=255)
    im.paste(0, mask=ImageChops.multiply(hole, front))
    if t > .1:
        gone = r * .85 * ((t - .1) / .9) ** .7
        d = ImageDraw.Draw(im)
        d.ellipse((tip - gone, C - gone, tip + gone, C + gone), fill=0)
    if t > .55:
        gap = (t - .55) / .45 * 8
        for a in (-19, -5, 9, 23):
            d.pieslice((tip - 2 * S, C - 2 * S, tip + 2 * S, C + 2 * S), a - gap / 2, a + gap / 2, fill=0)
    return im


def small(shape):
    im, d = cell()
    if shape == 0:    # spark: a diamond, stretched along its flight in Unity
        d.polygon([(C - MAX, C), (C, C - MAX), (C + MAX, C), (C, C + MAX)], fill=255)
    elif shape == 1:  # shard of a shield plate
        d.polygon([(C - .7 * MAX, C - .35 * MAX), (C + .5 * MAX, C - .6 * MAX), (C + .75 * MAX, C + .2 * MAX), (C - .3 * MAX, C + .55 * MAX)], fill=255)
    return im


def down(im):
    return np.asarray(im.resize((CELL, CELL), Image.LANCZOS)).astype(float)


sheet = np.zeros((CELL * ROWS, CELL * FRAMES, 4), np.uint8)
sheet[..., :3] = 255
for f in range(FRAMES):
    t = f / (FRAMES - 1)
    x = slice(f * CELL, (f + 1) * CELL)
    sheet[0:CELL, x, 3] = down(burst(t))
    sheet[CELL:2 * CELL, x, 3] = down(ring(t))
    alpha, light = puff(t * .93)
    sheet[2 * CELL:3 * CELL, x, 3] = down(alpha)
    sheet[2 * CELL:3 * CELL, x, :3] = (185 + 70 * down(light) / 255)[..., None]
    sheet[3 * CELL:4 * CELL, x, 3] = down(small(f))
    sheet[4 * CELL:5 * CELL, x, 3] = down(slash(t))
    sheet[5 * CELL:, x, 3] = down(cone(t))
Image.fromarray(sheet).save(OUT)
print("wrote", OUT, sheet.shape)
