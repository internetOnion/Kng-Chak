using UnityEngine;

namespace KngChak.Data
{
    /// <summary>
    /// Tuning for the Inferno boss: how fast each phase falls, what it sheds, its plates and core, and its sprites.
    /// </summary>
    [CreateAssetMenu(fileName = "InfernoConfig", menuName = "Kng Chak/Inferno Config")]
    public class InfernoConfig : ScriptableObject
    {
        [Header("Descent: seconds to reach the planet if ignored, from where the phase starts")]
        [field: SerializeField, Min(1f)] public float ArmourSeconds { get; private set; } = 90f;
        [field: SerializeField, Min(1f)] public float BurnOffSeconds { get; private set; } = 60f;
        [field: SerializeField, Min(1f)] public float CoreSeconds { get; private set; } = 40f;

        [Header("Impact")]
        [field: SerializeField, Min(0f)] public float BodyRadius { get; private set; } = 8f; // it hits when this touches the planet
        [field: SerializeField, Min(0)] public int ImpactDamage { get; private set; } = 40;  // percent of the planet's HP
        [field: SerializeField, Min(0.1f)] public float BounceSeconds { get; private set; } = 2f; // from the planet back to the arena edge

        [Header("Armour")]
        [field: SerializeField] public RockTypeDefinition Plate { get; private set; }  // one sprite per plate
        [field: SerializeField] public Vector2[] PlateOffsets { get; private set; } = new Vector2[0]; // from the boss's middle, in the order of the plate's sprites

        [Header("Burn-off")]
        [field: SerializeField, Min(1)] public int BurnOffPlates { get; private set; } = 3; // starts once only this many plates are left
        [field: SerializeField, Min(0.1f)] public float ShedInterval { get; private set; } = 4f; // seconds between the rocks it sheds
        [field: SerializeField, Range(0f, 360f)] public float ShedArcDeg { get; private set; } = 120f; // they leave from this much of its outline, centred on the side that faces the planet
        [field: SerializeField] public RockTypeDefinition[] ShedTypes { get; private set; } = new RockTypeDefinition[0]; // each equally likely

        [Header("Core")]
        [field: SerializeField] public RockTypeDefinition Core { get; private set; }   // one sprite per PERFECT it takes
        [field: SerializeField, Min(0f)] public float CoreDistance { get; private set; } = 24f; // from the planet's centre when the core opens; the orbit flare reaches about 24.6
        [field: SerializeField, Min(0.1f)] public float CoreMoveSeconds { get; private set; } = 2f; // to get there
        [field: SerializeField, Min(0f)] public float CoreSafeSeconds { get; private set; } = 1f; // after a crack nothing touches the core for this long; longer than the spear window, so one dive can't crack it twice

        [Header("Art")]
        [field: SerializeField] public Sprite[] Bodies { get; private set; } = new Sprite[0]; // one per phase
        [field: SerializeField] public Sprite[] Fire { get; private set; } = new Sprite[0];   // a loop
        [field: SerializeField, Min(0f)] public float FireFps { get; private set; } = 11f;
    }
}
