"""Kng Chak style tile: models the Ember test assets in Blender and renders them to PNG sprites.

Run from the repo root:
    blender --background --factory-startup --python Docs/style-tile/source/build_sprites.py

It rebuilds the scene from nothing every time, saves it as kc_styletile_ember.blend next to this
script, and writes one PNG per sprite into Docs/style-tile/renders/.

Rules it follows (Docs/kng-chak-art-guide.md):
- 1 Blender unit = 1 Unity unit. The game plane is XY; the camera looks straight down -Z.
- Toon shading: 3 flat tones (shadow, base, highlight), no outlines, light from the top left.
- Export at 32 px per unit (the planet at 64), transparent, 2 px padding.
- Anything tinted in Unity (rocks, heat stripe) is rendered greyscale.
"""

import math
import os

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "renders"))
os.makedirs(OUT, exist_ok=True)

PPU = 32          # pixels per unit for sprites
PPU_PLANET = 64   # pixels per unit for planets
PAD_PX = 2        # transparent padding around each sprite


def hex_rgb(h):
    """'#rrggbb' -> linear RGBA, so the rendered sRGB pixel matches the hex value."""
    h = h.lstrip("#")
    srgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]
    return (*lin, 1.0)


def grey(v):
    return hex_rgb("#{0:02x}{0:02x}{0:02x}".format(round(v * 255)))


# ── Scene ────────────────────────────────────────────────────────────────

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    for engine in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            scene.render.engine = engine
            break
        except TypeError:
            continue
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "Standard"   # hex colours come out as typed
    scene.view_settings.look = "None"
    scene.render.filter_size = 1.0                    # crisp edges at small sizes

    world = bpy.data.worlds.new("World")
    world.color = (0, 0, 0)
    scene.world = world

    # Sun from the top left, a little in front: shadows fall bottom right
    sun_data = bpy.data.lights.new("Sun", "SUN")
    sun_data.energy = 3.0
    sun = bpy.data.objects.new("Sun", sun_data)
    scene.collection.objects.link(sun)
    direction = Vector((1.0, -1.0, -1.1)).normalized()   # where the light travels
    sun.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.type = "ORTHO"
    cam = bpy.data.objects.new("Cam", cam_data)
    cam.location = (0, 0, 100)
    cam_data.clip_end = 300
    scene.collection.objects.link(cam)
    scene.camera = cam
    return scene


# ── Materials ────────────────────────────────────────────────────────────

def toon(name, base, shadow=None, highlight=None, cut_shadow=0.42, cut_high=0.86):
    """Flat 3-tone material. Light below cut_shadow is shadow, above cut_high is highlight."""
    base = base if isinstance(base, tuple) else hex_rgb(base)
    shadow = shadow if shadow is None or isinstance(shadow, tuple) else hex_rgb(shadow)
    highlight = highlight if highlight is None or isinstance(highlight, tuple) else hex_rgb(highlight)
    if shadow is None:
        shadow = tuple(c * 0.5 for c in base[:3]) + (1,)
    if highlight is None:
        highlight = base

    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    diffuse = nt.nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
    to_rgb = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = 0.0, shadow
    els[1].position, els[1].color = cut_shadow, base
    els.new(cut_high).color = highlight
    emit = nt.nodes.new("ShaderNodeEmission")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(diffuse.outputs[0], to_rgb.inputs[0])
    nt.links.new(to_rgb.outputs["Color"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], emit.inputs["Color"])
    nt.links.new(emit.outputs[0], out.inputs["Surface"])
    return mat


def flat(name, color):
    """Unlit flat colour (windows, masks)."""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    emit = nt.nodes.new("ShaderNodeEmission")
    emit.inputs["Color"].default_value = color if isinstance(color, tuple) else hex_rgb(color)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(emit.outputs[0], out.inputs["Surface"])
    return mat


# ── Mesh helpers ─────────────────────────────────────────────────────────

def new_object(name, mesh, coll, mat=None, smooth=False):
    obj = bpy.data.objects.new(name, mesh)
    coll.objects.link(obj)
    if mat:
        obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.use_smooth = smooth
    return obj


