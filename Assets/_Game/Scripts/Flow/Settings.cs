using System;
using UnityEngine;

namespace KngChak.Flow
{
    /// <summary>
    /// The player's settings, saved on the device and kept between runs: music and SFX volume, haptics, aim assist.
    /// Systems read them and listen to <see cref="Changed"/> to apply a change straight away:
    /// the audio mixer (#87) for the volumes, Haptics (#89) for haptics, and the spear's aim assist (#66).
    /// </summary>
    public static class Settings
    {
        /// <summary>Prefix for the saved keys. Tests change it so they never touch the player's save.</summary>
        public static string KeyPrefix = "kc.";

        public const float DefaultVolume = 0.8f;
        public const float VolumeStep = 0.1f;

        // Haptics (#89) reads "kc.haptics" itself, so this key must stay the same.
        private static string MusicKey => KeyPrefix + "musicVolume";
        private static string SfxKey => KeyPrefix + "sfxVolume";
        private static string HapticsKey => KeyPrefix + "haptics";
        private static string AimAssistKey => KeyPrefix + "aimAssist";

        /// <summary>Raised after any setting changes.</summary>
        public static event Action Changed;

        /// <summary>Music volume, 0–1.</summary>
        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, DefaultVolume));
            set => SetFloat(MusicKey, value);
        }

        /// <summary>Sound effects volume, 0–1.</summary>
        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, DefaultVolume));
            set => SetFloat(SfxKey, value);
        }

        /// <summary>Phone vibration. On by default.</summary>
        public static bool Haptics
        {
            get => PlayerPrefs.GetInt(HapticsKey, 1) == 1;
            set => SetInt(HapticsKey, value ? 1 : 0);
        }

        /// <summary>The spear's aim assist (#66). On by default.</summary>
        public static bool AimAssist
        {
            get => PlayerPrefs.GetInt(AimAssistKey, 1) == 1;
            set => SetInt(AimAssistKey, value ? 1 : 0);
        }

        /// <summary>A volume one step up or down, kept to whole steps between 0 and 1.</summary>
        public static float Step(float volume, int direction) =>
            Mathf.Clamp01(Mathf.Round(volume / VolumeStep + direction) * VolumeStep);

        /// <summary>Back to the defaults. For tests and a future "reset" button.</summary>
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(MusicKey);
            PlayerPrefs.DeleteKey(SfxKey);
            PlayerPrefs.DeleteKey(HapticsKey);
            PlayerPrefs.DeleteKey(AimAssistKey);
            Changed?.Invoke();
        }

        private static void SetFloat(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static void SetInt(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
