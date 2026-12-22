"""Kng Chak dragon ship, rough concept (#80): builds kc_dragon.blend and previews.

    blender -b --factory-startup -P Docs/ship/dragon/build_dragon.py

Units are Unity units. Nose points +Y, the ship's centre is the origin.
Every bone rests along +Y, so pose angles are plain X/Y/Z turns of the ship.
Materials and the preview flame come from ../source/build_ship.py.
"""
import math
import os

import bpy
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "..", "source", "build_ship.py")
with open(SRC) as f:
    text = f.read()
assert text.rstrip().endswith("\nmain()")
S = {"__file__": SRC, "__name__": "ship_lib"}
exec(compile(text.rstrip()[:-len("main()")], SRC, "exec"), S)
NOZZLE_Y = 1.78

# Frames at 30 fps. Boost is 0.45 s (ShipConfig).
FPS = 30
FLAP = 24
DASH = 1 + FLAP * 2        # boost starts
FOLDED = DASH + 3
ROLL_END = DASH + 14       # boost ends
OPEN = DASH + 23
END = OPEN + 9

# Right wing: rest points (x, y)
SHOULDER, ELBOW, WRIST = (0.28, 0.25), (0.83, 0.55), (1.23, 0.75)
TIPS = ((2.18, 0.35), (1.73, -0.35), (1.08, -0.60))
ROOT_BACK = (0.22, -0.50)
FOLD = {"arm": -107, "fore": 160, "f1": -108, "f2": -76, "f3": -58}
HORN = (0.13, 1.16)

sc = S["reset"]()
toon = S["toon"]
M = {
    "hull": toon("kc_hull", S["HULL"], t_base=0.62),
    "navy": toon("kc_plating", S["NAVY"], t_base=0.62),
    "mem_a": toon("kc_membrane_a", ("#4a66a8", "#4a66a8", "#34497f")),
    "mem_b": toon("kc_membrane_b", ("#3d5693", "#3d5693", "#2b3d6e")),
    "heat": toon("kc_heat_mask", S["STRIPE"], t_base=0.4),
    "iron": toon("kc_nozzle", S["IRON"], t_base=0.4),
    "glass": toon("kc_eyes", ("#4fd8e8", "#4fd8e8", "#2a8fa0"), t_base=0.2),
}

# ── Rig ───────────────────────────────────────────────────────────────────────
BONES = [("root", None, (0, 0, 0)), ("body", "root", (0, 0, 0)),
         ("chest", "body", (0, 0, 0)), ("neck", "chest", (0, 0.55, 0)), ("head", "neck", (0, 0.98, 0)),
         ("hips", "body", (0, 0, 0)), ("tail1", "hips", (0, -0.62, 0)), ("tail2", "tail1", (0, -0.94, 0)),
         ("tail3", "tail2", (0, -1.26, 0))]
for s, side in ((1, "R"), (-1, "L")):
    BONES += [(f"horn.{side}", "head", (s * HORN[0], HORN[1], 0.12)),
              (f"arm.{side}", "chest", (s * SHOULDER[0], SHOULDER[1], 0.08)),
              (f"fore.{side}", f"arm.{side}", (s * ELBOW[0], ELBOW[1], 0.08))]
    BONES += [(f"f{i}.{side}", f"fore.{side}", (s * WRIST[0], WRIST[1], 0.08)) for i in (1, 2, 3)]

arm_d = bpy.data.armatures.new("kc_dragon_rig")
rig = bpy.data.objects.new("kc_dragon_rig", arm_d)
ship = S["collection"]("kc_dragon")
preview = S["collection"]("preview_only")
ship.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
for name, parent, head in BONES:
    b = arm_d.edit_bones.new(name)
    b.head, b.tail = Vector(head), Vector(head) + Vector((0, 0.15, 0))
    b.roll = 0
    if parent:
        b.parent = arm_d.edit_bones[parent]
bpy.ops.object.mode_set(mode="OBJECT")
rig.hide_viewport = False
arm_d.display_type = "STICK"


