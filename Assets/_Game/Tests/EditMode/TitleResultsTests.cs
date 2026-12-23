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
            _savedPrefix = Cosmetics.KeyPrefix;
            Cosmetics.KeyPrefix = "kc.test.";
            Cosmetics.Clear();

            _go = new GameObject("Flow");
            _flow = _go.AddComponent<GameFlow>();   // EditMode: Awake, OnEnable and Start don't run
            _title = _go.AddComponent<TitleScreen>();
            _results = _go.AddComponent<ResultsScreen>();
            typeof(ResultsScreen).GetField("_flow", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_results, _flow);   // Awake's job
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
            Cosmetics.Clear();
            Cosmetics.KeyPrefix = _savedPrefix;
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
        public void Results_offer_play_again_and_home()
        {
            _flow.Play();
            Call("HandleGameOver");

            CollectionAssert.AreEqual(new[] { "PLAY AGAIN", "HOME" }, Buttons());
        }

        private string[] Buttons()
        {
            return System.Array.ConvertAll(_go.transform.Find("ResultsCanvas").GetComponentsInChildren<UnityEngine.UI.Button>(),
                b => b.GetComponentInChildren<UnityEngine.UI.Text>(true).text);
        }

        [Test]
        public void A_win_asks_to_keep_going_and_finish_shows_the_results_buttons()
        {
            WithEndless(() =>
            {
                Win();
                Assert.IsTrue(_results.AsksToKeepGoing);
                CollectionAssert.AreEqual(new[] { "KEEP GOING", "FINISH" }, Buttons());

                Press("FINISH");

                Assert.AreEqual(GameFlow.State.WaveCleared, _flow.Current);
                Assert.AreEqual("PLANET SAVED", _results.Headline);
                CollectionAssert.AreEqual(new[] { "PLAY AGAIN", "HOME" }, Buttons());

                Press("PLAY AGAIN");
                Win();
                Assert.IsTrue(_results.AsksToKeepGoing);   // the next win asks again
            });
        }

        [Test]
        public void A_run_lost_in_endless_still_shows_the_win()
        {
            WithEndless(() =>
            {
                Win();
                _results.Stats.ScoreAdded(100);
                Press("KEEP GOING");
                Assert.IsFalse(_results.IsShowing);
                Assert.AreEqual(GameFlow.State.Playing, _flow.Current);

                _results.Stats.WaveStarted(6);
                _results.Stats.ScoreAdded(50);
                Call("HandleGameOver");

                Assert.AreEqual("PLANET SAVED", _results.Headline);
                Assert.AreEqual("WAVE 6 · ENDLESS", _results.WaveLine);
                Assert.AreEqual("SCORE 150", _results.ScoreLine);
                CollectionAssert.AreEqual(new[] { "PLAY AGAIN", "HOME" }, Buttons());

                Press("PLAY AGAIN");
                Call("HandleGameOver");
                Assert.AreEqual("PLANET LOST", _results.Headline);   // the next run is not won yet
            });
        }

        [Test]
        public void A_win_without_endless_goes_straight_to_the_results_buttons()
        {
            Assume.That(GameEvents.HasEndless, Is.False);
            Win();
            CollectionAssert.AreEqual(new[] { "PLAY AGAIN", "HOME" }, Buttons());
        }

        private void Win()
        {
            _flow.Play();   // ignored when a run is already on
            Call("HandleAllWavesCleared");
        }

        private void Press(string label)
        {
            foreach (var b in _go.transform.Find("ResultsCanvas").GetComponentsInChildren<UnityEngine.UI.Button>())
                if (b.GetComponentInChildren<UnityEngine.UI.Text>().text == label) { b.onClick.Invoke(); return; }
            Assert.Fail("no button " + label);
        }

        private static void WithEndless(System.Action test)
        {
            System.Action listener = () => { };   // stands in for WaveDirector
            GameEvents.OnEndlessRequested += listener;
            try { test(); }
            finally { GameEvents.OnEndlessRequested -= listener; }
        }

        [Test]
        public void Title_buttons_mirror_each_other_around_play()
        {
            Transform root = _go.transform.Find("TitleCanvas/Title");
            var play = (RectTransform)root.Find("Play");
            var left = (RectTransform)root.Find("HowToPlay");
            var right = (RectTransform)root.Find("Settings");
            Assert.AreEqual(0f, play.anchoredPosition.x);
            Assert.AreEqual(-left.anchoredPosition.x, right.anchoredPosition.x);
            Assert.AreEqual(left.sizeDelta, right.sizeDelta);
        }

        [Test]
        public void Going_back_to_the_title_clears_the_last_run()
        {
            int cleared = 0;
            System.Action count = () => cleared++;
            GameEvents.OnReturnedToTitle += count;
            try
            {
                _flow.Play();
                _flow.Pause();
                _flow.QuitToTitle();
                Assert.AreEqual(1, cleared);

                _flow.Play();
                Call("HandleGameOver");
                _flow.ToTitle();
                Assert.AreEqual(2, cleared);
            }
            finally { GameEvents.OnReturnedToTitle -= count; }
        }

        [Test]
        public void Title_run_results_title_loop()
        {
            _flow.Play();
            Assert.IsFalse(_title.IsShowing);
            Assert.IsFalse(_results.IsShowing);
            _results.Stats.RockBroken(BreakKind.Perfect, null, Vector2.zero);

            Call("HandleAllWavesCleared");
            Assert.IsTrue(_results.IsShowing);
            Assert.AreEqual("PLANET SAVED", _results.Headline);
            const string line = "NEW SKIN: MAGENTA FLAME";
            Assert.AreEqual(line, _results.UnlockLine);

            _results.Show(_flow.Current);   // shown again (e.g. re-enabled): still earned once
            Assert.AreEqual(line, _results.UnlockLine);

            _flow.ToTitle();
            Assert.AreEqual(GameFlow.State.Start, _flow.Current);
            Assert.IsTrue(_title.IsShowing);
            Assert.IsFalse(_results.IsShowing);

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
