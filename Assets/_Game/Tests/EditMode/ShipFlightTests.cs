using System.Collections.Generic;
using System.Reflection;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Ship;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>
    /// The ship's fuel rules and the limits it flies between: the arena edge and the orbit track.
    /// </summary>
    public class ShipFlightTests
    {
        private const float Dt = 1f / 60f;
        private const float FuelMax = 100f;
        private const float BoostCost = 30f;
        private const float FuelRegen = 7f;
        private const float PrimedBreakFuel = 25f; // not the boost cost, so mixing the two up fails
        private const float ArenaRadius = 66f;
        private const float OrbitTrack = 12.6f; // planet 10 + track 2.6

        private readonly List<Object> _made = new List<Object>();
        private ShipController _ship;

        [SetUp]
        public void SetUp()
        {
            // set here, not read from the data assets, so tuning the game doesn't break the tests
            var config = Make(ScriptableObject.CreateInstance<ShipConfig>());
            SetField(config, "<FuelMax>k__BackingField", FuelMax);
            SetField(config, "<BoostCost>k__BackingField", BoostCost);
            SetField(config, "<FuelRegen>k__BackingField", FuelRegen);
            SetField(config, "<PrimedBreakFuel>k__BackingField", PrimedBreakFuel);
            SetField(config, "<BoostDuration>k__BackingField", 0.45f);
            SetField(config, "<Drag>k__BackingField", 0f); // a coasting ship keeps its speed, so slides are easy to check

            var arena = Make(ScriptableObject.CreateInstance<ArenaConfig>());
            SetField(arena, "<PlanetRadius>k__BackingField", 10f);
            SetField(arena, "<OrbitBandTop>k__BackingField", 4.5f);
            SetField(arena, "<OrbitTrackHeight>k__BackingField", 2.6f);
            SetField(arena, "<ArenaRadius>k__BackingField", ArenaRadius);

            _ship = Make(new GameObject("Ship")).AddComponent<ShipController>(); // faces +Y
            SetField(_ship, "_config", config);
            SetField(_ship, "_arena", arena);
            _ship.transform.position = new Vector2(0f, 30f); // clear of both limits
            SetShip(nameof(ShipController.Fuel), FuelMax);
            CallShip("OnEnable"); // doesn't run by itself in edit-mode tests
        }

        [TearDown]
        public void TearDown()
        {
            CallShip("OnDisable");
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        // ── Fuel ─────────────────────────────────────────────────────

        [Test]
        public void Boost_costs_fuel_once_per_burst()
        {
            Coast(boost: true);
            Assert.IsTrue(_ship.IsBoosting);
            Assert.AreEqual(FuelMax - BoostCost, _ship.Fuel, 1e-3f);

            Coast(boost: true); // tapping again mid-burst is free, and the tank doesn't refill yet
            Assert.AreEqual(FuelMax - BoostCost, _ship.Fuel, 1e-3f);
        }

        [Test]
        public void Boost_needs_enough_fuel_for_a_whole_burst()
        {
            SetShip(nameof(ShipController.Fuel), BoostCost - 1f);
            Coast(boost: true);
            Assert.IsFalse(_ship.IsBoosting);
            Assert.GreaterOrEqual(_ship.Fuel, BoostCost - 1f);

            SetShip(nameof(ShipController.Fuel), BoostCost); // exactly enough
            Coast(boost: true);
            Assert.IsTrue(_ship.IsBoosting);
            Assert.AreEqual(0f, _ship.Fuel, 1e-3f);
        }

        [Test]
        public void Fuel_refills_over_time()
        {
            SetShip(nameof(ShipController.Fuel), 40f);

            for (int i = 0; i < 120; i++) Coast(); // 2 seconds

            Assert.AreEqual(40f + 2f * FuelRegen, _ship.Fuel, 0.01f);
        }

        [Test]
        public void Fuel_stops_at_a_full_tank()
        {
            SetShip(nameof(ShipController.Fuel), FuelMax - 1f);

            Coast(dt: 10f);

            Assert.AreEqual(FuelMax, _ship.Fuel);
        }

        [Test]
        public void Mashing_boost_keeps_fuel_between_empty_and_full()
        {
            int bursts = 0;
            for (int i = 0; i < 60 * 20; i++) // 20 seconds, long enough to drain the tank and boost on refills
            {
                bool wasBoosting = _ship.IsBoosting;
                Coast(boost: true);
                if (_ship.IsBoosting && !wasBoosting) bursts++;
                Assert.That(_ship.Fuel, Is.InRange(0f, FuelMax), $"frame {i}");
            }
            Assert.Greater(bursts, 3, "never drained the tank");
        }

        [TestCase(BreakKind.PushBreak, PrimedBreakFuel)]
        [TestCase(BreakKind.Perfect, PrimedBreakFuel)]
        [TestCase(BreakKind.Ram, 0f)]
        [TestCase(BreakKind.DiveBreak, 0f)]
        public void Only_breaking_a_primed_rock_gives_fuel_back(BreakKind kind, float fuelBack)
        {
            SetShip(nameof(ShipController.Fuel), 40f);

            GameEvents.RockBroken(kind, null, Vector2.zero);

            Assert.AreEqual(40f + fuelBack, _ship.Fuel, 1e-3f);
        }

        [Test]
        public void Fuel_back_stops_at_a_full_tank()
        {
            SetShip(nameof(ShipController.Fuel), FuelMax - 1f);

            GameEvents.RockBroken(BreakKind.PushBreak, null, Vector2.zero);

            Assert.AreEqual(FuelMax, _ship.Fuel);
        }

        // ── Arena limits ─────────────────────────────────────────────

        [Test]
        public void Ship_slides_along_the_arena_edge()
        {
            _ship.transform.position = new Vector2(ArenaRadius, 0f);
            SetShip(nameof(ShipController.Velocity), new Vector2(10f, 8f)); // out through the edge, and along it

            Coast();

            AssertSlides(ArenaRadius, 8f);
        }

        [Test]
        public void Ship_slides_along_the_orbit_track()
        {
            _ship.transform.position = new Vector2(OrbitTrack, 0f);
            SetShip(nameof(ShipController.Velocity), new Vector2(-10f, 8f)); // down to the planet, and along the track

            Coast();

            AssertSlides(OrbitTrack, 8f);
        }

        // leaving the orbit track is in OrbitTests
        [Test]
        public void The_arena_edge_lets_the_ship_fly_back_in()
        {
            const float speed = -10f;
            _ship.transform.position = new Vector2(ArenaRadius, 0f);
            SetShip(nameof(ShipController.Velocity), new Vector2(speed, 0f));

            Coast();

            Assert.AreEqual(speed, _ship.Velocity.x, 1e-3f);
            Assert.AreEqual(ArenaRadius + speed * Dt, _ship.transform.position.x, 1e-3f);
        }

        [TestCase(1f, ArenaRadius)]   // away from the planet
        [TestCase(-1f, OrbitTrack)]   // straight at it
        public void Boosting_never_crosses_a_limit(float outward, float limit)
        {
            SetField(_ship, "_slingshotCooldownLeft", float.MaxValue); // plain boosts only: a slingshot would launch it back out of the orbit band
            Vector2 want = new Vector2(0.3f, outward).normalized; // a little off straight, so it also slides
            bool reached = false;
            for (int i = 0; i < 60 * 5; i++)
            {
                _ship.Step(true, want, 1f, true, false, Dt);
                float r = ((Vector2)_ship.transform.position).magnitude;
                Assert.That(r, Is.InRange(OrbitTrack - 1e-3f, ArenaRadius + 1e-3f), $"frame {i}");
                if (Mathf.Abs(r - limit) < 1e-3f) reached = true;
            }
            Assert.IsTrue(reached, "never got to the limit");
        }

        // on the circle, with only the speed along it left
        private void AssertSlides(float radius, float alongSpeed)
        {
            Vector2 pos = _ship.transform.position;
            Vector2 normal = pos.normalized;
            Assert.AreEqual(radius, pos.magnitude, 1e-3f);
            Assert.Greater(pos.y, 0f, "stuck instead of sliding");
            Assert.AreEqual(0f, Vector2.Dot(_ship.Velocity, normal), 1e-3f, "speed into the limit");
            Assert.AreEqual(alongSpeed, _ship.Velocity.magnitude, 0.15f, "speed along the limit"); // the circle curves a little within the frame
        }

        // one frame without steering
        private void Coast(bool boost = false, float dt = Dt) =>
            _ship.Step(false, Vector2.zero, 0f, boost, false, dt);

        private void CallShip(string method) =>
            typeof(ShipController).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_ship, null);

        // these have private setters
        private void SetShip(string property, object value) =>
            typeof(ShipController).GetProperty(property).SetValue(_ship, value);

        private T Make<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"no field {name} on {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
