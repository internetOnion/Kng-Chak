using UnityEngine;

namespace KngChak.Data
{
    /// <summary>Card colour and the draw rule: an offer prefers cards from families it doesn't have yet.</summary>
    public enum UpgradeFamily
    {
        Flame = 0,
        Spear = 1,
        Orbit = 2,
        General = 3,   // can come up next to any family
    }

    /// <summary>
    /// One upgrade card. Assets go in Data/Upgrades, named Upgrade_&lt;Name&gt;.
    /// A new card is just a new asset plus the stat it changes (see Docs/upgrade-cards-spec.md).
    /// </summary>
    [CreateAssetMenu(fileName = "Upgrade_", menuName = "Kng Chak/Upgrade")]
    public class UpgradeDefinition : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }             // card title, e.g. "Extra Tank"
        [field: SerializeField] public string Description { get; private set; }             // card effect line, e.g. "+1 boost of fuel"
        [field: SerializeField] public UpgradeFamily Family { get; private set; }
        [field: SerializeField] public Sprite Icon { get; private set; }
        [field: SerializeField, Range(1, 2)] public int MaxStacks { get; private set; } = 2; // 1 means "once"
        [field: SerializeField] public StatModifier[] Modifiers { get; private set; } = new StatModifier[0]; // applied once per stack
    }
}
