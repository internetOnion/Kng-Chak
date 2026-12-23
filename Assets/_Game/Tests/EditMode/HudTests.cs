using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class HudTests
    {
        private GameObject _go;
        private Hud _hud;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Hud");
            _hud = _go.AddComponent<Hud>();
            _hud.Build();   // Awake doesn't run in edit mode
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        // ── HP bar ──────────────────────────────────────────────────

        [Test]
        public void Bar_widths_are_HP_and_shield_out_of_100()
        {
            var (hp, shield) = HpBar.Widths(82, 25);
            Assert.AreEqual(0.82f, hp, 1e-5f);
            Assert.AreEqual(0.25f, shield, 1e-5f);
        }

        [Test]
        public void Bar_widths_clamp_to_0_and_1()
        {
            Assert.AreEqual((0f, 0f), HpBar.Widths(-10, -5));
            Assert.AreEqual((1f, 1f), HpBar.Widths(150, 300));
        }

        [Test]
        public void Bar_turns_red_at_low_HP()
        {
            Assert.AreEqual(HpBar.Healthy, HpBar.FillColor(31));
            Assert.AreEqual(HpBar.Low, HpBar.FillColor(30));
        }

        [Test]
        public void HP_event_fills_the_bar_and_shows_the_number()
        {
            _hud.SetHP(40);

            Assert.AreEqual(40, _hud.Bar.HP);
            Assert.AreEqual("40%", _hud.HPLabel);
        }

        [Test]
        public void Shield_shows_only_when_above_zero()
        {
            _hud.SetShield(25);
            Assert.AreEqual("+25", _hud.ShieldLabel);

            _hud.SetShield(0);
            Assert.AreEqual("", _hud.ShieldLabel);
        }

        // ── Wave banner ─────────────────────────────────────────────

        [Test]
        public void Banner_fades_in_holds_and_fades_out()
        {
            float hold = WaveBanner.StartHold;
            Assert.AreEqual(0f, WaveBanner.Alpha(0f, hold));
            Assert.AreEqual(0.5f, WaveBanner.Alpha(WaveBanner.FadeIn / 2f, hold), 1e-5f);
            Assert.AreEqual(1f, WaveBanner.Alpha(WaveBanner.FadeIn + hold / 2f, hold));
            Assert.AreEqual(0f, WaveBanner.Alpha(WaveBanner.FadeIn + hold + WaveBanner.FadeOut, hold), 1e-5f);
        }

        [Test]
        public void Banner_punches_in_and_settles_at_full_size()
        {
            Assert.AreEqual(WaveBanner.Punch, WaveBanner.Scale(0f), 1e-5f);
            Assert.AreEqual(1f, WaveBanner.Scale(WaveBanner.FadeIn), 1e-5f);
        }

        [Test]
        public void Wave_start_shows_the_banner_and_label()
        {
            _hud.WaveStarted(3);

            Assert.AreEqual("WAVE 3", _hud.WaveLabel);
            Assert.AreEqual("WAVE 3", _hud.Banner.Text);
            Assert.IsTrue(_hud.Banner.IsShowing);
        }

        [Test]
        public void Wave_clear_shows_a_clear_banner()
        {
            _hud.WaveCleared(3);

            Assert.AreEqual("WAVE 3 CLEAR", _hud.Banner.Text);
        }

        [Test]
        public void Wave_cleared_banner_shows_the_heal_if_there_is_one()
        {
            _hud.SetWaveHeal(10);
            _hud.WaveCleared(1);
            StringAssert.StartsWith("WAVE 1 CLEAR\n", _hud.Banner.Text);
            StringAssert.Contains("PLANET +10%", _hud.Banner.Text);

            _hud.SetWaveHeal(0);
            _hud.WaveCleared(2);
            Assert.AreEqual("WAVE 2 CLEAR", _hud.Banner.Text);
        }

        [Test]
        public void New_run_resets_score_and_keeps_the_wave_1_banner()
        {
            _hud.AddScore(120);
            _hud.WaveCleared(2);   // left over from the last run
            _hud.WaveStarted(1);   // may be heard before RunStarted

            _hud.ResetRun();

            Assert.AreEqual("SCORE 0", _hud.ScoreLabel);
            Assert.IsTrue(_hud.Banner.IsShowing);
            Assert.AreEqual("WAVE 1", _hud.Banner.Text);
        }

        [Test]
        public void Next_wave_banner_waits_for_the_clear_banner()
        {
            _hud.WaveCleared(1);
            _hud.WaveStarted(2);   // follows straight after the clear

            Assert.AreEqual("WAVE 1 CLEAR", _hud.Banner.Text);
            Assert.AreEqual("WAVE 2", _hud.WaveLabel);

            _hud.Banner.Tick(WaveBanner.FadeIn + WaveBanner.ClearHold + WaveBanner.FadeOut + 0.01f);

            Assert.AreEqual("WAVE 2", _hud.Banner.Text);
            Assert.IsTrue(_hud.Banner.IsShowing);
        }

        // ── Safe area ───────────────────────────────────────────────

        [Test]
        public void Safe_area_becomes_anchors()
        {
            // a 2340×1080 phone with a 100 px notch on the left
            var (min, max) = Hud.SafeAnchors(new Rect(100f, 0f, 2240f, 1080f), new Vector2(2340f, 1080f));

            Assert.AreEqual(100f / 2340f, min.x, 1e-5f);
            Assert.AreEqual(0f, min.y);
            Assert.AreEqual(Vector2.one, max);
        }
    }
}
