"""Kng Chak style tile: lays the Blender renders out as a landscape phone frame and an overview sheet.

Run from the repo root after build_sprites.py:
    python Docs/style-tile/source/compose_tile.py

Writes:
- Docs/style-tile/kc_styletile_ember_cam35.png  one 2340 x 1080 phone screen at camView 35, to view on a phone
- Docs/style-tile/kc_styletile_ember.png        the overview: the phone screen plus the asset sheet

Everything in the phone frame is placed in world units and converted the way ArenaCamera does it:
a landscape screen's short side (1080 px) shows 2 x camView = 70 units, so 1 unit = 15.4 px.
Rocks are tinted the way Rock.ApplyDefinition does it: sprite colour x RockType Tint.
The flame, glows, rings and HUD are drawn here as previews; in Unity they are shaders, particles and uGUI.
"""

import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TILE = os.path.join(ROOT, "Docs", "style-tile")
RENDERS = os.path.join(TILE, "renders")
FONT_PATH = os.path.join(ROOT, "Assets", "_Game", "Art", "UI", "Fonts", "Jost[wght].ttf")

SCREEN_W, SCREEN_H = 2340, 1080
CAM_VIEW = 35
PX = SCREEN_H / (2 * CAM_VIEW)          # px per world unit on screen, 15.43
CAM_CENTRE = (9.0, 2.0)                  # where ArenaCamera looks, in world units
SPRITE_PPU, PLANET_PPU = 32, 64

# Palette (Docs/kng-chak-art-guide.md)
SPACE, SPACE_DARK = "#141a33", "#0e0f22"
ATMOS = "#4fd8e8"
HEAT = {
    "soft": ("#ffb347", "#ff5a1f", "#c0260f"),
    "boost": ("#ffffff", "#ffe08a", "#ffa030"),
    "slingshot": ("#f2ffff", "#7fe6ff", "#2f7dff"),
    "stunned": ("#9aa0aa", "#6a707c", "#40444d"),
}
PRIME_GOLD, PRIME_MAGENTA = "#ffc733", "#ff33cc"
# RockType_*.asset Tint and Size
ROCKS = {
    "shard": ("#c49a74", 0.85),
    "rock": ("#b08a68", 1.4),
    "comet": ("#bff6ff", 1.1),
    "iron": ("#5d6b7d", 1.8),
    "cluster": ("#8a5a7a", 2.4),
}
TEXT, TEXT_DIM = "#f2f4fa", "#8f97b8"


def rgb(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def font(size, weight=500):
    f = ImageFont.truetype(FONT_PATH, size)
    try:
        f.set_variation_by_axes([weight])
    except (OSError, AttributeError):
        pass
    return f


def load(name):
    return Image.open(os.path.join(RENDERS, name + ".png")).convert("RGBA")


def tint(img, hex_colour):
    """Sprite x Tint, like a SpriteRenderer's colour."""
    a = np.asarray(img).astype(np.float32)
    t = np.array(rgb(hex_colour)[:3], dtype=np.float32) / 255
    a[..., :3] *= t
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def w2s(x, y):
    """World units -> screen pixels (y up in the world, down on screen)."""
    return (SCREEN_W / 2 + (x - CAM_CENTRE[0]) * PX, SCREEN_H / 2 - (y - CAM_CENTRE[1]) * PX)


def paste_centred(canvas, img, centre, angle=0.0):
    if angle:
        img = img.rotate(angle, resample=Image.BICUBIC, expand=True)
    canvas.alpha_composite(img, (round(centre[0] - img.width / 2), round(centre[1] - img.height / 2)))


def place_sprite(canvas, img, world_pos, ppu, angle=0.0):
    scale = PX / ppu
    img = img.resize((max(1, round(img.width * scale)), max(1, round(img.height * scale))), Image.LANCZOS)
    paste_centred(canvas, img, w2s(*world_pos), angle)


def glow_layer(size, draw_fn, blur, strength=1.0):
    """Draws with draw_fn on an empty layer, blurs it, and returns blur + sharp copy."""
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(layer))
    glow = layer.filter(ImageFilter.GaussianBlur(blur))
    if strength != 1.0:
        a = np.asarray(glow).astype(np.float32)
        a[..., 3] = (a[..., 3] * strength).clip(0, 255)
        glow = Image.fromarray(a.astype(np.uint8), "RGBA")
    glow.alpha_composite(layer)
    return glow


