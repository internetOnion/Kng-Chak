using System;
using UnityEngine;

namespace KngChak.Data
{
    /// <summary>The parts that go with one of a rock type's sprites: its crack glow and its break pieces.</summary>
    [Serializable]
    public class RockLook
    {
        [field: SerializeField] public Sprite Prime { get; private set; }           // the cracks in white, same canvas as the rock
        [field: SerializeField] public Sprite[] Pieces { get; private set; }        // empty: nothing flies off
        [field: SerializeField] public Vector2[] PieceOffsets { get; private set; } // one per piece, from the rock's centre, in units
    }
}
