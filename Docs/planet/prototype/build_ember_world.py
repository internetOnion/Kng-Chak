"""Kng Chak planet Ember (#82) as a full 3D tiny world: turn it around in Blender.

    blender -b --factory-startup -P Docs/planet/prototype/build_ember_world.py -- [folder for test renders] [view ...]

Saves kc_ember_world.blend next to this file. Radius 1 = the planet's surface.
Press Space in Blender to spin it.
"""
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

OCEAN, SHALLOW, DEEP = "#2f8fa8", "#45b4d0", "#1f5f86"
LAND, HIGH, CLIFF, SAND = "#4a9558", "#63b56a", "#a5815f", "#e3cd9a"
ICE, ICE_SIDE, SNOW, CLOUD = "#eef7fb", "#b9d9e6", "#f6fbfe", "#ffffff"
WALL, RED, NAVY, GOLD, STONE = "#f4f7fb", "#d9503f", "#4a66a8", "#ffc42e", "#8794ab"
PINE, LEAF, PALM, TRUNK, GLASS = "#2f7a4a", "#7cc865", "#58b368", "#a87f5c", "#2b3a5c"

GROUND, HILL, FROST = 1.030, 1.062, 1.040       # height of low land, high land and ice; the sea is at 1

# degrees from the north pole, direction, radius in degrees
CONTINENTS = [(45, 155, 25), (40, 128, 14), (62, 175, 16), (47, 28, 19), (64, 14, 17), (58, 268, 21), (43, 285, 12),
              (30, 332, 6), (72, 90, 11), (76, 218, 10), (74, 322, 9), (57, 78, 6),
              (84, 160, 20), (84, 24, 17), (84, 268, 19), (86, 322, 10), (86, 90, 13),
              (112, 60, 21), (122, 78, 15), (118, 200, 23), (133, 215, 16), (106, 128, 9), (128, 310, 21), (112, 295, 14),
              (104, 246, 8), (142, 128, 11), (110, 350, 9)]
# mountains: place, half width, height
PEAKS = [(40, 158, 0.13, 0.15), (47, 146, 0.10, 0.12), (36, 143, 0.085, 0.09), (54, 276, 0.13, 0.15), (47, 284, 0.09, 0.10),
         (48, 32, 0.11, 0.13), (71, 176, 0.11, 0.13), (66, 183, 0.08, 0.09), (84, 256, 0.10, 0.12),
         (126, 306, 0.14, 0.17), (133, 318, 0.10, 0.12), (120, 316, 0.09, 0.10), (130, 212, 0.12, 0.14), (124, 220, 0.09, 0.10)]
SKY = [(40, 72, 1.15), (56, 222, 1.3), (60, 336, 1.15), (63, 122, 1.0), (31, 212, 0.8), (66, 52, 0.8), (50, 306, 0.75),
       (92, 200, 1.2), (98, 105, 1.1), (100, 330, 1.2), (104, 20, 0.9), (124, 160, 1.2), (138, 40, 1.1), (126, 260, 1.0), (150, 280, 0.9)]


def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c] + [1.0]


MATS = {}


def material(colour):
    if colour not in MATS:
        m = bpy.data.materials.new("ember_" + colour[1:])
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = lin(colour)
        b.inputs["Roughness"].default_value = 0.85
        b.inputs["Specular IOR Level"].default_value = 0.15
        m.diffuse_color = lin(colour)       # so Solid view shows the colours too
        MATS[colour] = m
    return MATS[colour]


class Part:
    """Collects flat faces, then becomes one object."""

    def __init__(self, name, coll):
        self.name, self.coll, self.v, self.f, self.c = name, coll, [], [], []

    def add(self, pts, colour, out=None):
        """out: a point inside the solid, so the face can be turned to look away from it."""
        if len(pts) < 3:
            return
        n = Vector()
        for i in range(1, len(pts) - 1):
            n += (pts[i] - pts[0]).cross(pts[i + 1] - pts[0])
        if n.length < 1e-9:
            return
        if out is not None and n.dot(sum(pts, Vector()) / len(pts) - out) < 0:
            pts = pts[::-1]
        self.f.append(tuple(range(len(self.v), len(self.v) + len(pts))))
        self.v += [tuple(p) for p in pts]
        self.c.append(colour)

    def build(self, parent=None, origin=None):
        o0 = origin or Vector()
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([tuple(Vector(p) - o0) for p in self.v], [], self.f)
        used = sorted(set(self.c))
        for c in used:
            me.materials.append(material(c))
        for p, c in zip(me.polygons, self.c):
            p.material_index = used.index(c)
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bm.to_mesh(me)
        bm.free()
        o = bpy.data.objects.new(self.name, me)
        o.location = o0
        self.coll.objects.link(o)
        o.parent = parent
        return o


