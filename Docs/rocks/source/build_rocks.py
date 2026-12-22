"""Kng Chak rocks (#83): faceted stone with a crack network, all 6 types, 3 variants each.

Step 1, Blender (saves kc_rocks.blend, renders big greyscale layers into <tmp>):
    blender -b --factory-startup -P Docs/rocks/source/build_rocks.py -- <tmp> [type ...]
    (name types, e.g. "iron cluster", to re-render only those; <tmp> needs one full build first)
Step 2, Python with Pillow and numpy (writes the sprites and the previews):
    python Docs/rocks/source/export_rocks.py <tmp>

The cracks run along facet edges from a hub to the outline, so they cut the rock into
pieces. The same lines are the dark cracks, the prime mask and the break lines.
Models use radius 1 = RockType.Size. Light comes from the top left (art guide).
"""
import bpy, heapq, json, math, os, random, sys
from mathutils import Vector
from mathutils.geometry import convex_hull_2d, delaunay_2d_cdt
import bmesh

HERE = os.path.dirname(os.path.abspath(__file__))
TMP, *ONLY = sys.argv[sys.argv.index("--") + 1:]

SIZE = {"shard": 0.85, "rock": 1.4, "comet": 1.1, "iron": 1.8, "cluster": 2.4,
        "golden": 1.4}     # RockType.Size; golden has no data asset yet (#52), so 1.4 is a guess
TINT = {"shard": "#c49a74", "rock": "#b08a68", "comet": "#bff6ff", "iron": "#5d6b7d", "cluster": "#8a5a7a",
        "golden": "#ffc42e"}
ORDER = ["shard", "rock", "comet", "iron", "cluster", "golden"]
if unknown := [k for k in ONLY if k not in ORDER]:
    sys.exit(f"Unknown rock type: {', '.join(unknown)}. Use: {', '.join(ORDER)}")
os.makedirs(TMP, exist_ok=True)
OVER = 8                                   # render this many times larger than the sprite
LIGHT = Vector((-0.55, 0.62, 0.56)).normalized()
TONES = {"light": "#ffffff", "mid": "#c0c0c0", "dark": "#7c7c7c", "crack": "#454545", "deep": "#565656"}
# Outline radius: leaves 2 px of padding at 32 px per unit, plus 0.2 for the smoothed edge.
RIM = {k: 1 - 2.2 / (s * 32) for k, s in SIZE.items()}


def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c] + [1.0]


MATS = {}


def material(tone):
    """Flat emission: greyscale tone x the object's colour (white for export, the tint in the .blend)."""
    if tone in MATS:
        return MATS[tone]
    m = bpy.data.materials.new("kc_rock_" + tone)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    out = n.new("ShaderNodeOutputMaterial")
    if tone == "holdout":
        l.new(n.new("ShaderNodeHoldout").outputs[0], out.inputs[0])
    else:
        em, info, mul = n.new("ShaderNodeEmission"), n.new("ShaderNodeObjectInfo"), n.new("ShaderNodeVectorMath")
        mul.operation = "MULTIPLY"
        mul.inputs[1].default_value = lin(TONES[tone])[:3]
        l.new(info.outputs["Color"], mul.inputs[0])
        l.new(mul.outputs[0], em.inputs["Color"])
        l.new(em.outputs[0], out.inputs[0])
    MATS[tone] = m
    return m


def mesh_obj(name, verts, faces, tones, coll):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    used = sorted(set(tones))
    for t in used:
        me.materials.append(material(t))
    for p, t in zip(me.polygons, tones):
        p.material_index = used.index(t)
    o = bpy.data.objects.new(name, me)
    coll.objects.link(o)
    return o


# ------------------------------------------------------------------ geometry
def normal(verts, f):
    a, b, c = (verts[i] for i in f[:3])
    return (b - a).cross(c - a).normalized()


