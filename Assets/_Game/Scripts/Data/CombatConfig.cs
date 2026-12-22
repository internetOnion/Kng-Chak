using KngChak.Flow;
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

        [Header("Aim assist")]
        [field: SerializeField] public float AimAssistConeDeg { get; private set; } = 30f;  // full width of the cone in front of the nose that the assist looks in
        [field: SerializeField] public float AimAssistRange { get; private set; } = 10f;    // farthest rock the assist turns toward
        [field: SerializeField] public float AimAssistTurnRate { get; private set; } = 120f; // degrees per second; below the ship's TurnRate, so it stays gentle
        [field: SerializeField] public float AimAssistMaxBendDeg { get; private set; } = 20f; // most the assist can turn the nose away from the direction the player holds

        [Header("Combo breaks")]
        [field: SerializeField] public int PushBreakScore { get; private set; } = 3;        // score for breaking a primed rock
        [field: SerializeField] public int DiveBreakScore { get; private set; } = 3;        // score for a break during a slingshot dive
        [field: SerializeField] public int PerfectScore { get; private set; } = 6;          // score for a primed rock broken by a slingshot
        [field: SerializeField] public int PushBreakHeal { get; private set; } = 3;         // planet heal in percent; a plain ram heals nothing
        [field: SerializeField] public int DiveBreakHeal { get; private set; } = 2;         // planet heal in percent
        // shortcut: PERFECT heal comes straight from here; read it from the run values once #76 lands (Firebreak adds 2%)
        [field: SerializeField] public int PerfectHeal { get; private set; } = 6;           // planet heal in percent
        [field: SerializeField] public float ComboWindow { get; private set; } = 6f;        // seconds without a combo break until the combo chain resets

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

        [Header("Orbit flare")]
        [field: SerializeField] public float FlareConeDeg { get; private set; } = 100f;     // full width of the fan that opens away from the planet while in orbit
        [field: SerializeField] public float FlareTiltDeg { get; private set; } = 30f;      // how far the fan leans toward the way the ship circles, so rocks are caught early enough to aim a dive at them
        [field: SerializeField] public float FlareReach { get; private set; } = 12f;        // how far the fan reaches from the ship
        [field: SerializeField] public float FlareHangTime { get; private set; } = 2f;      // seconds a rock hangs still after the fan last touched it; keep it well under one lap (about 4.4 s), or circling holds rocks up forever

        /// <summary>Score for breaking a rock this way.</summary>
        public int ScoreFor(BreakKind kind) => kind switch
        {
            BreakKind.PushBreak => PushBreakScore,
            BreakKind.DiveBreak => DiveBreakScore,
            BreakKind.Perfect => PerfectScore,
            _ => RamScore
        };

        /// <summary>Planet heal, in percent of max HP, for breaking a rock this way. A plain ram heals nothing.</summary>
        public int HealFor(BreakKind kind) => kind switch
        {
            BreakKind.PushBreak => PushBreakHeal,
            BreakKind.DiveBreak => DiveBreakHeal,
            BreakKind.Perfect => PerfectHeal,
            _ => 0
        };
    }
}
