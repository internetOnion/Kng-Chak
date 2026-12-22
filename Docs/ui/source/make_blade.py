"""The Kng Chak blade made of dragon scales, for the logo (#94). Drawn from maths and noise: no photos or 3D packs used.

    python Docs/ui/source/make_blade.py

Eight long scales with a honed edge are the blade; two rows of smaller ones overlap round the eye, like a socket.
Lit from the top left. Writes blade.png, 800 px, clear outside.
"""
import math, os
import numpy as np
from PIL import Image, ImageFilter
from make_eye import noise, rgb

N, OUT = 1300, 800
C, R = N / 2, N / 2 - 14                    # middle, and how far the blade tips reach
COLOURS = ("#0f1428", "#465b82", "#c3d1e6", "#f4fafd")      # crevice, scale, worn high parts, honed edge: the dragon's own


def one_scale(layer, deg, r0, length, width, lean, seed, honed=0.0, lift=1.0, plate=False):
    """Lays one scale over `layer` (shade, tone, edge, alpha). r0 = where its root sits, lean = how far the tip sweeps clockwise.
    plate = a broad shield with a short point, not a long horn."""
    a = math.radians(deg)
    out, side = np.array([math.sin(a), -math.cos(a)]), np.array([math.cos(a), math.sin(a)])
    root = np.array([C, C]) + out * r0
    ends = [root + out * o * length + side * s * width for o in (-.15, 1.03) for s in (-1.5, 1.5 + lean * length / width)]
    x0, y0 = np.maximum(np.min(ends, 0).astype(int) - 24, 0)
    x1, y1 = np.minimum(np.max(ends, 0).astype(int) + 24, N)
    y, x = np.mgrid[y0:y1, x0:x1] + .5
    px, py = x - root[0], y - root[1]
    t = (px * out[0] + py * out[1]) / length
    tc = np.clip(t, 0, 1)
    rough = noise(tc * 9, tc * 0 + seed, seed, 64) - .5
    if plate:
        shape = (1 - tc ** 2.6) ** .85 * (1 + .10 * np.sin(np.pi * tc))
    else:
        shape = (1 - tc) ** .70 * (1 + .45 * np.sin(np.pi * tc ** .8))
    w = width * shape * (1 + .07 * rough) + 1e-6
    u = (px * side[0] + py * side[1] - lean * length * tc ** 1.9) / w
    au = np.clip(np.abs(u), 0, 1)
    mask = np.clip((1 - np.abs(u)) * w * .8, 0, 1) * np.clip((t + .10) * length / 3, 0, 1) * np.clip((1 - t) * length / 2, 0, 1)
    # the relief: a domed plate, a keel down the middle, growth lines and grain
    keel = np.exp(-(u + .08) ** 2 / (.035 if plate else .020)) * (.45 + .55 * tc if plate else 1 - tc * .35)
    grain = noise(u * 7 + 20, tc * 2.5 + 3, seed + 1, 64) * .55 + noise(u * 15 + 40, tc * 9 + 9, seed + 2, 64) * .45
    pits = noise(px / width * 9 + 60, py / width * 9 + 30, seed + 3, 64)
    rings = np.sin((tc * 1.0 + .16 * u * u) * 34 + 3 * rough) * np.clip(.75 - tc, 0, 1)
    h = width * lift * (.50 * (1 - au ** 2.4) * (1 - .35 * tc ** 4) + .17 * keel + (.040 if plate else .075) * grain + .050 * pits + .022 * rings)
    hone = honed * np.clip((u - .50 - .05 * rough) / .06, 0, 1)              # one side ground flat to an edge
    h = h * (1 - hone) + hone * width * lift * .40 * (1 - np.clip(u, 0, 1)) * 1.1
    gy, gx = np.gradient(h)
    nz = 1 / np.sqrt(gx * gx + gy * gy + 1)
    light = np.clip((gx * .50 + gy * .56 + .66) * nz, 0, 1.2)
    shade = .13 + 1.12 * light ** 1.35 + .55 * np.clip(light - .93, 0, 1)
    shade *= .38 + .62 * np.clip((t + .04) / .34, 0, 1)                       # dark where the row above covers the root
    shade = shade * (1 - hone) + hone * np.maximum(shade, .80)            # the edge catches light from every side
    tone = np.clip(.27 + .42 * keel + .40 * (grain - .5) + .42 * tc ** 1.6 + .30 * au ** 6 + .30 * (pits - .5), 0, 1)
    # its shadow on what lies below
    pil = Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9))
    soft = np.roll(np.asarray(pil) / 255, (11, 8), (0, 1))
    box = layer[y0:y1, x0:x1]
    box[..., 0] *= 1 - .74 * soft
    for i, v in enumerate((shade, tone, hone, np.ones_like(mask))):
        box[..., i] = box[..., i] * (1 - mask) + v * mask


def blade():
    """Shade, tone, honed edge and alpha for the whole blade."""
    layer = np.zeros((N, N, 4))
    for k in range(8):
        one_scale(layer, 45 * k - 8, R * .47, R * .51, R * .185, .62, 100 + 7 * k, honed=1, lift=.95)
    for start, count, r0, length, width, lean in ((0, 16, .475, .235, .118, .16), (0, 24, .425, .140, .072, .06)):
        for odd in (0, 1):
            for k in range(odd, count, 2):
                one_scale(layer, 360 * (k + .5) / count + start, R * r0, R * length, R * width, lean, 300 + count * 10 + k, lift=1.15, plate=True)
    y, x = np.mgrid[0:N, 0:N] + .5
    r = np.hypot(x - C, y - C)
    hole = R * .445                                                         # the eye sits here
    layer[..., 0] *= .35 + .65 * np.clip((r - hole) / (R * .05), 0, 1)
    layer[..., 3] *= np.clip(r - hole + 6, 0, 1)
    return layer


def coloured(layer):
    low, mid, high, edge = (rgb(c) for c in COLOURS)
    shade, tone, hone, alpha = (layer[..., i:i + 1] for i in range(4))
    img = mid + (high - mid) * tone
    img = img + (edge - img) * hone * .92
    img = low + (img - low) * np.clip(shade, 0, 1) + (255 - img) * np.clip(shade - .92, 0, 1) * 1.4
    return Image.fromarray(np.clip(np.dstack([img, alpha * 255]), 0, 255).astype(np.uint8), "RGBA").resize((OUT, OUT), Image.LANCZOS)


if __name__ == "__main__":
    coloured(blade()).save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blade.png"))
