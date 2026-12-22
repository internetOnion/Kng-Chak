"""Kng Chak planet Ember (#82), the smooth version: flowing coasts, rivers, soft drifting clouds.

    blender -b --factory-startup -P Docs/planet/prototype/build_ember_smooth.py -- [folder for test renders] [view ...]

Saves kc_ember_smooth.blend next to this file. Radius 1 = sea level. Press Space in Blender to play:
the planet turns once in 30 seconds and the clouds drift round it at a steady pace.
The buildings come from build_ember_world.py.
"""
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True
import build_ember_world as toy
from build_ember_world import lin, on_sphere

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DETAIL = int(os.environ.get("EMBER_DETAIL", 8))      # 7 = quick draft
FRAMES = 720                    # 30 seconds at 24 fps
N = noise.noise


def smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------ the shape of the land
def warp(p):
    """Bends space a little, so round continents turn into natural coastlines."""
    a, b = p * 1.9, p * 4.6
    return p + 0.20 * Vector((N(a), N(a + Vector((31, 7, 3))), N(a + Vector((5, 43, 11))))) \
             + 0.075 * Vector((N(b), N(b + Vector((13, 27, 9))), N(b + Vector((8, 3, 51)))))


def depth(p):
    """How far inside a continent, unclamped: rivers run down this."""
    q = warp(p).normalized()
    return max((r - q.angle(c)) / 0.30 for c, r in toy.CONT)


def height(p):
    """Above 0 is land, about 1 deep inland."""
    d = depth(p)
    d = d if d < 0.7 else 0.7 + 0.5 * math.tanh((d - 0.7) / 0.5)
    return d + 0.20 * N(p * 3.1 + Vector((3, 1, 7))) + 0.11 * N(p * 7 + Vector((9, 2, 4))) + 0.055 * N(p * 15) + 0.03 * N(p * 31)


def ice(p):
    north = p.angle(Vector((0, 0, 1)))
    wob = 0.10 * N(p * 3 + Vector((2, 9, 4))) + 0.05 * N(p * 8) + 0.025 * N(p * 19)
    return max(math.radians(18) - north, math.radians(22) - (math.pi - north)) + wob


def rise(p, h=None, i=None):
    """Ground level above the sea: gentle beaches, then soft rolling hills. No rocks."""
    h = height(p) if h is None else h
    i = ice(p) if i is None else i
    land = 0.010 * smooth(0, 0.16, h) + 0.026 * smooth(0.15, 1.0, h) * (0.65 + 0.6 * N(p * 4.2 + Vector((6, 6, 1))))
    return max(land, 0.0) + 0.018 * smooth(0.0, 0.07, i)


# ------------------------------------------------------------------ rivers
def trace(start, rnd):
    """Follow the land downhill to the sea, bending on the way."""
    p, path, phase = start.normalized(), [start.normalized()], rnd.uniform(0, 6)
    away = None
    for k in range(160):
        e1 = p.orthogonal().normalized()
        e2 = p.cross(e1)
        s = 0.03
        g = e1 * (depth((p + e1 * s).normalized()) - depth((p - e1 * s).normalized())) \
            + e2 * (depth((p + e2 * s).normalized()) - depth((p - e2 * s).normalized()))
        down = -g.normalized() if g.length > 1e-6 else e1
        away = down if away is None else (away * 0.6 + down * 0.4).normalized()
        turn = 0.62 * math.sin(k * 0.30 + phase) + 0.35 * N(p * 12 + Vector((phase, 0, 0)))
        step = away * math.cos(turn) + p.cross(away) * math.sin(turn)
        p = (p + step * 0.011).normalized()
        path.append(p)
        if height(p) < -0.03:
            return path
        if ice(p) > -0.02:
            return None
    return None


