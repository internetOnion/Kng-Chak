"""Cuts the UI sprites (#94) and builds the previews from them.

    python Docs/ui/source/export_ui.py <tmp folder> [game background.png] [title background.png]

Needs Pillow, numpy and Google Chrome. Sprites are twice the game's UI size (2 px = 1 unit of the 1920 x 1080 canvas).
Without the two backgrounds (screens of the game without its HUD) it makes the sprites and skips those two previews.
blade.png and eye.png come from make_blade.py and make_eye.py.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import draw_ui as d

HERE = os.path.dirname(os.path.abspath(__file__))
DOCS, TMP = os.path.dirname(HERE), sys.argv[1]
OUT = os.path.join(DOCS, "sprites")
PX, PAD, LOGO = 2, 2, .92                   # pixels per canvas unit, clear border, size of the logo on the title screen
SHEET = (1900, 1650)


def at(x, y, g, k=1):
    return f'<g transform="translate({x} {y}) scale({k})">{g}</g>'


# name: (drawing, where its origin goes on the sheet, box to cut round that origin, how to cut)
#   trim = down to what is drawn; keep = the exact box, for parts that turn round their middle or must meet edge to edge
CELLS = {
    "logo_name": (at(0, 0, d.word(192, 440 - 215, 252 - 200), LOGO), (-140, 200), (160, -130, 1120, 260), "trim"),
    "logo_fire": (at(0, 0, d.fire_and_dragon(), LOGO), (1420, 220), (-200, -200, 400, 400), "trim"),
    "logo_blade": (at(0, 0, d.picture("blade.png", d.BLADE, d.BLADE), LOGO), (1750, 150), (-123, -123, 246, 246), "keep"),
    "logo_eye": (at(0, 0, d.picture("eye.png", d.EYE, d.EYE), LOGO), (1750, 350), (-58, -58, 116, 116), "keep"),
    "pause": (d.pause(), (30, 480), (-10, -10, 140, 140), "trim"),
    "pause_pressed": (d.pause(down=True), (200, 480), (-10, -10, 140, 140), "trim"),
    "button": (d.button(), (370, 480), (-10, -10, 114, 114), "trim"),
    "button_main": (d.button(main=True), (500, 480), (-10, -10, 114, 114), "trim"),
    "play": (d.icon_play(), (1540, 560), (-60, -60, 120, 120), "trim"),
    "settings": (d.icon_gear(), (1680, 560), (-60, -60, 120, 120), "trim"),
    "plus": (d.icon_sign(True), (1540, 700), (-40, -40, 80, 80), "trim"),
    "minus": (d.icon_sign(False), (1680, 700), (-40, -40, 80, 80), "trim"),
    "hp_frame": (d.hp_frame(), (720, 500), (-90, -30, 640, 90), "trim"),
    "hp_marks": (d.hp_marks(), (720, 600), (0, 0, 520, 22), "keep"),
    "hp_fill": (d.hp_fill(), (720, 650), (0, 0, 8, 22), "keep"),
    "hp_shield": (d.hp_shield(), (760, 650), (0, 0, 32, 22), "keep"),
    "radar_frame": (d.radar_frame(), (220, 860), (-200, -200, 400, 400), "trim"),
    "mouse": (d.mouse(), (60, 1160), (-10, -60, 300, 510), "trim"),
    "phone": (d.phone(), (500, 1160), (-10, -10, 740, 370), "trim"),
    "MOCK_radar": (d.radar(), (620, 860), (-170, -170, 340, 340), "keep"),
}


def cut():
    """All sprites from one sheet, and where each one's middle sits from its origin (canvas units, y up)."""
    page = os.path.join(TMP, "ui_sheet.png")
    d.shot("".join(at(x, y, g) for g, (x, y), _, _ in CELLS.values()), *SHEET, page, PX)
    sheet, made, places = Image.open(page).convert("RGBA"), {}, {}
    for name, (_, (ox, oy), (x, y, w, h), how) in CELLS.items():
        box = np.array([ox + x, oy + y, ox + x + w, oy + y + h]) * PX
        im = sheet.crop(tuple(int(v) for v in box))
        if how == "trim":
            b = im.getbbox()
            if min(b[0], b[1], im.width - b[2], im.height - b[3]) < PAD:
                sys.exit(f"{name} is cut off by its box")
            b = (b[0] - PAD, b[1] - PAD, b[2] + PAD, b[3] + PAD)
            im, box = im.crop(b), box + [b[0], b[1], b[2] - im.width, b[3] - im.height]
        a = np.array(im)
        a[a[..., 3] == 0] = 0
        made[name] = Image.fromarray(a, "RGBA")
        places[name] = {"width": im.width / PX, "height": im.height / PX, "x": (box[0] + box[2]) / 2 / PX - ox, "y": oy - (box[1] + box[3]) / 2 / PX}
    return made, places


