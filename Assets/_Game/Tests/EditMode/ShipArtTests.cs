using System.Linq;
using System.Reflection;
using KngChak.Flow;
using KngChak.Ship;
using KngChak.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The real ship prefab.</summary>
    public class ShipArtTests
    {
        private GameObject _go;
        private ShipArt _art;
        private string _savedPrefix;
        private string Shown => _go.GetComponent<SpriteRenderer>().sprite.name;

        [SetUp]
        public void SetUp()
        {
            // never touch the player's real save
            _savedPrefix = Cosmetics.KeyPrefix;
            Cosmetics.KeyPrefix = "kc.test.";
            Cosmetics.Clear();
            _go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Ship.prefab"));
            _art = _go.GetComponent<ShipArt>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            Cosmetics.Clear();
            Cosmetics.KeyPrefix = _savedPrefix;
        }

        [Test]
        public void Flaps_in_cruise_and_loops()
        {
            _art.Refresh(100f);
            string first = Shown;
            StringAssert.StartsWith("kc_ship_dragon_cruise_", first);

            _art.Refresh(100.5f);
            Assert.AreNotEqual(first, Shown);
            _art.Refresh(100f + 24f / 15f + 0.001f); // 24 frames at 15 fps
            Assert.AreEqual(first, Shown);
        }

        [Test]
        public void Rolls_in_a_boost_then_opens_its_wings()
        {
            SetBoosting(true);
            _art.Refresh(10f);
            Assert.AreEqual("kc_ship_dragon_dash_gold_0", Shown);
            _art.Refresh(10.21f);
            Assert.AreEqual("kc_ship_dragon_dash_gold_6", Shown);
            _art.Refresh(13f); // a long dive holds the last frame
            Assert.AreEqual("kc_ship_dragon_dash_gold_14", Shown);

            SetBoosting(false);
            _art.Refresh(14f);
            Assert.AreEqual("kc_ship_dragon_dash_15", Shown);
            _art.Refresh(15f);
            StringAssert.StartsWith("kc_ship_dragon_cruise_", Shown);
        }

        [Test]
        public void Head_is_gold_only_in_a_boost()
        {
            foreach (string set in new[] { "_cruise", "_unfold" })
                foreach (Sprite frame in Frames(set)) StringAssert.DoesNotContain("gold", frame.name);

            Sprite[] plain = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Ships/kc_ship_dragon_dash.png").OfType<Sprite>().ToArray();
            Sprite[] roll = Frames("_roll");
            for (int i = 0; i < roll.Length; i++)
            {
                Assert.AreEqual($"kc_ship_dragon_dash_gold_{i}", roll[i].name);
                Sprite twin = plain.Single(p => p.name == $"kc_ship_dragon_dash_{i}"); // the same frame without gold, so nothing jumps
                Assert.AreEqual(twin.rect, roll[i].rect);
                Assert.AreEqual(twin.pivot, roll[i].pivot);
                Assert.AreEqual(twin.pixelsPerUnit, roll[i].pixelsPerUnit);
            }
        }

        private Sprite[] Frames(string field) =>
            (Sprite[])typeof(ShipArt).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_art);

        // ── The skins screen ────────────────────────────────────────

        [Test]
        public void Skins_screen_locks_wears_and_takes_off()
        {
            var go = new GameObject("Skins");
            int changes = 0;
            System.Action count = () => changes++;
            Cosmetics.Changed += count;
            try
            {
                var panel = go.AddComponent<SkinsPanel>();
                panel.Build(null, null);
                panel.Open();
                Assert.AreEqual("Break a rock with a PERFECT", panel.CardText(Cosmetics.MagentaFlame));

                Skin magenta = System.Array.Find(Cosmetics.Catalogue, s => s.Id == Cosmetics.MagentaFlame);
                panel.Press(magenta); // locked: refused
                Assert.IsFalse(Cosmetics.IsWorn(magenta));
                Assert.AreEqual(0, changes);

                Cosmetics.Earn(Milestone.FirstPerfect);
                panel.Open();
                Assert.AreEqual("WEAR", panel.CardText(Cosmetics.MagentaFlame));
                panel.Press(magenta);
                Assert.IsTrue(Cosmetics.IsWorn(magenta));
                Assert.AreEqual("TAKE OFF", panel.CardText(Cosmetics.MagentaFlame));
                panel.Press(magenta);
                Assert.AreEqual(Cosmetics.Default, Cosmetics.Equipped(ShipPart.Flame));
                Assert.AreEqual(2, changes);
            }
            finally
            {
                Cosmetics.Changed -= count;
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Every_skin_says_how_to_earn_it()
        {
            foreach (Skin skin in Cosmetics.Catalogue) Assert.IsNotEmpty(Cosmetics.HowToEarn(skin.EarnedBy), skin.Name);
        }

        private void SetBoosting(bool on) => Set(_go.GetComponent<ShipController>(), "<IsBoosting>k__BackingField", on);

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