def rivers():
    rnd, out = random.Random(5), []
    for c, r in toy.CONT:
        if r < math.radians(13):
            continue
        for _ in range(2 if r > math.radians(18) else 1):
            for _try in range(12):
                side = c.orthogonal().normalized()
                a = rnd.uniform(0, math.tau)
                start = (c + (side * math.cos(a) + c.cross(side) * math.sin(a)) * r * rnd.uniform(0.15, 0.5)).normalized()
                if height(start) < 0.45 or any((start - q).length < 0.10 for path, _ in out for q in path):
                    continue
                path = trace(start, rnd)
                if path and len(path) > 16 and not any((p - q).length < 0.03 for p in path for o, _ in out for q in o[::3]):
                    out.append((path, 0.0125))
                    k = int(len(path) * 0.5)        # one side stream that joins half way
                    off = (path[k] - path[k - 6]).cross(path[k]).normalized() * rnd.choice((-1, 1))
                    side_path, q = [], path[k]
                    for j in range(14):
                        side_path.append(q)
                        back = (path[max(k - j, 1) - 1] - path[max(k - j, 1)]).normalized()
                        q = (q + (off * 0.8 + back * 0.6 + q.cross(off) * 0.5 * math.sin(j * 0.8)).normalized() * 0.010).normalized()
                    if all(height(q) > 0.1 for q in side_path):
                        out.append((side_path[::-1], 0.0065))
                    break
    return out


def spline(path, n=4):
    out = []
    for i in range(len(path) - 1):
        a, b, c, d = path[max(i - 1, 0)], path[i], path[i + 1], path[min(i + 2, len(path) - 1)]
        for k in range(n):
            t = k / n
            out.append((0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)).normalized())
    return out + [path[-1]]


