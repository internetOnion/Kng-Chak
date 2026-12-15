"""Builds the Ember style tile (#23) as flat-vector SVG.

    python -I make_styletile.py <out_dir> [font_dir]

Writes kc_styletile_ember.svg (the whole tile) and kc_styletile_ember_phone.svg (one landscape
phone screen, 2340 x 1080, at real pixel size). font_dir holds Jost[wght].ttf and
AtomicAge-Regular.ttf; leave it out to point at the fonts in Assets/_Game/Fonts.
Render to PNG with headless Chrome: see Docs/style-tile/README.md.

Style rules from Docs/kng-chak-art-guide.md: flat shapes, 2-3 cel tones, no outlines, no gradients
on solid objects, light from the top left, and only energy glows (flame, primed rocks, orbit band).
"""
import math
import sys

# ── Palette (art guide) ──────────────────────────────────────────────────────
SPACE, SPACE_DARK = "#141a33", "#0e0f22"
OCEAN, DEEP, LAND, ICE = "#2f8fa8", "#1b4672", "#3f7d4a", "#dfeef5"
ATMOS = "#4fd8e8"
TINT = {  # RockType.Tint, as in Data/Rocks
    "shard": (0.7686, 0.6039, 0.4549), "rock": (0.6902, 0.5412, 0.4078), "comet": (0.7490, 0.9647, 1.0),
    "iron": (0.3647, 0.4196, 0.4902), "cluster": (0.5412, 0.3529, 0.4784),
}
SIZE = {"shard": 0.85, "rock": 1.4, "comet": 1.1, "iron": 1.8, "cluster": 2.4}   # RockType.Size (radius)
HEAT = {  # core, mid, edge
    "soft": ("#ffb347", "#ff5a1f", "#c0260f"), "boost": ("#ffffff", "#ffe08a", "#ffa030"),
    "slingshot": ("#f2ffff", "#7fe6ff", "#2f7dff"), "stunned": ("#9aa0aa", "#6a707c", "#40444d"),
}
# ship: neutral hull, lit from the centre line so the shading holds whatever way the ship turns
HULL = ("#f4f7fb", "#d3dbe5", "#9aa7b8")     # highlight, base, shadow
TRIM = ("#5a6788", "#46526f", "#323b54")     # fins and nose hooks
DARK = "#262c42"

# ── Scale ────────────────────────────────────────────────────────────────────
PHONE_W, PHONE_H = 2340, 1080
CAM_VIEW = 35                                  # world units from screen centre to the nearer edge
PPU = PHONE_H / (2 * CAM_VIEW)                 # ≈ 15.43 px per unit on a 1080 px tall phone
PLANET_R, ORBIT_TOP, ARENA_R = 10, 4.5, 66


def f(x):
    return f"{x:.3f}".rstrip("0").rstrip(".")


# ── Shared defs: shapes are in unit space (radius 1, y down) ─────────────────
def lumpy(n, lo, hi, seed):
    pts = []
    for i in range(n):
        a = -math.pi / 2 + i * 2 * math.pi / n
        r = lo + (hi - lo) * ((math.sin(seed * 12.9898 + i * 78.233) * 43758.5453) % 1)
        pts.append((math.cos(a) * r, math.sin(a) * r))
    return "M" + " L".join(f"{f(x)},{f(y)}" for x, y in pts) + " Z"


def circle_path(cx, cy, r):
    return f"M{f(cx - r)},{f(cy)} a{f(r)},{f(r)} 0 1,0 {f(2 * r)},0 a{f(r)},{f(r)} 0 1,0 {f(-2 * r)},0 Z"


ROCK_SHAPES = {
    "rock": lumpy(9, 0.78, 1.0, 3),
    "shard": "M0.12,-1 L0.44,-0.16 L-0.04,1 L-0.42,-0.04 Z",
    "comet": circle_path(0, 0, 0.98),                                   # head only; the tail is its own sprite
    "iron": "M-0.66,-0.86 L0.66,-0.86 L0.92,-0.6 L0.92,0.6 L0.66,0.86 L-0.66,0.86 L-0.92,0.6 L-0.92,-0.6 Z",
    "cluster": " ".join(circle_path(x, y, r) for x, y, r in
                        [(-0.45, -0.30, 0.48), (0.42, -0.38, 0.50), (0.0, 0.45, 0.52), (0.05, -0.1, 0.42)]),
}
ROCK_DETAIL = {  # craters, rivets and seams, in the shadow tone
    "rock": [(0.22, 0.25, 0.16), (-0.35, -0.1, 0.1), (0.15, -0.42, 0.07)],
    "shard": [],
    "comet": [(0.25, 0.28, 0.12), (-0.3, 0.05, 0.07)],
    "iron": [(-0.55, -0.52, 0.07), (0.55, -0.52, 0.07), (-0.55, 0.52, 0.07), (0.55, 0.52, 0.07)],
    "cluster": [(0.42, -0.38, 0.12), (0.0, 0.45, 0.14)],
}
GREY = ("#ffffff", "#c8c8c8", "#878787")   # light, base, shadow: multiplied by the rock's Tint in Unity
RIM = 0.09                                  # cel rim width, unit space


