using System.Collections.Generic;
using KngChak.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The results screen at the end of a run: cleared or failed, wave reached, score, PERFECT count, and what was unlocked.
    /// Shows on GameFlow's GameOver and WaveCleared states, with Play again and Title buttons.
    /// A clear unlocks the next planet (or endless) through Progress.
    /// </summary>
    public class ResultsScreen : MonoBehaviour
    {
        [SerializeField] private GameFlow _flow;
        [Tooltip("Atomic Age (the .ttf): the headline. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _displayFont;
        [Tooltip("Jost (the .ttf): numbers and buttons. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        private readonly RunStats _stats = new RunStats();
        private bool _recorded;   // unlocks are recorded once per run, however often the screen is shown
        private string _unlocked = "";

        private GameObject _root;
        private Text _headline;
        private Text _waveText;
        private Text _scoreText;
        private Text _perfectText;
        private Text _unlockText;

        public RunStats Stats => _stats;
        public bool IsShowing => _root != null && _root.activeSelf;
        public string Headline => _headline.text;
        public string WaveLine => _waveText.text;
        public string ScoreLine => _scoreText.text;
        public string PerfectLine => _perfectText.text;
        public string UnlockLine => _unlockText.text;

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

        public void Show(GameFlow.State state)
        {
            Build();
            bool cleared = state == GameFlow.State.WaveCleared;
            if (state == GameFlow.State.Playing)
            {
                _recorded = false;
                _unlocked = "";
            }
            bool show = cleared || state == GameFlow.State.GameOver;
            _root.SetActive(show);
            if (!show) return;

            if (!_recorded)
            {
                // endless keeps the last planet selected, but clearing it doesn't clear that planet
                int planet = Progress.EndlessSelected ? Cosmetics.NoPlanet : Progress.Selected;
                _unlocked = UnlockText(cleared ? Progress.RecordClear() : new List<string>(),
                    Cosmetics.RecordRun(cleared, planet, _stats.Perfects, _stats.PlanetHits));
                _recorded = true;
            }
            _headline.text = cleared ? "PLANET SAVED" : "PLANET LOST";
            _headline.color = cleared ? UiBuild.Atmos : UiBuild.Ember;
            _waveText.text = $"WAVE {_stats.Wave}";
            _scoreText.text = $"SCORE {_stats.Score}";
            _perfectText.text = $"PERFECT × {_stats.Perfects}";
            _unlockText.text = _unlocked;
        }

        /// <summary>"GLACIER + ENDLESS UNLOCKED   ·   NEW SKIN: GOLD NOSE", or "" when nothing is new.</summary>
        public static string UnlockText(List<string> planets, List<string> skins)
        {
            var parts = new List<string>();
            if (planets.Count > 0) parts.Add(string.Join(" + ", planets) + " UNLOCKED");
            if (skins.Count > 0) parts.Add((skins.Count == 1 ? "NEW SKIN: " : "NEW SKINS: ") + string.Join(", ", skins));
            return string.Join("   ·   ", parts);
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

            var again = UiBuild.Button(root, "PlayAgain", "PLAY AGAIN", _uiFont, 52, () => { if (_flow != null) _flow.Play(); });
            var a = UiBuild.Place((RectTransform)again.transform, new Vector2(0.5f, 0.15f), new Vector2(440f, 120f));
            a.anchoredPosition = new Vector2(-250f, 0f);
            var title = UiBuild.Button(root, "Title", "TITLE", _uiFont, 52, () => { if (_flow != null) _flow.ToTitle(); });
            var t = UiBuild.Place((RectTransform)title.transform, new Vector2(0.5f, 0.15f), new Vector2(440f, 120f));
            t.anchoredPosition = new Vector2(250f, 0f);
            _root.SetActive(false);
        }

        private Text Line(RectTransform root, string name, float y, int size, Color color)
        {
            var text = UiBuild.Text(root, name, "", _uiFont, size, color);
            UiBuild.Place(text.rectTransform, new Vector2(0.5f, y), new Vector2(1200f, 70f));
            return text;
        }
    }
}
