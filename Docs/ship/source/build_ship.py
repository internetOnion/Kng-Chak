"""Kng Chak ship (#80): builds kc_ship.blend and the preview renders.

Run headless (no add-on needed):
    blender -b --factory-startup -P Docs/ship/source/build_ship.py

Units are Unity units. Nose points +Y, the ship's centre is the origin.
Shading is view-independent: each material picks one of three flat tones from
the face's up-facing amount, so the hull is lit from its centre line and the
look holds whatever way the ship turns (see the approved style tile, #23).
"""
import math
import os

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)  # Docs/ship

# ── Palette ───────────────────────────────────────────────────────────────────
# (highlight, base, shadow). Hull matches the style tile. Stripe uses the soft
# heat colours for preview only: in game it is a greyscale mask tinted per heat.
HULL = ("#f4f7fb", "#d3dbe5", "#9aa7b8")
NAVY = ("#4a66a8", "#34497f", "#22305a")
STRIPE = ("#ffd27a", "#ffb347", "#e07a2a")
IRON = ("#7c8a9c", "#5d6b7d", "#3b4452")
GLASS = ("#bff6ff", "#4fd8e8", "#2a8fa0")
VENT = ("#ffffff", "#ffb347", "#ff5a1f")  # glows: heat colour (soft)
FLAME = ("#ffffff", "#ffe08a", "#ffa030")  # boost heat, preview only
SPACE = "#141a33"

# Wing hinge and angles (degrees, right wing; left is mirrored)
HINGE = (0.44, -0.50)
CRUISE_DEG = -104.0  # swept out and back
BOOST_DEG = 4.0      # folded forward along the nose
F_CRUISE, F_BOOST, F_BACK = 1, 10, 30


def lin(hexstr):
    h = hexstr.lstrip("#")
    out = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return (*out, 1.0)


