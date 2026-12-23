using System;
using KngChak.Data;
using UnityEngine;

namespace KngChak.Flow
{
    /// <summary>
    /// Central event hub for game-wide signals.
    /// Systems fire events here; UI, audio, and other systems subscribe here.
    /// No system should reach into another system's scripts directly.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>
        /// Fired once when the player breaks a rock.
        /// Parameters: how it was broken, the rock's type, and where it broke (world position).
        /// Producers: Rock
        /// Consumers: WaveManager, HUD, Audio, Haptics, BreakCallouts, ShipController (fuel back)
        /// </summary>
        public static event Action<BreakKind, RockTypeDefinition, Vector2> OnRockBroken;
        public static void RockBroken(BreakKind kind, RockTypeDefinition rockType, Vector2 position) => OnRockBroken?.Invoke(kind, rockType, position);

        /// <summary>
        /// Fired when a rock enters its cracked / about-to-break state.
        /// Producers: Rock
        /// Consumers: Audio, VFX
        /// </summary>
        public static event Action OnRockPrimed;
        public static void RockPrimed() => OnRockPrimed?.Invoke();

        /// <summary>
        /// Fired whenever the combo chain changes: up by 1 on a combo break, back to 0 when it resets.
        /// Parameter: the chain count now.
        /// Producers: ComboChain
        /// Consumers: BreakCallouts (combo counter), Audio
        /// </summary>
        public static event Action<int> OnComboChanged;
        public static void ComboChanged(int count) => OnComboChanged?.Invoke(count);

        /// <summary>
        /// Fired just after ComboChanged(0) when the player loses the chain. Not fired for a new run.
        /// Parameters: how long the chain was, and why it ended.
        /// Producers: ComboChain
        /// Consumers: BreakCallouts ("COMBO LOST")
        /// </summary>
        public static event Action<int, ComboLoss> OnComboLost;
        public static void ComboLost(int count, ComboLoss reason) => OnComboLost?.Invoke(count, reason);

        /// <summary>
        /// Fired when the combo chain gets long enough to raise the score multiplier, and when the chain resets.
        /// Parameter: the multiplier now, 1 for no bonus.
        /// Producers: ComboChain
        /// Consumers: BreakCallouts (combo counter)
        /// </summary>
        public static event Action<float> OnScoreMultiplierChanged;
        public static void ScoreMultiplierChanged(float multiplier) => OnScoreMultiplierChanged?.Invoke(multiplier);

        /// <summary>
        /// Fired when a rock reaches the planet and is removed (not broken by the player).
        /// A wave is cleared once every rock is either broken or landed.
        /// Producers: Rock
        /// Consumers: WaveManager
        /// </summary>
        public static event Action OnRockLanded;
        public static void RockLanded() => OnRockLanded?.Invoke();

        /// <summary>
        /// Fired when the ship rams an iron rock without breaking it.
        /// Producers: ShipRam (#60, not raised yet)
        /// Consumers: Haptics, Audio
        /// </summary>
        public static event Action OnRockClanged;
        public static void RockClanged() => OnRockClanged?.Invoke();

        /// <summary>
        /// Fired when the spear hits a rock that has to be heated (primed) before it can break.
        /// Parameter: where the rock is (world position).
        /// Producers: ShipRam
        /// Consumers: BreakCallouts
        /// </summary>
        public static event Action<Vector2> OnRockTooCold;
        public static void RockTooCold(Vector2 position) => OnRockTooCold?.Invoke(position);

        /// <summary>
        /// Fired when the player earns score.
        /// Parameter: points added.
        /// Producers: ShipRam
        /// Consumers: HUD (score), Audio
        /// </summary>
        public static event Action<int> OnScoreAdded;
        public static void ScoreAdded(int points) => OnScoreAdded?.Invoke(points);

        /// <summary>
        /// Fired when a rock collides with and damages the planet.
        /// Parameter: damage dealt, in HP percent.
        /// Producers: PlanetHealth
        /// Consumers: HUD (HP bar), Audio, Camera shake, Haptics
        /// </summary>
        public static event Action<int> OnPlanetHit;
        public static void PlanetHit(int damage) => OnPlanetHit?.Invoke(damage);

        /// <summary>
        /// Fired at the beginning of each wave.
        /// Parameter: the wave number, starting at 1.
        /// Producers: RockSpawner
        /// Consumers: HUD (wave number), Audio
        /// </summary>
        public static event Action<int> OnWaveStarted;
        public static void WaveStarted(int waveNumber) => OnWaveStarted?.Invoke(waveNumber);

        /// <summary>
        /// Fired just before WaveStarted.
        /// Parameter: the hint for that wave, e.g. about a new rock type. Empty when it has none.
        /// Producers: RockSpawner
        /// Consumers: HUD (wave banner)
        /// </summary>
        public static event Action<string> OnWaveHint;
        public static void WaveHint(string hint) => OnWaveHint?.Invoke(hint);

        /// <summary>
        /// Fired just before WaveCleared.
        /// Parameter: how much the planet heals for clearing the wave, in HP percent. 0 when it doesn't.
        /// Producers: RockSpawner (it asks for the heal itself through PlanetHealRequested, after WaveCleared)
        /// Consumers: HUD (wave banner)
        /// </summary>
        public static event Action<int> OnWaveHeal;
        public static void WaveHeal(int amount) => OnWaveHeal?.Invoke(amount);

