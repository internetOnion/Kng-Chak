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
            foreach (var mesh in _go.GetComponentsInChildren<MeshFilter>(true)) // the fan and the fire
            {
                Object.DestroyImmediate(mesh.GetComponent<MeshRenderer>().sharedMaterial);
                Object.DestroyImmediate(mesh.sharedMesh);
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
            Vector2 tail = inOrbit ? _flame.Direction : -_ship.Facing; // in orbit: the leaning flare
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
            SetPrivate(_view, "_shader", null); // a phone that can't run it
            SetShip(throttle, boosting, inOrbit);
            _view.Refresh();
            Assert.IsTrue(Jet.enabled);

            // the middle of the sprite's bottom edge, so a pivot that isn't centred fails too
            Bounds sprite = Jet.sprite.bounds;
            Vector2 tip = Jet.transform.TransformPoint(new Vector3(sprite.center.x, sprite.min.y, 0f));
            Vector2 ship = _ship.transform.position;
            Vector2 expected = ship + (inOrbit ? _flame.Direction : -_ship.Facing) * _flame.Reach;
            Assert.That(Vector2.Distance(tip, expected), Is.LessThan(0.01f));
        }

        [Test]
        public void The_shader_draws_the_fire_instead_of_the_jet_sprite()
        {
            SetShip(throttle: 1f, boosting: false);
            _view.Refresh();

            Assert.IsFalse(Jet.enabled);
            Assert.AreEqual("Kng Chak/Cel Flame", Fire.sharedMaterial.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(Fire.sharedMaterial.shader));
        }

        [TestCase(0.1f, false)]
        [TestCase(1f, false)]
        [TestCase(1f, true)]
        [TestCase(0f, false, true)]
        public void Fire_has_the_reach_and_cone_that_push(float throttle, bool boosting, bool inOrbit = false)
        {
            SetShip(throttle, boosting, inOrbit);
            _view.Refresh();

            Assert.That(Fire.transform.lossyScale.x, Is.EqualTo(_flame.Reach).Within(1e-3f));
            Assert.That(Fire.sharedMaterial.GetFloat("_HalfCone") * 2f * Mathf.Rad2Deg, Is.EqualTo(_flame.ConeDeg).Within(0.01f));
        }

        [Test]
        public void Each_state_has_its_own_colour()
        {
            SetShip(throttle: 1f, boosting: false);
            Color soft = Middle(FlameView.Look.Soft);
            SetShip(throttle: 1f, boosting: true);
            Color boost = Middle(FlameView.Look.Boost);
            SetPrivate(_ship, "_burstIsSlingshot", true);
            Color slingshot = Middle(FlameView.Look.Slingshot);
            SetShip(throttle: 0f, boosting: false);
            SetPrivate(_ship, "_stunTimeLeft", 1f);
            Color stunned = Middle(FlameView.Look.Stunned);
            SetPrivate(_view, "_clankLeft", 0.1f);
            Color clank = Middle(FlameView.Look.Clank);

            CollectionAssert.AllItemsAreUnique(new[] { soft, boost, slingshot, stunned, clank });
        }

        [Test]
        public void A_stunned_ship_sputters_without_showing_a_push_area()
        {
            SetShip(throttle: 0f, boosting: false);
            SetPrivate(_ship, "_stunTimeLeft", 1f);
            _view.Refresh();

            Assert.IsTrue(Fire.gameObject.activeInHierarchy);
            Assert.IsFalse(Fan.gameObject.activeInHierarchy);
        }

        [Test]
        public void Tip_lags_behind_a_turn_and_swings_back()
        {
            SetShip(throttle: 1f, boosting: false);
            _view.Refresh();
            for (int i = 0; i < 60; i++) _view.TickBend(0.02f); // settle
            for (int i = 0; i < 5; i++)
            {
                _go.transform.Rotate(0f, 0f, 4f); // turning left
                _view.Refresh();
                _view.TickBend(0.02f);
            }
            _view.Refresh();
            Assert.Less(Fire.sharedMaterial.GetFloat("_Bend"), -0.05f);

            for (int i = 0; i < 60; i++) _view.TickBend(0.02f);
            _view.Refresh();
            Assert.That(Fire.sharedMaterial.GetFloat("_Bend"), Is.EqualTo(0f).Within(1e-3f));
        }

        private Color Middle(FlameView.Look look)
        {
            _view.Refresh();
            Assert.AreEqual(look, _view.Current);
            return Fire.sharedMaterial.GetColor("_Middle");
        }

        private MeshRenderer Fire => _go.transform.Find("Flame/Fire").GetComponent<MeshRenderer>();
        private SpriteRenderer Jet => _go.transform.Find("Flame/Jet").GetComponent<SpriteRenderer>();
        private MeshFilter Fan => _go.transform.Find("Flame/PushArea").GetComponent<MeshFilter>();

        private void SetShip(float throttle, bool boosting, bool inOrbit = false)
        {
            SetPrivate(_ship, "_throttle", throttle);
            SetPrivate(_ship, "<IsBoosting>k__BackingField", boosting);
            SetPrivate(_ship, "<IsInOrbit>k__BackingField", inOrbit);
        }

        private static void SetPrivate(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"no field {name} on {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
