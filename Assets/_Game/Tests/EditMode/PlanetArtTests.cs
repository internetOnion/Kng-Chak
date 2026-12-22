using System.Linq;
using KngChak.Arena;
using KngChak.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The real planet prefab.</summary>
    public class PlanetArtTests
    {
        private PlanetArt _planet;

        [SetUp]
        public void SetUp()
        {
            _planet = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PlanetArt>("Assets/_Game/Prefabs/Planet.prefab"));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_planet.gameObject);

        [Test]
        public void Planet_still_has_its_health_and_is_as_wide_as_its_hit_circle()
        {
            Assert.IsNotNull(_planet.GetComponent<PlanetHealth>());
            Assert.AreEqual(Vector3.one, _planet.transform.localScale);
            Assert.That(Layer("Surface").bounds.size.x, Is.EqualTo(20f).Within(0.01f));
        }

        [Test]
        public void Layers_are_in_order_and_on_the_planet_layer()
        {
            string[] backToFront = { "Atmosphere", "Surface", "Clouds", "Shadow", "Buildings", "ShieldPlate" };
            var layers = backToFront.Select(Layer).ToArray();

            Assert.IsTrue(layers.All(l => l.sprite != null && l.sortingLayerName == "Planet"));
            CollectionAssert.IsOrdered(layers.Select(l => l.sortingOrder).ToArray());
            Assert.AreEqual(layers.Length, layers.Select(l => l.sortingOrder).Distinct().Count());
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(12, 12)]
        [TestCase(25, 25)]
        [TestCase(35, 25)] // Shield Plating (#76): a full ring is the most it can show
        public void Shield_shows_a_plate_per_percent(int percent, int plates)
        {
            _planet.ShowShield(percent);

            Assert.AreEqual(plates, _planet.PlatesShown);
            Assert.AreEqual(plates, _planet.GetComponentsInChildren<SpriteRenderer>(false).Count(r => r.name.StartsWith("ShieldPlate")));
        }

        [Test]
        public void Losing_shield_takes_plates_away()
        {
            _planet.ShowShield(20);
            _planet.ShowShield(8);

            Assert.AreEqual(8, _planet.PlatesShown);
        }

        private SpriteRenderer Layer(string layerName) =>
            _planet.GetComponentsInChildren<SpriteRenderer>(true).Single(r => r.name == layerName);
    }
}