        /// <summary>
        /// Fired when every rock in the wave has spawned and none is left in flight.
        /// Parameter: the wave number, starting at 1.
        /// Producers: RockSpawner
        /// Consumers: WaveDirector, GameFlow (asks for the next wave), HUD, Audio
        /// </summary>
        public static event Action<int> OnWaveCleared;
        public static void WaveCleared(int waveNumber) => OnWaveCleared?.Invoke(waveNumber);

        /// <summary>
        /// Fired when the game is ready for the next wave, e.g. after the upgrade pick.
        /// Ignored while a wave is still playing and after the last wave.
        /// Producers: GameFlow
        /// Consumers: WaveDirector
        /// </summary>
        public static event Action OnNextWaveRequested;
        public static void NextWaveRequested() => OnNextWaveRequested?.Invoke();

        /// <summary>
        /// Fired once, when the last wave of the run is cleared. The boss or the end of the run starts here.
        /// WaveCleared is fired for the last wave too.
        /// Producers: WaveDirector
        /// Consumers: GameFlow (starts the Inferno, or ends the run until the boss exists)
        /// </summary>
        public static event Action OnAllWavesCleared;
        public static void AllWavesCleared() => OnAllWavesCleared?.Invoke();

        /// <summary>
        /// Fired when the player keeps going after a win: the same run carries on with endless waves.
        /// Ignored until the last wave of the run is cleared.
        /// Producers: GameFlow (the win screen's Keep going button)
        /// Consumers: WaveDirector
        /// </summary>
        public static event Action OnEndlessRequested;
        public static void EndlessRequested() => OnEndlessRequested?.Invoke();

        /// <summary>True when something (WaveDirector) can carry the run on into endless. Without it, the win screen doesn't offer it.</summary>
        public static bool HasEndless => OnEndlessRequested != null;

        /// <summary>
        /// Fired when planet HP reaches zero. Game is lost.
        /// Producers: PlanetHealth
        /// Consumers: GameOverUI, Audio
        /// </summary>
        public static event Action OnGameOver;
        public static void GameOver() => OnGameOver?.Invoke();

        /// <summary>
        /// Fired when a run begins: the first tap on the start screen, or a tap to restart after game over.
        /// Every system resets itself here, ready for wave 1.
        /// Producers: GameFlow
        /// Consumers: PlanetHealth (full HP), ShipController (fuel, speed, position), WaveDirector (clears rocks, starts wave 1), HUD (score back to 0)
        /// </summary>
        public static event Action OnRunStarted;
        public static void RunStarted() => OnRunStarted?.Invoke();

        /// <summary>
        /// Fired when the game goes back to the title, from the pause menu or the results.
        /// Whatever the last run left in the arena is cleared here, so the title shows a clean planet.
        /// Producers: GameFlow
        /// Consumers: PlanetHealth, ShipController, RockSpawner, RockPiece, EdgeRipple
        /// </summary>
        public static event Action OnReturnedToTitle;
        public static void ReturnedToTitle() => OnReturnedToTitle?.Invoke();

        /// <summary>
        /// Fired whenever planet HP changes: damage, heal or reset.
        /// Parameter: the new HP, in percent (0–100).
        /// Producers: PlanetHealth
        /// Consumers: HUD, BreakCallouts (heal on the callout)
        /// </summary>
        public static event Action<int> OnPlanetHPChanged;
        public static void PlanetHPChanged(int hp) => OnPlanetHPChanged?.Invoke(hp);

        /// <summary>
        /// Asks the planet to heal: a combo break, or instead of an upgrade pick when every card is maxed.
        /// Parameter: the heal, in percent of max HP.
        /// Producers: GameFlow, ShipRam (combo breaks)
        /// Consumers: PlanetHealth
        /// </summary>
        public static event Action<int> OnPlanetHealRequested;
        public static void PlanetHealRequested(int amount) => OnPlanetHealRequested?.Invoke(amount);

        /// <summary>
        /// Fired when the last wave is cleared and the Inferno boss should enter.
        /// Producers: GameFlow
        /// Consumers: the Inferno (#54), Music
        /// </summary>
        public static event Action OnInfernoStarted;
        public static void InfernoStarted() => OnInfernoStarted?.Invoke();

        /// <summary>True when something (the Inferno, #54) listens for InfernoStarted. Without it, the last wave ends the run.</summary>
        public static bool HasInferno => OnInfernoStarted != null;

        /// <summary>
        /// Fired when the Inferno is beaten. The run ends with a clear.
        /// Producers: the Inferno (#54)
        /// Consumers: GameFlow, Audio
        /// </summary>
        public static event Action OnInfernoBeaten;
        public static void InfernoBeaten() => OnInfernoBeaten?.Invoke();

        /// <summary>
        /// Fired whenever the planet's shield changes: overheal builds it, damage drains it, a new run clears it.
        /// Parameter: the new shield, in percent of max HP (0 to the shield cap, 25 by default).
        /// Producers: PlanetHealth
        /// Consumers: HUD (shield on the HP bar), shield ring
        /// </summary>
        public static event Action<int> OnShieldChanged;
        public static void ShieldChanged(int shield) => OnShieldChanged?.Invoke(shield);
    }
}
