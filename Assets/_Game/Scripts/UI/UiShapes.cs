using UnityEngine;

namespace KngChak.UI
{
    /// <summary>
    /// Simple shapes made at runtime for code-drawn UI (radar dots and rings).
    /// </summary>
    public static class UiShapes
    {
        private static Sprite s_circle;
        private static Sprite s_ring;
        private static Sprite s_thinRing;

        /// <summary>A filled white circle with a soft 1 px edge, for tinting.</summary>
        public static Sprite Circle => s_circle != null ? s_circle : s_circle = Make(0f);

        /// <summary>A white ring a tenth of the radius thick, for tinting.</summary>
        public static Sprite Ring => s_ring != null ? s_ring : s_ring = Make(0.82f);

        /// <summary>A thin white ring for big circles, for tinting.</summary>
        public static Sprite ThinRing => s_thinRing != null ? s_thinRing : s_thinRing = Make(0.97f, 256);

        private static Sprite Make(float inner, int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                float outer = Mathf.Clamp01(r - d);                                  // soft outer edge
                float hole = inner > 0f ? Mathf.Clamp01(d - r * inner) : 1f;        // soft inner edge
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * outer * hole));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
