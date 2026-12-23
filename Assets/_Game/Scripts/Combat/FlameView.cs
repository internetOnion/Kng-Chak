using KngChak.Flow;
using KngChak.Ship;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Lives on the Ship. Draws the flame while the engine burns: cel fire (#81) along the area where
    /// <see cref="FlamePush"/> pushes rocks, on a faint fan that shows exactly that area.
    /// The fire bends when the ship turns, and its colour shows the ship's state.
    /// In orbit it points away from the planet, matching the orbit flare.
    /// A stunned ship only sputters: a short grey flame that pushes nothing.
    /// </summary>
    [RequireComponent(typeof(FlamePush))]
    public class FlameView : MonoBehaviour
    {
        /// <summary>What the flame's colour shows.</summary>
        public enum Look { Soft, Boost, Slingshot, Stunned, Clank }

        [SerializeField] private Shader _shader;    // CelFlame
        [SerializeField] private Sprite _jetSprite; // for a phone that can't run the shader: points down, 1 unit long, with its pivot at the top

        [Header("Shape, in world units")]
        [SerializeField, Min(0f)] private float _jetStart = 0.6f; // from the ship's centre, so it starts under the tail
        [SerializeField, Min(0f)] private float _flareStart = 0.4f; // the same in orbit, where the flare leaves from the back, not the tail
        [SerializeField, Min(0f)] private float _jetWidth = 3f;   // width of the whole sprite; the jet fills about 40% of it

        [SerializeField, Min(0f)] private float _sputterReach = 4f; // the stunned flame, from the ship's centre

        [Header("Bend")]
        [SerializeField, Min(0f)] private float _bendSeconds = 0.12f; // how far the tip lags behind a turn
        [SerializeField, Range(0f, 45f)] private float _maxBendDeg = 12f;

        [Header("Colours: outer, middle, core")]
        [SerializeField] private Color[] _soft = { new Color32(0xc0, 0x26, 0x0e, 0xff), new Color32(0xff, 0x5a, 0x1f, 0xff), new Color32(0xff, 0xb0, 0x40, 0xff) };
        [SerializeField] private Color[] _boost = { new Color32(0xff, 0x9d, 0x2e, 0xff), new Color32(0xff, 0xe0, 0x8a, 0xff), Color.white };
        [SerializeField] private Color[] _slingshot = { new Color32(0x2b, 0x5f, 0xe0, 0xff), new Color32(0x5f, 0xb8, 0xff, 0xff), new Color32(0xe8, 0xfb, 0xff, 0xff) };
        [SerializeField] private Color[] _stunned = { new Color32(0x4a, 0x4e, 0x5c, 0xff), new Color32(0x7a, 0x80, 0x90, 0xff), new Color32(0xa8, 0xae, 0xbc, 0xff) };
        [SerializeField] private Color[] _clank = { new Color32(0x8f, 0xa3, 0xb8, 0xff), new Color32(0xdc, 0xe6, 0xf2, 0xff), Color.white };
        [SerializeField] private Color[] _magenta = { new Color32(0x8a, 0x12, 0x78, 0xff), new Color32(0xff, 0x3f, 0xc4, 0xff), new Color32(0xff, 0xc0, 0xf0, 0xff) }; // the MAGENTA FLAME skin, instead of soft
        [SerializeField, Range(0f, 1f)] private float _jetAlpha = 0.9f;
        [SerializeField, Range(0f, 1f)] private float _fanAlpha = 0.25f;

        private const int FanSegments = 24;
        private const int Rows = 12;             // along the fire, so it can bend
        private const float ClankSeconds = 0.2f; // the bright flash of a clang, before the grey
        private static readonly int OuterId = Shader.PropertyToID("_Outer");
        private static readonly int MiddleId = Shader.PropertyToID("_Middle");
        private static readonly int CoreId = Shader.PropertyToID("_Core");
        private static readonly int HalfConeId = Shader.PropertyToID("_HalfCone");
        private static readonly int BendId = Shader.PropertyToID("_Bend");
        private static readonly int StartId = Shader.PropertyToID("_Start");
        private static readonly int TonguesId = Shader.PropertyToID("_Tongues");
        private const string Layer = "Ship"; // same layer as the ship, drawn under it

        private FlamePush _flame;
        private ShipController _ship;
        private GameObject _root;
        private Transform _fire;
        private Mesh _fireMesh;
        private Material _fireMaterial; // null when the shader can't run: the jet sprite shows instead
        private float _bend;            // degrees at the tip, counter-clockwise
        private float _lastAngle;
        private float _clankLeft;       // seconds left of the clang flash
        private bool _wearsMagenta;
        private SpriteRenderer _jet;
        private Transform _fan;
        private Mesh _fanMesh;
        private Material _fanMaterial;
        private float _drawnCone = -1f;

        /// <summary>What the flame shows now.</summary>
        public Look Current
        {
            get
            {
                if (_ship.IsStunned) return _clankLeft > 0f ? Look.Clank : Look.Stunned;
                if (_ship.IsSlingshotting) return Look.Slingshot;
                return _ship.IsBoosting ? Look.Boost : Look.Soft;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnRockClanged += FlashClank;
            Cosmetics.Changed += WearSkin;
            WearSkin();
        }

        private void OnDisable()
        {
            GameEvents.OnRockClanged -= FlashClank;
            Cosmetics.Changed -= WearSkin;
        }

        private void FlashClank() => _clankLeft = ClankSeconds;

        private void LateUpdate()
        {
            Refresh();
            TickBend(Time.deltaTime);
            _clankLeft -= Time.deltaTime;
        }

        /// <summary>The fire's tip lags behind a turn, then swings back over the next moments.</summary>
        public void TickBend(float dt)
        {
            if (dt <= 0f || _root == null) return;
            float angle = _root.transform.eulerAngles.z;
            float turnSpeed = Mathf.DeltaAngle(_lastAngle, angle) / dt;
            _lastAngle = angle;
            float target = Mathf.Clamp(-turnSpeed * _bendSeconds, -_maxBendDeg, _maxBendDeg);
            _bend = Mathf.Lerp(_bend, target, 1f - Mathf.Exp(-12f * dt));
        }

        private void OnDestroy()
        {
            if (_fireMesh != null) Destroy(_fireMesh);
            if (_fireMaterial != null) Destroy(_fireMaterial);
            if (_fanMesh != null) Destroy(_fanMesh);
            if (_fanMaterial != null) Destroy(_fanMaterial);
        }

        /// <summary>Matches the drawing to the flame's current reach, cone and state.</summary>
        public void Refresh()
        {
            if (_root == null) Build();

            bool pushes = _flame.IsOn;
            bool on = pushes || _ship.IsStunned;
            if (_root.activeSelf != on) _root.SetActive(on);
            if (!on) return;

            // the flame is drawn pointing down, so turn it to where it really points
            _root.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, _flame.Direction));

            if (_flame.ConeDeg != _drawnCone) DrawFan(_flame.ConeDeg);

            // the fan and the fire are drawn with radius 1, so their scale is the reach; the jet's tip ends at the reach too
            float reach = pushes ? _flame.Reach : _sputterReach;
            float start = _ship.IsInOrbit ? _flareStart : _jetStart;
            _fan.localScale = new Vector3(reach, reach, 1f);
            _fan.gameObject.SetActive(pushes); // a sputter pushes nothing

            Color[] colors = ColorsFor(Current);
            _fanMaterial.color = WithAlpha(colors[1], _fanAlpha);

            if (_fireMaterial == null)
            {
                _jet.transform.localPosition = Vector3.down * start;
                _jet.transform.localScale = new Vector3(_jetWidth, Mathf.Max(0f, reach - start), 1f);
                _jet.color = WithAlpha(colors[1], _jetAlpha);
                return;
            }
            _fire.localScale = new Vector3(reach, reach, 1f);
            _fireMaterial.SetColor(OuterId, colors[0]);
            _fireMaterial.SetColor(MiddleId, colors[1]);
            _fireMaterial.SetColor(CoreId, colors[2]);
            _fireMaterial.SetFloat(HalfConeId, _flame.ConeDeg * 0.5f * Mathf.Deg2Rad);
            _fireMaterial.SetFloat(BendId, _bend * Mathf.Deg2Rad);
            _fireMaterial.SetFloat(StartId, Mathf.Clamp(start / reach, 0f, 0.95f));
            _fireMaterial.SetFloat(TonguesId, _flame.ConeDeg / 50f);
        }

        /// <summary>The CelFlame shader. For UI that draws the same fire.</summary>
        public Shader Shader => _shader;

        /// <summary>The soft flame's own colours and the MAGENTA FLAME skin's, whichever is worn. For the skins screen.</summary>
        public Color[] SoftColors => _soft;
        public Color[] MagentaColors => _magenta;

        /// <summary>The flame's outer, middle and core colours for this look.</summary>
        public Color[] ColorsFor(Look look)
        {
            switch (look)
            {
                case Look.Boost: return _boost;
                case Look.Slingshot: return _slingshot;
                case Look.Stunned: return _stunned;
                case Look.Clank: return _clank;
                default: return _wearsMagenta ? _magenta : _soft;
            }
        }

        private void WearSkin() => _wearsMagenta = Cosmetics.Equipped(ShipPart.Flame) == Cosmetics.MagentaFlame;

        private void Build()
        {
            _flame = GetComponent<FlamePush>();
            _ship = GetComponent<ShipController>();

            _root = new GameObject("Flame");
            _root.transform.SetParent(transform, false);
            // undo the ship's scale, so sizes below are world units
            Vector3 shipScale = transform.lossyScale;
            _root.transform.localScale = new Vector3(1f / shipScale.x, 1f / shipScale.y, 1f);

            var jet = new GameObject("Jet");
            jet.transform.SetParent(_root.transform, false);
            _jet = jet.AddComponent<SpriteRenderer>();
            _jet.sprite = _jetSprite;
            _jet.sortingLayerName = Layer;
            _jet.sortingOrder = -1;
            if (_shader != null && _shader.isSupported) BuildFire();
            _jet.enabled = _fireMaterial == null;

            var fan = new GameObject("PushArea");
            fan.transform.SetParent(_root.transform, false);
            _fan = fan.transform;
            _fanMesh = new Mesh { name = "FlamePushArea" };
            _fanMaterial = new Material(Shader.Find("Sprites/Default"));
            fan.AddComponent<MeshFilter>().sharedMesh = _fanMesh;
            var fanRenderer = fan.AddComponent<MeshRenderer>();
            fanRenderer.sharedMaterial = _fanMaterial;
            fanRenderer.sortingLayerName = Layer;
            fanRenderer.sortingOrder = -2;
        }

        // A grid over the cone. The shader places the points from their uv: across the cone (-1 to 1), and distance (0 to 1)
        private void BuildFire()
        {
            var fire = new GameObject("Fire");
            fire.transform.SetParent(_root.transform, false);
            _fire = fire.transform;

            const int columns = FanSegments + 1;
            var uv = new Vector2[columns * (Rows + 1)];
            var triangles = new int[FanSegments * Rows * 6];
            int t = 0;
            for (int y = 0; y <= Rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int i = y * columns + x;
                    uv[i] = new Vector2(2f * x / FanSegments - 1f, (float)y / Rows);
                    if (y == Rows || x == FanSegments) continue;
                    triangles[t++] = i;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + columns;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + columns + 1;
                    triangles[t++] = i + columns;
                }
            _fireMesh = new Mesh { name = "Flame", vertices = new Vector3[uv.Length], uv = uv, triangles = triangles };
            _fireMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f); // it can point and bend anywhere within its reach
            _fireMaterial = new Material(_shader);

            fire.AddComponent<MeshFilter>().sharedMesh = _fireMesh;
            var fireRenderer = fire.AddComponent<MeshRenderer>();
            fireRenderer.sharedMaterial = _fireMaterial;
            fireRenderer.sortingLayerName = Layer;
            fireRenderer.sortingOrder = -1;
        }

        // A slice of a circle with radius 1: the tip at the ship, opening downward
        private void DrawFan(float coneDeg)
        {
            _drawnCone = coneDeg;

            var vertices = new Vector3[FanSegments + 2];
            var colors = new Color[vertices.Length];
            var triangles = new int[FanSegments * 3];
            colors[0] = Color.white; // vertex 0 is the tip, at the ship
            for (int i = 0; i <= FanSegments; i++)
            {
                float angle = Mathf.Deg2Rad * coneDeg * ((float)i / FanSegments - 0.5f);
                vertices[i + 1] = new Vector3(Mathf.Sin(angle), -Mathf.Cos(angle), 0f);
                colors[i + 1] = new Color(1f, 1f, 1f, 0.5f); // fades toward the end, but the edge stays visible
                if (i == FanSegments) break;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }

            _fanMesh.Clear();
            _fanMesh.vertices = vertices;
            _fanMesh.colors = colors;
            _fanMesh.triangles = triangles;
            _fanMesh.RecalculateBounds();
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