def on_sphere(colat, lon):
    a, b = math.radians(colat), math.radians(lon)
    return Vector((math.sin(a) * math.cos(b), math.sin(a) * math.sin(b), math.cos(a)))


CONT = [(on_sphere(c, l), math.radians(r)) for c, l, r in CONTINENTS]


def height(p):
    """Above 0 is land, above 0.52 is high ground."""
    h = max(min(1.0, (r - p.angle(c)) / 0.30) for c, r in CONT)
    return h + 0.17 * noise.noise(p * 2.6 + Vector((3, 1, 7))) + 0.09 * noise.noise(p * 6 + Vector((9, 2, 4)))


def ice(p):
    a, north = math.atan2(p.y, p.x), p.angle(Vector((0, 0, 1)))
    wob = 1.6 * math.sin(3 * a + 0.5) + 1.8 * math.sin(5 * a + 2)
    return max(math.radians(17 + wob) - north, math.radians(21 + wob) - (math.pi - north))


def clip(pts, vals, level, above=True):
    """The part of a polygon above (or below) a level. Cut points get exactly the level as value."""
    out, s, n = [], 1 if above else -1, len(pts)
    for i in range(n):
        j = (i + 1) % n
        a, b = s * (vals[i] - level), s * (vals[j] - level)
        if a >= 0:
            out.append((pts[i], vals[i]))
        if (a > 0 and b < 0) or (a < 0 and b > 0):
            out.append((pts[i].lerp(pts[j], a / (a - b)), level))
    return [p for p, _ in out], [v for _, v in out]


def ball(level, seed, k=0.24):
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=level, radius=1)
    step = min(e.calc_length() for e in bm.edges)
    for v in bm.verts:
        v.co = (v.co + Vector([rnd.uniform(-1, 1) for _ in range(3)]) * step * k).normalized()
    tris = [[v.co.copy() for v in f.verts] for f in bm.faces]
    bm.free()
    return tris


def plateau(part, tri, vals, level, low, high, top, side, upper=None):
    """Raised ground where the field is above a level, with a wall along the cut."""
    pts, v = clip(tri, vals, level)
    if len(pts) < 3:
        return
    for i in range(len(pts)):
        j = (i + 1) % len(pts)
        if v[i] == level and v[j] == level:
            a, b = pts[i], pts[j]
            part.add([a * low, b * low, b * high, a * high], side, out=sum(pts, Vector()) / len(pts))
    if upper is not None:
        pts, v = clip(pts, v, upper, above=False)
    part.add([p * high for p in pts], top, out=Vector())