def gem(name, outline, height, coll, mat, inner=0.62, apex=(0.0, 0.0)):
    """Faceted rock: a 2D outline at z=0, a smaller ring higher up and an apex, wrapped in a hull.
    Viewed from above, the silhouette is exactly the outline."""
    bm = bmesh.new()
    for x, y in outline:
        bm.verts.new((x, y, 0.0))
    cx = sum(p[0] for p in outline) / len(outline)
    cy = sum(p[1] for p in outline) / len(outline)
    for x, y in outline:
        bm.verts.new((cx + (x - cx) * inner, cy + (y - cy) * inner, height * 0.72))
    bm.verts.new((cx + apex[0], cy + apex[1], height))
    bmesh.ops.convex_hull(bm, input=bm.verts)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    return new_object(name, mesh, coll, mat)


def ngon(radius, sides, jitter=(), rot=0.0, sx=1.0, sy=1.0):
    """Points of a (slightly irregular) polygon. jitter: per-vertex radius multipliers."""
    pts = []
    for i in range(sides):
        a = rot + i / sides * math.tau
        r = radius * (jitter[i % len(jitter)] if jitter else 1.0)
        pts.append((math.cos(a) * r * sx, math.sin(a) * r * sy))
    return pts


def uv_sphere(name, radius, coll, mat, loc=(0, 0, 0), scale=(1, 1, 1), segs=24, rings=12, smooth=True):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=radius)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = new_object(name, mesh, coll, mat, smooth)
    obj.location = loc
    obj.scale = scale
    return obj


