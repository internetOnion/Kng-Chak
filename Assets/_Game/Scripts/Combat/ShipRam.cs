using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using KngChak.Ship;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Lives on the Ship. When the ship touches a rock, the front half breaks it
    /// and the back half bumps the ship away.
    /// </summary>
    [RequireComponent(typeof(ShipController))]
    public class ShipRam : MonoBehaviour
    {
        [SerializeField] private CombatConfig _config;

        private ShipController _ship;

        private void Awake()
        {
            _ship = GetComponent<ShipController>();
        }

        // The ship's trigger touched something: ram it if it's a rock.
        private void OnTriggerEnter2D(Collider2D other)
        {
            var rock = other.GetComponentInParent<Rock>();
            if (rock != null) Ram(rock);
        }

        /// <summary>
        /// Resolves the ship touching <paramref name="rock"/>: a rock in the front half
        /// (within 90° of the nose) breaks; otherwise the ship is bumped away from it.
        /// A rock that needs priming and isn't primed yet also just bumps the ship.
        /// </summary>
        public void Ram(Rock rock)
        {
            if (rock.IsBroken) return;
            if (_ship == null) _ship = GetComponent<ShipController>(); // Awake doesn't run in edit-mode tests

            Vector2 toRock = rock.transform.position - transform.position;
            bool front = Vector2.Dot(_ship.Facing, toRock) >= 0f;
            bool armored = rock.RockType != null && rock.RockType.NeedsPrime && !rock.IsPrimed;
            if (front && !armored)
            {
                rock.Break(rock.IsPrimed ? BreakKind.PushBreak : BreakKind.Ram);
                GameEvents.ScoreAdded(_config.RamScore);
                return;
            }

            // back hit, or an armored rock that must be primed first: bounce off it
            Vector2 away = toRock.sqrMagnitude > 0.0001f ? -toRock.normalized : -_ship.Facing;
            _ship.Bump(away * _config.RamBumpStrength);
        }
    }
}
