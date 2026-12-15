using System;
using System.Collections.Generic;
using KngChak.Data;

namespace KngChak.Upgrades
{
    /// <summary>
    /// What has been picked this run, and the maths that applies it on top of base values.
    /// The caller passes in the base value from its own config, so this class never touches a config asset.
    /// </summary>
    public class RunUpgrades
    {
        private readonly Dictionary<UpgradeDefinition, int> _owned = new Dictionary<UpgradeDefinition, int>();

        // per-stat totals of every owned stack, rebuilt on Take and Reset so Apply is a single lookup
        private readonly Dictionary<StatId, (float add, float percent)> _totals = new Dictionary<StatId, (float, float)>();

        /// <summary>Each picked upgrade and how many stacks of it this run has.</summary>
        public IReadOnlyDictionary<UpgradeDefinition, int> Owned => _owned;

        /// <summary>
        /// The stat's value for this run: (base + sum of Adds) × (1 + sum of Percents / 100), never below 0.
        /// With nothing picked it returns the base value.
        /// </summary>
        public float Apply(StatId stat, float baseValue)
        {
            if (!_totals.TryGetValue(stat, out var t)) return baseValue;
            return Math.Max(0f, (baseValue + t.add) * (1f + t.percent / 100f));
        }

        public int Stacks(UpgradeDefinition upgrade) =>
            upgrade != null && _owned.TryGetValue(upgrade, out int n) ? n : 0;

        public bool IsMaxed(UpgradeDefinition upgrade) =>
            upgrade != null && Stacks(upgrade) >= Math.Max(1, upgrade.MaxStacks);

        /// <summary>Adds one stack. Throws if the upgrade is already at its max stacks.</summary>
        public void Take(UpgradeDefinition upgrade)
        {
            if (upgrade == null) throw new ArgumentNullException(nameof(upgrade));
            if (IsMaxed(upgrade))
                throw new InvalidOperationException($"{upgrade.name} is already at {upgrade.MaxStacks} stacks");

            _owned[upgrade] = Stacks(upgrade) + 1;
            foreach (var mod in upgrade.Modifiers)
            {
                _totals.TryGetValue(mod.Stat, out var t);
                if (mod.Op == ModifierOp.Add) t.add += mod.Value;
                else t.percent += mod.Value;
                _totals[mod.Stat] = t;
            }
        }

        /// <summary>Clears every pick. Called when a new run starts.</summary>
        public void Reset()
        {
            _owned.Clear();
            _totals.Clear();
        }
    }
}
