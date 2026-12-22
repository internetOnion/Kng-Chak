# Dragon ship (#80)

The ship is a dragon whose tail burns into the flame. `kc_dragon_realistic.blend` is the look we're going with. In the game it's a set of frames rendered from that file.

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

## In Unity

![In the game: cruise, the dash roll with the spear out, wings opening, stunned](preview_unity.png)

- **Frames, not 3D:** `kc_ship_dragon_cruise` (24 frames) and `kc_ship_dragon_dash` (15 for the roll, 8 to open the wings again) in `Assets/_Game/Art/Ships/`. They're rendered from the top camera at 48 px per world unit. This way there are no materials to bake, and it sorts like any other sprite.
- **`ShipArt`** on `Ship.prefab` picks the frame. The roll plays once and holds its last frame if the boost or dive lasts longer.
- **Spear cue:** a lance of light (`kc_ship_spear`) grows on the snout while `IsSpearOut` is true. The GOLD NOSE skin makes it gold.
- **Stunned:** `ShipController` tints the dragon grey.
- **Hitbox:** unchanged, and the wings don't count.
- **Flame:** starts 1.7 units behind the ship's centre, just inside the tail tip at 2.1. In game it's a shader (#81).

## The flame in Unity (#81)

![Soft at low and full throttle, bending in a turn, boost, slingshot, orbit flare, stunned, magenta skin](preview_flame_unity.png)

- **`CelFlame.shader`** draws the three bands and the moving tongues. It copies the look of the drawings here, but uses no texture.
- **`FlameView`** on `Ship.prefab` sets its reach and cone from `FlamePush`, so the fire follows the push area in cruise, boost and the orbit flare. The flare starts at the dragon's back instead of its tail. The faint fan under it shows the exact area.
- **Bend:** the tip lags up to 12 degrees behind a turn. Only the drawing bends; the push area stays straight.
- **Colours:** orange when soft, white-gold in a boost, blue in a slingshot, a white flash on a clang, then a short grey sputter while stunned. They're all on `FlameView` in the Inspector. The MAGENTA FLAME skin replaces the orange.
- **Fallback:** a phone that can't run the shader gets the old jet sprite in the same colours.
