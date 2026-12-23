using System;
using UnityEngine;

namespace KngChak.Data
{
    /// <summary>
    /// One stretch of a wave with its own pace, rocks and directions, e.g. a build-up, a burst or a lull.
    /// A wave plays its sections in order.
    /// </summary>
    [Serializable]
    public struct WaveSection
    {
        [field: SerializeField] public string Name { get; private set; } // only for whoever tunes the wave
        [field: SerializeField, Min(1)] public int Rocks { get; private set; }
        [field: SerializeField, Min(0.1f)] public float SpawnInterval { get; private set; } // seconds to the next spawn after each of its rocks
        [field: SerializeField] public bool KeepsGaps { get; private set; } // for a breather: the next rock never comes early, even with no rock left in flight
        [field: SerializeField, Min(0)] public int Sides { get; private set; } // how many sides its rocks come from, evenly spread around the planet and taking turns; 0: from anywhere
        [field: SerializeField] public RockWeight[] RockMix { get; private set; } // instead of the wave's own mix; empty: use the wave's

        /// <summary>The same section with other numbers, for a wave made while playing (endless).</summary>
        public WaveSection With(int rocks, float spawnInterval, RockWeight[] rockMix)
        {
            WaveSection section = this; // a struct, so this is a copy
            section.Rocks = rocks;
            section.SpawnInterval = spawnInterval;
            section.RockMix = rockMix;
            return section;
        }
    }
}
