# Style tile: Ember (#23)

Flat vector, following [the art guide](../kng-chak-art-guide.md): 2–3 cel tones, no outlines, light from the top left, and only energy glows.

| File | What it is |
|---|---|
| `kc_styletile_ember.png` | The whole tile: phone screen, rocket parts, rocks, states and palette |
| `kc_styletile_ember_phone.png` | One landscape phone screen, 2340 × 1080 at real pixel size. Open it full screen on a phone to check it |
| `*.svg` | The same, as vector. Fonts load from `Assets/_Game/Fonts/` |
| `source/make_styletile.py` | Draws both SVGs from the palette, rock sizes and tints, and arena numbers |

> **Some art has changed since this tile.** The rocket and its two noses are replaced by the [dragon ship](../ship/dragon/README.md), and the [planet](../planet/README.md), [rocks](../rocks/README.md) and [UI](../ui/README.md) have their final art. The colours, sizes and layout here still apply, except for the flame, whose colours are in the [art guide](../kng-chak-art-guide.md).

## What the tile proposes

- **Zoom `camView` 35** (landscape: 35 units from centre to the top edge). That's about 15.4 px per unit: ship ≈ 46 px long, shard ≈ 26 px, iron ≈ 56 px. At 50 the ship is ≈ 32 px. `ArenaConfig.CamView` is now 35.
- **The rocket hull is lit from its centre line**, not the top left: a light strip down the middle and shadow on both edges. The ship turns all the time, so baked top-left light would flip to the wrong side. Rocks and the planet don't rotate their lighting, so they keep top-left light.
- **Rocket parts are separate sprites**: helmet nose (soft), halberd nose (hard), body with porthole, fins, engine grille and the stripe mask. Skins (#80) can swap any part.
- **The comet tail is its own sprite**, so it can point away from the planet while the head spins.
- **Greyscale export, tinted in Unity**: the stripe by heat, and the prime overlay gold → magenta. The planet and the rocks are exported in colour. (The tile proposed tinting the rocks by `RockType.Tint`; the final ones aren't tinted.)
- **HUD at real size** (CanvasScaler 1920 × 1080, match 0.5): pause top left, wave and HP top centre, radar top right, and nothing near the bottom corners where the thumbs are.

## Rebuild

```powershell
python -I Docs/style-tile/source/make_styletile.py Docs/style-tile
```

To render a PNG, open the SVG in Chrome, or run headless Chrome:

```powershell
& "C:\Program Files\Google\Chrome\Application\chrome.exe" --headless=new --hide-scrollbars --virtual-time-budget=4000 --window-size=2460,2300 --screenshot="$PWD\Docs\style-tile\kc_styletile_ember.png" "$PWD\Docs\style-tile\kc_styletile_ember.svg"
```

Use `--window-size=2340,1080` for the phone screen.

## Still open

- Team sign-off on the look.
- Checking `kc_styletile_ember_phone.png` on a real phone.
