using System.Collections.Generic;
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
    public class ShipRamTests
    {
        private readonly List<Object> _made = new List<Object>();
        private ShipController _ship;
        private ShipRam _ram;

        [SetUp]
        public void SetUp()
        {
            var combat = Make(ScriptableObject.CreateInstance<CombatConfig>());
            SetField(combat, "<RamScore>k__BackingField", 1);
            SetField(combat, "<RamBumpStrength>k__BackingField", 10f);

            var go = Make(new GameObject("Ship"));
            _ship = go.AddComponent<ShipController>(); // faces +Y (transform.up)
            _ram = go.AddComponent<ShipRam>();
            SetField(_ram, "_config", combat);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void Rock_in_front_of_the_ship_breaks()
        {
            var rock = MakeRock(new Vector2(0f, 1f));

            _ram.Ram(rock);

            Assert.IsTrue(rock.IsBroken);
        }

        [Test]
        public void Front_break_raises_RockBroken_and_scores_one()
        {
            var rock = MakeRock(new Vector2(0.5f, 1f));
            int broken = 0;
            var scores = new List<int>();
            System.Action<BreakKind, RockTypeDefinition, Vector2> onBroken = (_, _, _) => broken++;
            System.Action<int> onScore = scores.Add;
            GameEvents.OnRockBroken += onBroken;
            GameEvents.OnScoreAdded += onScore;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnRockBroken -= onBroken;
                GameEvents.OnScoreAdded -= onScore;
            }

            Assert.AreEqual(1, broken);
            CollectionAssert.AreEqual(new[] { 1 }, scores);
        }

        [Test]
        public void Rock_behind_the_ship_bumps_it_away_and_survives()
        {
            var rock = MakeRock(new Vector2(0f, -1f));

            _ram.Ram(rock);

            Assert.IsFalse(rock.IsBroken);
            Assert.That(_ship.Velocity.x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(_ship.Velocity.y, Is.EqualTo(10f).Within(1e-4f)); // pushed forward, away from the rock, by RamBumpStrength
        }

        [Test]
        public void Unprimed_armored_rock_in_front_bumps_the_ship_back()
        {
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true);

            _ram.Ram(rock);

            Assert.IsFalse(rock.IsBroken);
            Assert.That(_ship.Velocity.y, Is.EqualTo(-10f).Within(1e-4f)); // pushed backward, away from the rock
        }

        [Test]
        public void Primed_armored_rock_in_front_breaks()
        {
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true);
            rock.Prime();

            _ram.Ram(rock);

            Assert.IsTrue(rock.IsBroken);
        }

        [Test]
        public void Already_broken_rock_does_nothing()
        {
            var rock = MakeRock(new Vector2(0f, -1f));
            rock.Break(BreakKind.Ram);
            int scored = 0;
            System.Action<int> onScore = _ => scored++;
            GameEvents.OnScoreAdded += onScore;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnScoreAdded -= onScore;
            }

            Assert.AreEqual(0, scored);
            Assert.AreEqual(Vector2.zero, _ship.Velocity);
        }

        [TestCase(false, BreakKind.Ram)]
        [TestCase(true, BreakKind.PushBreak)]
        public void Break_reports_kind_type_and_position(bool primed, BreakKind expected)
        {
            var rock = MakeRock(new Vector2(0.5f, 1f));
            if (primed) rock.Prime();
            var events = new List<(BreakKind, RockTypeDefinition, Vector2)>();
            System.Action<BreakKind, RockTypeDefinition, Vector2> onBroken = (k, t, p) => events.Add((k, t, p));
            GameEvents.OnRockBroken += onBroken;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnRockBroken -= onBroken;
            }

            CollectionAssert.AreEqual(new[] { (expected, rock.RockType, new Vector2(0.5f, 1f)) }, events);
        }

        private Rock MakeRock(Vector2 position, bool needsPrime = false)
        {
            var type = Make(ScriptableObject.CreateInstance<RockTypeDefinition>());
            SetField(type, "<NeedsPrime>k__BackingField", needsPrime);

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
