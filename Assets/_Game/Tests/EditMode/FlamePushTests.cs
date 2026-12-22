using System.Collections.Generic;
using System.Reflection;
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
    public class FlamePushTests
    {
        private const float Dt = 0.1f;

        private readonly List<Object> _made = new List<Object>();
        private ShipController _ship;
        private FlamePush _flame;

        [SetUp]
        public void SetUp()
        {
            var combat = Make(ScriptableObject.CreateInstance<CombatConfig>());
            SetField(combat, "<FlameReachMin>k__BackingField", 5f);
            SetField(combat, "<FlameReachMax>k__BackingField", 10f);
            SetField(combat, "<FlameBoostReach>k__BackingField", 12f);
            SetField(combat, "<FlameConeDeg>k__BackingField", 50f);
            SetField(combat, "<FlamePushSpeed>k__BackingField", 12f);
            SetField(combat, "<PrimeDuration>k__BackingField", 5f);
            SetField(combat, "<FlareConeDeg>k__BackingField", 100f);
            SetField(combat, "<FlareTiltDeg>k__BackingField", 30f);
            SetField(combat, "<FlareReach>k__BackingField", 12f);
            SetField(combat, "<FlareHangTime>k__BackingField", 2f);

            var go = Make(new GameObject("Ship"));
            _ship = go.AddComponent<ShipController>(); // faces +Y, so the flame points at -Y
            _flame = go.AddComponent<FlamePush>();
            SetField(_flame, "_config", combat);
            SetThrottle(1f);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void Rock_behind_the_ship_is_pushed_away_and_primed()
        {
            var rock = MakeRock(new Vector2(0f, -5f));

            _flame.Push(rock, Dt);

            Assert.That(rock.transform.position.y, Is.EqualTo(-5f - 12f * Dt).Within(1e-4f));
            Assert.That(rock.transform.position.x, Is.EqualTo(0f).Within(1e-4f));
            Assert.IsTrue(rock.IsPrimed);
            Assert.IsNotNull(rock.GetComponent<PrimeGlow>());
        }

        [Test]
        public void Pushing_a_primed_rock_again_adds_no_second_glow()
        {
            var rock = MakeRock(new Vector2(0f, -5f));

            _flame.Push(rock, Dt);
            _flame.Push(rock, Dt);

            Assert.AreEqual(1, rock.GetComponents<PrimeGlow>().Length);
        }

        [Test]
        public void Prime_wears_off_and_a_new_push_primes_again()
        {
            int primedEvents = 0;
            var rock = MakeRock(new Vector2(0f, -5f));
            rock.Primed += () => primedEvents++;

            _flame.Push(rock, Dt);
            rock.TickPrime(4.9f);
            Assert.IsTrue(rock.IsPrimed);
            rock.TickPrime(0.2f);
            Assert.IsFalse(rock.IsPrimed);
            Assert.AreEqual(0f, rock.PrimeTimeLeft);

            _flame.Push(rock, Dt);
            Assert.IsTrue(rock.IsPrimed);
            Assert.AreEqual(2, primedEvents);
            Assert.AreEqual(1, rock.GetComponents<PrimeGlow>().Length);
        }

        [Test]
        public void Pushing_a_primed_rock_restarts_the_timer_without_a_second_event()
        {
            int primedEvents = 0;
            var rock = MakeRock(new Vector2(0f, -5f));
            rock.Primed += () => primedEvents++;

            _flame.Push(rock, Dt);
            rock.TickPrime(4f);
            _flame.Push(rock, Dt);
            rock.TickPrime(4f);

            Assert.IsTrue(rock.IsPrimed);
            Assert.AreEqual(1, primedEvents);
        }

        [Test]
        public void Glow_puts_the_tint_back_when_the_prime_wears_off()
        {
            var rock = MakeRock(new Vector2(0f, -5f));
            var sprite = rock.GetComponent<SpriteRenderer>();
            sprite.color = Color.grey;
            _flame.Push(rock, Dt);
            var glow = rock.GetComponent<PrimeGlow>();
            CallPrivate(glow, "Awake"); // doesn't run by itself in edit mode

            CallPrivate(glow, "Update");
            Assert.AreNotEqual(Color.grey, sprite.color);

            rock.TickPrime(5f);
            CallPrivate(glow, "Update");
            Assert.AreEqual(Color.grey, sprite.color);
            Assert.IsFalse(glow.enabled);
        }

        [TestCase(0f, 5f)]    // in front of the ship
        [TestCase(0f, -11f)]  // behind, but past full-throttle reach
        [TestCase(5f, -1f)]   // behind, but outside the cone
        public void Rock_outside_the_flame_is_left_alone(float x, float y)
        {
            var rock = MakeRock(new Vector2(x, y));

            _flame.Push(rock, Dt);

            Assert.AreEqual(new Vector3(x, y, 0f), rock.transform.position);
            Assert.IsFalse(rock.IsPrimed);
        }

        [Test]
        public void No_throttle_means_no_flame()
        {
            SetThrottle(0f);
            var rock = MakeRock(new Vector2(0f, -3f));

            _flame.Push(rock, Dt);

            Assert.IsFalse(_flame.IsOn);
            Assert.IsFalse(rock.IsPrimed);
        }

        [Test]
        public void Heavier_rock_moves_less()
        {
            var light = MakeRock(new Vector2(0f, -5f), pushMass: 1f);
            var heavy = MakeRock(new Vector2(0f, -5f), pushMass: 0.3f);

            _flame.Push(light, Dt);
            _flame.Push(heavy, Dt);

            Assert.That(heavy.transform.position.y, Is.EqualTo(-5f - 12f * 0.3f * Dt).Within(1e-4f));
            Assert.Greater(heavy.transform.position.y, light.transform.position.y);
        }

        [Test]
        public void Reach_grows_with_throttle_and_boost()
        {
            SetThrottle(0.5f);
            Assert.That(_flame.Reach, Is.EqualTo(7.5f).Within(1e-4f));

            SetPrivate(_ship, "<IsBoosting>k__BackingField", true);
            Assert.That(_flame.Reach, Is.EqualTo(12f).Within(1e-4f));
        }

        [Test]
        public void Broken_rock_is_not_pushed()
        {
            var rock = MakeRock(new Vector2(0f, -5f));
            rock.Break(BreakKind.Ram);

            _flame.Push(rock, Dt);

            Assert.IsFalse(rock.IsPrimed);
        }

        [Test]
        public void Update_finds_trigger_rocks_in_the_flame()
        {
            var behind = MakeRock(new Vector2(0f, -5f));
            var inFront = MakeRock(new Vector2(0f, 5f));
            foreach (var rock in new[] { behind, inFront })
            {
                var body = rock.gameObject.AddComponent<Rigidbody2D>(); // as on the Rock prefab: kinematic body, trigger circle
                body.bodyType = RigidbodyType2D.Kinematic;
                rock.gameObject.AddComponent<CircleCollider2D>().isTrigger = true;
            }
            Physics2D.SyncTransforms();

            CallPrivate(_flame, "Update");

            Assert.IsTrue(behind.IsPrimed);
            Assert.IsFalse(inFront.IsPrimed);
        }

        [Test]
        public void Orbit_flare_primes_a_rock_above_the_ship_and_makes_it_hang()
        {
            PutInOrbit();
            var rock = MakeRock(new Vector2(0f, 17f));

            _flame.Push(rock, Dt);

            Assert.IsTrue(rock.IsPrimed);
            Assert.IsTrue(rock.IsHanging);
            Assert.AreEqual(new Vector3(0f, 17f, 0f), rock.transform.position, "the flare must not push");
            rock.TickHang(1.9f);
            Assert.IsTrue(rock.IsHanging);
            rock.TickHang(0.2f);
            Assert.IsFalse(rock.IsHanging);
        }

        [Test]
        public void Orbit_flare_slows_a_comet_without_stopping_it()
        {
            PutInOrbit();
            var comet = MakeRock(new Vector2(0f, 17f));
            SetField(comet.RockType, "<FallSpeed>k__BackingField", 7.5f);
            SetField(comet.RockType, "<PrimedSpeedFactor>k__BackingField", 0.5f);

            _flame.Push(comet, Dt);

            Assert.IsTrue(comet.IsPrimed);
            Assert.IsFalse(comet.IsHanging);
            Assert.That(comet.FallSpeed, Is.EqualTo(3.75f).Within(1e-4f));
            Assert.AreEqual(new Vector3(0f, 17f, 0f), comet.transform.position, "the flare must not push");
        }

        [TestCase(5f, 12.6f)]  // behind the tail, where the normal flame would be
        [TestCase(0f, 9f)]     // toward the planet
        [TestCase(0f, 25f)]    // above, but past the reach
        public void Rock_outside_the_orbit_flare_is_left_alone(float x, float y)
        {
            PutInOrbit();
            var rock = MakeRock(new Vector2(x, y));

            _flame.Push(rock, Dt);

            Assert.IsFalse(rock.IsPrimed);
            Assert.IsFalse(rock.IsHanging);
        }

        // the ship is above the planet: counter-clockwise flies toward -X, clockwise toward +X
        [TestCase(1f, -5.6f, true)]
        [TestCase(1f, 5.6f, false)]
        [TestCase(-1f, 5.6f, true)]
        [TestCase(-1f, -5.6f, false)]
        public void Orbit_flare_leans_the_way_the_ship_circles(float orbitDirection, float rockX, bool caught)
        {
            PutInOrbit();
            SetPrivate(_ship, "_orbitDir", orbitDirection);
            var rock = MakeRock(new Vector2(rockX, 14.6f)); // about 70° to the side of straight up

            _flame.Push(rock, Dt);

            Assert.AreEqual(caught, rock.IsPrimed);
            Assert.AreEqual(caught, rock.IsHanging);
        }

        [Test]
        public void Normal_flame_does_not_make_a_rock_hang()
        {
            var rock = MakeRock(new Vector2(0f, -5f));

            _flame.Push(rock, Dt);

            Assert.IsFalse(rock.IsHanging);
        }

        // above the planet, flying along the track toward -X, engine off as in the game
        private void PutInOrbit()
        {
            _ship.transform.SetPositionAndRotation(new Vector3(0f, 12.6f, 0f), Quaternion.Euler(0f, 0f, 90f));
            SetPrivate(_ship, "<IsInOrbit>k__BackingField", true);
            SetThrottle(0f);
        }

        private void SetThrottle(float value) => SetPrivate(_ship, "_throttle", value);

        private Rock MakeRock(Vector2 position, float pushMass = 1f)
        {
            var type = Make(ScriptableObject.CreateInstance<RockTypeDefinition>());
            SetField(type, "<PushMass>k__BackingField", pushMass);

            var go = Make(new GameObject("Rock"));
            go.transform.position = position;
            go.AddComponent<SpriteRenderer>(); // Rock tints its sprite, as on the prefab
            var rock = go.AddComponent<Rock>();
            SetField(rock, "_rockType", type);
            return rock;
        }

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static void CallPrivate(object target, string name) =>
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        // for runtime state that isn't serialized (throttle, boosting)
        private static void SetPrivate(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"no field {name} on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static void SetField(Object target, string name, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(name);
            Assert.IsNotNull(prop, $"no serialized field {name} on {target.GetType().Name}");
            switch (value)
            {
                case int i: prop.intValue = i; break;
                case float f: prop.floatValue = f; break;
                case bool b: prop.boolValue = b; break;
                case Object o: prop.objectReferenceValue = o; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
