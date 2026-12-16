using System.Collections.Generic;
using KngChak.Flow;
using KngChak.Ship;
using UnityEngine;

namespace KngChak.UI
{
    /// <summary>
    /// The fuel gauge: an arc under the ship instead of a number on the HUD, so the player never looks away.
    /// A mark every BoostCost splits it into boost segments (Extra Tank adds one). The fill turns red while
    /// there isn't enough fuel to boost, and the arc fades back when the tank is full. Hidden on the title screen, like the HUD.
    /// Drawn from code with LineRenderers on the WorldUI layer. Drop the FuelArc prefab in the scene;
    /// it finds the ship by itself if none is assigned.
    /// </summary>
    public class FuelArc : MonoBehaviour
    {
        [SerializeField] private ShipController _ship;

        [Header("Shape")]
        [SerializeField] private float _radius = 2.6f;                 // from the ship's centre, in world units
        [SerializeField, Range(30f, 300f)] private float _spanDeg = 110f; // arc width, centred under the ship
        [SerializeField] private float _width = 0.22f;
        [SerializeField] private float _tickLength = 0.45f;

        [Header("Colours")]
        [SerializeField] private Color _track = new Color(1f, 1f, 1f, 0.18f);
        [SerializeField] private Color _ready = new Color32(0xff, 0xe0, 0x8a, 0xff); // boost mid, white-gold
        [SerializeField] private Color _empty = new Color32(0xc0, 0x26, 0x0f, 0xff); // heat edge, can't boost
        [SerializeField] private Color _tick = new Color32(0x14, 0x1a, 0x33, 0xff);  // space background, cuts the fill
        [SerializeField, Range(0f, 1f)] private float _fullAlpha = 0.35f;            // fade when the tank is full

        private const int Points = 48;
        private const string Layer = "WorldUI";

        private GameFlow _flow;   // null in a sandbox without one: the arc always shows there
        private LineRenderer _trackLine;
        private LineRenderer _fillLine;
        private readonly List<LineRenderer> _ticks = new List<LineRenderer>();
        private readonly List<float> _tickFractions = new List<float>();
        private Material _material;
        private float _alpha = 1f;
        private float _drawnMax = -1f, _drawnCost = -1f;

        private void Awake()
        {
            if (_ship == null) _ship = FindFirstObjectByType<ShipController>();
            _flow = FindFirstObjectByType<GameFlow>();
            _material = new Material(Shader.Find("Sprites/Default"));
            _trackLine = MakeLine("Track", 0);
            _fillLine = MakeLine("Fill", 1);
            SetArc(_trackLine, 1f);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        private void LateUpdate()
        {
            bool onTitle = _flow != null && _flow.Current == GameFlow.State.Start;
            if (_ship == null || onTitle) { SetVisible(false); return; }

            // follow the ship, but never turn with it: the gauge always sits below
            transform.SetPositionAndRotation(_ship.transform.position, Quaternion.identity);

            float max = _ship.MaxFuel, cost = _ship.BoostCost;
            if (max != _drawnMax || cost != _drawnCost) RebuildTicks(max, cost);

            float fill = _ship.Fuel01;
            SetArc(_fillLine, fill);

            // fade back while full and idle; snap to full strength as soon as fuel is spent
            float wantAlpha = fill >= 0.999f ? _fullAlpha : 1f;
            _alpha = Mathf.MoveTowards(_alpha, wantAlpha, Time.unscaledDeltaTime * (wantAlpha > _alpha ? 8f : 1.5f));

            SetVisible(true);
            Paint(_trackLine, _track);
            Paint(_fillLine, _ship.CanBoost ? _ready : _empty);
            foreach (var t in _ticks) Paint(t, _tick);
        }

        /// <summary>
        /// Where the boost marks go, as 0–1 along the arc: one at every BoostCost below the top of the tank.
        /// 100 fuel at 30 a boost → 0.3, 0.6, 0.9. With one Extra Tank (130) → 4 marks.
        /// </summary>
        public static void TickFractions(float maxFuel, float boostCost, List<float> into)
        {
            into.Clear();
            if (maxFuel <= 0f || boostCost <= 0f) return;
            for (float f = boostCost; f < maxFuel - 0.001f; f += boostCost)
                into.Add(f / maxFuel);
        }

        private void RebuildTicks(float max, float cost)
        {
            _drawnMax = max;
            _drawnCost = cost;
            TickFractions(max, cost, _tickFractions);

            while (_ticks.Count < _tickFractions.Count) _ticks.Add(MakeLine("Tick" + _ticks.Count, 2));
            for (int i = 0; i < _ticks.Count; i++)
            {
                bool used = i < _tickFractions.Count;
                _ticks[i].enabled = used;
                if (!used) continue;
                Vector2 dir = Direction(_tickFractions[i]);
                _ticks[i].positionCount = 2;
                _ticks[i].SetPosition(0, dir * (_radius - _tickLength * 0.5f));
                _ticks[i].SetPosition(1, dir * (_radius + _tickLength * 0.5f));
            }
        }

        // Fraction 0 is the left end of the arc, 1 the right end; the middle points straight down.
        private Vector2 Direction(float fraction)
        {
            float deg = 270f - _spanDeg * 0.5f + _spanDeg * fraction;
            float rad = deg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private void SetArc(LineRenderer line, float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            int count = Mathf.Max(2, Mathf.CeilToInt(Points * fraction) + 1);
            line.enabled = fraction > 0.001f;
            line.positionCount = count;
            for (int i = 0; i < count; i++)
                line.SetPosition(i, Direction(fraction * i / (count - 1)) * _radius);
        }

        private void Paint(LineRenderer line, Color c)
        {
            c.a *= _alpha;
            line.startColor = c;
            line.endColor = c;
        }

        // hides the renderers, not this object, so LateUpdate keeps running and can show them again
        private void SetVisible(bool on)
        {
            _trackLine.enabled = on;
            if (!on) _fillLine.enabled = false;   // when shown, SetArc decides (hidden at 0 fuel)
            for (int i = 0; i < _ticks.Count; i++)
                _ticks[i].enabled = on && i < _tickFractions.Count;
        }

        private LineRenderer MakeLine(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = _material;
            line.sortingLayerName = Layer;
            line.sortingOrder = order;
            line.widthMultiplier = order == 2 ? _width * 0.6f : _width;
            line.numCapVertices = order == 2 ? 0 : 4;
            line.numCornerVertices = 2;
            return line;
        }
    }
}
