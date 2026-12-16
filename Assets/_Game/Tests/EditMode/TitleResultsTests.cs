using System.Reflection;
using KngChak.Flow;
using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class TitleResultsTests
    {
        private GameObject _go;
        private GameFlow _flow;
        private TitleScreen _title;
        private ResultsScreen _results;
        private string _savedPrefix;

        [SetUp]
        public void SetUp()
        {
            // never touch the player's real save
            _savedPrefix = Progress.KeyPrefix;
            Progress.KeyPrefix = "kc.test.";
            Progress.Clear();

            _go = new GameObject("Flow");
            _flow = _go.AddComponent<GameFlow>();   // EditMode: Awake, OnEnable and Start don't run
            _title = _go.AddComponent<TitleScreen>();
            _results = _go.AddComponent<ResultsScreen>();
            _title.Build();
            _results.Build();
            _flow.StateChanged += _title.Show;
            _flow.StateChanged += _results.Show;
            _title.Show(_flow.Current);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            Time.timeScale = 1f;
            Progress.Clear();
            Progress.KeyPrefix = _savedPrefix;
        }

        // ── Progress ────────────────────────────────────────────────

        [Test]
        public void Only_the_first_planet_starts_unlocked()
        {
            Assert.IsTrue(Progress.IsUnlocked(0));
            Assert.IsFalse(Progress.IsUnlocked(1));
            Assert.IsFalse(Progress.EndlessUnlocked);
        }

        [Test]
        public void A_clear_unlocks_the_next_planet_once()
        {
            Assert.AreEqual("GLACIER", Progress.RecordClear());
            Assert.IsTrue(Progress.IsUnlocked(1));
            Assert.IsNull(Progress.RecordClear());   // clearing Ember again unlocks nothing new
        }

        [Test]
        public void Clearing_the_last_planet_unlocks_endless()
        {
            Progress.RecordClear();
            Progress.Select(1);
            Progress.RecordClear();
            Progress.Select(2);

            Assert.AreEqual("ENDLESS", Progress.RecordClear());
            Assert.IsTrue(Progress.EndlessUnlocked);
        }

        [Test]
        public void Locked_planets_and_endless_cannot_be_selected()
        {
            Assert.IsFalse(Progress.Select(1));
            Assert.IsFalse(Progress.SelectEndless());
            Assert.AreEqual(0, Progress.Selected);
        }

        // ── Run stats ───────────────────────────────────────────────

        [Test]
        public void Run_stats_count_and_reset()
        {
            var stats = new RunStats();
            stats.WaveStarted(4);
            stats.ScoreAdded(100);
            stats.ScoreAdded(50);
            stats.RockBroken(BreakKind.Perfect, null, Vector2.zero);
            stats.RockBroken(BreakKind.Ram, null, Vector2.zero);

            Assert.AreEqual(4, stats.Wave);
            Assert.AreEqual(150, stats.Score);
            Assert.AreEqual(2, stats.Breaks);
            Assert.AreEqual(1, stats.Perfects);

            stats.Reset();
            Assert.AreEqual(0, stats.Score + stats.Breaks + stats.Perfects);
        }

        [Test]
        public void Wave_survives_a_reset_that_arrives_after_wave_1_started()
        {
            var stats = new RunStats();
            stats.WaveStarted(3);   // last run

            stats.WaveStarted(1);   // the new run, heard before its RunStarted
            stats.Reset();

            Assert.AreEqual(1, stats.Wave);
        }

        // ── GameFlow ────────────────────────────────────────────────

        [Test]
        public void Play_and_ToTitle_do_nothing_mid_run()
        {
            _flow.Play();
            _flow.Play();
            _flow.ToTitle();

            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
        }

        [Test]
        public void Tap_to_start_stays_on_without_the_screens()
        {
            var go = new GameObject();
            try { Assert.IsTrue(go.AddComponent<GameFlow>().TapToStart); }
            finally { Object.DestroyImmediate(go); }
        }

        // ── Screens ─────────────────────────────────────────────────

        [Test]
        public void Title_shows_locked_planets_locked()
        {
            Assert.IsTrue(_title.IsShowing);
            Assert.AreEqual("SELECTED", _title.PlanetStatus(0));
            Assert.AreEqual("LOCKED", _title.PlanetStatus(1));
            Assert.IsFalse(_title.PlanetInteractable(1));
            Assert.IsFalse(_title.EndlessInteractable);
        }

        [Test]
        public void Failed_run_shows_its_stats()
        {
            _flow.Play();
            _results.Stats.WaveStarted(3);
            _results.Stats.ScoreAdded(420);
            _results.Stats.RockBroken(BreakKind.Perfect, null, Vector2.zero);

            Call("HandleGameOver");

            Assert.IsTrue(_results.IsShowing);
            Assert.AreEqual("PLANET LOST", _results.Headline);
            Assert.AreEqual("WAVE 3", _results.WaveLine);
            Assert.AreEqual("SCORE 420", _results.ScoreLine);
            Assert.AreEqual("PERFECT × 1", _results.PerfectLine);
            Assert.AreEqual("", _results.UnlockLine);
        }

        [Test]
        public void Title_run_results_title_loop()
        {
            _flow.Play();
            Assert.IsFalse(_title.IsShowing);
            Assert.IsFalse(_results.IsShowing);

            Call("HandleAllWavesCleared");
            Assert.IsTrue(_results.IsShowing);
            Assert.AreEqual("PLANET SAVED", _results.Headline);
            Assert.AreEqual("GLACIER UNLOCKED", _results.UnlockLine);

            _results.Show(_flow.Current);   // shown again (e.g. re-enabled): still one unlock
            Assert.AreEqual("GLACIER UNLOCKED", _results.UnlockLine);

            _flow.ToTitle();
            Assert.AreEqual(GameFlow.State.Start, _flow.Current);
            Assert.IsTrue(_title.IsShowing);
            Assert.IsFalse(_results.IsShowing);
            Assert.IsTrue(_title.PlanetInteractable(1));

            _flow.Play();
            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
        }

        // the handlers GameFlow subscribes in OnEnable, which doesn't run in EditMode
        private void Call(string handler)
        {
            var m = typeof(GameFlow).GetMethod(handler, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(m, handler);
            m.Invoke(_flow, null);
        }
    }
}
