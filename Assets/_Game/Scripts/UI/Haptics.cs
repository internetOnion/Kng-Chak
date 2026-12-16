using KngChak.Data;
using KngChak.Flow;
using UnityEngine;

namespace KngChak.UI
{
    /// <summary>The moments that vibrate the phone.</summary>
    public enum HapticKind
    {
        Break = 0,
        Perfect = 1,
        Clang = 2,
        PlanetImpact = 3
    }

    /// <summary>One vibration: how long, and how hard (1–255, Android only).</summary>
    public readonly struct HapticPulse
    {
        public readonly int Milliseconds;
        public readonly int Amplitude;

        public HapticPulse(int milliseconds, int amplitude)
        {
            Milliseconds = milliseconds;
            Amplitude = amplitude;
        }
    }

    /// <summary>Whatever actually makes the phone vibrate. Swapped for a fake in tests.</summary>
    public interface IHapticBackend
    {
        void Vibrate(HapticPulse pulse, HapticKind kind);
    }

    /// <summary>
    /// Phone vibration for break, PERFECT, clang and planet impact.
    /// Listens to GameEvents by itself from the first scene on, so no scene needs a component.
    /// <see cref="Enabled"/> is the player's setting (saved); the settings screen (#93) shows the toggle.
    /// </summary>
    public static class Haptics
    {
        public const string PrefKey = "kc.haptics";
        public const float MinGap = 0.06f;   // seconds; a weaker pulse inside this gap is dropped, so a cluster doesn't buzz nonstop

        private static IHapticBackend s_backend;
        private static float s_lastTime = float.NegativeInfinity;
        private static int s_lastAmplitude;

        /// <summary>The pulse for each moment. Break is a tick; impact is the longest and hardest.</summary>
        public static HapticPulse PulseFor(HapticKind kind)
        {
            switch (kind)
            {
                case HapticKind.Perfect: return new HapticPulse(45, 255);
                case HapticKind.Clang: return new HapticPulse(30, 200);
                case HapticKind.PlanetImpact: return new HapticPulse(90, 255);
                default: return new HapticPulse(18, 90);
            }
        }

        /// <summary>The player's setting. On by default, saved between runs.</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Replace the platform backend (tests). Null puts the platform one back.</summary>
        public static IHapticBackend Backend
        {
            get => s_backend ??= CreatePlatformBackend();
            set
            {
                s_backend = value;
                s_lastTime = float.NegativeInfinity;
                s_lastAmplitude = 0;
            }
        }

        public static void Play(HapticKind kind) => Play(kind, Time.unscaledTime);

        /// <summary>Vibrates unless haptics are off, or a stronger-or-equal pulse played less than <see cref="MinGap"/> ago.</summary>
        /// <returns>True if it vibrated.</returns>
        public static bool Play(HapticKind kind, float now)
        {
            if (!Enabled) return false;
            var pulse = PulseFor(kind);
            if (now - s_lastTime < MinGap && pulse.Amplitude <= s_lastAmplitude) return false;
            s_lastTime = now;
            s_lastAmplitude = pulse.Amplitude;
            Backend.Vibrate(pulse, kind);
            return true;
        }

        // ── Game events ─────────────────────────────────────────────

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            Uninstall();   // play mode without a domain reload would subscribe twice
            GameEvents.OnRockBroken += HandleRockBroken;
            GameEvents.OnRockClanged += HandleClang;
            GameEvents.OnPlanetHit += HandlePlanetHit;
        }

        private static void Uninstall()
        {
            GameEvents.OnRockBroken -= HandleRockBroken;
            GameEvents.OnRockClanged -= HandleClang;
            GameEvents.OnPlanetHit -= HandlePlanetHit;
        }

        /// <summary>Which pulse a break gets.</summary>
        public static HapticKind KindForBreak(BreakKind kind) => kind == BreakKind.Perfect ? HapticKind.Perfect : HapticKind.Break;

        private static void HandleRockBroken(BreakKind kind, RockTypeDefinition type, Vector2 position) => Play(KindForBreak(kind));
        private static void HandleClang() => Play(HapticKind.Clang);
        private static void HandlePlanetHit(int damage) => Play(HapticKind.PlanetImpact);

        // ── Platforms ───────────────────────────────────────────────

        private static IHapticBackend CreatePlatformBackend()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidHaptics();
#elif UNITY_IOS && !UNITY_EDITOR
            return new IosHaptics();
#else
            return new NoHaptics();
#endif
        }

        private sealed class NoHaptics : IHapticBackend
        {
            public void Vibrate(HapticPulse pulse, HapticKind kind) { }
        }

#if UNITY_IOS && !UNITY_EDITOR
        // Unity's only iOS vibration is one long buzz, so only the big moments use it.
        // Short taps need a native UIImpactFeedbackGenerator plugin (later).
        private sealed class IosHaptics : IHapticBackend
        {
            public void Vibrate(HapticPulse pulse, HapticKind kind)
            {
                if (kind == HapticKind.Perfect || kind == HapticKind.PlanetImpact) Handheld.Vibrate();
            }
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        // Android's Vibrator service: a one-shot pulse with its own length and strength (API 26+), or just a length before that.
        private sealed class AndroidHaptics : IHapticBackend
        {
            private readonly AndroidJavaObject _vibrator;
            private readonly AndroidJavaClass _effect;
            private readonly bool _amplitude;

            public AndroidHaptics()
            {
                try
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (_vibrator != null && !_vibrator.Call<bool>("hasVibrator")) _vibrator = null;
                    using var version = new AndroidJavaClass("android.os.Build$VERSION");
                    if (_vibrator != null && version.GetStatic<int>("SDK_INT") >= 26)
                    {
                        _effect = new AndroidJavaClass("android.os.VibrationEffect");
                        _amplitude = _vibrator.Call<bool>("hasAmplitudeControl");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"Haptics: no Android vibrator ({e.Message}), using Handheld.Vibrate");
                    _vibrator = null;
                }
            }

            public void Vibrate(HapticPulse pulse, HapticKind kind)
            {
                if (_vibrator == null)
                {
                    // Also makes Unity add the VIBRATE permission to the Android manifest.
                    if (kind == HapticKind.Perfect || kind == HapticKind.PlanetImpact) Handheld.Vibrate();
                    return;
                }
                if (_effect != null)
                {
                    int amplitude = _amplitude ? Mathf.Clamp(pulse.Amplitude, 1, 255) : -1;   // -1 = DEFAULT_AMPLITUDE
                    using var effect = _effect.CallStatic<AndroidJavaObject>("createOneShot", (long)pulse.Milliseconds, amplitude);
                    _vibrator.Call("vibrate", effect);
                }
                else
                {
                    _vibrator.Call("vibrate", (long)pulse.Milliseconds);
                }
            }
        }
#endif
    }
}
