"""Draws the greyscale placeholder sprites for #22 (256 px, 2 px padding, cel shading lit from the top left).
Usage: python -I make_placeholders.py <out_dir>"""
import math
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter

SS = 4                     # supersampling
N = 256 * SS
PAD = 2 * SS
C = N / 2
R = C - PAD

BASE, SHADOW, LIGHT = 200, 140, 245   # greyscale tones; Unity tints them with RockType.Tint


def mask():
    return Image.new("L", (N, N), 0)


def poly(points):
    m = mask()
    ImageDraw.Draw(m).polygon([(C + x * R, C - y * R) for x, y in points], fill=255)
    return m


def circle(cx, cy, r, m=None):
    m = m or mask()
    ImageDraw.Draw(m).ellipse([C + (cx - r) * R, C - (cy + r) * R, C + (cx + r) * R, C - (cy - r) * R], fill=255)
    return m


def shade(m, rim=0.07):
    """Base tone, a shadow rim on the bottom right and a highlight rim on the top left."""
    k = int(rim * R)
    up_left = ImageChops.offset(m, -k, -k)        # the shape moved toward the light
    down_right = ImageChops.offset(m, k, k)
    shadow = ImageChops.subtract(m, up_left)      # parts not covered when moved up-left: bottom-right edge
    light = ImageChops.subtract(m, down_right)    # top-left edge
    grey = Image.new("L", (N, N), BASE)
    grey.paste(SHADOW, mask=shadow)
    grey.paste(LIGHT, mask=light)
    img = Image.merge("RGBA", (grey, grey, grey, m))
    return img.resize((256, 256), Image.LANCZOS)


def lumpy(n, lo, hi, seed):
    pts = []
    for i in range(n):
        a = math.pi / 2 + i * 2 * math.pi / n
        r = lo + (hi - lo) * ((math.sin(seed * 12.9898 + i * 78.233) * 43758.5453) % 1)
        pts.append((math.cos(a) * r, math.sin(a) * r))
    return pts


def rock():      # round, lumpy boulder
    return poly(lumpy(9, 0.74, 1.0, 3))


def shard():     # thin, sharp splinter, leaning
    return poly([(0.10, 1.0), (0.42, 0.18), (-0.05, -1.0), (-0.40, 0.05)])


def comet():     # teardrop: round head, point trailing up
    m = circle(0, -0.30, 0.68)
    ImageDraw.Draw(m).polygon([(C - 0.62 * R, C + 0.0 * R), (C, C - 1.0 * R), (C + 0.62 * R, C + 0.0 * R)], fill=255)
    return m


def iron():      # block with cut corners: the only square-shouldered rock
    w, h, c = 0.92, 0.84, 0.26
    return poly([(-w + c, h), (w - c, h), (w, h - c), (w, -h + c), (w - c, -h), (-w + c, -h), (-w, -h + c), (-w, h - c)])


def cluster():   # a bunch of small round lumps stuck together
    m = mask()
    for cx, cy, r in [(-0.45, 0.30, 0.48), (0.42, 0.38, 0.50), (0.0, -0.45, 0.52), (0.05, 0.12, 0.40)]:
        circle(cx, cy, r, m)
    return m


def ship():      # arrowhead pointing up (transform.up is the nose), notched back
    return poly([(0.0, 1.0), (0.80, -0.92), (0.0, -0.45), (-0.80, -0.92)])


def flame():     # cone pointing down from the top edge; pivot at the top so it hangs behind the ship
    m = poly([(-0.42, 1.0), (0.42, 1.0), (0.0, -1.0)])
    core = poly([(-0.20, 1.0), (0.20, 1.0), (0.0, 0.0)])
    grey = Image.new("L", (N, N), 170)
    grey.paste(255, mask=core)
    img = Image.merge("RGBA", (grey, grey, grey, m.filter(ImageFilter.GaussianBlur(SS * 2))))
    return img.resize((256, 256), Image.LANCZOS)


if __name__ == "__main__":
    out = sys.argv[1]
    sprites = {
        "kc_rock_rock_placeholder": shade(rock()),
        "kc_rock_shard_placeholder": shade(shard()),
        "kc_rock_comet_placeholder": shade(comet()),
        "kc_rock_iron_placeholder": shade(iron()),
        "kc_rock_cluster_placeholder": shade(cluster()),
        "kc_placeholder_triangle": shade(ship()),
        "kc_vfx_flame_placeholder": flame(),
    }
    sheet = Image.new("RGBA", (256 * len(sprites), 300), (20, 26, 51, 255))
    for i, (name, img) in enumerate(sprites.items()):
        img.save(f"{out}/{name}.png", optimize=True)
        sheet.alpha_composite(img, (256 * i, 0))
        ImageDraw.Draw(sheet).text((256 * i + 8, 270), name.replace("kc_", ""), fill=(220, 230, 240, 255))
    sheet.save(f"{out}/_contact_sheet.png")
    print("ok", len(sprites))
