using UnityEngine;

namespace KngChak.Data
{
    /// <summary>
    /// The cards a run can draw, and the pick rules. One asset for now: Data/Upgrades/UpgradePool_Main.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradePool_", menuName = "Kng Chak/Upgrade Pool")]
    public class UpgradePool : ScriptableObject
    {
        [field: SerializeField] public UpgradeDefinition[] Upgrades { get; private set; } = new UpgradeDefinition[0];
        [field: SerializeField, Min(1)] public int CardsPerPick { get; private set; } = 3;
        [field: SerializeField] public int LastPickAfterWave { get; private set; } = 2;    // picks after waves 1 and 2; after wave 3 the Inferno starts straight away
        [field: SerializeField] public int EmptyPoolHeal { get; private set; } = 5;        // planet heal (%) instead of a pick when every card is maxed
    }
}
