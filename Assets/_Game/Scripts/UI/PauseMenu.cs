using KngChak.Flow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The pause button (top-left corner, away from the thumbs) and the pause menu: resume, restart, how to play, settings, quit to title.
    /// Builds its own canvas from code, with the art from UiArt, so the prefab only needs this component and the font.
    /// The button shows only while Playing and the menu only while Paused, driven by GameFlow.StateChanged.
    /// The ship ignores presses over UI, so tapping the button never steers or boosts.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameFlow _flow;
        [Tooltip("Jost (the .ttf). Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _font;

        [Header("Look")]
        [SerializeField] private Color _buttonColor = new Color32(0x14, 0x1a, 0x33, 0xd0); // space background
        [SerializeField] private Color _textColor = new Color32(0xdf, 0xee, 0xf5, 0xff);   // ice
        [SerializeField] private Color _dim = new Color(0f, 0f, 0f, 0.6f);

        private const float PauseButtonSize = 120f;   // reference pixels at 1920×1080: about 1 cm on a phone
        private const float MenuButtonWidth = 460f;
        private const float MenuButtonHeight = 120f;

        private GameObject _pauseButton;
        private GameObject _menu;

        private void Awake()
        {
            if (_flow == null) _flow = FindFirstObjectByType<GameFlow>();
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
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

        private void Show(GameFlow.State state)
        {
            if (_pauseButton != null) _pauseButton.SetActive(state == GameFlow.State.Playing);
            if (_menu != null) _menu.SetActive(state == GameFlow.State.Paused);
        }

        // ── Building the UI ──────────────────────────────────────────

        private void Build()
        {
            var canvasGo = new GameObject("PauseCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;   // above the HUD
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)canvasGo.transform;

            // pause button: top-left (the radar takes the top-right)
            Sprite pauseArt = UiArt.Current.Pause;
            var button = MakeButton(root, "PauseButton", null, _flow != null ? _flow.Pause : (UnityEngine.Events.UnityAction)null);
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(40f, -40f);
            rt.sizeDelta = new Vector2(PauseButtonSize, PauseButtonSize);
            if (pauseArt != null)
            {
                var image = button.GetComponent<Image>();
                image.sprite = pauseArt;
                image.color = Color.white;
                var b = button.GetComponent<Button>();
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { pressedSprite = UiArt.Current.PausePressed };
            }
            for (int i = 0; pauseArt == null && i < 2; i++)   // without the art: two bars on a dark square
            {
                var bar = MakeImage(rt, "Bar" + i, _textColor);
                var b = bar.rectTransform;
                b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f);
                b.sizeDelta = new Vector2(PauseButtonSize * 0.14f, PauseButtonSize * 0.5f);
                b.anchoredPosition = new Vector2((i == 0 ? -1f : 1f) * PauseButtonSize * 0.13f, 0f);
                bar.raycastTarget = false;
            }
            _pauseButton = button;

            // menu: dims the game, a title and a column of buttons
            var dim = MakeImage(root, "PauseMenu", _dim);   // also blocks taps from reaching the game
            Stretch(dim.rectTransform);
            _menu = dim.gameObject;

            var column = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(dim.rectTransform, false);
            column.sizeDelta = new Vector2(MenuButtonWidth, 0f);
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            column.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var title = MakeText(column, "Title", "PAUSED", 72);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 130f;

            AddMenuButton(column, "Resume", "RESUME", () => _flow.Resume(), main: true);
            AddMenuButton(column, "Restart", "RESTART", () => _flow.Restart());
            AddMenuButton(column, "HowToPlay", "HOW TO PLAY", HowToPlayPanel.OpenInScene);
            AddMenuButton(column, "Settings", "SETTINGS", SettingsPanel.OpenInScene);
            AddMenuButton(column, "Quit", "QUIT", () => _flow.QuitToTitle());
        }

        private void AddMenuButton(RectTransform parent, string name, string label, UnityEngine.Events.UnityAction onClick, bool main = false)
        {
            var button = UiBuild.Button(parent, name, label, _font, 48, _flow != null ? onClick : null, main);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = MenuButtonHeight;
        }

        private GameObject MakeButton(RectTransform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
        {
            var image = MakeImage(parent, name, _buttonColor);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            if (label != null) Stretch(MakeText(image.rectTransform, "Label", label, 48).rectTransform);
            return image.gameObject;
        }

        private Image MakeImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private Text MakeText(RectTransform parent, string name, string text, int size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = _textColor;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // Buttons need an EventSystem; the Arena scene doesn't have one yet
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
