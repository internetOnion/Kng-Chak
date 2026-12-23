using KngChak.Flow;
using KngChak.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The one-time tips and the on-screen touch controls, on the real Hud prefab.</summary>
    public class PlayRemindersTests
    {
        private string _savedPrefix;
        private GameObject _go;
        private PlayTips _tips;
        private TouchControls _touch;

        [SetUp]
        public void SetUp()
        {
            _savedPrefix = Settings.KeyPrefix;
            Settings.KeyPrefix = "kc.test.";   // never touch the player's save
            PlayTips.ForgetAll();
            Make();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            PlayTips.ForgetAll();
            Settings.KeyPrefix = _savedPrefix;
        }

        private void Make()
        {
            _go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Hud.prefab"));
            _tips = _go.GetComponent<PlayTips>();
            _touch = _go.GetComponent<TouchControls>();
        }

        private void WaitOutTheTip() => _tips.Tick(PlayTips.Hold + PlayTips.Gap);

        [Test]
        public void A_tip_shows_once_even_after_a_restart_of_the_game()
        {
            _tips.RockPrimed();
            StringAssert.Contains("GLOWING", _tips.Showing);

            WaitOutTheTip();
            _tips.RockPrimed();
            Assert.IsEmpty(_tips.Showing);

            Object.DestroyImmediate(_go);
            Make();
            _tips.RockPrimed();
            Assert.IsEmpty(_tips.Showing);
        }

        [Test]
        public void A_tip_that_finds_another_one_up_comes_back_later()
        {
            _tips.RockPrimed();
            _tips.PlanetHit(8);
            StringAssert.Contains("GLOWING", _tips.Showing);
            Assert.IsFalse(PlayTips.WasSeen(PlayTips.Tip.PlanetHit));

            WaitOutTheTip();
            _tips.PlanetHit(8);
            StringAssert.Contains("HEAL THE PLANET", _tips.Showing);
        }

        [Test]
        public void Tips_wait_until_the_wave_banner_is_gone()
        {
            var hud = _go.GetComponent<Hud>();
            hud.WaveStarted(1);
            _tips.RockPrimed();
            Assert.IsEmpty(_tips.Showing);

            hud.Banner.Hide();
            _tips.RockPrimed();
            StringAssert.Contains("GLOWING", _tips.Showing);
        }

        [Test]
        public void A_tip_cut_off_by_the_wave_banner_comes_back_later()
        {
            var hud = _go.GetComponent<Hud>();
            _tips.RockPrimed();
            hud.WaveCleared(1);
            _tips.Tick(0.1f);
            Assert.IsEmpty(_tips.Showing);
            Assert.IsFalse(PlayTips.WasSeen(PlayTips.Tip.GlowingRock));

            hud.Banner.Hide();
            _tips.RockPrimed();
            StringAssert.Contains("GLOWING", _tips.Showing);
        }

        [Test]
        public void Only_a_cold_break_brings_the_cold_break_tip()
        {
            _tips.RockBroken(BreakKind.PushBreak, null, Vector2.zero);
            Assert.IsEmpty(_tips.Showing);
            _tips.RockBroken(BreakKind.Ram, null, Vector2.zero);
            StringAssert.Contains("HEAT ROCKS", _tips.Showing);
        }

        [Test]
        public void Every_tip_has_words()
        {
            foreach (PlayTips.Tip tip in System.Enum.GetValues(typeof(PlayTips.Tip))) Assert.IsNotEmpty(PlayTips.TextFor(tip));
        }

        [Test]
        public void Stick_follows_the_thumb_and_the_knob_stays_inside_it()
        {
            var origin = new Vector2(Screen.width * 0.3f, Screen.height * 0.4f);
            _touch.ShowStick(true, origin, origin + Vector2.right * Screen.height, 0.12f);

            Assert.AreEqual(_touch.StickSize * 0.5f, Vector2.Distance(_touch.StickAt, _touch.KnobAt), 0.5f);
            Assert.Greater(_touch.KnobAt.x, _touch.StickAt.x);
        }

        [Test]
        public void A_lifted_thumb_says_the_ship_brakes_once_the_player_has_steered()
        {
            _touch.ShowStick(false, Vector2.zero, Vector2.zero, 0.12f);
            Assert.AreEqual("STEER", _touch.StickLabel);

            _touch.ShowStick(true, Vector2.one * 50f, Vector2.one * 60f, 0.12f);
            Assert.IsEmpty(_touch.StickLabel);

            _touch.ShowStick(false, Vector2.zero, Vector2.zero, 0.12f);
            Assert.AreEqual("BRAKING", _touch.StickLabel);
        }

        [Test]
        public void Boost_ring_dims_without_fuel()
        {
            _touch.ShowBoost(true);
            float ready = _touch.BoostAlpha;
            _touch.ShowBoost(false);
            Assert.Less(_touch.BoostAlpha, ready);
        }
    }
}
