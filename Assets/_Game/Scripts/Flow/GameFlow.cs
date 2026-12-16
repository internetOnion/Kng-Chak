using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace KngChak.Flow
{
    /// <summary>
    /// Runs the game loop: Start → Playing → Game over or Wave cleared (all waves beaten) → (tap) → Playing again.
    /// Playing ↔ Paused through the pause button or Esc; from Paused the menu resumes, restarts or quits to Start.
    /// Between waves it stays in Playing and asks for the next wave.
    /// Time is frozen outside Playing. A run begins with GameEvents.RunStarted, so every system can reset itself for wave 1.
    /// With the title and results screens (#74) in the scene, their buttons call Play and ToTitle.
    /// Without them, a tap or click anywhere begins a run (TapToStart), released rather than pressed,
    /// so the press never reaches the ship as a boost.
    /// Put one in the scene.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public enum State
        {
            Start,
            Playing,
            GameOver,
            WaveCleared,   // every wave is beaten; a tap starts a new run
            Paused,        // the pause menu is open; only its buttons (or Esc) leave this state
        }

        /// <summary>The state the game is in now.</summary>
        public State Current { get; private set; } = State.Start;

        /// <summary>
        /// Raised whenever the state changes.
        /// Parameter: the new state.
        /// Consumers: start and game over screens, PauseMenu.
        /// </summary>
        public event Action<State> StateChanged;

        [Tooltip("Seconds after entering the start, game over or wave cleared screen before a tap can begin a run, so a late boost click doesn't skip the screen.")]
        [SerializeField] private float _tapDelay = 0.5f;

        /// <summary>
        /// True: a tap anywhere on the start, game over or wave cleared screen begins a run.
        /// The title and results screens turn this off and use their buttons instead.
        /// </summary>
        public bool TapToStart { get; set; } = true;

        private float _acceptPressAt; // unscaled time; presses before this are ignored
        private bool _pressArmed;     // a valid press started on this screen; the run begins on its release

        void OnEnable()
        {
            GameEvents.OnGameOver += HandleGameOver;
            GameEvents.OnWaveCleared += HandleWaveCleared;
            GameEvents.OnAllWavesCleared += HandleAllWavesCleared;
            // OnDisable unfreezes time, so freeze it again if we come back on a start or game over screen
            Time.timeScale = Current == State.Playing ? 1f : 0f;
        }

        void OnDisable()
        {
            GameEvents.OnGameOver -= HandleGameOver;
            GameEvents.OnWaveCleared -= HandleWaveCleared;
            GameEvents.OnAllWavesCleared -= HandleAllWavesCleared;
            // With GameFlow off, nothing is left to unfreeze time
            Time.timeScale = 1f;
        }

        void Start()
        {
            Enter(State.Start);
        }

        void Update()
        {
            // Esc on PC opens and closes the pause menu
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (Current == State.Playing) Pause();
                else if (Current == State.Paused) Resume();
            }

            // Playing needs no taps from here, and on the pause menu only its buttons count
            if (Current == State.Playing || Current == State.Paused || !TapToStart) return;

            // Pointer covers both touch and mouse, so the same code works on phone and in the editor
            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            // Only a press that starts on this screen, after the delay and not on a UI button, counts.
            // Time is frozen here, so the delay uses unscaled time.
            if (pointer.press.wasPressedThisFrame)
            {
                _pressArmed = Time.unscaledTime >= _acceptPressAt && !IsOverUI(pointer);
            }

            // Check UI again on release: on touch, the UI may not know about a new finger yet on the press frame
            if (_pressArmed && pointer.press.wasReleasedThisFrame)
            {
                _pressArmed = false;
                if (!IsOverUI(pointer)) BeginRun();
            }
        }

        void OnDestroy()
        {
            // Don't leave time frozen when the scene unloads or Play mode stops
            Time.timeScale = 1f;
        }

        // A phone call or the home button mid-wave shouldn't cost the planet: pause when the app goes to the background
        void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        /// <summary>Opens the pause menu and freezes time. Only works while Playing.</summary>
        public void Pause()
        {
            if (Current == State.Playing) Enter(State.Paused);
        }

        /// <summary>Closes the pause menu and carries on the run.</summary>
        public void Resume()
        {
            if (Current == State.Paused) Enter(State.Playing);
        }

        /// <summary>From the pause menu: throws this run away and starts a new one at wave 1.</summary>
        public void Restart()
        {
            if (Current == State.Paused) BeginRun();
        }

        /// <summary>From the pause menu: ends the run and goes back to the start screen. The next tap starts a new run.</summary>
        public void QuitToTitle()
        {
            if (Current == State.Paused) Enter(State.Start);
        }

        /// <summary>From the title or results screen: starts a new run at wave 1.</summary>
        public void Play()
        {
            if (Current == State.Start || Current == State.GameOver || Current == State.WaveCleared) BeginRun();
        }

        /// <summary>From the results screen: back to the title.</summary>
        public void ToTitle()
        {
            if (Current == State.GameOver || Current == State.WaveCleared) Enter(State.Start);
        }

        private void BeginRun()
        {
            // Reset everything first, so StateChanged listeners see the new run, not the last one
            GameEvents.RunStarted();
            Enter(State.Playing);
        }

        private void HandleGameOver()
        {
            if (Current == State.Playing) Enter(State.GameOver);
        }

        // Starts the next wave right away; the upgrade pick (#75) goes here. WaveDirector ignores this after the last wave.
        private void HandleWaveCleared(int waveNumber)
        {
            if (Current == State.Playing) GameEvents.NextWaveRequested();
        }

        // No boss yet, so clearing the last wave ends the run. The Inferno (#54) starts here instead.
        private void HandleAllWavesCleared()
        {
            if (Current == State.Playing) Enter(State.WaveCleared);
        }

        private void Enter(State next)
        {
            Current = next;
            _pressArmed = false;
            _acceptPressAt = Time.unscaledTime + _tapDelay;
            Time.timeScale = next == State.Playing ? 1f : 0f;
            StateChanged?.Invoke(next);
        }

        // True when the pointer is over a UI element (a button on the start or game over screen)
        private static bool IsOverUI(Pointer pointer)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return false;
            if (pointer is Touchscreen touch)
                return events.IsPointerOverGameObject(touch.primaryTouch.touchId.ReadValue());
            return events.IsPointerOverGameObject();
        }
    }
}
