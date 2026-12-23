using System.Collections.Generic;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Ship;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KngChak.Audio
{
    /// <summary>
    /// Plays the sound effects (#87) from GameEvents, and the engine and flame from the ship's throttle.
    /// Sets the mixer volumes from Settings. It makes itself when the game starts, so no scene needs a component.
    /// </summary>
    public class GameSounds : MonoBehaviour
    {
        public const string BankPath = "SoundBank";      // in a Resources folder
        public const string SfxVolumeParam = "SfxVolume"; // exposed on the mixer
        public const string MusicVolumeParam = "MusicVolume";
        public const float MinGap = 0.05f;   // seconds; the same sound inside this gap is dropped, so a cluster isn't one loud bang
        public const int LowHp = 25;         // the alarm plays when the planet drops to this
        private const int Voices = 10;       // one-off sounds that can overlap
        private const float VictoryDelay = 1.2f; // seconds; lets the Inferno's explosion be heard first
        private const float LoopFade = 6f;   // how fast the loops follow the throttle, per second

        private SoundBank _bank;
        private AudioSource[] _voices;
        private int _nextVoice;
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();
        private AudioSource _engine;
        private AudioSource _flame;
        private ShipController _ship;
        private bool _wasBoosting;
        private int _hp = 100;
        private int _combo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var bank = Resources.Load<SoundBank>(BankPath);
            if (bank == null)
            {
                Debug.LogWarning("GameSounds: no SoundBank in Resources, so the game is silent");
                return;
            }
            var go = new GameObject("GameSounds");
            DontDestroyOnLoad(go);
            go.AddComponent<GameSounds>().Init(bank);
        }

        private void Init(SoundBank bank)
        {
            _bank = bank;
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) _voices[i] = MakeSource(null);
            _engine = MakeSource(bank.EngineLoop);
            _flame = MakeSource(bank.FlameLoop);
        }

        private void OnEnable()
        {
            GameEvents.OnRockBroken += HandleRockBroken;
            GameEvents.OnRockPrimed += HandleRockPrimed;
            GameEvents.OnRockClanged += HandleRockClanged;
            GameEvents.OnPlanetHit += HandlePlanetHit;
            GameEvents.OnPlanetHPChanged += HandlePlanetHP;
            GameEvents.OnComboChanged += HandleCombo;
            GameEvents.OnRunStarted += HandleRunStarted;
            GameEvents.OnWaveStarted += HandleWaveStarted;
            GameEvents.OnWaveCleared += HandleWaveCleared;
            GameEvents.OnAllWavesCleared += HandleAllWavesCleared;
            GameEvents.OnInfernoBeaten += HandleInfernoBeaten;
            GameEvents.OnGameOver += HandleGameOver;
            Settings.Changed += ApplyVolumes;
        }

        private void OnDisable()
        {
            GameEvents.OnRockBroken -= HandleRockBroken;
            GameEvents.OnRockPrimed -= HandleRockPrimed;
            GameEvents.OnRockClanged -= HandleRockClanged;
            GameEvents.OnPlanetHit -= HandlePlanetHit;
            GameEvents.OnPlanetHPChanged -= HandlePlanetHP;
            GameEvents.OnComboChanged -= HandleCombo;
            GameEvents.OnRunStarted -= HandleRunStarted;
            GameEvents.OnWaveStarted -= HandleWaveStarted;
            GameEvents.OnWaveCleared -= HandleWaveCleared;
            GameEvents.OnAllWavesCleared -= HandleAllWavesCleared;
            GameEvents.OnInfernoBeaten -= HandleInfernoBeaten;
            GameEvents.OnGameOver -= HandleGameOver;
            Settings.Changed -= ApplyVolumes;
        }

        // Not in Awake: Unity ignores AudioMixer.SetFloat until the first Start
        private void Start()
        {
            ApplyVolumes();
        }

        private void Update()
        {
            if (_ship == null) _ship = FindAnyObjectByType<ShipController>();

            bool playing = _ship != null && Time.timeScale > 0f; // time stands still on every menu
            float throttle = playing ? _ship.Throttle : 0f;
            bool boosting = playing && _ship.IsBoosting;
            if (boosting && !_wasBoosting) Play(_ship.IsSlingshotting ? SoundId.Slingshot : SoundId.Boost);
            if (playing) _wasBoosting = boosting; // a pause doesn't end the boost

            float push = boosting ? 1f : throttle;
            Follow(_engine, playing ? _bank.EngineVolume * Mathf.Lerp(0.35f, 1f, push) : 0f, Mathf.Lerp(0.85f, 1.35f, push));
            Follow(_flame, _bank.FlameVolume * push, boosting ? 1.25f : 1f);
        }

        // After the EventSystem has handled this frame's press, so the pressed button is the selected one
        private void LateUpdate()
        {
            if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame || EventSystem.current == null) return;
            GameObject pressed = EventSystem.current.currentSelectedGameObject;
            if (pressed != null && pressed.TryGetComponent(out Button button) && button.IsInteractable()) Play(SoundId.Click);
        }

        /// <summary>Plays a sound after <paramref name="delay"/> seconds, unless the same one started less than <see cref="MinGap"/> ago.</summary>
        public void Play(SoundId id, float delay = 0f)
        {
            SoundBank.Sound sound = _bank.Find(id);
            if (sound == null || sound.Clip == null) return;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out float last) && now - last < MinGap) return;
            _lastPlayed[id] = now;

            AudioSource voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Length;
            voice.clip = sound.Clip;
            voice.volume = sound.Volume;
            voice.pitch = 1f + Random.Range(-sound.PitchJitter, sound.PitchJitter);
            voice.PlayDelayed(delay);
        }

        /// <summary>The sound a broken rock makes.</summary>
        public static SoundId ForBreak(BreakKind kind, RockTypeDefinition type)
        {
            if (kind == BreakKind.Perfect) return SoundId.Perfect;
            return type != null && type.SplitInto != null ? SoundId.RockSplit : SoundId.RockBreak;
        }

        /// <summary>True when the planet has just dropped to low HP. Losing more after that doesn't count again.</summary>
        public static bool JustGotLow(int before, int now) => before > LowHp && now <= LowHp && now > 0;

        /// <summary>A 0–1 volume setting in decibels, as the mixer wants it.</summary>
        public static float ToDecibels(float volume) => volume <= 0.0001f ? -80f : 20f * Mathf.Log10(volume);

        private void HandleRockBroken(BreakKind kind, RockTypeDefinition type, Vector2 position) => Play(ForBreak(kind, type));
        private void HandleRockPrimed() => Play(SoundId.RockPrimed);
        private void HandleRockClanged() => Play(SoundId.Clang);
        private void HandlePlanetHit(int damage) => Play(SoundId.PlanetHit);
        private void HandleWaveStarted(int wave) => Play(SoundId.WaveStart);
        private void HandleInfernoBeaten()
        {
            Play(SoundId.InfernoExplode);
            Play(SoundId.Victory, VictoryDelay);
        }

        private void HandleGameOver() => Play(SoundId.GameOver);

        private void HandlePlanetHP(int hp)
        {
            if (JustGotLow(_hp, hp)) Play(SoundId.LowHp);
            _hp = hp;
        }

        private void HandleCombo(int count)
        {
            if (count > _combo && count > 1) Play(SoundId.ComboUp);  // the first break only starts a chain
            else if (count == 0 && _combo > 1) Play(SoundId.ComboLost);
            _combo = count;
        }

        private void HandleRunStarted()
        {
            _combo = 0;
            _wasBoosting = false;
        }

        private void HandleWaveCleared(int wave) => Play(SoundId.WaveClear);

        // Without the Inferno in the scene, clearing the last wave wins the run
        private void HandleAllWavesCleared()
        {
            if (!GameEvents.HasInferno) Play(SoundId.Victory);
        }

        private void ApplyVolumes()
        {
            if (_bank == null || _bank.Mixer == null) return;
            _bank.Mixer.SetFloat(SfxVolumeParam, ToDecibels(Settings.SfxVolume));
            _bank.Mixer.SetFloat(MusicVolumeParam, ToDecibels(Settings.MusicVolume));
        }

        private static void Follow(AudioSource loop, float volume, float pitch)
        {
            float step = LoopFade * Time.unscaledDeltaTime;
            loop.volume = Mathf.MoveTowards(loop.volume, volume, step);
            loop.pitch = Mathf.MoveTowards(loop.pitch, pitch, step);
        }

        private AudioSource MakeSource(AudioClip loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = _bank.SfxGroup;
            if (loop == null) return source;
            source.clip = loop;
            source.loop = true;
            source.volume = 0f;
            source.Play();
            return source;
        }
    }
}
