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
            Cosmetics.KeyPrefix = "kc.test.";
            Progress.Clear();
            Cosmetics.Clear();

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
            Cosmetics.Clear();
            Progress.KeyPrefix = _savedPrefix;
            Cosmetics.KeyPrefix = _savedPrefix;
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
        public void The_first_Ember_clear_unlocks_Glacier_and_endless_once()
        {
            CollectionAssert.AreEqual(new[] { "GLACIER", "ENDLESS" }, Progress.RecordClear());
            Assert.IsTrue(Progress.IsUnlocked(1));
            Assert.IsTrue(Progress.EndlessUnlocked);
            Assert.IsEmpty(Progress.RecordClear());   // clearing Ember again unlocks nothing new
        }

        [Test]
        public void Clearing_Glacier_unlocks_Foundry_and_the_last_planet_unlocks_nothing_more()
        {
            Progress.RecordClear();
            Progress.Select(1);
            CollectionAssert.AreEqual(new[] { "FOUNDRY" }, Progress.RecordClear());
            Progress.Select(2);
            Assert.IsEmpty(Progress.RecordClear());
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
            Assert.AreEqual("NEW SKIN: MAGENTA FLAME", _results.UnlockLine);   // a failed run can still earn a skin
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
            const string line = "GLACIER + ENDLESS UNLOCKED   ·   NEW SKIN: GOLD NOSE";   // no planet hits: flawless
            Assert.AreEqual(line, _results.UnlockLine);

            _results.Show(_flow.Current);   // shown again (e.g. re-enabled): still one unlock
            Assert.AreEqual(line, _results.UnlockLine);

            _flow.ToTitle();
            Assert.AreEqual(GameFlow.State.Start, _flow.Current);
            Assert.IsTrue(_title.IsShowing);
            Assert.IsFalse(_results.IsShowing);
            Assert.IsTrue(_title.PlanetInteractable(1));

            _flow.Play();
            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
        }

        [Test]
        public void Clearing_endless_does_not_earn_the_last_planets_skin()
        {
            Progress.RecordClear();   // Ember: opens Glacier and endless
            Progress.Select(1);
            Progress.SelectEndless();

            _flow.Play();
            Call("HandleAllWavesCleared");

            Assert.AreEqual("PLANET SAVED", _results.Headline);
            Assert.AreEqual("", _results.UnlockLine);
            Assert.IsFalse(Cosmetics.IsUnlocked("body_frost"));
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
