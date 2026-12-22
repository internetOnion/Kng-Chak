using KngChak.Data;
using KngChak.Flow;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Lives on the Ship. Counts combo breaks in a row (Push Break, Dive Break, PERFECT) and raises
    /// GameEvents.ComboChanged. A plain ram, a planet hit, a new run, or ComboWindow seconds
    /// without a combo break puts the chain back to 0.
    /// </summary>
    public class ComboChain : MonoBehaviour
    {
        [SerializeField] private CombatConfig _config;

        private float _timeLeft; // counts down to the reset; every combo break refills it

        /// <summary>Combo breaks in the chain now.</summary>
        public int Count { get; private set; }

        private void OnEnable()
        {
            GameEvents.OnRockBroken += HandleRockBroken;
            GameEvents.OnPlanetHit += HandlePlanetHit;
            GameEvents.OnRunStarted += ResetChain;
        }

        private void OnDisable()
        {
            GameEvents.OnRockBroken -= HandleRockBroken;
            GameEvents.OnPlanetHit -= HandlePlanetHit;
            GameEvents.OnRunStarted -= ResetChain;
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>Counts the combo window down by <paramref name="dt"/> seconds and resets the chain at 0.</summary>
        public void Tick(float dt)
        {
            if (Count == 0) return;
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
            _timeLeft = _config.ComboWindow;
            SetCount(Count + 1);
        }

        private void HandlePlanetHit(int damage) => ResetChain();

        private void ResetChain()
        {
            if (Count > 0) SetCount(0);
        }

        private void SetCount(int count)
        {
            Count = count;
            GameEvents.ComboChanged(count);
        }
    }
}
