using System.Reflection;
using KngChak.Flow;
using KngChak.Ship;
using KngChak.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>The fuel arc as it's set up in the Arena scene, with the real ship.</summary>
    public class FuelArcSceneTests
    {
        private ShipController _ship;
        private FuelArc _arc;

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.OpenScene("Assets/_Game/_Scenes/Arena.unity");
            _ship = Object.FindAnyObjectByType<ShipController>();
            _arc = Object.FindAnyObjectByType<FuelArc>();
            Assert.IsNotNull(_arc, "Arena has no FuelArc");
            CallPrivate("Awake"); // doesn't run by itself in edit mode
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        [Test]
        public void Arc_is_hidden_on_the_title_and_shows_in_play()
        {
            SetState(GameFlow.State.Start);
            CallPrivate("LateUpdate");
            foreach (var line in _arc.GetComponentsInChildren<LineRenderer>()) Assert.IsFalse(line.enabled, line.name);

            SetState(GameFlow.State.Playing);
            CallPrivate("LateUpdate");
            Assert.IsTrue(Line("Track").enabled);
        }

        [Test]
        public void Arc_follows_the_ship_without_turning_and_shows_its_fuel()
        {
            SetState(GameFlow.State.Playing);
            _ship.transform.SetPositionAndRotation(new Vector3(12f, 30f, 0f), Quaternion.Euler(0f, 0f, 90f));

            SetFuel(_ship.MaxFuel);
            CallPrivate("LateUpdate");
            float fullEnd = FillEnd().x;
            Color canBoost = Line("Fill").startColor;
            Assert.AreEqual(_ship.transform.position, _arc.transform.position);
            Assert.AreEqual(Quaternion.identity, _arc.transform.rotation);

            SetFuel(_ship.BoostCost * 0.5f);
            CallPrivate("LateUpdate");
            Color cantBoost = Line("Fill").startColor;
            Assert.Less(FillEnd().x, fullEnd);
            Assert.Less(cantBoost.g, canBoost.g); // gold turns red
        }

        private Vector3 FillEnd()
        {
            var fill = Line("Fill");
            return fill.GetPosition(fill.positionCount - 1);
        }

        private LineRenderer Line(string name) => _arc.transform.Find(name).GetComponent<LineRenderer>();

        private void SetFuel(float fuel) =>
            typeof(ShipController).GetProperty(nameof(ShipController.Fuel)).SetValue(_ship, fuel);

        private static void SetState(GameFlow.State state) =>
            typeof(GameFlow).GetProperty(nameof(GameFlow.Current)).SetValue(Object.FindAnyObjectByType<GameFlow>(), state);

        private void CallPrivate(string name) =>
            typeof(FuelArc).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_arc, null);
    }
}