def flame(length_px, width_px, colours, blur=10):
    """A flame preview pointing down (+y on screen): three nested teardrops plus a glow.
    In Unity this is the flame shader (#81)."""
    w, h = round(width_px * 2 + blur * 4), round(length_px + width_px + blur * 4)
    cx, top = w / 2, blur * 2 + width_px * 0.3

    def tear(d, scale, colour):
        r = width_px / 2 * scale
        pts = []
        for i in range(25):
            a = math.pi * i / 24
            pts.append((cx + math.cos(a) * r, top + r - math.sin(a) * r * 0.6))
        pts.append((cx, top + r + length_px * scale))
        d.polygon(pts, fill=rgb(colour))

    def draw(d):
        tear(d, 1.0, colours[2])
        tear(d, 0.7, colours[1])
        tear(d, 0.4, colours[0])

    return glow_layer((w, h), draw, blur, 1.4)


def stars(canvas, seed, count, size_range, alpha_range):
    rnd = random.Random(seed)
    d = ImageDraw.Draw(canvas)
    for _ in range(count):
        x, y = rnd.uniform(0, canvas.width), rnd.uniform(0, canvas.height)
        r = rnd.uniform(*size_range)
        d.ellipse((x - r, y - r, x + r, y + r), fill=(220, 230, 255, round(rnd.uniform(*alpha_range))))


# ── The phone frame ──────────────────────────────────────────────────────

def backdrop():
    img = Image.new("RGBA", (SCREEN_W, SCREEN_H), rgb(SPACE))
    # darker corners
    yy, xx = np.mgrid[0:SCREEN_H, 0:SCREEN_W]
    d = np.sqrt(((xx - SCREEN_W / 2) / SCREEN_W) ** 2 + ((yy - SCREEN_H / 2) / SCREEN_H) ** 2)
    vignette = np.clip((d - 0.35) / 0.5, 0, 1)[..., None]
    a = np.asarray(img).astype(np.float32)
    a[..., :3] = a[..., :3] * (1 - vignette * 0.6) + np.array(rgb(SPACE_DARK)[:3]) * vignette * 0.6
    img = Image.fromarray(a.astype(np.uint8), "RGBA")
    # Ember nebula: a faint warm and teal haze, follows the camera
    neb = Image.new("RGBA", img.size, (0, 0, 0, 0))
    nd = ImageDraw.Draw(neb)
    nd.ellipse((1500, -250, 2600, 520), fill=(255, 120, 80, 26))
    nd.ellipse((-300, 650, 900, 1400), fill=(79, 216, 232, 18))
    img.alpha_composite(neb.filter(ImageFilter.GaussianBlur(140)))
    stars(img, 1, 260, (0.6, 1.3), (60, 150))    # far layer
    stars(img, 2, 70, (1.2, 2.2), (120, 220))    # near layer
    return img


def ring(canvas, centre_world, radius_world, colour, width_px, blur, strength=1.0, fill=None):
    cx, cy = w2s(*centre_world)
    r = radius_world * PX

    def draw(d):
        if fill:
            d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=fill)
        d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=colour, width=width_px)

    canvas.alpha_composite(glow_layer(canvas.size, draw, blur, strength))


