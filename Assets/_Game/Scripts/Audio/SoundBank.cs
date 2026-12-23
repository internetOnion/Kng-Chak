using System;
using UnityEngine;
using UnityEngine.Audio;

namespace KngChak.Audio
{
    /// <summary>The game's sounds and music, and how loud each one is. GameSounds and GameMusic load it from Resources/SoundBank.</summary>
    [CreateAssetMenu(menuName = "Kng Chak/Sound Bank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class Sound
        {
            [field: SerializeField] public SoundId Id { get; private set; }
            [field: SerializeField] public AudioClip Clip { get; private set; }
            [field: SerializeField, Range(0f, 1f)] public float Volume { get; private set; } = 1f;
            [field: SerializeField, Range(0f, 0.3f)] public float PitchJitter { get; private set; } // random pitch change, so repeats don't sound copied
        }

        [field: SerializeField] public AudioMixer Mixer { get; private set; }
        [field: SerializeField] public AudioMixerGroup SfxGroup { get; private set; }
        [field: SerializeField] public Sound[] Sounds { get; private set; }

        [Header("Loops that follow the throttle")]
        [field: SerializeField] public AudioClip EngineLoop { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float EngineVolume { get; private set; } = 0.35f;
        [field: SerializeField] public AudioClip FlameLoop { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float FlameVolume { get; private set; } = 0.35f;

        [Header("Music")]
        [field: SerializeField] public AudioMixerGroup MusicGroup { get; private set; }
        [field: SerializeField] public AudioClip MenuMusic { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float MenuVolume { get; private set; } = 0.45f;
        [field: SerializeField] public AudioClip[] WaveLayers { get; private set; }   // played together; each wave adds the next one. All the same length
        [field: SerializeField, Range(0f, 1f)] public float WaveVolume { get; private set; } = 0.8f;
        [field: SerializeField] public AudioClip BossMusic { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float BossVolume { get; private set; } = 0.6f;

        /// <summary>The sound for <paramref name="id"/>, or null when the bank has none.</summary>
        public Sound Find(SoundId id) => Sounds == null ? null : Array.Find(Sounds, s => s.Id == id);
    }
}
