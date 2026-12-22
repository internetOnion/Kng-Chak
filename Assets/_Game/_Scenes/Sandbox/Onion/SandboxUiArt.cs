using KngChak.UI;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.Sandbox
{
    /// <summary>
    /// Sandbox preview of the UI art (#94) on the title, HUD, radar, pause menu, settings and results screens.
    /// Those screens build themselves from code in Awake, so this dresses them once in Start.
    /// Sizes and places are canvas units (1920 x 1080), from Docs/ui/sprites/ui_layout.json.
    /// </summary>
    public class SandboxUiArt : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] private Transform _menus;    // title and results
        [SerializeField] private Transform _pauseMenu;
        [SerializeField] private Transform _settings;
        [SerializeField] private Transform _hud;
        [SerializeField] private Transform _radar;

        [Header("Logo, back to front")]
        [SerializeField] private Sprite _logoEye;
        [SerializeField] private Sprite _logoBlade;
        [SerializeField] private Sprite _logoFire;
        [SerializeField] private Sprite _logoName;
        [SerializeField] private float _bladeSpin = 100f; // degrees per second, clockwise

        [Header("Buttons")]
        [SerializeField] private Sprite _button;
        [SerializeField] private Sprite _buttonMain;
        [SerializeField] private Sprite _play;
        [SerializeField] private Sprite _gear;
        [SerializeField] private Sprite _plus;
        [SerializeField] private Sprite _minus;
        [SerializeField] private Sprite _pause;
        [SerializeField] private Sprite _pausePressed;

        [Header("HUD")]
        [SerializeField] private Sprite _hpFrame;
        [SerializeField] private Sprite _hpFill;
        [SerializeField] private Sprite _hpShield;
        [SerializeField] private Sprite _hpMarks;
        [SerializeField] private Sprite _radarFrame;
        [SerializeField] private Color _healthy = new Color32(0x5c, 0xb8, 0x5a, 0xff); // the old green is hard to see on the dark bar

        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private RectTransform _blade;
        private Image _hp;

        private void Start()
        {
            DressTitle(_menus.Find("TitleCanvas/Title"));
            DressResults(_menus.Find("ResultsCanvas/Results"));
            DressPause(_pauseMenu.Find("PauseCanvas"));
            DressSettings(_settings.Find("SettingsCanvas/Settings"));
            DressHpBar(_hud.Find("HudCanvas/SafeArea/HpBar"));
            DressRadar(_radar.Find("RadarCanvas/Radar"));
        }

        // Unscaled, so it doesn't depend on the game being paused
        private void Update() => _blade.Rotate(0f, 0f, -_bladeSpin * Time.unscaledDeltaTime);

        // HpBar picks the fill colour itself, so its green is swapped after it has
        private void LateUpdate()
        {
            if (_hp.color == HpBar.Healthy) _hp.color = _healthy;
        }

        // ── Screens ─────────────────────────────────────────────────

        private void DressTitle(Transform title)
        {
            title.Find("Logo").gameObject.SetActive(false);
            var logo = UiBuild.Rect((RectTransform)title, "LogoArt");
            Put(logo, new Vector2(0.5f, 1f), new Vector2(-512f, -204f), Vector2.zero); // from the centre, so it stays central on wider phones
            Add(logo, "Eye", _logoEye, Middle, Vector2.zero);
            _blade = Add(logo, "Blade", _logoBlade, Middle, Vector2.zero).rectTransform;
            Add(logo, "Fire", _logoFire, Middle, new Vector2(7.5f, -8f));
            Add(logo, "Name", _logoName, Middle, new Vector2(663.75f, -2.25f));

            var play = Dress(title.Find("Play"), _buttonMain);
            play.sizeDelta = new Vector2(300f, 130f);
            Icon(play, _play, new Vector2(3f, 0f));

            var settings = Dress(title.Find("Settings"), _button);
            Put(settings, Vector2.one, new Vector2(-100f, -100f), new Vector2(120f, 120f));
            Icon(settings, _gear, Vector2.zero);
        }

        private void DressResults(Transform results)
        {
            Dress(results.Find("PlayAgain"), _buttonMain);
            Dress(results.Find("Title"), _button);
        }

        private void DressPause(Transform canvas)
        {
            var pause = (RectTransform)canvas.Find("PauseButton");
            foreach (Transform bar in pause) bar.gameObject.SetActive(false); // the sprite has its own
            var image = pause.GetComponent<Image>();
            image.sprite = _pause;
            image.color = Color.white;
            Put(pause, TopLeft, new Vector2(100f, -100f), Size(_pause));
            var button = pause.GetComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = _pausePressed };

            foreach (var item in canvas.Find("PauseMenu/Column").GetComponentsInChildren<Button>(true))
                Dress(item.transform, item.name == "Resume" ? _buttonMain : _button);
        }

        private void DressSettings(Transform settings)
        {
            foreach (var item in settings.GetComponentsInChildren<Button>(true))
            {
                var rt = Dress(item.transform, _button);
                if (item.name == "Up") Icon(rt, _plus, Vector2.zero);
                if (item.name == "Down") Icon(rt, _minus, Vector2.zero);
            }
        }

        private void DressHpBar(Transform bar)
        {
            bar.Find("Track").gameObject.SetActive(false); // the frame has its own
            var frame = Add(bar, "Frame", _hpFrame, TopLeft, new Vector2(232f, -11f));
            frame.transform.SetAsFirstSibling();

            _hp = bar.Find("HP").GetComponent<Image>();
            _hp.sprite = _hpFill;

            var shield = bar.Find("Shield").GetComponent<Image>();
            shield.sprite = _hpShield;
            shield.type = Image.Type.Tiled;
            shield.color = Color.white;

            var marks = Add(bar, "Marks", _hpMarks, TopLeft, new Vector2(260f, -11f));
            marks.transform.SetSiblingIndex(shield.transform.GetSiblingIndex() + 1);

            // clear of the frame's right end
            ((RectTransform)bar.Find("HPNumber")).anchoredPosition += new Vector2(12f, 0f);
            ((RectTransform)bar.Find("ShieldNumber")).anchoredPosition += new Vector2(14f, 0f);
        }

        // Beside the radar, not inside it: the radar's Mask would clip the frame away
        private void DressRadar(Transform radar)
        {
            var panel = (RectTransform)radar;
            var middle = panel.anchoredPosition - panel.sizeDelta * 0.5f; // the panel hangs from its top right corner
            Add(radar.parent, "RadarFrame", _radarFrame, Vector2.one, middle);
        }

        // ── Helpers ─────────────────────────────────────────────────

        private static Vector2 Size(Sprite sprite) => sprite.rect.size / sprite.pixelsPerUnit * 100f; // 100 = the canvas's own pixels per unit

        private static RectTransform Dress(Transform button, Sprite sprite)
        {
            var image = button.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            return image.rectTransform;
        }

        // An icon in place of the button's words
        private static void Icon(RectTransform button, Sprite sprite, Vector2 offset)
        {
            button.Find("Label").gameObject.SetActive(false);
            Add(button, "Icon", sprite, Middle, offset);
        }

        private static Image Add(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 position)
        {
            var image = UiBuild.Image((RectTransform)parent, name, Color.white);
            image.sprite = sprite;
            image.raycastTarget = false;
            Put(image.rectTransform, anchor, position, Size(sprite));
            return image;
        }

        // position = the middle of the rect, from the anchor
        private static void Put(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            UiBuild.Place(rt, anchor, size);
            rt.anchoredPosition = position;
        }
    }
}
