using System.Collections.Generic;
using KngChak.Flow;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The results screen at the end of a run: cleared or failed, wave reached, score, PERFECT count, and any skins earned.
    /// Shows on GameFlow's GameOver and WaveCleared states, with Play again and Home buttons.
    /// After a win it first asks: Keep going into endless waves, or Finish, which swaps in the usual buttons.
    /// A run lost in endless is still a win.
    /// </summary>
    public class ResultsScreen : MonoBehaviour
    {
        private const float TapDelay = 0.5f;   // seconds, like GameFlow's
        private const float WinDelay = 1.9f;   // the Inferno blows up first (InfernoBlast)
        private const float FadeSeconds = 0.4f;

        [SerializeField] private GameFlow _flow;
        [Tooltip("Atomic Age (the .ttf): the headline. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _displayFont;
        [Tooltip("Jost (the .ttf): numbers and buttons. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        private readonly RunStats _stats = new RunStats();
        private bool _recorded;   // unlocks are recorded once per run, however often the screen is shown
        private string _unlocked = "";
        private bool _finished;   // the player chose Finish on the win screen
        private float _tapsAt;    // unscaled time; the buttons ignore taps before this
        private float _appearAt;  // unscaled time; the screen fades in from here

        private GameObject _root;
        private Text _headline;
        private Text _waveText;
        private Text _scoreText;
        private Text _perfectText;
        private Text _unlockText;
        private CanvasGroup _group;
        private GameObject _keepGoing, _finish;     // on the win screen, while endless is on offer
        private GameObject _playAgain, _home;       // otherwise

        public RunStats Stats => _stats;
        public bool IsShowing => _root != null && _root.activeSelf;
        public string Headline => _headline.text;
        public string WaveLine => _waveText.text;
        public string ScoreLine => _scoreText.text;
        public string PerfectLine => _perfectText.text;
        public string UnlockLine => _unlockText.text;
        /// <summary>True while the screen asks: Keep going or Finish.</summary>
        public bool AsksToKeepGoing => IsShowing && _keepGoing.activeSelf;

        private void Awake()
        {
            if (_flow == null) _flow = FindFirstObjectByType<GameFlow>();
            if (_flow != null) _flow.TapToStart = false;
            UiBuild.EnsureEventSystem();
            Build();
        }

        private void OnEnable()
        {
            _stats.Attach();
            if (_flow != null) _flow.StateChanged += Show;
            if (_flow != null) Show(_flow.Current);
        }

        private void OnDisable()
        {
            _stats.Detach();
            if (_flow != null) _flow.StateChanged -= Show;
        }

        // The buttons wait a moment, so a boost tap that lands just as the run ends doesn't press one
        private void Update()
        {
            if (!IsShowing) return;
            _group.blocksRaycasts = Time.unscaledTime >= _tapsAt;
            _group.alpha = Mathf.Clamp01((Time.unscaledTime - _appearAt) / FadeSeconds);
        }

        public void Show(GameFlow.State state)
        {
            Build();
            bool endless = _flow != null && _flow.Endless;
            bool cleared = state == GameFlow.State.WaveCleared || (state == GameFlow.State.GameOver && endless);
            if (state == GameFlow.State.Playing)
            {
                _recorded = false;
                _unlocked = "";
            }
            bool show = cleared || state == GameFlow.State.GameOver;
            _root.SetActive(show);
            if (!show)
            {
                _finished = false;
                return;
            }
            float delay = state == GameFlow.State.WaveCleared ? WinDelay : 0f;
            _appearAt = Time.unscaledTime + delay;
            _group.alpha = 0f;
            HoldTaps(delay);
            ShowButtons();

            if (!_recorded)
            {
                _unlocked = UnlockText(Cosmetics.RecordRun(cleared, _stats.Perfects, _stats.PlanetHits));
                _recorded = true;
            }
            _headline.text = cleared ? "PLANET SAVED" : "PLANET LOST";
            _headline.color = cleared ? UiBuild.Atmos : UiBuild.Ember;
            _waveText.text = endless ? $"WAVE {_stats.Wave} · ENDLESS" : $"WAVE {_stats.Wave}";
            _scoreText.text = $"SCORE {_stats.Score}";
            _perfectText.text = $"PERFECT × {_stats.Perfects}";
            _unlockText.text = _unlocked;
        }

        /// <summary>From the win screen's Finish button: the run ends here, with the usual results buttons.</summary>
        public void Finish()
        {
            _finished = true;
            HoldTaps();   // Home takes Finish's place, so a double tap must not press it
            ShowButtons();
        }

        private void HoldTaps(float extra = 0f)
        {
            _tapsAt = Time.unscaledTime + extra + TapDelay;
            _group.blocksRaycasts = false;
        }

        private void ShowButtons()
        {
            bool ask = !_finished && _flow != null && _flow.CanKeepGoing;
            _keepGoing.SetActive(ask);
            _finish.SetActive(ask);
            _playAgain.SetActive(!ask);
            _home.SetActive(!ask);
        }

        /// <summary>"NEW SKIN: GOLD NOSE", or "" when nothing is new.</summary>
        public static string UnlockText(List<string> skins)
        {
            if (skins.Count == 0) return "";
            return (skins.Count == 1 ? "NEW SKIN: " : "NEW SKINS: ") + string.Join(", ", skins);
        }

        // ── Building the UI ─────────────────────────────────────────

        public void Build()
        {
            if (_root != null) return;
            var canvas = UiBuild.Canvas(transform, "ResultsCanvas", 50);
            var dim = UiBuild.Image(canvas, "Results", new Color(UiBuild.Space.r, UiBuild.Space.g, UiBuild.Space.b, 0.82f));
            UiBuild.Stretch(dim.rectTransform);
            _root = dim.gameObject;
            var root = dim.rectTransform;

            _headline = UiBuild.Text(root, "Headline", "", _displayFont, 130, UiBuild.Ice);
            UiBuild.Place(_headline.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(1600f, 170f));

            _waveText = Line(root, "Wave", 0.6f, 56, UiBuild.Ice);
            _scoreText = Line(root, "Score", 0.51f, 56, UiBuild.Ice);
            _perfectText = Line(root, "Perfect", 0.42f, 44, UiBuild.Muted);
            _unlockText = Line(root, "Unlocked", 0.33f, 44, UiBuild.Atmos);

            _group = _root.AddComponent<CanvasGroup>();
            _keepGoing = Button(root, "KeepGoing", "KEEP GOING", () => { if (_flow != null) _flow.KeepGoing(); }, main: true);
            _finish = Button(root, "Finish", "FINISH", Finish, main: false);
            _playAgain = Button(root, "PlayAgain", "PLAY AGAIN", () => { if (_flow != null) _flow.Play(); }, main: true);
            _home = Button(root, "Title", "HOME", () => { if (_flow != null) _flow.ToTitle(); }, main: false);
            ShowButtons();
            _root.SetActive(false);
        }

        // the main button goes on the left, the other one on the right
        private GameObject Button(RectTransform root, string name, string label, UnityAction onClick, bool main)
        {
            var button = UiBuild.Button(root, name, label, _uiFont, 52, onClick, main);
            var rt = UiBuild.Place((RectTransform)button.transform, new Vector2(0.5f, 0.15f), new Vector2(440f, 120f));
            rt.anchoredPosition = new Vector2(main ? -250f : 250f, 0f);
            return button.gameObject;
        }

        private Text Line(RectTransform root, string name, float y, int size, Color color)
        {
            var text = UiBuild.Text(root, name, "", _uiFont, size, color);
            UiBuild.Place(text.rectTransform, new Vector2(0.5f, y), new Vector2(1200f, 70f));
            return text;
        }
    }
}
