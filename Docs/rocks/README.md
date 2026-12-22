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

## For the Unity step
- There is no `RockType_Golden` yet (#52). The golden rock assumes `Size` 1.4 and tint `#ffc42e`. If the size changes, change it in `build_rocks.py` and export again.
- Each canvas is 2 × `Size` wide at 32 px per unit, because `Rock.cs` fits the sprite's width to the hit circle. Don't trim it.
- The light is baked from the top left, so the rocks shouldn't spin. Pieces can.
- `Rock.cs` picks a random sprite, so the prime mask and the pieces have to follow the variant it picked.
