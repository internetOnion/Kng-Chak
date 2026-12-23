using System;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The How to Play screen, opened from the title screen and the pause menu: controls, heating and breaking rocks,
    /// combos, orbit, the rock types, the boss and a few tips, one page each. The controls page shows the device being used.
    /// Its words are in HowToPlayText. Builds its own canvas from code the first time it opens.
    /// </summary>
    public class HowToPlayPanel : MonoBehaviour
    {
        [Tooltip("Atomic Age (the .ttf): the page titles. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _displayFont;
        [Tooltip("Jost (the .ttf): everything else. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        [Header("Where the numbers come from")]
        [SerializeField] private CombatConfig _combat;
        [SerializeField] private ShipConfig _shipConfig;
        [SerializeField] private RockTypeDefinition[] _rocks;   // in the order they are shown; the first is the one in the heat pictures
        [SerializeField] private InfernoConfig _inferno;

        [Header("Pictures")]
        [SerializeField] private Sprite _dragon;           // flying, nose up, the ship's centre in the middle
        [SerializeField] private Sprite _dragonBoost;      // the same with its wings folded
        [SerializeField] private FlameView _flame;         // on the Ship prefab: the fire's shader and colours
        [SerializeField] private SpriteRenderer _planet;   // the surface on the Planet prefab

        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        private static readonly Color HotGlow = new Color(1f, 0.2f, 0.8f);   // PrimeGlow's magenta
        private const float ContentY = -12f;   // the middle of the space between the title and the buttons
        private const float FootWidth = 960f;  // the row of buttons, on every page
        private const float FootGap = 60f;
        private const float TailStart = 55f;   // where the flame starts, from the ship's centre: under the tail
        private const float FlareStart = 12f;  // the same in orbit, where it leaves from the back

        /// <summary>The panel in the scene, for the title screen and pause menu to open. Null when there is none.</summary>
        public static HowToPlayPanel Instance { get; private set; }

        private GameObject _root;
        private GameFlow _flow;
        private Text _title;
        private Text _counter;
        private Button _previous;
        private Button _close;
        private Button _next;
        private GameObject _touchControls;
        private GameObject _mouseControls;
        private ScrollRect _scroll;   // the rocks page's, when there are too many to fit
        private (string Title, GameObject Root)[] _pages;

        public bool IsOpen => _root != null && _root.activeSelf;
        public int Page { get; private set; }
        public int PageCount => _pages != null ? _pages.Length : 0;
        public string Title => _title.text;
        public bool ShowsTouchControls => _touchControls.activeSelf;

        /// <summary>Opens the panel in the scene, if there is one. For the title screen and pause menu buttons.</summary>
        public static void OpenInScene()
        {
            var panel = Instance != null ? Instance : FindFirstObjectByType<HowToPlayPanel>();
            if (panel != null) panel.Open();
        }

        private void Awake()
        {
            Instance = this;
            _flow = FindFirstObjectByType<GameFlow>();
            UiBuild.EnsureEventSystem();
        }

        private void OnEnable()
        {
            if (_flow != null) _flow.StateChanged += CloseOnStateChange;
        }

        private void OnDisable()
        {
            if (_flow != null) _flow.StateChanged -= CloseOnStateChange;
        }

        // e.g. Esc resumes the game while the panel is open from the pause menu
        private void CloseOnStateChange(GameFlow.State state) => Close();

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Opens on the first page, with the controls of the device that opened it.</summary>
        public void Open() => Open(Application.isMobilePlatform || Pointer.current is Touchscreen);

        public void Open(bool touch)
        {
            Build();
            _touchControls.SetActive(touch);
            _mouseControls.SetActive(!touch);
            ShowPage(0);
            if (_scroll != null) _scroll.content.anchoredPosition = Vector2.zero;   // back to the top
            _root.SetActive(true);
        }

        public void Close()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void NextPage() => ShowPage(Page + 1);
        public void PreviousPage() => ShowPage(Page - 1);

        private void ShowPage(int page)
        {
            Page = Mathf.Clamp(page, 0, _pages.Length - 1);
            for (int i = 0; i < _pages.Length; i++) _pages[i].Root.SetActive(i == Page);
            _title.text = _pages[Page].Title;
            _counter.text = $"HOW TO PLAY   {Page + 1} / {_pages.Length}";
            _previous.gameObject.SetActive(Page > 0);
            _next.gameObject.SetActive(Page < _pages.Length - 1);
            PlaceFoot();
        }

        // The buttons this page has share one centred row. Its width never changes, so Next stays under a finger that keeps tapping it
        private void PlaceFoot()
        {
            var shown = Array.FindAll(new[] { _previous, _close, _next }, b => b.gameObject.activeSelf);
            float width = (FootWidth - FootGap * (shown.Length - 1)) / shown.Length;
            for (int i = 0; i < shown.Length; i++)
            {
                float x = (i - (shown.Length - 1) * 0.5f) * (width + FootGap);
                UiBuild.Place((RectTransform)shown[i].transform, new Vector2(0.5f, 0f), new Vector2(width, 110f)).anchoredPosition = new Vector2(x, 85f);
            }
        }

        // ── Building the UI ─────────────────────────────────────────
        // A 20:9 phone leaves about 2150 × 965 units, a 4:3 tablet 1660 × 1250: pages stay within 1600 × 620.

        public void Build()
        {
            if (_root != null) return;
            if (Instance == null) Instance = this;
            var canvas = UiBuild.Canvas(transform, "HowToPlayCanvas", 110);   // over the pause menu (100)
            var dim = UiBuild.Image(canvas, "HowToPlay", UiBuild.Space);
            UiBuild.Stretch(dim.rectTransform);
            _root = dim.gameObject;
            var root = dim.rectTransform;

            _title = UiBuild.Text(root, "Title", "", _displayFont, 76, UiBuild.Ice);
            UiBuild.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(1400f, 100f)).anchoredPosition = new Vector2(0f, -72f);
            _counter = UiBuild.Text(root, "Counter", "", _uiFont, 32, UiBuild.Muted);
            UiBuild.Place(_counter.rectTransform, new Vector2(0.5f, 1f), new Vector2(800f, 44f)).anchoredPosition = new Vector2(0f, -140f);

            _previous = UiBuild.Button(root, "Previous", "PREVIOUS", _uiFont, 46, PreviousPage);
            _close = UiBuild.Button(root, "Close", "CLOSE", _uiFont, 46, Close);   // not BACK: next to PREVIOUS it reads as the same thing
            _next = UiBuild.Button(root, "Next", "NEXT", _uiFont, 46, NextPage, main: true);

            _pages = new[]
            {
                AddPage(root, "CONTROLS", BuildControls),
                AddPage(root, "HEAT, TURN, BOOST", BuildHeat),
                AddPage(root, "BREAKS AND COMBOS", BuildBreaks),
                AddPage(root, "ORBIT AND SLINGSHOT", BuildOrbit),
                AddPage(root, "ROCKS", BuildRocks),
                AddPage(root, "THE INFERNO", BuildInferno),
                AddPage(root, "TIPS", page => Rows(page, HowToPlayText.Tips(_shipConfig), -700f, 330f, 1070f, 106f)),
            };
            ShowPage(0);
            _root.SetActive(false);
        }

        private static (string, GameObject) AddPage(RectTransform root, string title, Action<RectTransform> build)
        {
            var page = Box(root, title, 0f, ContentY, 1600f, 620f);
            build(page);
            return (title, page.gameObject);
        }

        // ── Pages ───────────────────────────────────────────────────

        // Laid out like a controller diagram: the device in the middle, with a line from each part to what it does
        private void BuildControls(RectTransform page)
        {
            UiArt art = UiArt.Current;

            var touch = Box(page, "Touch", 0f, 0f, 1600f, 620f);
            Device(touch, "Phone", art.Phone, 0f, 722f, 352f);
            Picture(touch, "Split", null, 0f, 0f, 3f, 290f, UiBuild.Muted);
            Picture(touch, "PauseButton", art.Pause, -285f, 105f, 70f, 70f, art.Pause != null ? Color.white : UiBuild.Ice);
            Picture(touch, "StickRange", UiShapes.Ring, -180f, -35f, 170f, 170f, UiBuild.Atmos);
            Picture(touch, "Stick", UiShapes.Circle, -155f, -10f, 80f, 80f, UiBuild.Ice);
            Picture(touch, "Tap", UiShapes.Ring, 180f, -20f, 130f, 130f, UiBuild.Ember);
            Picture(touch, "Finger", UiShapes.Circle, 180f, -20f, 80f, 80f, UiBuild.Ice);
            var thumbs = HowToPlayText.Controls(true);
            Callout(touch, thumbs[0], UiBuild.Atmos, -410f, -35f, -258f, -35f);
            Callout(touch, thumbs[1], UiBuild.Ember, 410f, -20f, 238f, -20f);
            Callout(touch, thumbs[2], UiBuild.Atmos, -410f, -200f, -180f, -113f);
            Callout(touch, thumbs[3], UiBuild.Ice, -410f, 105f, -315f, 105f);

            var mouse = Box(page, "Mouse", 0f, 0f, 1600f, 620f);
            Device(mouse, "MouseBody", art.Mouse, 23f, 282f, 478f);
            var esc = UiBuild.Image(mouse, "EscKey", art.Button != null ? Color.white : UiBuild.Panel);
            esc.sprite = art.Button;
            esc.type = Image.Type.Sliced;
            esc.raycastTarget = false;
            UiBuild.Place(esc.rectTransform, Middle, new Vector2(120f, 104f)).anchoredPosition = new Vector2(255f, -86f);
            Line(esc.rectTransform, "Label", "ESC", 0f, 0f, 120f, 60f, 34, UiBuild.Ice);
            var clicks = HowToPlayText.Controls(false);
            Callout(mouse, clicks[0], UiBuild.Ice, -410f, -86f, -68f, -86f);
            Callout(mouse, clicks[1], UiBuild.Ember, -410f, 125f, -75f, 125f);
            Callout(mouse, clicks[2], UiBuild.Atmos, 410f, 125f, 75f, 125f);
            Callout(mouse, clicks[3], UiBuild.Ice, 410f, -86f, 315f, -86f);

            _touchControls = touch.gameObject;
            _mouseControls = mouse.gameObject;
        }

        // The picture the callouts point at, or a plain card without the art
        private static void Device(RectTransform parent, string name, Sprite sprite, float y, float width, float height) =>
            Picture(parent, name, sprite, 0f, y, width, height, sprite != null ? Color.white : UiBuild.Panel);

        // An action and how to do it, beside a line that ends in a dot on (toX, toY).
        // (x, y) = where the line leaves the text, which sits on its outer side. A target at another height gets a corner in the line
        private void Callout(RectTransform parent, (string Action, string How) control, Color color, float x, float y, float toX, float toY)
        {
            float side = Mathf.Sign(x);
            var box = Box(parent, control.Action, x + side * 200f, y, 370f, 120f);
            var action = Line(box, "Action", control.Action, 0f, 28f, 370f, 56f, 46, color);
            var how = Paragraph(box, "How", control.How, 0f, -45f, 370f, 90f, 34, UiBuild.Ice);
            action.alignment = side < 0f ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            how.alignment = side < 0f ? TextAnchor.UpperRight : TextAnchor.UpperLeft;

            Picture(parent, control.Action + "Line", null, (x + toX) * 0.5f, y, Mathf.Abs(x - toX) + 3f, 3f, UiBuild.Ice);
            if (!Mathf.Approximately(y, toY))
                Picture(parent, control.Action + "Corner", null, toX, (y + toY) * 0.5f, 3f, Mathf.Abs(y - toY), UiBuild.Ice);
            Picture(parent, control.Action + "Dot", UiShapes.Circle, toX, toY, 18f, 18f, UiBuild.Ice);
        }

        private void BuildHeat(RectTransform page)
        {
            RockTypeDefinition rock = _rocks != null && _rocks.Length > 0 ? _rocks[0] : null;
            for (int i = 0; i < 3; i++)
            {
                var card = Card(page, "Step" + (i + 1), (i - 1) * 530f, 60f, 500f, 440f);
                bool boosts = i == 2;
                float shipX = boosts ? 5f : -120f;
                const float y = 70f;
                // the tail's flame: over the rock in step 1, behind the ship in step 3
                if (i == 0) Flame(card, FlameView.Look.Soft, shipX, y, Vector2.right, _combat.FlameConeDeg, 340f, TailStart);
                if (boosts) Flame(card, FlameView.Look.Boost, shipX, y, Vector2.left, _combat.FlameConeDeg, 215f, TailStart);
                Rock(card, rock, 155f, y, 120f, hot: true);
                Dragon(card, boosts ? _dragonBoost : _dragon, shipX, y, 230f, i == 0 ? Vector2.left : Vector2.right);
                Line(card, "Number", (i + 1).ToString(), -205f, 170f, 60f, 60f, 48, UiBuild.Atmos);
                Paragraph(card, "Caption", HowToPlayText.HeatSteps[i], 0f, -130f, 420f, 120f, 40, UiBuild.Ice);
            }
            Paragraph(page, "Note", HowToPlayText.HeatNote(_combat), 0f, -240f, 1560f, 100f, 36, UiBuild.Muted);
        }

        private void BuildBreaks(RectTransform page)
        {
            float[] columns = { -590f, -130f, 280f, 450f, 640f };   // the middle of each column
            string[] heads = { "", "", "SCORE", "HEALS", "COMBO" };
            for (int i = 2; i < columns.Length; i++)
                Line(page, heads[i], heads[i], columns[i], 270f, 200f, 40f, 30, UiBuild.Muted);

            BreakKind[] kinds = { BreakKind.Ram, BreakKind.PushBreak, BreakKind.DiveBreak, BreakKind.Perfect };
            for (int i = 0; i < kinds.Length; i++)
            {
                BreakKind kind = kinds[i];
                var row = Card(page, kind.ToString(), 0f, 195f - i * 104f, 1540f, 96f);
                Line(row, "Name", BreakCallouts.Label(kind), columns[0], 0f, 340f, 60f, 44, kind == BreakKind.Perfect ? HotGlow : BreakCallouts.ColorFor(kind));
                Line(row, "How", HowToPlayText.HowTo(kind), columns[1], 0f, 600f, 60f, 38, UiBuild.Ice);
                Line(row, "Score", HowToPlayText.Score(_combat, kind), columns[2], 0f, 160f, 60f, 44, UiBuild.Ice);
                Line(row, "Heal", HowToPlayText.Heal(_combat, kind), columns[3], 0f, 160f, 60f, 44, _combat.HealFor(kind) > 0 ? BreakCallouts.HealColor : UiBuild.Muted);
                Line(row, "Combo", HowToPlayText.Combo(kind), columns[4], 0f, 200f, 60f, 40, kind == BreakKind.Ram ? UiBuild.Ember : UiBuild.Ice);
            }
            Paragraph(page, "Note", HowToPlayText.ComboNote(_combat), 0f, -245f, 1560f, 110f, 36, UiBuild.Muted);
        }

        private void BuildOrbit(RectTransform page)
        {
            // planet at the bottom left, the ship on its track at the top right, circling counter-clockwise
            var planet = new Vector2(-600f, -110f);
            var outward = new Vector2(0.7071f, 0.7071f);
            Vector2 ship = planet + outward * 165f;
            Vector2 flare = Quaternion.Euler(0f, 0f, _combat.FlareTiltDeg) * outward;   // it leans the way the ship circles
            Vector2 rock = ship + flare * 165f;

            Picture(page, "Track", UiShapes.ThinRing, planet.x, planet.y, 330f, 330f, UiBuild.Atmos);
            Picture(page, "Planet", _planet != null ? _planet.sprite : UiShapes.Circle, planet.x, planet.y, 200f, 200f, Color.white);
            Flame(page, FlameView.Look.Soft, ship.x, ship.y, flare, _combat.FlareConeDeg, 235f, FlareStart);
            if (_rocks != null && _rocks.Length > 0) Rock(page, _rocks[0], rock.x, rock.y, 90f, hot: true);
            Dragon(page, _dragon, ship.x, ship.y, 170f, Vector2.Perpendicular(outward));
            Rows(page, HowToPlayText.Orbit(_shipConfig), -260f, 280f, 760f, 116f);
        }

        // A grid: picture on the left of each card, text on the right. Three rows (nine rocks) fit the page; with more it scrolls
        private void BuildRocks(RectTransform page)
        {
            if (_rocks == null || _rocks.Length == 0) return;
            const int columns = 3;
            const float gap = 20f;
            const float gridHeight = 580f;   // clear of the counter above and the buttons below
            const int rowsThatFit = 3;
            int rows = Mathf.Max(2, Mathf.CeilToInt(_rocks.Length / (float)columns));
            float width = (page.sizeDelta.x - gap * (columns - 1)) / columns;
            float rowGap = gap;
            float height = (gridHeight - rowGap * (rows - 1)) / rows;
            RectTransform grid = page;
            if (rows > rowsThatFit)
            {
                // a little tighter, so the top of the next row shows that there is more
                rowGap = 12f;
                height = 174f;
                grid = ScrollArea(page, page.sizeDelta.x, 600f, rows * height + (rows - 1) * rowGap);
            }
            for (int i = 0; i < _rocks.Length; i++)
            {
                RockTypeDefinition rock = _rocks[i];
                float x = (i % columns - (columns - 1) * 0.5f) * (width + gap);
                float y = ((rows - 1) * 0.5f - i / columns) * (height + rowGap);
                var card = Card(grid, rock.DisplayName, x, y, width, height);
                Rock(card, rock, -152f, 0f, Mathf.Min(117f + rock.Size * 32f, height - 10f), hot: false);
                var name = Line(card, "Name", rock.DisplayName.ToUpperInvariant(), 102f, 61f, 305f, 48f, 44, UiBuild.Ice);
                var stats = Line(card, "Stats", HowToPlayText.RockStats(rock), 102f, 19f, 305f, 36f, 28, UiBuild.Muted);
                var note = Paragraph(card, "Note", HowToPlayText.RockNote(rock), 102f, -43f, 305f, 86f, 30, rock.NeedsPrime ? BreakCallouts.PushColor : UiBuild.Ice);
                name.alignment = stats.alignment = TextAnchor.MiddleLeft;
                note.alignment = TextAnchor.UpperLeft;
            }
        }

        // The boss's three phases, drawn from its own config
        private void BuildInferno(RectTransform page)
        {
            if (_inferno == null) return;
            string[] steps = HowToPlayText.InfernoSteps(_inferno);
            for (int i = 0; i < steps.Length; i++)
            {
                var card = Card(page, "Step" + (i + 1), (i - 1) * 530f, 60f, 500f, 440f);
                Boss(card, i, -50f, 75f);
                Line(card, "Number", (i + 1).ToString(), -205f, 170f, 60f, 60f, 48, UiBuild.Atmos);
                Paragraph(card, "Caption", steps[i], 0f, -130f, 440f, 120f, 40, UiBuild.Ice);
            }
            Paragraph(page, "Note", HowToPlayText.InfernoNote(_inferno), 0f, -240f, 1560f, 100f, 36, UiBuild.Muted);
        }

        // phase: 0 armour, 1 burn-off, 2 core. It falls to the left, so its fire trails to the right
        private void Boss(RectTransform card, int phase, float x, float y)
        {
            const float scale = 9f;   // per unit: the fire's 24-unit trail stays on the card
            if (_inferno.Fire.Length > 0)
                Part(card, "Fire", _inferno.Fire[0], x, y, scale, Color.white).localRotation = Quaternion.Euler(0f, 0f, -90f);
            Part(card, "Body", _inferno.Bodies[phase], x, y, scale, Color.white);

            if (phase == 2)
            {
                Sprite core = _inferno.Core.Sprites[0];
                Part(card, "Core", core, x, y, scale, Color.white);
                Part(card, "CoreGlow", _inferno.Core.LookFor(core).Prime, x, y, scale, HotGlow);
                return;
            }

            // the plates that are left are the last ones, away from the rocks it sheds
            int plates = _inferno.PlateOffsets.Length;
            for (int i = phase == 0 ? 0 : Mathf.Max(0, plates - _inferno.BurnOffPlates); i < plates; i++)
            {
                Sprite plate = _inferno.Plate.Sprites[i];
                Vector2 offset = _inferno.PlateOffsets[i] * scale;
                Part(card, "Plate", plate, x + offset.x, y + offset.y, scale, Color.white);
                if (phase == 0) Part(card, "PlateGlow", _inferno.Plate.LookFor(plate).Prime, x + offset.x, y + offset.y, scale, HotGlow);
            }
            if (phase == 0) return;
            for (int i = 0; i < _inferno.ShedTypes.Length; i++)   // bigger than they are next to it, so they can be told apart
                Rock(card, _inferno.ShedTypes[i], -195f, y - 20f + ((_inferno.ShedTypes.Length - 1) * 0.5f - i) * 85f, 45f + _inferno.ShedTypes[i].Size * 12f, hot: false);
        }

        // A sprite at its size in the game, times scale
        private static RectTransform Part(RectTransform parent, string name, Sprite sprite, float x, float y, float scale, Color color)
        {
            Vector2 size = sprite.rect.size / sprite.pixelsPerUnit * scale;
            return Picture(parent, name, sprite, x, y, size.x, size.y, color).rectTransform;
        }

        // ── Pieces the pages are made of (positions from the middle of their parent) ─

        private static RectTransform Box(RectTransform parent, string name, float x, float y, float width, float height)
        {
            var box = UiBuild.Place(UiBuild.Rect(parent, name), Middle, new Vector2(width, height));
            box.anchoredPosition = new Vector2(x, y);
            return box;
        }

        // A window in the middle of the page, with a thin bar on its right. Drag it or use the wheel. Returns what scrolls in it
        private RectTransform ScrollArea(RectTransform page, float width, float height, float contentHeight)
        {
            var window = UiBuild.Image(page, "Scroll", Color.clear);   // takes the drags between the cards too
            UiBuild.Place(window.rectTransform, Middle, new Vector2(width, height));
            window.gameObject.AddComponent<RectMask2D>();

            var content = UiBuild.Place(UiBuild.Rect(window.rectTransform, "Content"), new Vector2(0.5f, 1f), new Vector2(width, contentHeight));
            content.pivot = new Vector2(0.5f, 1f);

            var track = UiBuild.Image(page, "Scrollbar", UiBuild.Panel);
            UiBuild.Place(track.rectTransform, Middle, new Vector2(8f, height)).anchoredPosition = new Vector2(width * 0.5f + 14f, 0f);
            var handle = UiBuild.Image(track.rectTransform, "Handle", UiBuild.Atmos);
            UiBuild.Stretch(handle.rectTransform);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.targetGraphic = handle;
            bar.handleRect = handle.rectTransform;

            _scroll = window.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.viewport = window.rectTransform;
            _scroll.content = content;
            _scroll.verticalScrollbar = bar;
            _scroll.scrollSensitivity = 30f;   // about a row for each notch of the wheel
            return content;
        }

        private static RectTransform Card(RectTransform parent, string name, float x, float y, float width, float height)
        {
            var card = Picture(parent, name, null, x, y, width, height, UiBuild.Panel);
            return card.rectTransform;
        }

        private static Image Picture(RectTransform parent, string name, Sprite sprite, float x, float y, float width, float height, Color color)
        {
            var image = UiBuild.Image(parent, name, color);
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            UiBuild.Place(image.rectTransform, Middle, new Vector2(width, height)).anchoredPosition = new Vector2(x, y);
            return image;
        }

        private Text Line(RectTransform parent, string name, string text, float x, float y, float width, float height, int size, Color color)
        {
            var line = UiBuild.Text(parent, name, text, _uiFont, size, color);
            UiBuild.Place(line.rectTransform, Middle, new Vector2(width, height)).anchoredPosition = new Vector2(x, y);
            return line;
        }

        // Like Line, but wraps
        private Text Paragraph(RectTransform parent, string name, string text, float x, float y, float width, float height, int size, Color color)
        {
            var paragraph = Line(parent, name, text, x, y, width, height, size, color);
            paragraph.horizontalOverflow = HorizontalWrapMode.Wrap;
            return paragraph;
        }

        // Label · text rows, centred up and down on the page. left = where the labels start
        private void Rows(RectTransform page, (string Label, string Text)[] rows, float left, float labelWidth, float textWidth, float pitch)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                float y = ((rows.Length - 1) * 0.5f - i) * pitch;
                var label = Line(page, rows[i].Label, rows[i].Label, left + labelWidth * 0.5f, y, labelWidth, pitch, 40, UiBuild.Atmos);
                var text = Paragraph(page, rows[i].Label + "Text", rows[i].Text, left + labelWidth + textWidth * 0.5f, y, textWidth, pitch, 38, UiBuild.Ice);
                label.alignment = text.alignment = TextAnchor.MiddleLeft;
            }
        }

        // The sprite's nose points up
        private static void Dragon(RectTransform parent, Sprite sprite, float x, float y, float size, Vector2 nose)
        {
            if (sprite == null) return;
            var image = Picture(parent, "Ship", sprite, x, y, size, size, Color.white);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, nose));
        }

        // The game's own fire, from the middle of the ship. Drawn before the ship, so it comes out from under the tail
        private void Flame(RectTransform parent, FlameView.Look look, float x, float y, Vector2 direction, float coneDeg, float reach, float start)
        {
            if (_flame == null || _flame.Shader == null) return;
            var flame = Box(parent, "Flame", x, y, 10f, 10f).gameObject.AddComponent<UiFlame>();
            flame.Set(_flame.Shader, _flame.ColorsFor(look), coneDeg, reach, start);
            flame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, direction));
        }

        private static void Rock(RectTransform parent, RockTypeDefinition type, float x, float y, float size, bool hot)
        {
            if (type == null || type.Sprites == null || type.Sprites.Length == 0) return;
            Sprite sprite = type.Sprites[0];
            Picture(parent, "Rock", sprite, x, y, size, size, type.SpriteColor);
            RockLook look = hot ? type.LookFor(sprite) : null;
            if (look?.Prime != null) Picture(parent, "Cracks", look.Prime, x, y, size, size, HotGlow);
        }
    }
}
