using System.Reflection;
using KngChak.Combat;
using KngChak.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    public class FlameViewTests
    {
        private GameObject _go;
        private ShipController _ship;
        private FlamePush _flame;
        private FlameView _view;

        [SetUp]
        public void SetUp()
        {
            // the real prefab, so its scale and references are tested too
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Ship.prefab");
            _go = Object.Instantiate(prefab, new Vector3(4f, 20f, 0f), Quaternion.Euler(0f, 0f, 70f));
            _ship = _go.GetComponent<ShipController>();
            _flame = _go.GetComponent<FlamePush>();
            _view = _go.GetComponent<FlameView>();
            Assert.IsNotNull(_view, "Ship.prefab has no FlameView");
        }

        [TearDown]
        public void TearDown()
        {
            var fan = _go.GetComponentInChildren<MeshFilter>(true);
            if (fan != null)
            {
                Object.DestroyImmediate(fan.GetComponent<MeshRenderer>().sharedMaterial);
                Object.DestroyImmediate(fan.sharedMesh);
            }
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void Flame_shows_only_while_the_engine_burns()
        {
            SetShip(throttle: 1f, boosting: false);
            _view.Refresh();
            Assert.IsTrue(Jet.gameObject.activeInHierarchy);
            Assert.IsNotNull(Jet.sprite, "Ship.prefab has no jet sprite");

            SetShip(throttle: 0f, boosting: false);
            _view.Refresh();
            Assert.IsFalse(Jet.gameObject.activeInHierarchy);
        }

        [TestCase(0.1f, false)]
        [TestCase(1f, false)]
        [TestCase(1f, true)]
        [TestCase(0f, false, true)]
        public void Fan_covers_exactly_the_area_that_pushes(float throttle, bool boosting, bool inOrbit = false)
        {
            SetShip(throttle, boosting, inOrbit);
            _view.Refresh();

            Transform fan = Fan.transform;
            Vector3[] vertices = Fan.sharedMesh.vertices;
            Vector2 ship = _ship.transform.position;
            Assert.That(Vector2.Distance(ship, fan.TransformPoint(vertices[0])), Is.LessThan(1e-3f));

            // along the far edge: just inside is pushed, just outside is not
            for (int i = 2; i < vertices.Length - 1; i++)
            {
                Vector2 edge = fan.TransformPoint(vertices[i]);
                Assert.IsTrue(_flame.InFlame(Vector2.LerpUnclamped(ship, edge, 0.99f)), $"inside edge {i}");
                Assert.IsFalse(_flame.InFlame(Vector2.LerpUnclamped(ship, edge, 1.01f)), $"outside edge {i}");
            }

            // the two sides sit on the cone's limits
            Vector2 tail = inOrbit ? ship.normalized : -_ship.Facing; // in orbit: away from the planet at (0,0)
            foreach (int i in new[] { 1, vertices.Length - 1 })
            {
                Vector2 side = (Vector2)fan.TransformPoint(vertices[i]) - ship;
                Assert.That(Vector2.Angle(tail, side), Is.EqualTo(_flame.ConeDeg / 2f).Within(0.05f));
            }
        }

        [TestCase(0.1f, false)]
        [TestCase(1f, false)]
        [TestCase(1f, true)]
        [TestCase(0f, false, true)]
        public void Jet_tip_ends_at_the_reach(float throttle, bool boosting, bool inOrbit = false)
        {
            SetShip(throttle, boosting, inOrbit);
            _view.Refresh();

            // the middle of the sprite's bottom edge, so a pivot that isn't centred fails too
            Bounds sprite = Jet.sprite.bounds;
            Vector2 tip = Jet.transform.TransformPoint(new Vector3(sprite.center.x, sprite.min.y, 0f));
            Vector2 ship = _ship.transform.position;
            Vector2 expected = ship + (inOrbit ? ship.normalized : -_ship.Facing) * _flame.Reach;
            Assert.That(Vector2.Distance(tip, expected), Is.LessThan(0.01f));
        }

        [Test]
        public void Boost_changes_the_colour()
        {
            SetShip(throttle: 1f, boosting: false);
            _view.Refresh();
            Color normal = Jet.color;

            SetShip(throttle: 1f, boosting: true);
            _view.Refresh();

            Assert.AreNotEqual(normal, Jet.color);
        }

        private SpriteRenderer Jet => _go.transform.Find("Flame/Jet").GetComponent<SpriteRenderer>();
        private MeshFilter Fan => _go.transform.Find("Flame/PushArea").GetComponent<MeshFilter>();

        private void SetShip(float throttle, bool boosting, bool inOrbit = false)
        {
            SetPrivate("_throttle", throttle);
            SetPrivate("<IsBoosting>k__BackingField", boosting);
            SetPrivate("<IsInOrbit>k__BackingField", inOrbit);
        }

        private void SetPrivate(string name, object value)
        {
            var field = typeof(ShipController).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"no field {name} on ShipController");
            field.SetValue(_ship, value);
        }
    }
}
