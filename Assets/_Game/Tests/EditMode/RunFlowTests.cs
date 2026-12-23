using System;
using System.Reflection;
using KngChak.Flow;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KngChak.Tests
{
    public class RunFlowTests
    {
        private class FakePick : IUpgradePick
        {
            public int LastPickWave = 2;
            public bool HasCards = true;
            public int Opened;
            public int OpenedWave;
            public int Closed;
            public int EmptyPoolHeal => 5;
            public bool PickAfter(int wave) => wave <= LastPickWave;
            public bool Open(int wave) { Opened++; OpenedWave = wave; return HasCards; }
            public void Close() => Closed++;
        }

        private GameObject _go;
        private GameFlow _flow;
        private FakePick _pick;
        private int _nextWaveRequests;
        private int _heal;
        private Action _countNext;
        private Action<int> _countHeal;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("GameFlow");
            _flow = _go.AddComponent<GameFlow>();   // EditMode: OnEnable doesn't run, so handlers are called directly
            _pick = new FakePick();
            _flow.UpgradePick = _pick;
            _nextWaveRequests = 0;
            _heal = 0;
            _countNext = () => _nextWaveRequests++;
            _countHeal = amount => _heal += amount;
            GameEvents.OnNextWaveRequested += _countNext;
            GameEvents.OnPlanetHealRequested += _countHeal;
            _flow.Play();
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnNextWaveRequested -= _countNext;
            GameEvents.OnPlanetHealRequested -= _countHeal;
            Object.DestroyImmediate(_go);
            Time.timeScale = 1f;
        }

        [Test]
        public void A_cleared_wave_opens_the_pick_with_time_frozen()
        {
            Call("HandleWaveCleared", 1);

            Assert.AreEqual(GameFlow.State.UpgradePick, _flow.Current);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(1, _pick.OpenedWave);
            Assert.AreEqual(0, _nextWaveRequests);
        }

        [Test]
        public void Picking_starts_the_next_wave()
        {
            Call("HandleWaveCleared", 1);

            _flow.CompletePick();

            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1, _nextWaveRequests);
        }

        [Test]
        public void No_pick_after_the_last_pick_wave()
        {
            Call("HandleWaveCleared", 3);

            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
            Assert.AreEqual(0, _pick.Opened);
        }

        [Test]
        public void Every_card_maxed_heals_instead_and_carries_on()
        {
            _pick.HasCards = false;

            Call("HandleWaveCleared", 2);

            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
            Assert.AreEqual(5, _heal);
            Assert.AreEqual(1, _nextWaveRequests);
        }

        [Test]
        public void Without_a_pick_waves_follow_straight_on()
        {
            _flow.UpgradePick = null;

            Call("HandleWaveCleared", 1);

            Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
            Assert.AreEqual(1, _nextWaveRequests);
        }

        [Test]
        public void Complete_pick_does_nothing_outside_a_pick()
        {
            _flow.CompletePick();

            Assert.AreEqual(0, _nextWaveRequests);
        }

        [Test]
        public void Without_an_Inferno_the_last_wave_clears_the_run()
        {
            Assume.That(GameEvents.HasInferno, Is.False);

            Call("HandleAllWavesCleared");

            Assert.AreEqual(GameFlow.State.WaveCleared, _flow.Current);
        }

        [Test]
        public void The_Inferno_starts_after_the_last_wave_and_beating_it_clears_the_run()
        {
            int started = 0;
            Action boss = () => started++;
            GameEvents.OnInfernoStarted += boss;
            try
            {
                Call("HandleAllWavesCleared");

                Assert.AreEqual(1, started);
                Assert.IsTrue(_flow.InfernoActive);
                Assert.AreEqual(GameFlow.State.Playing, _flow.Current);

                Call("HandleInfernoBeaten");

                Assert.AreEqual(GameFlow.State.WaveCleared, _flow.Current);
                Assert.IsFalse(_flow.InfernoActive);
            }
            finally
            {
                GameEvents.OnInfernoStarted -= boss;
            }
        }

        [Test]
        public void Losing_the_planet_during_the_Inferno_fails_the_run()
        {
            Action boss = () => { };
            GameEvents.OnInfernoStarted += boss;
            try
            {
                Call("HandleAllWavesCleared");
                Call("HandleGameOver");

                Assert.AreEqual(GameFlow.State.GameOver, _flow.Current);
                Assert.IsFalse(_flow.InfernoActive);
            }
            finally
            {
                GameEvents.OnInfernoStarted -= boss;
            }
        }

        [Test]
        public void A_pick_left_open_after_the_last_wave_is_closed()
        {
            _pick.LastPickWave = 3;   // misconfigured: a pick after the last wave
            Call("HandleWaveCleared", 3);

            Call("HandleAllWavesCleared");

            Assert.AreEqual(1, _pick.Closed);
            Assert.AreEqual(GameFlow.State.WaveCleared, _flow.Current);
        }

        [Test]
        public void Full_run_picks_after_waves_1_and_2_only()
        {
            for (int wave = 1; wave <= 3; wave++)
            {
                Call("HandleWaveCleared", wave);
                if (_flow.Current == GameFlow.State.UpgradePick) _flow.CompletePick();
            }
            Call("HandleAllWavesCleared");

            Assert.AreEqual(2, _pick.Opened);
            Assert.AreEqual(GameFlow.State.WaveCleared, _flow.Current);
        }

        [Test]
        public void Keep_going_carries_the_same_run_on_into_endless()
        {
            int endless = 0, runs = 0;
            Action countEndless = () => endless++;
            Action countRuns = () => runs++;
            GameEvents.OnEndlessRequested += countEndless;
            GameEvents.OnRunStarted += countRuns;
            try
            {
                _flow.KeepGoing();   // still in wave 3: ignored
                Assert.AreEqual(0, endless);

                Call("HandleAllWavesCleared");
                Assert.IsTrue(_flow.CanKeepGoing);
                _flow.KeepGoing();
                _flow.KeepGoing();   // a second tap does nothing

                Assert.AreEqual(1, endless);
                Assert.AreEqual(0, runs);   // nothing resets: HP and score stay
                Assert.IsTrue(_flow.Endless);
                Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
                Assert.AreEqual(1f, Time.timeScale);

                Call("HandleGameOver");
                Assert.IsTrue(_flow.Endless);   // so the results can show the win
                _flow.Play();
                Assert.IsFalse(_flow.Endless);
            }
            finally
            {
                GameEvents.OnEndlessRequested -= countEndless;
                GameEvents.OnRunStarted -= countRuns;
            }
        }

        [Test]
        public void Endless_waves_follow_on_without_a_pick()
        {
            Action listener = () => { };
            GameEvents.OnEndlessRequested += listener;
            try
            {
                Call("HandleAllWavesCleared");
                _flow.KeepGoing();
                _pick.LastPickWave = 99;

                Call("HandleWaveCleared", 4);

                Assert.AreEqual(0, _pick.Opened);
                Assert.AreEqual(1, _nextWaveRequests);
                Assert.AreEqual(GameFlow.State.Playing, _flow.Current);
            }
            finally { GameEvents.OnEndlessRequested -= listener; }
        }

        private void Call(string handler, params object[] args)
        {
            var m = typeof(GameFlow).GetMethod(handler, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(m, handler);
            m.Invoke(_flow, args.Length == 0 ? null : args);
        }
    }
}
