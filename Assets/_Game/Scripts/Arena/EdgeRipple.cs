using KngChak.Data;
using KngChak.Flow;
using KngChak.Ship;
using UnityEngine;

namespace KngChak.Arena
{
    /// <summary>
    /// The arena edge near the ship (#86): an arc that brightens as the ship gets close, and ripples that run inward
    /// when it touches the edge. ArenaRings draws the faint full circle. Lives on the Backdrop prefab.
    /// </summary>
    public class EdgeRipple : MonoBehaviour
    {
        [SerializeField] private ArenaConfig _arena;
        [SerializeField] private Color _color = new Color(0.31f, 0.85f, 0.91f);
        [SerializeField, Min(1f)] private float _arcDegrees = 34f;
        [SerializeField, Min(1)] private int _ripples = 3;
        [SerializeField, Min(0.1f)] private float _rippleSeconds = 0.9f;
        [SerializeField, Min(0f)] private float _rippleDepth = 7f;   // how far in the last ripple runs, in units

        private const int Points = 40;
        private const float TouchDistance = 0.3f;  // the ship counts as touching this close to the edge
        private const float LeaveDistance = 2f;    // and must get this far away before it can touch again

        private ShipController _ship;
        private LineRenderer _arc;
        private LineRenderer[] _waves;
        private bool _touching;
        private float _rippleAge = float.PositiveInfinity; // seconds since the last touch
        private float _rippleAngle;                        // where on the edge it was, in degrees

        /// <summary>True while ripples are running.</summary>
        public bool IsRippling => _rippleAge < _rippleSeconds;

        // time is frozen on the title, so ripples still running would hang there
        private void OnEnable() => GameEvents.OnReturnedToTitle += StopRipples;
        private void OnDisable() => GameEvents.OnReturnedToTitle -= StopRipples;
        private void StopRipples() => _rippleAge = float.PositiveInfinity;

        private void LateUpdate()
        {
            if (_ship == null) _ship = FindAnyObjectByType<ShipController>();
            if (_ship != null) Tick(_ship.transform.position, Time.deltaTime);
        }

        /// <summary>Moves the arc to a ship at <paramref name="ship"/> (the planet is at 0,0) and the ripples on by <paramref name="dt"/> seconds.</summary>
        public void Tick(Vector2 ship, float dt)
        {
            if (_arc == null) MakeLines();
            float gap = _arena.ArenaRadius - ship.magnitude;
            float angle = Mathf.Atan2(ship.y, ship.x) * Mathf.Rad2Deg;

            _rippleAge += dt;
            if (!_touching && gap <= TouchDistance)
            {
                _touching = true;
                _rippleAge = 0f;
                _rippleAngle = angle;
            }
            else if (_touching && gap > LeaveDistance) _touching = false;

            float near = Mathf.Clamp01(1f - gap / _arena.EdgeShowDist);
            Draw(_arc, _arena.ArenaRadius, angle, _arcDegrees, near * near, 0.35f);

            for (int i = 0; i < _waves.Length; i++)
            {
                // each ripple starts a little later than the one before and runs less far
                float t = _rippleAge / _rippleSeconds * (1f + 0.5f * i / _waves.Length) - 0.5f * i / _waves.Length;
                bool on = t > 0f && t < 1f;
                float run = 1f - (1f - t) * (1f - t); // fast at first
                float depth = _rippleDepth * run * (1f - (float)i / _waves.Length);
                Draw(_waves[i], _arena.ArenaRadius - depth, _rippleAngle, Mathf.Lerp(8f, _arcDegrees, run), on ? (1f - t) * 0.8f : 0f, 0.3f);
            }
        }

        // An arc round the planet, fading out at both ends
        private void Draw(LineRenderer line, float radius, float middle, float degrees, float alpha, float width)
        {
            line.enabled = alpha > 0.01f;
            if (!line.enabled) return;
            for (int i = 0; i < Points; i++)
            {
                float a = (middle + degrees * ((float)i / (Points - 1) - 0.5f)) * Mathf.Deg2Rad;
                line.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
            line.widthMultiplier = width;
            Color c = _color;
            c.a = alpha;
            line.startColor = line.endColor = c;
        }

        private void MakeLines()
        {
            var material = new Material(Shader.Find("Sprites/Default")) { mainTexture = MakeFade() };
            _arc = MakeLine("EdgeArc", material);
            _waves = new LineRenderer[_ripples];
            for (int i = 0; i < _ripples; i++) _waves[i] = MakeLine("Ripple", material);
        }

        private LineRenderer MakeLine(string lineName, Material material)
        {
            var line = new GameObject(lineName).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = material;
            line.sortingLayerName = "ArenaFX";
            line.sortingOrder = 1;
            line.positionCount = Points;
            line.textureMode = LineTextureMode.Stretch;
            line.enabled = false;
            return line;
        }

        // White, clear at both ends: stretched along the line it fades the arc's ends
        private static Texture2D MakeFade()
        {
            const int width = 64;
            var fade = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int x = 0; x < width; x++)
                fade.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Sin(Mathf.PI * x / (width - 1f))));
            fade.Apply();
            return fade;
        }
    }
}
