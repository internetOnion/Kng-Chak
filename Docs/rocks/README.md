# Rocks (#83)

Dark, craggy stone with pale ridges and round craters, for all 6 rock types in 3 variants each. The craters and cracks light up when a rock is primed, and so do the lines it will break along.

![The six rocks](preview_lineup_normal.png)
![The six rocks, primed](preview_lineup_magenta.png)

To see every variant normal, primed and broken, open `preview.html` in a browser from your copy of the repo.

| Type | Told apart by | Sprite | Pieces |
|---|---|---|---|
| Shard | thin, pointed splinter | 54 px | 2 |
| Rock | craggy boulder with big craters | 90 px | 4 |
| Comet | blue ice, glowing ice in the craters, and a tail | 70 px | 3 |
| Iron | square block of dark metal with smooth dents | 115 px | 3 |
| Cluster | three purple boulders stuck together | 154 px | 3, one per shard it splits into |
| Golden | full of gold nuggets, and the only rock with gold | 90 px | 3 |

## Files
- `source/kc_rocks.blend`: the models, at a lower detail than the renders to keep the file small.
- `source/build_rocks.py`, `source/export_rocks.py`: build everything again. The commands are at the top of each file.
- `sprites/kc_rock_<type>_<a|b|c>.png`: the rock in its own colours. **Don't tint it:** its sprite colour should be white.
- `sprites/..._prime.png`: the crack glow in white, same canvas as the rock. Tint it gold to magenta and lay it on top.
- `sprites/..._piece<n>.png`: break pieces, also in their own colours. `rocks_pieces.json` has each one's offset from the rock's centre, in units.
- `sprites/kc_rock_comet_tail.png`: a separate sprite, so it can turn with the flight direction. It points up; tint it `#2a8fa0`.
- `preview_*.png`: the rocks in game colours.

## In Unity
![Every type in Unity: normal, primed gold, primed magenta, broken](preview_unity.png)

- The sprites are in `Assets/_Game/Art/Rocks/`. Each `RockType_*` asset lists its 3 sprites in `Sprites`, and the prime mask and pieces for each one in `Looks`, in the same order.
- `RockArt` on `Rock.prefab` adds the cracks, the comet's tail and the break pieces. `PrimeGlow` colours the cracks. A cluster's pieces aren't used, because it splits into real shards.
- After exporting again, copy the PNGs over the ones in `Art/Rocks/` and update the piece offsets in `Looks` from `rocks_pieces.json`.
- There is no `RockType_Golden` yet (#52), but its sprites are imported. They assume `Size` 1.4. Give the type a `Tint` of `#ffc42e` for its radar dot. If the size changes, change it in `build_rocks.py` and export again.
- `Tint` only colours the radar dot. A type with `Looks` shows its sprites in their own colours (`SpriteColor`).
- Each canvas is 2 × `Size` wide at 32 px per unit, because `Rock.cs` fits the sprite's width to the hit circle. Don't trim it.
- The light is baked from the top left, so the rocks shouldn't spin. Pieces can.
