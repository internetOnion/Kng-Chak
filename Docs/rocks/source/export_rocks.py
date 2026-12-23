"""Step 3 for the rocks (#83): shrinks the big Blender layers to game sprites and draws the previews.

    python Docs/rocks/source/export_rocks.py <tmp>      (needs Pillow and numpy)

Sprites are 32 px per unit and exactly 2 x Size wide, because Rock.cs fits the sprite's
width to the hit circle. Pieces are cropped; rocks_pieces.json says where each one sits.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
DOCS = os.path.dirname(HERE)
SPRITES = os.path.join(DOCS, "sprites")
TMP = sys.argv[1]
SIZE = {"shard": 0.85, "rock": 1.4, "comet": 1.1, "iron": 1.8, "cluster": 2.4, "golden": 1.4}     # as in build_rocks.py
PIECES = {"shard": 2, "rock": 4, "comet": 3, "iron": 3, "cluster": 3, "golden": 3}
GOLD, MAGENTA, SPACE, TAIL_TINT = "#ffd36a", "#ff3fc4", "#141a33", "#2a8fa0"
PPU = 32
KEYS = [(f"{k}_{v}", k) for k in SIZE for v in "abc"]

LAYERS = [key + end for key, k in KEYS
          for end in ["", "_prime", *([f"_piece{i + 1}" for i in range(3)] if k == "cluster" else [])]]
if missing := [n for n in LAYERS if not os.path.exists(os.path.join(TMP, n + ".png"))]:
    sys.exit(f"Missing layers in {TMP}: {', '.join(missing)}\nRun build_rocks.py for those types first.")
os.makedirs(SPRITES, exist_ok=True)


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])


def to_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def load(name):
    """Premultiplied float RGBA, 0..1."""
    a = np.asarray(Image.open(os.path.join(TMP, name + ".png")).convert("RGBA")).astype(np.float32) / 255
    a = a.copy()
    a[..., :3] *= a[..., 3:]
    return a


def resize(a, w, h):
    how = Image.BOX if a.shape[1] >= w else Image.BICUBIC
    return np.clip(np.stack([np.asarray(Image.fromarray(a[..., i]).resize((w, h), how)) for i in range(4)], -1), 0, 1)


def image(a):
    out = a.copy()
    out[..., :3] = np.divide(a[..., :3], a[..., 3:], out=np.zeros_like(a[..., :3]), where=a[..., 3:] > 1e-4)
    return Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


def tint(a, colour):
    """Multiply by a colour in linear light, as Unity does in a linear project."""
    al = a[..., 3:]
    c = np.divide(a[..., :3], al, out=np.zeros_like(a[..., :3]), where=al > 1e-4)
    return np.concatenate([to_srgb(to_lin(c) * to_lin(rgb(colour))) * al, al], -1).astype(np.float32)


def over(dst, src, x=0, y=0):
    h, w = src.shape[:2]
    x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, dst.shape[1]), min(y + h, dst.shape[0])
    s = src[y0 - y:y1 - y, x0 - x:x1 - x]
    dst[y0:y1, x0:x1] = s + dst[y0:y1, x0:x1] * (1 - s[..., 3:])


def blur(a, radius):
    return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radius))).astype(np.float32) / 255


# ------------------------------------------------------------------ pieces and glow
def break_up(shape, count, kind, rnd):
    """Which piece each pixel belongs to, and how close it is to a break (1 on the line, 0 away from it)."""
    n = shape.shape[0]
    ys, xs = np.mgrid[0:n, 0:n] / n * 2 - 1
    warp = [np.asarray(Image.fromarray(rnd.uniform(-1, 1, (s, s)).astype(np.float32)).resize((n, n), Image.BICUBIC)) * k
            for s, k in ((6, 0.13), (6, 0.13), (17, 0.07), (17, 0.07))]
    x, y = xs + warp[0] + warp[2], ys + warp[1] + warp[3]
    inside = shape > 0.5
    if kind == "shard":     # snaps across the middle of its long side
        pts = np.stack([xs[inside], ys[inside]])
        way = np.linalg.eigh(np.cov(pts))[1][:, 1]
        seeds = [way * 0.4, way * -0.4]
    else:
        turn = rnd.uniform(0, 2 * np.pi)
        angles = [turn + i * 2 * np.pi / count + rnd.uniform(-0.25, 0.25) for i in range(count)]
        seeds = [np.array([np.cos(a), np.sin(a)]) * rnd.uniform(0.42, 0.55) for a in angles]
    d = np.sort(near := np.stack([np.hypot(x - s[0], y - s[1]) for s in seeds]), axis=0)
    return near.argmin(0), np.clip(1 - (d[1] - d[0]) / 0.09, 0, 1)


def make_pieces(base, count, kind, rnd):
    owner, line = break_up(base[..., 3], count, kind, rnd)
    parts = []
    for i in range(count):
        cut = np.asarray(Image.fromarray(((owner == i) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1))).astype(np.float32)[..., None] / 255
        p = base * cut
        p[..., :3] *= (1 - 0.6 * line)[..., None]       # the broken side is in shadow, so the piece looks thick
        parts.append(p)
    return parts, np.clip((line - 0.55) / 0.25, 0, 1)


def glow(mask, lines, base):
    """The lit craters and cracks, the lines it will break along, and a soft bloom: all in alpha, so one tint colours it."""
    lit = mask[..., 0]                                  # already multiplied by alpha
    if lines is not None:
        lit = np.maximum(lit, lines * 0.9)
    al = np.maximum(lit, blur(lit, base.shape[0] * 0.022) * 0.95) * base[..., 3]
    return np.repeat(np.clip(al, 0, 1)[..., None], 4, -1).astype(np.float32)


def comet_tail():
    """A wake of glowing gas, widest behind the head and breaking into streaks. White, so TailTint colours it. Points up."""
    w, h, big = 70, 162, 6
    rnd = np.random.RandomState(4)
    ys, xs = np.mgrid[0:h * big, 0:w * big]
    up, side = 1 - ys / (h * big), xs / (w * big) * 2 - 1       # up: 0 at the head, 1 at the tip
    sway = 0.10 * np.sin(up * 5.5 + 0.6) * up
    across = (side - sway) / (0.86 * (1 - up) ** 0.55 + 0.03)
    body = np.clip(1 - np.abs(across) ** 2.4, 0, 1)

    def streaks(columns, rows):
        g = Image.fromarray(rnd.uniform(0, 1, (rows, columns)).astype(np.float32)).resize((w * big, h * big), Image.BICUBIC)
        g, col = np.asarray(g), np.clip((across * 0.5 + 0.5) * (w * big - 1), 0, w * big - 1).astype(int)
        return np.clip(g[ys, col], 0, 1)
    strands = np.clip(streaks(9, 5) * 0.65 + streaks(22, 7) * 0.55, 0, 1)
    core = np.exp(-(across / 0.34) ** 2) * (1 - up) ** 0.8
    a = body * np.clip(strands * (0.35 + 0.65 * (1 - up)) + core * 0.75, 0, 1) * np.clip((1 - up) * 1.5, 0, 1) * np.clip(up * 18, 0, 1)
    light = np.clip(0.72 + 0.5 * core, 0, 1)
    return np.stack([light * a] * 3 + [a], -1).astype(np.float32)


# ------------------------------------------------------------------ sprites
def out(a, name):
    image(a).save(os.path.join(SPRITES, f"kc_rock_{name}.png"), optimize=True)


places, big = {}, {}
for number, (key, kind) in enumerate(KEYS):
    px = round(SIZE[kind] * 64)
    base, mask, lines = load(key), load(key + "_prime"), None
    if kind == "cluster":
        parts = [load(f"{key}_piece{i + 1}") for i in range(3)]
    else:
        parts, lines = make_pieces(base, PIECES[kind], kind, np.random.RandomState(300 + number))
    mask = glow(mask, lines, base)
    out(resize(base, px, px), key)
    out(resize(mask, px, px), key + "_prime")
    at = []
    for i, p in enumerate(parts):
        s = resize(p, px, px)
        ys, xs = np.where(s[..., 3] > 0.01)
        x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
        out(np.pad(s[y0:y1, x0:x1], ((2, 2), (2, 2), (0, 0))), f"{key}_piece{i + 1}")
        at.append(dict(x=round(float(((x0 + x1) / 2 - px / 2) / PPU), 3), y=round(float((px / 2 - (y0 + y1) / 2) / PPU), 3)))
    places["kc_rock_" + key] = at
    big[key] = (base, mask, parts, at)
json.dump(places, open(os.path.join(SPRITES, "rocks_pieces.json"), "w"), indent=1)
tail = comet_tail()
out(resize(tail, 70, 162), "comet_tail")


# ------------------------------------------------------------------ previews
def save(a, name):
    image(a).save(os.path.join(DOCS, f"preview_{name}.png"), optimize=True)


def primed(base, mask, colour):
    a = base.copy()
    over(a, tint(mask, colour))
    return a


for key, (base, mask, parts, at) in big.items():
    n = 480
    b, m = resize(base, n, n), resize(mask, n, n)
    save(b, key)
    save(primed(b, m, GOLD), key + "_gold")
    save(primed(b, m, MAGENTA), key + "_magenta")
    burst, k = np.zeros((n, n, 4), np.float32), 0.74
    for p, spot in zip(parts, at):
        d = np.array([spot["x"], -spot["y"]])
        d = d / max(np.hypot(*d), 1e-3) * n * 0.115
        over(burst, resize(p, round(n * k), round(n * k)), round(n * (1 - k) / 2 + d[0]), round(n * (1 - k) / 2 + d[1]))
    save(burst, key + "_break")


def lineup(ppu, name, state=None, variant="a"):
    """Every type at its true relative size; the comet with its tail."""
    gap = 1.0
    w, h = round((sum(s * 2 + gap for s in SIZE.values()) + gap) * ppu), round(8.0 * ppu)
    a, x = np.zeros((h, w, 4), np.float32), gap
    a[..., :3], a[..., 3] = rgb(SPACE), 1
    for kind, size in SIZE.items():
        px, cy = round(size * 2 * ppu), round(5.3 * ppu)
        base, mask = (resize(l, px, px) for l in big[f"{kind}_{variant}"][:2])
        if kind == "comet":
            t = tint(resize(tail, px, round(162 * px / 70)), TAIL_TINT)
            over(a, t, round(x * ppu), round(cy + 0.2 * px / 2) - t.shape[0])
        over(a, primed(base, mask, state) if state else base, round(x * ppu), cy - px // 2)
        x += size * 2 + gap
    save(a, name)


for state, tag in ((None, "normal"), (GOLD, "gold"), (MAGENTA, "magenta")):
    lineup(64, "lineup_" + tag, state)
    lineup(15.4, "phone_" + tag, state)     # camView 35 on a 1080 px tall phone
