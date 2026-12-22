using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    public class ActiveRocksTests
    {
        private readonly List<Object> _made = new List<Object>();
        private ArenaConfig _arena; // planet radius 10 by default
        private RockSpawner _spawner;

        [SetUp]
        public void SetUp()
        {
            _arena = Make(ScriptableObject.CreateInstance<ArenaConfig>());
            Make(new GameObject("Planet")).AddComponent<PlanetHealth>();
            _spawner = Make(new GameObject("Spawner")).AddComponent<RockSpawner>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void TimeToImpact_is_the_gap_to_the_surface_over_fall_speed()
        {
            // centre 21 from the planet, minus planet radius 10 and rock radius 1 = a gap of 10
            var rock = AddRock(new Vector2(0f, 21f), fallSpeed: 2f, size: 1f);

            Assert.That(rock.TimeToImpact, Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void TimeToImpact_is_never_negative()
        {
            var rock = AddRock(Vector2.zero, fallSpeed: 2f);

            Assert.AreEqual(0f, rock.TimeToImpact);
        }

        [Test]
        public void TimeToImpact_is_infinite_for_a_rock_that_does_not_fall()
        {
            var rock = AddRock(new Vector2(0f, 21f), fallSpeed: 0f);

            Assert.AreEqual(float.PositiveInfinity, rock.TimeToImpact);
        }

        [Test]
        public void Hanging_rock_stays_put_and_lands_later()
        {
            var rock = AddRock(new Vector2(0f, 21f), fallSpeed: 2f, size: 1f);
            // not through Update: Time.deltaTime can be 0 in edit mode, and then no rock moves
            var fallStep = typeof(Rock).GetMethod("FallStep", BindingFlags.NonPublic | BindingFlags.Instance);

            rock.Hang(100f);
            Assert.That(rock.TimeToImpact, Is.EqualTo(105f).Within(1e-3f)); // 5 s of falling after the hang
            Assert.AreEqual(0f, fallStep.Invoke(rock, new object[] { 0.5f }));

            rock.TickHang(100f);
            Assert.AreEqual(1f, fallStep.Invoke(rock, new object[] { 0.5f }), "the rock must fall again after the hang");
        }

        [Test]
        public void Primed_comet_falls_at_half_speed_until_the_prime_wears_off()
        {
            var comet = AddRock(new Vector2(0f, 41f), LoadType("Comet"));
            Assert.That(comet.FallSpeed, Is.EqualTo(7.5f).Within(1e-4f));

            comet.Prime(6f);
            Assert.That(comet.FallSpeed, Is.EqualTo(3.75f).Within(1e-4f));
            comet.TickPrime(5f);
            Assert.That(comet.FallSpeed, Is.EqualTo(3.75f).Within(1e-4f));

            comet.TickPrime(1f);
            Assert.That(comet.FallSpeed, Is.EqualTo(7.5f).Within(1e-4f));

            comet.Prime(6f); // heated again
            Assert.That(comet.FallSpeed, Is.EqualTo(3.75f).Within(1e-4f));
        }

        [TestCase("Rock")]
        [TestCase("Shard")]
        [TestCase("Iron")]
        [TestCase("Cluster")]
        public void Other_rocks_keep_their_speed_while_primed(string typeName)
        {
            var type = LoadType(typeName);
            var rock = AddRock(new Vector2(0f, 41f), type);

            rock.Prime(6f);

            Assert.Greater(type.FallSpeed, 0f);
            Assert.AreEqual(type.FallSpeed, rock.FallSpeed);
        }

        [Test]
        public void Primed_comet_covers_half_the_distance_of_an_unprimed_one()
        {
            var start = new Vector2(0f, 41f);
            var cold = AddRock(start, LoadType("Comet"));
            var hot = AddRock(start, LoadType("Comet"));
            hot.Prime(6f);

            // one frame of the real fall, the same length for both
            var update = typeof(Rock).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
            update.Invoke(cold, null);
            update.Invoke(hot, null);

            float coldFall = start.y - cold.transform.position.y;
            Assert.Greater(coldFall, 0f);
            Assert.That(start.y - hot.transform.position.y, Is.EqualTo(coldFall / 2f).Within(1).Percent);
        }

        [Test]
        public void TimeToImpact_uses_the_slowed_speed_while_primed()
        {
            var comet = AddRock(new Vector2(0f, 41f), LoadType("Comet"));
            float fullSpeedTime = comet.TimeToImpact;

            comet.Prime(6f);
            Assert.That(comet.TimeToImpact, Is.EqualTo(2f * fullSpeedTime).Within(1e-4f));

            comet.TickPrime(6f);
            Assert.That(comet.TimeToImpact, Is.EqualTo(fullSpeedTime).Within(1e-4f));
        }

        [Test]
        public void SoonestImpact_goes_by_time_not_distance()
        {
            AddRock(new Vector2(0f, 21f), fallSpeed: 1f);              // near but slow: 10 s
            var fast = AddRock(new Vector2(0f, 41f), fallSpeed: 10f);  // far but fast: 3 s

            Assert.AreSame(fast, _spawner.SoonestImpact);
        }

        [Test]
        public void Broken_rock_leaves_the_list_at_once()
        {
            var first = AddRock(new Vector2(0f, 21f), fallSpeed: 2f);
            var second = AddRock(new Vector2(0f, 41f), fallSpeed: 2f);

            first.Break(BreakKind.Ram);

            CollectionAssert.AreEqual(new[] { second }, _spawner.ActiveRocks.ToArray());
            Assert.AreSame(second, _spawner.SoonestImpact);
        }

        [Test]
        public void SoonestImpact_is_null_without_rocks()
        {
            Assert.IsEmpty(_spawner.ActiveRocks);
            Assert.IsNull(_spawner.SoonestImpact);
        }

        private Rock AddRock(Vector2 position, float fallSpeed, float size = 1f)
        {
            var type = Make(ScriptableObject.CreateInstance<RockTypeDefinition>());
            SetField(type, "<FallSpeed>k__BackingField", p => p.floatValue = fallSpeed);
            SetField(type, "<Size>k__BackingField", p => p.floatValue = size);
            return AddRock(position, type);
        }

        private Rock AddRock(Vector2 position, RockTypeDefinition type)
        {
            var go = Make(new GameObject("Rock"));
            go.transform.position = position;
            go.AddComponent<SpriteRenderer>(); // Rock tints its sprite, as on the prefab
            var rock = go.AddComponent<Rock>();
            SetField(rock, "_arena", p => p.objectReferenceValue = _arena);
            rock.Init(type);

            // put it in flight directly, so the test picks where it is
            var inFlight = typeof(RockSpawner).GetField("_rockInFlight", BindingFlags.NonPublic | BindingFlags.Instance);
            ((List<Rock>)inFlight.GetValue(_spawner)).Add(rock);
            return rock;
        }

        // the game's own rock type, so the tests cover its real numbers
        private static RockTypeDefinition LoadType(string name)
        {
            var type = AssetDatabase.LoadAssetAtPath<RockTypeDefinition>($"Assets/_Game/Data/Rocks/RockType_{name}.asset");
            Assert.IsNotNull(type, $"no rock type {name}");
            return type;
        }

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static void SetField(Object target, string name, System.Action<SerializedProperty> set)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(name);
            Assert.IsNotNull(prop, $"no serialized field {name} on {target.GetType().Name}");
            set(prop);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
