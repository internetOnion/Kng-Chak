using KngChak.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// In-game HUD: wave number, planet HP bar with the shield, score, and the wave banner.
    /// Reads everything from GameEvents, so it never talks to other systems directly.
    /// Builds its own canvas from code, so the prefab only needs this component and the two fonts.
    /// Everything sits along the top centre, inside the phone's safe area and away from the thumbs:
    /// the pause button has the top-left corner and the radar the top-right.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        [Tooltip("Atomic Age SDF: wave label and banner. Empty = TMP's default font.")]
        [SerializeField] private TMP_FontAsset _displayFont;
        [Tooltip("Jost SDF: numbers. Empty = TMP's default font.")]
        [SerializeField] private TMP_FontAsset _uiFont;

        [Header("Look")]
        [SerializeField] private Color _textColor = new Color32(0xdf, 0xee, 0xf5, 0xff);   // ice

        // reference pixels at 1920×1080, the CanvasScaler's size
        private const float Margin = 40f;
        private const float BarWidth = 520f;
        private const float BarHeight = 22f;
        private const float WaveLabelSize = 54f;
        private const float NumberSize = 30f;
        private const float BannerSize = 150f;
        private const float ClearSize = 72f;

        private GameObject _canvas;
        private GameFlow _flow;
        private RectTransform _safeRoot;
        private Rect _lastSafeArea;
        private TMP_Text _waveText;
        private TMP_Text _hpText;
        private TMP_Text _shieldText;
        private TMP_Text _scoreText;
        private HpBar _bar;
        private WaveBanner _banner;
        private int _score;
        private string _waveHint;   // for the next WaveStarted
        private int _waveHeal;      // for the next WaveCleared

        public HpBar Bar => _bar;
        public WaveBanner Banner => _banner;
        public string WaveLabel => _waveText != null ? _waveText.text : null;
        public string HPLabel => _hpText != null ? _hpText.text : null;
        public string ShieldLabel => _shieldText != null && _shieldText.gameObject.activeSelf ? _shieldText.text : "";
        public string ScoreLabel => _scoreText != null ? _scoreText.text : null;

        private void Awake()
        {
            _flow = FindFirstObjectByType<GameFlow>();
            Build();
        }

        private void OnEnable()
        {
            GameEvents.OnPlanetHPChanged += SetHP;
            GameEvents.OnShieldChanged += SetShield;
            GameEvents.OnWaveHint += SetWaveHint;
            GameEvents.OnWaveStarted += WaveStarted;
            GameEvents.OnWaveHeal += SetWaveHeal;
            GameEvents.OnWaveCleared += WaveCleared;
            GameEvents.OnScoreAdded += AddScore;
            GameEvents.OnRunStarted += ResetRun;
            if (_flow == null) return;
            _flow.StateChanged += ShowFor;
            ShowFor(_flow.Current);
        }

        private void OnDisable()
        {
            GameEvents.OnPlanetHPChanged -= SetHP;
            GameEvents.OnShieldChanged -= SetShield;
            GameEvents.OnWaveHint -= SetWaveHint;
            GameEvents.OnWaveStarted -= WaveStarted;
            GameEvents.OnWaveHeal -= SetWaveHeal;
            GameEvents.OnWaveCleared -= WaveCleared;
            GameEvents.OnScoreAdded -= AddScore;
            GameEvents.OnRunStarted -= ResetRun;
            if (_flow != null) _flow.StateChanged -= ShowFor;
        }

        // Off on the title, so the last run doesn't show through behind the logo
        private void ShowFor(GameFlow.State state) => _canvas.SetActive(state != GameFlow.State.Start);

        private void LateUpdate()
        {
            if (Screen.safeArea != _lastSafeArea) FitSafeArea();
        }

        // ── Event handlers (public so tests can drive them) ─────────

        public void SetHP(int hp)
        {
            Build();
            _bar.SetHP(hp);
            _hpText.text = $"{Mathf.Clamp(hp, 0, HpBar.MaxHP)}%";
        }

        public void SetShield(int shield)
        {
            Build();
            _bar.SetShield(shield);
            _shieldText.text = $"+{shield}";
            _shieldText.gameObject.SetActive(shield > 0);
        }

        public void SetWaveHint(string hint) => _waveHint = hint;

        public void WaveStarted(int wave)
        {
            Build();
            _waveText.text = WaveBanner.StartText(wave);
            _banner.ShowStart(wave, _displayFont, BannerSize, _waveHint);
        }

        public void SetWaveHeal(int amount) => _waveHeal = amount;

        public void WaveCleared(int wave)
        {
            Build();
            _banner.ShowClear(wave, _uiFont, ClearSize, _waveHeal);
        }

        public void AddScore(int points)
        {
            Build();
            _score += points;
            ShowScore();
        }

        // A new run starts from zero. HP and wave come back through their own events.
        public void ResetRun()
        {
            Build();
            _score = 0;
            ShowScore();
            SetShield(0);
            // The banner is left alone: WaveDirector starts wave 1 from the same RunStarted event,
            // so "WAVE 1" may already be showing. It replaces any banner from the last run.
        }

        private void ShowScore() => _scoreText.text = $"SCORE {_score}";

        // ── Safe area ───────────────────────────────────────────────

        /// <summary>Anchors (0–1) that fit a rect to the safe area, so a notch or rounded corner never covers the HUD.</summary>
        public static (Vector2 min, Vector2 max) SafeAnchors(Rect safeArea, Vector2 screenSize)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f) return (Vector2.zero, Vector2.one);
            var min = new Vector2(safeArea.xMin / screenSize.x, safeArea.yMin / screenSize.y);
            var max = new Vector2(safeArea.xMax / screenSize.x, safeArea.yMax / screenSize.y);
            return (Vector2.Max(Vector2.zero, min), Vector2.Min(Vector2.one, max));
        }

        private void FitSafeArea()
        {
            _lastSafeArea = Screen.safeArea;
            var (min, max) = SafeAnchors(_lastSafeArea, new Vector2(Screen.width, Screen.height));
            _safeRoot.anchorMin = min;
            _safeRoot.anchorMax = max;
            _safeRoot.offsetMin = _safeRoot.offsetMax = Vector2.zero;
        }

        // ── Building the UI ─────────────────────────────────────────

        /// <summary>Makes the canvas once. Safe to call again.</summary>
        public void Build()
        {
            if (_bar != null) return;
            if (_uiFont == null) _uiFont = TMP_Settings.defaultFontAsset;
            if (_displayFont == null) _displayFont = _uiFont;

            var canvasGo = new GameObject("HudCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;   // under the pause menu (100)
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            // no GraphicRaycaster: the HUD never takes taps, so they all reach the ship

            _safeRoot = NewRect("SafeArea", (RectTransform)canvasGo.transform);
            Stretch(_safeRoot);
            FitSafeArea();

            // top centre column: wave label, HP bar with numbers, score
            _waveText = MakeText(_safeRoot, "Wave", "", _displayFont, WaveLabelSize);
            Place(_waveText.rectTransform, new Vector2(0f, -Margin), new Vector2(BarWidth, 64f));

            var bar = NewRect("HpBar", _safeRoot);
            Place(bar, new Vector2(0f, -Margin - 80f), new Vector2(BarWidth, BarHeight));
            var art = UiArt.Current;
            if (art.HpFrame != null) UiBuild.Sprite(bar, "Frame", art.HpFrame, new Vector2(-28f, 0f));   // off centre: it has the planet badge on the left
            else MakeImage(bar, "Track", HpBar.Track, stretch: true);
            var hpImage = MakeImage(bar, "HP", HpBar.Healthy, stretch: true);
            hpImage.sprite = art.HpFill;
            var shieldImage = MakeImage(bar, "Shield", art.HpShield != null ? Color.white : HpBar.Shield, stretch: true);
            if (art.HpShield != null)
            {
                shieldImage.sprite = art.HpShield;
                shieldImage.type = Image.Type.Tiled;
            }
            if (art.HpMarks != null) UiBuild.Sprite(bar, "Marks", art.HpMarks);
            _bar = bar.gameObject.AddComponent<HpBar>();
            _bar.Init(hpImage.rectTransform, hpImage, shieldImage.rectTransform);

            _hpText = MakeText(bar, "HPNumber", "100%", _uiFont, NumberSize);
            _hpText.alignment = TextAlignmentOptions.Left;
            var hp = _hpText.rectTransform;
            hp.anchorMin = hp.anchorMax = new Vector2(1f, 0.5f);
            hp.pivot = new Vector2(0f, 0.5f);
            hp.anchoredPosition = new Vector2(26f, 0f);   // clear of the frame
            hp.sizeDelta = new Vector2(100f, 40f);

            _shieldText = MakeText(bar, "ShieldNumber", "", _uiFont, NumberSize);
            _shieldText.color = HpBar.Shield;
            _shieldText.alignment = TextAlignmentOptions.Left;
            var sh = _shieldText.rectTransform;
            sh.anchorMin = sh.anchorMax = new Vector2(1f, 0.5f);
            sh.pivot = new Vector2(0f, 0.5f);
            sh.anchoredPosition = new Vector2(114f, 0f);
            sh.sizeDelta = new Vector2(80f, 40f);
            _shieldText.gameObject.SetActive(false);

            _scoreText = MakeText(_safeRoot, "Score", "", _uiFont, NumberSize);
            Place(_scoreText.rectTransform, new Vector2(0f, -Margin - 112f), new Vector2(BarWidth, 40f));
            ShowScore();

            // banner, a little above the planet so it doesn't cover the ship's orbit
            var bannerRoot = NewRect("WaveBanner", _safeRoot);
            bannerRoot.anchorMin = bannerRoot.anchorMax = new Vector2(0.5f, 0.68f);
            bannerRoot.sizeDelta = new Vector2(1400f, 200f);
            var group = bannerRoot.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            var bannerText = MakeText(bannerRoot, "Text", "", _displayFont, BannerSize);
            Stretch(bannerText.rectTransform);
            _banner = bannerRoot.gameObject.AddComponent<WaveBanner>();
            _banner.Init(bannerText, group);
        }

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        // anchored to the top centre, offset down from it
        private static void Place(RectTransform rt, Vector2 offset, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Image MakeImage(RectTransform parent, string name, Color color, bool stretch)
        {
            var rt = NewRect(name, parent);
            if (stretch) Stretch(rt);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text MakeText(RectTransform parent, string name, string text, TMP_FontAsset font, float size)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = _textColor;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }
    }
}
