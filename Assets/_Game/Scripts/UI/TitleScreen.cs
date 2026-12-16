using KngChak.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The title screen: the logo, Play and Settings.
    /// Shows while GameFlow is on Start, and turns off GameFlow's tap-anywhere start so only Play begins a run.
    /// Builds its own canvas from code, so the prefab only needs this component and the fonts.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] private GameFlow _flow;
        [Tooltip("Atomic Age (the .ttf): the logo. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _displayFont;
        [Tooltip("Jost (the .ttf): buttons and labels. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        private GameObject _root;

        public bool IsShowing => _root != null && _root.activeSelf;

        private void Awake()
        {
            if (_flow == null) _flow = FindFirstObjectByType<GameFlow>();
            if (_flow != null) _flow.TapToStart = false;
            UiBuild.EnsureEventSystem();
            Build();
        }

        private void OnEnable()
        {
            if (_flow != null) _flow.StateChanged += Show;
            Show(_flow != null ? _flow.Current : GameFlow.State.Start);
        }

        private void OnDisable()
        {
            if (_flow != null) _flow.StateChanged -= Show;
        }

        public void Show(GameFlow.State state)
        {
            Build();
            _root.SetActive(state == GameFlow.State.Start);
        }

        // ── Building the UI ─────────────────────────────────────────

        public void Build()
        {
            if (_root != null) return;
            var canvas = UiBuild.Canvas(transform, "TitleCanvas", 50);
            var dim = UiBuild.Image(canvas, "Title", new Color(UiBuild.Space.r, UiBuild.Space.g, UiBuild.Space.b, 0.72f));
            UiBuild.Stretch(dim.rectTransform);   // also keeps taps off the game
            _root = dim.gameObject;
            var root = dim.rectTransform;

            var logo = UiBuild.Text(root, "Logo", "KNG CHAK", _displayFont, 190, UiBuild.Ice);
            UiBuild.Place(logo.rectTransform, new Vector2(0.5f, 0.76f), new Vector2(1400f, 230f));

            var play = UiBuild.Button(root, "Play", "PLAY", _uiFont, 64, () => { if (_flow != null) _flow.Play(); });
            UiBuild.Place((RectTransform)play.transform, new Vector2(0.5f, 0.17f), new Vector2(460f, 130f));

            // settings: top-right, out of the way of the thumbs
            var settings = UiBuild.Button(root, "Settings", "SETTINGS", _uiFont, 36, SettingsPanel.OpenInScene);
            var s = UiBuild.Place((RectTransform)settings.transform, new Vector2(1f, 1f), new Vector2(280f, 96f));
            s.anchoredPosition = new Vector2(-40f - 140f, -40f - 48f);
        }
    }
}