# ------------------------------------------------------------------ things that stand on the globe
class Spot:
    """A place on the globe. x runs east, y toward the north pole, z up."""

    def __init__(self, name, coll, colat, lon, base=None, turn=0.0):
        self.part, self.up = Part(name, coll), on_sphere(colat, lon)
        side = Vector((0, 0, 1)).cross(self.up).normalized()
        pole = self.up.cross(side).normalized()
        c, s = math.cos(turn), math.sin(turn)
        self.x, self.y = side * c + pole * s, pole * c - side * s
        if base is None:
            h = height(self.up)
            base = FROST if ice(self.up) > 0 else HILL if h > 0.52 else GROUND if h > 0 else 1.0
            if h < 0.06 and ice(self.up) < 0 and "boat" not in name:
                print("CHECK in the sea:", name, colat, lon)
        self.o = self.up * base

    def at(self, x, y, z):
        return self.o + self.x * x + self.y * y + self.up * z

    def done(self, parent):
        return self.part.build(parent, self.o)

    def solid(self, faces, colour, middle):
        for f in faces:
            self.part.add([self.at(*q) for q in f], colour, out=self.at(*middle))

    def box(self, x, y, w, d, z0, z1, colour):
        a, b, c, e = x - w / 2, x + w / 2, y - d / 2, y + d / 2
        q = [(a, c), (b, c), (b, e), (a, e)]
        self.solid([[(*q[i], z0), (*q[(i + 1) % 4], z0), (*q[(i + 1) % 4], z1), (*q[i], z1)] for i in range(4)]
                   + [[(*p, z1) for p in q], [(*p, z0) for p in q]], colour, (x, y, (z0 + z1) / 2))

    def roof(self, x, y, w, d, z0, z1, colour):
        a, b, c, e = x - w / 2, x + w / 2, y - d / 2, y + d / 2
        self.solid([[(a, c, z0), (b, c, z0), (b, y, z1), (a, y, z1)], [(a, e, z0), (b, e, z0), (b, y, z1), (a, y, z1)],
                    [(a, c, z0), (a, e, z0), (a, y, z1)], [(b, c, z0), (b, e, z0), (b, y, z1)],
                    [(a, c, z0), (b, c, z0), (b, e, z0), (a, e, z0)]], colour, (x, y, z0 * 0.7 + z1 * 0.3))

    def cone(self, x, y, r0, r1, z0, z1, colour, n=6, rough=None, x1=None, y1=None):
        k = [(rough.uniform(0.82, 1.14) if rough else 1.0) for _ in range(n)]
        tx, ty = x if x1 is None else x1, y if y1 is None else y1
        ring = [[(cx + r * k[i] * math.cos(i * math.tau / n), cy + r * k[i] * math.sin(i * math.tau / n), z) for i in range(n)]
                for cx, cy, r, z in ((x, y, r0, z0), (tx, ty, r1, z1))]
        side = [[ring[0][i], ring[0][(i + 1) % n], ring[1][(i + 1) % n], ring[1][i]] for i in range(n)] if r1 else \
               [[ring[0][i], ring[0][(i + 1) % n], (tx, ty, z1)] for i in range(n)]
        self.solid(side + [ring[0]] + ([ring[1]] if r1 else []), colour, ((x + tx) / 2, (y + ty) / 2, z0 * 0.7 + z1 * 0.3))

    def blob(self, x, y, z, r, colour, level=2, squash=1.0):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=level, radius=r)
        self.solid([[(x + v.co.x, y + v.co.y, z + v.co.z * squash) for v in f.verts] for f in bm.faces], colour, (x, y, z))
        bm.free()

    def pine(self, s):
        self.cone(0, 0, 0.008 * s, 0.008 * s, -0.01, 0.022 * s, TRUNK, 5)
        self.cone(0, 0, 0.034 * s, 0, 0.018 * s, 0.066 * s, PINE)
        self.cone(0, 0, 0.025 * s, 0, 0.046 * s, 0.094 * s, PINE)

    def tree(self, s):
        self.cone(0, 0, 0.008 * s, 0.007 * s, -0.01, 0.04 * s, TRUNK, 5)
        self.blob(0, 0, 0.058 * s, 0.030 * s, LEAF, 1)

    def palm(self, s):
        self.cone(0, 0, 0.007 * s, 0.005 * s, -0.01, 0.068 * s, TRUNK, 5, x1=0.012 * s, y1=0)
        for i in range(6):
            a = i * math.tau / 6
            c, d = math.cos(a), math.sin(a)
            tip, mid = 0.044 * s, 0.024 * s
            w = 0.010 * s
            x0, z = 0.012 * s, 0.068 * s
            self.part.add([self.at(x0, 0, z), self.at(x0 + c * mid - d * w, d * mid + c * w, z + 0.006 * s),
                           self.at(x0 + c * tip, d * tip, z - 0.018 * s), self.at(x0 + c * mid + d * w, d * mid - c * w, z + 0.006 * s)],
                          PALM, out=self.o)

    def house(self, s, roof):
        self.box(0, 0, 0.062 * s, 0.050 * s, -0.01, 0.036 * s, WALL)
        self.roof(0, 0, 0.074 * s, 0.062 * s, 0.036 * s, 0.070 * s, roof)
        self.box(0, -0.0255 * s, 0.014 * s, 0.003 * s, 0, 0.022 * s, NAVY)

    def station(self):
        """The fire brigade's home: red hall, white doors, a watchtower with a gold bell."""
        self.box(0, 0, 0.15, 0.09, -0.01, 0.062, RED)
        self.box(0, 0, 0.165, 0.105, 0.062, 0.072, WALL)
        self.box(-0.012, 0, 0.130, 0.090, 0.072, 0.084, RED)
        self.box(-0.012, 0, 0.130, 0.018, 0.084, 0.087, GOLD)
        for x in (-0.038, 0.022):
            for y in (-0.046, 0.046):
                self.box(x, y, 0.042, 0.006, 0, 0.044, WALL)
                self.box(x, y * 1.05, 0.030, 0.004, 0.026, 0.036, GLASS)
        self.box(0.088, 0, 0.046, 0.046, -0.01, 0.125, RED)
        self.box(0.088, 0, 0.060, 0.060, 0.125, 0.135, WALL)
        self.cone(0.088, 0, 0.036, 0, 0.135, 0.168, GOLD)

    def lighthouse(self):
        self.cone(0, 0, 0.030, 0.024, -0.01, 0.045, WALL, 8)
        self.cone(0, 0, 0.024, 0.020, 0.045, 0.085, RED, 8)
        self.cone(0, 0, 0.020, 0.018, 0.085, 0.112, WALL, 8)
        self.cone(0, 0, 0.013, 0.013, 0.112, 0.126, GOLD, 8)
        self.cone(0, 0, 0.026, 0, 0.126, 0.152, NAVY, 8)

    def observatory(self):
        self.cone(0, 0, 0.056, 0.054, -0.01, 0.045, WALL, 10)
        self.blob(0, 0, 0.045, 0.052, STONE, 2)
        self.cone(0, 0.02, 0.014, 0.017, 0.06, 0.125, GOLD, 8, x1=0, y1=0.055)

    def windmill(self):
        self.cone(0, 0, 0.030, 0.018, -0.01, 0.090, WALL, 8)
        self.cone(0, 0, 0.024, 0, 0.090, 0.118, RED, 8)
        for i in range(4):
            a = i * math.pi / 2 + 0.4
            c, s = math.cos(a), math.sin(a)
            q = [(c * r - s * w, s * r + c * w) for r, w in ((0.008, 0.003), (0.066, 0.012), (0.066, -0.006), (0.008, -0.003))]
            for y in (-0.030, -0.033):
                self.part.add([self.at(u, y, 0.088 + v) for u, v in q], GOLD, out=self.at(0, -0.0315, 0.088))

    def boat(self):
        self.solid([[(-0.045, -0.016, 0.02), (0.03, -0.016, 0.02), (0.055, 0, 0.024), (0.03, 0.016, 0.02), (-0.045, 0.016, 0.02)],
                    [(-0.045, -0.016, 0.02), (0.03, -0.016, 0.02), (0.02, -0.007, -0.006), (-0.036, -0.007, -0.006)],
                    [(-0.045, 0.016, 0.02), (0.03, 0.016, 0.02), (0.02, 0.007, -0.006), (-0.036, 0.007, -0.006)],
                    [(0.03, -0.016, 0.02), (0.055, 0, 0.024), (0.02, 0, -0.006), (0.02, -0.007, -0.006)],
                    [(0.03, 0.016, 0.02), (0.055, 0, 0.024), (0.02, 0, -0.006), (0.02, 0.007, -0.006)],
                    [(-0.045, -0.016, 0.02), (-0.045, 0.016, 0.02), (-0.036, 0.007, -0.006), (-0.036, -0.007, -0.006)]], RED, (0, 0, 0.01))
        self.box(0, 0, 0.004, 0.004, 0.02, 0.092, TRUNK)
        for s in (1, -1):
            self.part.add([self.at(-0.004, 0.001 * s, 0.030), self.at(-0.004, 0.001 * s, 0.088), self.at(-0.042, 0.001 * s, 0.032)], WALL, out=self.at(-0.015, -s, 0.05))
            self.part.add([self.at(0.005, 0.001 * s, 0.032), self.at(0.005, 0.001 * s, 0.076), self.at(0.034, 0.001 * s, 0.032)], GOLD, out=self.at(0.012, -s, 0.05))

    def igloo(self):
        self.blob(0, 0, 0, 0.050, SNOW, 2, 0.9)
        self.box(0, -0.052, 0.036, 0.034, -0.01, 0.030, SNOW)
        self.box(0, -0.070, 0.020, 0.002, -0.002, 0.021, GLASS)

    def mountain(self, w, h, seed):
        self.cone(0, 0, w, w * 0.45, -0.03, h * 0.55, STONE, 6, random.Random(seed))
        self.cone(0, 0, w * 0.45, 0, h * 0.55, h, SNOW, 6, random.Random(seed))

    def cloud(self, s, rnd):
        n = rnd.randint(4, 5)
        for i in range(n):
            self.blob((i - (n - 1) / 2) * 0.062 * s, rnd.uniform(-0.018, 0.018) * s, 0,
                      (0.062 - 0.012 * abs(i - (n - 1) / 2) + rnd.uniform(-0.006, 0.01)) * s, CLOUD)
        self.blob(rnd.uniform(-0.03, 0.03) * s, 0.040 * s, 0.01, 0.05 * s, CLOUD)
        self.blob(rnd.uniform(-0.03, 0.03) * s, 0, 0.035 * s, 0.046 * s, CLOUD)