def cylinder_y(name, radius, y0, y1, coll, mat, segs=32, r1=None, smooth=True):
    """A cylinder (or cone, with r1) along +Y from y0 to y1, centred on the XY plane."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=radius,
                          radius2=radius if r1 is None else r1, depth=y1 - y0)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = new_object(name, mesh, coll, mat, smooth)
    obj.rotation_euler = (-math.pi / 2, 0, 0)   # cone axis +Z -> +Y
    obj.location = (0, (y0 + y1) / 2, 0)
    return obj


def prism(name, outline, depth, coll, mat):
    """A flat 2D shape extruded in Z (fins, blades)."""
    bm = bmesh.new()
    verts = [bm.verts.new((x, y, -depth / 2)) for x, y in outline]
    face = bm.faces.new(verts)
    ext = bmesh.ops.extrude_face_region(bm, geom=[face])
    for v in ext["geom"]:
        if isinstance(v, bmesh.types.BMVert):
            v.co.z += depth
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    return new_object(name, mesh, coll, mat)


# ── Assets ───────────────────────────────────────────────────────────────

def make_collection(name):
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    return coll


def build_rocks():
    assets = {}
    ROCK_GREY = toon("Rock_Grey", grey(0.86), shadow=grey(0.56), highlight=grey(1.0))
    ROCK_PIT = toon("Rock_Pit", grey(0.62), shadow=grey(0.44), highlight=grey(0.70))

    # Shard r 0.85: a thin splinter, long on Y
    c = make_collection("rock_shard")
    gem("shard", [(0, 0.85), (0.3, 0.2), (0.22, -0.55), (0, -0.85), (-0.28, -0.3), (-0.25, 0.35)],
        0.45, c, ROCK_GREY, inner=0.45, apex=(0.02, 0.1))
    assets["kc_rock_shard_a"] = (c, 0.85, 0.85, 0.0)

    # Rock r 1.4: a chunky irregular octagon with one crater
    c = make_collection("rock_rock")
    gem("rock", ngon(1.4, 9, (1.0, 0.9, 0.97, 0.86, 1.0, 0.93, 0.88, 0.98, 0.92), rot=0.2),
        0.9, c, ROCK_GREY, inner=0.66)
    uv_sphere("rock_pit", 0.34, c, ROCK_PIT, loc=(0.38, -0.32, 0.64), scale=(1, 1, 0.3))
    uv_sphere("rock_pit2", 0.2, c, ROCK_PIT, loc=(-0.45, 0.4, 0.64), scale=(1, 1, 0.3))
    assets["kc_rock_rock_a"] = (c, 1.4, 1.4, 0.0)

    # Comet r 1.1: a round head, and its tail as a second sprite.
    # The head is the rock sprite, so Rock.ApplyDefinition sizes it and centres the hit circle on it.
    # The tail points up +Y from the head's centre (pivot: bottom centre); code turns it away from the planet
    # and draws it behind the head.
    c = make_collection("rock_comet")
    uv_sphere("comet_head", 1.1, c, toon("Comet_Head", grey(0.92), shadow=grey(0.66), highlight=grey(1.0)),
              scale=(1, 1, 0.8), segs=32, rings=16)
    assets["kc_rock_comet_a"] = (c, 1.1, 1.1, 0.0)

    c = make_collection("rock_comet_tail")
    tail = flat("Comet_Tail", grey(0.72))
    prism("comet_tail", [(-0.75, 0.55), (0.75, 0.55), (0.1, 2.8), (0.0, 3.0), (-0.1, 2.8)], 0.2, c, tail)
    inner = flat("Comet_TailCore", grey(0.9))
    tail_core = prism("comet_tail_core", [(-0.4, 0.7), (0.4, 0.7), (0.0, 2.3)], 0.2, c, inner)
    tail_core.location.z = 0.15
    assets["kc_rock_comet_tail_a"] = (c, 0.8, 1.5, 1.5)   # frames y 0 .. 3: the bottom edge is the head's centre

    # Iron r 1.8: blocky, square-ish, two rivets, reads as "heavy"
    c = make_collection("rock_iron")
    gem("iron", ngon(1.8, 8, (1.0, 0.84), rot=math.pi / 8, sx=1.0, sy=0.94), 1.1, c,
        toon("Iron_Grey", grey(0.80), shadow=grey(0.50), highlight=grey(0.94)), inner=0.82)
    rivet = toon("Iron_Rivet", grey(0.55), shadow=grey(0.40), highlight=grey(0.75))
    for x in (-0.5, 0.5):
        uv_sphere(f"rivet_{x}", 0.18, c, rivet, loc=(x, -0.85, 0.95), scale=(1, 1, 0.5), segs=12, rings=6)
    assets["kc_rock_iron_a"] = (c, 1.8, 1.8, 0.0)

    # Cluster r 2.4: four lumpy lobes in an X
    c = make_collection("rock_cluster")
    lobe = toon("Cluster_Grey", grey(0.84), shadow=grey(0.54), highlight=grey(1.0))
    for i, (dx, dy, r) in enumerate(((-1.2, 1.15, 1.15), (1.25, 1.1, 1.05), (-1.15, -1.2, 1.1), (1.2, -1.25, 1.12))):
        uv_sphere(f"lobe_{i}", r, c, lobe, loc=(dx, dy, 0), scale=(1, 0.95, 0.75), segs=10, rings=6, smooth=False)
    uv_sphere("lobe_core", 0.75, c, lobe, loc=(0, 0, 0.1), scale=(1, 1, 0.6), segs=8, rings=5, smooth=False)
    assets["kc_rock_cluster_a"] = (c, 2.4, 2.4, 0.0)
    return assets


STRIPE_PREVIEW = {"soft": "#ff5a1f", "boost": "#ffe08a"}


def build_rocket(nose, stripe_hex, coll_name, stripe_only=False):
    """The rocket points up +Y. About 3 units long, 1.7 wide with fins."""
    c = make_collection(coll_name)
    HULL = toon(f"Hull_{coll_name}", "#e8ebf2", shadow="#a3abbe", highlight="#ffffff")
    FIN = toon(f"Fin_{coll_name}", "#4a5470", shadow="#2c3346", highlight="#5f6a8a")
    GRILLE = toon(f"Grille_{coll_name}", "#3a4157", shadow="#23283a", highlight="#4b5470")
    WINDOW = toon(f"Window_{coll_name}", "#2f8fa8", shadow="#1b4672", highlight="#bff6ff", cut_high=0.8)
    stripe_mat = flat(f"Stripe_{coll_name}", stripe_hex)
    if stripe_only:
        cylinder_y("stripe", 0.42, -0.55, -0.32, c, stripe_mat)
        cylinder_y("stripe_thin", 0.42, -0.22, -0.14, c, stripe_mat)
        return c

    cylinder_y("body", 0.4, -1.05, 0.45, c, HULL)
    cylinder_y("stripe", 0.42, -0.55, -0.32, c, stripe_mat)
    cylinder_y("stripe_thin", 0.42, -0.22, -0.14, c, stripe_mat)
    cylinder_y("grille", 0.34, -1.35, -1.05, c, GRILLE, r1=0.4)
    uv_sphere("window", 0.17, c, WINDOW, loc=(0, 0.05, 0.36), scale=(1, 1, 0.45), segs=16, rings=8)
    for side in (-1, 1):
        prism(f"fin_{side}", [(0.3 * side, -0.25), (0.85 * side, -1.15), (0.85 * side, -1.4), (0.3 * side, -1.05)],
              0.16, c, FIN)
    if nose == "helmet":
        cylinder_y("nose_base", 0.4, 0.45, 0.75, c, HULL)
        uv_sphere("nose_dome", 0.4, c, HULL, loc=(0, 0.75, 0), scale=(1, 1.15, 1), segs=32, rings=16)
    else:  # halberd: a long spike with two side blades
        cylinder_y("nose_spike", 0.4, 0.45, 1.65, c, HULL, r1=0.0, segs=6, smooth=False)
        for side in (-1, 1):
            prism(f"blade_{side}", [(0.25 * side, 0.45), (0.62 * side, 0.82), (0.5 * side, 1.0), (0.2 * side, 0.8)],
                  0.14, c, HULL)
    return c


def build_planet():
    """Ember planet, radius 10. Land, ocean and ice come from a noise texture; lighting is toon."""
    c = make_collection("planet_ember")
    mat = bpy.data.materials.new("Planet_Ember")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    coord = nt.nodes.new("ShaderNodeTexCoord")
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 0.11
    noise.inputs["Detail"].default_value = 1.5
    noise.inputs["Roughness"].default_value = 0.4
    land = nt.nodes.new("ShaderNodeValToRGB")
    land.color_ramp.interpolation = "CONSTANT"
    e = land.color_ramp.elements
    e[0].position, e[0].color = 0.0, hex_rgb("#1b4672")    # deep ocean
    e[1].position, e[1].color = 0.36, hex_rgb("#2f8fa8")   # ocean
    e.new(0.585).color = hex_rgb("#3f7d4a")                 # land

    # Ice caps: top and bottom of the disc (|y| near the radius)
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    absy = nt.nodes.new("ShaderNodeMath")
    absy.operation = "ABSOLUTE"
    ice_step = nt.nodes.new("ShaderNodeMath")
    ice_step.operation = "GREATER_THAN"
    ice_step.inputs[1].default_value = 8.5
    ice_noise = nt.nodes.new("ShaderNodeTexNoise")
    ice_noise.inputs["Scale"].default_value = 0.35
    ice_noise.inputs["Detail"].default_value = 0.0
    wobble = nt.nodes.new("ShaderNodeMath")
    wobble.operation = "MULTIPLY_ADD"          # (noise - 0.5) * 3 + |y|, done as noise * 3 + (|y| - 1.5)
    wobble.inputs[1].default_value = 3.0
    shift = nt.nodes.new("ShaderNodeMath")
    shift.operation = "SUBTRACT"
    shift.inputs[1].default_value = 1.5
    ice_mix = nt.nodes.new("ShaderNodeMix")
    ice_mix.data_type = "RGBA"
    ice_mix.inputs["B"].default_value = hex_rgb("#dfeef5")

    diffuse = nt.nodes.new("ShaderNodeBsdfDiffuse")
    to_rgb = nt.nodes.new("ShaderNodeShaderToRGB")
    light = nt.nodes.new("ShaderNodeValToRGB")
    light.color_ramp.interpolation = "CONSTANT"
    le = light.color_ramp.elements
    le[0].position, le[0].color = 0.0, (0.55, 0.55, 0.62, 1)   # night side, a touch blue
    le[1].position, le[1].color = 0.3, (1, 1, 1, 1)
    shade = nt.nodes.new("ShaderNodeMix")
    shade.data_type = "RGBA"
    shade.blend_type = "MULTIPLY"
    shade.inputs["Factor"].default_value = 1.0
    emit = nt.nodes.new("ShaderNodeEmission")
    out = nt.nodes.new("ShaderNodeOutputMaterial")

    L = nt.links.new
    L(coord.outputs["Object"], noise.inputs["Vector"])
    L(noise.outputs["Fac"], land.inputs["Fac"])
    L(coord.outputs["Object"], sep.inputs[0])
    L(sep.outputs["Y"], absy.inputs[0])
    L(coord.outputs["Object"], ice_noise.inputs["Vector"])
    L(absy.outputs[0], shift.inputs[0])
    L(ice_noise.outputs["Fac"], wobble.inputs[0])
    L(shift.outputs[0], wobble.inputs[2])
    L(wobble.outputs[0], ice_step.inputs[0])
    L(ice_step.outputs[0], ice_mix.inputs["Factor"])
    L(land.outputs["Color"], ice_mix.inputs["A"])
    L(diffuse.outputs[0], to_rgb.inputs[0])
    L(to_rgb.outputs["Color"], light.inputs["Fac"])
    L(ice_mix.outputs["Result"], shade.inputs["A"])
    L(light.outputs["Color"], shade.inputs["B"])
    L(shade.outputs["Result"], emit.inputs["Color"])
    L(emit.outputs[0], out.inputs["Surface"])

    uv_sphere("planet", 10.0, c, mat, segs=96, rings=48)
    return c


# ── Render ───────────────────────────────────────────────────────────────

def render(scene, coll, half_w, half_h, ppu, filename, all_colls, center_y=0.0):
    """Shows only coll, frames a box of 2*half_w by 2*half_h units around the origin, renders it."""
    for other in all_colls:
        other.hide_render = other is not coll
    width_px = round(2 * half_w * ppu) + 2 * PAD_PX
    height_px = round(2 * half_h * ppu) + 2 * PAD_PX
    scene.render.resolution_x = width_px
    scene.render.resolution_y = height_px
    cam = scene.camera
    cam.data.ortho_scale = max(width_px, height_px) / ppu
    cam.location = (0, center_y, 100)
    scene.render.filepath = os.path.join(OUT, filename + ".png")
    bpy.ops.render.render(write_still=True)
    return width_px, height_px


def main():
    scene = reset_scene()
    rocks = build_rocks()
    rocket_soft = build_rocket("helmet", STRIPE_PREVIEW["soft"], "rocket_soft")
    rocket_hard = build_rocket("halberd", STRIPE_PREVIEW["boost"], "rocket_hard")
    rocket_stripe = build_rocket("helmet", "#ffffff", "rocket_stripe_mask", stripe_only=True)
    planet = build_planet()

    all_colls = [c for c, _, _, _ in rocks.values()] + [rocket_soft, rocket_hard, rocket_stripe, planet]
    sizes = {}
    for name, (coll, half_w, half_h, centre_y) in rocks.items():
        sizes[name] = render(scene, coll, half_w, half_h, PPU, name, all_colls, center_y=centre_y)
    sizes["kc_ship_preview_soft"] = render(scene, rocket_soft, 0.9, 1.7, PPU, "kc_ship_preview_soft", all_colls)
    sizes["kc_ship_preview_hard"] = render(scene, rocket_hard, 0.9, 1.7, PPU, "kc_ship_preview_hard", all_colls)
    sizes["kc_ship_stripe_mask"] = render(scene, rocket_stripe, 0.9, 1.7, PPU, "kc_ship_stripe_mask", all_colls)
    sizes["kc_planet_ember_preview"] = render(scene, planet, 10, 10, PPU_PLANET, "kc_planet_ember_preview", all_colls)

    for coll in all_colls:
        coll.hide_render = False
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "kc_styletile_ember.blend"))
    print("KC_SIZES", sizes)


main()
