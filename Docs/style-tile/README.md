# Style tile: Ember

Issue #23. One mock at real phone size that shows the look of the game before the final art is made. It is done when the team agrees on it.

| File | What it is |
|---|---|
| `kc_styletile_ember.png` | The overview: the phone screen plus the asset sheet (rocket, rocks, states, palette) |
| `kc_styletile_ember_cam35.png` | One landscape phone screen, 2340 × 1080, at camView 35. **Open it full screen on a phone** to judge sizes |
| `renders/` | The Blender renders at export size: 32 px per unit, the planet at 64 |
| `source/kc_styletile_ember.blend` | The Blender scene (made by the script, so edit the script, not the file) |
| `source/build_sprites.py` | Models the assets in Blender and renders them |
| `source/compose_tile.py` | Lays the renders out into the two PNGs above |

## Decisions in this tile

- **Landscape**, **camView 35**: 15.4 px per unit, ship ≈ 46 px, shard ≈ 26 px, planet ≈ 309 px.
- **Blender, toon shaded, rendered to 2D sprites.** The game stays 2D: sprites, sorting layers and tinting in code all work as before.
- Rocks are rendered **grey** and tinted in Unity by `RockType.Tint`. The stripe mask is white and tinted per heat.
- The comet is **two sprites**: the head (`kc_rock_comet_a`, the rock's own sprite, so the hit circle sits on it) and the tail (`kc_rock_comet_tail_a`, pivot at its bottom centre, drawn behind the head and turned away from the planet).
- Only what the art guide lists glows: the flame, the primed rock, the orbit band and the combo callout.
- The flame, rings, glows, HUD and touch zones in the tile are **previews**. In Unity they are shaders, code and uGUI (#81, #69–#73).

## Open for the team

- **Rotating sprites and the light.** Shading is baked into the render, so a sprite that rotates turns its shadow with it. The ship rotates all the time, so its light won't stay top left. Pick one before the final ship art (#80): keep the ship's shading soft, or give it a separate shadow overlay that doesn't rotate, like the planet's.
- **Final art is split into parts.** These renders are whole objects. The art guide's Phase 2 list asks for separate rocket parts (noses, body, grille, fins), a planet surface texture plus a shadow overlay, and land and ocean in grey for tinting (#42, #80, #82).
- **camView 35** needs `ArenaConfig.CamView` changed from 50. That file belongs to area 1.
- **Atomic Age** isn't in the repo yet (#68), so the headings use Jost Bold for now.

## Rebuild it

Run these from the repo root. You need Blender 5.3 and Python with Pillow and NumPy.

```bash
blender --background --factory-startup --python Docs/style-tile/source/build_sprites.py
python Docs/style-tile/source/compose_tile.py
```

On Windows, Blender is `"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"`.
