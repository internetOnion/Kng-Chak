using System.Collections.Generic;
using System.Globalization;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The combo counter (top centre, under the HUD) and a callout where each rock breaks: "BREAK", "PUSH BREAK",
    /// "DIVE" or a big "PERFECT", with the planet's heal from that break (e.g. "+4%") when there is one.
    /// Spearing a rock that is still too cold to break says so with "HEAT IT FIRST".
    /// Under the counter a bar shows the time left for the next combo break, and "COMBO LOST" says why a chain ended.
    /// The counter follows GameEvents.ComboChanged (#64); callouts follow GameEvents.RockBroken.
    /// Builds its own canvas from code, so the prefab only needs this component and the fonts.
    /// </summary>
    public class BreakCallouts : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [Tooltip("Atomic Age (the .ttf): PERFECT and the combo. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _displayFont;
        [Tooltip("Jost (the .ttf): the other callouts. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        public const float Life = 0.9f;        // seconds a callout stays up
        public const float FadeFrom = 0.55f;   // it fades out after this
        public const float Rise = 70f;         // reference pixels it floats up over its life
        public const float Punch = 1.35f;      // starting scale, settles to 1
        public const string ColdLabel = "HEAT IT FIRST";
        public const int ColdSize = 48;
        public const int MaxCallouts = 8;      // the oldest is reused when a cluster breaks all at once

        public const float LostLife = 1.8f;      // seconds "COMBO LOST" stays up
        public const float LostFadeFrom = 1.4f;
        public const float HurryBelow = 0.34f;   // the combo bar turns orange with this much of the time left
        public const float ComboBarWidth = 260f;

        public static readonly Color PushColor = new Color32(0xff, 0xe0, 0x8a, 0xff);    // boost white-gold
        public static readonly Color DiveColor = new Color32(0x7f, 0xe6, 0xff, 0xff);    // slingshot blue
        public static readonly Color PerfectColor = new Color32(0xff, 0xff, 0xff, 0xff);
        public static readonly Color PerfectGlow = new Color32(0xff, 0x6a, 0xd5, 0xc0);  // primed magenta
        public static readonly Color RamColor = new Color32(0xdf, 0xee, 0xf5, 0xd0);     // ice, quieter
        public static readonly Color ColdColor = UiBuild.Ember;                          // the flame's orange: use the flame
        public static readonly Color HealColor = new Color32(0x6b, 0xe0, 0x7a, 0xff);    // green: HP back

        private class Callout
        {
            public RectTransform Rect;
            public Text Text;
            public Outline Glow;
            public Vector2 World;
            public float Born = float.NegativeInfinity;
            public int Frame = -1;
            public string Label;
        }

        private readonly List<Callout> _pool = new List<Callout>();
        private RectTransform _canvas;
        private GameFlow _flow;
        private Text _combo;
        private Text _lost;
        private float _lostAt = float.NegativeInfinity;
        private RectTransform _comboBar;
        private Image _comboFill;
        private ComboChain _chain;      // on the ship; null in a scene without one: no bar
        private Callout _lastBreak;     // the callout a heal goes on; null when the next heal isn't from a break
        private float _comboPunchAt = float.NegativeInfinity;
        private int _lastHP = -1;
        private int _pendingHeal;       // a heal raised this frame before its break
        private int _pendingHealFrame = -1;

        private float _multiplier = 1f;

        public int Combo { get; private set; }
        /// <summary>The "COMBO LOST" message while it is up, otherwise empty.</summary>
        public string LostLabel => _lost != null && LostAlpha(Time.unscaledTime - _lostAt) > 0f ? _lost.text : "";
        public bool ShowsComboBar => _comboBar != null && _comboBar.gameObject.activeSelf;
        public string ComboLabel => _combo != null ? _combo.text : null;

        // ── The rules (static so they can be tested without a scene) ─

        public static string Label(BreakKind kind)
        {
            switch (kind)
            {
                case BreakKind.PushBreak: return "PUSH BREAK";
                case BreakKind.DiveBreak: return "DIVE";
                case BreakKind.Perfect: return "PERFECT";
                default: return "BREAK";
            }
        }

        public static int FontSize(BreakKind kind) => kind == BreakKind.Perfect ? 96 : kind == BreakKind.Ram ? 34 : 48;

        public static Color ColorFor(BreakKind kind)
        {
            switch (kind)
            {
                case BreakKind.PushBreak: return PushColor;
                case BreakKind.DiveBreak: return DiveColor;
                case BreakKind.Perfect: return PerfectColor;
                default: return RamColor;
            }
        }

        /// <summary>The counter's text: nothing below a chain of 2, and the score multiplier once there is one. "×" always means score.</summary>
        public static string ComboText(int count, float multiplier)
        {
            if (count < 2) return "";
            return multiplier > 1f
                ? $"{count} COMBO  ×{multiplier.ToString("0.#", CultureInfo.InvariantCulture)}"
                : $"{count} COMBO";
        }

        public static string LostReason(ComboLoss reason) => reason switch
        {
            ComboLoss.ColdBreak => "COLD BREAK",
            ComboLoss.PlanetHit => "PLANET HIT",
            _ => "OUT OF TIME",
        };

        public static float LostAlpha(float age) =>
            age < 0f || age >= LostLife ? 0f : age < LostFadeFrom ? 1f : 1f - (age - LostFadeFrom) / (LostLife - LostFadeFrom);

        /// <summary>A callout's alpha <paramref name="age"/> seconds after it appeared.</summary>
        public static float Alpha(float age) =>
            age < 0f || age >= Life ? 0f : age < FadeFrom ? 1f : 1f - (age - FadeFrom) / (Life - FadeFrom);

        /// <summary>A callout's scale <paramref name="age"/> seconds after it appeared: a punch that settles in 0.12 s.</summary>
        public static float Scale(float age) => Mathf.Lerp(Punch, 1f, Mathf.Clamp01(age / 0.12f));

        // ── Events (public so tests can drive them) ─────────────────

        public void RockBroken(BreakKind kind, RockTypeDefinition type, Vector2 position)
        {
            bool perfect = kind == BreakKind.Perfect;
            var c = Show(Label(kind), position, perfect ? _displayFont : _uiFont, FontSize(kind), ColorFor(kind), glow: perfect);
            _lastBreak = c;
            if (_pendingHealFrame == Time.frameCount && _pendingHeal > 0)
            {
                AddHeal(c, _pendingHeal);
                _pendingHeal = 0;
            }
        }

        public void RockTooCold(Vector2 position)
        {
            var c = Show(ColdLabel, position, _uiFont, ColdSize, ColdColor, glow: false);
            if (c == _lastBreak) _lastBreak = null; // it took over the callout of the last break
        }

        /// <summary>The heal for clearing the wave comes next, often in the frame of the last break. It isn't that break's heal.</summary>
        public void WaveCleared(int wave) => _lastBreak = null;

        /// <summary>
        /// A rise in HP during the same frame as a break is that break's heal, shown on its callout.
        /// </summary>
        public void PlanetHPChanged(int hp)
        {
            int gained = _lastHP >= 0 ? hp - _lastHP : 0;
            _lastHP = hp;
            if (gained <= 0) return;
            if (_lastBreak != null && _lastBreak.Frame == Time.frameCount) AddHeal(_lastBreak, gained);
            else
            {
                _pendingHeal = gained;
                _pendingHealFrame = Time.frameCount;
            }
        }

        public void ComboChanged(int count)
        {
            Build();
            if (count > Combo) _comboPunchAt = Time.unscaledTime;
            Combo = count;
            _combo.text = ComboText(count, _multiplier);
            if (count >= 2) _lostAt = float.NegativeInfinity;   // the counter is back in the same place
        }

        public void ComboLost(int count, ComboLoss reason)
        {
            if (count < 2) return;   // the counter wasn't up yet, so there is nothing to miss
            Build();
            _lost.text = $"COMBO LOST  <color=#{ColorUtility.ToHtmlStringRGB(UiBuild.Ice)}>{LostReason(reason)}</color>";
            _lostAt = Time.unscaledTime;
        }

        /// <summary>Sets the bar under the counter to <paramref name="left"/> (0–1) of the time for the next combo break.</summary>
        public void ShowComboTime(float left)
        {
            Build();
            _comboBar.gameObject.SetActive(Combo >= 2 && left > 0f);
            _comboFill.rectTransform.sizeDelta = new Vector2(ComboBarWidth * Mathf.Clamp01(left), 0f);
            _comboFill.color = left < HurryBelow ? UiBuild.Ember : PushColor;
        }

        public void ScoreMultiplierChanged(float multiplier)
        {
            Build();
            _multiplier = multiplier;
            _combo.text = ComboText(Combo, multiplier);
        }

        public void ResetRun()
        {
            _lastHP = -1;
            _multiplier = 1f;
            _lastBreak = null;
            _lostAt = float.NegativeInfinity;
            ComboChanged(0);
            foreach (var c in _pool) c.Born = float.NegativeInfinity;
        }

        /// <summary>The text of every callout still on screen, newest last.</summary>
        public List<string> ActiveLabels()
        {
            var list = new List<(float, string)>();
            foreach (var c in _pool)
                if (Alpha(Time.unscaledTime - c.Born) > 0f) list.Add((c.Born, c.Text.text));
            list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return list.ConvertAll(x => x.Item2);
        }

        // ── Unity ───────────────────────────────────────────────────

        private void Awake()
        {
            _flow = FindFirstObjectByType<GameFlow>();
            _chain = FindFirstObjectByType<ComboChain>();
            Build();
        }

        private void OnEnable()
        {
            GameEvents.OnRockBroken += RockBroken;
            GameEvents.OnRockTooCold += RockTooCold;
            GameEvents.OnWaveCleared += WaveCleared;
            GameEvents.OnComboChanged += ComboChanged;
            GameEvents.OnComboLost += ComboLost;
            GameEvents.OnScoreMultiplierChanged += ScoreMultiplierChanged;
            GameEvents.OnPlanetHPChanged += PlanetHPChanged;
            GameEvents.OnRunStarted += ResetRun;
            if (_flow == null) return;
            _flow.StateChanged += ShowFor;
            ShowFor(_flow.Current);
        }

        private void OnDisable()
        {
            GameEvents.OnRockBroken -= RockBroken;
            GameEvents.OnRockTooCold -= RockTooCold;
            GameEvents.OnWaveCleared -= WaveCleared;
            GameEvents.OnComboChanged -= ComboChanged;
            GameEvents.OnComboLost -= ComboLost;
            GameEvents.OnScoreMultiplierChanged -= ScoreMultiplierChanged;
            GameEvents.OnPlanetHPChanged -= PlanetHPChanged;
            GameEvents.OnRunStarted -= ResetRun;
            if (_flow != null) _flow.StateChanged -= ShowFor;
        }

        // Off on the title, so the last run doesn't show through behind the logo
        private void ShowFor(GameFlow.State state) => _canvas.gameObject.SetActive(state != GameFlow.State.Start);

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            foreach (var c in _pool)
            {
                float a = Alpha(now - c.Born);
                c.Rect.gameObject.SetActive(a > 0f);
                if (a <= 0f) continue;
                c.Text.color = new Color(c.Text.color.r, c.Text.color.g, c.Text.color.b, a);
                Place(c);
            }
            float pa = now - _comboPunchAt;
            _combo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, Mathf.Clamp01(pa / 0.15f));

            ShowComboTime(_chain != null ? _chain.TimeLeft01 : 0f);
            bool runOver = _flow != null && _flow.Current is (GameFlow.State.GameOver or GameFlow.State.WaveCleared);
            float lost = runOver ? 0f : LostAlpha(now - _lostAt);   // never behind the results headline
            _lost.gameObject.SetActive(lost > 0f);
            _lost.canvasRenderer.SetAlpha(lost);
        }

        // ── Building and placing ────────────────────────────────────

        private void Build()
        {
            if (_canvas != null) return;
            var go = new GameObject("CalloutCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;   // under the HUD (10)
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvas = (RectTransform)go.transform;

            // combo counter: top centre, under the HUD's wave, HP bar and score
            _combo = MakeText("Combo", UiBuildFont(_displayFont), 56, PushColor);
            var rt = _combo.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -192f);
            rt.sizeDelta = new Vector2(600f, 70f);
            _combo.text = "";

            _comboBar = UiBuild.Rect(_canvas, "ComboTime");
            _comboBar.anchorMin = _comboBar.anchorMax = _comboBar.pivot = new Vector2(0.5f, 1f);
            _comboBar.anchoredPosition = new Vector2(0f, -262f);
            _comboBar.sizeDelta = new Vector2(ComboBarWidth, 8f);
            var track = UiBuild.Image(_comboBar, "Track", new Color(UiBuild.Space.r, UiBuild.Space.g, UiBuild.Space.b, 0.7f));
            UiBuild.Stretch(track.rectTransform);
            _comboFill = UiBuild.Image(_comboBar, "Fill", PushColor);
            var fill = _comboFill.rectTransform;   // full height, shrinks toward the middle
            fill.anchorMin = new Vector2(0.5f, 0f);
            fill.anchorMax = new Vector2(0.5f, 1f);
            track.raycastTarget = _comboFill.raycastTarget = false;
            _comboBar.gameObject.SetActive(false);

            _lost = MakeText("ComboLost", UiBuildFont(_uiFont), 40, UiBuild.Ember);   // in the counter's place
            var lostRect = _lost.rectTransform;
            lostRect.anchorMin = lostRect.anchorMax = lostRect.pivot = new Vector2(0.5f, 1f);
            lostRect.anchoredPosition = new Vector2(0f, -192f);
            lostRect.sizeDelta = new Vector2(600f, 70f);
            _lost.gameObject.SetActive(false);
        }

        private Callout Show(string label, Vector2 position, Font font, int size, Color color, bool glow)
        {
            Build();
            var c = NextCallout();
            c.World = position;
            c.Born = Time.unscaledTime;
            c.Frame = Time.frameCount;
            c.Label = label;
            c.Text.text = label;
            c.Text.font = UiBuildFont(font);
            c.Text.fontSize = size;
            c.Text.color = color;
            c.Glow.enabled = glow;
            Place(c);
            return c;
        }

        private Callout NextCallout()
        {
            Callout oldest = null;
            foreach (var c in _pool)
            {
                if (Alpha(Time.unscaledTime - c.Born) <= 0f) return c;
                if (oldest == null || c.Born < oldest.Born) oldest = c;
            }
            if (_pool.Count >= MaxCallouts) return oldest;

            var text = MakeText("Callout", UiBuildFont(_uiFont), 48, Color.white);
            text.rectTransform.sizeDelta = new Vector2(700f, 120f);
            var glow = text.gameObject.AddComponent<Outline>();
            glow.effectColor = PerfectGlow;
            glow.effectDistance = new Vector2(3f, -3f);
            var callout = new Callout { Rect = text.rectTransform, Text = text, Glow = glow };
            _pool.Add(callout);
            return callout;
        }

        private static void AddHeal(Callout c, int amount)
        {
            string hex = ColorUtility.ToHtmlStringRGB(HealColor);
            c.Text.supportRichText = true;
            c.Text.text = $"{c.Label}  <color=#{hex}>+{amount}%</color>";
        }

        private void Place(Callout c)
        {
            var cam = _camera != null ? _camera : Camera.main;
            float age = Time.unscaledTime - c.Born;
            Vector2 screen = cam != null ? (Vector2)cam.WorldToScreenPoint(c.World) : Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, screen, null, out var local);
            c.Rect.anchoredPosition = local + new Vector2(0f, 40f + Rise * Mathf.Clamp01(age / Life));
            c.Rect.localScale = Vector3.one * Scale(age);
            c.Rect.gameObject.SetActive(Alpha(age) > 0f);
        }

        private Text MakeText(string name, Font font, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_canvas, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private static Font UiBuildFont(Font font) => font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
