# Onion's sandbox art

Puts the finished art from `Docs/` into `Sandbox_Onion`, to test it with the game before it goes into the shared prefabs. Only that scene uses this folder.

The background, planet, rocks, UI and flame are now in the game itself, so only the dragon is still waiting here.

| Script | Art |
|---|---|
| `SandboxBackdrop` | Nebula and two star layers (#86) |
| `SandboxPlanetArt` | Ember's layers, and a shield plate per percent of shield (#82) |
| `SandboxRockArt` | Rock variants, crack glow, comet tail, break pieces (#83) |
| `SandboxShipArt` | Dragon (#80). `FlameView` draws its flame, as in the game |
| `SandboxUiArt` | Logo, buttons and icons on every menu, HP bar, pause button and radar frame (#94) |

The sprites are copies from `Docs/planet`, `Docs/background`, `Docs/rocks` and `Docs/ui`. `kc_ship_*` are frames rendered from `Docs/ship/dragon/kc_dragon_realistic.blend` with its top camera: 48 px per unit for the dragon, 32 for the flame.

## Credit
The nebula is adapted from ["Space nebula HDRI panorama 360 skydome"](https://sketchfab.com/3d-models/none-5764c31489ad4504a8e49e1cde22ed3a) by [Aliaksandr.melas](https://sketchfab.com/alexandr.melas), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). We cropped it and changed its colours.
