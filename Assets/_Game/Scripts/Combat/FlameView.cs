using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Lives on the Ship. Draws the flame while the engine burns: a jet behind the ship, and a faint fan
    /// that covers exactly the area where <see cref="FlamePush"/> pushes rocks.
    /// In orbit both point away from the planet, matching the orbit flare.
    /// </summary>
    // shortcut: placeholder look; the flame shader (#81) replaces it
    [RequireComponent(typeof(FlamePush))]
    public class FlameView : MonoBehaviour
    {
        [SerializeField] private Sprite _jetSprite; // points down, 1 unit long, with its pivot at the top

        [Header("Shape, in world units")]
        [SerializeField, Min(0f)] private float _jetStart = 0.6f; // from the ship's centre, so it starts under the tail
        [SerializeField, Min(0f)] private float _jetWidth = 3f;   // width of the whole sprite; the jet fills about 40% of it

        [Header("Colours")]
        [SerializeField] private Color _normal = new Color32(0xff, 0x8a, 0x1f, 0xff); // orange
        [SerializeField] private Color _boost = new Color32(0xff, 0xe0, 0x8a, 0xff);  // white-gold
        [SerializeField, Range(0f, 1f)] private float _jetAlpha = 0.9f;
        [SerializeField, Range(0f, 1f)] private float _fanAlpha = 0.25f;

        private const int FanSegments = 24;
        private const string Layer = "Ship"; // same layer as the ship, drawn under it

        private FlamePush _flame;
        private GameObject _root;
        private SpriteRenderer _jet;
        private Transform _fan;
        private Mesh _fanMesh;
        private Material _fanMaterial;
        private float _drawnCone = -1f;

        private void LateUpdate()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            if (_fanMesh != null) Destroy(_fanMesh);
            if (_fanMaterial != null) Destroy(_fanMaterial);
        }

        /// <summary>Matches the drawing to the flame's current reach, cone and state.</summary>
        public void Refresh()
        {
            if (_root == null) Build();

            bool on = _flame.IsOn;
            if (_root.activeSelf != on) _root.SetActive(on);
            if (!on) return;

            // the flame is drawn pointing down, so turn it to where it really points
            _root.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, _flame.Direction));

            if (_flame.ConeDeg != _drawnCone) DrawFan(_flame.ConeDeg);

            // the fan is drawn with radius 1, so its scale is the reach; the jet's tip ends at the reach too
            float reach = _flame.Reach;
            _fan.localScale = new Vector3(reach, reach, 1f);
            _jet.transform.localScale = new Vector3(_jetWidth, Mathf.Max(0f, reach - _jetStart), 1f);

            Color color = _flame.IsBoosting ? _boost : _normal;
            _jet.color = WithAlpha(color, _jetAlpha);
            _fanMaterial.color = WithAlpha(color, _fanAlpha);
        }

        private void Build()
        {
            _flame = GetComponent<FlamePush>();

            _root = new GameObject("Flame");
            _root.transform.SetParent(transform, false);
            // undo the ship's scale, so sizes below are world units
            Vector3 shipScale = transform.lossyScale;
            _root.transform.localScale = new Vector3(1f / shipScale.x, 1f / shipScale.y, 1f);

            var jet = new GameObject("Jet");
            jet.transform.SetParent(_root.transform, false);
            jet.transform.localPosition = Vector3.down * _jetStart;
            _jet = jet.AddComponent<SpriteRenderer>();
            _jet.sprite = _jetSprite;
            _jet.sortingLayerName = Layer;
            _jet.sortingOrder = -1;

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
