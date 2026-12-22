"""Step 1 for the planet sprites (#82, #42): renders the smooth Ember from straight above its north pole.

    blender -b --factory-startup Docs/planet/prototype/kc_ember_smooth.blend -P Docs/planet/source/render_planet.py -- <tmp> [surface buildings clouds]

Then step 2: python Docs/planet/source/export_planet.py <tmp>

The surface spins flat in the game, so the light comes from the pole here: that shading is right
at any angle. The top-left light is a separate sprite that stays still. The .blend isn't saved.
"""
import bpy, math, os, sys

TMP, *ONLY = sys.argv[sys.argv.index("--") + 1:]
os.makedirs(TMP, exist_ok=True)
SEA = 632 / 640         # sea level in the 1280 px sprite; the hills on the horizon fill the last pixels

sc = bpy.context.scene
sc.frame_set(1)
for name in ("ember", "ember_clouds_turn"):
    bpy.data.objects[name].animation_data_clear()
    bpy.data.objects[name].rotation_euler = (0, 0, 0)
arm, cam, sun = (bpy.data.objects[n] for n in ("camera_arm", "camera", "sun"))
arm.rotation_euler = (0, 0, 0)
cam.location, cam.rotation_euler = (0, 0, 6), (0, 0, 0)
cam.data.type = "ORTHO"
sun.rotation_euler = (0, 0, 0)          # shines straight down on the pole
sun.data.energy = 2.0          # soft enough to keep some shading on the ice
sc.render.film_transparent = True
sc.render.image_settings.color_mode = "RGBA"
sc.eevee.taa_render_samples = 32

planet = [bpy.data.objects[n] for n in ("ember_planet", "ember_rivers")]
houses = list(bpy.data.collections["Ember buildings"].objects)
clouds = [bpy.data.objects["ember_clouds"]]
for name, show, hold, span in (("surface", planet, [], 1.0), ("buildings", houses, planet, 1.2), ("clouds", clouds, planet, 1.0)):
    if ONLY and name not in ONLY:
        continue
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.hide_render = o not in show and o not in hold
            o.is_holdout = o in hold and name == "buildings"
            o.visible_camera = o in show or o.is_holdout
    if name == "clouds":
        for o in planet:
            o.hide_render = True
    cam.data.ortho_scale = 2 * span / SEA
    sc.render.resolution_x = sc.render.resolution_y = round(2560 * span)
    sc.render.filepath = os.path.join(TMP, name + ".png")
    bpy.ops.render.render(write_still=True)
