"""Shapes for the UI art (#94): logo, HP bar, pause button, radar frame and buttons, as SVG.

export_ui.py uses these to cut the sprites. Sizes are the game's own (CanvasScaler 1920 x 1080),
so a piece can drop into the spot the code already uses.
"""
import base64, math, os, random, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, "..", "..", "..", "Assets", "_Game", "Fonts")
CHROME = r"C:\Program Files\Google\Chrome\Application\chrome.exe"
FIRE = ("#c0260f", "#ff5a1f", "#ffb347")
ICE, ICE_LOW, CYAN, GREEN, EMBER = "#f2f9fc", "#b3cbdc", "#4fd8e8", "#5cb85a", "#ff5a1f"
IRON_HI, IRON, IRON_LOW, PLATE, PLATE_LOW = "#8794a8", "#5d6b7d", "#3a4557", "#1d2340", "#151a30"


def rgb(h):
    return [int(h[i:i + 2], 16) for i in (1, 3, 5)]


def p(points):
    return "M" + "L".join(f"{x:.1f},{y:.1f}" for x, y in points) + "Z"


def chamfer(x, y, w, h, c):
    return [(x + c, y), (x + w - c, y), (x + w, y + c), (x + w, y + h - c), (x + w - c, y + h), (x + c, y + h), (x, y + h - c), (x, y + c)]


def rivet(x, y, r=4):
    return f'<circle cx="{x + .8}" cy="{y + 1}" r="{r}" fill="{IRON_LOW}"/><circle cx="{x}" cy="{y}" r="{r * .82:.1f}" fill="{IRON_HI}"/>'


def plate(w, h, c=18, rim=7, fill=PLATE, low=PLATE_LOW, rivets=True, line=CYAN, tilt=.06):
    """An iron-rimmed panel: light on the top left, shadow on the bottom right, one thin energy line inside."""
    o, i = chamfer(0, 0, w, h, c), chamfer(rim, rim, w - 2 * rim, h - 2 * rim, c - rim * .5)
    s = f'<path d="{p(o)}" fill="{IRON}"/>'
    s += f'<path d="{p([o[7], o[0], o[1], (o[1][0] - 2, rim * .45), (o[0][0] + 1, rim * .45), (rim * .45, o[7][1] + 1), (rim * .45, o[6][1]), o[6]])}" fill="{IRON_HI}"/>'
    s += f'<path d="{p([o[2], o[3], o[4], o[5], (o[5][0], h - rim * .5), (o[4][0] - 1, h - rim * .5), (w - rim * .5, o[3][1] - 1), (w - rim * .5, o[2][1])])}" fill="{IRON_LOW}"/>'
    s += f'<path d="{p(i)}" fill="{fill}"/><path d="{p([i[3], i[4], i[5], i[6], (i[6][0], h * (.5 + tilt)), (i[3][0], h * (.5 - tilt))])}" fill="{low}"/>'
    if line:
        k = chamfer(rim + 5, rim + 5, w - 2 * rim - 10, h - 2 * rim - 10, c - rim * .5 - 2)
        s += f'<path d="{p(k)}" fill="none" stroke="{line}" stroke-width="2" opacity=".55"/>'
    if rivets:
        s += "".join(rivet(x, y, rim * .36) for x in (c * .5 + rim * .36, w - c * .5 - rim * .36) for y in (c * .5 + rim * .36, h - c * .5 - rim * .36))
    return s


def pause(size=120, down=False):
    g = plate(size, size, 24, 8, *((PLATE_LOW, "#0f1326") if down else ()))
    for x in (.37, .63):
        w, h, c = size * .14, size * .42, 5
        q = chamfer(size * x - w / 2, size * .29, w, h, c)
        g += f'<path d="{p(q)}" fill="{ICE}"/><path d="{p([(size * x, q[0][1]), q[1], q[2], q[3], q[4], (size * x, q[4][1])])}" fill="{ICE_LOW}"/>'
    return g