def defs(font_dir):
    out = [f"""<style>
@font-face {{ font-family: 'Jost'; src: url('{font_dir}/Jost[wght].ttf'); font-weight: 100 900; }}
@font-face {{ font-family: 'Atomic Age'; src: url('{font_dir}/AtomicAge-Regular.ttf'); }}
.h1 {{ font-family: 'Atomic Age', sans-serif; fill: #ffffff; }}
.h2 {{ font-family: 'Jost', sans-serif; font-weight: 600; fill: #ffffff; }}
.t  {{ font-family: 'Jost', sans-serif; font-weight: 400; fill: #9aa3c7; }}
.lb {{ font-family: 'Jost', sans-serif; font-weight: 600; fill: #dfe6f5; }}
.hud {{ font-family: 'Jost', sans-serif; font-weight: 600; fill: #dfeef5; }}
</style>""",
           # glow: only for energy (flame, primed, orbit band, atmosphere)
           '<filter id="glow" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="0.12" result="b"/>'
           '<feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>',
           '<filter id="glowPx" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="6" result="b"/>'
           '<feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>']

    for name, d in ROCK_SHAPES.items():
        k = RIM
        out.append(f'<path id="s_{name}" d="{d}"/>')
        out.append(f'<clipPath id="c_{name}"><use href="#s_{name}"/></clipPath>')
        out.append(f'<mask id="m_{name}" maskContentUnits="userSpaceOnUse" x="-2" y="-2" width="4" height="4">'
                   f'<use href="#s_{name}" fill="#fff"/><use href="#s_{name}" fill="#000" transform="translate({f(-k)},{f(-k)})"/></mask>')
        detail = "".join(
            f'<circle cx="{f(x)}" cy="{f(y)}" r="{f(r)}" fill="{GREY[2]}"/>'
            f'<path d="M{f(x - r)},{f(y)} a{f(r)},{f(r)} 0 0,1 {f(2 * r)},0" fill="none" stroke="{GREY[0]}" stroke-width="{f(r * 0.35)}" opacity="0.8"/>'
            for x, y, r in ROCK_DETAIL[name])
        # greyscale export art: light rim top-left, base, shadow rim bottom-right
        out.append(f'<g id="g_{name}"><g clip-path="url(#c_{name})">'
                   f'<use href="#s_{name}" fill="{GREY[0]}"/>'
                   f'<use href="#s_{name}" fill="{GREY[1]}" transform="translate({f(k)},{f(k)})"/>'
                   f'<rect x="-2" y="-2" width="4" height="4" fill="{GREY[2]}" mask="url(#m_{name})"/>'
                   f'{detail}</g></g>')
        r, g, b = TINT[name]
        out.append(f'<filter id="t_{name}" color-interpolation-filters="sRGB"><feColorMatrix type="matrix" '
                   f'values="{r} 0 0 0 0 0 {g} 0 0 0 0 0 {b} 0 0 0 0 0 1 0"/></filter>')

    # comet tail: its own sprite, so it can point away from the planet whatever the head does
    out.append('<path id="s_tail" d="M-0.7,0 C-0.7,-1.2 -0.25,-2.6 0,-3.4 C0.25,-2.6 0.7,-1.2 0.7,0 Z"/>')
    out.append(f'<g id="g_tail"><use href="#s_tail" fill="{GREY[1]}" opacity="0.55"/>'
               f'<use href="#s_tail" fill="{GREY[0]}" opacity="0.7" transform="scale(0.5,0.8)"/></g>')

    # primed overlay: greyscale, tinted gold → magenta in Unity (#42)
    out.append('<g id="g_prime"><circle r="1.08" fill="none" stroke="currentColor" stroke-width="0.16"/>'
               '<path d="M-0.55,-0.5 L-0.2,-0.15 L-0.35,0.25 M0.3,-0.6 L0.15,-0.1 L0.5,0.2" fill="none" stroke="currentColor" '
               'stroke-width="0.09" stroke-linecap="round" stroke-linejoin="round"/></g>')

    out += ship_defs()
    return out


