# UI art (#94)

**Kng Chak** is Khmer for a spinning blade. The logo shows one: a blade made of dragon scales around a dragon's eye, with the dragon circling it.

![The logo, with the blade spinning](preview_logo.gif)

![The title screen](preview_title.png)

![The game screen](preview_game.png)

![Every piece](preview_pieces.png)

These are mock-ups put together from the sprites, not Unity screenshots. The title screen's layout has changed since: the logo is centred, with How to Play, Play and Settings in one row at the bottom.

## Sprites
All in `sprites/`, at twice the UI size: 2 px = 1 unit of the 1920 x 1080 canvas. Import them with **Pixels Per Unit 200**, so the canvas shows them at the right size.

| Sprite | Use |
|---|---|
| `kc_ui_logo_eye`, `_blade`, `_fire`, `_name` | The logo in layers, back to front. Spin the blade; it turns round its own middle |
| `kc_ui_button`, `kc_ui_button_main` | Every button, and the orange one for each screen's main action (Play, Resume, Play again). Image Type **Sliced**, border 80 px on all sides, smallest size 96 x 96 |
| `kc_ui_play` | The icon for the Play button, in place of the word. It goes in the middle of a `kc_ui_button_main` |
| `kc_ui_settings` | A gear. Not used now: the title's Settings button has the word, to match How to Play on the other side of Play |
| `kc_ui_plus`, `kc_ui_minus` | The volume steps in Settings, in place of the typed + and −, which sit too low |
| `kc_ui_pause`, `kc_ui_pause_pressed` | The pause button |
| `kc_ui_hp_frame` | Behind the HP bar, with the planet badge |
| `kc_ui_hp_fill` | The HP fill. Greys, to tint |
| `kc_ui_hp_shield` | Over the fill. Image Type **Tiled**, border 6 px left and right |
| `kc_ui_hp_marks` | Over both: a mark at each quarter |
| `kc_ui_radar_frame` | Over the edge of the 300-unit radar |
| `kc_ui_mouse`, `kc_ui_phone` | The How to Play controls page. The left mouse button is orange for boost, the right one blue for brake. The game adds the lines, labels, thumbs and pause button |
| `kc_ui_icon_app` | The app icon, 1024 px |
| `kc_ui_icon_android_front`, `_back` | The same in two layers, for Android's adaptive icon |

`sprites/ui_layout.json` has each sprite's size and where its middle goes (x right, y up, in canvas units), measured from:
- **Logo:** the middle of the blade. On the title screen the whole logo is centred at 85% size, with its middle 180 from the top.
- **HP bar:** the top left of the fill.
- **Pause:** the top left of the button.
- **Play, Settings, plus and minus icons:** the middle of their button, with Play 3 units to the right so it looks centred.
- **Radar:** the middle of the radar.
- **Mouse and phone:** the top left of the body (the cable goes up from there).

## In the game
![The title, game, pause and settings screens in Unity](preview_in_unity.png)

- The game's copies are in `Assets/_Game/Art/UI`. The asset `Assets/_Game/Resources/UiArt` lists them, and every screen takes its art from there. To swap a sprite, change it in `UiArt`.
- The four logo sprites are imported uncompressed: compression draws faint lines around them.
- If a sprite is missing, that screen falls back to its flat shapes and words.
- The app icon isn't set in the Player Settings yet.

## Good to know
- The light on the scales is painted in from the top left, so the shadows turn with the blade. Fast spins hide it.
- The upgrade cards and icons aren't here, because upgrades are on hold.

## Where it comes from
Everything is drawn by the scripts in `source/`, with no photos or bought packs. The dragon is a render of our own ship. The fonts are Atomic Age and Jost (both under the Open Font License).

To rebuild: run `source/make_eye.py` and `source/make_blade.py` for the eye and the blade, then the command at the top of `source/export_ui.py`.
