# Kng Chak art guide (Unity build)

Agreed 2026-10-24. Reference for drawing assets and building the arena in Unity. Numbers are starting values; change this file when they change.

## Style: flat vector + glow
- Flat shapes with 2–3 tones of cel shading: base, shadow and an optional highlight. No outlines and no gradients on solid objects.
- **The ship is an exception:** it's a 3D dragon with scales, leather wings and real shading, so it can roll in a dash. Its flame stays flat cel fire. See [Docs/ship/dragon](ship/dragon/README.md).
- **So is the planet:** Ember is smooth and more realistic, to match the dragon. See [Docs/planet](planet/README.md).
- **And the rocks:** dark, craggy stone with pale ridges and round craters, to match both. When one is primed, its craters and cracks light up. See [Docs/rocks](rocks/README.md).
- Light comes from the **top left** on every object, so shadows sit bottom right.
- **Glow means "this matters".** Only energy glows: the flame, primed rocks, the orbit band, PERFECT and combo callouts. Rocks, the ship and the planet's surface never glow on their own.
- Readability beats detail. Every rock type must be recognisable by **shape alone** (colour-blind safe) at phone size, about 15–40 px on screen.
- Fonts: Atomic Age for display and Jost for UI and numbers (see the brand fonts decision).

## Who makes what
| Source | Assets |
|---|---|
| Blender | The dragon ship (model, rig and animation), rocks, planet and Inferno, rendered to sprites |
| Our own Python scripts (in each `Docs/` folder's `source/`) | Logo, buttons and HUD pieces, stars, music and sound effects |
| Vector tool (Figma, Affinity or Inkscape) | Upgrade cards and icons (on hold) |
| Free sources (credited in the README) | The nebula |
| Shaders and particles in Unity | Flame, sparks, impact rings |
| Code | Orbit band, arena edge and its ripple, break pieces, fuel arc, threat ring, chevron, radar |
| AI | Moodboards, concept references and shipped art. AI art must follow the style and palette in this guide and be cleaned up in a vector tool where needed |

## Palette
The rock colours are the ones on the radar (`Tint`). The rock sprites have their own colours, close to these.

| Use | Colour |
|---|---|
| Space background | `#141a33` (deep), `#0e0f22` (darker) |
| Ember planet ocean, deep ocean, land, ice | `#2f8fa8`, `#1b4672`, `#3f7d4a`, `#dfeef5` |
| Atmosphere / orbit band | `#4fd8e8` |
| Rock | `#b08a68` |
| Shard | `#c49a74` |
| Comet | `#bff6ff` (glow `#2a8fa0`) |
| Iron | `#5d6b7d` |
| Cluster | `#8a5a7a` |
| Flame: soft (red-orange) | core `#ffb040`, mid `#ff5a1f`, edge `#c0260e` |
| Flame: boost (white-gold) | core `#ffffff`, mid `#ffe08a`, edge `#ff9d2e` |
| Flame: slingshot (blue) | core `#e8fbff`, mid `#5fb8ff`, edge `#2b5fe0` |
| Flame: stunned (grey) | core `#a8aebc`, mid `#7a8090`, edge `#4a4e5c` |
| Primed rock | gold shifting to magenta |

## Tint, don't redraw
Anything whose colour changes in play is drawn **white or greyscale** and tinted in Unity: the glow on a primed rock, the shield ring, the HP bar. One sprite then covers every state. The planet and the rocks are drawn in their own colours.

## Scale and export
- 1 Unity unit = 1 prototype unit. Planet radius 10, orbit band up to 4.5 above the surface (radius 14.5), arena edge at radius 66.
- Camera: the game is **landscape**. `camView` is the distance from screen centre to the nearer (top/bottom) edge. **`camView` is 35**: a 1080 px tall phone shows about 15.4 px per unit, so the dragon ship (~4 units long, 4.4 across the open wings) is ~60 px long.
- Export at **32 pixels per unit** (the planet's surface, clouds and buildings at 64, UI at 200). Rock `Size` is a radius, so a rock of size 1.4 is 2.8 units, about 90 px across in the PNG, and the planet is 1280 px.
- Keep vector source files; export PNG with transparent edges and 2 px of padding.
- Names: `kc_<group>_<name>_<variant>.png`, e.g. `kc_rock_iron_a.png`, `kc_planet_ember_surface.png`.
- In Unity: one Sprite Atlas per group (Gameplay, VFX, UI) and ASTC compression for mobile.

## Map: code plus data
- One `Arena` scene with one planet, Ember. No Tilemap.
- Rings (orbit band, edge) are drawn from code using `ArenaConfig` values, so tuning a number moves the art.

## Sorting layers (back to front)
| Layer | Contents |
|---|---|
| Backdrop | Solid colour and nebula, follows the camera |
| Stars | 2 parallax star layers (tiling texture, scrolled by camera position) |
| ArenaFX | Orbit band, edge arc and ripple |
| Planet | Atmosphere, spinning surface, clouds, shadow, buildings, shield ring |
| Rocks | Rocks, debris |
| Ship | Flame, with the ship on top |
| VFX | Sparks, impacts |
| WorldUI | Fuel arc, threat ring, chevron |
| (UI canvas) | HUD, radar, cards, menus |

## Asset checklist in production order
**Phase 0: greybox.** Placeholder circle, triangle and ring sprites. Arena scene, data assets, phone zoom check.

**Phase 1: style tile.** One mock at real phone size: the Ember planet, the ship, all 5 rock types and the flame. Check it on a phone before making the rest. See [Docs/style-tile](style-tile/README.md).

**Phase 2: Ember gameplay**
- [x] Dragon ship: cruise and dash roll, in the game as rendered frames
- [x] Rocks: shard, rock, comet (+ tail), iron, cluster, 3 shape variants each, a prime mask, 2–4 break pieces
- [x] Ember planet: surface, clouds, buildings, shadow, atmosphere, shield ring
- [x] Backdrop: Ember nebula, 2 star layers
- [x] Flame shader
- [x] VFX: sparks, impact burst, ignition ring, PERFECT flash. See [Docs/vfx](vfx/README.md)
- [x] World UI: fuel arc, threat ring, chevron, edge ripple (code)

**Phase 3: UI**
- [x] Font assets (Atomic Age, Jost), logo, HUD, radar, title, pause, how to play, settings and results screens
- [ ] Upgrade card frame and Flame/Spear/Orbit icons (on hold)

**Phase 4: later**
- [ ] Inferno boss: the sprites are drawn ([Docs/inferno](inferno/README.md)). Still to do: put them in the game, and its break effects
- [ ] Golden rock: the sprites are drawn. Still to do: the rock type itself (#52)
- [x] Ship skins: gold nose and magenta flame, chosen in Settings → Ship skins
