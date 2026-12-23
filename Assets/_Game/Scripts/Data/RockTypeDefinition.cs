using UnityEngine;

namespace KngChak.Data
{
    [CreateAssetMenu(menuName = "Kng Chak/Rock Type")]
    public class RockTypeDefinition : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public float Size { get; private set; }   // radius in world units (the prototype's "size")
        [field: SerializeField] public float FallSpeed { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float PrimedSpeedFactor { get; private set; } = 1f;   // fall speed while primed, as a share of FallSpeed (1: no slowdown)
        [field: SerializeField] public int DamagePercent { get; private set; }
        [field: SerializeField] public int Score { get; private set; }   // points for a plain ram; combo breaks multiply it (see CombatConfig.ScoreFor)
        [field: SerializeField] public float PushMass { get; private set; }
        [field: SerializeField] public bool NeedsPrime { get; private set; }
        [field: SerializeField] public bool Clangs { get; private set; }   // spearing it unprimed stuns the ship (iron)
        [field: SerializeField] public bool PerfectOnly { get; private set; }   // only a PERFECT breaks it: primed, then hit by a slingshot
        [field: SerializeField, Min(0)] public int BreakHeal { get; private set; }   // planet heal for breaking it, in percent, instead of the break kind's own heal; 0: use the kind's (see CombatConfig.HealFor)
        [field: SerializeField]
        public Color Tint { get; private set; } = Color.white;   // the type's colour on the radar, and on a placeholder sprite
        [field: SerializeField] public Sprite[] Sprites { get; private set; }

        [Header("Split when broken")]
        [field: SerializeField] public RockTypeDefinition SplitInto { get; private set; }   // empty: doesn't split
        [field: SerializeField, Min(0)] public int SplitCount { get; private set; }
        [field: SerializeField, Min(0f)] public float SplitSpeed { get; private set; }      // how fast the pieces fly apart at first
        [field: SerializeField, Min(0f)] public float SplitTime { get; private set; }       // seconds until they only fall
        [field: SerializeField, Min(0f)] public float SplitSafeTime { get; private set; }   // seconds before the ship can touch them

        [Header("Art")]
        [field: SerializeField] public RockLook[] Looks { get; private set; }   // one per sprite in Sprites, in the same order
        [field: SerializeField] public Sprite Tail { get; private set; }        // empty: no tail. Points up
        [field: SerializeField] public Color TailTint { get; private set; } = Color.white;
        [field: SerializeField] public float TailOffset { get; private set; }   // from the rock's centre to the middle of the tail, in units

        /// <summary>What to colour the rock's sprites. The final art has its own colours, so only placeholders take the Tint.</summary>
        public Color SpriteColor => Looks != null && Looks.Length > 0 ? Color.white : Tint;

        /// <summary>The crack glow and break pieces that go with <paramref name="sprite"/>, or null when it has none.</summary>
        public RockLook LookFor(Sprite sprite)
        {
            if (sprite == null || Sprites == null || Looks == null) return null;
            int i = System.Array.IndexOf(Sprites, sprite);
            return i >= 0 && i < Looks.Length ? Looks[i] : null;
        }
    }
}