using UnityEngine;

namespace KngChak.Data
{
    /// <summary>
    /// Everything one wave needs: how many rocks, which types and how often,
    /// how fast they spawn and how many can be in flight at once.
    /// RockSpawner plays it.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveDefinition", menuName = "Kng Chak/Wave Definition")]
    public class WaveDefinition : ScriptableObject
    {
        [field: SerializeField, Min(1)] public int WaveNumber { get; private set; } = 1;
        [field: SerializeField] public string Hint { get; private set; } = ""; // shown under the wave banner, e.g. when a rock type is new; empty: none

        [Header("Rocks")]
        [field: SerializeField, Min(1)] public int TotalRocks { get; private set; } = 12;
        [field: SerializeField] public RockWeight[] RockMix { get; private set; }

        [Header("Pacing")]
        [field: SerializeField, Min(0.1f)] public float SpawnInterval { get; private set; } = 2f; // seconds between spawns
        [field: SerializeField, Min(1)] public int MaxInFlight { get; private set; } = 4;

        /// <summary>
        /// Picks a rock type from RockMix by weight.
        /// Returns null when the mix is empty or every weight is 0.
        /// </summary>
        public RockTypeDefinition PickRockType()
        {
            if (RockMix == null) return null;

            float total = 0f;
            foreach (RockWeight entry in RockMix)
                if (entry.Type != null) total += entry.Weight;
            if (total <= 0f) return null;

            float roll = Random.Range(0f, total);
            foreach (RockWeight entry in RockMix)
            {
                if (entry.Type == null) continue;
                roll -= entry.Weight;
                if (roll < 0f) return entry.Type;
            }

            // roll landed exactly on total: return the last valid entry
            for (int i = RockMix.Length - 1; i >= 0; i--)
                if (RockMix[i].Type != null && RockMix[i].Weight > 0f) return RockMix[i].Type;
            return null;
        }
    }
}