def icon_play(r=38):
    """A play triangle with cut corners. Origin = its middle."""
    a, b, c = (-r * .62, -r), (r * .98, 0), (-r * .62, r)
    k, pts = .12, []
    for q0, q1, q2 in ((c, a, b), (a, b, c), (b, c, a)):
        pts += [tuple(q1[i] + (q0[i] - q1[i]) * k for i in (0, 1)), tuple(q1[i] + (q2[i] - q1[i]) * k for i in (0, 1))]
    low = [pts[3], pts[4], pts[5], (pts[5][0], 0), ((pts[2][0] + pts[3][0]) / 2, 0)]
    return f'<path d="{p(pts)}" fill="{ICE}"/><path d="{p(low)}" fill="{ICE_LOW}"/>'


def icon_gear(r=35, teeth=8):
    """Settings. Eight teeth, like the blade. Origin = its middle."""
    out, step = [], 360 / teeth
    for k in range(teeth):
        a = k * step
        out += [polar(r * .74, a - step * .33), polar(r, a - step * .20), polar(r, a + step * .20), polar(r * .74, a + step * .33)]
    hole = [polar(r * .34, -45 * k) for k in range(8)]
    whole = p(out) + p(hole)
    big = r * 1.2
    return (f'<path d="{whole}" fill="{ICE}" fill-rule="evenodd"/><clipPath id="gear_low"><path d="{p([(-big, 0), (big, 0), (big, big), (-big, big)])}"/></clipPath>'
            f'<path d="{whole}" fill="{ICE_LOW}" fill-rule="evenodd" clip-path="url(#gear_low)"/>')


def icon_sign(plus, r=20, t=5.5):
    """Plus or minus, for the settings steps. Origin = its exact middle."""
    if plus:
        pts = [(-t, -r), (t, -r), (t, -t), (r, -t), (r, t), (t, t), (t, r), (-t, r), (-t, t), (-r, t), (-r, -t), (-t, -t)]
        low = [(-r, 0), (r, 0), (r, t), (t, t), (t, r), (-t, r), (-t, t), (-r, t)]
    else:
        pts, low = [(-r, -t), (r, -t), (r, t), (-r, t)], [(-r, 0), (r, 0), (r, t), (-r, t)]
    return f'<path d="{p(pts)}" fill="{ICE}"/><path d="{p(low)}" fill="{ICE_LOW}"/>'


def mouse(w=280, h=430, cable=46):
    """How to Play's mouse: orange left button to boost, blue right button to brake, arrows for moving it. Origin = the top left of its body."""
    half = [(.50, 0), (.76, 0), (.93, .10), (1, .34), (.98, .72), (.84, .93), (.64, 1), (.50, 1)]     # the right side, from the top
    body = lambda k: [(w * (.5 + sx * (x - .5)) - sx * k * (0 if x == .5 else 1), k + y * (h - 2 * k)) for sx, side in ((1, half), (-1, half[-2:0:-1])) for x, y in side]
    o, i, m, split = body(0), body(11), w / 2, h * .44
    clip = lambda n, pts, g: f'<clipPath id="{n}"><path d="{p(pts)}"/></clipPath><g clip-path="url(#{n})">{g}</g>'
    s = f'<rect x="{m - 9}" y="{-cable}" width="18" height="{cable + 6}" fill="{IRON_LOW}"/><rect x="{m - 9}" y="{-cable}" width="7" height="{cable + 6}" fill="{IRON}"/>'
    s += f'<rect x="{m - 17}" y="-14" width="34" height="22" fill="{IRON}"/><rect x="{m - 17}" y="-14" width="34" height="5" fill="{IRON_HI}"/>'
    lit = [(-9, -9), (w * .8, -9), (w * .1, h), (-9, h)]                                           # the top left part of the rim
    edge = lambda c: f'<path d="{p(o)}" fill="{IRON}" stroke="{c}" stroke-width="10"/>'
    s += clip("mouse_out", o, edge(IRON_LOW) + clip("mouse_lit", lit, edge(IRON_HI)))
    keys = ""
    for x, c, low in ((0, "#ff6a2a", "#e2481a"), (m, "#2f8fa8", "#226d86")):
        keys += f'<rect x="{x}" width="{m}" height="{split}" fill="{c}"/><rect x="{x}" y="{split * .56}" width="{m}" height="{split * .44}" fill="{low}"/>'
    keys += f'<rect y="{split}" width="{w}" height="{h}" fill="{PLATE}"/><rect y="{h * .74}" width="{w}" height="{h}" fill="{PLATE_LOW}"/>'
    keys += f'<rect x="{m - 5}" width="10" height="{split}" fill="{IRON_LOW}"/><rect y="{split - 4}" width="{w}" height="9" fill="{IRON_LOW}"/>'
    s += clip("mouse_in", i, keys)
    s += f'<path d="{p(chamfer(m - 19, h * .11, 38, 92, 12))}" fill="{IRON_LOW}"/><path d="{p(chamfer(m - 13, h * .11 + 6, 26, 80, 8))}" fill="{ICE_LOW}"/>'
    s += "".join(f'<rect x="{m - 13}" y="{h * .11 + 16 + 14 * k}" width="26" height="5" fill="{IRON}"/>' for k in range(5))
    arrow = p([(0, -50), (17, -31), (6, -31), (6, -12), (-6, -12), (-6, -31), (-17, -31)])
    return s + f'<g transform="translate({m} {h * .70})">' + "".join(f'<path d="{arrow}" transform="rotate({90 * k})" fill="{ICE_LOW if k == 2 else ICE}"/>' for k in range(4)) + "</g>"


