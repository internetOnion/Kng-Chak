using System.Collections.Generic;
using System.Reflection;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    // Uses the real Ship prefab and CombatConfig, so a missing component or config fails here too
    public class ComboChainTests
    {
        private readonly List<int> _counts = new List<int>();
        private GameObject _ship;
        private ComboChain _chain;
        private float _window;

        [SetUp]
        public void SetUp()
        {
            _ship = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Ship.prefab"));
            _chain = _ship.GetComponent<ComboChain>();
            _window = AssetDatabase.LoadAssetAtPath<CombatConfig>("Assets/_Game/Data/CombatConfig.asset").ComboWindow;
            Call("OnEnable"); // doesn't run by itself in edit mode
            _counts.Clear();
            GameEvents.OnComboChanged += _counts.Add;
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnComboChanged -= _counts.Add;
            Call("OnDisable");
            Object.DestroyImmediate(_ship);
        }

        [Test]
        public void Every_combo_break_adds_one()
        {
            Break(BreakKind.PushBreak);
            Break(BreakKind.DiveBreak);
            Break(BreakKind.Perfect);

            Assert.AreEqual(3, _chain.Count);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, _counts);
        }

        [Test]
        public void Plain_ram_resets_the_chain()
        {
            Break(BreakKind.PushBreak);
            Break(BreakKind.PushBreak);

            Break(BreakKind.Ram);

            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, _counts);
        }

        [Test]
        public void Planet_hit_resets_the_chain()
        {
            Break(BreakKind.PushBreak);

            GameEvents.PlanetHit(8);

            CollectionAssert.AreEqual(new[] { 1, 0 }, _counts);
        }

        [Test]
        public void New_run_resets_the_chain()
        {
            Break(BreakKind.PushBreak);

            GameEvents.RunStarted();

            CollectionAssert.AreEqual(new[] { 1, 0 }, _counts);
        }

        [Test]
        public void Chain_runs_out_after_the_window_and_a_combo_break_restarts_it()
        {
            Assert.Greater(_window, 0f);
            Break(BreakKind.PushBreak);
            _chain.Tick(_window * 0.9f);
            Break(BreakKind.PushBreak); // refills the window
            _chain.Tick(_window * 0.9f);
            Assert.AreEqual(2, _chain.Count);

            _chain.Tick(_window * 0.2f);

            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, _counts);
        }

        [Test]
        public void Chain_waits_between_waves_until_the_next_combo_break()
        {
            Break(BreakKind.PushBreak);
            GameEvents.WaveCleared(1);
            _chain.Tick(_window * 5f);
            Assert.AreEqual(1, _chain.Count);

            Break(BreakKind.PushBreak); // the countdown runs again from here
            Assert.AreEqual(2, _chain.Count);
            _chain.Tick(_window * 1.1f);

            Assert.AreEqual(0, _chain.Count);
        }

        [Test]
        public void Planet_hit_between_waves_still_resets_the_chain()
        {
            Break(BreakKind.PushBreak);
            GameEvents.WaveCleared(1);

            GameEvents.PlanetHit(8);

            Assert.AreEqual(0, _chain.Count);
        }

        [Test]
        public void Multiplier_is_raised_only_when_it_changes()
        {
            var multipliers = new List<float>();
            System.Action<float> onMultiplier = multipliers.Add;
            GameEvents.OnScoreMultiplierChanged += onMultiplier;
            try
            {
                for (int i = 0; i < 11; i++) Break(BreakKind.PushBreak);
                Break(BreakKind.Ram);
            }
            finally
            {
                GameEvents.OnScoreMultiplierChanged -= onMultiplier;
            }

            CollectionAssert.AreEqual(new[] { 1.5f, 2f, 1f }, multipliers);
        }

        [Test]
        public void Losing_the_chain_says_how_long_it_was_and_why()
        {
            var lost = new List<(int, ComboLoss)>();
            System.Action<int, ComboLoss> onLost = (count, reason) => lost.Add((count, reason));
            GameEvents.OnComboLost += onLost;
            try
            {
                Break(BreakKind.PushBreak);
                Break(BreakKind.PushBreak);
                Break(BreakKind.Ram);
                Break(BreakKind.Ram);          // no chain left to lose
                Break(BreakKind.PushBreak);
                GameEvents.PlanetHit(8);
                Break(BreakKind.PushBreak);
                _chain.Tick(_window * 1.1f);
                Break(BreakKind.PushBreak);
                GameEvents.RunStarted();       // a new run isn't a loss
            }
            finally
            {
                GameEvents.OnComboLost -= onLost;
            }

            CollectionAssert.AreEqual(new[] { (2, ComboLoss.ColdBreak), (1, ComboLoss.PlanetHit), (1, ComboLoss.TimeUp) }, lost);
        }

        [Test]
        public void Time_left_drains_and_refills()
        {
            Assert.AreEqual(0f, _chain.TimeLeft01);
            Break(BreakKind.PushBreak);
            Assert.AreEqual(1f, _chain.TimeLeft01, 1e-4f);
            _chain.Tick(_window * 0.75f);
            Assert.AreEqual(0.25f, _chain.TimeLeft01, 1e-4f);
            Break(BreakKind.PushBreak);
            Assert.AreEqual(1f, _chain.TimeLeft01, 1e-4f);
        }

        [Test]
        public void No_event_when_there_is_no_chain_to_reset()
        {
            Break(BreakKind.Ram);
            GameEvents.PlanetHit(8);
            _chain.Tick(100f);

            Assert.IsEmpty(_counts);
        }

        private static void Break(BreakKind kind) => GameEvents.RockBroken(kind, null, Vector2.zero);

        private void Call(string method) =>
            typeof(ComboChain).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_chain, null);
    }
}