# ── Ship parts (unit space: nose up, ship ≈ 3 units long, centre at 0) ───────
def ship_defs():
    def lit(pid, path):
        """Centre-lit: shadow on both edges, base, a highlight strip down the middle. Looks the same at any rotation."""
        return (f'<clipPath id="cp_{pid}"><path d="{path}"/></clipPath>'
                f'<g id="{pid}" clip-path="url(#cp_{pid})">'
                f'<path d="{path}" fill="{HULL[2]}"/>'
                f'<rect x="-0.34" y="-3" width="0.68" height="6" fill="{HULL[1]}"/>'
                f'<rect x="-0.09" y="-3" width="0.18" height="6" fill="{HULL[0]}"/></g>')

    body = "M-0.5,-0.55 L0.5,-0.55 L0.5,1.05 Q0.5,1.2 0.38,1.25 L-0.38,1.25 Q-0.5,1.2 -0.5,1.05 Z"
    helmet = "M-0.5,-0.5 L-0.5,-0.8 C-0.5,-1.3 -0.22,-1.5 0,-1.5 C0.22,-1.5 0.5,-1.3 0.5,-0.8 L0.5,-0.5 Z"
    halberd = "M-0.5,-0.5 L-0.5,-0.85 L-0.2,-1.15 L0,-1.9 L0.2,-1.15 L0.5,-0.85 L0.5,-0.5 Z"
    fin_l = "M-0.5,0.35 L-1.05,1.25 L-1.0,1.42 L-0.5,1.15 Z"
    fin_r = "M0.5,0.35 L1.05,1.25 L1.0,1.42 L0.5,1.15 Z"
    return [
        lit("p_body", body),
        lit("p_helmet", helmet),
        lit("p_halberd", halberd),
        # visor band on the helmet and a ridge on the halberd: dark trim, no outline
        f'<g id="p_helmet_trim"><rect x="-0.5" y="-0.66" width="1" height="0.11" fill="{TRIM[1]}"/></g>',
        f'<g id="p_halberd_trim"><path d="M-0.5,-0.85 L-0.78,-0.72 L-0.5,-0.62 Z M0.5,-0.85 L0.78,-0.72 L0.5,-0.62 Z" fill="{TRIM[1]}"/>'
        f'<path d="M0,-1.9 L0.04,-0.55 L-0.04,-0.55 Z" fill="{HULL[0]}"/></g>',
        f'<g id="p_fins"><path d="{fin_l}" fill="{TRIM[2]}"/><path d="{fin_r}" fill="{TRIM[2]}"/>'
        f'<path d="M-0.5,0.35 L-0.78,0.8 L-0.5,0.8 Z M0.5,0.35 L0.78,0.8 L0.5,0.8 Z" fill="{TRIM[0]}"/></g>',
        f'<g id="p_porthole"><circle cy="-0.08" r="0.24" fill="{TRIM[2]}"/><circle cy="-0.08" r="0.17" fill="{OCEAN}"/>'
        f'<circle cx="-0.05" cy="-0.13" r="0.05" fill="#e6fbff"/></g>',
        f'<g id="p_grille"><rect x="-0.36" y="1.22" width="0.72" height="0.26" fill="{DARK}"/>'
        + "".join(f'<rect x="{f(-0.27 + i * 0.2)}" y="1.26" width="0.1" height="0.18" fill="{TRIM[1]}"/>' for i in range(3)) + "</g>",
        # stripe mask: white, tinted per heat in Unity; here it's previewed in the heat's edge colour
        '<rect id="p_stripe" x="-0.5" y="0.58" width="1" height="0.17"/>',   # no fill: the <use> sets the heat colour
    ]