def phone(w=720, h=350):
    """How to Play's phone, held sideways. The game puts the thumbs and the pause button on top."""
    return plate(w, h, 40, 16, "#1a2042", "#141934", rivets=False, tilt=.05)


def button(size=94, main=False):
    """The square that stretches into every button. The tone changes along a level line, so stretching keeps it clean."""
    return plate(size, size, 26, 8, *(("#ff6a2a", "#e2481a") if main else ()), line="#ffd36a" if main else CYAN, tilt=0)


def hp_frame(w=520, h=22):
    """Origin = the top left of the fill, as Hud places it."""
    e, c = 9, 15
    o, i = chamfer(-e - 6, -e, w + 2 * e + 12, h + 2 * e, c), chamfer(-5, -4, w + 10, h + 8, 8)
    s = f'<path d="{p(o)}" fill="{IRON}"/><path d="{p([o[7], o[0], o[1], (o[1][0] - 1, -e + 3), (o[0][0] + 1, -e + 3), (o[7][0] + 3, o[7][1] + 1)])}" fill="{IRON_HI}"/>'
    s += f'<path d="{p([o[3], o[4], o[5], (o[5][0], h + e - 3), (o[4][0] - 1, h + e - 3), (o[3][0] - 3, o[3][1])])}" fill="{IRON_LOW}"/><path d="{p(i)}" fill="#0f1326"/>'
    s += f'<g transform="translate(-46 {h / 2})"><circle r="25" fill="{IRON_LOW}"/><circle r="24" cx="-.8" cy="-.8" fill="{IRON}"/><circle r="19" fill="#0f1326"/>{planet(16)}</g>'
    return s


def hp_fill(w=8, h=22):
    """Greys, to tint. The lower half is a step darker."""
    return f'<rect width="{w}" height="{h}" fill="#fff"/><rect y="{h * .55}" width="{w}" height="{h * .45}" fill="#bfbfbf"/>'


def hp_marks(w=520, h=22):
    return "".join(f'<rect x="{w * k / 4 - 1.5}" width="3" height="{h}" fill="#0f1326" opacity=".55"/>' for k in (1, 2, 3))


def hp_shield(w=32, h=22):
    """One stripe between two 3 px ends. The 26 px middle repeats."""
    s = f'<rect width="{w}" height="{h}" fill="{CYAN}" opacity=".55"/><clipPath id="sh"><rect width="{w}" height="{h}"/></clipPath><g clip-path="url(#sh)">'
    s += "".join(f'<path d="M{k},{h}l{h},-{h}h9l-{h},{h}Z" fill="#c9fbff" opacity=".75"/>' for k in range(-49, w + 27, 26))
    return s + f'</g><rect x="1.5" y="1.5" width="{w - 3}" height="{h - 3}" fill="none" stroke="#c9fbff" stroke-width="3"/>'


def planet(r):
    """Ember in flat shapes, as a badge."""
    return (f'<g transform="scale({r / 16})"><circle r="16" fill="#2f8fa8"/><path d="M-13,-7C-8,-15 1,-13 2,-8S-4,-1 -7,1S-16,-1 -13,-7Z M3,2C8,-1 13,1 12,6S5,13 2,10S-1,5 3,2Z" fill="{GREEN}"/>'
            f'<path d="M11.3,-11.3A16,16 0 0 1 -11.3,11.3A20,20 0 0 0 11.3,-11.3Z" fill="#0f1326" opacity=".35"/></g>')


