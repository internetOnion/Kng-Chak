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
        [field: SerializeField] public int Score { get; private set; }
        [field: SerializeField] public float PushMass { get; private set; }
        [field: SerializeField] public bool NeedsPrime { get; private set; }
        [field: SerializeField] public bool Clangs { get; private set; }   // spearing it unprimed bounces the ship hard and stuns it (iron)
        [field: SerializeField]
        public Color Tint { get; private set; } = Color.white;
        [field: SerializeField] public Sprite[] Sprites { get; private set; }

        [Header("Split when broken")]
        [field: SerializeField] public RockTypeDefinition SplitInto { get; private set; }   // empty: doesn't split
        [field: SerializeField, Min(0)] public int SplitCount { get; private set; }
        [field: SerializeField, Min(0f)] public float SplitSpeed { get; private set; }      // how fast the pieces fly apart at first
        [field: SerializeField, Min(0f)] public float SplitTime { get; private set; }       // seconds until they only fall
        [field: SerializeField, Min(0f)] public float SplitSafeTime { get; private set; }   // seconds before the ship can touch them
    }
}