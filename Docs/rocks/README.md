# Rocks (#83)

Faceted stone with a crack network, for all 6 rock types in 3 variants each. The cracks run along the facet edges, so the same lines are the dark cracks, the prime mask and the break lines.

![The six rocks](preview_lineup_normal.png)
![The six rocks, primed](preview_lineup_magenta.png)

To see every variant normal, primed and broken, open `preview.html` in a browser from your copy of the repo.

| Type | Told apart by | Sprite | Pieces |
|---|---|---|---|
| Shard | long, pointed splinter | 54 px | 2 |
| Rock | chunky boulder | 90 px | 4 |
| Comet | round ice ball with a tail | 70 px | 3 |
| Iron | straight-edged slab with bolts | 115 px | 3 |
| Cluster | three shards on a dark core | 154 px | 3, one per shard it splits into |
| Golden | five-pointed star nugget | 90 px | 3 |

## Files
- `source/kc_rocks.blend`: the models. Each break piece is its own object, and the glow (`*_prime`) is hidden.
- `source/build_rocks.py`, `source/export_rocks.py`: build everything again. The commands are at the top of each file.
- `sprites/kc_rock_<type>_<a|b|c>.png`: the rock in greyscale, tinted by `RockType.Tint`.
- `sprites/..._prime.png`: the crack glow in white, same canvas as the rock. Tint it gold to magenta and lay it on top.
- `sprites/..._piece<n>.png`: break pieces. `rocks_pieces.json` has each one's offset from the rock's centre, in units.
- `sprites/kc_rock_comet_tail.png`: a separate sprite, so it can turn with the flight direction. It points up; tint it `#2a8fa0`.
- `preview_*.png`: the rocks in game colours.

## In Unity
![Every type in Unity: normal, primed gold, primed magenta, broken](preview_unity.png)

- The sprites are in `Assets/_Game/Art/Rocks/`. Each `RockType_*` asset lists its 3 sprites in `Sprites`, and the prime mask and pieces for each one in `Looks`, in the same order.
- `RockArt` on `Rock.prefab` adds the cracks, the comet's tail and the break pieces. `PrimeGlow` colours the cracks. A cluster's pieces aren't used, because it splits into real shards.
- After exporting again, copy the PNGs over the ones in `Art/Rocks/` and update the piece offsets in `Looks` from `rocks_pieces.json`.
- There is no `RockType_Golden` yet (#52), but its sprites are imported. They assume `Size` 1.4 and tint `#ffc42e`. If the size changes, change it in `build_rocks.py` and export again.
- Each canvas is 2 × `Size` wide at 32 px per unit, because `Rock.cs` fits the sprite's width to the hit circle. Don't trim it.
- The light is baked from the top left, so the rocks shouldn't spin. Pieces can.