def rock_grey(kind, square=True):
    """The grey rock as Unity would draw it. The comet is two sprites: the head, and the tail behind it
    with its pivot at the head's centre. square=True centres the result on the head, so it rotates
    around the head; square=False stacks them upright, tightly, for the asset sheet."""
    head = load(f"kc_rock_{kind}_a")
    if kind != "comet":
        return head
    tail = load("kc_rock_comet_tail_a")
    if square:
        side = 2 * tail.height
        out = Image.new("RGBA", (side, side), (0, 0, 0, 0))
        out.alpha_composite(tail, ((side - tail.width) // 2, side // 2 - tail.height))
        out.alpha_composite(head, ((side - head.width) // 2, (side - head.height) // 2))
        return out
    w = max(head.width, tail.width)
    out = Image.new("RGBA", (w, tail.height + head.height // 2), (0, 0, 0, 0))
    out.alpha_composite(tail, ((w - tail.width) // 2, 0))
    out.alpha_composite(head, ((w - head.width) // 2, tail.height - head.height // 2))
    return out


def rock_sprite(kind):
    return tint(rock_grey(kind), ROCKS[kind][0])


def place_rock(canvas, kind, pos, primed=False, spin=0.0):
    img = rock_sprite(kind)
    angle = spin
    if kind == "comet":
        # the tail points away from the planet
        angle = math.degrees(math.atan2(pos[1], pos[0])) - 90
    if primed:
        prime = tint(rock_grey(kind), "#f0b050")
        scale = PX / SPRITE_PPU
        small = prime.resize((round(prime.width * scale), round(prime.height * scale)), Image.LANCZOS)
        small = small.rotate(angle, resample=Image.BICUBIC, expand=True)
        halo = Image.new("RGBA", (small.width + 60, small.height + 60), (0, 0, 0, 0))
        silhouette = Image.new("RGBA", small.size, rgb(PRIME_MAGENTA))
        silhouette.putalpha(small.getchannel("A"))
        halo.alpha_composite(silhouette, (30, 30))
        halo = halo.filter(ImageFilter.GaussianBlur(9))
        paste_centred(canvas, halo, w2s(*pos))
        paste_centred(canvas, halo, w2s(*pos))
        outline = Image.new("RGBA", small.size, rgb(PRIME_GOLD))
        outline.putalpha(small.getchannel("A").filter(ImageFilter.MaxFilter(5)))
        paste_centred(canvas, outline, w2s(*pos))
        paste_centred(canvas, small, w2s(*pos))
        return
    place_sprite(canvas, img, pos, SPRITE_PPU, angle)


def phone_frame():
    img = backdrop()
    planet = (0.0, 0.0)

    # Orbit band (ArenaConfig: planet radius 10, band up to 14.5) and the atmosphere rim
    ring(img, planet, 14.5, rgb(ATMOS, 200), 3, 6, 1.6, fill=rgb(ATMOS, 14))
    place_sprite(img, load("kc_planet_ember_preview"), planet, PLANET_PPU)
    ring(img, planet, 10.15, rgb(ATMOS, 150), 3, 0, 0.0)   # atmosphere rim: part of the planet, so no glow

    # Rocks, tinted as in Unity
    place_rock(img, "shard", (-14, 23), spin=20)
    place_rock(img, "shard", (-10.5, 25.5), spin=-35)
    place_rock(img, "comet", (-26, 21))
    place_rock(img, "iron", (44, -12), spin=8)
    place_rock(img, "cluster", (-30, -6), spin=12)
    place_rock(img, "rock", (40, 17), spin=-20)
    place_rock(img, "rock", (10.5, -17.5), spin=30)

    # Threat ring: this rock will hit the planet soon (WorldUI, drawn by code in Unity)
    ring(img, (10.5, -17.5), 2.6, rgb("#ff5a1f", 230), 3, 0, 0.0)

    # The ship pushes a primed rock away from the planet with its flame
    ship_pos = (19.0, 7.0)
    facing = (-0.93, -0.36)                           # nose towards the planet, flame behind
    ship_angle = math.degrees(math.atan2(facing[1], facing[0])) - 90
    place_rock(img, "rock", (27.0, 10.2), primed=True, spin=15)
    f = flame(5.5 * PX, 1.1 * PX, HEAT["soft"], blur=8)
    tail = (ship_pos[0] - facing[0] * 1.55, ship_pos[1] - facing[1] * 1.55)
    # flame image points down; rotate so it points away from the nose
    flame_angle = math.degrees(math.atan2(-facing[1], -facing[0])) + 90
    fx, fy = w2s(*tail)
    rot = f.rotate(flame_angle, resample=Image.BICUBIC, expand=True)
    # shift so the flame's root (top of the unrotated image) sits at the tail
    root_offset = (f.height / 2 - (8 * 2 + 1.1 * PX * 0.3))
    a = math.radians(flame_angle)
    ox, oy = -math.sin(a) * root_offset, -math.cos(a) * root_offset
    img.alpha_composite(rot, (round(fx - rot.width / 2 - ox), round(fy - rot.height / 2 - oy)))
    place_sprite(img, load("kc_ship_preview_soft"), ship_pos, SPRITE_PPU, ship_angle)

    # Fuel arc under the ship: 3 boost segments, 2 full and 1 refilling (WorldUI, code)
    sx, sy = w2s(*ship_pos)
    arc_layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(arc_layer)
    r = 2.6 * PX
    box = (sx - r, sy - r, sx + r, sy + r)
    start, span, gap = 40, 100, 4
    seg = (span - 2 * gap) / 3
    for i in range(3):
        a0 = start + i * (seg + gap)
        d.arc(box, a0, a0 + seg, fill=(255, 255, 255, 50), width=5)
    for i, frac in enumerate((1.0, 1.0, 0.45)):
        a0 = start + span - (i + 1) * seg - i * gap
        a1 = a0 + seg
        d.arc(box, a1 - seg * frac, a1, fill=rgb(ATMOS, 235), width=5)
    img.alpha_composite(arc_layer)

    combo = glow_layer(img.size, lambda dd: dd.text((w2s(27, 10)[0], w2s(27, 10)[1] - 62), "×3 COMBO",
                                                     font=font(34, 700), fill=rgb("#ffe08a"), anchor="mm"), 8, 1.5)
    img.alpha_composite(combo)

    hud(img)
    return img


def hud(img):
    """HUD preview (#69 to #73). Kept inside a 96 px safe margin left and right for notches."""
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))   # drawing straight on img would replace alpha, not blend
    d = ImageDraw.Draw(layer)
    safe_x, top = 96, 38

    # Planet HP bar, top left
    d.text((safe_x, top), "EMBER", font=font(24, 600), fill=rgb(TEXT_DIM))
    bar = (safe_x, top + 40, safe_x + 380, top + 62)
    d.rounded_rectangle(bar, 11, fill=(255, 255, 255, 30))
    d.rounded_rectangle((bar[0], bar[1], bar[0] + 380 * 0.72, bar[3]), 11, fill=rgb(ATMOS))
    d.rounded_rectangle((bar[0] + 380 * 0.72 - 6, bar[1], bar[0] + 380 * 0.82, bar[3]), 0, fill=(255, 255, 255, 170))
    d.text((bar[2] + 18, bar[1] + 11), "72%", font=font(30, 700), fill=rgb(TEXT), anchor="lm")
    d.text((safe_x, bar[3] + 10), "+10 SHIELD", font=font(20, 600), fill=(255, 255, 255, 170))

    # Wave banner, top centre
    img.alpha_composite(layer)
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    banner = glow_layer(img.size, lambda dd: dd.text((SCREEN_W / 2, top + 26), "WAVE 3 / 12", font=font(46, 800),
                                                     fill=rgb(TEXT), anchor="mm"), 0, 0.0)
    img.alpha_composite(banner)
    d.text((SCREEN_W / 2, top + 70), "EMERGENCY CALL · EMBER", font=font(20, 500), fill=rgb(TEXT_DIM), anchor="mm")

    # Score and pause, top right
    pause_c = (SCREEN_W - safe_x - 30, top + 30)
    d.ellipse((pause_c[0] - 30, pause_c[1] - 30, pause_c[0] + 30, pause_c[1] + 30), fill=(255, 255, 255, 28))
    for dx in (-8, 8):
        d.rounded_rectangle((pause_c[0] + dx - 4, pause_c[1] - 12, pause_c[0] + dx + 4, pause_c[1] + 12), 2, fill=rgb(TEXT))
    d.text((pause_c[0] - 56, top + 4), "12,480", font=font(46, 700), fill=rgb(TEXT), anchor="ra")
    d.text((pause_c[0] - 56, top + 58), "SCORE", font=font(20, 600), fill=rgb(TEXT_DIM), anchor="ra")

    # Radar, bottom centre (between the thumbs)
    rc, rr = (SCREEN_W / 2, SCREEN_H - 120), 80
    d.ellipse((rc[0] - rr, rc[1] - rr, rc[0] + rr, rc[1] + rr), fill=(10, 14, 32, 150), outline=rgb(ATMOS, 90), width=2)
    d.ellipse((rc[0] - rr / 2, rc[1] - rr / 2, rc[0] + rr / 2, rc[1] + rr / 2), outline=rgb(ATMOS, 40), width=1)
    d.ellipse((rc[0] - 9, rc[1] - 9, rc[0] + 9, rc[1] + 9), fill=rgb("#2f8fa8"))
    scale = rr / 66   # the radar shows the whole arena
    for (wx, wy), col in (((-14, 23), "#c49a74"), ((-26, 21), "#bff6ff"), ((44, -12), "#8f9db0"), ((-30, -6), "#b07aa0"),
                          ((40, 17), "#c49a74"), ((10.5, -17.5), "#ff5a1f"), ((27, 10), PRIME_GOLD), ((62, 4), "#ff5a1f")):
        px_, py_ = rc[0] + wx * scale, rc[1] - wy * scale
        d.ellipse((px_ - 4, py_ - 4, px_ + 4, py_ + 4), fill=rgb(col))
    sx_, sy_ = rc[0] + 19 * scale, rc[1] - 7 * scale
    d.polygon([(sx_ - 6, sy_ - 3), (sx_ + 4, sy_ - 7), (sx_ + 4, sy_ + 1)], fill=rgb(TEXT))

    img.alpha_composite(layer)

    # Threat chevron: a rock off screen to the right (62, 4)
    ex, ey = SCREEN_W - 44, w2s(62, 4)[1]
    chev = glow_layer(img.size, lambda dd: dd.polygon([(ex + 22, ey), (ex - 10, ey - 26), (ex - 2, ey), (ex - 10, ey + 26)],
                                                      fill=rgb("#ff5a1f")), 0, 0.0)
    img.alpha_composite(chev)

    # Thumb zones (preview only): floating stick on the left, boost on the right
    zones = Image.new("RGBA", img.size, (0, 0, 0, 0))
    zd = ImageDraw.Draw(zones)
    for cx, label in ((300, "STEER"), (SCREEN_W - 300, "BOOST")):
        cy, r = SCREEN_H - 230, 150
        zd.ellipse((cx - r, cy - r, cx + r, cy + r), outline=(255, 255, 255, 45), width=3)
        zd.text((cx, cy), label, font=font(24, 600), fill=(255, 255, 255, 70), anchor="mm")
    img.alpha_composite(zones)


def round_corners(img, radius):
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, img.width - 1, img.height - 1), radius, fill=255)
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.paste(img, (0, 0), mask)
    return out


# ── The overview sheet ───────────────────────────────────────────────────

def label(d, xy, title, sub=None, anchor="ma"):
    d.text(xy, title, font=font(28, 700), fill=rgb(TEXT), anchor=anchor)
    if sub:
        d.text((xy[0], xy[1] + 38), sub, font=font(21, 500), fill=rgb(TEXT_DIM), anchor=anchor)


def overview(frame):
    W, margin = 2600, 130
    H = 2880
    sheet = Image.new("RGBA", (W, H), rgb("#0b0d1c"))
    d = ImageDraw.Draw(sheet)

    d.text((margin, 70), "KNG CHAK · STYLE TILE · EMBER", font=font(78, 800), fill=rgb(TEXT))
    d.text((margin, 172), "#23 · Blender toon renders · light from the top left · only energy glows · "
                          "landscape 2340 × 1080 at real pixel size", font=font(30, 500), fill=rgb(TEXT_DIM))

    d.text((margin, 262), "camView 35", font=font(40, 700), fill=rgb(TEXT))
    d.text((margin + 250, 274), "15.4 px per unit · ship ≈ 46 px · shard ≈ 26 px · planet ≈ 309 px · "
                                "HUD, flame, rings and touch zones are previews", font=font(26, 500), fill=rgb(TEXT_DIM))
    fy = 340
    border = Image.new("RGBA", (SCREEN_W + 8, SCREEN_H + 8), (0, 0, 0, 0))
    ImageDraw.Draw(border).rounded_rectangle((0, 0, SCREEN_W + 7, SCREEN_H + 7), 64, outline=rgb("#2d3560"), width=4)
    sheet.alpha_composite(round_corners(frame, 60), (margin, fy))
    sheet.alpha_composite(border, (margin - 4, fy - 4))

    # Asset sheet
    y0 = fy + SCREEN_H + 90
    d.text((margin, y0), "Asset sheet", font=font(40, 700), fill=rgb(TEXT))
    d.text((margin + 250, y0 + 12), "renders at 32 px per unit (planet 64), shown enlarged · grey parts are tinted in Unity",
           font=font(26, 500), fill=rgb(TEXT_DIM))

    panel_y = y0 + 80
    panel = (margin, panel_y, W - margin, H - 90)
    d.rounded_rectangle(panel, 40, fill=rgb("#121633"), outline=rgb("#2d3560"), width=3)

    # Rocket: soft, hard, stripe mask (x3)
    px0, row1 = margin + 60, panel_y + 50
    d.text((px0, row1), "ROCKET · ×3", font=font(24, 700), fill=rgb(TEXT_DIM))
    for i, (name, title, sub, heat) in enumerate((
            ("kc_ship_preview_soft", "Soft · helmet nose", "preview · heat soft", "soft"),
            ("kc_ship_preview_hard", "Hard · halberd nose", "preview · heat boost", "boost"),
            ("kc_ship_stripe_mask", "Stripe mask", "white · tinted per heat", None))):
        img = load(name)
        img = img.resize((img.width * 3, img.height * 3), Image.LANCZOS)
        cx, cy = px0 + 120 + i * 300, row1 + 230
        if heat:
            f = flame(95, 60, HEAT[heat], blur=10)
            sheet.alpha_composite(f, (round(cx - f.width / 2), round(cy + img.height / 2 - 85)))
        if name == "kc_ship_stripe_mask":
            box = Image.new("RGBA", (img.width + 40, img.height + 40), (0, 0, 0, 0))
            ImageDraw.Draw(box).rounded_rectangle((0, 0, box.width - 1, box.height - 1), 16, fill=rgb("#2a3052"))
            paste_centred(sheet, box, (cx, cy))
        paste_centred(sheet, img, (cx, cy))
        label(d, (cx, row1 + 560), title, sub)

    # Rocks: grey export on top, tinted result underneath (x1.5)
    rx0 = px0 + 1000
    d.text((rx0, row1), "ROCKS · ×1.5 · grey export, then × Tint in Unity · width = 2 × Size", font=font(24, 700),
           fill=rgb(TEXT_DIM))
    x = rx0 + 40
    for kind, (hex_tint, size) in ROCKS.items():
        g = rock_grey(kind, square=False)
        g = g.resize((round(g.width * 1.5), round(g.height * 1.5)), Image.LANCZOS)
        t = tint(g, hex_tint)
        cx = x + g.width / 2
        paste_centred(sheet, g, (cx, row1 + 190))
        paste_centred(sheet, t, (cx, row1 + 420))
        label(d, (cx, row1 + 560), "Comet + tail" if kind == "comet" else kind.capitalize(),
              f"r {size} · {round(2 * size * 32)} px")
        x += g.width + 70

    # States: primed and the four heat tints
    row2 = row1 + 700
    d.text((px0, row2), "STATES · primed rock and the four heat tints (previews: shaders in Unity)", font=font(24, 700),
           fill=rgb(TEXT_DIM))
    state_canvas = Image.new("RGBA", (420, 300), (0, 0, 0, 0))
    g = tint(load("kc_rock_rock_a"), "#f0b050").resize((141, 141), Image.LANCZOS)
    halo = Image.new("RGBA", (g.width + 80, g.height + 80), (0, 0, 0, 0))
    sil = Image.new("RGBA", g.size, rgb(PRIME_MAGENTA))
    sil.putalpha(g.getchannel("A"))
    halo.alpha_composite(sil, (40, 40))
    halo = halo.filter(ImageFilter.GaussianBlur(14))
    outline = Image.new("RGBA", g.size, rgb(PRIME_GOLD))
    outline.putalpha(g.getchannel("A").filter(ImageFilter.MaxFilter(7)))
    for layer in (halo, halo, outline, g):
        paste_centred(state_canvas, layer, (210, 150))
    sheet.alpha_composite(state_canvas, (px0 - 40, row2 + 40))
    label(d, (px0 + 170, row2 + 330), "Primed", "gold to magenta")
    for i, (name, cols) in enumerate(HEAT.items()):
        f = flame(170, 70, cols, blur=12)
        cx = px0 + 520 + i * 260
        paste_centred(sheet, f, (cx, row2 + 190))
        label(d, (cx, row2 + 330), name.capitalize(), cols[1])

    # Palette
    sx0 = px0 + 1580
    d.text((sx0, row2), "EMBER PALETTE", font=font(24, 700), fill=rgb(TEXT_DIM))
    swatches = (("space", SPACE), ("ocean", "#2f8fa8"), ("deep", "#1b4672"), ("land", "#3f7d4a"),
                ("ice", "#dfeef5"), ("atmos", ATMOS))
    for i, (name, hx) in enumerate(swatches):
        col, rw = i % 3, i // 3
        x, y = sx0 + col * 230, row2 + 60 + rw * 190
        d.rounded_rectangle((x, y, x + 200, y + 110), 18, fill=rgb(hx), outline=rgb("#2d3560"), width=2)
        d.text((x + 100, y + 128), f"{name} {hx}", font=font(21, 500), fill=rgb(TEXT_DIM), anchor="ma")

    d.text((margin, H - 60), "Source: Docs/style-tile/source (build_sprites.py renders in Blender, compose_tile.py lays out). "
                             "Display font is Jost Bold until Atomic Age is added (#68).",
           font=font(22, 500), fill=rgb(TEXT_DIM))
    return sheet


def main():
    frame = phone_frame()
    frame.convert("RGB").save(os.path.join(TILE, "kc_styletile_ember_cam35.png"), optimize=True)
    overview(frame).convert("RGB").save(os.path.join(TILE, "kc_styletile_ember.png"), optimize=True)
    print("wrote kc_styletile_ember_cam35.png and kc_styletile_ember.png")


main()