# ------------------------------------------------------------------ the world
def surface(coll, root):
    sea, land, cap = Part("ember_sea", coll), Part("ember_land", coll), Part("ember_ice", coll)
    for t in ball(4, 3):
        h = [height(p) for p in t]
        shelf = [max(a + 0.17, ice(p) * 3 + 0.17) for a, p in zip(h, t)]       # shallows round coasts and ice
        a, v = clip(t, shelf, 0.0)
        sea.add(a, SHALLOW, out=Vector())
        a, v = clip(t, shelf, 0.0, above=False)
        b, _ = clip(a, v, -0.45)
        sea.add(b, OCEAN, out=Vector())
        b, _ = clip(a, v, -0.45, above=False)
        sea.add(b, DEEP, out=Vector())
        plateau(land, t, h, 0.0, 0.99, GROUND, LAND, SAND, upper=0.52)
        plateau(land, t, h, 0.52, GROUND, HILL, HIGH, CLIFF)
        plateau(cap, t, [ice(p) for p in t], 0.0, 0.99, FROST, ICE, ICE_SIDE)
    for p in (sea, land, cap):
        p.build(root)


def furnish(coll, root, rnd):
    taken = []

    def put(kind, c, l, gap, turn=0.0, **kw):
        taken.append((on_sphere(c, l), gap))
        s = Spot("ember_" + kind, coll, c, l, turn=turn)
        getattr(s, kind)(**kw)
        s.done(root)

    for i, (c, l, w, h) in enumerate(PEAKS):
        put("mountain", c, l, w, rnd.uniform(0, 1), w=w, h=h, seed=i)
    put("station", 77, 153, 0.15)
    put("lighthouse", 83, 90, 0.05)
    put("observatory", 70, 270, 0.08)
    put("windmill", 111, 58, 0.09)
    put("windmill", 116, 68, 0.08)
    put("igloo", 164, 40, 0.07)
    put("igloo", 168, 100, 0.07)
    put("lighthouse", 142, 127, 0.05)
    homes = [(64, 12), (70, 22), (76, 12), (80, 27), (59, 22), (83, 17), (80, 322), (63, 170), (56, 176),
             (105, 62), (118, 56), (108, 50), (112, 196), (117, 190), (120, 201), (111, 205), (114, 214), (108, 198), (113, 296), (109, 291)]
    for i, (c, l) in enumerate(homes):
        put("house", c, l, 0.047, rnd.uniform(-0.5, 0.5), s=rnd.uniform(1.0, 1.2), roof=(NAVY, RED, GOLD)[i % 3])
    for c, l in ((88, 55), (96, 180), (92, 295), (62, 312), (118, 262), (130, 20), (70, 120)):
        put("boat", c, l, 0.05, rnd.uniform(0, 6))
    for _ in range(2600):               # woods wherever there's room, in clumps
        p = Vector([rnd.gauss(0, 1) for _ in range(3)]).normalized()
        if height(p) < 0.12 or 0.44 < height(p) < 0.60 or ice(p) > -0.04 or noise.noise(p * 3.4 + Vector((4, 4, 1))) < -0.02:
            continue
        if any((p - q).length < 0.028 + g for q, g in taken):
            continue
        c, l = math.degrees(p.angle(Vector((0, 0, 1)))), math.degrees(math.atan2(p.y, p.x))
        warm = abs(c - 90)
        kind = "palm" if warm < 14 else "tree" if warm < 34 or noise.noise(p * 2 + Vector((7, 0, 0))) > 0.12 else "pine"
        put(kind, c, l, 0.026, rnd.uniform(0, 6), s=rnd.uniform(0.9, 1.3))


