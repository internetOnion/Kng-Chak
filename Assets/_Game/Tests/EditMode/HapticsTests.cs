using System.Collections.Generic;
using KngChak.Flow;
using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class HapticsTests
    {
        private class FakeBackend : IHapticBackend
        {
            public readonly List<HapticKind> Played = new List<HapticKind>();
            public void Vibrate(HapticPulse pulse, HapticKind kind) => Played.Add(kind);
        }

        private FakeBackend _fake;
        private bool _hadPref;
        private int _savedPref;

        [SetUp]
        public void SetUp()
        {
            // keep the player's real setting
            _hadPref = PlayerPrefs.HasKey(Haptics.PrefKey);
            _savedPref = PlayerPrefs.GetInt(Haptics.PrefKey, 1);
            Haptics.Enabled = true;
            _fake = new FakeBackend();
            Haptics.Backend = _fake;
        }

        [TearDown]
        public void TearDown()
        {
            Haptics.Backend = null;
            if (_hadPref) PlayerPrefs.SetInt(Haptics.PrefKey, _savedPref);
            else PlayerPrefs.DeleteKey(Haptics.PrefKey);
        }

        [Test]
        public void Each_moment_vibrates()
        {
            float t = 0f;
            foreach (HapticKind kind in System.Enum.GetValues(typeof(HapticKind)))
            {
                Assert.IsTrue(Haptics.Play(kind, t), kind.ToString());
                t += 1f;
            }
            Assert.AreEqual(4, _fake.Played.Count);
        }

        [Test]
        public void Turning_haptics_off_stops_all_vibration()
        {
            Haptics.Enabled = false;

            Assert.IsFalse(Haptics.Play(HapticKind.PlanetImpact, 0f));
            Assert.IsEmpty(_fake.Played);
        }

        [Test]
        public void The_setting_is_saved()
        {
            Haptics.Enabled = false;
            Assert.AreEqual(0, PlayerPrefs.GetInt(Haptics.PrefKey));
            Assert.IsFalse(Haptics.Enabled);

            Haptics.Enabled = true;
            Assert.IsTrue(Haptics.Enabled);
        }

        [Test]
        public void Breaks_close_together_buzz_once()
        {
            Haptics.Play(HapticKind.Break, 0f);
            Haptics.Play(HapticKind.Break, Haptics.MinGap / 2f);

            Assert.AreEqual(1, _fake.Played.Count);
        }

        [Test]
        public void Breaks_after_the_gap_buzz_again()
        {
            Haptics.Play(HapticKind.Break, 0f);
            Haptics.Play(HapticKind.Break, Haptics.MinGap + 0.01f);

            Assert.AreEqual(2, _fake.Played.Count);
        }

        [Test]
        public void A_stronger_moment_cuts_through_the_gap()
        {
            Haptics.Play(HapticKind.Break, 0f);
            bool played = Haptics.Play(HapticKind.PlanetImpact, 0.01f);

            Assert.IsTrue(played);
            Assert.AreEqual(HapticKind.PlanetImpact, _fake.Played[1]);
        }

        [Test]
        public void Only_a_perfect_break_gets_the_perfect_pulse()
        {
            Assert.AreEqual(HapticKind.Perfect, Haptics.KindForBreak(BreakKind.Perfect));
            Assert.AreEqual(HapticKind.Break, Haptics.KindForBreak(BreakKind.Ram));
            Assert.AreEqual(HapticKind.Break, Haptics.KindForBreak(BreakKind.PushBreak));
            Assert.AreEqual(HapticKind.Break, Haptics.KindForBreak(BreakKind.DiveBreak));
        }

        [Test]
        public void Impact_is_the_longest_and_break_the_lightest()
        {
            var impact = Haptics.PulseFor(HapticKind.PlanetImpact);
            var brk = Haptics.PulseFor(HapticKind.Break);
            foreach (HapticKind kind in System.Enum.GetValues(typeof(HapticKind)))
            {
                Assert.LessOrEqual(Haptics.PulseFor(kind).Milliseconds, impact.Milliseconds);
                Assert.GreaterOrEqual(Haptics.PulseFor(kind).Amplitude, brk.Amplitude);
            }
        }
    }
}
