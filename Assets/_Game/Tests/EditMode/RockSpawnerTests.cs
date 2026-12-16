using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>Plays one wave of plain rocks, stepping the spawner by hand because Update doesn't run in edit mode.</summary>
    public class RockSpawnerTests
    {
        private readonly List<Object> _made = new List<Object>();
        private readonly List<int> _cleared = new List<int>();
        private RockSpawner _spawner;

        [SetUp]
        public void SetUp()
        {
            _cleared.Clear();
            GameEvents.OnWaveCleared += _cleared.Add;
            _spawner = Make(new GameObject("Spawner")).AddComponent<RockSpawner>();
            Set(_spawner, "_rockPrefab", p => p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Rock>("Assets/_Game/Prefabs/Rock.prefab"));
            Set(_spawner, "_arena", p => p.objectReferenceValue = Make(ScriptableObject.CreateInstance<ArenaConfig>()));
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnWaveCleared -= _cleared.Add;
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void Never_more_than_MaxInFlight_and_a_free_slot_refills()
        {
            StartWave(totalRocks: 5, maxInFlight: 2);

            for (int i = 0; i < 10; i++)
            {
                Step();
                Assert.LessOrEqual(_spawner.ActiveRocks.Count, 2);
            }
            Assert.AreEqual(2, _spawner.ActiveRocks.Count);

            _spawner.ActiveRocks[0].Break(BreakKind.Ram);
            Assert.AreEqual(1, _spawner.ActiveRocks.Count);
            Step();
            Assert.AreEqual(2, _spawner.ActiveRocks.Count);
        }

        [Test]
        public void Spawns_exactly_TotalRocks()
        {
            StartWave(totalRocks: 5, maxInFlight: 2);

            int spawned = 0;
            for (int i = 0; i < 20; i++)
            {
                Step();
                foreach (Rock rock in _spawner.ActiveRocks.ToArray())
                {
                    spawned++;
                    rock.Break(BreakKind.Ram);
                }
            }

            Assert.AreEqual(5, spawned);
        }

        [Test]
        public void WaveCleared_comes_once_and_only_after_the_last_rock_is_gone()
        {
            StartWave(totalRocks: 3, maxInFlight: 3);
            for (int i = 0; i < 5; i++) Step();
            Assert.AreEqual(3, _spawner.ActiveRocks.Count);

            foreach (Rock rock in _spawner.ActiveRocks.ToArray())
            {
                Step();
                CollectionAssert.IsEmpty(_cleared);
                rock.Break(BreakKind.Ram);
            }
            Step();
            Step();

            CollectionAssert.AreEqual(new[] { 7 }, _cleared);
        }

        [Test]
        public void Wave_is_not_cleared_while_rocks_are_still_to_spawn()
        {
            StartWave(totalRocks: 2, maxInFlight: 1);
            Step();
            _spawner.ActiveRocks.Single().Break(BreakKind.Ram);

            Call("Update"); // nothing in flight, and the next rock is still waiting for its spawn time

            CollectionAssert.IsEmpty(_cleared);
            Assert.IsTrue(_spawner.IsPlaying);
        }

        private void StartWave(int totalRocks, int maxInFlight)
        {
            var type = AssetDatabase.LoadAssetAtPath<RockTypeDefinition>("Assets/_Game/Data/Rocks/RockType_Rock.asset");
            var wave = Make(ScriptableObject.CreateInstance<WaveDefinition>());
            Set(wave, "<TotalRocks>k__BackingField", p => p.intValue = totalRocks);
            Set(wave, "<MaxInFlight>k__BackingField", p => p.intValue = maxInFlight);
            Set(wave, "<SpawnInterval>k__BackingField", p => p.floatValue = 1000f); // only Step runs the timer out
            Set(wave, "<RockMix>k__BackingField", p =>
            {
                p.arraySize = 1;
                SerializedProperty entry = p.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("<Type>k__BackingField").objectReferenceValue = type;
                entry.FindPropertyRelative("<Weight>k__BackingField").floatValue = 1f;
            });
            _spawner.StartWave(wave, 7);
        }

        // One frame, with the spawn timer already run out
        private void Step()
        {
            typeof(RockSpawner).GetField("_timer", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_spawner, 0f);
            Call("Update");
        }

        private void Call(string method) =>
            typeof(RockSpawner).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_spawner, null);

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static void Set(Object target, string name, System.Action<SerializedProperty> set)
        {
            var so = new SerializedObject(target);
            set(so.FindProperty(name));
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
