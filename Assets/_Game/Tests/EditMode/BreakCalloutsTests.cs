using KngChak.Flow;
using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class BreakCalloutsTests
    {
        private GameObject _go;
        private BreakCallouts _callouts;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Callouts");
            _callouts = _go.AddComponent<BreakCallouts>();   // EditMode: Awake doesn't run; handlers build on first use
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void Each_break_kind_has_its_callout()
        {
            Assert.AreEqual("BREAK", BreakCallouts.Label(BreakKind.Ram));
            Assert.AreEqual("PUSH BREAK", BreakCallouts.Label(BreakKind.PushBreak));
            Assert.AreEqual("DIVE", BreakCallouts.Label(BreakKind.DiveBreak));
            Assert.AreEqual("PERFECT", BreakCallouts.Label(BreakKind.Perfect));
        }

        [Test]
        public void Perfect_is_the_biggest_and_ram_the_smallest()
        {
            Assert.Greater(BreakCallouts.FontSize(BreakKind.Perfect), BreakCallouts.FontSize(BreakKind.PushBreak));
            Assert.Greater(BreakCallouts.FontSize(BreakKind.DiveBreak), BreakCallouts.FontSize(BreakKind.Ram));
        }

        [Test]
        public void A_break_shows_a_callout()
        {
            _callouts.RockBroken(BreakKind.PushBreak, null, new Vector2(3f, 4f));

            CollectionAssert.AreEqual(new[] { "PUSH BREAK" }, _callouts.ActiveLabels());
        }

        [Test]
        public void A_heal_in_the_same_frame_goes_on_the_callout()
        {
            _callouts.PlanetHPChanged(80);   // the HP it had before
            _callouts.RockBroken(BreakKind.Perfect, null, Vector2.zero);
            _callouts.PlanetHPChanged(86);

            StringAssert.Contains("+6%", _callouts.ActiveLabels()[0]);
        }

        [Test]
        public void A_heal_raised_just_before_the_break_still_shows()
        {
            _callouts.PlanetHPChanged(80);
            _callouts.PlanetHPChanged(84);
            _callouts.RockBroken(BreakKind.DiveBreak, null, Vector2.zero);

            StringAssert.Contains("+4%", _callouts.ActiveLabels()[0]);
        }

        [Test]
        public void The_heal_for_clearing_a_wave_is_not_credited_to_the_last_break()
        {
            _callouts.PlanetHPChanged(80);
            _callouts.RockBroken(BreakKind.Ram, null, Vector2.zero);
            _callouts.WaveCleared(1);
            _callouts.PlanetHPChanged(90);

            CollectionAssert.AreEqual(new[] { "BREAK" }, _callouts.ActiveLabels());
        }

        [Test]
        public void Spearing_a_cold_rock_says_to_heat_it()
        {
            _callouts.PlanetHPChanged(80);
            _callouts.RockTooCold(Vector2.zero);
            _callouts.PlanetHPChanged(84);

            CollectionAssert.AreEqual(new[] { "HEAT IT FIRST" }, _callouts.ActiveLabels());
        }

        [Test]
        public void Damage_never_shows_as_a_heal()
        {
            _callouts.PlanetHPChanged(80);
            _callouts.RockBroken(BreakKind.Ram, null, Vector2.zero);
            _callouts.PlanetHPChanged(70);

            Assert.AreEqual("BREAK", _callouts.ActiveLabels()[0]);
        }

        [Test]
        public void A_cluster_breaking_reuses_at_most_eight_callouts()
        {
            for (int i = 0; i < 12; i++) _callouts.RockBroken(BreakKind.Ram, null, Vector2.zero);

            Assert.AreEqual(BreakCallouts.MaxCallouts, _callouts.ActiveLabels().Count);
        }

        [Test]
        public void Callouts_punch_in_then_fade_out()
        {
            Assert.AreEqual(BreakCallouts.Punch, BreakCallouts.Scale(0f), 1e-5f);
            Assert.AreEqual(1f, BreakCallouts.Scale(0.5f), 1e-5f);
            Assert.AreEqual(1f, BreakCallouts.Alpha(0.1f));
            Assert.AreEqual(0f, BreakCallouts.Alpha(BreakCallouts.Life));
            Assert.That(BreakCallouts.Alpha((BreakCallouts.FadeFrom + BreakCallouts.Life) / 2f), Is.InRange(0.4f, 0.6f));
        }

        [Test]
        public void Combo_counter_follows_the_chain()
        {
            _callouts.ComboChanged(1);
            Assert.AreEqual("", _callouts.ComboLabel);

            _callouts.ComboChanged(3);
            Assert.AreEqual("3 COMBO", _callouts.ComboLabel);

            _callouts.ComboChanged(0);
            Assert.AreEqual("", _callouts.ComboLabel);
        }

        [Test]
        public void Combo_counter_shows_the_score_multiplier_once_there_is_one()
        {
            _callouts.ComboChanged(5);
            _callouts.ScoreMultiplierChanged(1.5f);
            Assert.AreEqual("5 COMBO  ×1.5", _callouts.ComboLabel);

            _callouts.ComboChanged(10);
            _callouts.ScoreMultiplierChanged(2f);
            Assert.AreEqual("10 COMBO  ×2", _callouts.ComboLabel);

            _callouts.ComboChanged(0);
            _callouts.ScoreMultiplierChanged(1f);
            _callouts.ComboChanged(2);
            Assert.AreEqual("2 COMBO", _callouts.ComboLabel);
        }

        [TestCase(ComboLoss.ColdBreak, "COLD BREAK")]
        [TestCase(ComboLoss.PlanetHit, "PLANET HIT")]
        [TestCase(ComboLoss.TimeUp, "OUT OF TIME")]
        public void Losing_a_combo_says_why(ComboLoss reason, string text)
        {
            _callouts.ComboLost(3, reason);

            StringAssert.StartsWith("COMBO LOST", _callouts.LostLabel);
            StringAssert.Contains(text, _callouts.LostLabel);

            _callouts.ComboChanged(2);   // the counter takes its place back
            Assert.IsEmpty(_callouts.LostLabel);
        }

        [Test]
        public void A_chain_of_one_was_never_shown_so_losing_it_says_nothing()
        {
            _callouts.ComboLost(1, ComboLoss.ColdBreak);
            Assert.IsEmpty(_callouts.LostLabel);
        }

        [Test]
        public void Combo_bar_shows_only_with_the_counter()
        {
            _callouts.ComboChanged(1);
            _callouts.ShowComboTime(1f);
            Assert.IsFalse(_callouts.ShowsComboBar);

            _callouts.ComboChanged(2);
            _callouts.ShowComboTime(0.5f);
            Assert.IsTrue(_callouts.ShowsComboBar);

            _callouts.ComboChanged(0);
            _callouts.ShowComboTime(0f);
            Assert.IsFalse(_callouts.ShowsComboBar);
        }

        [Test]
        public void New_run_clears_the_combo_and_callouts()
        {
            _callouts.ComboChanged(4);
            _callouts.RockBroken(BreakKind.PushBreak, null, Vector2.zero);

            _callouts.ResetRun();

            Assert.AreEqual(0, _callouts.Combo);
            Assert.IsEmpty(_callouts.ActiveLabels());
        }
    }
}
