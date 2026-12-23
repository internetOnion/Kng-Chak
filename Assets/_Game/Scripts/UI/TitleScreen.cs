using KngChak.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The title screen: the logo, Play, How to Play and Settings.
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

        [Tooltip("How fast the logo's blade spins, in degrees per second, clockwise.")]
        [SerializeField] private float _bladeSpin = 100f;

        // reference pixels at 1920×1080, from the top centre: the middle of the blade
        private static readonly Vector2 LogoCentre = new Vector2(-512f, -204f);

        private GameObject _root;
        private RectTransform _blade;   // null without the logo art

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

        private void Update()
        {
            if (_blade != null && IsShowing) _blade.Rotate(0f, 0f, -_bladeSpin * Time.unscaledDeltaTime);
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

            BuildLogo(root);

            var art = UiArt.Current;
            var play = UiBuild.IconButton(root, "Play", art.Play, "PLAY", _uiFont, 64, () => { if (_flow != null) _flow.Play(); }, main: true);
            UiBuild.Place((RectTransform)play.transform, new Vector2(0.5f, 0.17f), new Vector2(300f, 130f));
            var icon = play.transform.Find("Icon");
            if (icon != null) ((RectTransform)icon).anchoredPosition = new Vector2(3f, 0f);   // a triangle looks centred a little to the right

            var howTo = UiBuild.Button(root, "HowToPlay", "HOW TO PLAY", _uiFont, 42, HowToPlayPanel.OpenInScene);
            UiBuild.Place((RectTransform)howTo.transform, new Vector2(0.5f, 0.17f), new Vector2(360f, 110f)).anchoredPosition = new Vector2(370f, 0f);

            // settings: top-right, out of the way of the thumbs, as big as the pause button
            var settings = UiBuild.IconButton(root, "Settings", art.Settings, "SET", _uiFont, 36, SettingsPanel.OpenInScene);
            var s = UiBuild.Place((RectTransform)settings.transform, new Vector2(1f, 1f), new Vector2(120f, 120f));
            s.anchoredPosition = new Vector2(-40f - 60f, -40f - 60f);
        }

        // The dragon circling the kng chak (a spinning blade), with the name beside it. Offsets are from Docs/ui/sprites/ui_layout.json
        private void BuildLogo(RectTransform root)
        {
            var art = UiArt.Current;
            if (art.LogoEye == null || art.LogoBlade == null || art.LogoFire == null || art.LogoName == null)
            {
                var text = UiBuild.Text(root, "Logo", "KNG CHAK", _displayFont, 190, UiBuild.Ice);
                UiBuild.Place(text.rectTransform, new Vector2(0.5f, 0.76f), new Vector2(1400f, 230f));
                return;
            }

            var logo = UiBuild.Place(UiBuild.Rect(root, "Logo"), new Vector2(0.5f, 1f), Vector2.zero);
            logo.anchoredPosition = LogoCentre;
            UiBuild.Sprite(logo, "Eye", art.LogoEye);
            _blade = UiBuild.Sprite(logo, "Blade", art.LogoBlade).rectTransform;
            UiBuild.Sprite(logo, "Fire", art.LogoFire, new Vector2(7.5f, -8f));
            UiBuild.Sprite(logo, "Name", art.LogoName, new Vector2(663.75f, -2.25f));
        }
    }
}
