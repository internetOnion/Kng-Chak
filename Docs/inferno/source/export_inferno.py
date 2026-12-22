"""Step 2 for the Inferno (#84): game sprites and previews from the Blender parts.

    python Docs/inferno/source/export_inferno.py <tmp>      (needs Pillow and numpy)

<tmp> holds the pictures from render_inferno.py. Body, plates and core are 64 px per unit, the fire is 32.
Every sprite's middle goes on the boss's middle, except the plates: inferno_plates.json has their places.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter

DOCS = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TMP = sys.argv[1]
OUT = os.path.join(DOCS, "sprites")
GOLD, MAGENTA, SPACE = "#ffd36a", "#ff3fc4", "#1c1330"
PAD = 2
need = [f"body_{i}" for i in (1, 2, 3)] + [f"fire_{i}" for i in range(1, 7)] + \
       [f"{k}{e}" for k in [f"plate_{i}" for i in range(1, 7)] + [f"core_{i}" for i in (1, 2, 3)] for e in ("", "_prime")]
if missing := [n for n in need if not os.path.exists(os.path.join(TMP, n + ".png"))]:
    sys.exit("Missing parts, run render_inferno.py first: " + ", ".join(missing))
os.makedirs(OUT, exist_ok=True)
PARTS = {n: Image.open(os.path.join(TMP, n + ".png")).convert("RGBA") for n in need}


def glow(mask, base):
    """The cracks in white plus a soft halo, kept inside the part."""
    a = mask.getchannel("A")
    soft = np.asarray(a.filter(ImageFilter.GaussianBlur(9))).astype(np.float32) * 0.75
    a = np.maximum(np.asarray(a).astype(np.float32), soft) * (np.asarray(base.getchannel("A")).astype(np.float32) / 255)
    out = np.full((*a.shape, 4), 255, np.uint8)
    out[..., 3] = np.clip(a + 0.5, 0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def clean(im):
    """Clear pixels become plain transparent, so the files stay small."""
    a = np.array(im)
    a[a[..., 3] == 0] = 0
    return Image.fromarray(a, "RGBA")


for n in [n for n in need if n.endswith("_prime")]:
    PARTS[n] = glow(PARTS[n], PARTS[n[:-6]])
plates = {}
for i in range(1, 7):                   # each plate is cut out; its glow gets the same frame
    im, mask = PARTS[f"plate_{i}"], PARTS[f"plate_{i}_prime"]
    x0, y0, x1, y1 = im.getbbox()
    box = (x0 - PAD, y0 - PAD, x1 + PAD, y1 + PAD)
    clean(im.crop(box)).save(os.path.join(OUT, f"kc_inferno_plate_{i}.png"))
    clean(mask.crop(box)).save(os.path.join(OUT, f"kc_inferno_plate_{i}_prime.png"))
    plates[f"kc_inferno_plate_{i}"] = {"x": round(((box[0] + box[2]) / 2 - im.width / 2) / 64, 4),
                                       "y": round((im.height / 2 - (box[1] + box[3]) / 2) / 64, 4)}
json.dump(plates, open(os.path.join(OUT, "inferno_plates.json"), "w", newline="\n"), indent=2)
for n in need:
    if not n.startswith("plate"):
        clean(PARTS[n]).save(os.path.join(OUT, f"kc_inferno_{n}.png"))
for n in os.listdir(OUT):
    if n.endswith(".png"):
        im = Image.open(os.path.join(OUT, n))
        x0, y0, x1, y1 = im.getbbox()
        if n.endswith("_prime.png"):    # a glow has the frame of its part
            continue
        gap = min(x0, y0, im.width - x1, im.height - y1)
        if gap < PAD:
            sys.exit(f"{n} has only {gap} px of padding")


# ------------------------------------------------------------------ previews, built from the saved sprites
def sprite(name):
    return Image.open(os.path.join(OUT, f"kc_inferno_{name}.png")).convert("RGBA")


def tinted(im, colour):
    flat = Image.new("RGBA", im.size, colour)
    flat.putalpha(im.getchannel("A"))
    return flat


def boss(stage, ppu, have=(), primed=(), hits=None, core_glow=None, fire=1, turn=0.0, units=48):
    """The whole boss the way Unity stacks it. turn = degrees counter-clockwise that the fire trails from 'up'."""
    big = Image.new("RGBA", (units * 32, units * 32))

    def put(im, scale, x=0.0, y=0.0):
        im = im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS) if scale != 1 else im
        big.alpha_composite(im, (round(big.width / 2 + x * 32 - im.width / 2), round(big.height / 2 - y * 32 - im.height / 2)))
    put(sprite(f"fire_{fire}").rotate(turn, Image.BICUBIC), 1)
    put(sprite(f"body_{stage}"), 0.5)
    for i in have:
        at = plates[f"kc_inferno_plate_{i}"]
        put(sprite(f"plate_{i}"), 0.5, at["x"], at["y"])
        if i in primed:
            put(tinted(sprite(f"plate_{i}_prime"), primed[i]), 0.5, at["x"], at["y"])
    if hits is not None:
        put(sprite(f"core_{hits}"), 0.5)
        if core_glow:
            put(tinted(sprite(f"core_{hits}_prime"), core_glow), 0.5)
    return big.resize((round(units * ppu),) * 2, Image.LANCZOS) if ppu != 32 else big


def main():
    ALL = (1, 2, 3, 4, 5, 6)
    looks = [dict(stage=1, have=ALL), dict(stage=1, have=ALL, primed={3: GOLD, 5: MAGENTA}), dict(stage=2, have=(1, 3, 4)),
             dict(stage=3, hits=1), dict(stage=3, hits=2, core_glow=MAGENTA), dict(stage=3, hits=3)]
    ppu, w, h = 20, 700, 800
    sheet = Image.new("RGBA", (w * 3, h * 2), SPACE)
    for k, look in enumerate(looks):
        im = boss(ppu=ppu, fire=k + 1, **look)
        cell = im.crop((im.width // 2 - w // 2, im.height // 2 - h + 300, im.width // 2 + w // 2, im.height // 2 + 300))
        sheet.alpha_composite(cell, (k % 3 * w, k // 3 * h))
    sheet.convert("RGB").save(os.path.join(DOCS, "preview_phases.png"))

    frames = []
    for f in range(1, 7):
        fr = Image.new("RGBA", (1140, 440), SPACE)
        for k, look in enumerate((looks[0], looks[2], looks[4])):
            im = boss(ppu=11, fire=f, **look)
            fr.alpha_composite(im.crop((im.width // 2 - 190, im.height // 2 - 275, im.width // 2 + 190, im.height // 2 + 165)), (380 * k, 0))
        frames.append(fr.convert("RGB"))
    pal = frames[0].quantize(256, dither=Image.Dither.NONE)
    frames = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in frames]
    frames[0].save(os.path.join(DOCS, "preview_burning.gif"), save_all=True, append_images=frames[1:], duration=90, loop=0)


if __name__ == "__main__":
    main()
