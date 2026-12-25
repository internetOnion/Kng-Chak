# Kng Chak

A 2D mobile arcade game about a **space fire brigade**. Rocks are falling on Ember, your home planet, and you fly the brigade's dragon ship. You never shoot: heat the rocks with the flame from your tail, turn around, and boost into them before they hit.

[![Heating a rock and boosting into it, a PERFECT break, a combo, and the Inferno boss blowing up](Docs/demo/preview.gif)](https://github.com/internetOnion/kng-chak/releases/download/v1.0/KngChak-Demo.mp4)

**[▶ Watch the full 2-minute demo](https://github.com/internetOnion/kng-chak/releases/download/v1.0/KngChak-Demo.mp4)** (27 MB, with sound) · **[Download the game](https://github.com/internetOnion/kng-chak/releases/latest)** for Mac or a browser

## Goal

Keep the planet alive through an emergency call of 3 long waves. Along the way, chain combos and break rocks as skilfully as you can for a high score.

## Rules

- **Heat** a rock by pointing your tail at it. The flame also pushes it away. A rock stays hot for 6 seconds after the flame leaves it.
- **Break** a rock by boosting into it nose first. On any other touch the ship flies on through it.
- **Fuel:** a boost costs 30 of 100 fuel. Fuel refills by itself, and breaking a hot rock gives 30 back.
- **Orbit:** fly close to the planet and the ship circles it by itself. Fuel refills 4 times as fast there, and the flame points outward to heat rocks and hold them back.
- **Slingshot:** steer away or boost within 1.5 seconds of entering orbit for a free, fast dive that breaks rocks.
- **Planet HP** starts at 100%, and every rock that lands takes some away. At 0% the run is over. Clearing a wave heals 10%, and healing past 100% builds a shield of up to 25%.
- **Combo:** every 5 combo breaks in a row add 0.5 to the score multiplier, up to ×3. A plain break, a planet hit or 6 seconds without a combo break resets it.

How you break a rock decides what it's worth:

| Break | How | Score | Heals | Combo |
|---|---|---|---|---|
| Plain | Boost into a cold rock | ×1 | 0 | Resets |
| Heated | Heat it, then boost into it | ×2 | 3% | +1 |
| Slingshot | Slingshot into a cold rock | ×2 | 2% | +1 |
| **PERFECT** | Heat it, then slingshot into it | ×3 | 4% | +1 |

## Rocks

| Rock | What's special | Planet damage | Score |
|---|---|---|---|
| Rock | Breaks cold or hot | 8% | 100 |
| Shard | Small and quick, comes out of a Cluster | 4% | 50 |
| Comet | Very fast. Heat it first, which also slows it down | 8% | 150 |
| Iron | Heavy and slow. Heat it first: hitting it cold stuns you | 15% | 200 |
| Cluster | Splits into 3 Shards | 10% | 100 |

## Waves

Each wave has a build-up, a burst from one side, a lull and a fast finale from two sides.

| # | Rocks | What it teaches |
|---|---|---|
| 1 | 26 | Heating rocks, then breaking them to heal the planet |
| 2 | 34 | Comets: heat them first |
| 3 | 40 | Iron and Clusters, with everything else mixed in |

## Controls

| Action | Phone (landscape) | PC |
|---|---|---|
| Steer | Drag your left thumb | Move the mouse: the ship follows the cursor |
| Boost | Tap the right side | Left Mouse |
| Brake | Lift your left thumb | Hold Right Mouse |
| Pause | Button at the top left | Esc, or the button at the top left |

## Technology

- Unity **6000.3.8f1** (use exactly this version) with the Universal Render Pipeline (2D)
- Input System, with one set of actions for touch and mouse
- C#. Gameplay scripts live in `Assets/_Game/Scripts`, and tests are in `Assets/_Game/Tests`
- ScriptableObjects in `Assets/_Game/Data` hold the tuning for the ship, combat, rocks and waves
- Git LFS for images and sounds. Without it, they show up as missing in Unity
- Scenes: `Arena.unity` holds the whole game, menus included. `Sandbox/` has one test scene per person

To run the project:

1. Do the [first-day setup](CONTRIBUTING.md#first-day-setup-every-computer), which covers Git LFS, cloning and Smart Merge.
2. In Unity Hub, choose **Add > Add project from disk**, pick the `Kng-Chak` folder and open it in Unity 6000.3.8f1. If Hub asks to change the version, say no. The first open takes a few minutes.
3. Open `Assets/_Game/_Scenes/Arena.unity` and press Play.

Phone builds need the Android or iOS Build Support module installed in Unity Hub.

### Folders

Everything we make lives in `Assets/_Game/`. Don't put files directly in `Assets/`.

| Folder | What goes in it |
|---|---|
| `Art/` | Sprites, split into `Backgrounds`, `Planets`, `Rocks`, `Ships`, `UI` and `VFX` |
| `Audio/` | Music, sound effects and the audio mixer |
| `Data/` | Tuning assets, rock types, waves and the ship controls |
| `Fonts/` | Font files and TextMeshPro font assets |
| `Prefabs/` | Planet, ship, rock, HUD and menus |
| `Resources/` | Assets the code loads by itself: `Backdrop`, `SoundBank`, `UiArt` |
| `_Scenes/` | `Arena` and the `Sandbox/` scenes |
| `Scripts/` | All C# code, split by area. Editor-only tools go in `Scripts/Editor/` |
| `Shaders/` | The flame shader |
| `Tests/` | EditMode tests. Run them in Unity's Test Runner |

`Assets/Settings/` holds the URP and Input System settings (don't move it). `Docs/` holds the team docs and the art sources.

### Docs

- [CONTRIBUTING.md](CONTRIBUTING.md): setup, workflow and team rules. **Read it before your first commit.**
- [Art guide](Docs/kng-chak-art-guide.md): style, palette, sizes, file names and sorting layers
- [Design doc (Google Doc)](https://docs.google.com/document/d/1-vzbE6LcHQEDjmcx1szRkzakfpakmHI4E8A8iBscnC0/edit): the full game design
- [Upgrade cards spec](Docs/upgrade-cards-spec.md): on hold for now

## Team

| Member | Responsibility |
|---|---|
| Nou Reaksmey | Team lead. Ship, orbit and camera |
| Leu Leaphour | Rocks and waves |
| Rith Sereyrathanak | Combat and combos |
| Chum Kimhak | UI, art and audio |

## Credits

| Asset | Author | Source | Licence | Used for |
|---|---|---|---|---|
| Space nebula HDRI panorama 360 skydome | Aliaksandr.melas | [Sketchfab](https://sketchfab.com/3d-models/none-5764c31489ad4504a8e49e1cde22ed3a), [profile](https://sketchfab.com/alexandr.melas) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Nebula background, cropped and recoloured |
| Atomic Age | Sorkin Type Co | [Google Fonts](https://fonts.google.com/specimen/Atomic+Age) | [OFL 1.1](Assets/_Game/Fonts/AtomicAge/OFL.txt) | Logo and headlines |
| Jost | The Jost Project Authors | [GitHub](https://github.com/indestructible-type/Jost) | [OFL 1.1](Assets/_Game/Fonts/Jost/OFL.txt) | Menu and HUD text |
| TextMesh Pro essentials (with Liberation Sans) | Unity Technologies | Included with Unity | Unity Companion License, [OFL 1.1](<Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt>) for the font | Text rendering |
| Music and sound effects | Kng Chak Team | Generated by the scripts in [`Docs/audio/source`](Docs/audio/source) | Original work | All music and sound effects |
| Ship, planet, rocks, stars and UI art | Kng Chak Team | Blender files and scripts in [`Docs`](Docs) | Original work | All other art |

**AI assistants:** Claude Opus 5.5 and Claude Opus 5.6 by [Anthropic](https://www.anthropic.com), used as assistants during development.