class Part:
    """One skinned mesh object. Every vertex carries its bone weights."""

    def __init__(self, name):
        self.name, self.v, self.w, self.f, self.m, self.mats = name, [], [], [], [], []

    def vert(self, co, w):
        self.v.append(co)
        self.w.append(w if isinstance(w, dict) else {w: 1.0})
        return len(self.v) - 1

    def face(self, ids, mat):
        if mat not in self.mats:
            self.mats.append(mat)
        self.f.append(ids)
        self.m.append(self.mats.index(mat))

    def build(self):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(self.v, [], self.f)
        for k in self.mats:
            me.materials.append(M[k])
        for p, i in zip(me.polygons, self.m):
            p.material_index = i
        ob = bpy.data.objects.new(self.name, me)
        ship.objects.link(ob)
        ob.parent = rig
        for i, w in enumerate(self.w):
            for bone, amount in w.items():
                (ob.vertex_groups.get(bone) or ob.vertex_groups.new(name=bone)).add([i], amount, "REPLACE")
        ob.modifiers.new("rig", "ARMATURE").object = rig
        return ob


# Cross-section, clockwise seen from the tail; the last side is the belly
RING = ((-0.35, 1), (0.35, 1), (0.8, 0.6), (1, 0), (0.7, -0.6), (0.3, -0.85), (-0.3, -0.85), (-0.7, -0.6), (-1, 0), (-0.8, 0.6))
BELLY = 5


def tube(part, rows, mat, belly=None):
    """rows: (y, half width, height, bone weights[, z]) from back to front."""
    rings = []
    for y, hw, h, w, *z in rows:
        rings.append([part.vert((x * hw, y, zz * h + (z[0] if z else 0)), w) for x, zz in RING])
    n = len(RING)
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            part.face((a[i], a[j], b[j], b[i]), belly if belly and i == BELLY else mat)
    part.face(tuple(reversed(rings[0])), mat)
    part.face(tuple(rings[-1]), mat)


