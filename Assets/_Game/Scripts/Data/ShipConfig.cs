using UnityEngine;

namespace KngChak.Data
{
    [CreateAssetMenu(fileName = "ShipConfig", menuName = "Kng Chak/Ship Config")]
    public class ShipConfig : ScriptableObject
    {
        [Header("Speed")]
        [field: SerializeField] public float MaxSpeed { get; private set; } = 22f;
        [field: SerializeField] public float Drag { get; private set; } = 0.45f;
        [field: SerializeField] public float ThrustAccel { get; private set; } = 32f; // speed gained per second while thrusting
        [field: SerializeField] public float Brake { get; private set; } = 2.6f; // like Drag, but while right click is held (touch: while the stick is let go)

        [Header("Steering")]
        [field: SerializeField] public float TurnRate { get; private set; } = 315f; // degrees per second
        [field: SerializeField] public float ThrustConeDeg { get; private set; } = 75f;
        [field: SerializeField] public float Grip { get; private set; } = 1.7f;

        [Header("Cursor")]
        [field: SerializeField] public float CursorDeadzone { get; private set; } = 2.5f;
        [field: SerializeField] public float CursorFullRange { get; private set; } = 12f;

        [Header("Touch stick")]
        [field: SerializeField] public float StickDeadzone { get; private set; } = 0.015f; // drags shorter than this don't steer, as a fraction of screen height
        [field: SerializeField] public float StickRadius { get; private set; } = 0.12f;    // drag this far for full throttle, as a fraction of screen height

        [Header("Boost")]
        [field: SerializeField] public float BoostSpeed { get; private set; } = 46f;
        [field: SerializeField] public float BoostDuration { get; private set; } = 0.45f;

        [Header("Fuel")]
        [field: SerializeField] public float FuelMax { get; private set; } = 100f;
        [field: SerializeField] public float BoostCost { get; private set; } = 30f;   // one "segment": the fuel one boost burst uses
        [field: SerializeField] public float FuelRegen { get; private set; } = 7f;    // fuel per second, refilled while not boosting
        [field: SerializeField] public float PrimedBreakFuel { get; private set; } = 30f; // fuel given back for breaking a primed rock: one boost's worth

        [Header("Orbit")]
        [field: SerializeField] public float OrbitSpeed { get; private set; } = 18f;          // speed along the track; reached at ThrustAccel
        [field: SerializeField] public float OrbitSettle { get; private set; } = 3.5f;        // how quickly the ship eases onto the track, higher = snappier
        [field: SerializeField] public float OrbitExitConeDeg { get; private set; } = 72f;    // steering within this angle of straight out leaves orbit
        [field: SerializeField] public float OrbitHoldDelay { get; private set; } = 3f;       // seconds after locking on until steering can't leave any more, only a boost
        [field: SerializeField] public float OrbitRelockDelay { get; private set; } = 0.5f;   // seconds after leaving before the ship can lock on again
        [field: SerializeField] public float OrbitRefuelMultiplier { get; private set; } = 4f; // fuel refills this many times faster in orbit

        [Header("Slingshot")]
        [field: SerializeField] public float SlingshotWindow { get; private set; } = 1.5f;    // seconds after locking on in which leaving launches a dive
        [field: SerializeField] public float SlingshotSpeed { get; private set; } = 42f;      // speed of the dive out of orbit; costs no fuel
        [field: SerializeField] public float SlingshotDuration { get; private set; } = 0.5f;  // seconds the dive lasts
        [field: SerializeField] public float SlingshotCooldown { get; private set; } = 3.5f;  // seconds from one launch until the next
    }
}