# ------------------------------------------------------------------ materials
class Nodes:
    def __init__(self, name, clear=True):
        self.m = bpy.data.materials.new(name)
        self.m.use_nodes = True
        self.t = self.m.node_tree
        self.t.nodes.clear()

    def new(self, kind, **kw):
        n = self.t.nodes.new(kind)
        for k, v in kw.items():
            setattr(n, k, v)
        return n

    def link(self, a, b):
        self.t.links.new(a, b)

    def attr(self, name):
        return self.new("ShaderNodeAttribute", attribute_name=name).outputs["Fac"]

    def math(self, op, a, b=0.0, c=None, clamp=False):
        n = self.new("ShaderNodeMath", operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b, c)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                n.inputs[i].default_value = v
            else:
                self.link(v, n.inputs[i])
        return n.outputs[0]

    def step(self, x, a, b):
        n = self.new("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
        self.link(x, n.inputs["Value"])
        n.inputs["From Min"].default_value, n.inputs["From Max"].default_value = a, b
        return n.outputs["Result"]

    def noise(self, vec, scale, detail=6, rough=0.55, out="Fac"):
        n = self.new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value, n.inputs["Detail"].default_value, n.inputs["Roughness"].default_value = scale, detail, rough
        self.link(vec, n.inputs["Vector"])
        return n.outputs[out]

    def mix(self, f, a, b):
        n = self.new("ShaderNodeMix", data_type="RGBA")
        for s, v in ((n.inputs[0], f), (n.inputs[6], a), (n.inputs[7], b)):
            if isinstance(v, str):
                s.default_value = lin(v)
            elif isinstance(v, (int, float)):
                s.default_value = v
            else:
                self.link(v, s)
        return n.outputs[2]


def planet_material():
    n = Nodes("ember_planet")
    pos = n.new("ShaderNodeTexCoord").outputs["Object"]
    fine = n.math("MULTIPLY", n.math("SUBTRACT", n.noise(pos, 22, 5), 0.5), 0.13)
    h = n.math("ADD", n.attr("h"), fine)                    # fine detail along the coast
    frost = n.math("ADD", n.attr("ice"), n.math("MULTIPLY", fine, 0.35))
    # water: bright over the shelf, deep blue far out
    water = n.mix(n.step(h, -0.95, -0.25), "#123f78", "#1f78ad")
    water = n.mix(n.step(h, -0.36, -0.06), water, "#3fb4cc")
    water = n.mix(n.step(h, -0.07, 0.0), water, "#8fdcd9")
    # land: greens that follow the rain, dry plains inland, pale beaches
    rain = n.math("ADD", n.noise(pos, 2.6, 5), n.math("MULTIPLY", n.attr("wet"), 0.34))
    ground = n.mix(n.step(rain, 0.40, 0.56), "#c2b06a", "#6da653")
    ground = n.mix(n.step(rain, 0.52, 0.72), ground, "#3a7f49")
    ground = n.mix(n.math("MULTIPLY", n.step(n.noise(pos, 13, 6), 0.42, 0.66), 0.30), ground, "#2c6a40")
    ground = n.mix(n.step(h, 0.075, 0.012), ground, "#ecd9a6")
    cold = n.step(frost, -0.26, -0.04)
    ground = n.mix(n.math("MULTIPLY", cold, 0.75), ground, "#b9c9b4")
    land = n.step(h, 0.0, 0.010)
    colour = n.mix(land, water, ground)
    snow = n.step(frost, 0.0, 0.012)
    colour = n.mix(snow, colour, "#f3f9fc")
    solid = n.math("MAXIMUM", land, snow)
    b = n.new("ShaderNodeBsdfPrincipled")
    n.link(colour, b.inputs["Base Color"])
    n.link(n.math("ADD", n.math("MULTIPLY", solid, 0.45), 0.45), b.inputs["Roughness"])
    b.inputs["Specular IOR Level"].default_value = 0.35
    bump = n.new("ShaderNodeBump")
    bump.inputs["Distance"].default_value = 0.012
    bump.inputs["Strength"].default_value = 0.35
    waves = n.math("MULTIPLY", n.noise(pos, 38, 3), 0.22)
    n.link(n.math("ADD", n.math("MULTIPLY", solid, n.noise(pos, 17, 7)), waves), bump.inputs["Height"])
    n.link(bump.outputs[0], b.inputs["Normal"])
    n.link(b.outputs[0], n.new("ShaderNodeOutputMaterial").inputs[0])
    n.m.diffuse_color = lin("#2f8fa8")
    return n.m


def river_material():
    n = Nodes("ember_river")
    b = n.new("ShaderNodeBsdfPrincipled")
    b.inputs["Base Color"].default_value = lin("#3a9cc4")
    b.inputs["Roughness"].default_value = 0.3
    n.link(b.outputs[0], n.new("ShaderNodeOutputMaterial").inputs[0])
    n.m.diffuse_color = lin("#3a9cc4")
    return n.m


def cloud_material(shadow=False):
    """A few soft cloud systems. The shadow version is never seen: it only darkens the ground below."""
    n = Nodes("ember_cloud_shadow" if shadow else "ember_cloud")
    n.m.surface_render_method = "DITHERED" if shadow else "BLENDED"
    n.m.use_backface_culling = not shadow
    pos = n.new("ShaderNodeTexCoord").outputs["Object"]
    sq = n.new("ShaderNodeMapping")
    sq.inputs["Scale"].default_value = (1, 1, 1.7)          # drawn out along the wind
    n.link(pos, sq.inputs["Vector"])
    bend = n.new("ShaderNodeVectorMath", operation="MULTIPLY_ADD")
    n.link(n.noise(sq.outputs[0], 1.6, 4, out="Color"), bend.inputs[0])
    bend.inputs[1].default_value = (0.9, 0.9, 0.9)
    n.link(sq.outputs[0], bend.inputs[2])
    body = n.noise(bend.outputs[0], 2.3, 10, 0.58)
    where = n.noise(pos, 1.55, 1)                           # only a few places have clouds at all
    d = n.math("ADD", body, n.math("MULTIPLY", n.math("SUBTRACT", where, 0.5), 1.15))
    veil = n.math("MULTIPLY", n.step(d, 0.665, 0.785), 0.55)        # thin edges
    core = n.math("MULTIPLY", n.step(d, 0.725, 0.880), 0.42)        # solid middle
    alpha = n.math("ADD", veil, core)
    b = n.new("ShaderNodeBsdfPrincipled")
    b.inputs["Base Color"].default_value = lin("#ffffff")
    b.inputs["Roughness"].default_value = 1.0
    b.inputs["Specular IOR Level"].default_value = 0.0
    b.inputs["Emission Color"].default_value = lin("#d5e4f7")
    b.inputs["Emission Strength"].default_value = 0.22
    if not shadow:                                          # billows, so the light catches them
        bump = n.new("ShaderNodeBump")
        bump.inputs["Distance"].default_value, bump.inputs["Strength"].default_value = 0.10, 0.45
        n.link(d, bump.inputs["Height"])
        n.link(bump.outputs[0], b.inputs["Normal"])
    n.link(n.math("MULTIPLY", alpha, 0.75) if shadow else alpha, b.inputs["Alpha"])
    n.link(b.outputs[0], n.new("ShaderNodeOutputMaterial").inputs[0])
    n.m.diffuse_color = (1, 1, 1, 0.15)
    return n.m


def air_material():
    """A thin blue haze that is strongest at the edge of the planet."""
    n = Nodes("ember_air")
    n.m.surface_render_method = "BLENDED"
    n.m.use_backface_culling = True
    lw = n.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.5
    f = lw.outputs["Facing"]
    rim = n.math("MULTIPLY", n.step(f, 0.36, 0.66), n.math("SUBTRACT", 1.0, n.step(f, 0.60, 0.90)))
    em, tr, mix = n.new("ShaderNodeEmission"), n.new("ShaderNodeBsdfTransparent"), n.new("ShaderNodeMixShader")
    em.inputs["Color"].default_value = lin("#7fd4f5")
    n.link(n.math("MULTIPLY", rim, 0.42), mix.inputs[0])
    n.link(tr.outputs[0], mix.inputs[1])
    n.link(em.outputs[0], mix.inputs[2])
    n.link(mix.outputs[0], n.new("ShaderNodeOutputMaterial").inputs[0])
    n.m.diffuse_color = (0.3, 0.7, 1, 0.05)
    return n.m


# ------------------------------------------------------------------ meshes
def globe(name, level, coll, parent, mat, radius=1.0, edit=None):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=level, radius=radius)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    if edit:
        edit(me)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    coll.objects.link(o)
    o.parent = parent
    return o


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    toy.MATS.clear()
    try:
        sc.render.engine = "BLENDER_EEVEE"
    except TypeError:
        sc.render.engine = "BLENDER_EEVEE_NEXT"
    sc.eevee.taa_render_samples = 32
    sc.view_settings.view_transform = "Standard"
    colls = {}
    for n in ("planet", "buildings", "clouds", "camera and light"):
        colls[n] = bpy.data.collections.new("Ember " + n)
        sc.collection.children.link(colls[n])
    root, sky = bpy.data.objects.new("ember", None), bpy.data.objects.new("ember_clouds_turn", None)
    for e in (root, sky):
        e.empty_display_size = 0.01
        colls["planet"].objects.link(e)

    streams = [(spline(p), w) for p, w in rivers()]
    near = [(q, w) for p, w in streams for q in p[::3]]
    from mathutils.kdtree import KDTree
    tree = KDTree(len(near))
    for i, (q, _) in enumerate(near):
        tree.insert(q, i)
    tree.balance()

    def shape(me):
        cols = {"h": [], "ice": [], "wet": []}
        for v in me.vertices:
            p = v.co.normalized()
            h, i, d = height(p), ice(p), tree.find(p)[2]
            wet = 1 - smooth(0.0, 0.15, d)
            bed = 1 - smooth(0.004, 0.03, d)
            v.co = p * (1 + rise(p, h, i) * (1 - 0.35 * bed))      # rivers lie in shallow valleys
            for k, x in (("h", h), ("ice", i), ("wet", wet)):
                cols[k].append(x)
        for k, x in cols.items():
            me.attributes.new(k, "FLOAT", "POINT").data.foreach_set("value", x)

    globe("ember_planet", DETAIL, colls["planet"], root, planet_material(), edit=shape)

    verts, faces = [], []
    for path, w in streams:
        base, n = len(verts), len(path)
        for i, p in enumerate(path):
            t = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized()
            side = p.cross(t).normalized()
            k = w * (0.16 + 0.84 * (i / (n - 1)) ** 0.8) * (1 + 0.6 * smooth(0.05, -0.02, height(p)) if w > 0.01 else 1)
            for s in (-1, 1):
                q = (p + side * k * s * 0.5).normalized()
                verts.append(q * (1 + rise(q) * 0.65 + 0.0016))
        faces += [(base + 2 * i, base + 2 * i + 1, base + 2 * i + 3, base + 2 * i + 2) for i in range(n - 1)]
    me = bpy.data.meshes.new("ember_rivers")
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.polygons.foreach_set("use_smooth", [True] * len(faces))
    me.materials.append(river_material())
    o = bpy.data.objects.new("ember_rivers", me)
    colls["planet"].objects.link(o)
    o.parent = root

    # buildings, each moved to the nearest good dry ground
    rnd, taken = random.Random(8), []

    def put(kind, c, l, gap, turn=0.0, sea=False, **kw):
        want = on_sphere(c, l)
        for k in range(900):
            a, r = k * 2.39996, 0.012 * math.sqrt(k)
            e1 = want.orthogonal().normalized()
            p = (want + (e1 * math.cos(a) + want.cross(e1) * math.sin(a)) * r).normalized()
            ground = ice(p) > 0.08 if kind == "igloo" else (height(p) < -0.12 and ice(p) < -0.06) if sea else height(p) > (0.10 if kind == "lighthouse" else 0.16)
            if ground and (sea or tree.find(p)[2] > gap * 0.55 + 0.012) and all((p - q).length > gap + g for q, g in taken):
                break
        else:
            print("CHECK no room for", kind, c, l)
            return
        taken.append((p, gap))
        s = toy.Spot("ember_" + kind, colls["buildings"], math.degrees(p.angle(Vector((0, 0, 1)))), math.degrees(math.atan2(p.y, p.x)),
                     base=1 + (0 if sea else rise(p)), turn=turn)
        getattr(s, kind)(**kw)
        s.done(root)

    put("station", 77, 153, 0.12)
    put("observatory", 70, 270, 0.07)
    put("lighthouse", 83, 90, 0.04)
    put("lighthouse", 142, 127, 0.04)
    put("windmill", 111, 58, 0.06)
    put("windmill", 116, 68, 0.06)
    put("igloo", 164, 40, 0.06)
    put("igloo", 168, 100, 0.06)
    for i, (c, l) in enumerate([(64, 12), (70, 22), (76, 12), (80, 27), (59, 22), (63, 170), (56, 176), (80, 322), (105, 62), (118, 56),
                                (112, 196), (117, 190), (120, 201), (111, 205), (114, 214)]):
        put("house", c, l, 0.036, rnd.uniform(-0.5, 0.5), s=rnd.uniform(0.85, 1.0), roof=(toy.NAVY, toy.RED, toy.GOLD)[i % 3])
    for c, l in ((88, 55), (96, 180), (92, 295), (118, 262), (130, 20)):
        put("boat", c, l, 0.05, rnd.uniform(0, 6), sea=True)

    globe("ember_clouds", 7, colls["clouds"], sky, cloud_material(), 1.048).visible_shadow = False
    globe("ember_cloud_shadows", 6, colls["clouds"], sky, cloud_material(shadow=True), 1.042).visible_camera = False
    air = globe("ember_air", 6, colls["planet"], None, air_material(), 1.075)
    air.visible_shadow = False
    air.hide_select = True

    # steady turning: straight lines from the first frame to the last, and the loop has no jump
    sc.render.fps, sc.frame_start, sc.frame_end = 24, 1, FRAMES
    for e, turns in ((root, 1), (sky, 2)):
        for f, a in ((1, 0), (FRAMES + 1, math.tau * turns)):
            e.rotation_euler.z = a
            e.keyframe_insert("rotation_euler", index=2, frame=f)
        act = e.animation_data.action
        curves = list(act.fcurves) if hasattr(act, "fcurves") else \
            [fc for la in act.layers for st in la.strips for b in st.channelbags for fc in b.fcurves]
        assert curves, "no animation curves"
        for fc in curves:
            fc.extrapolation = "LINEAR"
            for k in fc.keyframe_points:
                k.interpolation = "LINEAR"
        a = [fc.evaluate(f) for fc in curves[:1] for f in (1, 100, 199, 298, 721)]
        print("CHECK speed", e.name, [round(math.degrees(y - x), 3) for x, y in zip(a, a[1:4])], "full", round(math.degrees(a[4]), 1))
    sc.frame_set(1)

    toy_scene(sc, colls["camera and light"])
    bpy.context.preferences.filepaths.save_version = 0
    toy.forget_paths()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE if DETAIL == 8 else ARGS.pop(0), "kc_ember_smooth.blend"), compress=True)
    print("CHECK rivers", len(streams), "objects", len(bpy.data.objects), "faces", sum(len(m.polygons) for m in bpy.data.meshes))
    if ARGS:
        arm = bpy.data.objects["camera_arm"]
        sc.render.resolution_x = sc.render.resolution_y = 620
        views = {"front": (-24, 0), "east": (-24, 90), "back": (-24, 180), "west": (-24, 270), "top": (-89.9, 0), "bottom": (60, 0)}
        for name in ARGS[1:] or views:
            arm.rotation_euler = (math.radians(views[name][0]), 0, math.radians(views[name][1]))
            sc.render.filepath = os.path.join(ARGS[0], name + ".png")
            bpy.ops.render.render(write_still=True)


