# Sound effects (#87)

All sounds are made from scratch by `source/make_sfx.py` (Python with numpy), so there is nothing to license or credit. Rebuild them with:

    python Docs/audio/source/make_sfx.py

They land in `Assets/_Game/Audio/Sfx/` as 44.1 kHz mono WAV files.

| Sound | Plays when |
|---|---|
| `engine_loop`, `flame_loop` | the ship is flying; both follow the throttle |
| `boost`, `slingshot` | a boost or a slingshot dive starts |
| `rock_primed` | the flame heats a rock |
| `rock_break`, `rock_split`, `perfect` | a rock breaks, a cluster splits, a PERFECT break |
| `clang` | the spear hits iron that isn't heated |
| `planet_hit`, `low_hp` | the planet is hit, or drops to 25% HP |
| `combo_up`, `combo_lost` | the combo chain grows or resets (#64) |
| `wave_start`, `wave_clear` | a wave starts or is cleared |
| `victory`, `game_over` | the run is won or lost |
| `click` | a menu button is pressed |

## In Unity
- `GameSounds` plays everything. It makes itself when the game starts, so no scene needs a component.
- `Assets/_Game/Resources/SoundBank.asset` lists each clip with its volume. Change the balance there.
- `KngChakMixer` has an SFX and a Music group. Their volumes follow the player's settings.
