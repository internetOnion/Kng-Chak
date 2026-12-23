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
    /// <summary>The real endless config, and the main run carrying on past its last wave.</summary>
    public class EndlessTests
    {
        private const string WavesPath = "Assets/_Game/Data/Waves/";

        private readonly List<Object> _made = new List<Object>();
        private readonly List<string> _log = new List<string>();
        private RunDefinition _run;
        private EndlessConfig _endless;
        private PlanetHealth _planet;
        private RockSpawner _spawner;
        private WaveDirector _director;

        [SetUp]
        public void SetUp()
        {
            _log.Clear();
            _run = AssetDatabase.LoadAssetAtPath<RunDefinition>(WavesPath + "RunDefinition_Main.asset");
            _endless = _run.Endless;
            _planet = Make(new GameObject("Planet")).AddComponent<PlanetHealth>();
            var go = Make(new GameObject("Spawner"));
            _spawner = go.AddComponent<RockSpawner>();
            Set(_spawner, "_rockPrefab", AssetDatabase.LoadAssetAtPath<Rock>("Assets/_Game/Prefabs/Rock.prefab"));
            Set(_spawner, "_arena", Make(ScriptableObject.CreateInstance<ArenaConfig>()));
            _director = go.AddComponent<WaveDirector>();
            Set(_director, "_spawner", _spawner);
            Set(_director, "_run", _run);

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
            Call(_director, "OnDisable");
            Call(_director, "OnDestroy");
            Call(_spawner, "OnDisable");
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            foreach (var piece in Object.FindObjectsByType<RockPiece>(FindObjectsSortMode.None)) Object.DestroyImmediate(piece.gameObject);
        }

        [Test]
        public void Keeping_going_plays_wave_4_and_on_without_an_end()
        {
            WinRun();
            _planet.TakeDamage(30);

            GameEvents.EndlessRequested();
            for (int i = 0; i < 6; i++)
            {
                BeatWave();
                GameEvents.NextWaveRequested(); // what GameFlow does after a cleared wave
            }

            CollectionAssert.AreEqual(
                Enumerable.Range(4, 6).SelectMany(n => new[] { $"start {n}", $"clear {n}" }), _log);
            Assert.AreEqual(70, _planet.HP); // the same planet, and endless waves don't heal it
        }

        [Test]
        public void Nothing_starts_before_the_run_is_won()
        {
            GameEvents.EndlessRequested();
            Step();
            CollectionAssert.IsEmpty(_log);

            GameEvents.RunStarted();
            GameEvents.EndlessRequested();
            Step();
            CollectionAssert.AreEqual(new[] { "start 1" }, _log);
        }

        [Test]
        public void Losing_the_planet_ends_endless_and_a_new_run_starts_at_wave_1()
        {
            WinRun();
            GameEvents.EndlessRequested();
            Step();
            // a game over would Destroy the rocks, which edit mode can't. Twice, because a cluster leaves pieces.
            for (int i = 0; i < 2; i++)
                foreach (Rock rock in _spawner.ActiveRocks.ToArray()) rock.Break(BreakKind.Ram);
            Assert.IsEmpty(_spawner.ActiveRocks);
            GameEvents.GameOver();
            GameEvents.NextWaveRequested();
            GameEvents.EndlessRequested();
            Step();
            CollectionAssert.AreEqual(new[] { "start 4" }, _log);

            _log.Clear();
            WinRun(); // the whole main run again, with its end
            CollectionAssert.IsEmpty(_log);
        }

        [Test]
        public void Every_wave_is_harder_than_the_last()
        {
            WaveDefinition last = _endless.BaseWave;
            for (int step = 1; step <= 30; step++)
            {
                WaveDefinition wave = Wave(step);
                Assert.Greater(wave.TotalRocks, last.TotalRocks, $"step {step}");
                Assert.GreaterOrEqual(wave.MaxInFlight, last.MaxInFlight);
                for (int i = 0; i < wave.Sections.Length; i++)
                    Assert.LessOrEqual(wave.Sections[i].SpawnInterval, last.Sections[i].SpawnInterval);
                last = wave;
            }
        }

        [Test]
        public void First_endless_wave_is_already_harder_than_the_last_normal_one()
        {
            WaveDefinition wave = Wave(1);

            Assert.AreSame(_run.Waves.Last(), _endless.BaseWave);
            Assert.AreEqual(4, wave.WaveNumber);
            Assert.Greater(wave.MaxInFlight, _endless.BaseWave.MaxInFlight);
            Assert.Less(wave.Sections[0].SpawnInterval, _endless.BaseWave.Sections[0].SpawnInterval);
            Assert.Greater(ToughShare(wave.RockMix), ToughShare(_endless.BaseWave.RockMix));
        }

        [Test]
        public void Pace_and_rocks_in_flight_stop_at_their_limits_and_plain_rocks_stay()
        {
            WaveDefinition wave = Wave(200);

            Assert.AreEqual(_endless.MaxInFlight, wave.MaxInFlight);
            Assert.IsTrue(wave.Sections.All(section => Mathf.Approximately(section.SpawnInterval, _endless.MinInterval)));
            Assert.Greater(ToughShare(wave.RockMix), 0.5f);
            Assert.Less(ToughShare(wave.RockMix), 1f);
        }

        [Test]
        public void Making_waves_leaves_the_base_wave_as_it_was()
        {
            string before = EditorJsonUtility.ToJson(_endless.BaseWave);

            Wave(5);

            Assert.AreEqual(before, EditorJsonUtility.ToJson(_endless.BaseWave));
        }

        private WaveDefinition Wave(int step) => Make(_endless.MakeWave(_run.Waves.Length + step, step));

        // How much of the mix isn't a plain rock
        private static float ToughShare(RockWeight[] mix) =>
            mix.Where(entry => entry.Type.DisplayName != "Rock").Sum(entry => entry.Weight) / mix.Sum(entry => entry.Weight);

        // Plays waves 1 to 3 to the end, then forgets what was logged
        private void WinRun()
        {
            GameEvents.RunStarted();
            for (int i = 0; i < _run.Waves.Length; i++)
            {
                BeatWave();
                GameEvents.NextWaveRequested();
            }
            Step();
            Assert.AreEqual("all", _log.Last());
            _log.Clear();
        }

        // Breaks every rock as it spawns, until the wave playing now is cleared
        private void BeatWave()
        {
            int clears = _log.Count(line => line.StartsWith("clear"));
            for (int i = 0; i < 1000; i++)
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

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static void Call(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);

        private static void Set(Object target, string name, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(name).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
