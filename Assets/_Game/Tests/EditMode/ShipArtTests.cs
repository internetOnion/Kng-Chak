using System.Reflection;
using KngChak.Combat;
using KngChak.Ship;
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
        private string Shown => _go.GetComponent<SpriteRenderer>().sprite.name;
        private SpriteRenderer Spear => _go.transform.Find("Spear").GetComponent<SpriteRenderer>();

        [SetUp]
        public void SetUp()
        {
            _go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Ship.prefab"));
            _art = _go.GetComponent<ShipArt>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void Flaps_in_cruise_and_loops()
        {
            _art.Refresh(100f, 0.02f);
            string first = Shown;
            StringAssert.StartsWith("kc_ship_dragon_cruise_", first);

            _art.Refresh(100.5f, 0.02f);
            Assert.AreNotEqual(first, Shown);
            _art.Refresh(100f + 24f / 15f + 0.001f, 0.02f); // 24 frames at 15 fps
            Assert.AreEqual(first, Shown);
        }

        [Test]
        public void Rolls_in_a_boost_then_opens_its_wings()
        {
            SetBoosting(true);
            _art.Refresh(10f, 0.02f);
            Assert.AreEqual("kc_ship_dragon_dash_0", Shown);
            _art.Refresh(10.21f, 0.02f);
            Assert.AreEqual("kc_ship_dragon_dash_6", Shown);
            _art.Refresh(13f, 0.02f); // a long dive holds the last frame
            Assert.AreEqual("kc_ship_dragon_dash_14", Shown);

            SetBoosting(false);
            _art.Refresh(14f, 0.02f);
            Assert.AreEqual("kc_ship_dragon_dash_15", Shown);
            _art.Refresh(15f, 0.02f);
            StringAssert.StartsWith("kc_ship_dragon_cruise_", Shown);
        }

        [Test]
        public void Spear_shows_only_while_it_is_out()
        {
            _art.Refresh(0f, 0.1f);
            Assert.IsFalse(Spear.enabled);

            Set(_go.GetComponent<ShipRam>(), "_spearTimeLeft", 0.6f);
            _art.Refresh(0.1f, 0.1f);
            Assert.IsTrue(Spear.enabled);
            Assert.AreEqual(1f, Spear.transform.localScale.y);

            Set(_go.GetComponent<ShipRam>(), "_spearTimeLeft", 0f);
            _art.Refresh(0.2f, 0.1f);
            Assert.IsFalse(Spear.enabled);
        }

        private void SetBoosting(bool on) => Set(_go.GetComponent<ShipController>(), "<IsBoosting>k__BackingField", on);

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
