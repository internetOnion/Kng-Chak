"""Kng Chak boss, the Inferno (#84): prototype of its three phases, seen from above like the game.

    blender -b --factory-startup -P Docs/inferno/prototype/build_inferno.py -- [folder for test renders]

Saves kc_inferno.blend next to this file, with the phases side by side. Radius 1 = the body;
in the game that would be about 8 units (the planet is 10).
"""
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DETAIL = 7
FIRE = ("#c0260f", "#ff5a1f", "#ffb347")        # the flame colours from the art guide
RNG = np.random.default_rng(7)


def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c] + [1.0]


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def fbm(p, scale, octaves=4, seed=0.0):
    """Layered noise for an array of points, about -1 to 1."""
    out, amp, tot = np.zeros(len(p)), 1.0, 0.0
    for o in range(octaves):
        q = p * scale * 2 ** o + seed + o * 7.3
        out += amp * np.fromiter((noise.noise(v) for v in q), float, len(p))
        tot += amp
        amp *= 0.5
    return out / tot * 1.6


def cells(p, seeds, bend=0.10, seed=0.0):
    """Distance to the border between broken pieces of crust: 0 on a crack."""
    q = p + bend * np.stack([fbm(p, 2.6, 3, seed + k * 19) for k in range(3)], 1) if bend else p
    d = np.sort(np.linalg.norm(q[:, None, :] - seeds[None], axis=2), axis=1) if len(p) < 20000 else \
        np.concatenate([np.sort(np.linalg.norm(c[:, None, :] - seeds[None], axis=2), axis=1)[:, :2] for c in np.array_split(q, 40)])
    return d[:, 1] - d[:, 0]


def sphere_seeds(n, jitter=0.35):
    i = np.arange(n) + 0.5
    z, a = 1 - 2 * i / n, i * math.pi * (1 + 5 ** 0.5)
    r = np.sqrt(1 - z * z)
    s = np.stack([r * np.cos(a), r * np.sin(a), z], 1) + RNG.normal(0, jitter / math.sqrt(n) * 1.6, (n, 3))
    return s / np.linalg.norm(s, axis=1, keepdims=True)


# ------------------------------------------------------------------ materials
def material(name, build):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    build(t, lambda kind, **kw: node(t, kind, **kw))
    return m


def node(t, kind, **kw):
    n = t.nodes.new(kind)
    for k, v in kw.items():
        setattr(n, k, v)
    return n


def ramp(t, socket, stops):
    r = t.nodes.new("ShaderNodeValToRGB")
    while len(r.color_ramp.elements) < len(stops):
        r.color_ramp.elements.new(0.5)
    for e, (pos, col) in zip(r.color_ramp.elements, stops):
        e.position, e.color = pos, lin(col)
    t.links.new(socket, r.inputs[0])
    return r.outputs[0]


def rock_material(name, dark, mid, light, metal=0.0, rough=0.75, grain=9.0, glow=True, glow_strength=1.0, prime=False):
    """Stone or iron that glows where its 'heat' value is high."""
    def build(t, new):
        b = new("ShaderNodeBsdfPrincipled")
        pos = new("ShaderNodeTexCoord").outputs["Object"]
        n = new("ShaderNodeTexNoise")
        n.inputs["Scale"].default_value, n.inputs["Detail"].default_value, n.inputs["Roughness"].default_value = grain, 8, 0.62
        t.links.new(pos, n.inputs["Vector"])
        t.links.new(ramp(t, n.outputs[0], [(0.34, dark), (0.52, mid), (0.72, light)]), b.inputs["Base Color"])
        b.inputs["Metallic"].default_value, b.inputs["Roughness"].default_value = metal, rough
        bump = new("ShaderNodeBump")
        bump.inputs["Strength"].default_value, bump.inputs["Distance"].default_value = 0.55, 0.02
        t.links.new(n.outputs[0], bump.inputs["Height"])
        t.links.new(bump.outputs[0], b.inputs["Normal"])
        if glow:
            h = new("ShaderNodeAttribute", attribute_name="heat").outputs["Fac"]
            var = new("ShaderNodeMath", operation="MULTIPLY_ADD")       # lava is hotter in some places
            n2 = new("ShaderNodeTexNoise")
            n2.inputs["Scale"].default_value, n2.inputs["Detail"].default_value = 3.2, 4
            t.links.new(pos, n2.inputs["Vector"])
            sc = new("ShaderNodeMath", operation="MULTIPLY_ADD")
            t.links.new(n2.outputs[0], sc.inputs[0])
            sc.inputs[1].default_value, sc.inputs[2].default_value = 0.9, 0.52
            t.links.new(h, var.inputs[0])
            t.links.new(sc.outputs[0], var.inputs[1])
            var.inputs[2].default_value = 0.0
            stops = [(0.0, "#000000"), (0.30, "#5a0d0a"), (0.55, "#ff3fc4"), (0.95, "#ffc4f0")] if prime else \
                    [(0.0, "#000000"), (0.22, "#4a0c08"), (0.48, "#d8330f"), (0.72, "#ff7a22"), (0.98, "#ffd98a")]
            t.links.new(ramp(t, var.outputs[0], stops), b.inputs["Emission Color"])
            b.inputs["Emission Strength"].default_value = glow_strength
        t.links.new(b.outputs[0], new("ShaderNodeOutputMaterial").inputs[0])
    return material(name, build)


