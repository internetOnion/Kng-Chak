# Kng Chak

Kng Chak is a 2D mobile arcade game. A space fire brigade defends its home planet from falling rocks: fly the dragon ship, push rocks with its flame, break them before they hit, and chain combos. One run is an "emergency call" of 3 long waves that ends with the Inferno boss. After beating it, you can keep going in endless mode until the planet is lost.

- **Platform:** phones in landscape (main target), PC for testing
- **Engine:** Unity 6, Universal 2D (URP)
- **Team:** 4 people (see [CONTRIBUTING](CONTRIBUTING.md#areas-and-owners))

## Requirements

| Tool        | Version / notes                                                                        |
| ----------- | -------------------------------------------------------------------------------------- |
| Unity       | **6000.3.8f1** exactly (install it from Unity Hub, with Android and iOS Build Support) |
| Git         | any recent version                                                                     |
| Git LFS     | needed: all images and sounds are stored with LFS                                      |
| Code editor | VS Code with the **Unity** extension (or Rider)                                        |
| .NET SDK    | needed by VS Code for code hints                                                       |

Using a different Unity version will upgrade the project files and break them for everyone else. If Hub asks to change the version, say no.

## Open the project

1. Do the **first-day setup** in [CONTRIBUTING.md](CONTRIBUTING.md#first-day-setup-every-computer) first (Git LFS, Smart Merge).
2. Clone the repo:
   ```bash
   git clone https://github.com/internetOnion/Kng-Chak.git
   ```
3. In Unity Hub: **Add → Add project from disk** and pick the `Kng-Chak` folder. Open it with **6000.3.8f1**.
4. The first open takes a few minutes while Unity builds its `Library` cache.
5. Open the scene `Assets/_Game/_Scenes/Arena` and press Play.

## Folder map

Everything we make lives in `Assets/_Game/`. Don't put files directly in `Assets/`.

| Folder            | What goes in it                                                             |
| ----------------- | --------------------------------------------------------------------------- |
| `Art/`            | Sprites, split into `Backgrounds`, `Planets`, `Rocks`, `Ships`, `UI`, `VFX` |
| `Audio/`          | Music, sound effects and the audio mixer                                    |
| `Data/`           | Data assets: `ArenaConfig`, `CombatConfig`, `ShipConfig`, `Rocks/`, `Waves/`, and the ship controls (`Ship`) |
| `Fonts/`          | Font files and TextMeshPro font assets                                      |
| `Prefabs/`        | Every object in the game is a prefab (Planet, Ship, rocks, …)               |
| `Resources/`      | Assets the code loads by itself: `Backdrop`, `SoundBank`, `UiArt`            |
| `_Scenes/`        | `Arena` (the shared game scene) and `Sandbox/` (one test scene per person)  |
| `Scripts/`        | All C# code (`KngChak.Runtime` assembly), split by area: `Arena`, `Data`, … |
| `Scripts/Editor/` | Editor-only tools (`KngChak.Editor` assembly, never in the phone build)     |
| `Shaders/`        | Shaders for effects (the flame)                                             |
| `Tests/`          | EditMode tests; run them in Unity's Test Runner                             |

Outside `_Game`: `Assets/Settings/` holds the URP and Input System settings (don't move it), and `Docs/` at the repo root holds the team docs.

## Docs and links

- [CONTRIBUTING.md](CONTRIBUTING.md): setup, workflow and team rules. **Read it before your first commit.**
- [Art guide](Docs/kng-chak-art-guide.md): style, palette, sizes, file names, sorting layers
- [Game design document](Docs/kng-chak-gdd.html): the game in a few pages. Open it in a browser from your copy of the repo
- [Upgrade cards spec](Docs/upgrade-cards-spec.md): on hold for now
- [Design doc (Google Doc)](https://docs.google.com/document/d/1-vzbE6LcHQEDjmcx1szRkzakfpakmHI4E8A8iBscnC0/edit): the full game design
- [Web prototype](https://claude.ai/artifact/Lw1S4YxvqTmsVDobWLrnEz): play the design before we build it in Unity

## Credits

- **Nebula background:** adapted from ["Space nebula HDRI panorama 360 skydome"](https://sketchfab.com/3d-models/none-5764c31489ad4504a8e49e1cde22ed3a) by [Aliaksandr.melas](https://sketchfab.com/alexandr.melas), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Cropped and recoloured.