def forget_paths():
    """No path from this computer in the shared file: not the render output, and not the folder that
    file browsers remember. Blender keeps the tail of a longer old path, so fill the whole field first."""
    bpy.context.scene.render.filepath = "/" * 1000
    bpy.context.scene.render.filepath = "//"
    for space in (s for screen in bpy.data.screens for area in screen.areas for s in area.spaces):
        if space.type == "FILE_BROWSER" and space.params:
            space.params.directory = b"/" * 1000
            space.params.directory = b"//"


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    try:
        sc.render.engine = "BLENDER_EEVEE"
    except TypeError:
        sc.render.engine = "BLENDER_EEVEE_NEXT"
    sc.eevee.taa_render_samples = 16
    sc.view_settings.view_transform = "Standard"
    rnd = random.Random(8)
    colls = {}
    for n in ("surface", "things", "sky", "camera and light"):
        colls[n] = bpy.data.collections.new("Ember " + n)
        sc.collection.children.link(colls[n])
    root = bpy.data.objects.new("ember", None)
    sky = bpy.data.objects.new("ember_sky", None)
    for e in (root, sky):
        e.empty_display_size = 0.01
        colls["surface"].objects.link(e)
    surface(colls["surface"], root)
    furnish(colls["things"], root, rnd)
    for c, l, s in SKY:
        spot = Spot("ember_cloud", colls["sky"], c, l, base=1.16)
        spot.cloud(s, rnd)
        spot.done(sky)

    # one turn in 12 seconds; the clouds drift ahead
    sc.render.fps, sc.frame_start, sc.frame_end = 24, 1, 288
    bpy.context.preferences.edit.keyframe_new_interpolation_type = "LINEAR"
    for e, turns in ((root, 1), (sky, 2)):
        for f, a in ((1, 0), (289, math.tau * turns)):
            e.rotation_euler.z = a
            e.keyframe_insert("rotation_euler", index=2, frame=f)
        act = e.animation_data.action
        for fc in (act.fcurves if hasattr(act, "fcurves") else
                   [fc for la in act.layers for st in la.strips for b in st.channelbags for fc in b.fcurves]):
            for k in fc.keyframe_points:
                k.interpolation = "LINEAR"
    sc.frame_set(1)

    world = bpy.data.worlds.new("space")
    sc.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    path = world.node_tree.nodes.new("ShaderNodeLightPath")         # navy behind, soft blue light on the planet
    mix = world.node_tree.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs[6].default_value, mix.inputs[7].default_value = lin("#8fa6d8"), lin("#141a33")
    world.node_tree.links.new(path.outputs["Is Camera Ray"], mix.inputs[0])
    world.node_tree.links.new(mix.outputs[2], bg.inputs["Color"])
    bg.inputs["Strength"].default_value = 1.0

    cam = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    cam.data.lens = 60
    arm = bpy.data.objects.new("camera_arm", None)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy, sun.data.angle = 2.9, 0.05
    sun.data.color = (1.0, 0.96, 0.88)
    for o in (cam, arm, sun):
        colls["camera and light"].objects.link(o)
    arm.empty_display_size = 0.01
    cam.parent = sun.parent = arm           # the light stays at the camera's top left
    cam.location = (0, -5.4, 0)
    cam.rotation_euler = (math.pi / 2, 0, 0)
    sun.rotation_euler = Vector((0.55, 0.62, -0.62)).to_track_quat("-Z", "Y").to_euler()
    arm.rotation_euler = (math.radians(-24), 0, 0)
    sc.camera = cam
    sc.render.resolution_x = sc.render.resolution_y = 1000

    for screen in bpy.data.screens:         # opens on the planet, in colour
        for area in screen.areas:
            if area.type == "VIEW_3D":
                sp = area.spaces.active
                sp.shading.type = "MATERIAL"    # Blender reopens a RENDERED view as grey SOLID
                sp.shading.use_scene_lights = sp.shading.use_scene_world = True
                sp.overlay.show_overlays = False
                sp.region_3d.view_distance = 4.2
                sp.region_3d.view_location = (0, 0, 0)
                sp.region_3d.view_perspective = "PERSP"
    sc.render.filepath = "//"
    bpy.context.preferences.filepaths.save_version = 0
    forget_paths()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "kc_ember_world.blend"), compress=True)
    print("CHECK objects", len(bpy.data.objects), "faces", sum(len(m.polygons) for m in bpy.data.meshes))

    if ARGS:
        sc.render.resolution_x = sc.render.resolution_y = 620
        views = [("front", -24, 0), ("east", -24, 90), ("back", -24, 180), ("west", -24, 270), ("top", -89.9, 0), ("bottom", 60, 0)]
        for name, tilt, turn in views if len(ARGS) < 2 else [v for v in views if v[0] in ARGS[1:]]:
            arm.rotation_euler = (math.radians(tilt), 0, math.radians(turn))
            sc.render.filepath = os.path.join(ARGS[0], name + ".png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
