"""Step 1 for the Inferno sprites (#84): renders every part on its own, seen from above.

    blender -b --factory-startup -P Docs/inferno/source/render_inferno.py -- <tmp> [body plates core fire]

Then step 2: python Docs/inferno/source/export_inferno.py <tmp>
The shapes come from ../prototype/build_inferno.py. Radius 1 = 8 units in the game.
"""
import bpy, os, sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "prototype"))
import build_inferno as b

TMP, *ONLY = sys.argv[sys.argv.index("--") + 1:]
PARTS = ("body", "plates", "core", "fire")
if bad := [p for p in ONLY if p not in PARTS]:
    sys.exit(f"Unknown part: {', '.join(bad)}. Use: {', '.join(PARTS)}")
os.makedirs(TMP, exist_ok=True)
FIRE_FRAMES = 6

sc = b.setup()
extra = b.light(sc)
cam = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
cam.data.type, cam.location = "ORTHO", (0, 0, 8)
extra.objects.link(cam)
sc.camera = cam
sc.render.film_transparent = True
sc.render.image_settings.color_mode = "RGBA"
coll = bpy.data.collections.new("parts")
sc.collection.children.link(coll)


def mask_nodes(t, new):
    """White where the part glows when primed, clear everywhere else."""
    heat = new("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
    t.links.new(new("ShaderNodeAttribute", attribute_name="heat").outputs["Fac"], heat.inputs["Value"])
    heat.inputs["From Min"].default_value, heat.inputs["From Max"].default_value = 0.20, 0.62
    mix, em = new("ShaderNodeMixShader"), new("ShaderNodeEmission")
    t.links.new(heat.outputs["Result"], mix.inputs[0])
    t.links.new(new("ShaderNodeHoldout").outputs[0], mix.inputs[1])
    t.links.new(em.outputs[0], mix.inputs[2])
    t.links.new(mix.outputs[0], new("ShaderNodeOutputMaterial").inputs[0])


mask = b.material("prime_mask", mask_nodes)


def shoot(name, span, units_px):
    """span = half the picture in body radii."""
    cam.data.ortho_scale = 2 * span
    sc.render.resolution_x = sc.render.resolution_y = round(2 * span * 8 * units_px)
    sc.render.filepath = os.path.join(TMP, name + ".png")
    bpy.ops.render.render(write_still=True)


def clear():
    for o in list(coll.objects):
        bpy.data.objects.remove(o)


def wanted(part):
    return not ONLY or part in ONLY


if wanted("body"):
    for stage in range(3):
        b.body("body", stage, b.MAT["crust"], coll)
        if stage == 2:          # the core is a separate sprite, but its shadow belongs in the bowl
            b.core("core", 0, b.MAT["core"], coll).visible_camera = False
        shoot(f"body_{stage + 1}", 1.125, 64)
        clear()
if wanted("plates"):
    for i in range(6):
        b.plate("plate", i, b.MAT["iron"], coll)
        shoot(f"plate_{i + 1}", 1.5, 64)
        clear()
        b.plate("plate", i, mask, coll, prime=True)
        bpy.data.objects.remove(bpy.data.objects["plate_bolts"])
        shoot(f"plate_{i + 1}_prime", 1.5, 64)
        clear()
if wanted("core"):
    for hits in range(3):
        o = b.core("core", hits, b.MAT["core"], coll)
        shoot(f"core_{hits + 1}", 0.53125, 64)
        o.data.materials[0] = mask
        shoot(f"core_{hits + 1}_prime", 0.53125, 64)
        clear()
if wanted("fire"):
    for f in range(FIRE_FRAMES):
        b.flames("fire", coll, 1.0, seed=1, t=f / FIRE_FRAMES)
        shoot(f"fire_{f + 1}", 3.0, 32)
        clear()
