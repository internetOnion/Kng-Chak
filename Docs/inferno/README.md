# Boss: the Inferno (#84)

A giant burning meteor with a ring of six iron plates around an iron core.

![The Inferno burning, one picture per phase](preview_burning.gif)

![Armour, primed plates, burn-off, and the three core stages](preview_phases.png)

In the game, at 1920 x 1080 (a mock-up made from the sprites, not a Unity screenshot):

![The Inferno in a full game screen](preview_screen.png)

## Which sprites each phase uses
| Phase (#54) | Body | On top |
|---|---|---|
| 1. Armour | `kc_inferno_body_1` | `kc_inferno_plate_1` to `_6` |
| 2. Burn-off, from 3 plates left | `kc_inferno_body_2`: wider cracks | the plates that are left |
| 3. Core | `kc_inferno_body_3`: burst open | `kc_inferno_core_1`, then `_2` after the first PERFECT and `_3` after the second |

## Layers, back to front
| Sprite | Tint | Size |
|---|---|---|
| `kc_inferno_fire_1` to `_6` | none | 1536 px, 48 units |
| `kc_inferno_body_*` | none | 1152 px, 18 units |
| `kc_inferno_plate_*` | none | about 7 units each |
| `kc_inferno_plate_*_prime` | gold to magenta | same frame as its plate |
| `kc_inferno_core_*` | none | 544 px, 8.5 units |
| `kc_inferno_core_*_prime` | gold to magenta | same frame as the core |

- The fire is 32 px per unit. Everything else is 64.
- Fire, body and core all sit on the boss's middle. `sprites/inferno_plates.json` has each plate's place, in units from that middle (x right, y up).
- **Turn only the fire.** It burns all the way round and trails upward in the sprite, so turn it to point away from the planet. The body, plates and core have the top-left light drawn in, so they stay upright.
- The fire is a loop of 6 pictures at about 11 per second. The ship's flame is now a shader (`CelFlame.shader`, #81), which could replace it.

## Sizes
The body is about 8 units in radius (the planet is 10), and the plate spikes reach 11.5. The core is about 3.8. The flames reach about 15 in front and up to 24 behind, and are only decoration. In the game the boss hits the planet when its 8-unit body touches it, a plate's hit circle is 3 units and the core's 3.8. These are in `Data/InfernoConfig`.

## How it breaks
![The planet hit, plates breaking, the core opening, and the boss blowing up](preview_breaking.png)

- **Plates and core:** each plate breaks into 3 chunks, and each of the first two cracks in the core throws off 3 chips. `RockArt` launches them, as it does for the rocks.
- **The end** (`InfernoBlast`, on the `GameEffects` prefab): the boss shakes and draws in its fire for 0.3 seconds, blows apart in 8 chunks, and two smaller blasts follow. The last one breaks the core. The times match `kc_sfx_inferno_explode`.
- The run is already won at that point and time is frozen, so the blast runs on unscaled time. The win screen fades in after 1.9 seconds.
- **On the planet:** an impact shows where the boss touches it, with a ring round the whole planet.
- `source/cut_pieces.py` cuts the pieces from the finished sprites. `sprites/inferno_pieces.json` has the place of each one.

## Files
- `prototype/kc_inferno.blend` has the three phases side by side, with 3D fire all round each one. Press Space to see it burn. Its flames differ a little from the sprites, which are drawn flat for the view from above.
- To rebuild the sprites, use the commands at the top of `source/render_inferno.py` and `source/export_inferno.py`.
