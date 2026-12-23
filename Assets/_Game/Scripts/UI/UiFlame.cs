using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The ship's cel fire (CelFlame) on a canvas. FlameView's shader places the points itself, which a canvas can't do,
    /// so this draws a mesh that already has the cone's shape. It points down from the rect's centre; turn the rect to aim it.
    /// It keeps burning while the game is paused.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))] // Graphic doesn't ask for one itself, and without it nothing is drawn
    public class UiFlame : MaskableGraphic
    {
        private const int Columns = 24;
        private const int Rows = 12;

        private float _reach;
        private float _coneDeg;
        private Material _fire;

        /// <summary>Colours are outer, middle, core. Reach and start are in canvas units from the rect's centre.</summary>
        public void Set(Shader shader, Color[] colors, float coneDeg, float reach, float start)
        {
            _reach = reach;
            _coneDeg = coneDeg;
            if (_fire == null) _fire = new Material(shader) { hideFlags = HideFlags.DontSave };
            _fire.SetColor("_Outer", colors[0]);
            _fire.SetColor("_Middle", colors[1]);
            _fire.SetColor("_Core", colors[2]);
            _fire.SetFloat("_Start", Mathf.Clamp(start / reach, 0f, 0.95f));
            _fire.SetFloat("_Tongues", coneDeg / 50f);
            _fire.SetFloat("_Shaped", 1f);
            _fire.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            material = _fire;
            raycastTarget = false;
            maskable = false; // the shader has no stencil
            SetVerticesDirty();
        }

        private void Update()
        {
            // _Time stands still at time scale 0, so carry the clock on from here
            if (_fire != null) _fire.SetFloat("_ExtraTime", (Time.unscaledTime - Time.time) % 200f);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_fire == null) return;
            if (Application.isPlaying) Destroy(_fire);
            else DestroyImmediate(_fire);
        }

        // The same grid as FlameView's, with uv = across the cone (-1 to 1) and distance (0 to 1)
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int y = 0; y <= Rows; y++)
            for (int x = 0; x <= Columns; x++)
            {
                var uv = new Vector2(2f * x / Columns - 1f, (float)y / Rows);
                float angle = uv.x * _coneDeg * 0.5f * Mathf.Deg2Rad;
                mesh.AddVert(new Vector3(Mathf.Sin(angle), -Mathf.Cos(angle)) * (uv.y * _reach), color, uv);
            }
            for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Columns; x++)
            {
                int i = y * (Columns + 1) + x;
                int above = i + Columns + 1;
                mesh.AddTriangle(i, i + 1, above);
                mesh.AddTriangle(i + 1, above + 1, above);
            }
        }
    }
}
