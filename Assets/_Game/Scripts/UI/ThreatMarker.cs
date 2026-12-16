using KngChak.Rocks;
using UnityEngine;

namespace KngChak.UI
{
    /// <summary>
    /// Marks the rock that will hit the planet soonest: a pulsing ring around it and, when it's off-screen,
    /// the only chevron on the screen edge, pointing at it. Drawn from code with LineRenderers on WorldUI.
    /// Reads RockSpawner.SoonestImpact every frame.
    /// </summary>
    public class ThreatMarker : MonoBehaviour
    {
        [SerializeField] private RockSpawner _spawner;
        [SerializeField] private Camera _camera;

        [SerializeField] private Color _color = new Color32(0xff, 0x5a, 0x1f, 0xff); // heat mid: alarm
        [SerializeField] private float _ringGap = 0.9f;          // world units outside the rock's radius
        [SerializeField] private float _ringWidth = 0.25f;
        [Tooltip("Chevron distance from the screen edge, as a fraction of the screen's short side.")]
        [SerializeField, Range(0f, 0.3f)] private float _edgeInset = 0.07f;
        [Tooltip("Chevron size, as a fraction of the screen's short side.")]
        [SerializeField, Range(0.01f, 0.2f)] private float _chevronSize = 0.045f;

        private const int RingPoints = 40;
        private const string Layer = "WorldUI";

        private LineRenderer _ring;
        private LineRenderer _chevron;
        private Material _material;

        private void Awake()
        {
            if (_spawner == null) _spawner = FindFirstObjectByType<RockSpawner>();
            if (_camera == null) _camera = Camera.main;
            _material = new Material(Shader.Find("Sprites/Default"));
            _ring = MakeLine("Ring", true);
            _chevron = MakeLine("Chevron", false);
            _chevron.positionCount = 3;
            _ring.positionCount = RingPoints;
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        private void LateUpdate()
        {
            Rock rock = _spawner != null ? _spawner.SoonestImpact : null;
            if (rock == null || _camera == null)
            {
                _ring.enabled = _chevron.enabled = false;
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
            Color c = _color;
            c.a = Mathf.Lerp(0.5f, 1f, pulse);

            // ring around the rock, breathing in and out
            float size = rock.RockType != null ? rock.RockType.Size : 1f;
            float radius = size + _ringGap * Mathf.Lerp(0.8f, 1.2f, pulse);
            _ring.transform.SetPositionAndRotation(rock.transform.position, Quaternion.identity);
            for (int i = 0; i < RingPoints; i++)
            {
                float a = i * Mathf.PI * 2f / RingPoints;
                _ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
            }
            _ring.widthMultiplier = _ringWidth;
            _ring.startColor = _ring.endColor = c;
            _ring.enabled = true;

            // chevron when the rock (with its ring) is off-screen
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            Vector2 rockScreen = _camera.WorldToScreenPoint(rock.transform.position);
            float pxPerUnit = Screen.height / (2f * _camera.orthographicSize);
            float shortSide = Mathf.Min(screen.x, screen.y);
            bool onScreen = IsOnScreen(rockScreen, radius * pxPerUnit, screen);
            _chevron.enabled = !onScreen;
            if (onScreen) return;

            EdgePoint(rockScreen, screen, _edgeInset * shortSide, out Vector2 edgePx, out Vector2 dir);
            Vector3 tip = _camera.ScreenToWorldPoint(new Vector3(edgePx.x, edgePx.y, -_camera.transform.position.z));
            tip.z = 0f;
            float arm = _chevronSize * shortSide / pxPerUnit;   // world units, so it's the same size on any zoom
            Vector2 back = -dir * arm, side = new Vector2(-dir.y, dir.x) * arm * 0.8f;
            _chevron.transform.position = Vector3.zero;
            _chevron.SetPosition(0, tip + (Vector3)(back + side));
            _chevron.SetPosition(1, tip);
            _chevron.SetPosition(2, tip + (Vector3)(back - side));
            _chevron.widthMultiplier = arm * 0.35f;
            _chevron.startColor = _chevron.endColor = c;
        }

        /// <summary>True when a circle of radiusPx around the point is at least partly on the screen.</summary>
        public static bool IsOnScreen(Vector2 point, float radiusPx, Vector2 screen) =>
            point.x > -radiusPx && point.x < screen.x + radiusPx &&
            point.y > -radiusPx && point.y < screen.y + radiusPx;

        /// <summary>
        /// Where the chevron goes: on the line from the screen's centre to the target, at the edge of a
        /// rectangle inset from the screen edges. dir is the unit direction from the centre to the target.
        /// </summary>
        public static void EdgePoint(Vector2 target, Vector2 screen, float inset, out Vector2 point, out Vector2 dir)
        {
            Vector2 centre = screen * 0.5f;
            Vector2 d = target - centre;
            if (d.sqrMagnitude < 1e-6f) d = Vector2.up;
            dir = d.normalized;

            float halfW = Mathf.Max(0f, centre.x - inset), halfH = Mathf.Max(0f, centre.y - inset);
            float tx = Mathf.Abs(d.x) > 1e-6f ? halfW / Mathf.Abs(d.x) : float.PositiveInfinity;
            float ty = Mathf.Abs(d.y) > 1e-6f ? halfH / Mathf.Abs(d.y) : float.PositiveInfinity;
            point = centre + d * Mathf.Min(tx, ty);
        }

        private LineRenderer MakeLine(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = !loop;   // the ring is drawn around its own transform; the chevron in world space
            line.loop = loop;
            line.sharedMaterial = _material;
            line.sortingLayerName = Layer;
            line.numCapVertices = loop ? 0 : 3;
            line.numCornerVertices = 3;
            line.enabled = false;
            return line;
        }
    }
}
