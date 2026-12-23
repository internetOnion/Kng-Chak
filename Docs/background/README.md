# Background: nebula and stars (#86)

![The background behind the game](preview_screen.png)

## Layers, back to front
| Sprite | Moves | Size |
|---|---|---|
| `kc_bg_ember_nebula` | follows the camera, with a very slow drift | 2048 x 1024 px, shown about 170 units wide |
| `kc_bg_stars_far` | slow parallax | 1024 px, repeats without a seam |
| `kc_bg_stars_near` | faster parallax | 1024 px, repeats without a seam |

- The nebula is one section of a larger panorama, busy at the sides and dark near the middle. Its bright spots are toned down so that rocks, primed cracks and the flame stay in front.
- The stars are white on a clear background, so Unity can tint and fade them.

## In Unity
![The background and the edge ripple in the game](preview_unity.png)

- `Resources/Backdrop.prefab` holds every layer. `Backdrop` adds it to any scene with an `ArenaCamera` when the game starts, so no scene needs it placed.
- The nebula follows the camera with a slow drift, and grows on extra wide screens so its edge never shows. The stars lag behind for parallax.
- `EdgeRipple` draws the arena edge from code: an arc that brightens as the ship gets close, and ripples when it touches.

## Credit
The nebula is adapted from ["Space nebula HDRI panorama 360 skydome"](https://sketchfab.com/3d-models/none-5764c31489ad4504a8e49e1cde22ed3a) by [Aliaksandr.melas](https://sketchfab.com/alexandr.melas), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). We cropped it and changed its colours. The licence needs this credit to stay with the game too. The stars are our own.

## Rebuild
The command is at the top of `source/build_background.py`. It needs the original picture, which isn't in the repo because it's 20 MB.
