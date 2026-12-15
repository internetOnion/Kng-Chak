using TMPro;
using UnityEngine;

namespace KngChak.UI
{
    /// <summary>
    /// The big "WAVE 3" in the middle of the screen when a wave starts, and a short "WAVE 3 CLEAR" when it ends.
    /// Fades in with a small punch, holds, then fades out. Runs on game time, so it freezes while paused.
    /// Built by Hud.
    /// </summary>
    public class WaveBanner : MonoBehaviour
    {
        public const float FadeIn = 0.2f;
        public const float FadeOut = 0.35f;
        public const float StartHold = 1.2f;
        public const float ClearHold = 0.6f;
        public const float Punch = 1.25f;   // starting scale, settles to 1 by the end of the fade in

        private TMP_Text _text;
        private CanvasGroup _group;
        private float _t = float.MaxValue;
        private float _hold;

        /// <summary>The banner's alpha <paramref name="t"/> seconds after it was shown.</summary>
        public static float Alpha(float t, float hold)
        {
            if (t < 0f) return 0f;
            if (t < FadeIn) return t / FadeIn;
            if (t < FadeIn + hold) return 1f;
            return Mathf.Clamp01(1f - (t - FadeIn - hold) / FadeOut);
        }

        /// <summary>The banner's scale <paramref name="t"/> seconds after it was shown.</summary>
        public static float Scale(float t)
        {
            float u = Mathf.Clamp01(t / FadeIn);
            return Mathf.Lerp(Punch, 1f, 1f - (1f - u) * (1f - u));   // ease out
        }

        public static string StartText(int wave) => $"WAVE {wave}";
        public static string ClearText(int wave) => $"WAVE {wave} CLEAR";

        /// <summary>True from the moment a banner is shown until it has faded out.</summary>
        public bool IsShowing => _t != float.MaxValue;
        public string Text => _text != null ? _text.text : null;

        public void Init(TMP_Text text, CanvasGroup group)
        {
            _text = text;
            _group = group;
            Apply();
        }

        public void ShowStart(int wave, TMP_FontAsset font, float size) => Show(StartText(wave), StartHold, font, size);
        public void ShowClear(int wave, TMP_FontAsset font, float size) => Show(ClearText(wave), ClearHold, font, size);

        public void Hide()
        {
            _t = float.MaxValue;
            Apply();
        }

        private void Show(string text, float hold, TMP_FontAsset font, float size)
        {
            if (_text != null)
            {
                _text.text = text;
                if (font != null) _text.font = font;
                _text.fontSize = size;
            }
            _hold = hold;
            _t = 0f;
            Apply();
        }

        private void Update()
        {
            if (_t == float.MaxValue) return;
            _t += Time.deltaTime;
            if (_t > FadeIn + _hold + FadeOut) _t = float.MaxValue;
            Apply();
        }

        private void Apply()
        {
            if (_group != null) _group.alpha = Alpha(_t, _hold);
            if (_text != null) _text.rectTransform.localScale = Vector3.one * Scale(_t == float.MaxValue ? FadeIn : _t);
        }
    }
}
