"""Step 2 for the rocks (#83): shrinks the big Blender layers to game sprites and draws the previews.

    python Docs/rocks/source/export_rocks.py <tmp>      (needs Pillow and numpy)

Sprites are 32 px per unit and exactly 2 x Size wide, because Rock.cs fits the sprite's
width to the hit circle. Pieces are cropped; rocks_pieces.json says where each one sits.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
DOCS = os.path.dirname(HERE)
TMP = sys.argv[1]
INFO = json.load(open(os.path.join(TMP, "info.json")))
OVER, TINT = INFO["over"], INFO["tint"]
GOLD, MAGENTA, SPACE = "#ffd36a", "#ff3fc4", "#141a33"
PPU = 32

LAYERS = [key + end for key, r in INFO["rocks"].items()
          for end in ["", "_prime", *(f"_piece{i + 1}" for i in range(r["pieces"]))]] + ["comet_tail"]
if missing := [n for n in LAYERS if not os.path.exists(os.path.join(TMP, n + ".png"))]:
    sys.exit(f"Missing layers in {TMP}: {', '.join(missing)}\nRun build_rocks.py once without type names first.")
os.makedirs(os.path.join(DOCS, "sprites"), exist_ok=True)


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
    ch = [np.asarray(Image.fromarray(a[..., i]).resize((w, h), Image.BOX if a.shape[1] >= w else Image.BICUBIC)) for i in range(4)]
    return np.clip(np.stack(ch, -1), 0, 1)


def image(a):
    out = a.copy()
    out[..., :3] = np.divide(a[..., :3], a[..., 3:], out=np.zeros_like(a[..., :3]), where=a[..., 3:] > 1e-4)
    return Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


def tint(a, colour):
    """Multiply by a colour in linear light, as Unity does in a linear project."""
    al = a[..., 3:]
    c = np.divide(a[..., :3], al, out=np.zeros_like(a[..., :3]), where=al > 1e-4)
    c = to_srgb(to_lin(c) * to_lin(rgb(colour)))
    return np.concatenate([c * al, al], -1).astype(np.float32)


def over(dst, src, x=0, y=0):
    h, w = src.shape[:2]
    x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, dst.shape[1]), min(y + h, dst.shape[0])
    s = src[y0 - y:y1 - y, x0 - x:x1 - x]
    dst[y0:y1, x0:x1] = s + dst[y0:y1, x0:x1] * (1 - s[..., 3:])


def glow(mask, radius):
    """White crack plus a soft bloom, all in alpha, so one tint colours both."""
    a = mask[..., 3]
    im = Image.fromarray((a * 255).astype(np.uint8))
    soft = np.asarray(im.filter(ImageFilter.GaussianBlur(radius))).astype(np.float32) / 255
    al = np.clip(np.maximum(a, soft * 0.95), 0, 1)
    return np.repeat(al[..., None], 4, -1)


def primed(base, mask, colour):
    """Preview of the primed look: the crack mask in the prime colour, over the rock."""
    out = base.copy()
    over(out, tint(mask, colour))
    return out


pieces_json, big = {}, {}
for key, r in INFO["rocks"].items():
    px = round(r["size"] * 64)
    base, mask = load(key), load(key + "_prime")
    mask = glow(mask, base.shape[0] * 0.022)
    if r["kind"] != "cluster":      # keep the bloom on the rock; the cluster's is meant to spill past its core
        mask *= base[..., 3:]
    parts = [load(f"{key}_piece{i + 1}") for i in range(r["pieces"])]
    out = lambda a, n: image(a).save(os.path.join(DOCS, "sprites", f"kc_rock_{n}.png"))
    out(resize(base, px, px), key)
    out(resize(mask, px, px), key + "_prime")
    places = []
    for i, p in enumerate(parts):
        s = resize(p, px, px)
        ys, xs = np.where(s[..., 3] > 0.01)
        x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
        out(np.pad(s[y0:y1, x0:x1], ((2, 2), (2, 2), (0, 0))), f"{key}_piece{i + 1}")
        places.append(dict(x=round(float(((x0 + x1) / 2 - px / 2) / PPU), 3), y=round(float((px / 2 - (y0 + y1) / 2) / PPU), 3)))
    pieces_json["kc_rock_" + key] = places
    big[key] = (base, mask, parts, places)
json.dump(pieces_json, open(os.path.join(DOCS, "sprites", "rocks_pieces.json"), "w"), indent=1)
tail = load("comet_tail")
tail *= np.clip(np.linspace(0.12, 1.25, tail.shape[0]), 0, 1)[:, None, None].astype(np.float32)    # fades toward the tips
image(resize(tail, tail.shape[1] // OVER, tail.shape[0] // OVER)).save(os.path.join(DOCS, "sprites", "kc_rock_comet_tail.png"))


# ------------------------------------------------------------------ previews, all in game colours
def save(a, name):
    image(a).save(os.path.join(DOCS, f"preview_{name}.png"))


def blank(w, h, bg=None):
    a = np.zeros((h, w, 4), np.float32)
    if bg:
        a[..., :3], a[..., 3] = rgb(bg), 1
    return a


def comet_tail(px):
    """Tail tinted and scaled to fit a head px wide."""
    h = round(tail.shape[0] * px / tail.shape[1])
    return tint(resize(tail, px, h), "#2a8fa0")


for key, (base, mask, parts, places) in big.items():
    kind = INFO["rocks"][key]["kind"]
    n = 480
    b, m = tint(resize(base, n, n), TINT[kind]), resize(mask, n, n)
    save(b, key)
    save(primed(b, m, GOLD), key + "_gold")
    save(primed(b, m, MAGENTA), key + "_magenta")
    burst = blank(n, n)
    k = 0.74
    size = INFO["rocks"][key]["size"]
    for p, at in zip(parts, places):
        q = tint(resize(p, round(n * k), round(n * k)), TINT[kind])
        d = np.array([at["x"], -at["y"]])
        d = d / max(np.hypot(*d), 1e-3) * n * 0.115
        over(burst, q, round(n * (1 - k) / 2 + d[0]), round(n * (1 - k) / 2 + d[1]))
    save(burst, key + "_break")


def lineup(ppu, name, state=None, bg=SPACE, variant="a"):
    """Every type at its true relative size; the comet with its tail."""
    gap = 1.0
    w = round((sum(INFO["rocks"][f"{k}_{variant}"]["size"] * 2 + gap for k in INFO["order"]) + gap) * ppu)
    h = round(8.0 * ppu)
    a, x = blank(w, h, bg), gap
    for kind in INFO["order"]:
        key = f"{kind}_{variant}"
        size = INFO["rocks"][key]["size"]
        px = round(size * 2 * ppu)
        base, mask = big[key][:2]
        b = tint(resize(base, px, px), TINT[kind])
        if state:
            b = primed(b, resize(mask, px, px), state)
        cy = round(5.3 * ppu)
        if kind == "comet":
            t = comet_tail(px)
            over(a, t, round(x * ppu), round(cy + 0.2 * px / 2) - t.shape[0])
        over(a, b, round(x * ppu), cy - px // 2)
        x += size * 2 + gap
    save(a, name)


for state, tag in ((None, "normal"), (GOLD, "gold"), (MAGENTA, "magenta")):
    lineup(64, "lineup_" + tag, state)
    lineup(15.4, "phone_" + tag, state)     # camView 35 on a 1080 px tall phone