def flat_material(name, colour):
    def build(t, new):
        e = new("ShaderNodeEmission")
        e.inputs[0].default_value = lin(colour)
        t.links.new(e.outputs[0], new("ShaderNodeOutputMaterial").inputs[0])
    m = material(name, build)
    m.diffuse_color = lin(colour)
    return m


# ------------------------------------------------------------------ meshes
def mesh(name, verts, faces, mat, coll, heat=None, soft=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    if heat is not None:
        me.attributes.new("heat", "FLOAT", "POINT").data.foreach_set("value", np.asarray(heat, np.float32))
    me.polygons.foreach_set("use_smooth", [soft] * len(me.polygons))
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    coll.objects.link(o)
    return o


def ball(level):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=level, radius=1)
    v = np.array([p.co for p in bm.verts])
    f = [[x.index for x in p.verts] for p in bm.faces]
    bm.free()
    return v / np.linalg.norm(v, axis=1, keepdims=True), f


SPHERE = ball(DETAIL)
CRUST = sphere_seeds(58)


def body(name, stage, mat, coll):
    """The meteor: black crust with lava between the pieces. Stage 0 barely cracked, 1 split open, 2 hollow."""
    p, f = SPHERE
    if "edge" not in CACHE:
        CACHE["edge"], CACHE["lump"], CACHE["fine"] = cells(p, CRUST, 0.11), fbm(p, 2.0, 3, 4), fbm(p, 9, 4, 11)
        CACHE["hair"] = cells(p, sphere_seeds(300, 0.6), 0)
    edge, lump, fine, hair = CACHE["edge"], CACHE["lump"], CACHE["fine"], CACHE["hair"]
    width = (0.022, 0.060, 0.050)[stage] * (1 + 0.75 * lump)
    crust = smooth(width * 0.45, width * 1.5 + 0.035, edge)
    r = 0.93 + 0.085 * crust + 0.035 * lump + 0.022 * fine * crust
    heat = (1 - smooth(width * 0.3, width * 1.25 + 0.012, edge)) * 1.0
    heat = np.maximum(heat, (1 - smooth(0.0, 0.014, hair)) * (0.42, 0.62, 0.55)[stage] * smooth(-0.3, 0.5, lump))
    if stage == 2:                                          # the top has burst: a glowing bowl with the core in it
        polar = np.arccos(np.clip(p[:, 2], -1, 1)) + 0.16 * lump + 0.10 * fine
        bowl = 1 - smooth(0.93, 0.965, polar)
        flake = smooth(0.012, 0.05, hair)                   # half-cooled skin floating on the lava
        r = r * (1 - bowl) + (0.80 + 0.012 * flake + 0.015 * fine) * bowl
        rim = np.exp(-((polar - 1.02) / 0.06) ** 2)
        r += 0.055 * rim * crust
        heat = np.maximum(heat, bowl * np.clip(0.98 - 0.50 * flake * smooth(0.62, 0.95, polar + 0.3 * fine) + 0.25 * fine, 0, 1))
        heat = np.maximum(heat, 0.5 * np.exp(-((polar - 0.95) / 0.03) ** 2))
    return mesh(name, p * r[:, None], f, mat, coll, heat)