def toy_scene(sc, coll):
    """Space, camera, sun, and a 3D view that opens on the planet."""
    world = bpy.data.worlds.new("space")
    sc.world = world
    world.use_nodes = True
    t = world.node_tree
    bg = next(n for n in t.nodes if n.type == "BACKGROUND")
    path, mix = t.nodes.new("ShaderNodeLightPath"), t.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs[6].default_value, mix.inputs[7].default_value = lin("#7d93c4"), lin("#141a33")
    t.links.new(path.outputs["Is Camera Ray"], mix.inputs[0])
    t.links.new(mix.outputs[2], bg.inputs["Color"])
    cam = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    arm = bpy.data.objects.new("camera_arm", None)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    cam.data.lens, arm.empty_display_size = 60, 0.01
    sun.data.energy, sun.data.angle, sun.data.color = 3.0, 0.09, (1.0, 0.96, 0.88)
    for o in (cam, arm, sun):
        coll.objects.link(o)
    cam.parent = sun.parent = arm
    cam.location, cam.rotation_euler = (0, -5.4, 0), (math.pi / 2, 0, 0)
    sun.rotation_euler = Vector((0.55, 0.62, -0.62)).to_track_quat("-Z", "Y").to_euler()
    arm.rotation_euler = (math.radians(-24), 0, 0)
    sc.camera = cam
    sc.render.resolution_x = sc.render.resolution_y = 1000
    sc.render.filepath = "//"
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                sp = area.spaces.active
                sp.shading.type = "MATERIAL"    # Blender reopens a RENDERED view as grey SOLID
                sp.shading.use_scene_lights = sp.shading.use_scene_world = True
                sp.overlay.show_overlays = False
                sp.region_3d.view_distance = 4.2
                sp.region_3d.view_location = (0, 0, 0)
                sp.region_3d.view_perspective = "PERSP"


if __name__ == "__main__":
    main()
