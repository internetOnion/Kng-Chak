"""Paints the GOLD NOSE skin (#80) onto the dragon's frames: snout, brows, spikes and horns.

    python Docs/ship/dragon/make_gold_nose.py

Needs Pillow and numpy. Reads kc_ship_dragon_cruise/dash.png in Assets/_Game/Art/Ships and writes *_gold.png next to
them, with the same frames in the same places. Run it again if the dragon's frames change.
"""
import os

import numpy as np
from PIL import Image, ImageFilter

SHIPS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "_Game", "Art", "Ships")
CELL = 264
HEAD_END, HORN_END, HALF = 40, 56, 27          # pixels below the snout's tip, and to each side of it
DARK, MID, LIGHT, SHINE = ((92, 44, 6), (226, 146, 22), (255, 214, 84), (255, 250, 214))


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def gild(cell):
    rgb, alpha = cell[..., :3].astype(float), cell[..., 3]
    solid = alpha > 40
    if not solid.any():
        return cell
    ys, xs = np.nonzero(solid)
    top = ys.min()
    middle = xs[ys < top + 6].mean()
    y, x = np.mgrid[0:CELL, 0:CELL].astype(float)
    y -= top
    high, low = rgb.max(-1), rgb.min(-1)
    r, b = rgb[..., 0], rgb[..., 2]
    colour = (high - low) / np.maximum(high, 1)
    eye = smooth(colour, 0.35, 0.55) * (b > r)              # stays blue
    orange = smooth(colour, 0.6, 0.72) * (r > b) * solid    # the belly and the back spikes, with a little room around them
    orange = np.array(Image.fromarray((orange * 255).astype("uint8")).filter(ImageFilter.MaxFilter(5))) / 255
    orange *= smooth(y, HEAD_END - 16, HEAD_END - 12)
    horn = smooth(r - b, 6, 22) * (1 - smooth(y, HORN_END - 6, HORN_END))
    skin = 1 - smooth(y, HEAD_END - 14, HEAD_END)
    mask = np.maximum(skin, horn) * (np.abs(x - middle) < HALF) * (1 - eye) * (1 - orange)
    light = smooth(rgb @ (0.3, 0.59, 0.11), 30, 215)[..., None]
    stops = np.array((DARK, MID, LIGHT, SHINE), float)
    at = np.array((0.0, 0.42, 0.8, 1.0))
    gold = np.stack([np.interp(light[..., 0], at, stops[:, k]) for k in range(3)], -1)
    out = cell.copy()
    out[..., :3] = np.round(rgb + (gold - rgb) * mask[..., None])
    return out


def main():
    for name in ("cruise", "dash"):
        sheet = np.array(Image.open(os.path.join(SHIPS, f"kc_ship_dragon_{name}.png")).convert("RGBA"))
        for j in range(0, sheet.shape[0], CELL):
            for i in range(0, sheet.shape[1], CELL):
                sheet[j:j + CELL, i:i + CELL] = gild(sheet[j:j + CELL, i:i + CELL])
        Image.fromarray(sheet).save(os.path.join(SHIPS, f"kc_ship_dragon_{name}_gold.png"), optimize=True)


if __name__ == "__main__":
    main()