def plate(name, i, mat, coll, seed=0, spread=0.0, prime=False):
    """One of six spiked armour plates round the rim. 'heat' glows along its broken edges and cracks."""
    nu, nv = 150, 110
    a0 = math.radians(60 * i + 90)
    u, v = np.meshgrid(np.linspace(-1, 1, nu), np.linspace(0, 1, nv), indexing="ij")
    uu, vv = u.ravel(), v.ravel()
    rough = lambda x, k: np.array([noise.noise(Vector((q * 3.1 + k * 5.7 + seed, i * 3.3, 0.5))) + 0.12 * noise.noise(Vector((q * 6 + k, i * 2.1, 3.5))) for q in x])
    half = math.radians(27.2) * (1 - 0.10 * (1 - vv)) + 0.026 * rough(vv * 2, 1) * uu
    top = 0.66 + 0.05 * rough(uu, 2) + 0.10 * np.abs(uu) ** 1.5           # polar angle of the inner edge
    low = 1.72 + 0.05 * rough(uu, 3)
    az, pol = a0 + uu * half, top + (low - top) * vv
    d = np.stack([np.sin(pol) * np.cos(az), np.sin(pol) * np.sin(az), np.cos(pol)], 1)
    side = np.minimum((1 - np.abs(uu)) * half, np.minimum(vv, 1 - vv) * (low - top))      # distance to the plate's edge
    bevel = smooth(0.0, 0.055, side)
    ridge = np.exp(-(uu / 0.10) ** 2) * smooth(0.10, 0.45, vv)
    step = smooth(0.33, 0.36, vv + 0.10 * np.abs(uu))                      # two layers of armour
    spike = (1 - np.abs(uu)) ** 1.9 * smooth(0.42, 0.80, vv) * (1 - 0.75 * smooth(0.86, 1.0, vv))
    cr = cells(d, plate_seeds(i), 0.09, i * 3.0)
    crack = 1 - smooth(0.004, 0.022, cr)
    fine = fbm(d, 10, 3, i)
    r = 1.055 + 0.075 * bevel + 0.028 * step * bevel + 0.030 * ridge * bevel + 0.25 * spike + 0.010 * fine * bevel - 0.030 * crack * bevel
    out = d * r[:, None]
    inner = d * 1.0
    heat = np.maximum((1 - smooth(0.0, 0.030, side)) * 0.62, crack * (1.0 if prime else 0.36))
    n = nu * nv
    idx = np.arange(n).reshape(nu, nv)
    q = lambda g, flip: [[int(g[a, b]), int(g[a + 1, b]), int(g[a + 1, b + 1]), int(g[a, b + 1])][::-1 if flip else 1] for a in range(nu - 1) for b in range(nv - 1)]
    faces = q(idx, True) + q(idx + n, False)
    ring = [*idx[:, 0], *idx[-1, 1:], *idx[::-1, -1][1:], *idx[0, ::-1][1:-1]]
    faces += [[int(ring[k]), int(ring[(k + 1) % len(ring)]), int(ring[(k + 1) % len(ring)] + n), int(ring[k] + n)] for k in range(len(ring))]
    push = np.array([math.cos(a0), math.sin(a0), 0]) * spread
    o = mesh(name, np.concatenate([out, inner]) + push, faces, mat, coll, np.concatenate([heat, np.full(n, 0.55)]))
    bolts(name + "_bolts", a0, top.mean(), push, coll)
    return o


def plate_seeds(i):
    rng = np.random.default_rng(40 + i)
    a = np.radians(60 * i + 90 + rng.uniform(-30, 30, 9))
    p = rng.uniform(0.6, 1.75, 9)
    return np.stack([np.sin(p) * np.cos(a), np.sin(p) * np.sin(a), np.cos(p)], 1)


def bolts(name, a0, top, push, coll):
    """Four rivets, like the ones on the iron rock."""
    bm = bmesh.new()
    for da, pol, rad in ((-0.33, 0.93, 1.135), (0.33, 0.93, 1.135), (-0.35, 1.36, 1.165), (0.35, 1.36, 1.165)):
        d = Vector((math.sin(pol) * math.cos(a0 + da), math.sin(pol) * math.sin(a0 + da), math.cos(pol)))
        res = bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=0.034)
        for v in res["verts"]:
            v.co = v.co + d * rad + Vector(push)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.materials.append(MAT["bolt"])
    o = bpy.data.objects.new(name, me)
    coll.objects.link(o)