def flame(heat, length, x=0, y=1.46, scale=1.0):
    """Three-band cel flame pointing down from the engine. Energy, so it glows."""
    core, mid, edge = HEAT[heat]

    def band(w, l):
        return f"M{f(-w)},0 C{f(-w)},{f(l * 0.45)} {f(-w * 0.25)},{f(l * 0.8)} 0,{f(l)} C{f(w * 0.25)},{f(l * 0.8)} {f(w)},{f(l * 0.45)} {f(w)},0 Z"

    return (f'<g transform="translate({f(x)},{f(y)}) scale({f(scale)})" filter="url(#glow)">'
            f'<path d="{band(0.42, length)}" fill="{edge}"/><path d="{band(0.3, length * 0.78)}" fill="{mid}"/>'
            f'<path d="{band(0.16, length * 0.5)}" fill="{core}"/></g>')


def ship(nose, heat, flame_len):
    edge = HEAT[heat][2]
    nose_id = "p_helmet" if nose == "soft" else "p_halberd"
    return (flame(heat, flame_len) +
            f'<use href="#p_fins"/><use href="#p_body"/><use href="#{nose_id}"/><use href="#{nose_id}_trim"/>'
            f'<use href="#p_porthole"/><use href="#p_grille"/>'
            f'<use href="#p_stripe" fill="{edge}"/>')


def rock(name, tinted=True):
    filt = f' filter="url(#t_{name})"' if tinted else ""
    return f'<g{filt}><use href="#g_{name}"/></g>'


def planet():
    """Ember, radius 1: ocean, deep water, land, ice caps, then a fixed shadow and the atmosphere rim."""
    land = ["M-0.62,-0.35 C-0.4,-0.62 0.02,-0.5 -0.05,-0.22 C-0.1,0.05 -0.45,0.15 -0.62,0.02 C-0.75,-0.1 -0.72,-0.25 -0.62,-0.35 Z",
            "M0.18,0.12 C0.42,0.0 0.75,0.12 0.7,0.42 C0.65,0.68 0.32,0.7 0.2,0.5 C0.1,0.35 0.05,0.2 0.18,0.12 Z",
            "M0.35,-0.55 C0.5,-0.6 0.62,-0.45 0.55,-0.33 C0.48,-0.24 0.3,-0.3 0.35,-0.55 Z"]
    deep = ["M-0.35,0.35 C-0.15,0.3 0.0,0.5 -0.1,0.65 C-0.25,0.78 -0.5,0.62 -0.35,0.35 Z",
            "M0.05,-0.75 C0.2,-0.78 0.3,-0.65 0.2,-0.58 C0.1,-0.52 -0.02,-0.65 0.05,-0.75 Z"]
    return (f'<clipPath id="c_planet"><circle r="1"/></clipPath>'
            f'<circle r="1.12" fill="none" stroke="{ATMOS}" stroke-width="0.05" opacity="0.9" filter="url(#glow)"/>'
            f'<g clip-path="url(#c_planet)"><circle r="1" fill="{OCEAN}"/>'
            + "".join(f'<path d="{d}" fill="{DEEP}"/>' for d in deep)
            + "".join(f'<path d="{d}" fill="{LAND}"/>' for d in land)
            + f'<ellipse cy="-1.02" rx="0.75" ry="0.2" fill="{ICE}"/><ellipse cy="1.0" rx="0.55" ry="0.14" fill="{ICE}"/>'
            # shadow overlay: fixed bottom-right (the surface spins under it), not a gradient
            + '<path d="M-1.2,-1.2 H1.2 V1.2 H-1.2 Z M-1.38,-0.22 a1.16,1.16 0 1,0 2.32,0 a1.16,1.16 0 1,0 -2.32,0 Z" '
              'fill="#0b1030" fill-rule="evenodd" opacity="0.38"/></g>')


# ── The phone screen ────────────────────────────────────────────────────────
SCENE = {  # world positions (y up), as the game would place them
    "ship": (16.5, 7.0, 129),            # x, y, heading in degrees (0 = up, clockwise): flame toward the primed rock
    "rocks": [("rock", 11.0, 11.5, True),   # primed: in the flame's cone
              ("shard", -24.0, 16.0, False), ("shard", -21.0, 19.5, False),
              ("comet", -36.0, 24.0, False), ("iron", 34.0, -14.0, False),
              ("cluster", -46.0, -18.0, False), ("rock", 50.0, 4.0, False),
              ("iron", 96.0, 6.0, False)],     # off-screen right: the next impact, marked by the chevron
}


