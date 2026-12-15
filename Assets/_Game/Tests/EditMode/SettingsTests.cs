using KngChak.Flow;
using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class SettingsTests
    {
        private string _savedPrefix;
        private GameObject _go;
        private SettingsPanel _panel;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            // never touch the player's real settings
            _savedPrefix = Settings.KeyPrefix;
            Settings.KeyPrefix = "kc.test.";
            Settings.Clear();
            _changes = 0;
            Settings.Changed += Count;

            _go = new GameObject("Settings");
            _panel = _go.AddComponent<SettingsPanel>();   // EditMode: Awake doesn't run
            _panel.Build();
        }

        [TearDown]
        public void TearDown()
        {
            Settings.Changed -= Count;
            Object.DestroyImmediate(_go);
            Settings.Clear();
            Settings.KeyPrefix = _savedPrefix;
        }

        private void Count() => _changes++;

        [Test]
        public void Defaults_are_80_percent_and_on()
        {
            Assert.AreEqual(0.8f, Settings.MusicVolume, 1e-5f);
            Assert.AreEqual(0.8f, Settings.SfxVolume, 1e-5f);
            Assert.IsTrue(Settings.Haptics);
            Assert.IsTrue(Settings.AimAssist);
        }

        [Test]
        public void Changes_are_saved_and_announced()
        {
            Settings.AimAssist = false;

            Assert.AreEqual(0, PlayerPrefs.GetInt("kc.test.aimAssist", 1));
            Assert.AreEqual(1, _changes);
        }

        [Test]
        public void Haptics_uses_the_key_the_haptics_code_reads()
        {
            // Haptics (#89) reads "kc.haptics"; with the real prefix this is that key
            Settings.Haptics = false;
            Assert.AreEqual(0, PlayerPrefs.GetInt("kc.test.haptics", 1));
        }

        [Test]
        public void Volume_steps_by_ten_and_stays_in_range()
        {
            Assert.AreEqual(0.9f, Settings.Step(0.8f, 1), 1e-5f);
            Assert.AreEqual(1f, Settings.Step(1f, 1), 1e-5f);
            Assert.AreEqual(0f, Settings.Step(0f, -1), 1e-5f);
            Assert.AreEqual(0.5f, Settings.Step(0.53f, 0), 1e-5f);
        }

        [Test]
        public void Panel_buttons_change_the_settings_and_labels()
        {
            _panel.Open();

            _panel.MusicStep(-1);
            _panel.MusicStep(-1);
            _panel.SfxStep(1);
            _panel.ToggleHaptics();
            _panel.ToggleAimAssist();

            Assert.AreEqual("60%", _panel.MusicLabel);
            Assert.AreEqual("90%", _panel.SfxLabel);
            Assert.AreEqual("OFF", _panel.HapticsLabel);
            Assert.AreEqual("OFF", _panel.AimAssistLabel);
            Assert.AreEqual(0.6f, Settings.MusicVolume, 1e-5f);
        }

        [Test]
        public void Open_and_close()
        {
            Assert.IsFalse(_panel.IsOpen);
            _panel.Open();
            Assert.IsTrue(_panel.IsOpen);
            _panel.Close();
            Assert.IsFalse(_panel.IsOpen);
        }
    }
}
