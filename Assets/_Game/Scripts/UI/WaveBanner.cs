using TMPro;
using UnityEngine;

namespace KngChak.UI
{
    /// <summary>
    /// The "WAVE 3" in the upper part of the screen when a wave starts, and a short "WAVE 3 CLEAR" when it ends.
    /// Fades in with a small punch, holds, then fades out. Runs on game time, so it freezes while paused.
    /// Built by Hud.
    /// </summary>
    public class WaveBanner : MonoBehaviour
    {
        public const float FadeIn = 0.2f;
        public const float FadeOut = 0.35f;
        public const float StartHold = 1.2f;
        public const float HintHold = 3f;     // longer, so there is time to read the hint
        public const float ClearHold = 0.6f;
        public const float HealHold = 1.2f;   // longer, so there is time to read the heal
        public const float Punch = 1.25f;   // starting scale, settles to 1 by the end of the fade in

        private TMP_Text _text;
        private CanvasGroup _group;
        private float _t = float.MaxValue;
        private float _hold;

        // a wave start that arrived while "WAVE n CLEAR" was up; shown once that has faded out
        private bool _showingClear;
        private int _nextWave;
        private TMP_FontAsset _nextFont;
        private float _nextSize;
        private string _nextHint;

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
        public static string HealText(int amount) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(BreakCallouts.HealColor)}>PLANET +{amount}%</color>";

        /// <summary>True from the moment a banner is shown until it has faded out.</summary>
        public bool IsShowing => _t != float.MaxValue;
        public string Text => _text != null ? _text.text : null;

        public void Init(TMP_Text text, CanvasGroup group)
        {
            _text = text;
            _group = group;
            Apply();
        }

        /// <summary>Shows "WAVE n", with <paramref name="hint"/> in small text under it if there is one. After a clear banner it waits its turn; wave 1 is a new run, so it shows right away.</summary>
        public void ShowStart(int wave, TMP_FontAsset font, float size, string hint = null)
        {
            if (_showingClear && IsShowing && wave > 1)
            {
                _nextWave = wave;
                _nextFont = font;
                _nextSize = size;
                _nextHint = hint;
                return;
            }
            _showingClear = false;
            if (string.IsNullOrEmpty(hint)) Show(StartText(wave), StartHold, font, size);
            else Show($"{StartText(wave)}\n<size=38%>{hint}</size>", HintHold, font, size);
        }

        /// <summary>Shows "WAVE n CLEAR", with the planet's heal for it in smaller text under it if there is one.</summary>
        public void ShowClear(int wave, TMP_FontAsset font, float size, int heal = 0)
        {
            _showingClear = true;
            if (heal > 0) Show($"{ClearText(wave)}\n<size=70%>{HealText(heal)}</size>", HealHold, font, size);
            else Show(ClearText(wave), ClearHold, font, size);
        }

        public void Hide()
        {
            _t = float.MaxValue;
            _nextWave = 0;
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
            _nextWave = 0;
            Apply();
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>Moves the banner on by <paramref name="dt"/> seconds. Public so tests can drive it.</summary>
        public void Tick(float dt)
        {
            if (_t == float.MaxValue) return;
            _t += dt;
            if (_t > FadeIn + _hold + FadeOut)
            {
                _t = float.MaxValue;
                if (_nextWave > 0)
                {
                    ShowStart(_nextWave, _nextFont, _nextSize, _nextHint);
                    return;
                }
            }
            Apply();
        }

        private void Apply()
        {
            if (_group != null) _group.alpha = Alpha(_t, _hold);
            if (_text != null) _text.rectTransform.localScale = Vector3.one * Scale(_t == float.MaxValue ? FadeIn : _t);
        }
    }
}
