# Dragon ship (#80)

The ship is a dragon whose tail burns into the flame. `kc_dragon_realistic.blend` is the look we're going with. It's in the game on `Ship.prefab`, as frames rendered from that file: `ShipArt` flaps it in cruise, rolls it in a boost and opens its wings again after it. The sheets are `kc_ship_dragon_cruise` and `kc_ship_dragon_dash` in `Art/Ships`.

| File | What it is |
|---|---|
| `kc_dragon_realistic.blend` | The ship: smooth body with scales, leather wings, horns, and the cel flame |
| `build_dragon_realistic.py` | Builds it and the `preview_real_*.png` renders |
| `kc_dragon.blend`, `build_dragon.py` | The flat first version. It holds the rig and the animation, so the build above needs it |

## How it moves

- **Cruise** (frames 1–48): a slow wave runs from the head to the tail, one for every two wing beats. The chest lifts with the wings, the fingers trail behind the arms, and the body leans from side to side. The tail tip stays on the centre line, so the flame stays inside the push cone.
- **Dash** (from frame 49): the wings fold and the body does one full roll in 14 frames, about the length of a boost (0.45 s). It holds a slight curve, so it corkscrews. The flame turns white-gold.
- **Golden head:** the head turns gold for as long as a boost or slingshot lasts, then goes back to blue as the wings open. Those frames are in `kc_ship_dragon_dash_gold`. `make_gold_head.py` paints them onto the normal dash sheet, so run it again if the frames change.
- The horns keep the same swept-back shape all the time.

## Skins

![In Unity: cruise, the golden head in a boost, wings opening again, and the skins screen](preview_skins.png)

- **MAGENTA FLAME:** colours on `FlameView`, no extra art.
- Players choose it in **Settings → Ship skins** (`SkinsPanel`). `Cosmetics` saves what is earned and worn.
- **A new skin** needs a line in `Cosmetics.Catalogue` and its `HowToEarn` text, its look in `FlameView` (or `ShipArt` for the dragon itself), and its picture in `SkinsPanel.BuildCard`.

## Rebuild

Made with Blender 5.3. No add-ons needed. Run them in this order from the project folder:

```bash
blender -b --factory-startup -P Docs/ship/dragon/build_dragon.py
blender -b --factory-startup -P Docs/ship/dragon/build_dragon_realistic.py
```

Both read materials or the flame from `Docs/ship/source/build_ship.py`.

## Still open

- **Spear:** the ship shows no spear, on purpose. The roll, the golden head and the white-gold flame are the signs of a boost.
- **Hitbox:** the wings span 4.4 units and the collider is 1 unit wide. Decide if the wings count.

## The flame in Unity (#81)

![In Sandbox_Onion: low and full throttle, bending in a turn, boost, slingshot, orbit flare, stunned, magenta skin](preview_flame_unity.png)

- **`CelFlame.shader`** draws the three bands and the moving tongues. It copies the look of the drawings here, but uses no texture.
- **`FlameView`** on `Ship.prefab` sets its reach and cone from `FlamePush`, so the fire follows the push area in cruise, boost and the orbit flare. The faint fan under it shows the exact area.
- **Where it starts:** `Jet Start` on `FlameView`. It's 1.7, just inside the dragon's tail tip at 2.1.
- **Bend:** the tip lags up to 12 degrees behind a turn. Only the drawing bends; the push area stays straight.
- **Colours:** orange when soft, white-gold in a boost, blue in a slingshot, a white flash on a clang, then a short grey sputter while stunned. They're all on `FlameView` in the Inspector. The MAGENTA FLAME skin replaces the orange.
- **Fallback:** a phone that can't run the shader gets the old jet sprite in the same colours.
