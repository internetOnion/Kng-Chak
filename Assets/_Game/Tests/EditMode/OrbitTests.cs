using System.Collections.Generic;
using System.Reflection;
using KngChak.Arena;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Rocks;
using KngChak.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>
    /// The orbit lock: flying into the band locks the ship on, it circles and refuels by itself,
    /// and steering outward, boosting or a bump lets it go.
    /// </summary>
    public class OrbitTests
    {
        private const float Dt = 1f / 60f;
        private const float BandTop = 14.5f; // planet 10 + band 4.5
        private const float Track = 12.6f;   // planet 10 + track 2.6
        private const float OrbitSpeed = 18f;
        private const float FuelRegen = 7f;
        private const float RefuelMultiplier = 4f;
        private const float RelockDelay = 0.5f;
        private const float BoostCost = 30f;

        private readonly List<Object> _made = new List<Object>();
        private ShipController _ship;

        [SetUp]
        public void SetUp()
        {
            // set here, not read from the data assets, so tuning the game doesn't break the tests
            var config = Make(ScriptableObject.CreateInstance<ShipConfig>());
            Set(config, "FuelMax", 100f);
            Set(config, "BoostCost", BoostCost);
            Set(config, "FuelRegen", FuelRegen);
            Set(config, "BoostDuration", 0.45f);
            Set(config, "OrbitSpeed", OrbitSpeed);
            Set(config, "OrbitSettle", 3.5f);
            Set(config, "OrbitExitConeDeg", 72f);
            Set(config, "OrbitRelockDelay", RelockDelay);
            Set(config, "OrbitRefuelMultiplier", RefuelMultiplier);

            var arena = Make(ScriptableObject.CreateInstance<ArenaConfig>());
            Set(arena, "PlanetRadius", 10f);
            Set(arena, "OrbitBandTop", 4.5f);
            Set(arena, "OrbitTrackHeight", 2.6f);
            Set(arena, "ArenaRadius", 66f);

            _ship = MakeShip(config, arena);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        // ── Locking on ───────────────────────────────────────────────

        [Test]
        public void Flying_into_the_band_locks_on()
        {
            Place(new Vector2(BandTop + 1f, 0f), new Vector2(-10f, 0f));

            Coast();
            Assert.IsFalse(_ship.IsInOrbit, "locked on above the band");

            Coast(0.2f);
            Assert.IsTrue(_ship.IsInOrbit);
        }

        [Test]
        public void Steering_outward_through_the_band_does_not_lock_on()
        {
            Place(new Vector2(BandTop - 0.5f, 0f), new Vector2(0f, 10f));

            Steer(Vector2.right);

            Assert.IsFalse(_ship.IsInOrbit);
        }

        [Test]
        public void The_orbit_catches_a_boosting_ship()
        {
            Place(new Vector2(BandTop + 3f, 0f), Vector2.zero);

            _ship.Step(true, Vector2.left, 1f, true, false, Dt);
            Assert.IsTrue(_ship.IsBoosting);
            for (int i = 0; i < 6; i++) Steer(Vector2.left);

            Assert.IsTrue(_ship.IsInOrbit);
            Assert.IsFalse(_ship.IsBoosting);
        }

        [Test]
        public void A_stunned_ship_drifts_through_the_band()
        {
            Place(new Vector2(BandTop - 0.5f, 0f), Vector2.zero);
            _ship.Stun(0.3f);

            Coast(0.2f);
            Assert.IsFalse(_ship.IsInOrbit);

            Coast(0.2f); // the stun ends
            Assert.IsTrue(_ship.IsInOrbit);
        }

        // ── Circling ─────────────────────────────────────────────────

        [TestCase(1f)]  // counter-clockwise
        [TestCase(-1f)] // clockwise
        public void Circles_the_planet_without_steering(float direction)
        {
            Place(new Vector2(BandTop + 0.5f, 0f), new Vector2(-10f, 6f * direction));

            float turned = 0f;
            Vector2 last = _ship.transform.position;
            for (int i = 0; i < 60 * 10; i++)
            {
                Coast();
                Vector2 pos = _ship.transform.position;
                turned += Vector2.SignedAngle(last, pos);
                last = pos;
                Assert.That(pos.magnitude, Is.InRange(Track - 1e-3f, BandTop + 0.5f), $"frame {i}");
            }

            Assert.IsTrue(_ship.IsInOrbit);
            Assert.Greater(turned * direction, 360f, "went the wrong way, or not all the way round");
            Assert.AreEqual(Track, last.magnitude, 0.01f, "not on the track");
            Assert.AreEqual(OrbitSpeed, _ship.Velocity.magnitude, 0.01f);
            Assert.Less(Vector2.Angle(_ship.Facing, _ship.Velocity), 1f, "the nose doesn't follow the track");
        }

        [Test]
        public void Fuel_refills_faster_in_orbit()
        {
            LockOn();
            SetShip(nameof(ShipController.Fuel), 10f);

            Coast(2f);

            Assert.AreEqual(10f + 2f * FuelRegen * RefuelMultiplier, _ship.Fuel, 0.01f);
        }

        // ── Leaving ──────────────────────────────────────────────────

        [TestCase(0f)]
        [TestCase(60f)]
        [TestCase(-60f)]
        public void Steering_outward_leaves_orbit(float degreesFromOut)
        {
            LockOn();

            Steer(FromOut(degreesFromOut));

            Assert.IsFalse(_ship.IsInOrbit);
        }

        [TestCase(90f)] // along the track
        [TestCase(-90f)]
        [TestCase(180f)] // at the planet
        public void Steering_anywhere_else_stays_in_orbit(float degreesFromOut)
        {
            LockOn();

            for (int i = 0; i < 60; i++) Steer(FromOut(degreesFromOut));

            Assert.IsTrue(_ship.IsInOrbit);
        }

        [Test]
        public void Locks_on_again_only_after_the_delay()
        {
            LockOn();
            Steer(FromOut(0f)); // a flick outward...
            SetShip(nameof(ShipController.Velocity), Vector2.zero); // ...that never got out of the band

            Coast(RelockDelay - 0.1f);
            Assert.IsFalse(_ship.IsInOrbit);

            Coast(0.2f);
            Assert.IsTrue(_ship.IsInOrbit);
        }

        [Test]
        public void Boosting_leaves_along_the_track_even_when_aiming_at_the_planet()
        {
            LockOn();
            Vector2 along = _ship.Velocity.normalized;

            _ship.Step(true, FromOut(180f), 1f, true, false, Dt);

            Assert.IsFalse(_ship.IsInOrbit);
            Assert.IsTrue(_ship.IsBoosting);
            Assert.Less(Vector2.Angle(along, _ship.Facing), 1f);
        }

        [Test]
        public void Boosting_without_fuel_stays_in_orbit()
        {
            LockOn();
            SetShip(nameof(ShipController.Fuel), BoostCost - 5f);

            _ship.Step(false, Vector2.zero, 0f, true, false, Dt);

            Assert.IsTrue(_ship.IsInOrbit);
        }

        [Test]
        public void A_bump_knocks_the_ship_out_of_orbit()
        {
            LockOn();
            Vector2 before = _ship.Velocity;
            Vector2 shove = FromOut(0f) * 12f;

            _ship.Bump(shove);

            Assert.IsFalse(_ship.IsInOrbit);
            Assert.AreEqual(0f, Vector2.Distance(before + shove, _ship.Velocity), 1e-3f);
            Coast();
            Assert.IsFalse(_ship.IsInOrbit, "locked straight back on");
        }

        [Test]
        public void A_new_run_starts_out_of_orbit()
        {
            LockOn();

            typeof(ShipController).GetMethod("ResetForRun", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_ship, null);

            Assert.IsFalse(_ship.IsInOrbit);
        }

        // ── With the game's own tuning ───────────────────────────────

        [Test]
        public void With_the_game_tuning_the_ship_flies_in_circles_and_flies_out_with_a_still_camera()
        {
            var config = AssetDatabase.LoadAssetAtPath<ShipConfig>("Assets/_Game/Data/ShipConfig.asset");
            var arena = AssetDatabase.LoadAssetAtPath<ArenaConfig>("Assets/_Game/Data/ArenaConfig.asset");
            _ship = MakeShip(config, arena);
            Place(new Vector2(0f, arena.CamFar), Vector2.zero);
            SetShip(nameof(ShipController.Fuel), 0f);

            for (int i = 0; i < 60 * 5 && !_ship.IsInOrbit; i++) Steer(FromOut(180f));
            Assert.IsTrue(_ship.IsInOrbit, "never locked on");

            float turned = 0f;
            Vector2 last = _ship.transform.position;
            for (int i = 0; i < 60 * 10; i++) // let go
            {
                Coast();
                Vector2 pos = _ship.transform.position;
                turned += Mathf.Abs(Vector2.SignedAngle(last, pos));
                last = pos;
                Vector2 look = ArenaCamera.LookPoint(pos, arena, arena.CamView, arena.CamView);
                Assert.AreEqual(0f, look.magnitude, 1e-3f, $"the camera swings, frame {i}");
            }
            Assert.IsTrue(_ship.IsInOrbit);
            Assert.Greater(turned, 360f);
            Assert.AreEqual(config.FuelMax, _ship.Fuel, "the tank didn't fill");

            int frames = 0;
            while (((Vector2)_ship.transform.position).magnitude < arena.CamFar && frames < 60 * 3)
            {
                Steer(FromOut(0f));
                frames++;
            }
            Assert.Less(frames, 60 * 3, "couldn't fly back out");
        }

        [Test]
        public void With_the_game_tuning_circling_makes_a_rock_hang_but_never_holds_it_up_forever()
        {
            _ship = MakeShip(AssetDatabase.LoadAssetAtPath<ShipConfig>("Assets/_Game/Data/ShipConfig.asset"),
                AssetDatabase.LoadAssetAtPath<ArenaConfig>("Assets/_Game/Data/ArenaConfig.asset"));
            var flame = _ship.gameObject.AddComponent<FlamePush>();
            SetField(flame, "_config", AssetDatabase.LoadAssetAtPath<CombatConfig>("Assets/_Game/Data/CombatConfig.asset"));
            var rockObject = Make(new GameObject("Rock"));
            rockObject.AddComponent<SpriteRenderer>(); // the prime glow tints it
            var rock = rockObject.AddComponent<Rock>();
            rock.transform.position = new Vector2(-18f, 0f); // over the far side of the track
            LockOn();

            int hanging = 0;
            const int frames = 60 * 20; // several laps
            for (int i = 0; i < frames; i++)
            {
                Coast();
                flame.Push(rock, Dt);
                if (rock.IsHanging) hanging++;
                rock.TickHang(Dt);
            }

            Assert.IsTrue(rock.IsPrimed);
            Assert.Greater(hanging, frames / 4, "hardly hangs");
            Assert.Less(hanging, frames * 3 / 4, "circling holds the rock up almost all the time");
        }

        // ── Helpers ──────────────────────────────────────────────────

        // locked on and settled on the track, circling counter-clockwise
        private void LockOn()
        {
            Place(new Vector2(Track, 0f), new Vector2(0f, OrbitSpeed));
            Coast(1f);
            Assert.IsTrue(_ship.IsInOrbit, "test setup: not in orbit");
        }

        private void Place(Vector2 position, Vector2 velocity)
        {
            _ship.transform.position = position;
            SetShip(nameof(ShipController.Velocity), velocity);
        }

        // a direction this many degrees away from straight out, at the ship
        private Vector2 FromOut(float degrees) =>
            Quaternion.Euler(0f, 0f, degrees) * _ship.transform.position.normalized;

        // one frame of full steering
        private void Steer(Vector2 want) => _ship.Step(true, want, 1f, false, false, Dt);

        // this long without steering
        private void Coast(float seconds = Dt)
        {
            for (int i = Mathf.RoundToInt(seconds / Dt); i > 0; i--)
                _ship.Step(false, Vector2.zero, 0f, false, false, Dt);
        }

        private ShipController MakeShip(ShipConfig config, ArenaConfig arena)
        {
            var ship = Make(new GameObject("Ship")).AddComponent<ShipController>(); // faces +Y
            SetField(ship, "_config", config);
            SetField(ship, "_arena", arena);
            typeof(ShipController).GetProperty(nameof(ShipController.Fuel)).SetValue(ship, config.FuelMax);
            return ship;
        }

        // these have private setters
        private void SetShip(string property, object value) =>
            typeof(ShipController).GetProperty(property).SetValue(_ship, value);

        private T Make<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private static void Set(ScriptableObject config, string property, float value) =>
            SetField(config, $"<{property}>k__BackingField", value);

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"no field {name} on {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