def phone(w=PHONE_W, h=PHONE_H):
    sx, sy, heading = SCENE["ship"]
    # ArenaCamera: CamNear 15, CamFar 30 → at 18 units out it looks a little toward the ship
    u = max(0.0, min(1.0, (math.hypot(sx, sy) - 15) / 15))
    look = 3 * u * u - 2 * u * u * u
    cx, cy = sx * look, sy * look

    def scr(x, y):
        return w / 2 + (x - cx) * PPU, h / 2 - (y - cy) * PPU

    g = [f'<rect width="{w}" height="{h}" fill="{SPACE}"/>']
    # stars: two layers, tiny and fixed
    for i in range(170):
        x = (math.sin(i * 12.9898) * 43758.5453 % 1) * w
        y = (math.sin(i * 78.233) * 12543.123 % 1) * h
        r = 1.1 if i % 5 else 1.8
        g.append(f'<circle cx="{f(x)}" cy="{f(y)}" r="{r}" fill="#ffffff" opacity="{0.35 if i % 3 else 0.7}"/>')

    px, py = scr(0, 0)
    # orbit band: faint fill between the surface and ORBIT_TOP, energy line at its top
    g.append(f'<circle cx="{f(px)}" cy="{f(py)}" r="{f((PLANET_R + ORBIT_TOP / 2) * PPU)}" fill="none" stroke="{ATMOS}" '
             f'stroke-width="{f(ORBIT_TOP * PPU)}" opacity="0.06"/>')
    g.append(f'<circle cx="{f(px)}" cy="{f(py)}" r="{f((PLANET_R + ORBIT_TOP) * PPU)}" fill="none" stroke="{ATMOS}" '
             f'stroke-width="2.4" opacity="0.55" filter="url(#glowPx)"/>')
    g.append(f'<g transform="translate({f(px)},{f(py)}) scale({f(PLANET_R * PPU)})">{planet()}</g>')

    soonest = None
    for name, x, y, primed in SCENE["rocks"]:
        rx, ry = scr(x, y)
        s = SIZE[name] * PPU
        if not (-s < rx < w + s and -s < ry < h + s):
            soonest = (rx, ry)
            continue
        if name == "comet":   # tail points away from the planet
            ang = math.degrees(math.atan2(rx - px, -(ry - py)))
            g.append(f'<g transform="translate({f(rx)},{f(ry)}) rotate({f(ang)}) scale({f(s)})" filter="url(#t_comet)"><use href="#g_tail"/></g>')
        g.append(f'<g transform="translate({f(rx)},{f(ry)}) scale({f(s)})">{rock(name)}</g>')
        if primed:
            g.append(f'<g transform="translate({f(rx)},{f(ry)}) scale({f(s)})" filter="url(#glow)" style="color:#ff6ad5">'
                     f'<use href="#g_prime"/></g>')

    # ship, flame pushing the primed rock
    shx, shy = scr(sx, sy)
    ship_scale = PPU   # unit space is world units
    g.append(f'<g transform="translate({f(shx)},{f(shy)}) rotate({heading}) scale({f(ship_scale)})">{ship("hard", "boost", 3.0)}</g>')

    # ── HUD at its real size (CanvasScaler 1920×1080, match 0.5 → ×1.104 on 2340×1080) ──
    ui = math.sqrt(w / 1920 * h / 1080)
    # fuel arc under the ship (FuelArc: radius 2.6, span 110°, a mark every 30 of 100 fuel)
    r_arc = 2.6 * PPU
    a0, a1 = math.radians(90 - 55), math.radians(90 + 55)
    def arc(frac):
        a = a1 - (a1 - a0) * frac
        return shx + math.cos(a) * r_arc, shy + math.sin(a) * r_arc
    def arc_path(fr):
        (x0, y0), (x1, y1) = arc(0), arc(fr)
        return f"M{f(x0)},{f(y0)} A{f(r_arc)},{f(r_arc)} 0 0,0 {f(x1)},{f(y1)}"
    sw = 0.22 * PPU
    g.append(f'<path d="{arc_path(1)}" fill="none" stroke="#fff" stroke-opacity="0.18" stroke-width="{f(sw)}" stroke-linecap="round"/>')
    g.append(f'<path d="{arc_path(0.62)}" fill="none" stroke="#ffe08a" stroke-width="{f(sw)}" stroke-linecap="round"/>')
    for t in (0.3, 0.6, 0.9):
        a = a1 - (a1 - a0) * t
        g.append(f'<line x1="{f(shx + math.cos(a) * (r_arc - 4))}" y1="{f(shy + math.sin(a) * (r_arc - 4))}" '
                 f'x2="{f(shx + math.cos(a) * (r_arc + 4))}" y2="{f(shy + math.sin(a) * (r_arc + 4))}" stroke="{SPACE}" stroke-width="2.6"/>')

    # threat chevron for the off-screen rock
    if soonest:
        inset = 0.07 * h
        dx, dy = soonest[0] - w / 2, soonest[1] - h / 2
        t = min((w / 2 - inset) / abs(dx) if dx else 1e9, (h / 2 - inset) / abs(dy) if dy else 1e9)
        ex, ey = w / 2 + dx * t, h / 2 + dy * t
        ang = math.degrees(math.atan2(dy, dx))
        arm = 0.045 * h
        g.append(f'<g transform="translate({f(ex)},{f(ey)}) rotate({f(ang)})" filter="url(#glowPx)">'
                 f'<path d="M{f(-arm)},{f(-arm * 0.8)} L0,0 L{f(-arm)},{f(arm * 0.8)}" fill="none" stroke="#ff5a1f" '
                 f'stroke-width="{f(arm * 0.35)}" stroke-linecap="round" stroke-linejoin="round"/></g>')

    # pause, top-left
    m, pb = 40 * ui, 120 * ui
    g.append(f'<rect x="{f(m)}" y="{f(m)}" width="{f(pb)}" height="{f(pb)}" rx="{f(pb * 0.18)}" fill="#2a3358" fill-opacity="0.85"/>')
    for i in (-1, 1):
        g.append(f'<rect x="{f(m + pb / 2 + i * pb * 0.13 - pb * 0.07)}" y="{f(m + pb * 0.25)}" width="{f(pb * 0.14)}" height="{f(pb * 0.5)}" fill="{ICE}"/>')
    # HP and wave, top centre, away from the thumbs
    g.append(f'<text x="{f(w / 2)}" y="{f(m + 52 * ui)}" text-anchor="middle" class="h1" font-size="{f(54 * ui)}">WAVE 3</text>')
    bar_w, bar_h = 520 * ui, 22 * ui
    bx, by = w / 2 - bar_w / 2, m + 80 * ui
    g.append(f'<rect x="{f(bx)}" y="{f(by)}" width="{f(bar_w)}" height="{f(bar_h)}" fill="#ffffff" fill-opacity="0.15"/>')
    g.append(f'<rect x="{f(bx)}" y="{f(by)}" width="{f(bar_w * 0.82)}" height="{f(bar_h)}" fill="{LAND}"/>')
    g.append(f'<text x="{f(bx + bar_w + 14 * ui)}" y="{f(by + bar_h * 0.92)}" class="hud" font-size="{f(30 * ui)}">82%</text>')

    # radar, top-right (Radar: 300 px, margin 40, range 70)
    rd = 300 * ui
    rcx, rcy = w - m - rd / 2, m + rd / 2
    rr = rd / 2
    scale = rr / (ARENA_R + 4)
    g.append(f'<clipPath id="c_radar"><circle cx="{f(rcx)}" cy="{f(rcy)}" r="{f(rr)}"/></clipPath>')
    g.append(f'<circle cx="{f(rcx)}" cy="{f(rcy)}" r="{f(rr)}" fill="{SPACE_DARK}" fill-opacity="0.75"/>')
    g.append(f'<g clip-path="url(#c_radar)">')
    g.append(f'<circle cx="{f(rcx)}" cy="{f(rcy)}" r="{f(ARENA_R * scale)}" fill="none" stroke="{ATMOS}" stroke-opacity="0.5" stroke-width="2.5"/>')
    g.append(f'<circle cx="{f(rcx)}" cy="{f(rcy)}" r="{f(PLANET_R * scale)}" fill="{OCEAN}"/>')
    vw, vh = w / 2 / PPU * scale, h / 2 / PPU * scale
    g.append(f'<rect x="{f(rcx + cx * scale - vw)}" y="{f(rcy - cy * scale - vh)}" width="{f(2 * vw)}" height="{f(2 * vh)}" '
             f'fill="none" stroke="#fff" stroke-opacity="0.35" stroke-width="2"/>')
    for name, x, y, _ in SCENE["rocks"]:
        rgb = "#%02x%02x%02x" % tuple(int(c * 255) for c in TINT[name])
        dx, dy = x * scale, -y * scale
        d = math.hypot(dx, dy)
        if d > rr: dx, dy = dx / d * rr, dy / d * rr
        g.append(f'<circle cx="{f(rcx + dx)}" cy="{f(rcy + dy)}" r="{f(max(3.5, min(8, SIZE[name] * scale)))}" fill="{rgb}"/>')
    g.append(f'<rect x="{f(rcx + sx * scale - 4)}" y="{f(rcy - sy * scale - 7)}" width="8" height="14" fill="#fff" '
             f'transform="rotate({heading} {f(rcx + sx * scale)} {f(rcy - sy * scale)})"/>')
    g.append('</g>')
    # threat ring on the rim, where the off-screen rock is
    tx, ty = 96 * scale, -6 * scale
    td = math.hypot(tx, ty)
    g.append(f'<circle cx="{f(rcx + tx / td * min(td, rr))}" cy="{f(rcy + ty / td * min(td, rr))}" r="12" fill="none" stroke="#ff5a1f" stroke-width="3"/>')
    return "\n".join(g)


