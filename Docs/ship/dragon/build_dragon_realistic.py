"""Kng Chak dragon ship, realistic look test (#80): builds kc_dragon_realistic.blend and previews.

    blender -b --factory-startup -P Docs/ship/dragon/build_dragon_realistic.py

Add `-- poses`, `-- cruise`, `-- tail`, `-- dash` or `-- phone` to render only that preview, or `-- model`
to save only the model.

Takes the rig and animation from kc_dragon.blend (run build_dragon.py first) and gives it a smooth
body, scales, leather wings and real lighting. There is no engine: the tail chars, cracks with
embers and melts into the cel flame.
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "kc_dragon.blend"))
sc = bpy.context.scene
rig = bpy.data.objects["kc_dragon_rig"]
ship, preview = bpy.data.collections["kc_dragon"], bpy.data.collections["preview_only"]
DASH, ROLL_END = (sc.timeline_markers[n].frame for n in ("dash", "dash_end"))
for ob in list(bpy.data.objects):
    if ob.type == "MESH":
        bpy.data.objects.remove(ob)
for m in list(bpy.data.materials):
    bpy.data.materials.remove(m)

SHOULDER, ELBOW, WRIST = (0.28, 0.25), (0.83, 0.55), (1.23, 0.75)
TIPS = ((2.18, 0.35), (1.73, -0.35), (1.08, -0.60))
ROOT_BACK = (0.20, -0.55)
HORN = (0.13, 1.16)


# ── Node helpers ──────────────────────────────────────────────────────────────
def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return (*[x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c], 1)


class Nodes:
    def __init__(self, name):
        self.mat = bpy.data.materials.new(name)
        self.mat.use_nodes = True
        self.nt = self.mat.node_tree
        self.nt.nodes.clear()

    def new(self, kind, inputs=None, **props):
        n = self.nt.nodes.new("ShaderNode" + kind)
        for k, v in props.items():
            setattr(n, k, v)
        for k, v in (inputs or {}).items():
            self.put(n.inputs[k], v)
        return n

    def put(self, sock, v):
        if isinstance(v, bpy.types.NodeSocket):
            self.nt.links.new(v, sock)
        else:
            sock.default_value = v

    def math(self, op, a, b=0.0, c=0.0, clamp=False):
        return self.new("Math", {0: a, 1: b, 2: c}, operation=op, use_clamp=clamp).outputs[0]

    def smooth(self, v, lo, hi, a=0.0, b=1.0):
        return self.new("MapRange", {"Value": v, "From Min": lo, "From Max": hi, "To Min": a, "To Max": b},
                        interpolation_type="SMOOTHSTEP").outputs["Result"]

    def mix(self, f, a, b):
        n = self.new("Mix", data_type="RGBA")
        for i, v in ((0, f), (6, a), (7, b)):
            self.put(n.inputs[i], v)
        return n.outputs[2]

    def ramp(self, f, stops):
        n = self.new("ValToRGB", {"Fac": f})
        r = n.color_ramp
        while len(r.elements) < len(stops):
            r.elements.new(0.5)
        for e, (p, c) in zip(r.elements, stops):
            e.position, e.color = p, c
        return n.outputs["Color"]

    def rest(self, scale=(1, 1, 1)):
        """Rest-pose position, so textures stick to the skin while it bends."""
        a = self.new("Attribute", attribute_name="rest")
        return self.new("Mapping", {"Vector": a.outputs["Vector"], "Scale": scale}).outputs[0]

    def value(self, name):
        return self.new("Attribute", attribute_name=name).outputs["Fac"]

    def out(self, shader):
        self.new("OutputMaterial", {"Surface": shader})
        return self.mat


def skin():
    n = Nodes("kc_skin")
    burn, belly, back = n.value("burn"), n.value("belly"), n.value("back")
    co = n.rest((1, 0.62, 1))
    edge = n.new("TexVoronoi", {"Vector": co, "Scale": 36.0, "Randomness": 0.8}, feature="DISTANCE_TO_EDGE").outputs[0]
    cell = n.new("TexVoronoi", {"Vector": co, "Scale": 36.0, "Randomness": 0.8})
    tint = n.new("SeparateColor", {"Color": cell.outputs["Color"]}).outputs[0]
    blotch = n.new("TexNoise", {"Vector": n.rest(), "Scale": 3.0, "Detail": 5.0}).outputs[0]
    y = n.new("SeparateXYZ", {"Vector": n.rest()}).outputs[1]
    band = n.math("PINGPONG", n.math("MULTIPLY", y, 11.0), 0.5)     # broad belly plates
    scale_h = n.smooth(edge, 0.0, 0.30)
    plate_h = n.smooth(band, 0.02, 0.16)
    is_belly = n.smooth(belly, 0.35, 0.6)

    side = n.mix(n.smooth(blotch, 0.35, 0.65), lin("#b4c2d4"), lin("#f4f7fb"))
    top = n.mix(n.smooth(blotch, 0.35, 0.65), lin("#4d669c"), lin("#a3b7d6"))
    col = n.mix(n.math("MULTIPLY", n.smooth(back, 0.45, 0.95), 0.8), side, top)
    col = n.mix(n.math("MULTIPLY", tint, 0.22), col, lin("#2a3a60"))
    col = n.mix(n.math("MULTIPLY", n.math("SUBTRACT", 1.0, scale_h), 0.42), col, lin("#1c2740"))
    under = n.mix(plate_h, lin("#6b2c10"), lin("#f0a040"))
    col = n.mix(is_belly, col, under)
    col = n.mix(n.smooth(burn, 0.05, 0.55), col, lin("#17110f"))    # char

    ash = n.smooth(burn, 0.5, 0.85)      # the tip only glows: no light or shine on it, so it melts into the flame
    col = n.mix(ash, col, (0, 0, 0, 1))

    height = n.new("Mix", {0: is_belly, 2: scale_h, 3: plate_h}, data_type="FLOAT").outputs[0]
    bump = n.new("Bump", {"Height": height, "Strength": 0.5, "Distance": 0.008}).outputs[0]

    # embers: cracks between the scales first, then the whole tip
    crack = n.math("MULTIPLY", n.smooth(edge, 0.16, 0.0), n.smooth(burn, 0.10, 0.75))
    flick = n.smooth(blotch, 0.3, 0.6, 0.45, 1.0)
    tip = n.smooth(burn, 0.55, 1.0)
    hot = n.math("ADD", n.math("MULTIPLY", crack, flick), tip, clamp=True)
    glow = n.ramp(hot, ((0, (0, 0, 0, 1)), (0.35, lin("#c0260f")), (0.7, lin("#ff5a1f")), (1, lin("#ffb347"))))
    global BOOSTING
    BOOSTING = n.new("Value", name="boosting").outputs[0]
    glow = n.mix(BOOSTING, glow, n.ramp(hot, (
        (0, (0, 0, 0, 1)), (0.35, lin("#ff8a20")), (0.7, lin("#ffe08a")), (1, (1, 1, 1, 1)))))
    power = n.smooth(hot, 0.0, 0.5)
    return n.out(n.new("BsdfPrincipled", {
        "Base Color": col, "Normal": bump, "Metallic": 0.15,
        "Specular IOR Level": n.math("MULTIPLY", n.math("SUBTRACT", 1.0, ash), 0.5),
        "Roughness": n.smooth(tint, 0.0, 1.0, 0.42, 0.62),
        "Emission Color": glow, "Emission Strength": power}).outputs[0])


def leather():
    n = Nodes("kc_wing_leather")
    bone = n.value("near_bone")     # 1 on a finger bone, 0 mid-membrane
    warp = n.new("TexNoise", {"Vector": n.rest(), "Scale": 4.0, "Detail": 3.0})
    co = n.new("VectorMath", {0: n.rest(), 1: n.new("VectorMath", {0: warp.outputs["Color"], "Scale": 0.18},
                                                      operation="SCALE").outputs[0]}, operation="ADD").outputs[0]
    veins = n.smooth(n.new("TexVoronoi", {"Vector": co, "Scale": 7.0}, feature="DISTANCE_TO_EDGE").outputs[0], 0.09, 0.0)
    fine = n.new("TexNoise", {"Vector": n.rest(), "Scale": 26.0, "Detail": 6.0}).outputs[0]
    col = n.mix(bone, lin("#5d86d6"), lin("#2c4078"))
    col = n.mix(n.math("MULTIPLY", n.smooth(warp.outputs[0], 0.4, 0.7), 0.5), col, lin("#6a4c8c"))
    col = n.mix(n.math("MULTIPLY", veins, 0.22), col, lin("#1c2444"))
    height = n.math("ADD", n.math("MULTIPLY", veins, 0.22), n.math("MULTIPLY", fine, 0.6))
    bump = n.new("Bump", {"Height": height, "Strength": 0.5, "Distance": 0.012}).outputs[0]
    solid = n.new("BsdfPrincipled", {"Base Color": col, "Roughness": 0.5, "Normal": bump}).outputs[0]
    thin = n.new("BsdfTranslucent", {"Color": col, "Normal": bump}).outputs[0]
    return n.out(n.new("MixShader", {0: 0.3, 1: solid, 2: thin}).outputs[0])


def horn_mat():
    n = Nodes("kc_horn")
    t = n.value("along")
    ring = n.math("PINGPONG", n.math("MULTIPLY", t, 14.0), 0.5)
    noise = n.new("TexNoise", {"Vector": n.rest((1, 0.3, 1)), "Scale": 30.0, "Detail": 4.0}).outputs[0]
    col = n.ramp(t, ((0, lin("#3a2f2c")), (0.45, lin("#b89a78")), (1, lin("#fff0d0"))))
    col = n.mix(n.math("MULTIPLY", noise, 0.45), col, lin("#2a201d"))
    bump = n.new("Bump", {"Height": n.math("ADD", n.smooth(ring, 0, 0.3), noise), "Strength": 0.5, "Distance": 0.01}).outputs[0]
    return n.out(n.new("BsdfPrincipled", {"Base Color": col, "Roughness": 0.35, "Normal": bump}).outputs[0])


def fin_mat():
    """Spine fins: the heat colour, tinted per state in game."""
    n = Nodes("kc_heat_fins")
    t = n.value("along")
    col = n.ramp(t, ((0, lin("#3a1a12")), (0.5, lin("#d9651f")), (1, lin("#ffc46a"))))
    return n.out(n.new("BsdfPrincipled", {"Base Color": col, "Roughness": 0.4, "Emission Color": lin("#ff7a20"),
                                          "Emission Strength": n.math("MULTIPLY", t, 0.8)}).outputs[0])


def plain(name, colour, rough, glow=0.0):
    n = Nodes(name)
    return n.out(n.new("BsdfPrincipled", {"Base Color": lin(colour), "Roughness": rough,
                                          "Emission Color": lin(colour), "Emission Strength": glow}).outputs[0])


M = {"skin": skin(), "leather": leather(), "horn": horn_mat(), "fin": fin_mat(),
     "eye": plain("kc_eyes", "#4fd8e8", 0.1, 1.1), "dark": plain("kc_dark", "#08090d", 0.4)}


# ── Mesh builder ──────────────────────────────────────────────────────────────
class Part:
    def __init__(self, name):
        self.name, self.v, self.w, self.f, self.m, self.mats = name, [], [], [], [], []
        self.attrs = {}

    def vert(self, co, w, **attrs):
        self.v.append(tuple(co))
        self.w.append(w if isinstance(w, dict) else {w: 1.0})
        for k, a in attrs.items():
            self.attrs.setdefault(k, {})[len(self.v) - 1] = a
        return len(self.v) - 1

    def face(self, ids, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        self.f.append(tuple(ids))
        self.m.append(self.mats.index(mat))

    def tube(self, rings, mat):
        """Skins a list of vertex rings and closes both ends."""
        n = len(rings[0])
        for a, b in zip(rings, rings[1:]):
            for i in range(n):
                self.face((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]), mat)
        self.face(rings[0][::-1], mat)
        self.face(rings[-1], mat)

    def limb(self, pts, radii, bone, mat, segs=10):
        """A round tapering limb along a smooth curve. bone: a name, or a function of 0..1."""
        pts = [Vector(p) for p in pts]
        ts = np.linspace(0, 1, 7 * (len(pts) - 1) + 1)
        knots = np.linspace(0, 1, len(pts))
        curve = [Vector(spline(knots, [p[k] for p in pts], t) for k in range(3)) for t in ts]
        rings = []
        for i, (t, c) in enumerate(zip(ts, curve)):
            d = (curve[min(i + 1, len(ts) - 1)] - curve[max(i - 1, 0)]).normalized()
            side = d.cross(Vector((0, 0, 1))).normalized()
            up = side.cross(d)
            r = max(0.004, spline(knots, radii, t))
            rings.append([self.vert(c + (side * math.cos(a) + up * math.sin(a)) * r,
                                    bone(t) if callable(bone) else bone, along=float(t))
                          for a in np.linspace(0, 2 * math.pi, segs, endpoint=False)])
        self.tube(rings, mat)

    def ball(self, c, size, bone, mat):
        rings = [[self.vert((c[0] + size[0] * math.sin(p) * math.cos(a), c[1] + size[1] * math.cos(p),
                             c[2] + size[2] * math.sin(p) * math.sin(a)), bone)
                  for a in np.linspace(0, 2 * math.pi, 12, endpoint=False)] for p in np.linspace(0.05, math.pi - 0.05, 9)]
        self.tube(rings, mat)

    def build(self, recalc=True):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.v, [], self.f)
        for k in self.mats:
            me.materials.append(M[k])
        me.polygons.foreach_set("material_index", self.m)
        me.polygons.foreach_set("use_smooth", [True] * len(self.f))
        at = me.attributes.new("rest", "FLOAT_VECTOR", "POINT")
        at.data.foreach_set("vector", np.array(self.v, "f").ravel())
        for k, vals in self.attrs.items():
            at = me.attributes.new(k, "FLOAT", "POINT")
            at.data.foreach_set("value", [vals.get(i, 0.0) for i in range(len(self.v))])
        if recalc:
            bm = bmesh.new()
            bm.from_mesh(me)
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            bm.to_mesh(me)
            bm.free()
        ob = bpy.data.objects.new(self.name, me)
        ship.objects.link(ob)
        ob.parent = rig
        groups = {}
        for i, w in enumerate(self.w):
            for b, amount in w.items():
                if amount > 0:
                    if b not in groups:
                        groups[b] = ob.vertex_groups.new(name=b)
                    groups[b].add([i], amount, "REPLACE")
        ob.modifiers.new("rig", "ARMATURE").object = rig
        return ob


def spline(xs, ys, x):
    """Monotone cubic through the points: smooth, with no bulges between them."""
    xs, ys = np.asarray(xs, float), np.asarray(ys, float)
    if x <= xs[0]:
        return float(ys[0])
    if x >= xs[-1]:
        return float(ys[-1])
    d = np.diff(ys) / np.diff(xs)
    m = np.concatenate(([d[0]], np.where(d[:-1] * d[1:] > 0, 2 * d[:-1] * d[1:] / (d[:-1] + d[1:] + 1e-12), 0), [d[-1]]))
    i = int(np.searchsorted(xs, x) - 1)
    h = xs[i + 1] - xs[i]
    t = (x - xs[i]) / h
    return float((1 + 2 * t) * (1 - t) ** 2 * ys[i] + t * (1 - t) ** 2 * h * m[i]
                 + t * t * (3 - 2 * t) * ys[i + 1] + t * t * (t - 1) * h * m[i + 1])


def step(x, a, b):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# ── Body: one skin from the snout to the tail tip ─────────────────────────────
TAIL_END = -2.15
PROFILE = np.array([  # y, half width, height above the middle, depth below
    (TAIL_END, 0.006, 0.006, 0.006), (-1.90, 0.030, 0.030, 0.028), (-1.58, 0.062, 0.060, 0.055),
    (-1.26, 0.092, 0.085, 0.078), (-0.94, 0.125, 0.112, 0.10), (-0.62, 0.172, 0.15, 0.135), (-0.30, 0.250, 0.20, 0.18),
    (0.02, 0.305, 0.235, 0.22), (0.28, 0.325, 0.25, 0.23), (0.50, 0.245, 0.215, 0.19), (0.72, 0.160, 0.165, 0.14),
    (0.94, 0.150, 0.150, 0.125), (1.08, 0.215, 0.165, 0.13), (1.20, 0.232, 0.178, 0.135), (1.34, 0.172, 0.150, 0.12),
    (1.48, 0.128, 0.108, 0.10), (1.62, 0.122, 0.098, 0.09), (1.70, 0.112, 0.092, 0.08), (1.76, 0.070, 0.060, 0.05),
    (1.78, 0.012, 0.012, 0.012)])


def spine_weights(y):
    """Blends each joint of the spine over a short stretch."""
    chain = (("tail3", -1.26, 0.14), ("tail2", -0.94, 0.15), ("tail1", -0.62, 0.15), ("hips", 0, 0.35),
             ("chest", 0.55, 0.2), ("neck", 0.98, 0.1), ("head", None, 0))
    w, left = {}, 1.0
    for bone, end, soft in chain:
        k = 1 - step(y, end - soft, end + soft) if end is not None else 1.0
        w[bone] = left * k
        left *= 1 - k
    return w


body = Part("kc_dragon_body")
rings = []
for y in np.concatenate((np.linspace(TAIL_END, 0.9, 110), np.linspace(0.92, 1.78, 50))):
    hw, up, down = (spline(PROFILE[:, 0], PROFILE[:, k], y) for k in (1, 2, 3))
    ring = []
    for a in np.linspace(0, 2 * math.pi, 36, endpoint=False):
        c, s = math.cos(a), math.sin(a)
        c = math.copysign(abs(c) ** 0.9, c)
        # muscle over the shoulders and hips
        r = 1 + 0.05 * math.sin(y * 9) * max(0, s) * abs(c) * step(y, -0.7, -0.2) * (1 - step(y, 0.5, 0.8))
        ring.append(body.vert((c * hw * r, y, s * (up if s > 0 else down) * r), spine_weights(y),
                              burn=1 - step(y, -2.05, -0.60), belly=max(0.0, -s) * (1 - step(y, 1.0, 1.15)), back=max(0.0, s)))
    rings.append(ring)
body.tube(rings, "skin")
body.build()

# ── Head details ──────────────────────────────────────────────────────────────
head = Part("kc_dragon_head")
horns = Part("kc_dragon_horns")
for s, side in ((1, "R"), (-1, "L")):
    head.limb([(s * 0.075, 1.47, 0.105), (s * 0.125, 1.31, 0.165), (s * 0.18, 1.12, 0.165), (s * 0.15, 0.97, 0.13)],
              [0.016, 0.030, 0.045, 0.01], "head", "skin")                                          # brow
    head.ball((s * 0.182, 1.285, 0.132), (0.040, 0.066, 0.040), "head", "eye")
    head.ball((s * 0.203, 1.297, 0.161), (0.008, 0.044, 0.011), "head", "dark")                       # slit pupil
    head.ball((s * 0.062, 1.68, 0.078), (0.018, 0.032, 0.014), "head", "dark")                        # nostril
    for y, x, size in ((1.10, 0.20, 0.24), (1.00, 0.155, 0.19), (1.21, 0.22, 0.15)):                  # cheek spikes
        head.limb([(s * x, y, -0.01), (s * (x + size * 0.55), y - size * 0.45, 0.0), (s * (x + size * 0.75), y - size, 0.01)],
                  [0.034, 0.020, 0.002], "head", "horn", 8)
    # Horns: short and swept back, the same in cruise and in the dash
    horns.limb([(s * HORN[0], HORN[1], 0.15), (s * 0.235, 1.02, 0.19), (s * 0.315, 0.87, 0.20), (s * 0.36, 0.70, 0.18)],
               [0.054, 0.050, 0.034, 0.003], f"horn.{side}", "horn", 12)
head.build()
horns.build()

# ── Spine fins, shrinking until they vanish into the burning tail ─────────────
fins = Part("kc_dragon_spine_mask")
for i, y in enumerate(np.arange(0.82, -1.45, -0.135)):
    top = spline(PROFILE[:, 0], PROFILE[:, 2], y)
    size = 0.175 * step(y, -1.75, -0.2) * (1 - 0.55 * step(y, 0.2, 0.9))
    grid = []
    for t in np.linspace(0, 1, 6):       # a thin curved blade, leaning back
        length, thick = size * 0.75 * (1 - t) ** 0.8, 0.026 * (1 - t) + 0.001
        cy, z = y - size * 0.75 * t ** 1.4, top - 0.02 + size * t
        grid.append([fins.vert((thick * math.cos(a), cy + length * math.sin(a), z), spine_weights(y), along=float(t))
                     for a in np.linspace(0, 2 * math.pi, 10, endpoint=False)])
    fins.tube(grid, "fin")
fins.build()


# ── Wings ─────────────────────────────────────────────────────────────────────
def seg_dist(p, a, b):
    p, a, b = Vector(p), Vector(a), Vector(b)
    t = max(0, min(1, (p - a).dot(b - a) / (b - a).length_squared))
    return (p - a - (b - a) * t).length


BONE_LINES = [(SHOULDER, ELBOW), (ELBOW, WRIST)] + [(WRIST, t) for t in TIPS]
for s, side in ((1, "R"), (-1, "L")):
    wing = Part(f"kc_dragon_wing_{side.lower()}")
    A, F, F1, F2, F3 = (f"{b}.{side}" for b in ("arm", "fore", "f1", "f2", "f3"))

    def mem(p, w):
        d = min(seg_dist(p, a, b) for a, b in BONE_LINES)
        sag = 0.09 * (1 - math.exp(-(d / 0.11) ** 2))      # hangs between the fingers
        return wing.vert((s * p[0], p[1], 0.06 - sag), w, near_bone=math.exp(-(d / 0.05) ** 2))

    def panel(corner_a, corner_b, apex_a, apex_b, w_a, w_b, wa_a, wa_b, pull, nu=22, nv=20):
        """Membrane sheet from an apex edge to a scalloped free edge."""
        rows = []
        for j in range(nv + 1):
            v = j / nv
            row = []
            for i in range(nu + 1):
                u = i / nu
                far = Vector(corner_a).lerp(Vector(corner_b), u)
                near = Vector(apex_a).lerp(Vector(apex_b), u)
                p = near.lerp(far, v * (1 - pull * 4 * u * (1 - u)))
                w = {}
                for bone, amount in ((wa_a, (1 - u) * (1 - v)), (wa_b, u * (1 - v)), (w_a, (1 - u) * v), (w_b, u * v)):
                    w[bone] = w.get(bone, 0) + amount
                row.append(mem(p, w))
            rows.append(row)
        for r0, r1 in zip(rows, rows[1:]):
            for i in range(nu):
                wing.face((r0[i], r0[i + 1], r1[i + 1], r1[i]), "leather")

    panel(TIPS[0], TIPS[1], WRIST, WRIST, F1, F2, F, F, 0.27)
    panel(TIPS[1], TIPS[2], WRIST, WRIST, F2, F3, F, F, 0.27)
    panel(TIPS[2], ROOT_BACK, WRIST, ELBOW, F3, "hips", F, A, 0.20)
    # between the arm and the flank
    panel(ROOT_BACK, SHOULDER, ELBOW, ELBOW, "hips", "chest", A, A, 0.0, 10, 14)

    P = lambda p, z=0.075: (s * p[0], p[1], z)
    mid = lambda a, b, dx, dy: ((a[0] + b[0]) / 2 + dx, (a[1] + b[1]) / 2 + dy)
    wing.limb([P((0.16, 0.16), 0.08), P(mid(SHOULDER, ELBOW, 0, 0.03), 0.1), P(ELBOW)], [0.115, 0.088, 0.055],
              lambda t: {"chest": 1 - step(t, 0.05, 0.4), A: step(t, 0.05, 0.4)}, "skin", 14)
    wing.limb([P(ELBOW), P(mid(ELBOW, WRIST, 0, 0.02)), P(WRIST)], [0.056, 0.052, 0.040], F, "skin", 12)
    wing.ball(P(ELBOW), (0.060, 0.060, 0.055), A, "skin")
    wing.ball(P(WRIST), (0.050, 0.050, 0.048), F, "skin")
    for tip, bone, r in zip(TIPS, (F1, F2, F3), (0.034, 0.030, 0.030)):
        wing.limb([P(WRIST), P(mid(WRIST, tip, 0.03, 0.03)), P(tip, 0.06)], [r, r * 0.72, 0.004], bone, "skin", 8)
    wing.limb([P(WRIST), P((1.27, 0.90), 0.10), P((1.36, 1.01), 0.07)], [0.034, 0.024, 0.002], F, "horn", 8)
    wing.build(recalc=False)


# ── Flame: the cel flame from ../source/build_ship.py, growing out of the burning tail ─────
SRC = os.path.join(HERE, "..", "source", "build_ship.py")
with open(SRC) as f:
    text = f.read().rstrip()
assert text.endswith("\nmain()")
S = {"__file__": SRC, "__name__": "ship_lib"}
exec(compile(text[:-len("main()")], SRC, "exec"), S)

HOLD = 3                              # frames per drawing, like hand-drawn fire
BANDS = ((1.0, 1.12), (0.80, 1.34), (0.52, 1.56))   # edge, mid, core: share of the reach, where it leaves the tail


def flame(name, reach, heat, seeds, first, last):
    """Cycles a few drawings of the same flame between two frames."""
    drawings = []
    for i, seed in enumerate(seeds):
        ob = S["make_flame"](f"{name}_{i}", reach, heat, seed)
        me = ob.data
        band = {v: p.material_index for p in me.polygons for v in p.vertices}
        near = S["GRILLE_Y"]
        for v in me.vertices:
            k = band.get(v.index, 0)
            if k >= len(BANDS):
                continue                  # loose embers stay where they are
            share, start = BANDS[k]
            far = reach * share
            y = start + (-v.co.y - near) * (far - start) / (far - near)
            v.co.y = -y
            v.co.x *= 0.26 + 0.74 * step(y, start, start + 2.8)   # starts hidden under the tail
            edge = y * math.tan(math.radians(S["CONE_DEG"] / 2))
            v.co.x = max(-edge, min(edge, v.co.x))                # never wider than the push cone
        preview.objects.link(ob)
        ob.parent = rig
        drawings.append(ob)
    light = bpy.data.lights.new(name + "_light", "POINT")
    light.color, light.energy, light.shadow_soft_size = (1.0, 0.42, 0.12), 14 if reach < 11 else 26, 0.4
    lo = bpy.data.objects.new(name + "_light", light)
    lo.location = (0, -2.3, 0.5)
    preview.objects.link(lo)
    lo.parent = rig

    def show(ob, on, frame):
        ob.hide_viewport = ob.hide_render = not on
        ob.keyframe_insert("hide_viewport", frame=frame)
        ob.keyframe_insert("hide_render", frame=frame)

    for a, b in zip(first, last):
        show(lo, True, a)
        show(lo, False, b)
        for n, f in enumerate(range(a, b, HOLD)):
            for i, ob in enumerate(drawings):
                show(ob, i == n % len(drawings), f)
        for ob in drawings:
            show(ob, False, b)
    if first[0] > 1:
        for ob in (*drawings, lo):
            show(ob, False, 1)


END = sc.frame_end + 1
flame("flame_preview_cruise", 10.0, S["HEAT_SOFT"], (3, 11, 24, 37), (1, ROLL_END), (DASH, END))
flame("flame_preview_boost", 12.0, S["HEAT_BOOST"], (5, 14, 27, 41), (DASH,), (ROLL_END,))
# the tail tip takes the colour of the flame's core, so there is no edge between them
for f, v in ((1, 0.0), (DASH, 1.0), (ROLL_END, 0.0)):
    BOOSTING.default_value = v
    BOOSTING.keyframe_insert("default_value", frame=f)
for layer in M["skin"].node_tree.animation_data.action.layers:
    for strip in layer.strips:
        for bag in strip.channelbags:
            for fc in bag.fcurves:
                for kp in fc.keyframe_points:
                    kp.interpolation = "CONSTANT"


# ── Lighting: a warm key from the top left (art guide), a cool rim from below right ───────
def sun(name, direction, colour, power, shadow):
    d = bpy.data.lights.new(name, "SUN")
    d.color, d.energy, d.use_shadow, d.angle = colour, power, shadow, 0.05
    ob = bpy.data.objects.new(name, d)
    ob.rotation_euler = Vector(direction).to_track_quat("Z", "Y").to_euler()
    preview.objects.link(ob)


sun("key", (-0.7, 0.6, 1.0), (1.0, 0.95, 0.87), 4.2, True)
sun("rim", (0.9, -0.5, 0.25), (0.45, 0.68, 1.0), 2.2, False)
sc.view_settings.view_transform = "Standard"

top, angle = bpy.data.objects["cam_top"], bpy.data.objects["cam_angle"]
top.data.ortho_scale = 5.6
sc.camera = top
sc.frame_set(1)
bpy.context.preferences.filepaths.save_version = 0
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if not ONLY or "model" in ONLY:
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "kc_dragon_realistic.blend"))


# ── Previews ──────────────────────────────────────────────────────────────────
def shot(cam, frame, res, scale=5.6, y=None):
    keep = cam.location.y
    if y is not None:
        cam.location.y = y
    cam.data.ortho_scale, sc.camera = scale, cam
    sc.frame_set(frame)
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.filepath = path = os.path.join(bpy.app.tempdir, "shot.png")
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path)
    a = np.array(im.pixels[:], "f").reshape(res, res, 4)
    bpy.data.images.remove(im)
    cam.location.y = keep
    return a


def save(name, rows):
    a = np.concatenate([np.concatenate(r, axis=1) for r in reversed(rows)], axis=0)
    im = bpy.data.images.new(name, a.shape[1], a.shape[0])
    im.pixels = a.ravel()
    im.filepath_raw, im.file_format = os.path.join(HERE, name), "PNG"
    im.save()


PREVIEWS = {
    "poses": lambda: [[shot(top, 7, 640), shot(top, ROLL_END - 1, 640)], [shot(angle, 7, 640), shot(angle, DASH + 5, 640)]],
    "cruise": lambda: [[shot(top, f, 300, 4.8, 0) for f in range(1, DASH, 7)]],
    "tail": lambda: [[shot(top, 7, 640, 2.6, -1.7), shot(top, 7, 640, 14, -4.6)]],
    "dash": lambda: [[shot(top, f, 300) for f in (DASH, DASH + 2, DASH + 4, DASH + 7, DASH + 10, DASH + 13, DASH + 20)]],
    "phone": lambda: [[shot(top, f, 154, 10) for f in (1, 7, 19, DASH + 4, ROLL_END)]],
}
for name, frames in PREVIEWS.items():
    if not ONLY or name in ONLY:
        save(f"preview_real_{name}.png", frames())
print("REAL OK", ONLY)
