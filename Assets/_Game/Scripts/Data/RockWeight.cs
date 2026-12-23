using System;
using UnityEngine;

namespace KngChak.Data
{
    /// <summary>
    /// One entry in a wave's rock mix: a rock type and how often it is picked.
    /// A weight of 2 is picked twice as often as a weight of 1.
    /// </summary>
    [Serializable]
    public struct RockWeight
    {
        [field: SerializeField] public RockTypeDefinition Type { get; private set; }
        [field: SerializeField, Min(0f)] public float Weight { get; private set; }

        public RockWeight(RockTypeDefinition type, float weight)
        {
            Type = type;
            Weight = weight;
        }
    }
}
