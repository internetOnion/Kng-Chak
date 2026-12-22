using System;
using UnityEngine;

namespace KngChak.Sandbox
{
    /// <summary>One variant of a rock's final art (#83): the rock, its crack glow and its break pieces.</summary>
    [Serializable]
    public class SandboxRockLook
    {
        public Sprite Body;
        public Sprite Prime;
        public Sprite[] Pieces;
        public Vector2[] PieceOffsets; // from the rock's centre, in units
    }
}
