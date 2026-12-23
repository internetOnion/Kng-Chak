"""Cuts the Inferno's plates, core and body into the pieces that fly off when they break (#84).

    python Docs/inferno/source/cut_pieces.py     (from the project folder; needs Pillow and numpy)

The pieces are made from the finished sprites, at half their size (32 px per unit). Where each one belongs is
written to Docs/inferno/sprites/inferno_pieces.json, in units from the middle of the sprite it was cut from (x right, y up).
"""
import json
import math

import numpy as np
from PIL import Image, ImageFilter

ART = "Assets/_Game/Art/Inferno/"
PPU = 32
HOT = np.array([255, 157, 46], float)  # the broken edge still glows


def load(name):
    im = Image.open(ART + name + ".png").convert("RGBA")
    return im.resize((im.width // 2, im.height // 2), Image.LANCZOS)


def cells(shape, count, rng, middle):
    """Which piece each pixel belongs to: jagged cells round the middle, and one more in the middle for big things."""
    h, w = shape
    y, x = np.mgrid[0:h, 0:w].astype(float)
    wobble = sum(np.sin(x * f + a) + np.sin(y * f * 1.3 + b) for f, a, b in ((20 / w, *rng.random(2) * 6), (47 / w, *rng.random(2) * 6))) * w * .008
    r = w * (.30 if middle else .22)
    turn = rng.random() * 6.28
    n = count - (1 if middle else 0)
    seeds = [(w / 2 + math.cos(turn + 2 * math.pi * i / n) * r, h / 2 + math.sin(turn + 2 * math.pi * i / n) * r) for i in range(n)]
    if middle:
        seeds.append((w / 2, h / 2))
    return np.argmin([np.hypot(x + wobble - sx, y - wobble - sy) for sx, sy in seeds], 0)


def cut(image, out, count, seed, middle=False):
    """Saves the pieces and returns their places."""
    a = np.asarray(image).astype(float)
    solid = a[..., 3] > 40
    ys, xs = np.where(solid)                                    # cut round the drawing, which isn't always in the middle
    box = (slice(ys.min(), ys.max() + 1), slice(xs.min(), xs.max() + 1))
    which = np.full(solid.shape, -1)
    which[box] = cells(which[box].shape, count, np.random.default_rng(seed), middle)
    places = []
    for i in range(count):
        mask = Image.fromarray(((which == i) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.8))
        m = np.asarray(mask) / 255
        inner = np.asarray(mask.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(1))) / 255
        p = a.copy()
        edge = (np.clip(m - inner, 0, 1) * .75)[..., None]      # only the new, broken edge
        p[..., :3] = p[..., :3] * (1 - edge) + HOT * edge
        p[..., 3] *= m
        ys, xs = np.where(p[..., 3] > 8)
        x0, x1, y0, y1 = xs.min() - 2, xs.max() + 3, ys.min() - 2, ys.max() + 3
        piece = np.zeros((y1 - y0, x1 - x0, 4))
        sy, sx = slice(max(y0, 0), min(y1, a.shape[0])), slice(max(x0, 0), min(x1, a.shape[1]))
        piece[sy.start - y0:sy.stop - y0, sx.start - x0:sx.stop - x0] = p[sy, sx]
        name = f"{out}_piece{i + 1}"
        Image.fromarray(piece.round().astype(np.uint8)).save(ART + name + ".png")
        places.append({"sprite": name, "x": round(((x0 + x1) / 2 - a.shape[1] / 2) / PPU, 3), "y": round((a.shape[0] / 2 - (y0 + y1) / 2) / PPU, 3)})
    return places


places = {}
for n in range(1, 7):
    places[f"kc_inferno_plate_{n}"] = cut(load(f"kc_inferno_plate_{n}"), f"kc_inferno_plate_{n}", 3, 84 + n)

# a crack in the core throws off a few chips; the whole boss blows up with the last one
core = load("kc_inferno_core_1")
for i, p in enumerate(cut(core.resize((core.width * 2 // 5, core.height * 2 // 5), Image.LANCZOS), "kc_inferno_core", 3, 91)):
    p["x"], p["y"] = round(p["x"] * 2.5, 3), round(p["y"] * 2.5, 3)
    places.setdefault("kc_inferno_core", []).append(p)

boss, last = load("kc_inferno_body_3"), load("kc_inferno_core_3")
boss.alpha_composite(last, ((boss.width - last.width) // 2, (boss.height - last.height) // 2))
places["kc_inferno_body"] = cut(boss, "kc_inferno_body", 8, 97, middle=True)

with open("Docs/inferno/sprites/inferno_pieces.json", "w", newline="\n") as f:
    json.dump(places, f, indent=1)
print({k: len(v) for k, v in places.items()})
