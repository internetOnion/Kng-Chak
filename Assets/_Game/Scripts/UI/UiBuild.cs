using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// Small helpers for screens that build their uGUI from code (title, results).
    /// Takes its sprites from UiArt (#94), and falls back to flat dark panels and ice-white text without them.
    /// </summary>
    public static class UiBuild
    {
        public static readonly Color Space = new Color32(0x14, 0x1a, 0x33, 0xff);
        public static readonly Color Panel = new Color32(0x2a, 0x33, 0x58, 0xe6);
        public static readonly Color Ice = new Color32(0xdf, 0xee, 0xf5, 0xff);
        public static readonly Color Muted = new Color32(0x9a, 0xa3, 0xc7, 0xff);
        public static readonly Color Atmos = new Color32(0x4f, 0xd8, 0xe8, 0xff);
        public static readonly Color Ember = new Color32(0xff, 0x5a, 0x1f, 0xff);

        /// <summary>The font to use: the one given, or Unity's built-in font when it's empty or missing.</summary>
        public static Font FontOr(Font font) => font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary>An overlay canvas at the game's reference size, 1920×1080 matched halfway.</summary>
        public static RectTransform Canvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        public static RectTransform Rect(RectTransform parent, string name)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Centres a rect on a point of its parent (0–1 on each axis).</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static Image Image(RectTransform parent, string name, Color color)
        {
            var image = Rect(parent, name).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Text(RectTransform parent, string name, string text, Font font, int size, Color color)
        {
            var t = Rect(parent, name).gameObject.AddComponent<Text>();
            t.font = FontOr(font);
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>An image at its sprite's own size, moved from the middle of its parent. It never takes taps.</summary>
        public static Image Sprite(RectTransform parent, string name, Sprite sprite, Vector2 offset = default)
        {
            var image = Image(parent, name, Color.white);
            image.sprite = sprite;
            image.raycastTarget = false;
            image.SetNativeSize();
            Place(image.rectTransform, new Vector2(0.5f, 0.5f), image.rectTransform.sizeDelta).anchoredPosition = offset;
            return image;
        }

        /// <summary>A button with an icon in the middle, or <paramref name="label"/> when there is no icon art.</summary>
        public static Button IconButton(RectTransform parent, string name, Sprite icon, string label, Font font, int size, UnityEngine.Events.UnityAction onClick, bool main = false)
        {
            var button = Button(parent, name, icon != null ? null : label, font, size, onClick, main);
            if (icon != null) Sprite((RectTransform)button.transform, "Icon", icon);
            return button;
        }

        /// <summary>A button with a centred label. Its Image is the button's graphic. <paramref name="main"/> = the orange one, for the screen's main action.</summary>
        public static Button Button(RectTransform parent, string name, string label, Font font, int size, UnityEngine.Events.UnityAction onClick, bool main = false)
        {
            Sprite frame = main ? UiArt.Current.ButtonMain : UiArt.Current.Button;
            var image = Image(parent, name, frame != null ? Color.white : Panel);
            if (frame != null)
            {
                image.sprite = frame;
                image.type = UnityEngine.UI.Image.Type.Sliced;
            }
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            if (label != null) Stretch(Text(image.rectTransform, "Label", label, font, size, Ice).rectTransform);
            return button;
        }

        /// <summary>Buttons need an EventSystem; the Arena scene doesn't have one yet.</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || Object.FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
