using System.Reflection;
using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The final UI art (#94) is complete, imported right, and on the screens.</summary>
    public class UiArtTests
    {
        private GameObject _go;

        [SetUp]
        public void SetUp() => _go = new GameObject("Ui");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void Every_sprite_is_set_at_twice_the_canvas_size()
        {
            int sprites = 0;
            foreach (PropertyInfo property in typeof(UiArt).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.PropertyType != typeof(Sprite)) continue;
                var sprite = (Sprite)property.GetValue(UiArt.Current);
                Assert.IsTrue(sprite != null, property.Name + " is empty");
                Assert.AreEqual(200f, sprite.pixelsPerUnit, property.Name);
                sprites++;
            }
            Assert.AreEqual(17, sprites);
        }

        [Test]
        public void Stretching_sprites_have_their_borders()
        {
            Assert.AreEqual(new Vector4(80f, 80f, 80f, 80f), UiArt.Current.Button.border);
            Assert.AreEqual(new Vector4(80f, 80f, 80f, 80f), UiArt.Current.ButtonMain.border);
            Assert.AreEqual(new Vector4(6f, 0f, 6f, 0f), UiArt.Current.HpShield.border);
        }

        [Test]
        public void Title_shows_the_logo_and_icons_instead_of_words()
        {
            _go.AddComponent<TitleScreen>().Build();
            Transform title = _go.transform.Find("TitleCanvas/Title");

            foreach (string layer in new[] { "Eye", "Blade", "Fire", "Name" }) Assert.IsNotNull(title.Find("Logo/" + layer), layer);
            foreach (string button in new[] { "Play", "Settings" })
            {
                Assert.IsNotNull(title.Find(button + "/Icon"), button);
                Assert.IsNull(title.Find(button + "/Label"), button);
            }
        }

        [Test]
        public void Plus_and_minus_sit_in_the_middle_of_their_buttons()
        {
            _go.AddComponent<SettingsPanel>().Build();
            foreach (string button in new[] { "Up", "Down" })
            {
                var icon = (RectTransform)_go.transform.Find("SettingsCanvas/Settings/MUSIC/" + button + "/Icon");
                Assert.AreEqual(new Vector2(0.5f, 0.5f), icon.anchorMin);
                Assert.AreEqual(icon.anchorMin, icon.anchorMax);
                Assert.AreEqual(new Vector2(0.5f, 0.5f), icon.pivot);
                Assert.AreEqual(Vector2.zero, icon.anchoredPosition);
            }
        }

        [Test]
        public void Only_the_main_action_of_the_pause_menu_is_orange()
        {
            var menu = _go.AddComponent<PauseMenu>();
            typeof(PauseMenu).GetMethod("Build", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(menu, null);
            Transform column = _go.transform.Find("PauseCanvas/PauseMenu/Column");

            foreach (string button in new[] { "Resume", "Restart", "Settings", "Quit" })
            {
                Component image = column.Find(button).GetComponent("Image");   // by name: this assembly doesn't reference UnityEngine.UI
                object sprite = image.GetType().GetProperty("sprite").GetValue(image);
                Assert.AreEqual(button == "Resume" ? UiArt.Current.ButtonMain : UiArt.Current.Button, sprite, button);
            }
        }

        [Test]
        public void Hp_bar_draws_frame_then_HP_then_shield_then_marks()
        {
            _go.AddComponent<Hud>().Build();
            Transform bar = _go.transform.Find("HudCanvas/SafeArea/HpBar");

            Assert.Less(bar.Find("Frame").GetSiblingIndex(), bar.Find("HP").GetSiblingIndex());
            Assert.Less(bar.Find("HP").GetSiblingIndex(), bar.Find("Shield").GetSiblingIndex());
            Assert.Less(bar.Find("Shield").GetSiblingIndex(), bar.Find("Marks").GetSiblingIndex());
        }
    }
}
