using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KngChak.Flow
{
    /// <summary>
    /// Runs the game loop: Start → Playing → Game over or Wave cleared → (tap) → Playing again.
    /// Time is frozen outside Playing. A tap or click on the start, game over or wave cleared screen begins a run
    /// and raises GameEvents.RunStarted, so every system can reset itself for wave 1.
    /// Put one in the scene.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public enum State
        {
            Start,
            Playing,
            GameOver,
            WaveCleared,   // the wave is beaten; a tap starts a new run
        }

        /// <summary>The state the game is in now.</summary>
        public State Current { get; private set; } = State.Start;

        /// <summary>
        /// Raised whenever the state changes.
        /// Parameter: the new state.
        /// Consumers: start and game over screens.
        /// </summary>
        public event Action<State> StateChanged;

        [Tooltip("Seconds after a run ends before a tap can restart it, so a boost tap at the end doesn't skip the screen.")]
        [SerializeField, Min(0f)] private float _restartDelay = 0.5f;

        private float _enteredAt;   // unscaled time the current state began (time is frozen outside Playing)

        void OnEnable()
        {
            GameEvents.OnGameOver += HandleGameOver;
            GameEvents.OnWaveCleared += HandleWaveCleared;
        }

        void OnDisable()
        {
            GameEvents.OnGameOver -= HandleGameOver;
            GameEvents.OnWaveCleared -= HandleWaveCleared;
        }

        void Start()
        {
            Enter(State.Start);
        }

        void Update()
        {
            if (Current == State.Playing) return;
            if (Current != State.Start && Time.unscaledTime - _enteredAt < _restartDelay) return;

            // Pointer covers both touch and mouse, so the same code works on phone and in the editor
            Pointer pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                BeginRun();
            }
        }

        void OnDestroy()
        {
            // Don't leave time frozen when the scene unloads or Play mode stops
            Time.timeScale = 1f;
        }

        private void BeginRun()
        {
            Enter(State.Playing);
            GameEvents.RunStarted();
        }

        private void HandleGameOver()
        {
            if (Current == State.Playing) Enter(State.GameOver);
        }

        // Only wave 1 exists for now, so clearing it ends the run. The 12-wave run will start the next wave here instead.
        private void HandleWaveCleared()
        {
            if (Current == State.Playing) Enter(State.WaveCleared);
        }

        private void Enter(State next)
        {
            Current = next;
            _enteredAt = Time.unscaledTime;
            Time.timeScale = next == State.Playing ? 1f : 0f;
            StateChanged?.Invoke(next);
        }
    }
}
