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
    /// <summary>Plays the real 3-wave test run, stepping the spawner by hand because Update doesn't run in edit mode.</summary>
    public class WaveDirectorTests
    {
        private const string RunPath = "Assets/_Game/Data/Waves/RunDefinition_Test.asset";
        private const string PrefabPath = "Assets/_Game/Prefabs/Rock.prefab";

        private readonly List<Object> _made = new List<Object>();
        private readonly List<string> _log = new List<string>();
        private RockSpawner _spawner;
        private WaveDirector _director;

        [SetUp]
        public void SetUp()
        {
            _log.Clear();
            Make(new GameObject("Planet")).AddComponent<PlanetHealth>();
            var go = Make(new GameObject("Spawner"));
            _spawner = go.AddComponent<RockSpawner>();
            SetRef(_spawner, "_rockPrefab", AssetDatabase.LoadAssetAtPath<Rock>(PrefabPath));
            SetRef(_spawner, "_arena", Make(ScriptableObject.CreateInstance<ArenaConfig>()));
            _director = go.AddComponent<WaveDirector>();
            SetRef(_director, "_spawner", _spawner);
            SetRef(_director, "_run", AssetDatabase.LoadAssetAtPath<RunDefinition>(RunPath));

            Call(_spawner, "OnEnable");
            Call(_director, "OnEnable");
            GameEvents.OnWaveStarted += LogStarted;
            GameEvents.OnWaveCleared += LogCleared;
            GameEvents.OnAllWavesCleared += LogAll;
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnWaveStarted -= LogStarted;
            GameEvents.OnWaveCleared -= LogCleared;
            GameEvents.OnAllWavesCleared -= LogAll;
            GameEvents.OnWaveCleared -= RequestNext;
            Call(_director, "OnDisable");
            Call(_spawner, "OnDisable");
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void Run_plays_every_wave_in_order_then_ends()
        {
            GameEvents.RunStarted();
            BeatWave();
            GameEvents.NextWaveRequested();
            BeatWave();
            GameEvents.NextWaveRequested();
            BeatWave();
            GameEvents.NextWaveRequested(); // nothing left to start
            Step();
            Step();

            CollectionAssert.AreEqual(
                new[] { "start 1", "clear 1", "start 2", "clear 2", "start 3", "clear 3", "all" }, _log);
        }

        [Test]
        public void Director_waits_for_the_next_wave_call()
        {
            GameEvents.RunStarted();
            BeatWave();
            Step();

            CollectionAssert.AreEqual(new[] { "start 1", "clear 1" }, _log);
        }

        // GameFlow asks for the next wave from inside WaveCleared
        [Test]
        public void Next_wave_can_be_requested_from_inside_WaveCleared()
        {
            // hear WaveCleared after the request, like a HUD that subscribed after GameFlow
            GameEvents.OnWaveCleared -= LogCleared;
            GameEvents.OnWaveCleared += RequestNext;
            GameEvents.OnWaveCleared += LogCleared;

            GameEvents.RunStarted();
            BeatWave();
            BeatWave();
            BeatWave();

            Step();

            CollectionAssert.AreEqual(
                new[] { "start 1", "clear 1", "start 2", "clear 2", "start 3", "clear 3", "all" }, _log);
        }

        [Test]
        public void Request_during_a_wave_is_ignored()
        {
            GameEvents.RunStarted();
            GameEvents.NextWaveRequested();
            Step();

            CollectionAssert.AreEqual(new[] { "start 1" }, _log);
        }

        [Test]
        public void After_game_over_only_a_new_run_starts_a_wave()
        {
            GameEvents.RunStarted();
            BeatWave();
            GameEvents.NextWaveRequested(); // waiting when the game ends
            GameEvents.GameOver();
            GameEvents.NextWaveRequested();
            Step();
            CollectionAssert.AreEqual(new[] { "start 1", "clear 1" }, _log);

            GameEvents.RunStarted();
            Assert.AreEqual("start 1", _log.Last());
        }

        [Test]
        public void Real_waves_heal_the_planet_after_they_are_cleared()
        {
            var planet = Object.FindFirstObjectByType<PlanetHealth>();
            Call(planet, "OnEnable");
            int hpWhenCleared = -1;
            System.Action<int> onCleared = _ => hpWhenCleared = planet.HP;
            GameEvents.OnWaveCleared += onCleared;
            try
            {
                _spawner.StartWave(LoadWave(1), 1);
                planet.TakeDamage(30);
                BeatWave();
            }
            finally
            {
                GameEvents.OnWaveCleared -= onCleared;
                Call(planet, "OnDisable");
            }

            Assert.AreEqual(70, hpWhenCleared);
            Assert.AreEqual(70 + LoadWave(1).ClearHeal, planet.HP);
        }

        [Test]
        public void Next_rock_comes_early_once_no_rock_is_left()
        {
            WaveDefinition wave = LoadWave(1);
            _spawner.StartWave(wave, 1);
            Call(_spawner, "Update");
            Call(_spawner, "Update"); // one rock in flight: the full gap
            Assert.Greater(Timer, wave.EmptyInterval);

            _spawner.ActiveRocks[0].Break(BreakKind.Ram);
            Call(_spawner, "Update");
            Assert.LessOrEqual(Timer, wave.EmptyInterval);
        }

        [Test]
        public void Burst_comes_from_one_side_and_the_finale_from_two_opposite_ones()
        {
            WaveDefinition wave = LoadWave(1);
            var angles = new List<float>();
            _spawner.StartWave(wave, 1);
            for (int i = 0; i < wave.TotalRocks; i++)
            {
                Step();
                Rock rock = _spawner.ActiveRocks.Single();
                angles.Add(Vector2.SignedAngle(Vector2.right, rock.transform.position));
                rock.Break(BreakKind.Ram);
            }

            int burst = wave.Sections[0].Rocks;
            for (int i = 1; i < wave.Sections[1].Rocks; i++)
                Assert.LessOrEqual(Gap(angles[burst], angles[burst + i]), wave.SideWidthDeg + 0.1f);

            int finale = wave.TotalRocks - wave.Sections.Last().Rocks;
            for (int i = finale + 1; i < wave.TotalRocks; i++)
            {
                bool sameSide = (i - finale) % 2 == 0;
                float fromSide = Gap(angles[finale] + (sameSide ? 0f : 180f), angles[i]);
                Assert.LessOrEqual(fromSide, wave.SideWidthDeg + 0.1f, $"finale rock {i - finale}");
            }
        }

        private static float Gap(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a, b));

        private float Timer => (float)typeof(RockSpawner)
            .GetField("_timer", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_spawner);

        private static WaveDefinition LoadWave(int wave) =>
            AssetDatabase.LoadAssetAtPath<WaveDefinition>($"Assets/_Game/Data/Waves/WaveDefinition_0{wave}.asset");

        // Breaks every rock as it spawns, until the wave playing now is cleared
        private void BeatWave()
        {
            int clears = _log.Count(line => line.StartsWith("clear"));
            for (int i = 0; i < 100; i++)
            {
                Step();
                if (_log.Count(line => line.StartsWith("clear")) > clears) return;
                foreach (Rock rock in _spawner.ActiveRocks.ToArray()) rock.Break(BreakKind.Ram);
            }
            Assert.Fail("the wave was never cleared");
        }

        // One frame, with the spawn timer already run out
        private void Step()
        {
            typeof(RockSpawner).GetField("_timer", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_spawner, 0f);
            Call(_director, "Update");
            Call(_spawner, "Update");
        }

        private void LogStarted(int wave) => _log.Add($"start {wave}");
        private void LogCleared(int wave) => _log.Add($"clear {wave}");
        private void LogAll() => _log.Add("all");
        private void RequestNext(int wave) => GameEvents.NextWaveRequested();

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static void Call(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);

        private static void SetRef(Object target, string name, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(name).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
