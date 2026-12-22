using System;
using KngChak.Data;
using UnityEngine;

namespace KngChak.Sandbox
{
    /// <summary>The final art for one rock type.</summary>
    [Serializable]
    public class SandboxRockType
    {
        public RockTypeDefinition Type;
        public SandboxRockLook[] Looks;
        public Sprite Tail; // comet only
        public Color TailTint = Color.white;
        public float TailOffset; // from the rock's centre to the middle of the tail
    }
}
