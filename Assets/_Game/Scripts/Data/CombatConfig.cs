using UnityEngine;

namespace KngChak.Data
{
    [CreateAssetMenu(fileName = "CombatConfig", menuName = "Kng Chak/Combat Config")]
    public class CombatConfig : ScriptableObject
    {
        [Header("Ram")]
        [field: SerializeField] public int RamScore { get; private set; } = 1;              // score for a plain ram break
        [field: SerializeField] public float RamBumpStrength { get; private set; } = 12f;   // speed added when a rock hits the ship's back half
    }
}
