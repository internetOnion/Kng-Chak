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
    /// <summary>Plays a wave of one cluster with the real rock data, stepping the spawner by hand.</summary>
    public class ClusterSplitTests
    {
        private const string RocksPath = "Assets/_Game/Data/Rocks/";

        private readonly List<Object> _made = new List<Object>();
        private RockSpawner _spawner;
        private RockTypeDefinition _shard;
        private int _cleared;

        [SetUp]
        public void SetUp()
        {
            _cleared = 0;
            GameEvents.OnWaveCleared += CountCleared;
            _shard = AssetDatabase.LoadAssetAtPath<RockTypeDefinition>(RocksPath + "RockType_Shard.asset");
            Make(new GameObject("Planet")).AddComponent<PlanetHealth>();
            _spawner = Make(new GameObject("Spawner")).AddComponent<RockSpawner>();
            Set(_spawner, "_rockPrefab", p => p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Rock>("Assets/_Game/Prefabs/Rock.prefab"));
            Set(_spawner, "_arena", p => p.objectReferenceValue = Make(ScriptableObject.CreateInstance<ArenaConfig>()));
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnWaveCleared -= CountCleared;
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void Broken_cluster_leaves_three_shards_around_it()
        {
            Rock cluster = SpawnOnly("RockType_Cluster");
            Vector2 centre = cluster.transform.position;

            cluster.Break(BreakKind.Ram);

            Rock[] shards = _spawner.ActiveRocks.ToArray();
            Assert.AreEqual(3, shards.Length);
            Assert.IsTrue(shards.All(rock => rock.RockType == _shard && rock.IsInPlay));
            Assert.AreEqual(4, _shard.DamagePercent);
            Assert.AreEqual(3, shards.Select(rock => (Vector2)rock.transform.position - centre).Distinct().Count());
        }

        [Test]
        public void Wave_clears_only_after_every_shard_is_gone()
        {
            SpawnOnly("RockType_Cluster").Break(BreakKind.Ram);

            foreach (Rock shard in _spawner.ActiveRocks.ToArray())
            {
                Call(_spawner, "Update");
                Assert.AreEqual(0, _cleared);
                shard.Break(BreakKind.Ram);
            }
            Call(_spawner, "Update");

            Assert.AreEqual(1, _cleared);
        }

        [Test]
        public void Shards_cannot_be_touched_until_the_safe_time_ends()
        {
            Rock cluster = SpawnOnly("RockType_Cluster");
            float safeTime = cluster.RockType.SplitSafeTime;
            Assert.Greater(safeTime, 0f);

            cluster.Break(BreakKind.Ram);

            foreach (Rock shard in _spawner.ActiveRocks.ToArray())
            {
                var hitCircle = shard.GetComponent<CircleCollider2D>();
                Assert.IsFalse(hitCircle.enabled);
                shard.TickSafe(safeTime * 0.5f);
                Assert.IsFalse(hitCircle.enabled);
                shard.TickSafe(safeTime * 0.6f);
                Assert.IsTrue(hitCircle.enabled);
            }
        }

        [Test]
        public void Spawned_rocks_can_be_touched_at_once()
        {
            Assert.IsTrue(SpawnOnly("RockType_Cluster").GetComponent<CircleCollider2D>().enabled);
        }

        [Test]
        public void Other_rocks_do_not_split()
        {
            SpawnOnly("RockType_Rock").Break(BreakKind.Ram);

            Assert.IsEmpty(_spawner.ActiveRocks);
        }

        [Test]
        public void Fling_moves_the_rock_then_stops()
        {
            Rock cluster = SpawnOnly("RockType_Cluster");
            cluster.Fling(new Vector2(10f, 0f), 1f);

            float first = FlingStep(cluster, 0.5f).x;
            float second = FlingStep(cluster, 0.5f).x;

            Assert.That(first, Is.EqualTo(5f).Within(1e-4f));
            Assert.That(second, Is.EqualTo(2.5f).Within(1e-4f)); // half the time left, half the speed
            Assert.AreEqual(Vector2.zero, FlingStep(cluster, 0.5f));
        }

        // Starts a wave of one rock of this type and returns the rock
        private Rock SpawnOnly(string typeName)
        {
            var type = AssetDatabase.LoadAssetAtPath<RockTypeDefinition>(RocksPath + typeName + ".asset");
            var wave = Make(ScriptableObject.CreateInstance<WaveDefinition>());
            Set(wave, "<TotalRocks>k__BackingField", p => p.intValue = 1);
            Set(wave, "<RockMix>k__BackingField", p =>
            {
                p.arraySize = 1;
                SerializedProperty entry = p.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("<Type>k__BackingField").objectReferenceValue = type;
                entry.FindPropertyRelative("<Weight>k__BackingField").floatValue = 1f;
            });

            _spawner.StartWave(wave, 1);
            Call(_spawner, "Update");
            return _spawner.ActiveRocks.Single();
        }

        private void CountCleared(int wave) => _cleared++;

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static Vector2 FlingStep(Rock rock, float deltaTime) =>
            (Vector2)Call(rock, "FlingStep", deltaTime);

        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);

        private static void Set(Object target, string name, System.Action<SerializedProperty> set)
        {
            var so = new SerializedObject(target);
            set(so.FindProperty(name));
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
