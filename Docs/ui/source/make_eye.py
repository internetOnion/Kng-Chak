"""The dragon eye in the middle of the Kng Chak logo (#94), drawn from noise: no photos used.

    python Docs/ui/source/make_eye.py

Writes eye.png (640 px, round, clear outside).
"""
import os
import numpy as np
from PIL import Image

N = 640
RAMP = ("#120d0a", "#2b2113", "#41491c", "#5f7f2b", "#93b440", "#e0c766", "#fff4cf")      # soil, moss, leaf, amber


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float64)


def noise(u, v, seed, wrap):
    """Smooth noise that repeats every `wrap` steps along u, so there is no seam round the eye."""
    g = np.random.default_rng(seed).random((wrap, 64))
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    a, b = u - i, v - j
    a, b = a * a * (3 - 2 * a), b * b * (3 - 2 * b)
    at = lambda p, q: g[(i + p) % wrap, (j + q) % 64]
    return (at(0, 0) * (1 - a) + at(1, 0) * a) * (1 - b) + (at(0, 1) * (1 - a) + at(1, 1) * a) * b


def heat_map(scale=1.5):
    """How hot each point is, 0 to 1, and where the wet shine sits."""
    n = round(N * scale)
    y, x = np.mgrid[0:n, 0:n]
    x, y = (x + .5) / n * 2 - 1, 1 - (y + .5) / n * 2
    r, tau = np.hypot(x, y), 2 * np.pi
    # coordinates that spread out from a standing slit: m = away from it, a = round it
    w = np.arccosh((y + 1j * x) / .70 + 0j)
    m, a = np.abs(w.real), (np.where(w.real < 0, -w.imag, w.imag) / tau) % 1

    def layered(ku, kv, seed, du=0.0, dv=0.0):
        s, amp = 0, 0
        for o in range(4):
            q = .55 ** o
            s, amp = s + q * noise((a * ku + du) * 2 ** o, (m * kv + dv) * 2 ** o + 7, seed + o, ku * 2 ** o), amp + q
        return s / amp
    bend, puff = layered(9, 3, 40) - .5, layered(6, 3.5, 60) - .5
    ridge = lambda q, p: np.clip(1 - np.abs(q - .5) * 2, 0, 1) ** p
    fibres = ridge(layered(44, 2.2, 1, bend * 3.4, puff), 3.2)              # threads running out from the pupil
    web = ridge(layered(17, 4, 20, bend * 2.4, puff * 2), 5)             # bright strands across them
    cloud = layered(10, 3, 80, bend * 2, puff * 2)
    slit = .27 * np.abs(np.sin(a * tau)) ** .80 + .03 * (layered(14, 1, 90) - .5)      # a pointed almond
    out = m - slit
    rim = np.exp(-np.clip(out, 0, None) / .10)
    fade = 1 - np.clip((r - .70 - .34 * (cloud - .5)) / .30, 0, 1) ** 1.3     # wisps thin out into space at the edge
    heat = (.17 + .62 * fibres + .46 * web + .34 * (cloud - .35) + .62 * rim) * (.62 + .38 * np.exp(-out * 1.1)) * (.10 + .90 * fade)
    k = np.clip(out / .022, 0, 1)
    heat = heat * k + (1 - k) * .015                                        # the pupil
    stars, g = np.zeros((n, n)), np.random.default_rng(5)
    for sx, sy, size in zip(*g.uniform(-1, 1, (2, 260)), g.uniform(.003, .008, 260)):
        stars = np.maximum(stars, np.clip(1.6 - np.hypot(x - sx, y - sy) / size, 0, 1)) if .74 < np.hypot(sx, sy) < .97 else stars
    heat = np.maximum(heat, stars * .6 * (heat < .25))
    heat *= 1 - .55 * np.clip((r - .86) / .14, 0, 1) ** 1.5                 # the socket shades the edge
    glint = np.clip(1 - np.hypot((x + .43) / .13, (y - .50) / .07) ** 2, 0, 1) ** .6 * .42      # wet shine, top left
    return heat, glint, np.clip((1 - r) * n / 2, 0, 1)


def eye():
    heat, glint, alpha = heat_map()
    cols = np.array([rgb(c) for c in RAMP])
    pos = np.clip(heat, 0, 1) * (len(cols) - 1)
    lo = np.minimum(pos.astype(int), len(cols) - 2)
    img = cols[lo] + (cols[lo + 1] - cols[lo]) * (pos - lo)[..., None]
    img = img + (cols[-1] - img) * glint[..., None]
    img = np.dstack([img, 255 * alpha])
    return Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGBA").resize((N, N), Image.LANCZOS)


if __name__ == "__main__":
    eye().save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "eye.png"))
