using System;
using KngChak.Flow;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Tracks the planet's health as an integer percentage (0–100), plus a shield built from overheal.
    /// Lives on the Planet prefab. Also raises GameEvents.PlanetHit, GameEvents.ShieldChanged and GameEvents.GameOver.
    /// </summary>
    public class PlanetHealth : MonoBehaviour
    {
        private const int MaxHP = 100; // HP is a percentage

        // shortcut: the cap is a field here; read it from the run values once #76 lands (Shield Plating raises it to 35)
        [SerializeField] private int _shieldCap = 25; // most shield overheal can build, in percent of max HP

        /// <summary>Current HP as a percentage (0–100).</summary>
        public int HP { get; private set; } = MaxHP;

        /// <summary>True once HP has reached 0.</summary>
        public bool IsDead => HP <= 0;

        /// <summary>Shield in percent of max HP (0 to the cap). Heal above full HP builds it; damage drains it before HP.</summary>
        public int Shield { get; private set; }

        /// <summary>
        /// Raised whenever HP changes.
        /// Parameter: new HP value (0–100).
        /// </summary>
        public event Action<int> HPChanged;

        /// <summary>
        /// Raised once when HP reaches 0.
        /// </summary>
        public event Action Died;

        void OnEnable()
        {
            GameEvents.OnRunStarted += ResetHealth;
            GameEvents.OnReturnedToTitle += ResetHealth;
            GameEvents.OnPlanetHealRequested += Heal;
            // If the planet was off when a run started, it missed RunStarted and would stay dead.
            // Only reset a dead planet, so turning it off and on mid-run doesn't heal it.
            if (IsDead) ResetHealth();
        }

        void OnDisable()
        {
            GameEvents.OnRunStarted -= ResetHealth;
            GameEvents.OnReturnedToTitle -= ResetHealth;
            GameEvents.OnPlanetHealRequested -= Heal;
        }

        /// <summary>
        /// Back to full HP for a new run. Called on GameEvents.RunStarted and ReturnedToTitle.
        /// </summary>
        public void ResetHealth()
        {
            HP = MaxHP;
            HPChanged?.Invoke(HP);
            GameEvents.PlanetHPChanged(HP);
            SetShield(0);
        }

        /// <summary>
        /// Takes <paramref name="amount"/> percent of damage: the shield soaks it up first, the rest comes off HP.
        /// Clamps to 0 and fires <see cref="Died"/> on the killing hit.
        /// Ignores amounts of 0 or less.
        /// </summary>
        public void TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return;
            int soaked = Mathf.Min(Shield, amount);
            if (soaked > 0) SetShield(Shield - soaked);
            int left = amount - soaked;
            if (left > 0)
            {
                HP = Mathf.Max(HP - left, 0);
                HPChanged?.Invoke(HP);
                GameEvents.PlanetHPChanged(HP);
            }
            GameEvents.PlanetHit(amount);
            if (IsDead)
            {
                Died?.Invoke();
                GameEvents.GameOver();
            }
        }

        /// <summary>
        /// Restores HP by <paramref name="amount"/> percent. Whatever goes past 100 builds the shield, up to its cap.
        /// Does nothing if dead or for amounts of 0 or less.
        /// </summary>
        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            int healed = Mathf.Min(amount, MaxHP - HP);
            if (healed > 0)
            {
                HP += healed;
                HPChanged?.Invoke(HP);
                GameEvents.PlanetHPChanged(HP);
            }
            int shield = Mathf.Min(Shield + amount - healed, _shieldCap);
            if (shield != Shield) SetShield(shield);
        }

        private void SetShield(int shield)
        {
            Shield = shield;
            GameEvents.ShieldChanged(Shield);
        }
    }
}