# ── Materials ─────────────────────────────────────────────────────────────────
def toon(name, tones, t_hi=0.97, t_base=0.80, strength=1.0):
    """Flat 3-tone material: tone chosen by how much the face points up."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True  # still needed before 6.0
    nt = m.node_tree
    nt.nodes.clear()
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    emit = nt.nodes.new("ShaderNodeEmission")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    r = ramp.color_ramp
    r.interpolation = "CONSTANT"
    r.elements[0].position = 0.0
    r.elements[0].color = lin(tones[2])
    r.elements[1].position = t_base
    r.elements[1].color = lin(tones[1])
    e = r.elements.new(t_hi)
    e.color = lin(tones[0])
    emit.inputs["Strength"].default_value = strength
    nt.links.new(geo.outputs["Normal"], sep.inputs[0])
    nt.links.new(sep.outputs["Z"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], emit.inputs["Color"])
    nt.links.new(emit.outputs[0], out.inputs["Surface"])
    return m


# ── Mesh builder ──────────────────────────────────────────────────────────────
COLS = (-1.0, -0.45, 0.0, 0.45, 1.0)
ZPROF = (0.15, 0.75, 1.0, 0.75, 0.15)


def ridged(name, rows, mat, z0=0.0, x0=0.0, thick=0.04, cols=COLS, zprof=ZPROF):
    """A faceted plate with a raised centre ridge.

    rows: (y, half_width, height[, centre_x]) from back to front.
    """
    bm = bmesh.new()
    top, bot = [], []
    for row in rows:
        y, hw, h = row[:3]
        cx = (row[3] if len(row) > 3 else 0.0) + x0
        tr, br = [], []
        for c, zp in zip(cols, zprof):
            x = cx + c * hw
            tr.append(bm.verts.new((x, y, z0 + zp * h)))
            br.append(bm.verts.new((x, y, z0 - thick)))
        top.append(tr)
        bot.append(br)
    n = len(cols)
    for i in range(len(rows) - 1):
        for j in range(n - 1):
            bm.faces.new((top[i][j], top[i][j + 1], top[i + 1][j + 1], top[i + 1][j]))
            bm.faces.new((bot[i][j], bot[i + 1][j], bot[i + 1][j + 1], bot[i][j + 1]))
        bm.faces.new((top[i][0], top[i + 1][0], bot[i + 1][0], bot[i][0]))
        bm.faces.new((top[i][-1], bot[i][-1], bot[i + 1][-1], top[i + 1][-1]))
    for k in (0, -1):
        for j in range(n - 1):
            bm.faces.new((top[k][j], bot[k][j], bot[k][j + 1], top[k][j + 1]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    return ob


def box(name, mat, size, loc):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(loc), verts=bm.verts)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    return bpy.data.objects.new(name, me)


def merge(name, parts):
    """Join several objects into one mesh object (keeps their materials)."""
    bm = bmesh.new()
    mats = []
    for ob in parts:
        m = ob.data.copy()
        m.transform(ob.matrix_basis)
        offset = len(mats)
        for mat in ob.data.materials:
            mats.append(mat)
        for p in m.polygons:
            p.material_index += offset
        bm.from_mesh(m)
        bpy.data.meshes.remove(m)
        bpy.data.objects.remove(ob)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for mat in mats:
        me.materials.append(mat)
    return bpy.data.objects.new(name, me)


def mirror_x(ob, name):
    me = ob.data.copy()
    me.name = name
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.scale(bm, vec=Vector((-1, 1, 1)), verts=bm.verts)
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    return bpy.data.objects.new(name, me)


# ── Scene ─────────────────────────────────────────────────────────────────────
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = "METRIC"
    return sc


def collection(name, parent=None):
    c = bpy.data.collections.new(name)
    (parent or bpy.context.scene.collection).children.link(c)
    return c


def build():
    sc = reset()
    M = {
        "hull": toon("kc_hull", HULL),
        "navy": toon("kc_plating", NAVY),
        "stripe": toon("kc_stripe_mask", STRIPE),
        "iron": toon("kc_grille", IRON),
        "glass": toon("kc_canopy", GLASS, t_hi=0.93),
        "vent": toon("kc_vent_glow", VENT, t_hi=0.99, t_base=0.9, strength=1.0),
        "flame": toon("kc_flame_preview", FLAME, t_hi=0.6, t_base=0.2),
    }

    ship = collection("kc_ship")
    noses = collection("noses", ship)
    preview = collection("preview_only")

    root = bpy.data.objects.new("kc_ship", None)
    root.empty_display_type = "ARROWS"
    root.empty_display_size = 0.5
    ship.objects.link(root)

    def add(ob, coll=ship, parent=root):
        coll.objects.link(ob)
        ob.parent = parent
        return ob

    # Body: long faceted hull, wide at the hips, tapering to the nose mount
    hull = ridged("hull", [
        (-1.18, 0.26, 0.16), (-1.02, 0.36, 0.24), (-0.62, 0.42, 0.30),
        (-0.20, 0.40, 0.32), (0.25, 0.33, 0.31), (0.62, 0.26, 0.27),
        (0.90, 0.21, 0.23)], M["hull"])
    # Hinge knuckles the wings turn on
    knuckles = []
    for s in (1, -1):
        k = ridged("knuckle", [(-0.66, 0.0, 0.0), (-0.58, 0.10, 0.10),
                               (-0.42, 0.10, 0.10), (-0.34, 0.0, 0.0)],
                   M["hull"], z0=0.10, x0=s * HINGE[0])
        knuckles.append(k)
    add(merge("kc_ship_body", [hull] + knuckles))

    # Plating: navy armour panels on the flanks
    plates = []
    for s in (1, -1):
        plates.append(ridged("plate", [
            (-0.98, 0.0, 0.0, s * 0.27), (-0.88, 0.07, 0.03, s * 0.27),
            (-0.30, 0.09, 0.03, s * 0.25), (0.20, 0.06, 0.03, s * 0.20),
            (0.40, 0.0, 0.0, s * 0.17)], M["navy"], z0=0.15, thick=0.02))
    add(merge("kc_ship_plating", plates))

    # Stripe mask: the heat stripe down the spine (greyscale + tint in game)
    add(ridged("kc_ship_stripe_mask", [
        (-1.12, 0.035, 0.02), (-0.95, 0.06, 0.03), (-0.15, 0.06, 0.03),
        (0.05, 0.0, 0.0)], M["stripe"], z0=0.30, thick=0.02))

    # Canopy
    add(ridged("kc_ship_canopy", [
        (0.10, 0.0, 0.0), (0.24, 0.14, 0.12), (0.50, 0.13, 0.12),
        (0.74, 0.0, 0.03)], M["glass"], z0=0.27, thick=0.02))

    # Engine grille: block at the tail with slats
    grille = [box("g", M["iron"], (0.48, 0.22, 0.16), (0, -1.26, 0.06))]
    for i in range(5):
        x = -0.18 + i * 0.09
        grille.append(box("s", M["hull"], (0.035, 0.18, 0.05), (x, -1.29, 0.16)))
    add(merge("kc_ship_grille", grille))

    # Noses: helmet (soft) and halberd (hard), both mount at y≈0.85
    dome = []
    for a in (0, 18, 36, 52, 66, 78, 90):
        t = math.radians(a)
        dome.append((0.84 + 0.50 * math.sin(t), 0.25 * math.cos(t) + 0.001,
                     0.25 * math.cos(t) ** 0.6))
    soft = ridged("kc_ship_nose_soft", dome, M["hull"])
    visor = ridged("visor", [(0.95, 0.0, 0.0), (1.02, 0.16, 0.03), (1.10, 0.12, 0.03),
                             (1.16, 0.0, 0.0)], M["navy"], z0=0.23, thick=0.02)
    add(merge("kc_ship_nose_soft", [soft, visor]), noses)

    blade = ridged("blade", [
        (0.84, 0.22, 0.24), (1.02, 0.25, 0.22), (1.12, 0.36, 0.12),   # axe barbs
        (1.20, 0.13, 0.18), (1.50, 0.08, 0.12), (1.88, 0.001, 0.03)], M["hull"])
    edge = ridged("edge", [(1.04, 0.0, 0.0), (1.20, 0.05, 0.02), (1.55, 0.03, 0.02),
                           (1.80, 0.0, 0.0)], M["stripe"], z0=0.17, thick=0.02)
    hard = add(merge("kc_ship_nose_hard", [blade, edge]), noses)
    hard.hide_viewport = hard.hide_render = True

    # Wings: built pointing +Y from the hinge, then turned. The local -X edge
    # leads in cruise; the gold edge and wingtip vent sit on it.
    wing_rows = [(-0.24, 0.12, 0.08, 0.02), (-0.10, 0.24, 0.12, 0.04),
                 (0.10, 0.30, 0.14, 0.06), (0.50, 0.29, 0.14, 0.11),
                 (0.98, 0.17, 0.10, 0.13), (1.48, 0.001, 0.02, 0.06)]
    wing = ridged("w", wing_rows, M["hull"], z0=0.02)
    wplate = ridged("wp", [(0.00, 0.0, 0.0, 0.16), (0.14, 0.08, 0.02, 0.17),
                           (0.75, 0.07, 0.02, 0.21), (1.02, 0.0, 0.0, 0.20)],
                    M["navy"], z0=0.10, thick=0.02)
    wedge = ridged("we", [(0.08, 0.0, 0.0, -0.22), (0.20, 0.04, 0.02, -0.21),
                          (0.50, 0.04, 0.02, -0.15), (0.98, 0.035, 0.02, -0.03),
                          (1.42, 0.0, 0.0, 0.05)],
                   M["stripe"], z0=0.06, thick=0.02)
    vent = ridged("wv", [(0.22, 0.0, 0.0), (0.32, 0.06, 0.06), (0.44, 0.0, 0.0)],
                  M["vent"], z0=0.12, x0=-0.04, thick=0.02)
    wing_r = merge("kc_ship_wing_r", [wing, wplate, wedge, vent])
    wing_l = mirror_x(wing_r, "kc_ship_wing_l")
    for ob, s in ((wing_r, 1), (wing_l, -1)):
        add(ob)
        ob.location = (s * HINGE[0], HINGE[1], 0.0)
        ob.rotation_mode = "XYZ"

    # Preview-only flame (the real flame is a Unity shader, #81)
    layers = []
    for i, (length, w, tone) in enumerate(((1.10, 0.20, FLAME[2]), (0.80, 0.14, FLAME[1]),
                                          (0.48, 0.08, FLAME[0]))):
        fm = toon(f"kc_flame_preview_{i}", (tone,) * 3)
        y0 = -1.34
        layers.append(ridged("fl", [(y0 - length, 0.001, 0.02), (y0 - length * 0.45, w * 0.7, 0.05),
                                    (y0 - 0.08, w, 0.06), (y0, w * 0.7, 0.05)],
                             fm, z0=0.03 + i * 0.03, thick=0.01,
                             zprof=(0.0, 0.6, 1.0, 0.6, 0.0)))
    flame = merge("flame_preview", layers)
    preview.objects.link(flame)
    flame.parent = root

    # Animation: cruise → boost → cruise. Timeline markers name the poses.
    for f, deg in ((F_CRUISE, CRUISE_DEG), (F_BOOST, BOOST_DEG), (F_BACK - 8, BOOST_DEG),
                   (F_BACK, CRUISE_DEG)):
        for ob, s in ((wing_r, 1), (wing_l, -1)):
            ob.rotation_euler = (0, 0, math.radians(s * deg))
            ob.keyframe_insert("rotation_euler", index=2, frame=f)
    for ob in (wing_r, wing_l):
        for fc in ob.animation_data.action.fcurves if hasattr(ob.animation_data.action, "fcurves") else []:
            for kp in fc.keyframe_points:
                kp.interpolation = "BACK"
                kp.easing = "EASE_OUT"
    sc.timeline_markers.new("cruise", frame=F_CRUISE)
    sc.timeline_markers.new("boost", frame=F_BOOST)
    sc.frame_start, sc.frame_end = F_CRUISE, F_BACK
    sc.render.fps = 30

    # Camera + render
    cam_d = bpy.data.cameras.new("cam_top")
    cam_d.type = "ORTHO"
    cam_d.ortho_scale = 4.4
    cam = bpy.data.objects.new("cam_top", cam_d)
    cam.location = (0, -0.1, 10)
    preview.objects.link(cam)
    sc.camera = cam

    persp_d = bpy.data.cameras.new("cam_beauty")
    persp_d.lens = 62
    persp = bpy.data.objects.new("cam_beauty", persp_d)
    persp.location = (4.4, -5.4, 5.0)
    preview.objects.link(persp)
    aim = bpy.data.objects.new("cam_aim", None)
    aim.location = (0, -0.25, 0.1)
    preview.objects.link(aim)
    tc = persp.constraints.new("TRACK_TO")
    tc.target = aim
    tc.track_axis, tc.up_axis = "TRACK_NEGATIVE_Z", "UP_Y"

    world = bpy.data.worlds.new("space")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = lin(SPACE)
    sc.world = world

    r = sc.render
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            r.engine = eng
            break
        except TypeError:
            pass
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    r.film_transparent = True
    r.image_settings.file_format = "PNG"
    r.image_settings.color_mode = "RGBA"
    return sc, cam, persp, {"wing_r": wing_r, "wing_l": wing_l, "soft": bpy.data.objects["kc_ship_nose_soft"],
                            "hard": hard, "flame": flame}


def set_pose(o, deg):
    o["wing_r"].rotation_euler.z = math.radians(deg)
    o["wing_l"].rotation_euler.z = math.radians(-deg)


def set_nose(o, nose):
    o["soft"].hide_render = nose != "soft"
    o["hard"].hide_render = nose != "hard"


def render(sc, path, res, transparent=True):
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = transparent
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    sc, cam, persp, o = build()
    blend = os.path.join(HERE, "kc_ship.blend")
    sc.frame_set(F_CRUISE)
    bpy.context.preferences.filepaths.save_version = 0  # no .blend1 backups
    bpy.ops.wm.save_as_mainfile(filepath=blend)

    # Animation is baked in; switch it off while posing stills by hand
    actions = {k: o[k].animation_data.action for k in ("wing_r", "wing_l")}
    for k in actions:
        o[k].animation_data.action = None

    px = 32  # pixels per unit (art guide)
    poses = {"cruise": CRUISE_DEG, "boost": BOOST_DEG}
    sc.camera = cam
    for pose, deg in poses.items():
        set_pose(o, deg)
        o["flame"].hide_render = pose != "boost"
        for nose in ("soft", "hard"):
            set_nose(o, nose)
            render(sc, os.path.join(OUT, f"preview_top_{pose}_{nose}.png"), (720, 720))
            render(sc, os.path.join(OUT, f"preview_game_{pose}_{nose}.png"),
                   (int(4.4 * px),) * 2)

    # Fold sequence (soft nose)
    set_nose(o, "soft")
    o["flame"].hide_render = True
    for i, t in enumerate((0.0, 0.33, 0.66, 1.0)):
        set_pose(o, CRUISE_DEG + (BOOST_DEG - CRUISE_DEG) * t)
        render(sc, os.path.join(OUT, f"preview_fold_{i}.png"), (480, 480))

    # Beauty shots
    sc.camera = persp
    set_pose(o, CRUISE_DEG)
    render(sc, os.path.join(OUT, "preview_beauty_cruise.png"), (1280, 800), transparent=False)
    set_pose(o, BOOST_DEG)
    set_nose(o, "hard")
    o["flame"].hide_render = False
    render(sc, os.path.join(OUT, "preview_beauty_boost.png"), (1280, 800), transparent=False)

    for k, a in actions.items():
        o[k].animation_data.action = a


main()
