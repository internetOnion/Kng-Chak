using System;
using KngChak.Data;
using KngChak.Flow;
using UnityEngine;

namespace KngChak.Rocks
{
    /// <summary>
    /// Plays the waves of a RunDefinition in order through a RockSpawner.
    /// Starts wave 1 on GameEvents.RunStarted. After each wave it waits for GameEvents.NextWaveRequested,
    /// so the upgrade pick can happen in between. Raises GameEvents.AllWavesCleared after the last wave.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        [SerializeField] private RockSpawner _spawner;
        [SerializeField] private RunDefinition _run;

        private int _waveNumber;   // the wave playing now or played last, starting at 1; 0 before the first run
        private bool _runActive;   // false before the first run, after the last wave and after game over

        // Both wait for the next Update. Acting inside WaveCleared would make listeners later in line
        // hear about the next wave (or the end of the run) before they hear this wave was cleared.
        private bool _startNextWave;
        private bool _endRun;

        private void Awake()
        {
            if (_spawner == null || _run == null || _run.Waves.Length == 0 || Array.IndexOf(_run.Waves, null) >= 0)
            {
                Debug.LogError("WaveDirector: assign Spawner and a Run Definition with no empty waves", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnRunStarted += StartRun;
            GameEvents.OnNextWaveRequested += HandleNextWaveRequested;
            GameEvents.OnWaveCleared += HandleWaveCleared;
            GameEvents.OnGameOver += StopRun;
        }

        private void OnDisable()
        {
            GameEvents.OnRunStarted -= StartRun;
            GameEvents.OnNextWaveRequested -= HandleNextWaveRequested;
            GameEvents.OnWaveCleared -= HandleWaveCleared;
            GameEvents.OnGameOver -= StopRun;
        }

        private void Update()
        {
            if (_endRun)
            {
                StopRun();
                GameEvents.AllWavesCleared();
            }
            else if (_startNextWave)
            {
                _startNextWave = false;
                PlayWave(_waveNumber + 1);
            }
        }

        private void StartRun()
        {
            StopRun(); // drop anything still waiting from the last run
            _runActive = true;
            PlayWave(1);
        }

        // Ignored while a wave is still playing, after the last wave and after game over.
        private void HandleNextWaveRequested()
        {
            if (!_runActive || _spawner.IsPlaying || _waveNumber >= _run.Waves.Length) return;
            _startNextWave = true;
        }

        private void HandleWaveCleared(int waveNumber)
        {
            if (_runActive && waveNumber >= _run.Waves.Length) _endRun = true;
        }

        private void StopRun()
        {
            _runActive = false;
            _startNextWave = false;
            _endRun = false;
        }

        private void PlayWave(int waveNumber)
        {
            _waveNumber = waveNumber;
            _spawner.StartWave(_run.Waves[waveNumber - 1], waveNumber);
        }
    }
}
