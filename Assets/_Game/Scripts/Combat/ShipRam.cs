using System.Collections.Generic;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using KngChak.Ship;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Lives on the Ship. Boosting snaps the soft nose into a spear for a short time.
    /// Only a front hit with the spear out breaks a rock; on every other touch the ship flies on and blinks.
    /// </summary>
    [DefaultExecutionOrder(1)] // after ShipController, so the spear is out on the same frame the boost starts
    [RequireComponent(typeof(ShipController))]
    public class ShipRam : MonoBehaviour
    {
        [SerializeField] private CombatConfig _config;

        private ShipController _ship;
        private ComboChain _combo; // on the same ship; without one every break scores as if there were no chain
        private RockSpawner _spawner; // the rocks the aim assist can turn toward
        // shortcut: the window comes straight from CombatConfig; read it from the run values once #76 lands (Tempered Tip)
        private float _spearTimeLeft; // counts down while the spear is out
        private bool _spearFromDive;  // the spear came out for a slingshot dive, not a boost; it outlasts the dive a little
        private bool _wasBoosting;

        /// <summary>True while the nose is a spear: from the start of a boost until the spear window ends.</summary>
        public bool IsSpearOut => _spearTimeLeft > 0f;

        private void Awake()
        {
            _ship = GetComponent<ShipController>();
            _spawner = FindFirstObjectByType<RockSpawner>();
        }

        private void OnEnable()
        {
            GameEvents.OnRunStarted += ResetForRun;
        }

        private void OnDisable()
        {
            GameEvents.OnRunStarted -= ResetForRun;
        }

        private void Update()
        {
            TickSpear(Time.deltaTime);
            if (_spawner != null) AssistAim(_spawner.ActiveRocks, Time.deltaTime);
        }

        /// <summary>
        /// Light aim assist: while the spear is out, turns the nose toward the nearest rock inside a small cone
        /// in front of it, at most AimAssistTurnRate degrees per second. The boost follows the nose, so the ram
        /// bends toward the rock. While the player holds a direction, the nose stays within AimAssistMaxBendDeg of it.
        /// Skips rocks the spear can't break yet. Off when the player turns Aim Assist off in the settings.
        /// </summary>
        public void AssistAim(IReadOnlyList<Rock> rocks, float dt)
        {
            FindShip();
            float bend = _ship.AimBend;
            _ship.AimBend = 0f; // back to the raw aim unless a rock is found below
            if (!IsSpearOut || !Settings.AimAssist) return;

            float halfCone = _config.AimAssistConeDeg * 0.5f;
            float nearest = _config.AimAssistRange;
            Vector2 target = Vector2.zero;
            foreach (Rock rock in rocks)
            {
                if (rock == null || rock.IsBroken || Resists(rock)) continue;
                Vector2 toRock = rock.transform.position - transform.position;
                float distance = toRock.magnitude;
                if (distance > nearest || Mathf.Abs(Vector2.SignedAngle(_ship.Facing, toRock)) > halfCone) continue;
                nearest = distance;
                target = toRock;
            }
            if (target == Vector2.zero) return;

            float maxStep = _config.AimAssistTurnRate * dt;
            if (_ship.HeldDirection != Vector2.zero)
            {
                // ShipController turns the nose back to the held direction every frame, so bend that direction instead
                float maxBend = _config.AimAssistMaxBendDeg;
                float wantBend = Mathf.Clamp(Vector2.SignedAngle(_ship.HeldDirection, target), -maxBend, maxBend);
                _ship.AimBend = Mathf.MoveTowards(bend, wantBend, maxStep);
                return;
            }

            float turn = Vector2.SignedAngle(_ship.Facing, target);
            transform.Rotate(0f, 0f, Mathf.Clamp(turn, -maxStep, maxStep));
        }

        /// <summary>Puts the spear out when a boost starts, otherwise counts its window down by <paramref name="dt"/> seconds.</summary>
        public void TickSpear(float dt)
        {
            FindShip();
            if (_ship.IsBoosting && !_wasBoosting)
            {
                _spearTimeLeft = _config.SpearWindow;
                _spearFromDive = _ship.IsSlingshotting;
            }
            else _spearTimeLeft -= dt;
            _wasBoosting = _ship.IsBoosting;
        }

        // A new run starts with the soft nose, even if the last one ended with the spear out. Called on GameEvents.RunStarted.
        private void ResetForRun()
        {
            _spearTimeLeft = 0f;
            _wasBoosting = false;
        }

        // The ship's trigger touched something: ram it if it's a rock.
        private void OnTriggerEnter2D(Collider2D other)
        {
            var rock = other.GetComponentInParent<Rock>();
            if (rock != null) Ram(rock);
        }

        // The ship flies through rocks it doesn't break, so the spear can come out while it's still on one: break that too.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (!IsSpearOut) return;
            var rock = other.GetComponentInParent<Rock>();
            if (rock != null && CanBreak(rock)) Ram(rock);
        }

        /// <summary>
        /// Resolves the ship touching <paramref name="rock"/>: a rock in the front half
        /// (within 90° of the nose) breaks if the spear is out; otherwise the ship flies on through it and blinks.
        /// The soft nose also knocks the rock away. A rock that needs priming and isn't primed yet
        /// never breaks; spearing an unprimed iron clangs, which stuns the ship for a moment.
        /// A PerfectOnly rock (golden) also needs the spear to come from a slingshot dive.
        /// While the ship blinks, only the spear does anything.
        /// </summary>
        public void Ram(Rock rock)
        {
            if (rock.IsBroken) return;
            FindShip();

            if (CanBreak(rock))
            {
                BreakKind kind = _spearFromDive
                    ? (rock.IsPrimed ? BreakKind.Perfect : BreakKind.DiveBreak)
                    : (rock.IsPrimed ? BreakKind.PushBreak : BreakKind.Ram);
                rock.Break(kind); // the chain hears this first, so the score below already counts this break
                int rockScore = rock.RockType != null ? rock.RockType.Score : 0;
                GameEvents.ScoreAdded(_config.ScoreFor(rockScore, kind, _combo != null ? _combo.Count : 0));
                GameEvents.PlanetHealRequested(HealFor(rock.RockType, kind));
                return;
            }

            // back hit, soft nose, or a rock this spear can't break yet: fly on through it
            bool front = InFront(rock);
            bool cold = !rock.IsPrimed; // a heated PerfectOnly rock survives a boost too, but it isn't too cold
            bool clang = front && IsSpearOut && cold && rock.RockType != null && rock.RockType.Clangs;
            if (front && IsSpearOut && cold) GameEvents.RockTooCold(rock.transform.position);
            // still blinking from the last hit: without this the ship would nudge the same rock along
            if (_ship.IsBlinking && !clang) return;
            _ship.Blink(_config.HitBlinkTime);

            if (clang)
            {
                _spearTimeLeft = 0f; // the clang blunts the spear, so the stunned ship can't break a rock while it drifts
                _ship.Stun(_config.ClangStunTime);
                GameEvents.RockClanged();
            }

            if (front && !IsSpearOut && !clang) KnockAway(rock);
        }

        // Only the spear breaks a rock, and only one in front that doesn't resist it
        private bool CanBreak(Rock rock) => IsSpearOut && InFront(rock) && !Resists(rock);

        // In the front half: within 90° of the nose
        private bool InFront(Rock rock) =>
            Vector2.Dot(_ship.Facing, rock.transform.position - transform.position) >= 0f;

        // A rock the spear can't break as things are: it must be primed first, or only a PERFECT breaks it
        private bool Resists(Rock rock)
        {
            RockTypeDefinition type = rock.RockType;
            if (type == null) return false;
            if (type.PerfectOnly) return !rock.IsPrimed || !_spearFromDive;
            return type.NeedsPrime && !rock.IsPrimed;
        }

        // The rock type's own heal if it has one (golden), otherwise the heal for this kind of break
        private int HealFor(RockTypeDefinition type, BreakKind kind) =>
            type != null && type.BreakHeal > 0 ? type.BreakHeal : _config.HealFor(kind);

        // Heavier rocks (lower PushMass) are knocked less, same as with the flame
        private void KnockAway(Rock rock)
        {
            Vector2 toRock = rock.transform.position - transform.position;
            Vector2 direction = toRock.sqrMagnitude > 0.0001f ? toRock.normalized : _ship.Facing;
            float pushMass = rock.RockType != null ? rock.RockType.PushMass : 1f;
            rock.Fling(direction * (_config.RockBumpSpeed * pushMass), _config.RockBumpTime);
        }

        // Awake doesn't run in edit-mode tests, so look the ship up here too
        private void FindShip()
        {
            if (_ship == null) _ship = GetComponent<ShipController>();
            if (_combo == null) _combo = GetComponent<ComboChain>();
        }
    }
}
