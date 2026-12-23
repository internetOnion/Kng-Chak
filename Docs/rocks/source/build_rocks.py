"""Kng Chak rocks (#83): craggy stone with craters, all 6 types, 3 variants each.

Step 1, Blender (renders big layers into <tmp>, about 20 seconds a rock):
    blender -b --factory-startup -P Docs/rocks/source/build_rocks.py -- <tmp> [type ...]
    (name types, e.g. "iron cluster", to render only those; several can run side by side)
Step 2, Blender (saves kc_rocks.blend with every rock, at a lower detail to keep the file small):
    blender -b --factory-startup -P Docs/rocks/source/build_rocks.py -- <tmp> blend
Step 3, Python with Pillow and numpy (writes the sprites and the previews):
    python Docs/rocks/source/export_rocks.py <tmp>

Every rock is a sphere pushed in and out: flat cuts give the chunky shape, noise the crags,
and dents the craters. The pale ridges and dark craters are coloured from the same numbers.
Models use radius 1 = RockType.Size. Light comes from the top left (art guide).
"""
import bpy, math, os, sys
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
TMP, *ONLY = sys.argv[sys.argv.index("--") + 1:]
ENV = os.environ.get            # KC_DETAIL, KC_PIXELS and KC_SAMPLES make quick drafts; KC_SEEDS="1,2" tries other seeds
DETAIL, PIXELS, SAMPLES = int(ENV("KC_DETAIL", 7)), int(ENV("KC_PIXELS", 640)), int(ENV("KC_SAMPLES", 32))

SIZE = {"shard": 0.85, "rock": 1.4, "comet": 1.1, "iron": 1.8, "cluster": 2.4, "golden": 1.4}     # RockType.Size
SEEDS = {"shard": (91, 92, 93), "rock": (11, 12, 16), "comet": (51, 55, 53), "iron": (72, 76, 77),
         "cluster": (111, 112, 113), "golden": (31, 35, 33)}
# dark stone, stone, pale ridges, inside of the craters, nuggets
COLOURS = {
    "shard": ("#54403a", "#a98465", "#f8dcb0", "#38292a", "#000000"),
    "rock": ("#3d3230", "#8f7561", "#efd9b8", "#2a2025", "#000000"),
    "comet": ("#2f7fae", "#77c6e0", "#f0fdff", "#1f5f8d", "#7ff0ff"),
    "iron": ("#36414f", "#67788d", "#b4c6da", "#222a36", "#000000"),
    "cluster": ("#3b2a42", "#7f5a7c", "#dcb4d5", "#291c32", "#000000"),
    "golden": ("#4a331f", "#94692f", "#f3c662", "#33200f", "#ffb21f"),
}
SURFACE = {     # metal, roughness, and the nuggets' metal, roughness and glow
    "iron": (0.55, 0.5, 0, 0.5, 0), "comet": (0, 0.3, 0, 0.1, 0.7), "golden": (0, 0.85, 0.75, 0.28, 0.35),
}
LIGHT = Vector((-0.55, 0.62, 0.56)).normalized()


def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c] + [1.0]


# ------------------------------------------------------------------ noise
def perlin(p, seed):
    rnd = np.random.RandomState(seed)
    perm = np.tile(rnd.permutation(256), 3)
    grad = rnd.normal(size=(256, 3))
    grad /= np.linalg.norm(grad, axis=1)[:, None]
    cell = np.floor(p).astype(int)
    f = p - cell
    cell &= 255
    u = f * f * f * (f * (f * 6 - 15) + 10)
    out = 0
    for corner in np.ndindex(2, 2, 2):
        c = np.array(corner)
        h = perm[perm[perm[(cell[:, 0] + c[0]) & 255] + ((cell[:, 1] + c[1]) & 255)] + ((cell[:, 2] + c[2]) & 255)]
        out = out + np.prod(np.abs(1 - c - u), axis=1) * np.sum(grad[h] * (f - c), axis=1)
    return out * 1.5


