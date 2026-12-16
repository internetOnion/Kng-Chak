using System.Collections.Generic;
using System.Reflection;
using KngChak.Flow;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class GameFlowPauseTests
    {
        private GameObject _go;
        private GameFlow _flow;
        private readonly List<GameFlow.State> _changes = new List<GameFlow.State>();

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("GameFlow");
            _flow = _go.AddComponent<GameFlow>();   // EditMode: Start doesn't run, so Current is Start
            _flow.StateChanged += _changes.Add;
            _changes.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            Time.timeScale = 1f;
        }

        [Test]
        public void Pause_while_playing_freezes_time()
        {
            BeginRun();

            _flow.Pause();

            Assert.AreEqual(GameFlow.State.Paused, _flow.Current);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(GameFlow.State.Paused, _changes[_changes.Count - 1]);
        }

        [Test]
        public void Resume_carries_on_without_a_new_run()
        {
            BeginRun();
            _flow.Pause();
            int runs = 0;
            System.Action onRun = () => runs++;
            GameEvents.OnRunStarted += onRun;
            try
            {
                _flow.Resume();
            }
            finally
            {
                GameEvents.OnRunStarted -= onRun;
            }

            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(0, runs);
        }

        [Test]
        public void Restart_starts_a_new_run()
        {
            BeginRun();
            _flow.Pause();
            int runs = 0;
            System.Action onRun = () => runs++;
            GameEvents.OnRunStarted += onRun;
            try
            {
                _flow.Restart();
            }
            finally
            {
                GameEvents.OnRunStarted -= onRun;
            }

            Assert.AreEqual(1, runs);
            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void Quit_to_title_goes_back_to_the_start_screen()
        {
            BeginRun();
            _flow.Pause();

            _flow.QuitToTitle();

            Assert.AreEqual(GameFlow.State.Start, _flow.Current);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [Test]
        public void Pause_does_nothing_outside_a_run()
        {
            _flow.Pause();   // on the start screen

            Assert.AreEqual(GameFlow.State.Start, _flow.Current);
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void Menu_actions_do_nothing_unless_paused()
        {
            BeginRun();
            _changes.Clear();

            _flow.Resume();
            _flow.Restart();
            _flow.QuitToTitle();

            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
            Assert.IsEmpty(_changes);
        }

        [Test]
        public void Game_over_is_ignored_while_paused()
        {
            BeginRun();
            _flow.Pause();

            // call the handler directly: in EditMode, OnEnable (which subscribes it) may not have run
            typeof(GameFlow).GetMethod("HandleGameOver", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(_flow, null);

            Assert.AreEqual(GameFlow.State.Paused, _flow.Current);
        }

        // the tap on the start screen that begins a run
        private void BeginRun()
        {
            var begin = typeof(GameFlow).GetMethod("BeginRun", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(begin, "GameFlow.BeginRun not found");
            begin.Invoke(_flow, null);
            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
        }
    }
}
