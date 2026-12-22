using System.Collections.Generic;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using KngChak.Ship;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The radar minimap in the top-right corner (the boost thumb covers the bottom-right):
    /// the planet, a dot per rock in its type's colour, the ship, and the camera's view rectangle.
    /// The rock that will hit soonest pulses. Reads RockSpawner.ActiveRocks and SoonestImpact every frame.
    /// Hidden on the title screen, like the HUD.
    /// Builds its own canvas from code, with the frame from UiArt.
    /// </summary>
    public class Radar : MonoBehaviour
    {
        [SerializeField] private ArenaConfig _arena;
        [SerializeField] private RockSpawner _spawner;
        [SerializeField] private ShipController _ship;
        [SerializeField] private Camera _camera;

        [Header("Layout (reference pixels at 1920×1080)")]
        [SerializeField] private float _diameter = 300f;
        [SerializeField] private float _margin = 40f;
        [Tooltip("How far past the arena edge the radar reaches, so rocks show before they cross it.")]
        [SerializeField] private float _rangePadding = 4f;

        [Header("Colours")]
        [SerializeField] private Color _background = new Color32(0x0e, 0x0f, 0x22, 0xc0);   // darker space
        [SerializeField] private Color _edge = new Color32(0x4f, 0xd8, 0xe8, 0x80);         // orbit band cyan
        [SerializeField] private Color _planet = new Color32(0x2f, 0x8f, 0xa8, 0xff);       // Ember ocean
        [SerializeField] private Color _shipColor = new Color32(0xff, 0xff, 0xff, 0xff);
        [SerializeField] private Color _view = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color _threat = new Color32(0xff, 0x5a, 0x1f, 0xff);       // heat mid

        private GameObject _canvas;
        private GameFlow _flow;
        private RectTransform _content;   // radar space: (0,0) is the planet, radius = _diameter / 2
        private Image _planetDot;
        private RectTransform _shipDot;
        private readonly RectTransform[] _viewEdges = new RectTransform[4];
        private readonly List<Image> _dots = new List<Image>();
        private Image _threatRing;

        private float WorldRange => (_arena != null ? _arena.ArenaRadius : 66f) + _rangePadding;
        private float RadiusPx => _diameter * 0.5f;

        private void Awake()
        {
            if (_spawner == null) _spawner = FindFirstObjectByType<RockSpawner>();
            if (_ship == null) _ship = FindFirstObjectByType<ShipController>();
            if (_camera == null) _camera = Camera.main;
            _flow = FindFirstObjectByType<GameFlow>();
            Build();
        }

        private void OnEnable()
        {
            if (_flow == null) return;
            _flow.StateChanged += ShowFor;
            ShowFor(_flow.Current);
        }

        private void OnDisable()
        {
            if (_flow != null) _flow.StateChanged -= ShowFor;
        }

        // Off on the title, where it would sit behind the SETTINGS button
        private void ShowFor(GameFlow.State state) => _canvas.SetActive(state != GameFlow.State.Start);

        /// <summary>
        /// Where a world point goes on the radar, in pixels from its centre. Points past the radar's
        /// range are pulled in to its rim, so a rock outside the arena still shows which way it is.
        /// </summary>
        public static Vector2 WorldToRadar(Vector2 world, Vector2 centre, float worldRange, float radiusPx)
        {
            if (worldRange <= 0f) return Vector2.zero;
            Vector2 p = (world - centre) / worldRange * radiusPx;
            return p.sqrMagnitude > radiusPx * radiusPx ? p.normalized * radiusPx : p;
        }

        private void LateUpdate()
        {
            float scale = RadiusPx / WorldRange;   // pixels per world unit
            _planetDot.rectTransform.sizeDelta = Vector2.one * Mathf.Max(10f, 2f * (_arena != null ? _arena.PlanetRadius : 10f) * scale);

            // ship: a small marker turned like the ship
            bool hasShip = _ship != null;
            _shipDot.gameObject.SetActive(hasShip);
            if (hasShip)
            {
                _shipDot.anchoredPosition = WorldToRadar(_ship.transform.position, Vector2.zero, WorldRange, RadiusPx);
                _shipDot.localRotation = Quaternion.Euler(0f, 0f, _ship.transform.eulerAngles.z);
            }

            DrawView(scale);
            DrawRocks(scale);
            _shipDot.SetAsLastSibling();   // the ship stays on top of rock dots
        }

        private void DrawView(float scale)
        {
            bool show = _camera != null && _camera.orthographic;
            foreach (var e in _viewEdges) e.gameObject.SetActive(show);
            if (!show) return;

            Vector2 c = (Vector2)_camera.transform.position * scale;
            float h = _camera.orthographicSize * scale, w = h * _camera.aspect;
            const float t = 2f;   // line thickness, px
            Place(_viewEdges[0], c + new Vector2(0f, h), new Vector2(2f * w, t));
            Place(_viewEdges[1], c - new Vector2(0f, h), new Vector2(2f * w, t));
            Place(_viewEdges[2], c + new Vector2(w, 0f), new Vector2(t, 2f * h));
            Place(_viewEdges[3], c - new Vector2(w, 0f), new Vector2(t, 2f * h));
        }

        private void DrawRocks(float scale)
        {
            IReadOnlyList<Rock> rocks = _spawner != null ? _spawner.ActiveRocks : null;
            int count = rocks?.Count ?? 0;
            Rock soonest = count > 0 ? _spawner.SoonestImpact : null;

            while (_dots.Count < count) _dots.Add(MakeImage(_content, "Rock" + _dots.Count, UiShapes.Circle, Color.white));
            for (int i = 0; i < _dots.Count; i++)
            {
                bool used = i < count;
                _dots[i].gameObject.SetActive(used);
                if (!used) continue;

                Rock rock = rocks[i];
                RockTypeDefinition type = rock.RockType;
                var rt = _dots[i].rectTransform;
                rt.anchoredPosition = WorldToRadar(rock.transform.position, Vector2.zero, WorldRange, RadiusPx);
                rt.sizeDelta = Vector2.one * Mathf.Clamp(2f * (type != null ? type.Size : 1f) * scale, 7f, 16f);
                _dots[i].color = type != null ? type.Tint : Color.white;
            }

            // the next impact pulses, so it's the first thing the eye finds
            _threatRing.gameObject.SetActive(soonest != null);
            if (soonest != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
                var rt = _threatRing.rectTransform;
                rt.anchoredPosition = WorldToRadar(soonest.transform.position, Vector2.zero, WorldRange, RadiusPx);
                rt.sizeDelta = Vector2.one * Mathf.Lerp(18f, 28f, pulse);
                var c = _threat;
                c.a = Mathf.Lerp(0.55f, 1f, pulse);
                _threatRing.color = c;
                rt.SetAsLastSibling();
            }
        }

        // ── Building the UI ──────────────────────────────────────────

        private void Build()
        {
            var canvasGo = new GameObject("RadarCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;   // HUD level, under the pause menu
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            // no GraphicRaycaster: the radar never takes taps away from the ship

            // the round panel; its Mask clips the view rectangle to the circle
            var panel = MakeImage((RectTransform)canvasGo.transform, "Radar", UiShapes.Circle, _background);
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(1f, 1f);
            prt.anchoredPosition = new Vector2(-_margin, -_margin);
            prt.sizeDelta = Vector2.one * _diameter;
            panel.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            // the frame lies over the panel's edge, outside its Mask
            Sprite frame = UiArt.Current.RadarFrame;
            if (frame != null)
            {
                var f = UiBuild.Sprite((RectTransform)canvasGo.transform, "Frame", frame).rectTransform;
                f.anchorMin = f.anchorMax = new Vector2(1f, 1f);
                f.anchoredPosition = new Vector2(-_margin - RadiusPx, -_margin - RadiusPx);
                f.sizeDelta *= _diameter / 300f;   // drawn for a 300 px radar
            }

            _content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            _content.SetParent(prt, false);
            _content.anchorMin = _content.anchorMax = new Vector2(0.5f, 0.5f);
            _content.sizeDelta = Vector2.zero;

            // arena edge
            var edge = MakeImage(_content, "ArenaEdge", UiShapes.ThinRing, _edge);
            float edgeD = 2f * (_arena != null ? _arena.ArenaRadius : 66f) / WorldRange * RadiusPx;
            edge.rectTransform.sizeDelta = Vector2.one * edgeD;

            _planetDot = MakeImage(_content, "Planet", UiShapes.Circle, _planet);

            for (int i = 0; i < 4; i++)
                _viewEdges[i] = MakeImage(_content, "View" + i, null, _view).rectTransform;

            _threatRing = MakeImage(_content, "Threat", UiShapes.Ring, _threat);

            // ship: a narrow bar turned along the ship's nose
            var ship = MakeImage(_content, "Ship", null, _shipColor);
            _shipDot = ship.rectTransform;
            _shipDot.sizeDelta = new Vector2(8f, 14f);
        }

        private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static Image MakeImage(RectTransform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            return image;
        }
    }
}
