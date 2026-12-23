# Planet: Ember (#82, #42)

Ember seen from straight above its north pole: ice in the middle, continents, rivers and drifting clouds around it. Small buildings stick out over the horizon.

![Ember spinning](preview_spin.gif)

The surface spins flat in the game, like a wheel, so ice caps at the top and bottom would swing around the edge. From above the pole the same spin looks right. The surface is lit from the pole, which holds at any angle, and the top-left light is a separate layer that stays still.

To try the layers and the shield amount, open `preview.html` in a browser from your copy of the repo.

## Why it's smooth
Most of the game's art is flat shapes in 2 or 3 tones. This planet is smooth and more realistic, closer to the dragon ship (#80). Both versions with the same dragon and rocks:

![The flat and the smooth planet side by side](preview_compare.png)

The whole screen at 1920 x 1080:

![A full game screen](preview_screen.png)

## Layers, back to front
| Sprite | Tint | Moves | Size |
|---|---|---|---|
| `kc_planet_atmosphere` | `#4fd8e8` | still | 960 px, 30 units |
| `kc_planet_ember_surface` | none | spins | 1280 px, 20 units |
| `kc_planet_ember_clouds` | none | spins twice as fast | 1280 px, 20 units |
| `kc_planet_shadow` | none | still | 640 px, 20 units |
| `kc_planet_ember_buildings` | none | spins with the surface | 1536 px, 24 units |
| `kc_planet_shield` | `#b4f2ff` | still, or slowly | 845 px, 26.4 units |

- Surface, clouds and buildings are 64 px per unit. The rest are 32.
- The surface already has its colours, so land and ocean can't be tinted separately in Unity.
- The clouds and buildings are optional.

![Every layer as exported](preview_layers.png)

## Shield
The ring has 25 plates because the shield caps at 25% (#63), so one plate can stand for 1%. `kc_planet_shield_plate` is one plate on its own: place copies 12.4 units from the centre, 14.4 degrees apart.

## In Unity
![Ember in the game with 18% shield](preview_unity.png)

- The layers are children of `Planet.prefab`, and `PlanetArt` turns them and shows the shield. The sprites are in `Assets/_Game/Art/Planets/`.
- The shield ring is made from copies of `kc_planet_shield_plate`: one plate for each percent, clockwise from the top.
- The planet's hit circle is radius 10, the edge of the 1280 px sprites (there are 2 px of padding). The buildings reach past it, up to about 1.5 units, and are only decoration.
- `ArenaRings` already draws the orbit band at radius 14.5, so it has no sprite. The shield sits inside it.
- The atmosphere is a sprite, not a 2D light or a shader. A light would also tint the rocks near the planet, and primed cracks have to stay easy to read.

## Files
- `prototype/kc_ember_smooth.blend` is the 3D planet that the sprites come from. Press Space to play it.
- `prototype/kc_ember_world.blend` is an earlier toy version. The smooth one takes its buildings from the same script.

## Rebuild
The commands are at the top of `source/render_planet.py` and `source/export_planet.py`. The 3D planet itself comes from `prototype/build_ember_smooth.py`.