def radar_frame(d=300):
    """Goes round the 300 px radar. Origin = the radar's middle."""
    r = d / 2
    s = f'<path fill-rule="evenodd" fill="{IRON}" d="M{-r - 15},0a{r + 15},{r + 15} 0 1 0 {d + 30},0a{r + 15},{r + 15} 0 1 0 {-d - 30},0ZM{-r},0a{r},{r} 0 1 0 {d},0a{r},{r} 0 1 0 {-d},0Z"/>'
    q = .7071
    for rr, col, sgn in ((r + 13, IRON_HI, 1), (r + 13, IRON_LOW, -1)):
        s += f'<path d="M{-rr * q * sgn:.1f},{rr * q * sgn:.1f}A{rr},{rr} 0 0 1 {rr * q * sgn:.1f},{-rr * q * sgn:.1f}" fill="none" stroke="{col}" stroke-width="4"/>'
    s += f'<circle r="{r + 1.5}" fill="none" stroke="#0f1326" stroke-width="3"/>'
    for k in range(4):                                  # four clamps
        s += f'<g transform="rotate({45 + 90 * k})"><path d="{p([(-24, -r - 19), (24, -r - 19), (17, -r + 5), (-17, -r + 5)])}" fill="{IRON_LOW}"/><path d="{p([(-22, -r - 18), (22, -r - 18), (15.500, -r + 2), (-15.500, -r + 2)])}" fill="{IRON}"/>{rivet(0, -r - 8, 4.5)}</g>'
    return s


def radar(d=300):
    """What the game's code draws inside the frame. Only for the preview."""
    r, k = d / 2, d / 2 / 70
    s = f'<circle r="{r}" fill="#0e0f22" opacity=".8"/><circle r="{66 * k}" fill="none" stroke="{CYAN}" stroke-width="3" opacity=".5"/>'
    s += f'<clipPath id="rc"><circle r="{r}"/></clipPath><rect clip-path="url(#rc)" x="{-62.2 * k}" y="{-35 * k}" width="{124.4 * k}" height="{70 * k}" fill="none" stroke="#fff" stroke-width="2" opacity=".35"/><circle r="{10 * k}" fill="#2f8fa8"/>'
    for x, y, c, q in ((-34, -15, "#bff6ff", 4), (-40, 17, "#8a5a7a", 7), (-17, -21, "#c49a74", 3.500), (-21, -18, "#c49a74", 3.500), (30, -19, "#b08a68", 4), (34, 15, "#5d6b7d", 5), (46, 3, "#b08a68", 4), (2, 52, "#8a5a7a", 7)):
        s += f'<circle cx="{x * k:.1f}" cy="{y * k:.1f}" r="{q}" fill="{c}"/>'
    s += f'<circle cx="{-17 * k}" cy="{-21 * k}" r="11" fill="none" stroke="{EMBER}" stroke-width="3"/><rect x="-4" y="-7" width="8" height="14" fill="#fff" transform="translate({19 * k} {-8 * k}) rotate(60)"/>'
    return s


# ------------------------------------------------------------------ logo
def polar(r, deg):
    return r * math.sin(math.radians(deg)), -r * math.cos(math.radians(deg))


def ring_fire(r, wide, start, span=310, seed=4):
    """Fire that runs round a circle behind the dragon: thin at its tail (start, in degrees), then tongues licking outward."""
    s = ""
    for (reach, fat), c in zip(((1, 1), (.80, .70), (.56, .42)), FIRE):
        rnd, d, w0, sp = random.Random(seed), [], wide * fat, span * reach

        def half(t):
            return w0 * (t ** .55) * (1 - t) ** .42 * 1.55 + 4 * (1 - t)
        ts = [i / 60 for i in range(61)]
        d.append(p([polar(r + half(t), start - sp * t) for t in ts] + [polar(r - half(t) * .8, start - sp * t) for t in ts[::-1]]))
        n = int(17 * reach)
        for k in range(n):
            t = .08 + .90 * (k + rnd.uniform(.1, .9)) / n
            h, a, long, tall = half(t), start - sp * t, rnd.uniform(16, 30), wide * rnd.uniform(.35, 1.0) * (.5 + .5 * fat)
            q0, q1, q2, q3, q4 = polar(r + h * .5, a + 9), polar(r + h + tall * .35, a - long * .35), polar(r + h + tall, a - long), polar(r + h * .75, a - long * .55), polar(r - h * .2, a - 6)
            d.append(f"M{q0[0]:.1f},{q0[1]:.1f}Q{q1[0]:.1f},{q1[1]:.1f} {q2[0]:.1f},{q2[1]:.1f}Q{q3[0]:.1f},{q3[1]:.1f} {q4[0]:.1f},{q4[1]:.1f}Z")
        s += f'<g fill="{c}">' + "".join(f'<path d="{k}"/>' for k in d) + "</g>"
    return s