def area2d(verts, f):
    a, b, c = (verts[i] for i in f[:3])
    return abs((b - a).to_2d().cross((c - a).to_2d())) / 2


def hull(points):
    """The part of the convex hull that the camera sees, as triangles facing up."""
    bm = bmesh.new()
    for p in points:
        bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.normal_update()
    bm.verts.index_update()
    verts = [v.co.copy() for v in bm.verts]
    centre = sum(verts, Vector()) / len(verts)
    faces = []
    for f in bm.faces:
        idx = [v.index for v in f.verts]
        n = normal(verts, idx)
        if n.dot(verts[idx[0]] - centre) < 0:
            idx.reverse()
            n = -n
        if n.z > 0.02:
            faces.append(tuple(idx))
    bm.free()
    return verts, faces


def fit(points, r):
    """Scale so the furthest point sits on the outline radius."""
    k = r / max(p.to_2d().length for p in points)
    return [Vector((p.x * k, p.y * k, p.z)) for p in points]


def shade(verts, faces, light=0.34, dark=0.27):
    """Three tones, split by area so every variant keeps a clear light, middle and shadow."""
    order = sorted(range(len(faces)), key=lambda i: -normal(verts, faces[i]).dot(LIGHT))
    total = sum(area2d(verts, f) for f in faces)
    tones, acc = [None] * len(faces), 0.0
    for i in order:
        a = area2d(verts, faces[i])
        x = (acc + a / 2) / total
        tones[i] = "light" if x < light else "dark" if x > 1 - dark else "mid"
        acc += a
    return tones


def edges_of(f):
    return [tuple(sorted((f[i], f[(i + 1) % len(f)]))) for i in range(len(f))]


def crack(verts, faces, angles, hub_at=(0.0, 0.0)):
    """Paths along facet edges from a hub to the outline. Returns (paths, piece id per face)."""
    count = {}
    for f in faces:
        for e in edges_of(f):
            count[e] = count.get(e, 0) + 1
    rim = {v for e, c in count.items() if c == 1 for v in e}
    graph = {}
    for (a, b), c in count.items():
        if c == 2:
            graph.setdefault(a, []).append(b)
            graph.setdefault(b, []).append(a)
    inner = [v for v in graph if v not in rim]
    hub = min(inner, key=lambda v: (verts[v].to_2d() - Vector(hub_at)).length)
    used, paths = {hub}, []
    for ang in angles:
        want = Vector((math.cos(ang), math.sin(ang)))
        best, prev, heap, ends = {hub: 0.0}, {}, [(0.0, hub)], []
        while heap:
            d, v = heapq.heappop(heap)
            if d > best[v]:
                continue
            if v in rim:
                out = (verts[v] - verts[hub]).to_2d().normalized()
                ends.append((d + 2.2 * (1 - out.dot(want)), v))
                continue
            for w in graph[v]:
                if w in used:
                    continue
                nd = d + (verts[v] - verts[w]).to_2d().length
                if nd < best.get(w, 1e9):
                    best[w], prev[w] = nd, v
                    heapq.heappush(heap, (nd, w))
        if not ends:
            continue
        v = min(ends)[1]
        path = [v]
        while path[-1] != hub:
            path.append(prev[path[-1]])
        used.update(path)
        paths.append(path[::-1])
    cut = {tuple(sorted(e)) for p in paths for e in zip(p, p[1:])}
    by_edge = {}
    for i, f in enumerate(faces):
        for e in edges_of(f):
            by_edge.setdefault(e, []).append(i)
    piece, n = [-1] * len(faces), 0
    for s in range(len(faces)):
        if piece[s] >= 0:
            continue
        stack, piece[s] = [s], n
        while stack:
            for e in edges_of(faces[stack.pop()]):
                if e not in cut:
                    for j in by_edge[e]:
                        if piece[j] < 0:
                            piece[j] = n
                            stack.append(j)
        n += 1
    return [[verts[i].to_2d() for i in p] for p in paths], piece