def icons():
    """The app icon, and its two layers for Android's round and square masks."""
    n = 1024
    y, x = np.mgrid[0:n, 0:n] / n
    k = np.clip(np.hypot(x - .42, y - .40) / .75, 0, 1)[..., None]
    back = Image.fromarray((np.array([64, 47, 116]) * (1 - k) + np.array([24, 16, 48]) * k).astype(np.uint8), "RGB")
    for name, size in (("whole", 1.16), ("front", .71)):
        d.shot(at(256 - 6 * size, 256 - 6 * size, d.emblem(), size), 512, 512, os.path.join(TMP, f"icon_{name}.png"), 2)
    whole, front = (Image.open(os.path.join(TMP, f"icon_{k}.png")).convert("RGBA") for k in ("whole", "front"))
    icon = back.convert("RGBA")
    icon.alpha_composite(whole)
    return {"icon_app": icon.convert("RGB"), "icon_android_front": front, "icon_android_back": back}


# ------------------------------------------------------------------ previews, only from the saved sprites
def sprite(name):
    return Image.open(os.path.join(OUT, f"kc_ui_{name}.png")).convert("RGBA")


def sliced(im, w, h, border, tile=False):
    """What Unity's Sliced (or Tiled) image does: corners stay, the middle stretches (or repeats). Sizes in sprite pixels."""
    l, t = border
    out, W, H = Image.new("RGBA", (w, h)), im.width, im.height
    xs, ys = ((0, l, 0, l), (l, W - l, l, w - l), (W - l, W, w - l, w)), ((0, t, 0, t), (t, H - t, t, h - t), (H - t, H, h - t, h))
    for a, b, x0, x1 in xs:
        for c, e, y0, y1 in ys:
            if b <= a or e <= c or x1 <= x0 or y1 <= y0:
                continue
            part = im.crop((a, c, b, e))
            if tile and b - a == W - 2 * l:
                for x in range(x0, x1, b - a):
                    piece = part.crop((0, 0, min(b - a, x1 - x), e - c))
                    out.paste(piece, (x, y0))
            else:
                out.paste(part.resize((x1 - x0, y1 - y0), Image.BILINEAR), (x0, y0))
    return out


def tinted(im, colour):
    a = np.array(im).astype(np.float32)
    a[..., :3] *= np.array(d.rgb(colour)) / 255
    return Image.fromarray(a.astype(np.uint8), "RGBA")


class Screen:
    def __init__(self, back, w=1920, h=1080):
        self.im = Image.new("RGBA", (w * PX, h * PX), back) if back.startswith("#") else Image.open(back).convert("RGBA").resize((w * PX, h * PX), Image.LANCZOS)

    def put(self, im, x, y):
        """x, y = the middle, in canvas units from the top left."""
        self.im.alpha_composite(im, (round(x * PX - im.width / 2), round(y * PX - im.height / 2)))

    def place(self, name, x, y, turn=0):
        """A sprite by its origin, using ui_layout.json."""
        at_, im = LAYOUT["kc_ui_" + name], sprite(name)
        self.put(im.rotate(turn, Image.BICUBIC) if turn else im, x + at_["x"], y - at_["y"])

    def text(self, x, y, t, size, colour=d.ICE, font="Jost", anchor="mm"):
        f = ImageFont.truetype(os.path.join(d.FONTS, *(("Jost", "Jost[wght].ttf") if font == "Jost" else ("AtomicAge", "AtomicAge-Regular.ttf"))), size * PX)
        if font == "Jost":
            f.set_variation_by_axes([700])
        ImageDraw.Draw(self.im).text((x * PX, y * PX), t, colour, f, anchor)

    def button(self, x, y, w, h, label=None, size=0, main=False, icon=None):
        self.put(sliced(sprite("button_main" if main else "button"), w * PX, h * PX, (80, 80)), x, y)
        if label:
            self.text(x, y, label, size)
        if icon:
            self.place(icon, x, y)

    def bar(self, x, y, hp, shield=0, w=520, h=22):
        """x, y = the top left of the fill."""
        self.place("hp_frame", x, y)
        n = round(w * hp / 100)
        self.put(tinted(sprite("hp_fill").resize((n * PX, h * PX), Image.NEAREST), d.EMBER if hp <= 30 else d.GREEN), x + n / 2, y + h / 2)
        if shield:
            n = round(w * shield / 100)
            self.put(sliced(sprite("hp_shield"), n * PX, h * PX, (6, 0), tile=True), x + n / 2, y + h / 2)
        self.place("hp_marks", x, y)

    def logo(self, x, y, turn=0):
        """x, y = the middle of the blade."""
        for k in ("eye", "blade", "fire", "name"):
            self.place("logo_" + k, x, y, turn if k == "blade" else 0)

    def save(self, name, k=1):
        self.im.convert("RGB").resize((round(self.im.width / PX * k), round(self.im.height / PX * k)), Image.LANCZOS).save(os.path.join(DOCS, name))


