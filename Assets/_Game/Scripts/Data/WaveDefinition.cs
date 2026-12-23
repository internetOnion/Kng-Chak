using UnityEngine;

namespace KngChak.Data
{
    /// <summary>
    /// Everything one wave needs: which rock types and how often, how many rocks and how fast
    /// they spawn in each of its sections, how many can be in flight at once, and the heal for clearing it.
    /// RockSpawner plays it.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveDefinition", menuName = "Kng Chak/Wave Definition")]
    public class WaveDefinition : ScriptableObject
    {
        [field: SerializeField, Min(1)] public int WaveNumber { get; private set; } = 1;
        [field: SerializeField] public string Hint { get; private set; } = ""; // shown under the wave banner, e.g. when a rock type is new; empty: none

        [Header("Rocks")]
        [field: SerializeField] public RockTypeDefinition[] Openers { get; private set; } = new RockTypeDefinition[0]; // the first rocks, in this order, e.g. the new type the hint is about; the rest come from RockMix
        [field: SerializeField] public RockWeight[] RockMix { get; private set; } // for every section without a mix of its own

        [Header("Pacing")]
        [field: SerializeField] public WaveSection[] Sections { get; private set; } = new WaveSection[0]; // played in order
        [field: SerializeField, Min(1)] public int MaxInFlight { get; private set; } = 4; // too low and it flattens the bursts: spawning waits for room
        [field: SerializeField, Min(0f)] public float EmptyInterval { get; private set; } = 1f; // with no rock left in flight the next one comes this soon, so a fast player isn't kept waiting
        [field: SerializeField, Range(0f, 360f)] public float SideWidthDeg { get; private set; } = 70f; // how wide each side is, for sections with Sides

        [Header("Bonus rock")]
        [field: SerializeField] public RockTypeDefinition BonusRock { get; private set; } // an extra rock on top of TotalRocks, at most one per wave (golden); empty: none
        [field: SerializeField, Range(0f, 1f)] public float BonusChance { get; private set; } // how likely the wave has it

        [Header("Reward")]
        [field: SerializeField, Min(0)] public int ClearHeal { get; private set; } // planet heal for clearing the wave, in percent; past full HP it builds the shield

        /// <summary>
        /// Makes a new wave out of <paramref name="source"/> with other numbers, for a wave made while playing (endless).
        /// It has no hint, no openers and no heal. It isn't an asset: whoever makes it destroys it.
        /// </summary>
        public static WaveDefinition Make(WaveDefinition source, int waveNumber, RockWeight[] rockMix, WaveSection[] sections, int maxInFlight)
        {
            var wave = CreateInstance<WaveDefinition>();
            wave.name = $"Wave {waveNumber}";
            wave.WaveNumber = waveNumber;
            wave.RockMix = rockMix;
            wave.Sections = sections;
            wave.MaxInFlight = maxInFlight;
            wave.EmptyInterval = source.EmptyInterval;
            wave.SideWidthDeg = source.SideWidthDeg;
            return wave;
        }

        /// <summary>How many rocks the wave spawns: every section's rocks, openers included. Cluster pieces aren't counted.</summary>
        public int TotalRocks
        {
            get
            {
                int total = 0;
                foreach (WaveSection section in Sections) total += section.Rocks;
                return total;
            }
        }

        /// <summary>
        /// The section that rock <paramref name="index"/> (0 is the first) belongs to, and its place in there.
        /// Past the last rock it's an empty section.
        /// </summary>
        public WaveSection SectionOf(int index, out int place)
        {
            place = index;
            foreach (WaveSection section in Sections)
            {
                if (place < section.Rocks) return section;
                place -= section.Rocks;
            }
            return default;
        }

        /// <summary>Seconds from spawning rock <paramref name="index"/> (0 is the first) to the next one.</summary>
        public float IntervalAfter(int index) => SectionOf(index, out _).SpawnInterval;

        /// <summary>Most seconds left until the next spawn after rock <paramref name="index"/> once no rock is in flight.</summary>
        public float EmptyIntervalAfter(int index)
        {
            WaveSection section = SectionOf(index, out _);
            return section.KeepsGaps ? section.SpawnInterval : Mathf.Min(section.SpawnInterval, EmptyInterval);
        }

        /// <summary>The type of rock <paramref name="index"/> (0 is the first): the openers in order, then random picks from its section's mix.</summary>
        public RockTypeDefinition TypeFor(int index)
        {
            if (index < Openers.Length && Openers[index] != null) return Openers[index];
            RockWeight[] sectionMix = SectionOf(index, out _).RockMix;
            return Pick(sectionMix != null && sectionMix.Length > 0 ? sectionMix : RockMix);
        }

        /// <summary>
        /// Rolls for the bonus rock: the index of the rock it comes together with, or -1 for none this time.
        /// Never the first rock, which may be the new type the hint is about.
        /// </summary>
        public int RollBonusIndex()
        {
            if (BonusRock == null || TotalRocks < 2 || Random.value >= BonusChance) return -1;
            return Random.Range(1, TotalRocks);
        }

        // Picks a rock type by weight. Null when the mix is empty or every weight is 0.
        private static RockTypeDefinition Pick(RockWeight[] mix)
        {
            if (mix == null) return null;

            float total = 0f;
            foreach (RockWeight entry in mix)
                if (entry.Type != null) total += entry.Weight;
            if (total <= 0f) return null;

            float roll = Random.Range(0f, total);
            foreach (RockWeight entry in mix)
            {
                if (entry.Type == null) continue;
                roll -= entry.Weight;
                if (roll < 0f) return entry.Type;
            }

            // roll landed exactly on total: return the last valid entry
            for (int i = mix.Length - 1; i >= 0; i--)
                if (mix[i].Type != null && mix[i].Weight > 0f) return mix[i].Type;
            return null;
        }
    }
}
