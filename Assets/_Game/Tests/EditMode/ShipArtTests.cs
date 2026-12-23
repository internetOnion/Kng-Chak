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
            Assert.AreEqual("kc_ship_dragon_dash_0", Shown);
            _art.Refresh(10.21f);
            Assert.AreEqual("kc_ship_dragon_dash_6", Shown);
            _art.Refresh(13f); // a long dive holds the last frame
            Assert.AreEqual("kc_ship_dragon_dash_14", Shown);

            SetBoosting(false);
            _art.Refresh(14f);
            Assert.AreEqual("kc_ship_dragon_dash_15", Shown);
            _art.Refresh(15f);
            StringAssert.StartsWith("kc_ship_dragon_cruise_", Shown);
        }

        [Test]
        public void Gold_nose_shows_the_same_frames_in_gold()
        {
            Cosmetics.Earn(Milestone.FlawlessClear);
            Cosmetics.Equip(ShipPart.Nose, Cosmetics.GoldNose);
            _art.WearSkin(); // OnEnable's job, which doesn't run in edit mode

            _art.Refresh(100f);
            StringAssert.StartsWith("kc_ship_dragon_cruise_gold_", Shown);
            SetBoosting(true);
            _art.Refresh(110f);
            Assert.AreEqual("kc_ship_dragon_dash_gold_0", Shown);
            SetBoosting(false);
            _art.Refresh(114f);
            Assert.AreEqual("kc_ship_dragon_dash_gold_15", Shown);

            Cosmetics.Equip(ShipPart.Nose, Cosmetics.Default);
            _art.WearSkin();
            _art.Refresh(120f);
            StringAssert.DoesNotContain("gold", Shown);
        }

        [Test]
        public void Every_frame_has_a_gold_twin_of_the_same_shape()
        {
            foreach (string set in new[] { "Cruise", "Roll", "Unfold" })
            {
                Sprite[] plain = Frames("_" + set.ToLowerInvariant());
                Sprite[] gold = Frames("_gold" + set);
                Assert.AreEqual(plain.Length, gold.Length);
                for (int i = 0; i < plain.Length; i++)
                {
                    Assert.AreEqual(plain[i].name.Replace("_dragon_cruise_", "_dragon_cruise_gold_").Replace("_dragon_dash_", "_dragon_dash_gold_"), gold[i].name);
                    Assert.AreEqual(plain[i].rect, gold[i].rect);
                    Assert.AreEqual(plain[i].pivot, gold[i].pivot);
                    Assert.AreEqual(plain[i].pixelsPerUnit, gold[i].pixelsPerUnit);
                }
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
                Assert.AreEqual("Save the planet without it getting hit", panel.CardText(Cosmetics.GoldNose));

                Skin gold = System.Array.Find(Cosmetics.Catalogue, s => s.Id == Cosmetics.GoldNose);
                panel.Press(gold); // locked: refused
                Assert.IsFalse(Cosmetics.IsWorn(gold));
                Assert.AreEqual(0, changes);

                Cosmetics.Earn(Milestone.FlawlessClear);
                panel.Open();
                Assert.AreEqual("WEAR", panel.CardText(Cosmetics.GoldNose));
                panel.Press(gold);
                Assert.IsTrue(Cosmetics.IsWorn(gold));
                Assert.AreEqual("TAKE OFF", panel.CardText(Cosmetics.GoldNose));
                panel.Press(gold);
                Assert.AreEqual(Cosmetics.Default, Cosmetics.Equipped(ShipPart.Nose));
                Assert.AreEqual(2, changes);
                Assert.AreEqual("Break a rock with a PERFECT", panel.CardText(Cosmetics.MagentaFlame)); // still locked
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
