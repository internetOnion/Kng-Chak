"""Background for the arena (#86): a nebula and two star layers.

    python Docs/background/source/build_background.py <nebula picture>      (needs Pillow and numpy)

<nebula picture> is "Nebula 3 4k_0.png" from "Space nebula HDRI panorama 360 skydome" by Aliaksandr.melas
(CC BY 4.0): https://sketchfab.com/3d-models/none-5764c31489ad4504a8e49e1cde22ed3a
It is 20 MB, so it isn't in the repo.
"""
import math, os, random, sys
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "sprites")
SECTION = (130, 250, 130 + 2048, 250 + 1024)        # the part of the panorama we use
TOP = 0.46          # haze never gets brighter than this, so rocks and glows stay in front
GAIN = 1.0
SPACE = "#0b0e20"   # darkest colour: a darker shade of the palette's #141a33


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)


def nebula(path, top=TOP, gain=GAIN):
    a = np.asarray(Image.open(path).convert("RGB").crop(SECTION)).astype(np.float32) / 255
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    white = np.clip((np.minimum(np.minimum(r, g), b) - 0.25) / 0.5, 0, 1)
    a = np.stack([r * (0.86 + 0.14 * white), g * (0.90 - 0.18 * white),     # white-hot cores turn pink
                  np.clip(b + 0.28 * r, 0, 1)], -1)                         # maroon haze leans to violet
    peak = a.max(-1, keepdims=True)
    a = a * top * (1 - np.exp(-peak * gain / top)) / np.maximum(peak, 1e-4)   # squash bright spots, keep their colour
    a = a + white[..., None] ** 2 * 0.30 * rgb("#ffd9f4")                      # the few star cores glow a little
    return 1 - (1 - rgb(SPACE)) * (1 - np.clip(a, 0, 1))


def stars(seed, count, size, bright, n=1024, big=2):
    """White stars on a clear picture that repeats without a seam."""
    rnd = random.Random(seed)
    a = np.zeros((n * big, n * big), np.float32)
    for _ in range(count):
        s = rnd.uniform(*size) * big
        x, y, k = rnd.uniform(0, n * big), rnd.uniform(0, n * big), rnd.uniform(*bright)
        m = math.ceil(s * 4)
        ix, iy = np.arange(int(x) - m, int(x) + m + 1), np.arange(int(y) - m, int(y) + m + 1)
        d = ((ix - x) ** 2)[None, :] + ((iy - y) ** 2)[:, None]
        at = np.ix_(iy % (n * big), ix % (n * big))
        a[at] = np.maximum(a[at], k * np.exp(-d / (2 * s * s)))
    a = a.reshape(n, big, n, big).mean((1, 3))
    return np.dstack([np.full((n, n, 3), 255, np.uint8), (a * 255 + 0.5).astype(np.uint8)])


def main():
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray((nebula(sys.argv[1]) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, "kc_bg_ember_nebula.png"))
    Image.fromarray(stars(4, 260, (0.45, 0.8), (0.25, 0.6)), "RGBA").save(os.path.join(OUT, "kc_bg_stars_far.png"))
    Image.fromarray(stars(9, 45, (0.8, 1.25), (0.5, 0.85)), "RGBA").save(os.path.join(OUT, "kc_bg_stars_near.png"))


if __name__ == "__main__":
    main()
