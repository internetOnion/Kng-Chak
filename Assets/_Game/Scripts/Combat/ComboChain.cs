using KngChak.Data;
using KngChak.Flow;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Lives on the Ship. Counts combo breaks in a row (Push Break, Dive Break, PERFECT) and raises
    /// GameEvents.ComboChanged. A plain ram, a planet hit, a new run, or ComboWindow seconds
    /// without a combo break puts the chain back to 0. The longer the chain, the higher the score multiplier.
    /// The countdown stops when a wave is cleared, until the first combo break of the next one.
    /// </summary>
    public class ComboChain : MonoBehaviour
    {
        [SerializeField] private CombatConfig _config;

        private float _timeLeft; // counts down to the reset; every combo break refills it
        private bool _paused;    // between waves: no rock is close enough to break, so the chain waits
        private float _multiplier = 1f; // the last one raised

        /// <summary>Combo breaks in the chain now.</summary>
        public int Count { get; private set; }

        private void OnEnable()
        {
            GameEvents.OnRockBroken += HandleRockBroken;
            GameEvents.OnPlanetHit += HandlePlanetHit;
            GameEvents.OnWaveCleared += PauseCountdown;
            GameEvents.OnRunStarted += ResetForRun;
        }

        private void OnDisable()
        {
            GameEvents.OnRockBroken -= HandleRockBroken;
            GameEvents.OnPlanetHit -= HandlePlanetHit;
            GameEvents.OnWaveCleared -= PauseCountdown;
            GameEvents.OnRunStarted -= ResetForRun;
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>Counts the combo window down by <paramref name="dt"/> seconds and resets the chain at 0.</summary>
        public void Tick(float dt)
        {
            if (Count == 0 || _paused) return;
            _timeLeft -= dt;
            if (_timeLeft <= 0f) ResetChain();
        }

        private void HandleRockBroken(BreakKind kind, RockTypeDefinition rockType, Vector2 position)
        {
            if (kind == BreakKind.Ram)
            {
                ResetChain();
                return;
            }
            _paused = false;
            _timeLeft = _config.ComboWindow;
            SetCount(Count + 1);
        }

        private void HandlePlanetHit(int damage) => ResetChain();

        // A plain ram or a planet hit still ends the chain while the countdown is stopped
        private void PauseCountdown(int waveNumber) => _paused = true;

        private void ResetForRun()
        {
            _paused = false;
            ResetChain();
        }

        private void ResetChain()
        {
            if (Count > 0) SetCount(0);
        }

        private void SetCount(int count)
        {
            Count = count;
            GameEvents.ComboChanged(count);

            float multiplier = _config.ComboMultiplier(count);
            if (Mathf.Approximately(multiplier, _multiplier)) return;
            _multiplier = multiplier;
            GameEvents.ScoreMultiplierChanged(multiplier);
        }
    }
}
