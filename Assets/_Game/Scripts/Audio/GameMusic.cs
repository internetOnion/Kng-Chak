using KngChak.Flow;
using UnityEngine;

namespace KngChak.Audio
{
    /// <summary>
    /// Plays the music (#88): a calm loop on the menus, wave music that gains a layer in waves 2 and 3, and the
    /// Inferno's theme. Endless waves keep every layer. It makes itself when the game starts, so no scene needs a component.
    /// </summary>
    public class GameMusic : MonoBehaviour
    {
        public enum Track { Menu, Waves, Boss }

        private const float FadeSeconds = 1.5f;     // from silent to full
        private const float PausedVolume = 0.4f;    // share of the volume left while the pause menu is open
        private const float ResultsDelay = 4f;      // the victory or game over sound plays alone first
        private const double StartDelay = 0.1;      // the layers are scheduled together, so they stay in step

        private SoundBank _bank;
        private AudioSource _menu;
        private AudioSource _boss;
        private AudioSource[] _layers;
        private GameFlow _flow;
        private int _wave = 1;
        private float _menuAt; // unscaled time the menu loop may start

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var bank = Resources.Load<SoundBank>(GameSounds.BankPath);
            if (bank == null) return; // GameSounds already warned
            var go = new GameObject("GameMusic");
            DontDestroyOnLoad(go);
            go.AddComponent<GameMusic>().Init(bank);
        }

        private void Init(SoundBank bank)
        {
            _bank = bank;
            _menu = MakeSource(bank.MenuMusic);
            _boss = MakeSource(bank.BossMusic);
            _layers = new AudioSource[bank.WaveLayers.Length];
            for (int i = 0; i < _layers.Length; i++) _layers[i] = MakeSource(bank.WaveLayers[i]);
        }

        private void OnEnable()
        {
            GameEvents.OnRunStarted += HandleRunStarted;
            GameEvents.OnWaveStarted += HandleWaveStarted;
            GameEvents.OnGameOver += HandleRunEnded;
            GameEvents.OnAllWavesCleared += HandleRunEnded;
            GameEvents.OnInfernoBeaten += HandleRunEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnRunStarted -= HandleRunStarted;
            GameEvents.OnWaveStarted -= HandleWaveStarted;
            GameEvents.OnGameOver -= HandleRunEnded;
            GameEvents.OnAllWavesCleared -= HandleRunEnded;
            GameEvents.OnInfernoBeaten -= HandleRunEnded;
        }

        private void Update()
        {
            if (_flow == null)
            {
                _flow = FindAnyObjectByType<GameFlow>();
                if (_flow == null) return; // a test scene without a game: stay quiet
            }

            Track track = TrackFor(_flow.Current, _flow.InfernoActive);
            float duck = _flow.Current == GameFlow.State.Paused ? PausedVolume : 1f;

            Fade(_menu, track == Track.Menu && Time.unscaledTime >= _menuAt ? _bank.MenuVolume : 0f);
            Fade(_boss, track == Track.Boss ? _bank.BossVolume * duck : 0f);

            if (track == Track.Waves && _layers.Length > 0 && !_layers[0].isPlaying)
            {
                double start = AudioSettings.dspTime + StartDelay;
                foreach (AudioSource layer in _layers) layer.PlayScheduled(start);
            }
            // a silent layer keeps playing, so it comes in on the beat
            for (int i = 0; i < _layers.Length; i++)
                Move(_layers[i], track == Track.Waves && LayerIsOn(i, _wave) ? _bank.WaveVolume * duck : 0f);
            if (track != Track.Waves && AllSilent(_layers))
                foreach (AudioSource layer in _layers) layer.Stop();
        }

        /// <summary>The music for a moment in the game.</summary>
        public static Track TrackFor(GameFlow.State state, bool infernoActive)
        {
            switch (state)
            {
                case GameFlow.State.Playing:
                case GameFlow.State.Paused:
                case GameFlow.State.UpgradePick:
                    return infernoActive ? Track.Boss : Track.Waves;
                default:
                    return Track.Menu;
            }
        }

        /// <summary>Wave 1 plays the first layer, and each wave after it adds one until all are on.</summary>
        public static bool LayerIsOn(int layer, int wave) => layer < Mathf.Max(1, wave);

        private void HandleRunStarted() => _wave = 1;
        private void HandleWaveStarted(int wave) => _wave = wave;
        private void HandleRunEnded() => _menuAt = Time.unscaledTime + ResultsDelay;

        // Starts from the top when it's wanted again, and stops once it has faded out
        private static void Fade(AudioSource source, float volume)
        {
            if (volume > 0f && !source.isPlaying) source.Play();
            Move(source, volume);
            if (volume <= 0f && source.volume <= 0f && source.isPlaying) source.Stop();
        }

        private static void Move(AudioSource source, float volume)
        {
            source.volume = Mathf.MoveTowards(source.volume, volume, Time.unscaledDeltaTime / FadeSeconds);
        }

        private static bool AllSilent(AudioSource[] sources)
        {
            foreach (AudioSource source in sources) if (source.volume > 0f) return false;
            return true;
        }

        private AudioSource MakeSource(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = _bank.MusicGroup;
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            return source;
        }
    }
}
