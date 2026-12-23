using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace KngChak.Flow
{
    /// <summary>
    /// Runs the emergency call: Start → Playing → (wave cleared → UpgradePick → Playing) … → last wave → Inferno → results.
    /// The results are WaveCleared (the Inferno is beaten) or GameOver (planet HP 0).
    /// From WaveCleared the same run can also carry on: KeepGoing → Playing endless waves → GameOver, which still counts as a win.
    /// Playing ↔ Paused through the pause button or Esc; from Paused the menu resumes, restarts or quits to Start.
    /// The pick comes after the waves the IUpgradePick says (1 and 2 of 3); with every card maxed the planet heals instead.
    /// With no pick registered, waves follow each other straight away. With no Inferno in the scene (#54), the last wave ends the run.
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
            WaveCleared,   // the run is cleared (the Inferno is beaten); a tap starts a new run
            Paused,        // the pause menu is open; only its buttons (or Esc) leave this state
            UpgradePick,   // between waves: the cards are up and time is frozen until one is picked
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

        /// <summary>The upgrade pick between waves. The card screen (#77) registers itself here.</summary>
        public IUpgradePick UpgradePick { get; set; }

        /// <summary>True from the end of the last wave until the Inferno is beaten or the planet falls.</summary>
        public bool InfernoActive { get; private set; }

        /// <summary>True once the player kept going after a win, until the next run or the title. The run is already won, so its GameOver is a win too.</summary>
        public bool Endless { get; private set; }

        /// <summary>True on the win screen when the run can carry on into endless waves.</summary>
        public bool CanKeepGoing => Current == State.WaveCleared && GameEvents.HasEndless;

        /// <summary>The wave the current pick follows. 0 outside a pick.</summary>
        public int PickAfterWave { get; private set; }

        private float _acceptPressAt; // unscaled time; presses before this are ignored
        private bool _pressArmed;     // a valid press started on this screen; the run begins on its release

        void OnEnable()
        {
            GameEvents.OnGameOver += HandleGameOver;
            GameEvents.OnWaveCleared += HandleWaveCleared;
            GameEvents.OnAllWavesCleared += HandleAllWavesCleared;
            GameEvents.OnInfernoBeaten += HandleInfernoBeaten;
            // OnDisable unfreezes time, so freeze it again if we come back on a start or game over screen
            Time.timeScale = Current == State.Playing ? 1f : 0f;
        }

        void OnDisable()
        {
            GameEvents.OnGameOver -= HandleGameOver;
            GameEvents.OnWaveCleared -= HandleWaveCleared;
            GameEvents.OnAllWavesCleared -= HandleAllWavesCleared;
            GameEvents.OnInfernoBeaten -= HandleInfernoBeaten;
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
            if (Current == State.Paused) ReturnToTitle();
        }

        /// <summary>From the title or results screen: starts a new run at wave 1.</summary>
        public void Play()
        {
            if (Current == State.Start || Current == State.GameOver || Current == State.WaveCleared) BeginRun();
        }

        /// <summary>From the win screen: the same run carries on with endless waves. HP, score and the wave number stay as they are.</summary>
        public void KeepGoing()
        {
            if (!CanKeepGoing) return;
            Endless = true;
            Enter(State.Playing);
            GameEvents.EndlessRequested();
        }

        /// <summary>From the results screen: back to the title.</summary>
        public void ToTitle()
        {
            if (Current == State.GameOver || Current == State.WaveCleared) ReturnToTitle();
        }

        private void ReturnToTitle()
        {
            InfernoActive = false;
            Endless = false;
            GameEvents.ReturnedToTitle();
            Enter(State.Start);
        }

        /// <summary>The card screen calls this once the player has picked: the next wave starts.</summary>
        public void CompletePick()
        {
            if (Current != State.UpgradePick) return;
            PickAfterWave = 0;
            Enter(State.Playing);
            GameEvents.NextWaveRequested();
        }

        private void BeginRun()
        {
            InfernoActive = false;
            Endless = false;
            PickAfterWave = 0;
            // Reset everything first, so StateChanged listeners see the new run, not the last one
            GameEvents.RunStarted();
            Enter(State.Playing);
        }

        private void HandleGameOver()
        {
            if (Current != State.Playing) return;
            InfernoActive = false;
            Enter(State.GameOver);
        }

        // After a wave: the upgrade pick, a heal when every card is maxed, or straight on.
        // WaveDirector ignores NextWaveRequested after the last wave, and raises AllWavesCleared instead.
        private void HandleWaveCleared(int waveNumber)
        {
            if (Current != State.Playing || InfernoActive) return;
            if (Endless || UpgradePick == null || !UpgradePick.PickAfter(waveNumber))
            {
                GameEvents.NextWaveRequested();
                return;
            }
            PickAfterWave = waveNumber;
            Enter(State.UpgradePick);
            if (!UpgradePick.Open(waveNumber))
            {
                // every card is maxed: heal instead, then carry on
                GameEvents.PlanetHealRequested(UpgradePick.EmptyPoolHeal);
                CompletePick();
            }
        }

        // After the last wave the Inferno (#54) starts straight away. With no Inferno in the scene yet, the run is cleared.
        private void HandleAllWavesCleared()
        {
            if (Current == State.UpgradePick)
            {
                // a pick was set up after the last wave by mistake: drop it, the Inferno comes first
                UpgradePick?.Close();
                PickAfterWave = 0;
                Enter(State.Playing);
            }
            if (Current != State.Playing || InfernoActive) return;
            if (GameEvents.HasInferno)
            {
                InfernoActive = true;
                GameEvents.InfernoStarted();
            }
            else
            {
                Enter(State.WaveCleared);
            }
        }

        private void HandleInfernoBeaten()
        {
            if (!InfernoActive) return;
            InfernoActive = false;
            if (Current == State.Playing || Current == State.Paused) Enter(State.WaveCleared);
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