def core(name, hits, mat, coll, radius=0.47, z=0.60):
    """The iron core. Every PERFECT opens its cracks further."""
    p, f = SPHERE
    if "core" not in CACHE:
        CACHE["core"], CACHE["cfine"] = cells(p, sphere_seeds(17, 0.6), 0.16, 9.0), fbm(p, 5, 3, 30)
    e, fine = CACHE["core"], CACHE["cfine"]
    w = (0.016, 0.050, 0.105)[hits] * (1 + 0.5 * fine)
    solid = smooth(w * 0.4, w + 0.05, e)
    r = 0.95 + 0.055 * solid + 0.012 * fine
    heat = 1 - smooth(w * 0.35, w * 1.15 + 0.01, e)
    return mesh(name, p * r[:, None] * radius + np.array([0, 0, z]), f, mat, coll, heat)


def flames(name, coll, size=1.0, seed=1, t=None):
    """The fire for the game sprites: flat and three-tone, like the dragon's. It burns all the way round, past the plates, and trails away behind (up).
    t (0 to 1) is the moment in a loop; without it the fire stands still."""
    for layer, (col, reach, fat, base) in enumerate(((FIRE[0], 1.0, 1.0, 1.21), (FIRE[1], 0.74, 0.80, 1.15), (FIRE[2], 0.46, 0.62, 1.09))):
        verts, faces = [], []
        z = -0.55 + 0.05 * layer
        rnd, own = random.Random(seed), random.Random(seed + 50)

        def fan(points):
            k = len(verts)
            verts.extend([(x, y, z) for x, y in points])
            faces.extend([[k + a, k + a + 1, k + len(points) - a - 2, k + len(points) - a - 1] for a in range(len(points) // 2 - 1)])
        n = 128
        k = len(verts)
        verts.extend([(base * size * math.cos(a), base * size * math.sin(a), z) for a in (math.tau * i / n for i in range(n))])
        faces.append(list(range(k, k + n)))
        for i in range(44):
            a = math.tau * (i + rnd.uniform(-0.3, 0.3)) / 44
            behind = 0.5 + 0.5 * math.sin(a)                    # 1 at the back, 0 at the front
            long = (0.56 + 0.72 * behind ** 1.8) * rnd.uniform(0.65, 1.25) * reach * size
            wide = (0.135 + 0.095 * behind) * rnd.uniform(0.85, 1.15) * fat * size
            x, y = 0.98 * size * math.cos(a), 0.98 * size * math.sin(a)
            ang, sway = a, rnd.uniform(-0.5, 0.5)
            beat = own.random()
            if t is not None:
                long *= 1 + 0.24 * math.sin(math.tau * (t + beat))
                sway += 0.55 * math.sin(math.tau * (t + beat + 0.3))
            left, right, steps = [], [], 22
            for s in range(steps + 1):
                k = s / steps
                w = wide * (1 - k) ** 0.85 * (1 + 0.35 * math.sin(k * math.pi)) + 0.001
                left.append((x - math.sin(ang) * w, y + math.cos(ang) * w))
                right.append((x + math.sin(ang) * w, y - math.cos(ang) * w))
                turn = (math.pi / 2 - ang + math.pi) % math.tau - math.pi
                ang += turn * (0.005 + 0.140 * behind ** 1.6) + 0.16 * sway * math.sin(k * 7 + i)
                x += math.cos(ang) * (long + 0.15 * size) / steps
                y += math.sin(ang) * (long + 0.15 * size) / steps
            fan(left + right[::-1])
        mesh(f"{name}_{layer}", verts, faces, MAT[col], coll, soft=False)
    # sparks torn off the tail
    rnd, verts, faces = random.Random(seed + 5), [], []
    for _ in range(16):
        x, y, s = rnd.uniform(-0.85, 0.85) * size, rnd.uniform(1.5, 2.45) * size, rnd.uniform(0.015, 0.045) * size
        if t is not None:                   # rise, then start again at the bottom
            go = ((y / size - 1.5) / 0.95 + t) % 1
            y, s = (1.5 + 0.95 * go) * size, s * math.sin(math.pi * min(go * 1.1 + 0.05, 1)) + 1e-4
        k = len(verts)
        verts += [(x - s * 0.55, y, -0.5), (x, y - s, -0.5), (x + s * 0.55, y, -0.5), (x + s * 0.15, y + s * 2.2, -0.5)]
        faces.append([k, k + 1, k + 2, k + 3])
    mesh(name + "_sparks", verts, faces, MAT[FIRE[1]], coll, soft=False)


def fire_material(name):
    """Three flat bands, yellow inside orange inside red, from wherever you look. Only the half behind
    the boss is drawn, so the fire always frames the body and never covers it."""
    def build(t, new):
        def vec(op, a, b=None):
            n = new("ShaderNodeVectorMath", operation=op)
            for i, v in enumerate((a, b)):
                if isinstance(v, tuple):
                    n.inputs[i].default_value = v
                elif v is not None:
                    t.links.new(v, n.inputs["Scale"] if op == "SCALE" and i else n.inputs[i])
            return n.outputs["Value"] if op in ("DOT_PRODUCT", "LENGTH") else n.outputs[0]

        def num(op, *args):
            n = new("ShaderNodeMath", operation=op)
            for i, v in enumerate(args):
                if isinstance(v, (int, float)):
                    n.inputs[i].default_value = v
                else:
                    t.links.new(v, n.inputs[i])
            return n.outputs[0]
        look = new("ShaderNodeNewGeometry")
        p = vec("SUBTRACT", look.outputs["Position"], new("ShaderNodeObjectInfo").outputs["Location"])
        near = vec("DOT_PRODUCT", p, look.outputs["Incoming"])
        flat = vec("SUBTRACT", p, vec("SCALE", look.outputs["Incoming"], near))     # as seen on the screen
        out, way = vec("LENGTH", flat), vec("NORMALIZE", flat)
        behind = num("POWER", num("MULTIPLY_ADD", vec("DOT_PRODUCT", way, (0, 1, 0)), 0.5, 0.5), 1.8)
        turn = new("ShaderNodeValue", name="burn", label="burn")                    # 0 to 1 is one loop
        angle = num("MULTIPLY", turn.outputs[0], math.tau)
        drift = new("ShaderNodeCombineXYZ")
        t.links.new(num("MULTIPLY", num("COSINE", angle), 0.55), drift.inputs[0])
        t.links.new(num("MULTIPLY", num("SINE", angle), 0.55), drift.inputs[2])
        cell = new("ShaderNodeTexVoronoi")
        cell.inputs["Scale"].default_value = 1.0
        stretched = vec("MULTIPLY", way, (4.6, 4.6, 4.6))
        t.links.new(vec("ADD", stretched, drift.outputs[0]), cell.inputs["Vector"])
        peak = num("POWER", num("MAXIMUM", num("SUBTRACT", 1.0, num("DIVIDE", cell.outputs["Distance"], 0.95)), 0.0), 1.9)
        long = num("MULTIPLY_ADD", behind, 0.42, 1.0)
        yellow = num("MULTIPLY", num("MULTIPLY_ADD", peak, 0.72, 1.00), long)
        orange = num("MULTIPLY", num("MULTIPLY_ADD", peak, 1.05, 1.12), long)
        c = [None, None]
        for i, edge in enumerate((orange, yellow)):
            m = new("ShaderNodeMix", data_type="RGBA")
            t.links.new(num("LESS_THAN", out, edge), m.inputs[0])
            m.inputs[7].default_value = lin(FIRE[i + 1])
            if i:
                t.links.new(c[0], m.inputs[6])
            else:
                m.inputs[6].default_value = lin(FIRE[0])
            c[i] = m.outputs[2]
        mix, em = new("ShaderNodeMixShader"), new("ShaderNodeEmission")
        t.links.new(c[1], em.inputs[0])
        t.links.new(num("GREATER_THAN", near, 0.0), mix.inputs[0])
        t.links.new(em.outputs[0], mix.inputs[1])
        t.links.new(new("ShaderNodeBsdfTransparent").outputs[0], mix.inputs[2])
        t.links.new(mix.outputs[0], new("ShaderNodeOutputMaterial").inputs[0])
    m = material(name, build)
    m.diffuse_color = lin(FIRE[1])
    burn = m.node_tree.nodes["burn"].outputs[0]
    for f, v in ((1, 0), (1 + LOOP, 1)):
        burn.default_value = v
        burn.keyframe_insert("default_value", frame=f)
    straight(m.node_tree)
    return m


def straight(data):
    """Steady speed between keys, so the loop has no pause."""
    for la in data.animation_data.action.layers:
        for st in la.strips:
            for bag in st.channelbags:
                for fc in bag.fcurves:
                    for q in fc.keyframe_points:
                        q.interpolation = "LINEAR"


LOOP, KEYS = 48, 8              # the 3D fire repeats every 2 seconds, through 8 shapes


def fire_shell(base=1.21):
    """Tongues of fire all over a ball, sweeping back. The material gives them their colours."""
    n, rings, sides = 190, 9, 7
    roots = sphere_seeds(n, 0.0)
    ball_v, ball_f = ball(4)
    faces = list(ball_f)
    for i in range(n):
        k = len(ball_v) + i * (rings * sides + 1)
        for a in range(rings - 1):
            faces += [[k + a * sides + (b + 1) % sides, k + a * sides + b, k + (a + 1) * sides + b, k + (a + 1) * sides + (b + 1) % sides] for b in range(sides)]
        faces += [[k + (rings - 1) * sides + (b + 1) % sides, k + (rings - 1) * sides + b, k + rings * sides] for b in range(sides)]

    def shape(t):
        rnd, verts = random.Random(3), []
        for root in roots:
            d = Vector(root)
            behind = 0.5 + 0.5 * d.y
            beat, swing = rnd.random(), rnd.uniform(-1, 1)
            long = (0.52 + 0.80 * behind ** 1.8) * rnd.uniform(0.65, 1.25) * (1 + 0.24 * math.sin(math.tau * (t + beat))) + 0.15
            wide = (0.125 + 0.085 * behind) * rnd.uniform(0.85, 1.15)
            p, side = d * 0.98, d.orthogonal().normalized()
            axis = Vector((0, 0, 1)).cross(d) + side * 0.3
            for a in range(rings):
                k = a / rings
                w = wide * (1 - k) ** 0.85 * (1 + 0.35 * math.sin(k * math.pi))
                e1 = (side - d * side.dot(d)).normalized()
                e2 = d.cross(e1)
                verts += [p + (e1 * math.cos(q) + e2 * math.sin(q)) * w for q in (math.tau * b / sides for b in range(sides))]
                pull = 0.02 + 0.32 * behind ** 1.6
                d = (d + Vector((0, 1, 0)) * pull + axis * (0.16 * swing + 0.13 * math.sin(math.tau * (t + beat + 0.3) - k * 3)) * (0.3 + k)).normalized()
                p = p + d * long / rings
            verts.append(p)
        return np.concatenate([ball_v * base, np.array([tuple(v) for v in verts])])
    me = bpy.data.meshes.new("inferno_fire")
    me.from_pydata([tuple(v) for v in shape(0)], [], faces)
    me.materials.append(fire_material("inferno_fire_3d"))
    tmp = bpy.data.objects.new("tmp", me)
    tmp.shape_key_add(name="0")
    for k in range(1, KEYS):
        key = tmp.shape_key_add(name=str(k))
        key.data.foreach_set("co", shape(k / KEYS).astype(np.float32).ravel())
        key.slider_max = 1
    step = LOOP / KEYS
    for k in range(1, KEYS):                # fade from shape to shape; shape 0 is what is left in between
        key = me.shape_keys.key_blocks[str(k)]
        for f, v in ((1, 0), (1 + (k - 1) * step, 0), (1 + k * step, 1), (1 + (k + 1) * step, 0), (1 + LOOP, 0)):
            key.value = v
            key.keyframe_insert("value", frame=f)
    straight(me.shape_keys)
    bpy.data.objects.remove(tmp)
    return me


CACHE, MAT = {}, {}


def setup():
    """An empty scene with the boss's materials."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    try:
        sc.render.engine = "BLENDER_EEVEE"
    except TypeError:
        sc.render.engine = "BLENDER_EEVEE_NEXT"
    sc.eevee.taa_render_samples = 32
    sc.view_settings.view_transform = "Standard"
    MAT["crust"] = rock_material("inferno_crust", "#17131c", "#2f2730", "#57464c", glow_strength=1.15)
    MAT["iron"] = rock_material("inferno_plate", "#2c333f", "#4d5a6b", "#76869a", 0.35, 0.50, 7.0)
    MAT["primed"] = rock_material("inferno_plate_primed", "#2c333f", "#4d5a6b", "#76869a", 0.35, 0.50, 7.0, prime=True, glow_strength=1.2)
    MAT["core"] = rock_material("inferno_core", "#262c37", "#49566a", "#8091a8", 0.45, 0.42, 5.0, glow_strength=1.3)
    MAT["bolt"] = rock_material("inferno_bolt", "#3a4452", "#5d6b7d", "#8c9bb0", 0.4, 0.45, 5.0, glow=False)
    for c in FIRE:
        MAT[c] = flat_material("inferno_fire_" + c[1:], c)

    return sc


def light(sc):
    """Dark space with one sun from the top left."""
    world = bpy.data.worlds.new("space")
    sc.world = world
    world.use_nodes = True
    t = world.node_tree
    bg = next(n for n in t.nodes if n.type == "BACKGROUND")
    path, mix = t.nodes.new("ShaderNodeLightPath"), t.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs[6].default_value, mix.inputs[7].default_value = lin("#77789a"), lin("#1c1330")
    t.links.new(path.outputs["Is Camera Ray"], mix.inputs[0])
    t.links.new(mix.outputs[2], bg.inputs["Color"])
    extra = bpy.data.collections.new("Camera and light")
    sc.collection.children.link(extra)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy, sun.data.angle, sun.data.color = 3.2, 0.09, (1.0, 0.94, 0.86)
    sun.rotation_euler = Vector((0.55, -0.62, -0.75)).to_track_quat("-Z", "Y").to_euler()
    extra.objects.link(sun)
    return extra


def main():
    sc = setup()
    fire = fire_shell()
    sc.render.fps, sc.frame_start, sc.frame_end = 24, 1, LOOP
    phases = []
    for k, title in enumerate(("1 armour", "2 burn-off", "3 core")):
        coll = bpy.data.collections.new("Inferno phase " + title)
        sc.collection.children.link(coll)
        name = f"inferno_{k + 1}"
        body(name + "_body", k, MAT["crust"], coll)
        o = bpy.data.objects.new(name + "_fire", fire)
        o.visible_shadow = False
        coll.objects.link(o)
        if k == 0:
            for i in range(6):
                plate(f"{name}_plate_{i + 1}", i, MAT["primed" if i == 4 else "iron"], coll, prime=i == 4)
        if k == 1:
            for i in (0, 2, 3):
                plate(f"{name}_plate_{i + 1}", i, MAT["iron"], coll)
        if k == 2:
            core(name + "_core", 1, MAT["core"], coll)
        for o in coll.objects:
            o.location.x = 4.1 * (k - 1)
        phases.append(coll)

    extra = light(sc)
    cam = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    cam.data.type, cam.data.ortho_scale, cam.location = "ORTHO", 12.4, (0, 0.55, 8)
    extra.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = 1800, 780
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                sp = area.spaces.active
                sp.shading.type = "MATERIAL"        # Blender reopens a RENDERED view as grey SOLID
                sp.shading.use_scene_lights = sp.shading.use_scene_world = True
                sp.overlay.show_overlays = False
                sp.region_3d.view_distance, sp.region_3d.view_location = 11.0, (0, 0.4, 0)
                sp.region_3d.view_rotation = Vector((0, -0.55, 1)).to_track_quat("Z", "Y")
                sp.region_3d.view_perspective = "PERSP"
    sc.frame_set(1)
    forget_paths()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "kc_inferno.blend"), compress=True)
    print("CHECK objects", len(bpy.data.objects), "faces", sum(len(m.polygons) for m in bpy.data.meshes))
    if ARGS:
        sc.render.filepath = os.path.join(ARGS[0], "phases.png")
        bpy.ops.render.render(write_still=True)


def forget_paths():
    """No path from this computer in the shared file (render output, file browser folder)."""
    bpy.context.scene.render.filepath = "/" * 1000
    bpy.context.scene.render.filepath = "//"
    for space in (s for screen in bpy.data.screens for area in screen.areas for s in area.spaces):
        if space.type == "FILE_BROWSER" and space.params:
            space.params.directory = b"/" * 1000
            space.params.directory = b"//"


if __name__ == "__main__":
    main()
