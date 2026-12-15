using System;
using System.Reflection;
using KngChak.Data;
using KngChak.Ship;
using KngChak.Upgrades;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    public class RunUpgradesTests
    {
        private UpgradeTestUtil _u;
        private RunUpgrades _run;

        [SetUp]
        public void SetUp()
        {
            _u = new UpgradeTestUtil();
            _run = new RunUpgrades();
        }

        [TearDown]
        public void TearDown()
        {
            SetActiveStats(null);
            _u.Cleanup();
        }

        [Test]
        public void Empty_run_returns_the_base_value_for_every_stat()
        {
            foreach (StatId stat in Enum.GetValues(typeof(StatId)))
                Assert.AreEqual(7.5f, _run.Apply(stat, 7.5f), stat.ToString());
        }

        [Test]
        public void No_UpgradeManager_in_the_scene_gives_base_values()
        {
            SetActiveStats(null);
            Assert.AreEqual(10f, UpgradeManager.Stats.Apply(StatId.FlameReach, 10f));
        }

        [Test]
        public void Add_adds_a_flat_amount_per_stack()
        {
            var tip = _u.Card("Tempered Tip", UpgradeFamily.Spear, 2,
                new StatModifier(StatId.SpearWindow, ModifierOp.Add, 0.3f));

            _run.Take(tip);
            Assert.AreEqual(1.3f, _run.Apply(StatId.SpearWindow, 1f), 1e-5f);
            _run.Take(tip);
            Assert.AreEqual(1.6f, _run.Apply(StatId.SpearWindow, 1f), 1e-5f);
        }

        [Test]
        public void Percents_add_up_rather_than_multiply()
        {
            var hose = _u.Card("Long Hose", UpgradeFamily.Flame, 2,
                new StatModifier(StatId.FlameReach, ModifierOp.Percent, 20f));

            _run.Take(hose);
            _run.Take(hose);

            Assert.AreEqual(14f, _run.Apply(StatId.FlameReach, 10f), 1e-4f); // ×1.4, not ×1.44
        }

        [Test]
        public void Adds_apply_before_percents()
        {
            var add = _u.Card("Add", UpgradeFamily.General, 1, new StatModifier(StatId.FlameReach, ModifierOp.Add, 2f));
            var pct = _u.Card("Pct", UpgradeFamily.Flame, 1, new StatModifier(StatId.FlameReach, ModifierOp.Percent, 50f));

            _run.Take(pct);
            _run.Take(add);

            Assert.AreEqual(18f, _run.Apply(StatId.FlameReach, 10f), 1e-4f); // (10 + 2) × 1.5
        }

        [Test]
        public void Upgrade_only_changes_its_own_stat()
        {
            var hose = _u.Card("Long Hose", UpgradeFamily.Flame, 2,
                new StatModifier(StatId.FlameReach, ModifierOp.Percent, 20f));

            _run.Take(hose);

            Assert.AreEqual(10f, _run.Apply(StatId.FlameCone, 10f));
        }

        [Test]
        public void Result_never_goes_below_zero()
        {
            var cut = _u.Card("Cut", UpgradeFamily.Orbit, 2,
                new StatModifier(StatId.SlingshotCooldown, ModifierOp.Percent, -70f));

            _run.Take(cut);
            _run.Take(cut);

            Assert.AreEqual(0f, _run.Apply(StatId.SlingshotCooldown, 2f));
        }

        [Test]
        public void Take_past_max_stacks_throws_and_IsMaxed_is_true_at_the_cap()
        {
            var once = _u.Card("Shockwave", UpgradeFamily.Spear, 1,
                new StatModifier(StatId.ShockwaveRadius, ModifierOp.Add, 4f));

            Assert.IsFalse(_run.IsMaxed(once));
            _run.Take(once);

            Assert.IsTrue(_run.IsMaxed(once));
            Assert.AreEqual(1, _run.Stacks(once));
            Assert.Throws<InvalidOperationException>(() => _run.Take(once));
            Assert.AreEqual(4f, _run.Apply(StatId.ShockwaveRadius, 0f)); // the failed Take changed nothing
        }

        [Test]
        public void Reset_clears_everything()
        {
            var tank = ExtraTank();
            _run.Take(tank);
            _run.Take(tank);

            _run.Reset();

            Assert.AreEqual(0, _run.Stacks(tank));
            Assert.AreEqual(0, _run.Owned.Count);
            Assert.AreEqual(0f, _run.Apply(StatId.ExtraBoostSegments, 0f));
        }

        [Test]
        public void Extra_Tank_adds_one_boost_of_fuel_per_stack_to_the_ship()
        {
            var config = _u.Track(ScriptableObject.CreateInstance<ShipConfig>());
            SetField(config, "<FuelMax>k__BackingField", 100f);
            SetField(config, "<BoostCost>k__BackingField", 30f);
            var ship = _u.Track(new GameObject("Ship")).AddComponent<ShipController>();
            SetField(ship, "_config", config);

            var tank = ExtraTank();
            SetActiveStats(_run);

            Assert.AreEqual(100f, ship.MaxFuel);
            _run.Take(tank);
            Assert.AreEqual(130f, ship.MaxFuel);
            _run.Take(tank);
            Assert.AreEqual(160f, ship.MaxFuel);

            _run.Reset(); // a new run
            Assert.AreEqual(100f, ship.MaxFuel);
        }

        private UpgradeDefinition ExtraTank() =>
            _u.Card("Extra Tank", UpgradeFamily.Spear, 2,
                new StatModifier(StatId.ExtraBoostSegments, ModifierOp.Add, 1f));

        // EditMode tests don't run OnEnable, so point UpgradeManager.Stats at a run by hand
        private static void SetActiveStats(RunUpgrades run)
        {
            var field = typeof(UpgradeManager).GetField("s_active", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field, "UpgradeManager.s_active not found");
            field.SetValue(null, run);
        }

        private static void SetField(UnityEngine.Object target, string name, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(name);
            Assert.IsNotNull(prop, $"no serialized field {name} on {target.GetType().Name}");
            switch (value)
            {
                case float f: prop.floatValue = f; break;
                case UnityEngine.Object o: prop.objectReferenceValue = o; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