def ribbon(paths, w0, w1, z):
    """Tapering strips along the paths, wide at the hub, with mitred corners."""
    verts, faces = [], []
    for pts in paths:
        run = [0.0]
        for a, b in zip(pts, pts[1:]):
            run.append(run[-1] + (b - a).length)
        base = len(verts)
        for i, p in enumerate(pts):
            d0 = (pts[i] - pts[i - 1]).normalized() if i else (pts[1] - pts[0]).normalized()
            d1 = (pts[i + 1] - pts[i]).normalized() if i < len(pts) - 1 else d0
            t = (d0 + d1).normalized()
            nrm = Vector((-t.y, t.x))
            w = (w0 + (w1 - w0) * run[i] / run[-1]) / max(0.6, nrm.dot(Vector((-d1.y, d1.x))))
            for s in (1, -1):
                verts.append(Vector((p.x + nrm.x * w * s, p.y + nrm.y * w * s, z)))
        for i in range(len(pts) - 1):
            k = base + 2 * i
            faces.append((k, k + 1, k + 3, k + 2))
    c, base = paths[0][0], len(verts)
    for j in range(10):
        a = j * math.tau / 10
        verts.append(Vector((c.x + w0 * math.cos(a), c.y + w0 * math.sin(a), z)))
    faces.append(tuple(range(base, base + 10)))
    return verts, faces


# ------------------------------------------------------------------ the 6 types
def sphere_points(rnd, n, jitter, sx, sy, sz):
    pts = []
    for i in range(n):
        z = 1 - 2 * (i + 0.5) / n
        r, th = math.sqrt(1 - z * z), i * 2.39996 + rnd.uniform(-0.3, 0.3)
        k = 1 - rnd.uniform(0, jitter)
        pts.append(Vector((math.cos(th) * r * k * sx, math.sin(th) * r * k * sy, z * k * sz)))
    return pts


def gap(p, a, b):
    """Distance from p to the segment a-b."""
    t = max(0.0, min(1.0, (p - a).dot(b - a) / (b - a).length_squared))
    return (p - a - (b - a) * t).length


