using System.Collections.Generic;
using System.Reflection;
using KngChak.Arena;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using KngChak.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>
    /// The orbit lock: flying into the band locks the ship on, it circles and refuels by itself,
    /// and leaving soon after launches a slingshot dive. A bit later steering outward just leaves,
    /// and after a long stay only a boost or a bump lets it go.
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
        private const float MaxSpeed = 22f;
        private const float HoldDelay = 3f;
        private const float SlingshotWindow = 1.5f;
        private const float SlingshotSpeed = 42f;
        private const float SlingshotDuration = 0.5f;
        private const float SlingshotCooldown = 3.5f;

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
            Set(config, "OrbitHoldDelay", HoldDelay);
            Set(config, "OrbitRelockDelay", RelockDelay);
            Set(config, "OrbitRefuelMultiplier", RefuelMultiplier);
            Set(config, "MaxSpeed", MaxSpeed);
            Set(config, "BoostSpeed", 46f);
            Set(config, "SlingshotWindow", SlingshotWindow);
            Set(config, "SlingshotSpeed", SlingshotSpeed);
            Set(config, "SlingshotDuration", SlingshotDuration);
            Set(config, "SlingshotCooldown", SlingshotCooldown);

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

        // ── Leaving while the slingshot cools down ───────────────────

        [TestCase(0f)]
        [TestCase(60f)]
        [TestCase(-60f)]
        public void Steering_outward_leaves_orbit(float degreesFromOut)
        {
            LockOn();
            CoolDown();

            Steer(FromOut(degreesFromOut));

            Assert.IsFalse(_ship.IsInOrbit);
            Assert.IsFalse(_ship.IsSlingshotting);
            Assert.IsFalse(_ship.IsBoosting);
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
            CoolDown();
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
            CoolDown();
            Vector2 along = _ship.Velocity.normalized;

            _ship.Step(true, FromOut(180f), 1f, true, false, Dt);

            Assert.IsFalse(_ship.IsInOrbit);
            Assert.IsTrue(_ship.IsBoosting);
            Assert.IsFalse(_ship.IsSlingshotting);
            Assert.Less(Vector2.Angle(along, _ship.Facing), 1f);
        }

        [Test]
        public void Boosting_without_fuel_stays_in_orbit()
        {
            LockOn();
            CoolDown();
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

            ResetForRun();

            Assert.IsFalse(_ship.IsInOrbit);
        }

        // ── Slingshot dive ───────────────────────────────────────────

        [TestCase(0f, false)]
        [TestCase(60f, false)]
        [TestCase(-60f, false)]
        [TestCase(60f, true)] // tapping boost at the same time changes nothing
        public void Steering_outward_launches_a_dive_toward_the_aim(float degreesFromOut, bool boostPressed)
        {
            LockOn();
            Vector2 aim = FromOut(degreesFromOut);

            _ship.Step(true, aim, 1f, boostPressed, false, Dt);

            Assert.IsFalse(_ship.IsInOrbit);
            Assert.IsTrue(_ship.IsSlingshotting);
            Assert.IsTrue(_ship.IsBoosting, "the spear only comes out for a boost");
            Assert.AreEqual(0f, Vector2.Distance(aim * SlingshotSpeed, _ship.Velocity), 0.01f);
        }

        [TestCase(false, 0f)]   // no aim
        [TestCase(true, 90f)]   // along the track
        [TestCase(true, 180f)]  // at the planet
        public void Tapping_boost_without_aiming_outward_launches_out_and_ahead(bool aims, float degreesFromOut)
        {
            LockOn();
            Vector2 outAndAhead = FromOut(45f); // it circles counter-clockwise

            _ship.Step(aims, FromOut(degreesFromOut), 1f, true, false, Dt);

            Assert.IsTrue(_ship.IsSlingshotting);
            Assert.Less(Vector2.Angle(outAndAhead, _ship.Velocity), 10f); // the nose may already turn a little toward the aim
        }

        [Test]
        public void The_dive_costs_no_fuel_and_works_on_an_empty_tank()
        {
            LockOn();
            SetShip(nameof(ShipController.Fuel), 0f);

            _ship.Step(false, Vector2.zero, 0f, true, false, Dt);

            Assert.IsTrue(_ship.IsSlingshotting);
            Assert.AreEqual(0f, _ship.Fuel);
        }

        [Test]
        public void The_dive_ends_at_cruise_speed()
        {
            LockOn();
            Vector2 aim = FromOut(0f);
            Steer(aim);

            for (int i = 0; i < Mathf.RoundToInt((SlingshotDuration - 0.1f) / Dt); i++) Steer(aim);
            Assert.IsTrue(_ship.IsSlingshotting, "ended early");
            for (int i = 0; i < Mathf.RoundToInt(0.2f / Dt); i++) Steer(aim);

            Assert.IsFalse(_ship.IsSlingshotting);
            Assert.IsFalse(_ship.IsBoosting);
            Assert.LessOrEqual(_ship.Velocity.magnitude, MaxSpeed + 0.01f);
        }

        [Test]
        public void Launches_again_only_after_the_cooldown()
        {
            LockOn();
            Steer(FromOut(0f));
            Assert.IsTrue(_ship.IsSlingshotting);
            _ship.Bump(Vector2.zero); // cut the dive short

            const float pass = 0.5f;
            Place(new Vector2(30f, 0f), Vector2.zero); // wait outside, so only the cooldown can stop the next launch
            Coast(SlingshotCooldown - pass - 0.1f);
            LockOn(pass);
            Steer(FromOut(0f));
            Assert.IsFalse(_ship.IsInOrbit);
            Assert.IsFalse(_ship.IsSlingshotting, "launched during the cooldown");

            LockOn();
            Steer(FromOut(0f));
            Assert.IsTrue(_ship.IsSlingshotting, "never ready again");
        }

        [Test]
        public void A_quick_pass_can_still_launch_just_before_the_window_closes()
        {
            LockOn(SlingshotWindow - 0.1f);

            Steer(FromOut(0f));

            Assert.IsTrue(_ship.IsSlingshotting);
        }

        // ── Between the slingshot and the hold: a plain exit ─────────

        [TestCase(SlingshotWindow + 0.1f)]
        [TestCase(HoldDelay - 0.1f)]
        public void Steering_outward_after_the_window_leaves_without_a_dive(float secondsInOrbit)
        {
            LockOn(secondsInOrbit);

            Steer(FromOut(0f));

            Assert.IsFalse(_ship.IsInOrbit);
            Assert.IsFalse(_ship.IsSlingshotting);
            Assert.IsFalse(_ship.IsBoosting);
        }

        [Test]
        public void Boosting_after_the_window_is_a_plain_boost()
        {
            LockOn(SlingshotWindow + 0.1f);
            float fuel = _ship.Fuel;

            _ship.Step(true, FromOut(0f), 1f, true, false, Dt);

            Assert.IsFalse(_ship.IsInOrbit);
            Assert.IsTrue(_ship.IsBoosting);
            Assert.IsFalse(_ship.IsSlingshotting);
            Assert.AreEqual(fuel - BoostCost, _ship.Fuel, 1e-3f);
        }

        // ── Held by the orbit: only a boost gets out ────────────────────────

        [TestCase(false)]
        [TestCase(true)] // the cooldown makes no difference any more
        public void Steering_outward_after_a_long_orbit_stays_in_orbit(bool coolingDown)
        {
            LockOn(HoldDelay + 0.1f);
            if (coolingDown) CoolDown();

            for (int i = 0; i < 60 * 2; i++) Steer(FromOut(0f));

            Assert.IsTrue(_ship.IsInOrbit);
            Assert.AreEqual(Track, _ship.transform.position.magnitude, 0.01f, "pulled off the track");
        }

        [TestCase(false, 0f, 90f)]  // no aim: along the track
        [TestCase(true, 180f, 90f)] // at the planet: along the track
        [TestCase(true, 0f, 0f)]    // outward: where it aims
        [TestCase(true, -60f, -60f)]
        public void Boosting_after_a_long_orbit_gets_out_with_a_plain_boost(bool aims, float aimFromOut, float leavesFromOut)
        {
            LockOn(HoldDelay + 0.1f);
            float fuel = _ship.Fuel;
            Vector2 leaves = FromOut(leavesFromOut);

            _ship.Step(aims, aims ? FromOut(aimFromOut) : Vector2.zero, 1f, true, false, Dt);

            Assert.IsFalse(_ship.IsInOrbit);
            Assert.IsTrue(_ship.IsBoosting);
            Assert.IsFalse(_ship.IsSlingshotting);
            Assert.AreEqual(fuel - BoostCost, _ship.Fuel, 1e-3f);
            Assert.Less(Vector2.Angle(leaves, _ship.Velocity), 1f);
        }

        [Test]
        public void Coming_back_after_a_long_orbit_can_launch_again()
        {
            LockOn(HoldDelay + 1f);
            _ship.Step(true, FromOut(0f), 1f, true, false, Dt);
            Assert.IsFalse(_ship.IsInOrbit, "test setup: still in orbit");
            _ship.Bump(Vector2.zero); // cut the boost short

            LockOn();
            Steer(FromOut(0f));

            Assert.IsTrue(_ship.IsSlingshotting);
        }

        [Test]
        public void A_plain_boost_is_not_a_slingshot()
        {
            LockOn();
            Steer(FromOut(0f)); // the last burst was a dive
            _ship.Bump(Vector2.zero);
            Place(new Vector2(30f, 0f), Vector2.zero);

            _ship.Step(true, Vector2.right, 1f, true, false, Dt);

            Assert.IsTrue(_ship.IsBoosting);
            Assert.IsFalse(_ship.IsSlingshotting);
        }

        [Test]
        public void A_bump_ends_the_dive()
        {
            LockOn();
            Steer(FromOut(0f));

            _ship.Bump(FromOut(180f) * 12f);
            Assert.IsFalse(_ship.IsSlingshotting);
            Coast();
            Assert.IsFalse(_ship.IsSlingshotting);
        }

        [Test]
        public void A_new_run_has_the_slingshot_ready()
        {
            LockOn();
            CoolDown();
            ResetForRun();

            LockOn();
            Steer(FromOut(0f));

            Assert.IsTrue(_ship.IsSlingshotting);
        }

        [Test]
        public void The_spear_is_out_during_the_dive()
        {
            var ram = _ship.gameObject.AddComponent<ShipRam>();
            var combat = Make(ScriptableObject.CreateInstance<CombatConfig>());
            SetField(ram, "_config", combat);
            LockOn();
            ram.TickSpear(Dt);
            Assert.IsFalse(ram.IsSpearOut);

            Steer(FromOut(0f));
            ram.TickSpear(Dt);

            Assert.IsTrue(ram.IsSpearOut);
        }

        [TestCase(false, BreakKind.DiveBreak)]
        [TestCase(true, BreakKind.Perfect)]
        public void Breaking_a_rock_during_the_dive_counts_as_a_dive(bool primed, BreakKind expected)
        {
            var ram = _ship.gameObject.AddComponent<ShipRam>();
            SetField(ram, "_config", Make(ScriptableObject.CreateInstance<CombatConfig>()));
            LockOn();
            Steer(FromOut(0f));
            ram.TickSpear(Dt);
            var go = Make(new GameObject("Rock"));
            go.transform.position = (Vector2)_ship.transform.position + _ship.Facing;
            go.AddComponent<SpriteRenderer>();
            var rock = go.AddComponent<Rock>();
            if (primed) rock.Prime();
            var kinds = new List<BreakKind>();
            System.Action<BreakKind, RockTypeDefinition, Vector2> onBroken = (kind, _, _) => kinds.Add(kind);
            GameEvents.OnRockBroken += onBroken;
            try
            {
                ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnRockBroken -= onBroken;
            }

            CollectionAssert.AreEqual(new[] { expected }, kinds);
        }

        // ── With the game's own tuning ───────────────────────────────

        [Test]
        public void With_the_game_tuning_the_dive_reaches_past_the_band()
        {
            var config = AssetDatabase.LoadAssetAtPath<ShipConfig>("Assets/_Game/Data/ShipConfig.asset");
            var arena = AssetDatabase.LoadAssetAtPath<ArenaConfig>("Assets/_Game/Data/ArenaConfig.asset");
            _ship = MakeShip(config, arena);
            Place(new Vector2(arena.OrbitTrackRadius, 0f), new Vector2(0f, config.OrbitSpeed));
            Coast(config.SlingshotWindow * 0.5f);
            Assert.IsTrue(_ship.IsInOrbit, "test setup: not in orbit");

            Steer(FromOut(0f));
            Assert.IsTrue(_ship.IsSlingshotting);
            while (_ship.IsSlingshotting) Coast();

            float reached = ((Vector2)_ship.transform.position).magnitude;
            Assert.That(reached, Is.InRange(arena.OrbitRadius + 5f, arena.ArenaRadius * 0.75f), "too short, or flung across the arena");
        }

        [TestCase(0f)]  // straight at the planet
        [TestCase(8f)]  // off to one side
        public void With_the_game_tuning_flying_past_the_planet_launches_a_dive(float offset)
        {
            var config = AssetDatabase.LoadAssetAtPath<ShipConfig>("Assets/_Game/Data/ShipConfig.asset");
            var arena = AssetDatabase.LoadAssetAtPath<ArenaConfig>("Assets/_Game/Data/ArenaConfig.asset");
            _ship = MakeShip(config, arena);
            Place(new Vector2(-arena.CamFar, offset), new Vector2(config.MaxSpeed, 0f));

            // hold one direction the whole way: in on one side, round, and out on the other
            for (int i = 0; i < 60 * 5 && !_ship.IsInOrbit; i++) Steer(Vector2.right);
            Assert.IsTrue(_ship.IsInOrbit, "never locked on");
            for (int i = 0; i < 60 * 5 && _ship.IsInOrbit; i++) Steer(Vector2.right);

            Assert.IsTrue(_ship.IsSlingshotting);
        }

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

            _ship.Step(true, FromOut(0f), 1f, true, false, Dt); // held by now, so it takes a boost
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

        // locked on for this long, circling counter-clockwise on the track; by default short enough to launch a dive
        private void LockOn(float seconds = 0.5f)
        {
            SetField(_ship, "_relockTimeLeft", 0f);
            Place(new Vector2(Track, 0f), new Vector2(0f, OrbitSpeed));
            Coast(seconds);
            Assert.IsTrue(_ship.IsInOrbit, "test setup: not in orbit");
        }

        // a slingshot was just launched, so the next one isn't ready
        private void CoolDown() => SetField(_ship, "_slingshotCooldownLeft", SlingshotCooldown);

        private void ResetForRun() =>
            typeof(ShipController).GetMethod("ResetForRun", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_ship, null);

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