# ── The whole tile ──────────────────────────────────────────────────────────
def text(x, y, cls, size, s, anchor="start"):
    return f'<text x="{f(x)}" y="{f(y)}" class="{cls}" font-size="{size}" text-anchor="{anchor}">{s}</text>'


def tile(font_dir):
    W, M = PHONE_W + 120, 60
    top = 210
    sheet_y = top + PHONE_H + 110
    H = sheet_y + 900
    o = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">',
         '<title>Kng Chak style tile: Ember (flat vector, landscape, camView 35)</title><defs>', *defs(font_dir), '</defs>',
         f'<rect width="{W}" height="{H}" fill="{SPACE_DARK}"/>',
         text(M, 92, "h1", 64, "KNG CHAK · STYLE TILE · EMBER"),
         text(M, 140, "t", 26, "#23 · flat vector · 2–3 cel tones · light from the top left · only energy glows · "
                               "landscape 2340 × 1080 at real pixel size · camView 35 (≈ 15.4 px per unit)"),
         text(M, top - 18, "h2", 30, "Phone screen · camView 35"),
         text(M + 420, top - 18, "t", 24, "ship ≈ 46 px long · shard ≈ 26 px · iron ≈ 56 px · planet ≈ 309 px · HUD at its real size"),
         f'<g transform="translate({M},{top})"><clipPath id="c_phone"><rect width="{PHONE_W}" height="{PHONE_H}" rx="36"/></clipPath>'
         f'<g clip-path="url(#c_phone)">{phone()}</g>'
         f'<rect width="{PHONE_W}" height="{PHONE_H}" rx="36" fill="none" stroke="#2c3563" stroke-width="4"/></g>']

    # ── asset sheet ──
    y0 = sheet_y
    o.append(text(M, y0, "h2", 30, "Asset sheet"))
    o.append(text(M + 210, y0, "t", 24, "enlarged · export at 32 px per unit (planets 64) · grey parts are tinted in Unity"))

    # rocket parts
    k = 80                         # px per unit here (32 ppu × 2.5)
    cy = y0 + 330
    o.append(text(M, y0 + 60, "lb", 24, "ROCKET PARTS · separate sprites, so skins can swap them (#80)"))
    parts = [("p_helmet", "helmet nose", -1.0), ("p_halberd", "halberd nose", -1.2), ("p_body", "body", 0.35),
             ("p_fins", "fins", 0.9), ("p_grille", "engine grille", 1.35), ("p_stripe", "stripe mask", 0.66)]
    for i, (pid, label, yc) in enumerate(parts):
        x = M + 100 + i * 165
        extra = f'<use href="#{pid}_trim"/>' if pid in ("p_helmet", "p_halberd") else ""
        if pid == "p_body": extra = '<use href="#p_porthole"/>'
        fill = ' fill="#ffffff"' if pid == "p_stripe" else ""
        o.append(f'<g transform="translate({x},{f(cy - yc * k)}) scale({k})"><use href="#{pid}"{fill}/>{extra}</g>')
        o.append(text(x, cy + 150, "t", 20, label, "middle"))
    # assembled
    for j, (nose, heat, fl, label) in enumerate([("soft", "soft", 2.2, "soft · flame soft"), ("hard", "boost", 3.0, "hard · flame boost")]):
        x = M + 1120 + j * 200
        o.append(f'<g transform="translate({x},{cy - 90}) scale({k * 0.8})">{ship(nose, heat, fl)}</g>')
        o.append(text(x, cy - 260, "lb", 22, label, "middle"))
    o.append(text(M, cy + 250, "t", 20, "The hull is lit from its centre line (light strip, shadow on both edges), so it still reads right when the ship turns."))
    o.append(text(M, cy + 278, "t", 20, "Light from the top left stays on things that don't rotate: rocks and the planet."))

    # rocks
    rx0 = M + 1520
    o.append(text(rx0, y0 + 60, "lb", 24, "ROCKS · greyscale export, tinted by RockType.Tint"))
    order = ["shard", "rock", "comet", "iron", "cluster"]
    rs = 34  # px per unit
    for i, name in enumerate(order):
        x = rx0 + 60 + i * 158
        s = SIZE[name] * rs
        o.append(f'<g transform="translate({x},{y0 + 170}) scale({f(s)})">{rock(name, tinted=False)}</g>')
        if name == "comet":
            o.append(f'<g transform="translate({x},{y0 + 300}) rotate(-35) scale({f(s * 0.6)})" filter="url(#t_comet)"><use href="#g_tail"/></g>')
        o.append(f'<g transform="translate({x},{y0 + 300}) scale({f(s)})">{rock(name)}</g>')
        o.append(text(x, y0 + 395, "lb", 22, name.capitalize(), "middle"))
        o.append(text(x, y0 + 422, "t", 18, f"r {SIZE[name]} · {round(2 * SIZE[name] * 32)} px", "middle"))
    o.append(text(rx0, y0 + 460, "t", 20, "Top: export art. Bottom: in game. The comet tail is its own sprite and points away from the planet."))

    # states and heat
    sy = y0 + 540
    o.append(text(rx0, sy, "lb", 24, "STATES · primed overlay and the four heats"))
    o.append(f'<g transform="translate({rx0 + 60},{sy + 120}) scale({1.4 * rs})">{rock("rock")}'
             f'<g filter="url(#glow)" style="color:#ff6ad5"><use href="#g_prime"/></g></g>')
    o.append(text(rx0 + 60, sy + 215, "t", 18, "primed", "middle"))
    o.append(text(rx0 + 60, sy + 240, "t", 18, "gold → magenta", "middle"))
    for i, heat in enumerate(["soft", "boost", "slingshot", "stunned"]):
        x = rx0 + 200 + i * 150
        o.append(f'<g transform="translate({x},{sy + 45}) scale(52)">{flame(heat, 2.4, y=0)}</g>')
        o.append(text(x, sy + 215, "t", 18, f"{heat} {HEAT[heat][1]}", "middle"))

    # palette
    px0, py0 = M, y0 + 680
    o.append(text(px0, py0, "lb", 24, "EMBER PALETTE"))
    sw = [(SPACE, "space"), (SPACE_DARK, "space dark"), (OCEAN, "ocean"), (DEEP, "deep"), (LAND, "land"), (ICE, "ice"), (ATMOS, "atmosphere")]
    for i, (c, n) in enumerate(sw):
        x = px0 + i * 200
        o.append(f'<rect x="{x}" y="{py0 + 24}" width="180" height="90" fill="{c}" stroke="#2c3563" stroke-width="2"/>')
        o.append(text(x, py0 + 142, "t", 18, f"{n} {c}"))
    o.append(text(px0, py0 + 200, "t", 20, "Planet land and ocean shown in colour here; they're exported greyscale and tinted per district (#42)."))
    o.append("</svg>")
    return "\n".join(o)


def phone_svg(font_dir):
    return "\n".join([f'<svg xmlns="http://www.w3.org/2000/svg" width="{PHONE_W}" height="{PHONE_H}" viewBox="0 0 {PHONE_W} {PHONE_H}">',
                      "<title>Kng Chak style tile: Ember phone screen at real size</title><defs>", *defs(font_dir), "</defs>",
                      phone(), "</svg>"])


if __name__ == "__main__":
    out = sys.argv[1]
    fonts = sys.argv[2] if len(sys.argv) > 2 else "../../Assets/_Game/Fonts"
    jost, atomic = (f"{fonts}/Jost", f"{fonts}/AtomicAge") if len(sys.argv) <= 2 else (fonts, fonts)
    for name, svg in [("kc_styletile_ember.svg", tile), ("kc_styletile_ember_phone.svg", phone_svg)]:
        doc = svg("@@FONTS@@").replace("url('@@FONTS@@/Jost", f"url('{jost}/Jost").replace("url('@@FONTS@@/AtomicAge", f"url('{atomic}/AtomicAge")
        open(f"{out}/{name}", "w", encoding="utf-8", newline="\n").write(doc)
    print("ok")
