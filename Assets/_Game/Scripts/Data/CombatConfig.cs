using UnityEngine;

namespace KngChak.Data
{
    [CreateAssetMenu(fileName = "CombatConfig", menuName = "Kng Chak/Combat Config")]
    public class CombatConfig : ScriptableObject
    {
        [Header("Ram")]
        [field: SerializeField] public int RamScore { get; private set; } = 1;              // score for a plain ram break
        [field: SerializeField] public float RamBumpStrength { get; private set; } = 12f;   // speed the ship bounces off a rock at
        [field: SerializeField] public float SpearWindow { get; private set; } = 0.6f;      // seconds the nose stays a spear after a boost starts
        [field: SerializeField] public float RockBumpSpeed { get; private set; } = 12f;     // speed the soft nose knocks a rock with PushMass 1 away at
        [field: SerializeField] public float RockBumpTime { get; private set; } = 0.25f;    // seconds until a knocked rock stops sliding

        [Header("Clang")]
        [field: SerializeField] public float ClangBumpStrength { get; private set; } = 20f; // speed the ship bounces off an unprimed iron at (harder than a plain bump)
        [field: SerializeField] public float ClangStunTime { get; private set; } = 0.6f;    // seconds the ship can't steer or boost after a clang

        [Header("Flame")]
        [field: SerializeField] public float FlameReachMin { get; private set; } = 5f;      // reach at the lowest throttle
        [field: SerializeField] public float FlameReachMax { get; private set; } = 10f;     // reach at full throttle
        [field: SerializeField] public float FlameBoostReach { get; private set; } = 12f;   // reach while boosting
        [field: SerializeField] public float FlameConeDeg { get; private set; } = 50f;      // full width of the push cone behind the ship
        [field: SerializeField] public float FlamePushSpeed { get; private set; } = 12f;    // speed a rock with PushMass 1 is pushed away at
        [field: SerializeField] public float PrimeDuration { get; private set; } = 6f;      // seconds a rock stays primed after the flame last touched it
    }
}
