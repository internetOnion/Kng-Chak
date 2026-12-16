using System.Collections.Generic;
using KngChak.Data;
using KngChak.Flow;
using UnityEngine;

namespace KngChak.Upgrades
{
    /// <summary>
    /// Owns this run's upgrades: resets them on RunStarted, draws the offer after a wave, and applies a pick.
    /// One in the scene. Gameplay code reads values through the static <see cref="Stats"/>:
    /// <code>float reach = UpgradeManager.Stats.Apply(StatId.FlameReach, _config.FlameReach);</code>
    /// With no UpgradeManager in the scene (a sandbox), Stats is empty and every value is its base value.
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        private static readonly RunUpgrades Empty = new RunUpgrades();
        private static RunUpgrades s_active;

        /// <summary>This run's upgrades, or an empty set when there's no UpgradeManager in the scene.</summary>
        public static RunUpgrades Stats => s_active ?? Empty;

        [SerializeField] private UpgradePool _pool;
        [Tooltip("0 = a new random seed every run. Set it to a seed from the log to replay that run's offers.")]
        [SerializeField] private int _fixedSeed;

        private readonly RunUpgrades _run = new RunUpgrades();
        private System.Random _random;

        public UpgradePool Pool => _pool;
        public int Seed { get; private set; }

        private void OnEnable()
        {
            if (s_active != null && s_active != _run)
                Debug.LogWarning("More than one UpgradeManager is enabled; the newest one wins.", this);
            s_active = _run;
            GameEvents.OnRunStarted += StartRun;
            if (_random == null) NewSeed();
        }

        private void OnDisable()
        {
            GameEvents.OnRunStarted -= StartRun;
            if (s_active == _run) s_active = null;
        }

        /// <summary>The cards to show after a wave. Empty when every card is maxed (heal instead).</summary>
        public List<UpgradeDefinition> DrawOffer() =>
            CardDrawer.Draw(_pool, _run, _pool != null ? _pool.CardsPerPick : 0, _random);

        /// <summary>Adds a stack of the picked card and raises GameEvents.UpgradeTaken.</summary>
        public void Take(UpgradeDefinition card)
        {
            _run.Take(card);
            GameEvents.UpgradeTaken(card);
        }

        private void StartRun()
        {
            _run.Reset();
            NewSeed();
        }

        private void NewSeed()
        {
            Seed = _fixedSeed != 0 ? _fixedSeed : System.Environment.TickCount;
            _random = new System.Random(Seed);
            Debug.Log($"[Upgrades] run seed {Seed}", this);
        }
    }
}
