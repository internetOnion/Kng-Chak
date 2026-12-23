# Dragon ship (#80)

The ship is a dragon whose tail burns into the flame. `kc_dragon_realistic.blend` is the look we're going with. It isn't in the game yet, and that step is deferred: `Ship.prefab` still shows the placeholder arrow. Only `Sandbox_Onion` shows the dragon, as rendered frames.

| File | What it is |
|---|---|
| `kc_dragon_realistic.blend` | The ship: smooth body with scales, leather wings, horns, and the cel flame |
| `build_dragon_realistic.py` | Builds it and the `preview_real_*.png` renders |
| `kc_dragon.blend`, `build_dragon.py` | The flat first version. It holds the rig and the animation, so the build above needs it |

## How it moves

- **Cruise** (frames 1–48): a slow wave runs from the head to the tail, one for every two wing beats. The chest lifts with the wings, the fingers trail behind the arms, and the body leans from side to side. The tail tip stays on the centre line, so the flame stays inside the push cone.
- **Dash** (from frame 49): the wings fold and the body does one full roll in 14 frames, about the length of a boost (0.45 s). It holds a slight curve, so it corkscrews. The flame turns white-gold.
- The horns keep the same swept-back shape all the time.

## Rebuild

Made with Blender 5.3. No add-ons needed. Run them in this order from the project folder:

```bash
blender -b --factory-startup -P Docs/ship/dragon/build_dragon.py
blender -b --factory-startup -P Docs/ship/dragon/build_dragon_realistic.py
```

Both read materials or the flame from `Docs/ship/source/build_ship.py`.

## Before it goes into the game

- **Spear cue:** nothing on the ship shows that the spear is out (`IsSpearOut`, 0.6 s, longer than the roll).
- **Hitbox:** the wings span 4.4 units and the collider is 1 unit wide. Decide if the wings count.
- **Flame start:** the push cone starts at the ship's centre, but the flame starts at the tail, about 1.1 units behind it. `FlameView`'s `Jet Start` (0.6) needs to move back to match.
- **Export:** use rendered frames like `Sandbox_Onion`, or bake the procedural materials to textures and test how the 3D model sorts and shades in the 2D renderer.

## The flame in Unity (#81)

![In Sandbox_Onion: low and full throttle, bending in a turn, boost, slingshot, orbit flare, stunned, magenta skin](preview_flame_unity.png)

- **`CelFlame.shader`** draws the three bands and the moving tongues. It copies the look of the drawings here, but uses no texture.
- **`FlameView`** on `Ship.prefab` sets its reach and cone from `FlamePush`, so the fire follows the push area in cruise, boost and the orbit flare. The faint fan under it shows the exact area.
- **Where it starts:** `Jet Start` on `FlameView`. It fits the current ship in the prefab, and the dragon in `Sandbox_Onion`, which sets its own value (1.7, just inside the tail tip at 2.1).
- **Bend:** the tip lags up to 12 degrees behind a turn. Only the drawing bends; the push area stays straight.
- **Colours:** orange when soft, white-gold in a boost, blue in a slingshot, a white flash on a clang, then a short grey sputter while stunned. They're all on `FlameView` in the Inspector. The MAGENTA FLAME skin replaces the orange.
- **Fallback:** a phone that can't run the shader gets the old jet sprite in the same colours.
