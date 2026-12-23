using KngChak.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The settings panel, opened from the title screen and the pause menu: music and SFX volume (− and + in 10% steps),
    /// haptics on/off, aim assist on/off, and a button to the ship skins (SkinsPanel). Every change is saved straight away through Settings.
    /// Builds its own canvas from code, so the prefab only needs this component and the fonts.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [Tooltip("Atomic Age (the .ttf): the heading. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _displayFont;
        [Tooltip("Jost (the .ttf): labels and buttons. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        private const float RowWidth = 900f;
        private const float RowHeight = 110f;
        private const float RowGap = 14f;

        /// <summary>The panel in the scene, for the title screen and pause menu to open. Null when there is none.</summary>
        public static SettingsPanel Instance { get; private set; }

        private GameObject _root;
        private GameFlow _flow;
        private Text _music;
        private Text _sfx;
        private Text _haptics;
        private Text _aimAssist;
        private SkinsPanel _skins;

        public bool IsOpen => _root != null && _root.activeSelf;

        /// <summary>Opens the panel in the scene, if there is one. For the title screen and pause menu buttons.</summary>
        public static void OpenInScene()
        {
            var panel = Instance != null ? Instance : FindFirstObjectByType<SettingsPanel>();
            if (panel != null) panel.Open();
        }
        public string MusicLabel => _music.text;
        public string SfxLabel => _sfx.text;
        public string HapticsLabel => _haptics.text;
        public string AimAssistLabel => _aimAssist.text;

        private void Awake()
        {
            Instance = this;
            _flow = FindFirstObjectByType<GameFlow>();
            UiBuild.EnsureEventSystem();
            Build();
        }

        private void OnEnable()
        {
            Settings.Changed += Refresh;
            if (_flow != null) _flow.StateChanged += CloseOnStateChange;
        }

        private void OnDisable()
        {
            Settings.Changed -= Refresh;
            if (_flow != null) _flow.StateChanged -= CloseOnStateChange;
        }

        // e.g. Esc resumes the game while the panel is open from the pause menu
        private void CloseOnStateChange(GameFlow.State state) => Close();

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Open()
        {
            Build();
            Refresh();
            _root.SetActive(true);
        }

        public void Close()
        {
            Build();
            _skins.Close();
            _root.SetActive(false);
        }

        // ── What the buttons do (public so tests can press them) ────

        public void MusicStep(int direction) { Settings.MusicVolume = Settings.Step(Settings.MusicVolume, direction); Refresh(); }
        public void SfxStep(int direction) { Settings.SfxVolume = Settings.Step(Settings.SfxVolume, direction); Refresh(); }
        public void ToggleHaptics() { Settings.Haptics = !Settings.Haptics; Refresh(); }
        public void ToggleAimAssist() { Settings.AimAssist = !Settings.AimAssist; Refresh(); }

        public void OpenSkins() => _skins.Open();

        public static string Percent(float volume) => $"{Mathf.RoundToInt(volume * 100f)}%";
        public static string OnOff(bool on) => on ? "ON" : "OFF";

        public void Refresh()
        {
            if (_root == null) return;
            _music.text = Percent(Settings.MusicVolume);
            _sfx.text = Percent(Settings.SfxVolume);
            _haptics.text = OnOff(Settings.Haptics);
            _aimAssist.text = OnOff(Settings.AimAssist);
        }

        // ── Building the UI ─────────────────────────────────────────

        public void Build()
        {
            if (_root != null) return;
            if (Instance == null) Instance = this;
            var canvas = UiBuild.Canvas(transform, "SettingsCanvas", 110);   // over the pause menu (100)
            var dim = UiBuild.Image(canvas, "Settings", UiBuild.Space);
            UiBuild.Stretch(dim.rectTransform);
            _root = dim.gameObject;
            var root = dim.rectTransform;

            var heading = UiBuild.Text(root, "Heading", "SETTINGS", _displayFont, 96, UiBuild.Ice);
            UiBuild.Place(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(1200f, 130f)).anchoredPosition = new Vector2(0f, -85f);

            float y = 248f;   // first row's offset from the centre, going down; centres the rows between the heading and Back
            _music = StepperRow(root, "MUSIC", y, () => MusicStep(-1), () => MusicStep(1));
            _sfx = StepperRow(root, "SOUND EFFECTS", y -= RowHeight + RowGap, () => SfxStep(-1), () => SfxStep(1));
            _haptics = ToggleRow(root, "HAPTICS", y -= RowHeight + RowGap, ToggleHaptics);
            _aimAssist = ToggleRow(root, "AIM ASSIST", y -= RowHeight + RowGap, ToggleAimAssist);
            ToggleRow(root, "SHIP SKINS", y -= RowHeight + RowGap, OpenSkins).text = "CHOOSE";

            var back = UiBuild.Button(root, "Back", "BACK", _uiFont, 52, Close);
            UiBuild.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(420f, 110f)).anchoredPosition = new Vector2(0f, 85f);   // level with How to Play's buttons
            _root.SetActive(false);

            _skins = gameObject.AddComponent<SkinsPanel>();
            _skins.Build(_displayFont, _uiFont);
        }

        private RectTransform Row(RectTransform root, string label, float y)
        {
            var row = UiBuild.Rect(root, label);
            UiBuild.Place(row, new Vector2(0.5f, 0.5f), new Vector2(RowWidth, RowHeight));
            row.anchoredPosition = new Vector2(0f, y);
            var text = UiBuild.Text(row, "Label", label, _uiFont, 44, UiBuild.Ice);
            text.alignment = TextAnchor.MiddleLeft;
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            return row;
        }

        // label · [−] 80% [+]
        private Text StepperRow(RectTransform root, string label, float y, UnityEngine.Events.UnityAction down, UnityEngine.Events.UnityAction up)
        {
            var row = Row(root, label, y);
            var minus = UiBuild.IconButton(row, "Down", UiArt.Current.Minus, "−", _uiFont, 60, down);
            var m = UiBuild.Place((RectTransform)minus.transform, new Vector2(1f, 0.5f), new Vector2(RowHeight, RowHeight));
            m.anchoredPosition = new Vector2(-RowHeight * 3.2f, 0f);
            var value = UiBuild.Text(row, "Value", "", _uiFont, 44, UiBuild.Ice);
            var v = UiBuild.Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(RowHeight * 1.6f, RowHeight));
            v.anchoredPosition = new Vector2(-RowHeight * 1.9f, 0f);
            var plus = UiBuild.IconButton(row, "Up", UiArt.Current.Plus, "+", _uiFont, 60, up);
            var p = UiBuild.Place((RectTransform)plus.transform, new Vector2(1f, 0.5f), new Vector2(RowHeight, RowHeight));
            p.anchoredPosition = new Vector2(-RowHeight * 0.5f, 0f);
            return value;
        }

        // label · [ ON ], or any other button
        private Text ToggleRow(RectTransform root, string label, float y, UnityEngine.Events.UnityAction toggle)
        {
            var row = Row(root, label, y);
            var button = UiBuild.Button(row, "Toggle", "", _uiFont, 44, toggle);
            var b = UiBuild.Place((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(RowHeight * 2.6f, RowHeight));
            b.anchoredPosition = new Vector2(-RowHeight * 1.3f, 0f);
            return button.GetComponentInChildren<Text>();
        }
    }
}
