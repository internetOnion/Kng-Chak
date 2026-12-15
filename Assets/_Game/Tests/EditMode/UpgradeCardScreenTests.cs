using System.Collections.Generic;
using KngChak.Data;
using KngChak.Flow;
using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class UpgradeCardScreenTests
    {
        private UpgradeTestUtil _util;
        private GameObject _go;
        private UpgradeCardScreen _screen;
        private List<UpgradeDefinition> _offer;
        private readonly List<UpgradeDefinition> _picked = new List<UpgradeDefinition>();

        [SetUp]
        public void SetUp()
        {
            _util = new UpgradeTestUtil();
            _offer = new List<UpgradeDefinition>
            {
                _util.Card("Extra Tank", UpgradeFamily.General),
                _util.Card("Long Flame", UpgradeFamily.Flame),
                _util.Card("Shield Plating", UpgradeFamily.General, maxStacks: 1),
            };
            _go = new GameObject("Cards");
            _screen = _go.AddComponent<UpgradeCardScreen>();   // no GameFlow or UpgradeManager: driven directly
            _screen.Build();
            _picked.Clear();
            _screen.Picked += _picked.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            _util.Cleanup();
        }

        [Test]
        public void Shows_the_heading_and_one_card_per_offer()
        {
            Assert.IsTrue(_screen.Show(2, _offer, _ => 0, 0f));

            Assert.IsTrue(_screen.IsShowing);
            Assert.AreEqual("WAVE 2 CLEARED", _screen.Heading);
            Assert.AreEqual(3, _screen.Cards.Count);
            Assert.AreEqual("Long Flame", _screen.Cards[1].NameLabel);
        }

        [Test]
        public void An_empty_offer_shows_nothing()
        {
            Assert.IsFalse(_screen.Show(1, new List<UpgradeDefinition>(), null, 0f));
            Assert.IsFalse(_screen.IsShowing);
        }

        [Test]
        public void Cards_sit_in_a_centred_row()
        {
            _screen.Show(1, _offer, null, 0f);
            _screen.Tick(1f);   // dealt in

            float left = _screen.Cards[0].Rect.anchoredPosition.x;
            float right = _screen.Cards[2].Rect.anchoredPosition.x;
            Assert.AreEqual(0f, left + right, 0.01f);
            Assert.AreEqual(0f, _screen.Cards[1].Rect.anchoredPosition.x, 0.01f);
        }

        [Test]
        public void A_tap_during_the_delay_picks_nothing()
        {
            _screen.Show(1, _offer, null, 0f);

            _screen.Press(0, 0.3f);
            Assert.IsFalse(_screen.Release(0, 0.7f));   // pressed too early, even though released after the delay
            Assert.IsEmpty(_picked);
        }

        [Test]
        public void A_tap_after_the_delay_picks_that_card()
        {
            _screen.Show(1, _offer, null, 0f);

            _screen.Press(1, UpgradeCardScreen.TapDelay + 0.1f);
            Assert.IsTrue(_screen.Release(1, UpgradeCardScreen.TapDelay + 0.2f));

            Assert.AreEqual(new[] { _offer[1] }, _picked);
        }

        [Test]
        public void Sliding_off_the_card_cancels()
        {
            _screen.Show(1, _offer, null, 0f);

            _screen.Press(0, 1f);
            Assert.IsFalse(_screen.Release(1, 1.1f));
            Assert.IsFalse(_screen.Release(-1, 1.2f));
            Assert.IsEmpty(_picked);
        }

        [Test]
        public void Only_one_pick_and_the_screen_closes_after_the_pulse()
        {
            _screen.Show(1, _offer, null, 0f);
            _screen.Press(0, 1f);
            _screen.Release(0, 1.1f);

            _screen.Press(2, 1.15f);
            Assert.IsFalse(_screen.Release(2, 1.2f));
            Assert.IsTrue(_screen.IsShowing);   // still pulsing

            _screen.Tick(1.1f + UpgradeCardScreen.PulseTime);
            Assert.IsFalse(_screen.IsShowing);
            Assert.AreEqual(1, _picked.Count);
        }

        [Test]
        public void Picking_completes_the_pick_in_GameFlow()
        {
            var flowGo = new GameObject("GameFlow");
            try
            {
                var flow = flowGo.AddComponent<GameFlow>();
                typeof(UpgradeCardScreen).GetField("_flow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(_screen, flow);
                flow.UpgradePick = new AlwaysPick(_screen, _offer);
                flow.Play();
                typeof(GameFlow).GetMethod("HandleWaveCleared", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(flow, new object[] { 1 });
                Assert.AreEqual(GameFlow.State.UpgradePick, flow.Current);

                _screen.Press(0, 1f);
                _screen.Release(0, 1.1f);
                _screen.Tick(2f);

                Assert.AreEqual(GameFlow.State.Playing, flow.Current);
            }
            finally
            {
                Object.DestroyImmediate(flowGo);
                Time.timeScale = 1f;
            }
        }

        [Test]
        public void Stack_line_reads_pips_or_once()
        {
            Assert.AreEqual("ONCE", UpgradeCardView.Stacks(0, 1));
            Assert.AreEqual("○○", UpgradeCardView.Stacks(0, 2));
            Assert.AreEqual("●○", UpgradeCardView.Stacks(1, 2));
        }

        [Test]
        public void Each_family_has_its_colour()
        {
            Assert.AreEqual(UpgradeCardView.Flame, UpgradeCardView.FamilyColor(UpgradeFamily.Flame));
            Assert.AreEqual(UpgradeCardView.Spear, UpgradeCardView.FamilyColor(UpgradeFamily.Spear));
            Assert.AreEqual(UpgradeCardView.Orbit, UpgradeCardView.FamilyColor(UpgradeFamily.Orbit));
            Assert.AreEqual(UpgradeCardView.General, UpgradeCardView.FamilyColor(UpgradeFamily.General));
        }

        // Opens the screen with a fixed offer at time 0, as GameFlow would through the UpgradeManager.
        private class AlwaysPick : IUpgradePick
        {
            private readonly UpgradeCardScreen _screen;
            private readonly List<UpgradeDefinition> _offer;
            public AlwaysPick(UpgradeCardScreen screen, List<UpgradeDefinition> offer) { _screen = screen; _offer = offer; }
            public bool PickAfter(int wave) => true;
            public bool Open(int wave) => _screen.Show(wave, _offer, null, 0f);
            public void Close() => _screen.Close();
            public int EmptyPoolHeal => 5;
        }
    }
}
