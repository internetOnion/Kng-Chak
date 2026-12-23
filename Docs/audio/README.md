# Sound effects (#87) and music (#88)

Everything is made from scratch by two Python scripts (they need numpy), so there is nothing to license or credit. Rebuild with:

    python Docs/audio/source/make_sfx.py
    python Docs/audio/source/make_music.py

## Sound effects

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
| `inferno_explode` | the Inferno is beaten; `victory` follows 1.2 seconds later |
| `victory`, `game_over` | the run is won or lost |
| `click` | a menu button is pressed |

## Music
In `Assets/_Game/Audio/Music/`, 32 kHz stereo. Every track loops without a gap.

| Track | Plays |
|---|---|
| `menu` | on the title and results screens |
| `wave_1` | in every wave: beat, bass and pads |
| `wave_2` | added in wave 2: snare and fast notes |
| `wave_3` | added in wave 3 and in endless: the main tune |
| `boss` | during the Inferno |

The three wave tracks are layers: they are the same length and always play together, and `GameMusic` turns each one up when its wave starts.

## In Unity
- `GameSounds` plays the effects and `GameMusic` the music. They make themselves when the game starts, so no scene needs a component.
- `Assets/_Game/Resources/SoundBank.asset` lists every clip with its volume. Change the balance there.
- `KngChakMixer` has an SFX and a Music group. Their volumes follow the player's settings.