def spin(points, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return [Vector((p.x * c - p.y * s, p.x * s + p.y * c, p.z)) for p in points]


def spread(rnd, n, start):
    return [math.radians(start) + i * math.tau / n + rnd.uniform(-0.2, 0.2) for i in range(n)]


def make_rock(v):
    """Chunky boulder, a little longer one way: the baseline."""
    seed, sx, sy, turn = [(7, 1.0, 0.86, 12), (19, 0.84, 1.0, -20), (31, 1.0, 0.80, 38)][v]
    rnd = random.Random(seed)
    verts, faces = hull(fit(spin(sphere_points(rnd, 34, 0.17, sx, sy, 0.75), turn), RIM["rock"]))
    paths, piece = crack(verts, faces, spread(rnd, 4, [20, 50, 75][v]), (0.05, -0.05))
    return dict(parts=[(verts, faces, shade(verts, faces), piece)], paths=paths, w=(0.052, 0.022))


def splinter(rnd, half, bulge, ridge=0.42):
    """A blade along Y from -1 to 1: two tips, an uneven outline and a raised ridge."""
    pts = [Vector((rnd.uniform(-0.06, 0.06), 1, 0)), Vector((rnd.uniform(-0.1, 0.1), -1, 0))]
    for y, k in ((0.55, 0.62), (bulge, 1.0), (-0.28, 0.9), (-0.66, 0.5)):
        for s in (-1, 1):
            pts.append(Vector((s * half * k * rnd.uniform(0.86, 1.08), y + rnd.uniform(-0.09, 0.09), 0)))
    for y, z in ((0.46, 0.72), (0.08, 1.0), (-0.34, 0.92)):
        pts.append(Vector((rnd.uniform(-0.3, 0.3) * half, y, z * ridge)))
    return pts


def make_shard(v):
    """Thin splinter: the only long, pointed one."""
    seed, half, bulge, turn = [(3, 0.40, 0.2, -24), (12, 0.35, 0.1, 18), (25, 0.44, 0.28, -52)][v]
    rnd = random.Random(seed)
    verts, faces = hull(fit(spin(splinter(rnd, half, bulge), turn), RIM["shard"]))
    a = 90 + turn
    paths, piece = crack(verts, faces, [math.radians(a + d) for d in (100, -70)] , (0, 0))
    return dict(parts=[(verts, faces, shade(verts, faces, 0.42, 0.3), piece)], paths=paths, w=(0.062, 0.03))


def make_comet(v):
    """Round ice ball with many small facets. The tail is its own sprite, so it can follow the flight."""
    seed, start = [(5, 40), (14, 100), (23, 10)][v]
    rnd = random.Random(seed)
    verts, faces = hull(fit(sphere_points(rnd, 72, 0.045, 1, 1, 0.9), RIM["comet"]))
    paths, piece = crack(verts, faces, spread(rnd, 3, start), (0.08, 0.02))
    return dict(parts=[(verts, faces, shade(verts, faces, 0.4, 0.22), piece)], paths=paths, w=(0.056, 0.024))


def make_iron(v):
    """Bevelled metal slab with bolted corners: the only straight-edged one."""
    rnd = random.Random([2, 9, 16][v])
    if v == 0:      # square ingot
        c, s = 0.62, 0.80
        ring = [(0, s), (-c, s), (-s, c), (-s, 0), (-s, -c), (-c, -s), (0, -s), (c, -s), (s, -c), (s, 0), (s, c), (c, s)]
        bolts = [(-1, 1), (-1, -1), (1, -1), (1, 1)]
    elif v == 1:    # long ingot
        ring = [(-0.62, 0.66), (-0.88, 0.40), (-0.88, -0.40), (-0.62, -0.66),
                (0.62, -0.66), (0.88, -0.40), (0.88, 0.40), (0.62, 0.66)]
        bolts = [(-1, 0.72), (-1, -0.72), (1, -0.72), (1, 0.72)]
    else:           # hexagonal plate
        ring = [(math.cos(math.radians(a)), math.sin(math.radians(a))) for a in range(90, 450, 60)]
        bolts = [(math.cos(math.radians(a)) * 1.25, math.sin(math.radians(a)) * 1.25) for a in range(90, 450, 60)]
    ring = [p.to_2d() for p in fit(spin([Vector((x, y, 0)) for x, y in ring], [8, -10, 14][v]), RIM["iron"])]
    bolts = [p.to_2d() for p in spin([Vector((x, y, 0)) for x, y in bolts], [8, -10, 14][v])]
    n, k = len(ring), 0.8
    top = [p * k for p in ring]
    inner = [Vector((x + rnd.uniform(-0.09, 0.09), y + rnd.uniform(-0.09, 0.09)))
             for x in (-0.38, 0.0, 0.38) for y in (-0.34, 0.0, 0.34)]
    inner = [p for p in inner if p.length < 0.6]
    flat, _, tris, *_ = delaunay_2d_cdt(top + inner, [(i, (i + 1) % n) for i in range(n)], [], 1, 1e-5)
    verts = [Vector((p.x, p.y, 0.3)) for p in flat]
    faces = [tuple(t) for t in tris]
    faces = [f if normal(verts, f).z > 0 else f[::-1] for f in faces]
    tones = ["mid"] * len(faces)
    first = len(verts)
    verts += [Vector((p.x, p.y, 0.0)) for p in ring]
    for i in range(n):
        j = (i + 1) % n
        f = (i, first + i, first + j, j)
        if normal(verts, f).z < 0:
            f = f[::-1]
        d = ((ring[i] + ring[j]) / 2).normalized().dot(LIGHT.to_2d().normalized())
        faces.append(f)
        tones.append("light" if d > 0.15 else "dark")
    ends = [math.radians(a) for a in (98, 188, 8)] if v == 0 else spread(rnd, 3, [80, 100][v - 1])
    paths, piece = crack(verts, faces, ends, (0.03, 0.02))
    parts = [(verts, faces, tones, piece)]
    centres = [sum((verts[i] for i in f), Vector()).to_2d() / len(f) for f in faces]
    for b in bolts:     # a light cap over a dark one, offset, reads as a raised rivet
        at = b.normalized() * (0.60 if v != 1 else 0.68)
        if min(gap(at, a, c) for p in paths for a, c in zip(p, p[1:])) < 0.13:
            continue        # a crack runs through here: this bolt has sheared off
        owner = piece[min(range(len(faces)), key=lambda i: (centres[i] - at).length)]
        for r, off, z, tone in ((0.105, Vector((0.022, -0.022)), 0.5, "dark"), (0.085, Vector((-0.012, 0.012)), 0.52, "light")):
            circ = [Vector((at.x + off.x + r * math.cos(a), at.y + off.y + r * math.sin(a), z))
                    for a in (i * math.tau / 8 + 0.39 for i in range(8))]
            parts.append((circ, [tuple(range(8))], [tone], [owner]))
    return dict(parts=parts, paths=paths, w=(0.05, 0.022))


def make_cluster(v):
    """Three fat shards on a dark core, one for each shard it splits into (RockType_Cluster.SplitCount)."""
    seed, start = [(4, 95), (17, 35), (28, 150)][v]
    rnd = random.Random(seed)
    parts, seams, rim = [], [], RIM["cluster"]
    angles = [start + i * 120 + rnd.uniform(-7, 7) for i in range(3)]
    for i, a in enumerate(angles):
        reach = rnd.uniform(0.9, 1.0) if i else 1.0
        pts = splinter(rnd, 0.80, 0.16, 0.7)
        pts = [Vector((p.x * 0.47, p.y * 0.47 + 0.50, p.z * 0.5 + 0.2)) for p in pts]
        pts = [Vector((p.x * rim * reach, p.y * (rim * reach / 0.97), p.z)) for p in pts]
        verts, faces = hull(spin(pts, a - 90))
        parts.append((verts, faces, shade(verts, faces, 0.36, 0.28), [i] * len(faces)))
    for i in range(3):
        a = math.radians((angles[i] + angles[(i + 1) % 3] + (360 if i == 2 else 0)) / 2)
        seams.append(a)
    core = [Vector((0.52 * math.cos(a + d), 0.52 * math.sin(a + d), -0.4)) for a in seams for d in (-0.3, 0.06, 0.34)]
    order = [core[i] for i in convex_hull_2d([p.to_2d() for p in core])]
    return dict(parts=parts, paths=None, core=order, w=None)


def make_golden(v):
    """Chunky five-pointed star nugget: the only one with points all round, so it reads as a reward."""
    seed, start = [(6, 96), (13, 76), (21, 118)][v]
    rnd = random.Random(seed)
    at = lambda deg, rad: Vector((rad * math.cos(math.radians(deg)), rad * math.sin(math.radians(deg))))
    pts, height, edges, outline = [Vector((0.03, -0.02))], [0.62], [], []

    def add(p, z):
        pts.append(p)
        height.append(z)
        return len(pts) - 1

    notches = []
    for i in range(5):
        a = start + i * 72 + rnd.uniform(-5, 5)
        reach, b = rnd.uniform(0.9, 1.0) if i else 1.0, start + i * 72 + 36 + rnd.uniform(-4, 4)
        t1, t2 = add(at(a - 7, reach), 0.0), add(at(a + 7, reach * rnd.uniform(0.93, 1.0)), 0.0)     # blunt tip
        ridge = add(at(a + rnd.uniform(-4, 4), 0.62), 0.40)
        notch = add(at(b, rnd.uniform(0.54, 0.60)), 0.0)
        valley = add(at(b + rnd.uniform(-9, 9), 0.30), 0.36)
        edges += [(0, ridge), (ridge, t1), (ridge, t2), (0, valley), (valley, notch)]
        outline += [t1, t2, notch]
        notches.append(math.radians(b))
    k = RIM["golden"] / max(p.length for p in pts)
    pts = [p * k for p in pts]
    edges += list(zip(outline, outline[1:] + outline[:1]))
    flat, _, tris, orig, *_ = delaunay_2d_cdt(pts, edges, [], 1, 1e-5)
    verts = [Vector((p.x, p.y, height[o[0]])) for p, o in zip(flat, orig)]
    faces = [tuple(t) if normal(verts, t).z > 0 else tuple(t)[::-1] for t in tris]
    paths, piece = crack(verts, faces, [notches[i] for i in (0, 2, 3)])
    return dict(parts=[(verts, faces, shade(verts, faces, 0.4, 0.25), piece)], paths=paths, w=(0.052, 0.024))


MAKE = {"shard": make_shard, "rock": make_rock, "comet": make_comet, "iron": make_iron, "cluster": make_cluster,
        "golden": make_golden}


def make_tail(coll):
    """Comet tail: a wake of three ice streaks. Points up (+Y); the head sits at the origin."""
    outer = [(-0.86, -0.1), (-0.92, 0.5), (-0.74, 1.5), (-0.62, 2.55), (-0.40, 1.75), (-0.22, 2.4), (0.04, 4.3),
             (0.26, 2.5), (0.44, 1.9), (0.70, 3.1), (0.80, 1.6), (0.92, 0.5), (0.86, -0.1)]
    core = [(-0.55, -0.1), (-0.52, 0.7), (-0.36, 1.6), (-0.2, 1.15), (0.02, 3.1), (0.22, 1.25), (0.46, 1.9), (0.54, 0.7), (0.55, -0.1)]
    objs = []
    for name, pts, tone, z in (("edge", outer, "mid", -0.6), ("core", core, "light", -0.55)):
        n = len(pts)
        vs, _, fs, *_ = delaunay_2d_cdt([Vector(p) for p in pts], [], [tuple(range(n))], 1, 1e-5)
        objs.append(mesh_obj("kc_rock_comet_tail_" + name, [Vector((p.x, p.y, z)) for p in vs], [tuple(f) for f in fs],
                             [tone] * len(fs), coll))
    return objs


# ------------------------------------------------------------------ scene and renders
def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    try:
        sc.render.engine = "BLENDER_EEVEE"
    except TypeError:
        sc.render.engine = "BLENDER_EEVEE_NEXT"
    sc.eevee.taa_render_samples = 8
    sc.view_settings.view_transform = "Standard"
    sc.render.film_transparent = True
    cam = bpy.data.objects.new("cam_top", bpy.data.cameras.new("cam_top"))
    cam.data.type = "ORTHO"
    sc.collection.objects.link(cam)
    sc.camera = cam
    everything, info = [], {}

    def shot(name, show, at, w, h):
        for o in everything:
            o.hide_render = o not in show
        sc.render.resolution_x, sc.render.resolution_y = w, h
        cam.location = (at[0], at[1], 10)
        sc.render.filepath = os.path.join(TMP, name + ".png")
        bpy.ops.render.render(write_still=True)

    jobs, x = [], 0.0
    for kind in ORDER:
        size = SIZE[kind]
        x += size
        for v in range(3):
            key = f"{kind}_{'abc'[v]}"
            m = MAKE[kind](v)
            coll = bpy.data.collections.new("kc_rock_" + key)
            sc.collection.children.link(coll)
            root = bpy.data.objects.new("kc_rock_" + key, None)
            root.empty_display_size = 0.2
            coll.objects.link(root)
            pieces, n = {}, max(max(p[3]) for p in m["parts"]) + 1
            for p in range(n):      # one object per break piece, so the team can pull the rock apart
                verts, faces, tones = [], [], []
                for pv, pf, pt, pid in m["parts"]:
                    for f, t, i in zip(pf, pt, pid):
                        if i == p:
                            faces.append(tuple(range(len(verts), len(verts) + len(f))))
                            verts += [pv[j] for j in f]
                            tones.append(t)
                pieces[p] = mesh_obj(f"kc_rock_{key}_piece{p + 1}", verts, faces, tones, coll)
            if m["paths"]:
                w0, w1 = m["w"]
                cv, cf = ribbon(m["paths"], w0 * 0.62, w1 * 0.6, 1.2)
                line = mesh_obj(f"kc_rock_{key}_cracks", cv, cf, ["crack"] * len(cf), coll)
                gv, gf = ribbon(m["paths"], w0, w1, 1.3)
                glow = mesh_obj(f"kc_rock_{key}_prime", gv, gf, ["light"] * len(gf), coll)
            else:
                core = m["core"]
                line = mesh_obj(f"kc_rock_{key}_core", core, [tuple(range(len(core)))], ["deep"], coll)
                glow = mesh_obj(f"kc_rock_{key}_prime", [p - Vector((0, 0, 0.1)) for p in core],
                                [tuple(range(len(core)))], ["light"], coll)
            objs = [*pieces.values(), line, glow]
            for o in objs:
                o.parent = root
            root.scale = (size, size, size)
            root.location = (x, -v * 5.6, 0)
            everything += objs
            info[key] = dict(kind=kind, size=size, pieces=n)
            jobs.append((key, kind, size, (x, -v * 5.6), pieces, line, glow, m["paths"] is None))
        x += size + 0.8

    tail_coll = bpy.data.collections.new("kc_rock_comet_tail")
    sc.collection.children.link(tail_coll)
    tail = make_tail(tail_coll)
    comet = next(j for j in jobs if j[0] == "comet_a")
    for o in tail:
        o.scale = (SIZE["comet"],) * 3
        o.location = (*comet[3], -2)
    everything += tail

    for key, kind, size, at, pieces, line, glow, seams in jobs:
        if ONLY and kind not in ONLY:
            continue
        px = round(size * 64) * OVER
        cam.data.ortho_scale = size * 2
        shot(key, [*pieces.values(), line], at, px, px)
        if seams:       # the glow is what shows of the core between the shards
            for o in pieces.values():
                for i in range(len(o.material_slots)):
                    o.material_slots[i].link = "OBJECT"
                    o.material_slots[i].material = material("holdout")
            shot(key + "_prime", [*pieces.values(), glow], at, px, px)
            for o in pieces.values():
                for s in o.material_slots:
                    s.link = "DATA"
        else:
            shot(key + "_prime", [glow], at, px, px)
        for p, o in pieces.items():
            shot(f"{key}_piece{p + 1}", [o], at, px, px)
    s = SIZE["comet"]
    w, h = round(s * 64) * OVER, round(s * 32 * 4.6) * OVER
    cam.data.ortho_scale = s * 4.6
    shot("comet_tail", tail, (comet[3][0], comet[3][1] + s * (4.6 / 2 - 0.2)), w, h)
    json.dump(dict(over=OVER, tint=TINT, order=ORDER, rocks=info), open(os.path.join(TMP, "info.json"), "w"))

    # the saved file shows every rock in its game colour, with the glow hidden
    for key, kind, *_rest in jobs:
        for o in bpy.data.collections["kc_rock_" + key].objects:
            o.color = lin(TINT[kind])
            o.hide_render = o.name.endswith("_prime")
            o.hide_set(o.name.endswith("_prime"))
    for o in tail:
        o.color, o.hide_render = lin("#2a8fa0"), False
    cam.data.ortho_scale = x + 1
    cam.location = (x / 2, -5.0, 10)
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
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "kc_rocks.blend"))


main()
