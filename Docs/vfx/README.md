# Effects (#85)

![Every effect in the game, just after it starts and a moment later](preview_unity.png)

From left to right: ram, push break, dive break, PERFECT, boost, clang, planet impact, shield hit, slingshot dive. The second row is the same effect a moment later. In the last picture the dive also breaks a rock. The picture is older than the slice, and still shows the round boost ring and a thin trail behind the dive that are gone now.

| Effect | Shows when |
|---|---|
| Flash and sparks | a rock breaks. Ice white for a ram, white-gold for a push break, blue for a dive break |
| Bigger flash, ring and more sparks | a PERFECT: magenta and white, with gold sparks |
| Cone behind the tail, in the shape of the flame | a boost starts (white-gold), or a slingshot dive (blue) |
| White flash and steel sparks | the spear hits iron that isn't heated |
| Fire, dust and a ring | a rock hits the planet. More damage makes it bigger |
| Cyan ring and plate shards | the shield takes the hit. If the shield breaks, the fire shows too |
| Slice: a magenta cut, curved like the front of the flame, that thins and fades out | the flame makes a rock hot (primes it), and again if it cooled down first |

## In Unity
- **`GameEffects`** (`Resources/GameEffects.prefab`) adds itself when the game starts, like `GameSounds`, so no scene needs it. It listens to `GameEvents`, and reads the ship for the boost.
- **To change the look,** open the prefab. Colours, sizes and spark counts for each break are on `GameEffects`; timing is on the particle systems.
- **Cheap on phones:** the particle systems share one texture and one material, and have at most 298 particles between them. Nothing uses blending that adds light.
- `RockPrimed` doesn't say which rock, so the slice looks for the hot rock that wasn't sliced yet.
- `PlanetHit` doesn't say where the hit was, so the effect looks for the rock that just landed. A hit without a rock (the Inferno) shows one ring round the planet.

## Rebuild the sheet
`Assets/_Game/Art/VFX/kc_vfx_sheet.png` is white, so Unity can tint it. It's drawn by a script (needs Pillow and numpy):

    python Docs/vfx/source/build_vfx.py
