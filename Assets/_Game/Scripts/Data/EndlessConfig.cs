using UnityEngine;

namespace KngChak.Data
{
    /// <summary>
    /// How endless waves get harder. Each one is the base wave with more rocks, faster spawning and a tougher mix,
    /// one step further than the wave before it. WaveDirector asks for them after a win.
    /// </summary>
    [CreateAssetMenu(fileName = "EndlessConfig", menuName = "Kng Chak/Endless Config")]
    public class EndlessConfig : ScriptableObject
    {
        [field: SerializeField] public WaveDefinition BaseWave { get; private set; } // step 0; the first endless wave is step 1

        [Header("Added every wave")]
        [field: SerializeField, Min(0f)] public float RocksStep { get; private set; } = 0.1f;        // share of the base wave's rocks
        [field: SerializeField, Range(0.5f, 1f)] public float IntervalFactor { get; private set; } = 0.93f; // each wave's spawn intervals are this share of the last one's
        [field: SerializeField, Min(0)] public int InFlightStep { get; private set; } = 1;
        [field: SerializeField] public RockWeight[] MixStep { get; private set; } = new RockWeight[0]; // weight added to the types the wave or section already has

        [Header("Limits")]
        [field: SerializeField, Min(0.1f)] public float MinInterval { get; private set; } = 0.6f;    // seconds
        [field: SerializeField, Min(1)] public int MaxInFlight { get; private set; } = 24;
        [field: SerializeField, Min(0)] public int MaxMixSteps { get; private set; } = 10;           // the mix stops changing here, so plain rocks never vanish

        /// <summary>
        /// Makes endless wave <paramref name="step"/> (1 is the first), shown as wave <paramref name="waveNumber"/>.
        /// It isn't an asset: destroy it when it's done.
        /// </summary>
        public WaveDefinition MakeWave(int waveNumber, int step)
        {
            var sections = new WaveSection[BaseWave.Sections.Length];
            for (int i = 0; i < sections.Length; i++)
            {
                WaveSection from = BaseWave.Sections[i];
                int rocks = Mathf.RoundToInt(from.Rocks * (1f + RocksStep * step));
                // a section already faster than the limit keeps its own pace
                float interval = Mathf.Max(from.SpawnInterval * Mathf.Pow(IntervalFactor, step), Mathf.Min(MinInterval, from.SpawnInterval));
                sections[i] = from.With(rocks, interval, Tougher(from.RockMix, step));
            }
            int inFlight = Mathf.Max(BaseWave.MaxInFlight, Mathf.Min(BaseWave.MaxInFlight + InFlightStep * step, MaxInFlight));
            return WaveDefinition.Make(BaseWave, waveNumber, Tougher(BaseWave.RockMix, step), sections, inFlight);
        }

        // A copy of the mix with MixStep added once per step. A type it doesn't have stays out, so a lull stays a lull.
        private RockWeight[] Tougher(RockWeight[] mix, int step)
        {
            if (mix == null) return null;
            int times = Mathf.Min(step, MaxMixSteps);
            var tougher = new RockWeight[mix.Length];
            for (int i = 0; i < mix.Length; i++)
            {
                float weight = mix[i].Weight;
                foreach (RockWeight added in MixStep)
                    if (added.Type == mix[i].Type) weight += added.Weight * times;
                tougher[i] = new RockWeight(mix[i].Type, weight);
            }
            return tougher;
        }
    }
}
