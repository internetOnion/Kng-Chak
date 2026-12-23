using KngChak.Flow;
using KngChak.Ship;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The title screen: the logo over the planet, and a row with How to Play, Play and Settings, all on the centre line.
    /// Shows while GameFlow is on Start, and turns off GameFlow's tap-anywhere start so only Play begins a run.
    /// Hides the ship, which waits right under the logo; the logo has its own dragon.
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

        private const float LogoScale = 0.85f;   // the name stays clear of the orbit ring on a 20:9 phone
        private const float LogoY = -180f;       // the middle of the logo, from the top edge
        private const float LogoMiddle = 470f;   // the middle of the whole logo, right of the blade's middle

        private const float ButtonsY = 0.12f;    // of the screen's height: just under the orbit ring
        private const float PlayWidth = 300f;
        private const float SideWidth = 360f;
        private const float ButtonGap = 40f;

        private GameObject _root;
        private RectTransform _blade;   // null without the logo art
        private ShipController _ship;

        public bool IsShowing => _root != null && _root.activeSelf;

        private void Awake()
        {
            if (_flow == null) _flow = FindFirstObjectByType<GameFlow>();
            if (_flow != null) _flow.TapToStart = false;
            _ship = FindFirstObjectByType<ShipController>();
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
            bool onTitle = state == GameFlow.State.Start;
            _root.SetActive(onTitle);
            if (_ship == null) return;
            // not the renderers' own on/off switch: the ship uses that to blink
            foreach (var part in _ship.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = onTitle;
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
            UiBuild.Place((RectTransform)play.transform, new Vector2(0.5f, ButtonsY), new Vector2(PlayWidth, 130f));
            var icon = play.transform.Find("Icon");
            if (icon != null) ((RectTransform)icon).anchoredPosition = new Vector2(3f, 0f);   // a triangle looks centred a little to the right

            // one on each side of Play, the same size, so the row balances
            SideButton(root, "HowToPlay", "HOW TO PLAY", -1f, HowToPlayPanel.OpenInScene);
            SideButton(root, "Settings", "SETTINGS", 1f, SettingsPanel.OpenInScene);
        }

        private void SideButton(RectTransform root, string name, string label, float side, UnityEngine.Events.UnityAction onClick)
        {
            var button = UiBuild.Button(root, name, label, _uiFont, 42, onClick);
            UiBuild.Place((RectTransform)button.transform, new Vector2(0.5f, ButtonsY), new Vector2(SideWidth, 110f))
                .anchoredPosition = new Vector2(side * ((PlayWidth + SideWidth) * 0.5f + ButtonGap), 0f);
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
            logo.anchoredPosition = new Vector2(-LogoMiddle * LogoScale, LogoY);
            logo.localScale = Vector3.one * LogoScale;
            UiBuild.Sprite(logo, "Eye", art.LogoEye);
            _blade = UiBuild.Sprite(logo, "Blade", art.LogoBlade).rectTransform;
            UiBuild.Sprite(logo, "Fire", art.LogoFire, new Vector2(7.5f, -8f));
            UiBuild.Sprite(logo, "Name", art.LogoName, new Vector2(663.75f, -2.25f));
        }
    }
}