def soft(p, octaves, seed):
    return sum(perlin(p * 2 ** k + 7.3 * k, seed + k) * 0.5 ** k for k in range(octaves))


def ridged(p, octaves, seed):
    """Sharp crests between hollows, for crags."""
    return sum((1 - 2 * np.abs(perlin(p * 2 ** k + 3.1 * k, seed + k))) * 0.5 ** k for k in range(octaves)) / 1.6


def smooth_min(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def unit(v):
    return v / np.linalg.norm(v, axis=-1, keepdims=True)


# ------------------------------------------------------------------ one lump of rock
def lump(seed, scale, craters=(0.50, 0.40, 0.32, 0.25, 0.20), depth=0.34, nuggets=0, cuts=9, cut=(0.73, 0.88),
         low=0.16, crag=0.095, fine=0.030, edge=0.05, block=None):
    """Returns (object, points). craters: how wide each one is, in radians. block: turn in degrees, for a squarish lump."""
    rnd = np.random.RandomState(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=DETAIL, radius=1)
    o = bpy.context.object
    d = np.empty(len(o.data.vertices) * 3)
    o.data.vertices.foreach_get("co", d)
    d = unit(d.reshape(-1, 3))
    size = np.array(scale)
    if block is None:
        r = 1 / np.sqrt(np.sum((d / size) ** 2, axis=1))
    else:
        a, t = math.radians(block), 0.32        # turned, and tipped so one side face shows
        turn = np.array([[math.cos(a), math.sin(a), 0], [-math.sin(a), math.cos(a), 0], [0, 0, 1]])
        tip = np.array([[1, 0, 0], [0, math.cos(t), math.sin(t)], [0, -math.sin(t), math.cos(t)]])
        r = 1 / np.power(np.sum(np.abs(d @ (tip @ turn).T / size) ** 7, axis=1), 1 / 7)
    r = r * (1 + low * soft(d * 1.25, 3, seed))
    for _ in range(cuts):
        facing, height = d @ unit(rnd.normal(size=3)), rnd.uniform(*cut)
        r = np.where(facing > 0.15, smooth_min(r, height / np.maximum(facing, 0.15), edge), r)

    warped = d + 0.10 * np.stack([soft(d * 2.6 + 9 * k, 2, seed + 40 + k) for k in range(3)], 1)
    big, small = ridged(warped * 1.7, 2, seed + 5), ridged(warped * 4.0, 2, seed + 9)
    bumps = crag * big + fine * small
    dent, hole, rim, nugget = (np.zeros(len(d)) for _ in range(4))
    wobble = 1 + 0.16 * soft(d * 5, 2, seed + 20)
    placed = []
    for width in craters:
        for _ in range(400):        # somewhere the camera sees, clear of the others
            at = unit(rnd.normal(size=3))
            if at[2] > 0.12 and all(math.acos(np.clip(at @ c, -1, 1)) > (width + w) * 1.12 for c, w in placed):
                placed.append((at, width))
                break
    for i, (at, width) in enumerate(placed):
        t = np.arccos(np.clip(d @ at, -1, 1)) / width * wobble      # 0 in the middle, 1 at the edge
        s = np.clip((t - 0.72) / 0.28, 0, 1)
        inside, lip = 1 - s * s * (3 - 2 * s), np.exp(-((t - 1.06) / 0.17) ** 2)
        dent += 0.10 * width * lip - depth * width * (1 - np.clip(t, 0, 1) ** 2.2)
        hole, rim = np.maximum(hole, inside), np.maximum(rim, lip)
        bumps = bumps * (1 - 0.75 * inside)
        if i < nuggets:
            dent += (depth + 0.36) * width * np.sqrt(1 - np.clip(t / 0.8, 0, 1) ** 2)
            nugget = np.maximum(nugget, t < 0.79)
    crests = big * 0.8 + small * 0.6 + 0.12 * ridged(warped * 9, 2, seed + 13)
    lo, hi = np.percentile(crests, [8, 97])
    for name, v in dict(hole=hole, rim=rim, nugget=nugget, ridge=np.clip((crests - lo) / (hi - lo), 0, 1)).items():
        o.data.attributes.new(name, "FLOAT", "POINT").data.foreach_set("value", v.astype(np.float32))
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    return o, d * (r + bumps + dent)[:, None]


def spin(p, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return np.stack([p[:, 0] * c - p[:, 1] * s, p[:, 0] * s + p[:, 1] * c, p[:, 2]], 1)


# ------------------------------------------------------------------ the 6 types
def make_rock(v, seed):
    """Craggy boulder with big craters: the baseline."""
    return [lump(seed, [(1, 0.88, 0.85), (0.86, 1, 0.85), (1, 0.80, 0.85)][v])]


def make_shard(v, seed):
    """Thin splinter: the only long, pointed one."""
    o, p = lump(seed, (1, 1, 0.8), (0.26, 0.18, 0.14), 0.2, cuts=12, cut=(0.67, 0.86), low=0.14, crag=0.05, edge=0.02)
    y = p[:, 1] / np.abs(p[:, 1]).max()
    k = (0.43, 0.38, 0.47)[v] * (1 - np.abs(y) ** 1.4) ** 0.55 * (1 + 0.12 * y)
    p = np.stack([p[:, 0] * k + 0.10 * np.sin(y * 2.4), y, p[:, 2] * k * 1.15], 1)
    return [(o, spin(p, (-24, 18, -52)[v]))]


def make_comet(v, seed):
    """Ball of ice with glowing ice in its craters. The tail is its own sprite, so it can follow the flight."""
    return [lump(seed, (1, 0.96, 0.9), (0.50, 0.38, 0.30, 0.24), nuggets=4, cuts=18, cut=(0.80, 0.91), low=0.08,
                 crag=0.05, fine=0.022, edge=0.012)]


def make_iron(v, seed):
    """Heavy block of metal with smooth dents, like a real iron meteorite: the only square one."""
    return [lump(seed, [(0.80, 0.80, 0.78), (0.88, 0.70, 0.74), (0.74, 0.84, 0.78)][v], (0.52, 0.34, 0.24, 0.18, 0.15, 0.13),
                 0.42, cuts=6, cut=(0.80, 0.91), low=0.05, crag=0.03, fine=0.014, edge=0.03, block=(14, -12, 32)[v])]


def make_cluster(v, seed):
    """Three boulders stuck together, one for each rock it splits into (RockType_Cluster.SplitCount)."""
    out = []
    for i in range(3):
        o, p = lump(seed + i * 7, (0.86, 1, 0.85), (0.52, 0.38, 0.26))
        out.append((o, spin(p * 0.52 + np.array([0, 0.47, 0]), (5, -55, 30)[v] + 120 * i)))
    return out


def make_golden(v, seed):
    """Boulder full of gold nuggets. Only this one has gold, so it reads as a reward."""
    return [lump(seed, [(1, 0.9, 0.85), (0.9, 1, 0.85), (1, 0.86, 0.85)][v], (0.54, 0.46, 0.40, 0.34, 0.29, 0.25, 0.21, 0.18), nuggets=8)]


MAKE = {"shard": make_shard, "rock": make_rock, "comet": make_comet, "iron": make_iron, "cluster": make_cluster,
        "golden": make_golden}


def build(kind, v, seed):
    """The rock's objects, centred and scaled so the furthest point leaves 2 px of padding at 32 px per unit."""
    parts = MAKE[kind](v, seed)
    flat = np.concatenate([p[:, :2] for _, p in parts])
    middle = np.zeros(2) if kind == "cluster" else (flat.max(0) + flat.min(0)) / 2
    k = (1 - 2.2 / (SIZE[kind] * 32)) / np.linalg.norm(flat - middle, axis=1).max()
    for o, p in parts:
        p = (p - np.array([*middle, 0])) * k
        o.data.vertices.foreach_set("co", p.ravel())
        o.data.update()
        o.data.materials.append(stone(kind))
    return [o for o, _ in parts]


# ------------------------------------------------------------------ materials
def nodes(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n = m.node_tree.nodes

    def attribute(key):
        a = n.new("ShaderNodeAttribute")
        a.attribute_name = key
        return a.outputs["Fac"]
    return m, n, m.node_tree.links, attribute


def stone(kind):
    name = "kc_rock_" + kind
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m, n, l, attribute = nodes(name)
    dark, mid, pale, crater, nugget = map(lin, COLOURS[kind])
    metal, rough, nugget_metal, nugget_rough, nugget_glow = SURFACE.get(kind, (0, 0.85, 0, 0.85, 0))
    out = n["Principled BSDF"]
    ramp = n.new("ShaderNodeValToRGB")
    steps = ramp.color_ramp.elements
    steps[0].position, steps[0].color, steps[1].position, steps[1].color = 0.16, dark, 0.90, pale
    steps.new(0.50).color = mid
    l.new(attribute("ridge"), ramp.inputs[0])

    def blend(amount, under, colour):
        x = n.new("ShaderNodeMix")
        x.data_type = "RGBA"
        l.new(amount, x.inputs[0])
        l.new(under, x.inputs[6])
        x.inputs[7].default_value = colour
        return x.outputs[2]

    half = n.new("ShaderNodeMath")
    half.operation, half.inputs[1].default_value = "MULTIPLY", 0.55
    l.new(attribute("rim"), half.inputs[0])
    colour = blend(attribute("hole"), ramp.outputs[0], crater)
    colour = blend(half.outputs[0], colour, pale)
    l.new(blend(attribute("nugget"), colour, nugget), out.inputs["Base Color"])
    out.inputs["Emission Color"].default_value = nugget
    for socket, stone_value, nugget_value in (("Metallic", metal, nugget_metal), ("Roughness", rough, nugget_rough),
                                              ("Emission Strength", 0, nugget_glow)):
        x = n.new("ShaderNodeMapRange")
        x.inputs[3].default_value, x.inputs[4].default_value = stone_value, nugget_value
        l.new(attribute("nugget"), x.inputs[0])
        l.new(x.outputs[0], out.inputs[socket])
    grain, bump = n.new("ShaderNodeTexNoise"), n.new("ShaderNodeBump")
    grain.inputs["Scale"].default_value, grain.inputs["Detail"].default_value = 9, 5
    bump.inputs["Strength"].default_value, bump.inputs["Distance"].default_value = 0.2 if kind in SURFACE else 0.35, 0.05
    l.new(grain.outputs[0], bump.inputs["Height"])
    l.new(bump.outputs[0], out.inputs["Normal"])
    return m


def glow():
    """White where a primed rock lights up: the craters and the deepest cracks, but not the nuggets."""
    if "kc_rock_glow" in bpy.data.materials:
        return bpy.data.materials["kc_rock_glow"]
    m, n, l, attribute = nodes("kc_rock_glow")
    n.remove(n["Principled BSDF"])

    def maths(op, a, b):
        x = n.new("ShaderNodeMath")
        x.operation, x.use_clamp = op, True
        for socket, v in zip(x.inputs, (a, b)):
            if isinstance(v, float):
                socket.default_value = v
            else:
                l.new(v, socket)
        return x.outputs[0]

    crack = n.new("ShaderNodeMapRange")
    l.new(attribute("ridge"), crack.inputs[0])
    for i, v in enumerate((0.17, 0.05, 0.0, 0.9), 1):
        crack.inputs[i].default_value = v
    lit = maths("MAXIMUM", maths("MULTIPLY", attribute("hole"), 0.85), crack.outputs[0])
    lit = maths("MULTIPLY", lit, maths("SUBTRACT", 1.0, attribute("nugget")))
    grey, emit = n.new("ShaderNodeCombineColor"), n.new("ShaderNodeEmission")
    for i in range(3):
        l.new(lit, grey.inputs[i])
    l.new(grey.outputs[0], emit.inputs[0])
    l.new(emit.outputs[0], n["Material Output"].inputs[0])
    return m


# ------------------------------------------------------------------ scene and renders
def scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = SAMPLES, True, 4
    sc.view_settings.view_transform = "Standard"
    sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = PIXELS
    sc.render.threads_mode, sc.render.threads = "FIXED", 4
    sc.world = bpy.data.worlds.new("space")
    sc.world.use_nodes = True
    sky = sc.world.node_tree.nodes["Background"].inputs
    sky[0].default_value, sky[1].default_value = lin("#5d5a86"), 0.62
    for name, way, power, colour, blur in (("sun", LIGHT, 5.0, "#fff1dc", 0.08), ("rim", (0.8, -0.6, 0.02), 1.5, "#7d8cff", 0.2)):
        lamp = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN"))
        lamp.data.energy, lamp.data.color, lamp.data.angle = power, lin(colour)[:3], blur
        lamp.rotation_euler = Vector(way).to_track_quat("Z", "Y").to_euler()
        sc.collection.objects.link(lamp)
    cam = bpy.data.objects.new("cam_top", bpy.data.cameras.new("cam_top"))
    cam.data.type, cam.data.ortho_scale, cam.location = "ORTHO", 2, (0, 0, 10)
    sc.collection.objects.link(cam)
    sc.camera = cam
    return sc


def shot(sc, name):
    sc.render.filepath = os.path.join(TMP, name + ".png")
    bpy.ops.render.render(write_still=True)


def render(sc, kind, v, seed, key):
    for o in [o for o in bpy.data.objects if o.type == "MESH"]:
        bpy.data.meshes.remove(o.data)
    objs = build(kind, v, seed)
    shot(sc, key)
    if kind == "cluster":       # its pieces are the three boulders; export_rocks.py cuts up the other types
        for i, o in enumerate(objs):
            for other in objs:
                other.hide_render = other is not o
            shot(sc, f"{key}_piece{i + 1}")
        for o in objs:
            o.hide_render = False
    for o in objs:
        o.data.materials[0] = glow()
    sc.cycles.samples = 12
    shot(sc, key + "_prime")
    sc.cycles.samples = SAMPLES
    print("DONE", key, flush=True)


def save_blend(sc):
    """Every rock side by side, for the team to look at."""
    x = 0.0
    for kind, size in SIZE.items():
        x += size
        for v, seed in enumerate(SEEDS[kind]):
            for i, o in enumerate(build(kind, v, seed)):
                o.name = f"kc_rock_{kind}_{'abc'[v]}" + (f"_part{i + 1}" if kind == "cluster" else "")
                o.scale, o.location = (size,) * 3, (x, -v * 5.6, 0)
        x += size + 0.8
    cam = sc.camera
    cam.data.ortho_scale, cam.location = x + 1, (x / 2, -5.6, 10)
    sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
    # No path from this computer in the shared file: not the render output, and not the folder
    # that file browsers remember. Blender keeps the tail of a longer old path after a short
    # new one, so overwrite the whole field first.
    sc.render.filepath = "/" * 1000
    sc.render.filepath = "//"
    for space in (s for screen in bpy.data.screens for area in screen.areas for s in area.spaces):
        if space.type == "FILE_BROWSER" and space.params:
            space.params.directory = b"/" * 1000
            space.params.directory = b"//"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "kc_rocks.blend"), compress=True)


def main():
    global DETAIL
    if unknown := [k for k in ONLY if k not in (*SIZE, "blend")]:
        sys.exit(f"Unknown rock type: {', '.join(unknown)}. Use: {', '.join(SIZE)}, or blend")
    os.makedirs(TMP, exist_ok=True)
    sc = scene()
    if ONLY == ["blend"]:
        DETAIL = 5
        save_blend(sc)
        return
    for kind in ONLY or SIZE:
        if tries := ENV("KC_SEEDS"):
            for t in map(int, tries.split(",")):
                render(sc, kind, t % 3, SEEDS[kind][0] + t, f"{kind}_try{t}")
        else:
            for v, seed in enumerate(SEEDS[kind]):
                render(sc, kind, v, seed, f"{kind}_{'abc'[v]}")


main()