def word(size=236, x=118, y=232, t="KNG CHAK"):
    k0 = size / 236
    f = f'font-family="Atomic Age" font-size="{size}" x="{x}" y="{y}"'
    c = f"low{size}{x}"
    cut = [(0, -66), (300, -82), (420, -62), (700, -86), (880, -64), (1120, -84), (1300, -70), (1300, 170), (0, 170)]
    s = f'<defs><clipPath id="{c}"><path d="{p([(x - 118 * k0 + a * k0, y + b * k0) for a, b in cut])}"/></clipPath></defs>'
    s += f'<g stroke="#140d26" stroke-width="{22 * k0}" stroke-linejoin="round" fill="#140d26"><text {f}>{t}</text><text {f} transform="translate({9 * k0} {11 * k0})">{t}</text></g>'
    for k in range(9, 0, -1):
        s += f'<text {f} transform="translate({k * k0:.1f} {k * 1.15 * k0:.1f})" fill="{IRON_LOW if k > 4 else IRON}">{t}</text>'
    return s + f'<text {f} fill="{ICE}">{t}</text><text {f} fill="{ICE_LOW}" clip-path="url(#{c})">{t}</text>'


def dragon(x, y, turn, k=1.0):
    b = base64.b64encode(open(os.path.join(HERE, "dragon.png"), "rb").read()).decode()
    return f'<image href="data:image/png;base64,{b}" x="-142.5" y="-115" width="285" height="230" transform="translate({x} {y}) rotate({turn}) scale({k})"/>'


def picture(name, w, h):
    b = base64.b64encode(open(os.path.join(HERE, name), "rb").read()).decode()
    return f'<image href="data:image/png;base64,{b}" x="{-w / 2}" y="{-h / 2}" width="{w}" height="{h}"/>'


def fire_and_dragon():
    """Goes round the blade. Origin = the blade's middle."""
    a, r = 58, 154
    dx, dy = polar(r + 6, a)
    return ring_fire(r, 25, a - 20) + dragon(dx, dy, a + 76, .56)


BLADE, EYE = 262, 120                       # across, in the same size as fire_and_dragon


def emblem():
    return picture("eye.png", EYE, EYE) + picture("blade.png", BLADE, BLADE) + fire_and_dragon()


def shot(body, w, h, out, scale=1):
    """Draws an SVG with headless Chrome, clear where nothing is drawn."""
    url = lambda f: "file:///" + os.path.abspath(f).replace("\\", "/").replace(" ", "%20").replace("[", "%5B").replace("]", "%5D")
    css = f'@font-face{{font-family:"Atomic Age";src:url("{url(os.path.join(FONTS, "AtomicAge", "AtomicAge-Regular.ttf"))}")}}html,body{{margin:0}}svg{{display:block}}'
    html = f'<!doctype html><meta charset="utf-8"><style>{css}</style><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}">{body}</svg>'
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        page = os.path.join(tmp, "page.html")
        open(page, "w", encoding="utf-8").write(html)
        subprocess.run([CHROME, "--headless=new", "--hide-scrollbars", "--disable-lcd-text", "--allow-file-access-from-files", f"--user-data-dir={tmp}/c",
                        "--virtual-time-budget=4000", "--default-background-color=00000000", f"--force-device-scale-factor={scale}",
                        f"--window-size={w},{h}", f"--screenshot={os.path.abspath(out)}", url(page)], check=True, capture_output=True, timeout=60)