def blade(part, a, b, width, z, bone, mat, tip=0.0, rise=0.05):
    """A tapering ridged strip from a to b, for wing fingers and horns."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    n = Vector((-d.y, d.x))
    ids = []
    for p, w in ((a, width), (b, tip)):
        ids.append([part.vert((*(p + n * w * k), z + r), bone) for k, r in ((-1, 0), (0, rise), (1, 0))])
    for i in (0, 1):
        part.face((ids[0][i], ids[1][i], ids[1][i + 1], ids[0][i + 1]), mat)
    part.face((ids[0][2], ids[1][2], ids[1][0], ids[0][0]), mat)


# ── Body, neck and tail ───────────────────────────────────────────────────────
mix = lambda a, b: {a: 0.5, b: 0.5}
body = Part("kc_dragon_body")
tube(body, [
    (-1.58, 0.075, 0.075, "tail3"), (-1.26, 0.095, 0.09, mix("tail2", "tail3")),
    (-0.94, 0.125, 0.11, mix("tail1", "tail2")), (-0.62, 0.18, 0.15, mix("hips", "tail1")),
    (-0.30, 0.28, 0.20, "hips"), (0.05, 0.34, 0.24, mix("hips", "chest")), (0.30, 0.35, 0.25, "chest"),
    (0.52, 0.24, 0.21, mix("chest", "neck")), (0.72, 0.16, 0.16, "neck"), (1.02, 0.15, 0.15, "head"),
], "hull", belly="heat")
body.build()

nozzle = Part("kc_dragon_nozzle")
tube(nozzle, [(-1.78, 0.17, 0.13, "tail3"), (-1.66, 0.15, 0.12, "tail3"), (-1.54, 0.09, 0.09, "tail3")], "iron")
for s in (1, -1):  # tail fins: a spade tip around the engine
    i = [nozzle.vert((s * x, y, 0.02), "tail3") for x, y in ((0.08, -1.42), (0.40, -1.74), (0.15, -1.68))]
    nozzle.face(i, "mem_a")
nozzle.build()

# Heat fins down the spine: greyscale mask tinted per heat in game
spine = Part("kc_dragon_spine_mask")
for y, size, z, bone in ((0.42, 0.10, 0.22, "chest"), (0.18, 0.13, 0.25, "chest"), (-0.10, 0.12, 0.23, "hips"),
                         (-0.38, 0.10, 0.19, "hips"), (-0.66, 0.08, 0.15, "tail1"), (-0.92, 0.065, 0.12, "tail1"),
                         (-1.16, 0.055, 0.10, "tail2")):
    front, r, l, back, top = (spine.vert(c, bone) for c in (
        (0, y + size, z), (size * 0.75, y - size * 0.4, z), (-size * 0.75, y - size * 0.4, z),
        (0, y - size * 1.1, z), (0, y - size * 0.5, z + size)))
    for f in ((front, top, r), (front, l, top), (r, top, back), (l, back, top)):
        spine.face(f, "heat")
spine.build()

# ── Head and horns ────────────────────────────────────────────────────────────
head = Part("kc_dragon_head")
tube(head, [(0.92, 0.17, 0.15, "head"), (1.08, 0.27, 0.19, "head"), (1.24, 0.25, 0.19, "head"),
            (1.42, 0.15, 0.13, "head"), (1.62, 0.13, 0.10, "head"), (1.74, 0.07, 0.06, "head")], "hull")
for s in (1, -1):
    eye = [head.vert((s * x, y, z), "head") for x, y, z in
           ((0.10, 1.38, 0.17), (0.22, 1.22, 0.19), (0.20, 1.12, 0.20), (0.11, 1.24, 0.21))]
    head.face(eye, "glass")
    cheek = [head.vert((s * x, y, 0.03), "head") for x, y in ((0.22, 1.20), (0.40, 0.92), (0.18, 1.00))]
    head.face(cheek, "navy")
head.build()

# Horns: short and swept back, the same in cruise and in the dash
horns = Part("kc_dragon_horns")
for s, side in ((1, "R"), (-1, "L")):
    p, q = Vector((s * HORN[0], HORN[1])), Vector((s * 0.36, 0.72))
    m = p.lerp(q, 0.5) + Vector((s * 0.03, 0.02))
    blade(horns, p, m, 0.075, 0.17, f"horn.{side}", "hull", tip=0.06)
    blade(horns, m, q, 0.06, 0.17, f"horn.{side}", "heat")
horns.build()

# ── Wings ─────────────────────────────────────────────────────────────────────
for s, side in ((1, "R"), (-1, "L")):
    wing = Part(f"kc_dragon_wing_{side.lower()}")
    X = lambda p: (s * p[0], p[1])
    z = 0.06
    w = wing.vert((*X(WRIST), z), f"fore.{side}")
    e = wing.vert((*X(ELBOW), z), f"arm.{side}")
    sh = wing.vert((*X(SHOULDER), z), "chest")
    rb = wing.vert((*X(ROOT_BACK), z), "hips")
    tips = [wing.vert((*X(t), z), f"f{i + 1}.{side}") for i, t in enumerate(TIPS)]
    W = Vector(WRIST)

    def scallop(a, b, wa, wb, pull):
        """Membrane edge between two fingers, pulled in towards the wrist."""
        out = []
        for t in (0.25, 0.5, 0.75):
            p = Vector(a).lerp(Vector(b), t)
            p = p.lerp(W, pull * 4 * t * (1 - t))
            out.append(wing.vert((*X(p), z), {wa: 1 - t, wb: t}))
        return out

    e1 = scallop(TIPS[0], TIPS[1], f"f1.{side}", f"f2.{side}", 0.26)
    e2 = scallop(TIPS[1], TIPS[2], f"f2.{side}", f"f3.{side}", 0.26)
    e3 = scallop(TIPS[2], ROOT_BACK, f"f3.{side}", "hips", 0.24)
    for ring, mat in (([tips[0], *e1, tips[1]], "mem_a"), ([tips[1], *e2, tips[2]], "mem_b")):
        for a, b in zip(ring, ring[1:]):
            wing.face((w, a, b), mat)
    inner = [w, tips[2], *e3, rb, sh]
    for a, b in zip(inner, inner[1:]):
        wing.face((e, a, b), "mem_a")
    for a, b, width, bone, tip in ((SHOULDER, ELBOW, 0.11, "arm", 0.075), (ELBOW, WRIST, 0.075, "fore", 0.06),
                                   (WRIST, TIPS[0], 0.055, "f1", 0), (WRIST, TIPS[1], 0.045, "f2", 0),
                                   (WRIST, TIPS[2], 0.045, "f3", 0)):
        blade(wing, X(a), X(b), width, z + 0.02, f"{bone}.{side}", "hull", tip=tip)
    blade(wing, X(WRIST), X((1.30, 1.02)), 0.05, z + 0.03, f"fore.{side}", "heat")  # wing claw
    wing.build()

# ── Animation ─────────────────────────────────────────────────────────────────
for pb in rig.pose.bones:
    pb.rotation_mode = "XYZ"


def key(bone, frame, x=0, y=0, z=0):
    pb = rig.pose.bones[bone]
    pb.rotation_euler = [math.radians(a) for a in (x, y, z)]
    pb.keyframe_insert("rotation_euler", frame=frame)


def wings(frame, fold, flap=0.0, stroke=0.0, hug=0.0, lag=0.0):
    """lag: how far the fingers trail behind the arm, in degrees."""
    for s, side in ((1, "R"), (-1, "L")):
        key(f"arm.{side}", frame, y=s * (hug - flap), z=s * (FOLD["arm"] * fold + stroke))
        key(f"fore.{side}", frame, y=-s * lag * 0.5, z=s * FOLD["fore"] * fold)
        for i, b in enumerate(("f1", "f2", "f3")):
            key(f"{b}.{side}", frame, y=-s * lag * (0.7 + 0.15 * i), z=s * FOLD[b] * fold)


# Joints from the middle out: (bone, its length to the next joint)
BACK = (("hips", 0.62), ("tail1", 0.32), ("tail2", 0.32))
FRONT = (("chest", 0.55), ("neck", 0.43))


def spine(frame, hip, mid, neck, head, face=0.0, pitch=0.0):
    """Bends the whole body. Each value is how far that joint sits off the centre line.

    The end of tail2 is always put back on the centre line and tail3 points straight back,
    so however the body moves, the flame never leaves the push cone.
    """
    last, x0 = 0.0, 0.0
    for (bone, length), x in zip(BACK, (hip, mid, 0.0)):
        a = math.degrees(math.asin((x - x0) / length))
        key(bone, frame, z=a - last)
        last, x0 = a, x
    key("tail3", frame, z=-last)
    last, x0 = 0.0, 0.0
    for (bone, length), x, lift in zip(FRONT, (neck, head), (pitch, -1.6 * pitch)):
        a = -math.degrees(math.asin((x - x0) / length))
        key(bone, frame, x=lift, z=a - last)
        last, x0 = a, x
    key("head", frame, x=0.6 * pitch, z=face - last)   # the head stays level and looks ahead


def flying(frame, beat):
    """beat counts wing beats. The body wave takes two beats, so the loop feels less mechanical."""
    a, slow = 2 * math.pi * beat, math.pi * beat
    # wings: tuck in a little on the way up, reach out on the way down; fingers trail the arm
    wings(frame, 0.13 * (0.5 + 0.5 * math.cos(a - 0.4)), flap=24 * math.sin(a), stroke=9 * math.cos(a),
          lag=17 * math.sin(a - 0.9))
    # one wave running from the head to the tail, growing on the way
    wave = lambda y, size: size * math.sin(slow + 1.5 * y)
    spine(frame, hip=wave(-0.62, 0.085), mid=wave(-0.94, 0.10), neck=wave(0.55, 0.055), head=wave(0.98, 0.085),
          face=-5 * math.sin(slow + 1.9), pitch=5 * math.cos(a))
    key("body", frame, y=7 * math.sin(slow))           # leans into the curve


for f in range(1, DASH + 1, 2):
    flying(f, (f - 1) / FLAP)
wings(FOLDED, 1, hug=16)
wings(ROLL_END, 1, hug=16)
wings(OPEN, 0, flap=-10, stroke=14, lag=-14)
flying(END, 0)
key("body", ROLL_END, y=360)
key("body", END, y=360)
# in the roll the body holds a slight curve, so it corkscrews instead of spinning like a rod
for f, k in ((FOLDED, 0.6), (FOLDED + 3, 1), (ROLL_END - 3, 1), (ROLL_END, 0.3)):
    spine(f, hip=0.075 * k, mid=0.07 * k, neck=0.05 * k, head=0.02 * k)
spine(OPEN, hip=-0.05, mid=-0.06, neck=0.03, head=0.03, pitch=-4)   # settles after the dash
for fc in S["action_fcurves"](rig.animation_data.action):
    roll = fc.data_path == 'pose.bones["body"].rotation_euler'
    for kp in fc.keyframe_points:
        kp.interpolation = "LINEAR" if roll else "BEZIER"
        if not roll:
            kp.handle_left_type = kp.handle_right_type = "AUTO_CLAMPED"

# Preview flames: swapped by keyframes. They hang off the rig, not the body, so they don't roll.
for name, R, heat, seed, on in (("cruise", 10.0, S["HEAT_SOFT"], 3, (1, 0, 1)),
                                ("boost", 12.0, S["HEAT_BOOST"], 5, (0, 1, 0))):
    fl = S["make_flame"](f"flame_preview_{name}", R, heat, seed)
    # that flame starts at the old grille: slide its near end back to the tail tip, keep its reach
    near, start = S["GRILLE_Y"], NOZZLE_Y - 0.05
    for v in fl.data.vertices:
        v.co.y = -(start + (-v.co.y - near) * (R - start) / (R - near))
    preview.objects.link(fl)
    fl.parent = rig
    for f, v in zip((1, DASH, ROLL_END), on):
        fl.hide_viewport = fl.hide_render = not v
        fl.keyframe_insert("hide_viewport", frame=f)
        fl.keyframe_insert("hide_render", frame=f)

for name, f in (("cruise", 1), ("dash", DASH), ("dash_end", ROLL_END)):
    sc.timeline_markers.new(name, frame=f)
sc.frame_start, sc.frame_end, sc.render.fps = 1, END - 1, FPS

# ── Camera and renders ────────────────────────────────────────────────────────


def camera(name, loc, scale):
    d = bpy.data.cameras.new(name)
    d.type, d.ortho_scale = "ORTHO", scale
    ob = bpy.data.objects.new(name, d)
    ob.location = loc
    preview.objects.link(ob)
    return ob


top = camera("cam_top", (0, -0.4, 12), 5.6)
angle = camera("cam_angle", (6, -5, 6), 5.6)
angle.rotation_euler = (Vector((0, -0.2, 0)) - angle.location).to_track_quat("-Z", "Y").to_euler()
world = bpy.data.worlds.new("space")
world.use_nodes = True
next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = S["lin"](S["SPACE"])
sc.world = world
for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try:
        sc.render.engine = eng
        break
    except TypeError:
        pass
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.file_format = "PNG"
sc.camera = top
sc.frame_set(1)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "kc_dragon.blend"))


def shot(cam, frame, res):
    sc.camera = cam
    sc.frame_set(frame)
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.filepath = path = os.path.join(bpy.app.tempdir, "shot.png")
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path)
    a = np.array(im.pixels[:], "f").reshape(res, res, 4)
    bpy.data.images.remove(im)
    return a


def save(name, rows):
    a = np.concatenate([np.concatenate(r, axis=1) for r in reversed(rows)], axis=0)
    im = bpy.data.images.new(name, a.shape[1], a.shape[0])
    im.pixels = a.ravel()
    im.filepath_raw, im.file_format = os.path.join(HERE, name), "PNG"
    im.save()


save("preview_poses.png", [[shot(top, 7, 560), shot(top, ROLL_END, 560)],
                           [shot(angle, 7, 560), shot(angle, ROLL_END, 560)]])
save("preview_dash.png", [[shot(c, f, 300) for f in (DASH, DASH + 2, DASH + 4, DASH + 7, DASH + 10, DASH + 14, DASH + 20)]
                          for c in (top, angle)])
top.data.ortho_scale = 10  # 154 px = 15.4 px per unit, the size on a 1080 px tall phone
save("preview_phone_size.png", [[shot(top, f, 154) for f in (1, 7, 19, DASH + 4, ROLL_END)]])
print("DRAGON OK", END - 1)
