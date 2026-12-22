"""Step 2 for the planet (#82, #42): game sprites and previews from the Blender layers.

    python Docs/planet/source/export_planet.py <tmp>      (needs Pillow and numpy)

<tmp> holds the pictures from render_planet.py. Surface, buildings and clouds are 64 px per unit
(1280 px = the planet's 20 units). Shadow, atmosphere and shield are smooth or simple: 32 px per unit.
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw

DOCS = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SPACE, ATMOS, SHADE, SHIELD = "#141a33", "#4fd8e8", "#0a0f2c", "#b4f2ff"
PX = 1280
RIM = 1 - 2 / 640                                   # 2 px of padding, as the art guide asks
SPAN = {"surface": 1.0, "buildings": 1.2, "clouds": 1.0, "shadow": 1.0, "atmosphere": 1.5, "shield": 1.32}
SHIELD_R, SHIELD_W, SHIELD_N = 1.24, 0.046, 25      # ring radius, half width, plates (one per 1% of shield, #63)


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)


def to_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def load(path):
    a = np.array(Image.open(path).convert("RGBA")).astype(np.float32) / 255
    a[..., :3] *= a[..., 3:]                        # colours are kept multiplied by alpha from here on
    return a


def resize(a, w):
    if a.shape[1] == w:
        return a
    h = round(a.shape[0] * w / a.shape[1])
    ch = [np.asarray(Image.fromarray(a[..., i]).resize((w, h), Image.LANCZOS)) for i in range(4)]
    return np.clip(np.stack(ch, -1), 0, 1)


def image(a):
    out = a.copy()
    out[..., :3] = np.divide(a[..., :3], a[..., 3:], out=np.zeros_like(a[..., :3]), where=a[..., 3:] > 1e-4)
    return Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


def tint(a, colour):
    """Multiply by a colour in linear light, as Unity does in a linear project."""
    al = a[..., 3:]
    c = np.divide(a[..., :3], al, out=np.zeros_like(a[..., :3]), where=al > 1e-4)
    return np.concatenate([to_srgb(to_lin(c) * to_lin(rgb(colour))) * al, al], -1).astype(np.float32)


def over(dst, src, at=None):
    h, w = src.shape[:2]
    x, y = at or ((dst.shape[1] - w) // 2, (dst.shape[0] - h) // 2)
    x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, dst.shape[1]), min(y + h, dst.shape[0])
    s = src[y0 - y:y1 - y, x0 - x:x1 - x]
    dst[y0:y1, x0:x1] = s + dst[y0:y1, x0:x1] * (1 - s[..., 3:])


def field(n, span):
    """x, y and radius per pixel; span = half the canvas in planet radii. y points up."""
    c = (np.arange(n) + 0.5) / n * 2 * span - span
    x, y = np.meshgrid(c, -c)
    return x, y, np.hypot(x, y)


def disc(d, soft):
    """1 inside (d < 0), 0 outside, with a one-pixel smooth edge."""
    return np.clip(0.5 - d / soft, 0, 1)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def flat(alpha, colour="#ffffff"):
    a = np.asarray(alpha, np.float32)[..., None]
    return np.concatenate([rgb(colour) * a, a], -1).astype(np.float32)


# ------------------------------------------------------------------ sprites
def make_shadow(n=640):
    """The top-left light: a soft night side, and haze along the lit edge. Lies still on the spinning planet."""
    x, y, r = field(n, 1)
    inside = disc(r - RIM, 2 / n)
    z = np.sqrt(np.clip(1 - r * r, 0, 1))
    lit = (-0.55 * x + 0.62 * y + 0.56 * z) / math.sqrt(0.55 ** 2 + 0.62 ** 2 + 0.56 ** 2)
    a = flat(0.74 * (1 - smooth(-0.50, 0.62, lit)) * inside, SHADE)
    over(a, flat(0.55 * smooth(0.80, 1.0, r) ** 1.5 * smooth(-0.35, 0.7, lit) * inside, "#a5e6f7"))
    return a


def make_atmosphere(n=960):
    """A soft white glow behind the planet, tinted cyan in Unity. It is gone before the shield starts."""
    _, _, r = field(n, 1.5)
    glow = 0.80 * np.exp(-np.clip(r - 0.99, 0, None) / 0.050) * (1 - smooth(1.08, 1.18, r))
    return flat(glow * (1 - disc(r - 0.97, 3 / n)))


def make_shield(n=845, big=4):
    """Bevelled plates, lit from the centre so they read at any angle. Plate 0 is at the top."""
    im = Image.new("RGBA", (n * big, n * big))
    d = ImageDraw.Draw(im)

    def at(r, a):
        return (n * big / 2 * (1 + r * math.cos(a) / 1.32), n * big / 2 * (1 - r * math.sin(a) / 1.32))
    for i in range(SHIELD_N):
        a0, a1 = (math.pi / 2 + math.tau * (i + s) / SHIELD_N for s in (-0.42, 0.42))
        tip, m = (a1 - a0) * 0.10, SHIELD_W * 0.45
        r0, r1 = SHIELD_R - SHIELD_W, SHIELD_R + SHIELD_W
        mid = [a0 + tip + (a1 - a0 - 2 * tip) * k / 6 for k in range(7)]
        arc = lambda r: [at(r, a) for a in mid]
        d.polygon([at(SHIELD_R, a0), *arc(r0), at(SHIELD_R, a1), *arc(r1)[::-1]], "#d2d2d2")
        d.polygon(arc(r0) + arc(r0 + m)[::-1], "#ffffff")
        d.polygon(arc(r1 - m) + arc(r1)[::-1], "#a0a0a0")
    a = np.array(im).astype(np.float32) / 255
    a[..., :3] *= a[..., 3:]
    return resize(a, n)


def make_layers(tmp):
    layers = {n: resize(load(os.path.join(tmp, n + ".png")), round(PX * SPAN[n])) for n in ("surface", "buildings", "clouds")}
    _, _, r = field(PX, 1)
    circle = disc(r - RIM, 2 / PX)[..., None].astype(np.float32)
    layers["surface"] = layers["surface"] * circle
    layers["clouds"] = layers["clouds"] * circle
    return layers | {"shadow": make_shadow(), "atmosphere": make_atmosphere(), "shield": make_shield()}


# ------------------------------------------------------------------ previews in game colours
def turned(a, deg):
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").rotate(deg, Image.BICUBIC)
    return np.asarray(im).astype(np.float32) / 255


SIZED = {}


def scene(look, size, span, angle=0.0, clouds=True, ring=False, buildings=True, orbit=True):
    """The planet as the game stacks it. span = half the picture in planet radii."""
    a = flat(np.ones((size, size)), SPACE)
    _, _, r = field(size, span)
    p = 2 * span / size
    if orbit:       # drawn from code by ArenaRings in the game
        over(a, flat(disc(r - 1.45, p) * (1 - disc(r - 1.0, p)) * 0.07, ATMOS))
        over(a, flat(disc(np.abs(r - 1.45) - 0.0075, p) * 0.6, ATMOS))

    def put(name, turn=0.0):
        w = round(size * SPAN[name] / span)
        if (name, w) not in SIZED:
            SIZED[name, w] = resize(look[name], w)
        over(a, turned(SIZED[name, w], turn) if turn else SIZED[name, w])
    put("atmosphere")
    put("surface", angle)
    if clouds:
        put("clouds", angle * 2)
    put("shadow")
    if buildings:   # above the shadow: they stick out past its edge, which would cut them in two
        put("buildings", angle)
    if ring:
        put("shield")
    return a


def save(a, name):
    image(a).convert("RGB").save(os.path.join(DOCS, f"preview_{name}.png"))


def main():
    os.makedirs(os.path.join(DOCS, "sprites"), exist_ok=True)
    raw = make_layers(sys.argv[1])
    names = {"surface": "kc_planet_ember_surface", "buildings": "kc_planet_ember_buildings", "clouds": "kc_planet_ember_clouds",
             "shadow": "kc_planet_shadow", "atmosphere": "kc_planet_atmosphere", "shield": "kc_planet_shield"}
    for n, a in raw.items():
        image(a).save(os.path.join(DOCS, "sprites", names[n] + ".png"))
    s = raw["shield"]           # the top plate on its own, to show any amount by turning copies
    k = s.shape[0]
    ys, xs = np.where(s[..., 3] * (np.abs(np.arange(k)[None, :] - k / 2) < k * 0.062) * (np.arange(k)[:, None] < k / 4) > 0.01)
    image(np.pad(s[ys.min():ys.max() + 1, xs.min():xs.max() + 1], ((2, 2), (2, 2), (0, 0)))).save(
        os.path.join(DOCS, "sprites", "kc_planet_shield_plate.png"))

    look = raw | {"atmosphere": tint(raw["atmosphere"], ATMOS), "shield": tint(raw["shield"], SHIELD)}
    save(scene(look, 900, 1.6), "ember")
    save(scene(look, 900, 1.6, ring=True), "ember_shield")
    for n, a in look.items():   # for preview.html
        image(resize(a, round(640 * SPAN[n]))).save(os.path.join(DOCS, f"preview_layer_{n}.png"))
    strip = flat(np.ones((330, 330 * 6)), "#2a3154")
    for i, a in enumerate(raw.values()):
        over(strip, resize(a, 300), (330 * i + 15, 15))
    save(strip, "layers")

    frames = [image(scene(look, 360, 1.6, angle=i * 6.0)).convert("RGB") for i in range(60)]     # one full turn
    pal = frames[0].quantize(256, dither=Image.Dither.NONE)
    frames = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in frames]
    frames[0].save(os.path.join(DOCS, "preview_spin.gif"), save_all=True, append_images=frames[1:], duration=80, loop=0)


if __name__ == "__main__":
    main()