def previews(radar, game_bg=None, title_bg=None):
    if game_bg:
        s = Screen(game_bg)
        s.place("pause", 40, 40)
        s.put(radar, 1730, 190)
        s.place("radar_frame", 1730, 190)
        s.text(960, 72, "WAVE 3", 54, font="Atomic Age")
        s.bar(700, 120, 82, 30)
        s.text(1246, 131, "82%", 30, anchor="lm")
        s.text(1334, 131, "+30", 30, d.CYAN, anchor="lm")
        s.text(960, 178, "SCORE 1250", 30)
        s.save("preview_game.png")
    if title_bg:
        s = Screen(title_bg)
        s.im.alpha_composite(Image.new("RGBA", s.im.size, (0x14, 0x1a, 0x33, 158)))
        s.logo(448, 204)
        s.button(960, 896, 300, 130, main=True, icon="play")
        s.button(1820, 100, 120, 120, icon="settings")
        s.save("preview_title.png")
    s, grey = Screen("#1c1330", 1600, 1060), "#9aa3c7"
    s.logo(260, 230)
    for x, y, t in ((60, 460, "Pause: normal, pressed"), (420, 460, "HP bar: full, with a shield, low"), (60, 670, "Buttons: one sprite each, stretched to any size"), (1190, 460, "Radar frame")):
        s.text(x, y, t, 24, grey, anchor="lm")
    s.place("pause", 60, 490)
    s.place("pause_pressed", 210, 490)
    for k, (h, q) in enumerate(((100, 0), (72, 40), (24, 0))):
        s.bar(495, 508 + 56 * k, h, q)
    s.button(210, 765, 300, 130, main=True, icon="play")
    s.button(610, 765, 460, 120, "QUIT", 48)
    s.button(120, 902, 120, 120, icon="settings")
    s.button(250, 902, 96, 96, icon="plus")
    s.button(364, 902, 96, 96, icon="minus")
    s.put(radar, 1370, 670)
    s.place("radar_frame", 1370, 670)
    x, icon = 700, sprite("icon_app")
    s.text(700, 865, "App icon: store, then Android's square and round", 24, grey, anchor="lm")
    for n, shape in ((150, None), (120, "square"), (120, "round"), (64, "round")):
        if shape:                           # Android shows the middle two thirds of its layers
            im = sprite("icon_android_back")
            im.alpha_composite(sprite("icon_android_front"))
            im = im.crop((171, 171, 853, 853))
        else:
            im = icon
        im, mask = im.resize((n * PX, n * PX), Image.LANCZOS), Image.new("L", (n * PX * 4,) * 2)
        ImageDraw.Draw(mask).rounded_rectangle((0, 0, n * PX * 4 - 1, n * PX * 4 - 1), n * PX * 4 * (.5 if shape == "round" else .2), 255)
        im.putalpha(mask.resize(im.size, Image.LANCZOS))
        s.put(im, x + n / 2, 965)
        x += n + 24
    s.save("preview_pieces.png")
    frames = []                             # the blade spins, the eye stays still; 45 degrees is one full loop
    for k in range(9):
        s = Screen("#1c1330", 1330, 420)
        s.logo(215, 212, -5 * k)
        frames.append(s.im.convert("RGB").resize((798, 252), Image.LANCZOS))
    pal = frames[0].quantize(256, dither=Image.Dither.NONE)
    frames = [f.quantize(palette=pal, dither=Image.Dither.NONE) for f in frames]
    frames[0].save(os.path.join(DOCS, "preview_logo.gif"), save_all=True, append_images=frames[1:], duration=50, loop=0)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    made, places = cut()
    radar = made.pop("MOCK_radar")
    places.pop("MOCK_radar")
    for name, im in {**made, **icons()}.items():
        im.save(os.path.join(OUT, f"kc_ui_{name}.png"))
    LAYOUT = {"kc_ui_" + k: {a: round(float(b), 2) for a, b in v.items()} for k, v in places.items()}
    json.dump(LAYOUT, open(os.path.join(OUT, "ui_layout.json"), "w", newline="\n"), indent=2)
    previews(radar, *sys.argv[2:4])
