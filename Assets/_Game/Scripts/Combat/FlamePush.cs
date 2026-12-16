using System.Collections.Generic;
using KngChak.Data;
using KngChak.Rocks;
using KngChak.Ship;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Lives on the Ship. While the engine burns, the flame behind the ship pushes rocks
    /// in its cone away from the ship and primes them. Its reach grows with throttle.
    /// </summary>
    [RequireComponent(typeof(ShipController))]
    public class FlamePush : MonoBehaviour
    {
        // shortcut: reach, cone and prime time come straight from CombatConfig; read them from the run values once #76 lands (Long Hose, Wide Nozzle, Sticky Heat)
        [SerializeField] private CombatConfig _config;

        private ShipController _ship;
        private readonly List<Collider2D> _hits = new List<Collider2D>(); // reused every frame, so no garbage

        private void Awake()
        {
            _ship = GetComponent<ShipController>();
        }

        /// <summary>True while the flame is lit: thrusting or boosting.</summary>
        public bool IsOn
        {
            get
            {
                FindShip();
                return _ship.IsBoosting || _ship.Throttle > 0f;
            }
        }

        /// <summary>True while the flame is at boost strength.</summary>
        public bool IsBoosting
        {
            get
            {
                FindShip();
                return _ship.IsBoosting;
            }
        }

        /// <summary>Full width of the push cone behind the ship, in degrees.</summary>
        public float ConeDeg => _config.FlameConeDeg;

        /// <summary>How far the flame reaches behind the ship, in world units.</summary>
        public float Reach
        {
            get
            {
                FindShip();
                if (_ship.IsBoosting) return _config.FlameBoostReach;

                // throttle 0 = shortest reach, throttle 1 = longest reach
                return Mathf.Lerp(_config.FlameReachMin, _config.FlameReachMax, _ship.Throttle);
            }
        }

        private void Update()
        {
            if (!IsOn) return;

            // 1. find every collider in a circle around the ship
            // noFilter keeps trigger colliders, and rocks are triggers
            Physics2D.OverlapCircle(transform.position, Reach, ContactFilter2D.noFilter, _hits);

            // 2. push the ones that are rocks
            foreach (Collider2D hit in _hits)
            {
                Rock rock = hit.GetComponentInParent<Rock>();
                if (rock != null) Push(rock, Time.deltaTime);
            }
        }

        /// <summary>
        /// Pushes <paramref name="rock"/> for <paramref name="dt"/> seconds if it is in the flame,
        /// and primes it, or restarts its prime timer. Heavier rocks (lower PushMass) move less.
        /// </summary>
        public void Push(Rock rock, float dt)
        {
            if (rock.IsBroken) return;
            if (!IsOn) return;
            if (!InFlame(rock.transform.position)) return;

            // direction: straight away from the ship, length 1
            Vector2 shipToRock = rock.transform.position - transform.position;
            Vector2 away = shipToRock.normalized;

            // distance: push speed × how easy the rock is to push × frame time
            float pushMass = 1f;
            if (rock.RockType != null) pushMass = rock.RockType.PushMass;
            float distance = _config.FlamePushSpeed * pushMass * dt;

            rock.transform.position += (Vector3)(away * distance);

            // every push restarts the prime timer; the glow turns itself off when the prime wears off
            rock.Prime(_config.PrimeDuration);
            if (!rock.TryGetComponent(out PrimeGlow glow)) glow = rock.gameObject.AddComponent<PrimeGlow>();
            glow.enabled = true;
        }

        /// <summary>True when <paramref name="point"/> is within reach and inside the cone behind the ship.</summary>
        public bool InFlame(Vector2 point)
        {
            FindShip();
            Vector2 shipToPoint = point - (Vector2)transform.position;

            // too far away?
            float distance = shipToPoint.magnitude;
            if (distance > Reach) return false;

            // inside the cone? The flame points out of the tail, the opposite of where the nose faces
            Vector2 tail = -_ship.Facing;
            float angle = Vector2.Angle(tail, shipToPoint);
            float halfCone = ConeDeg / 2f;
            return angle <= halfCone;
        }

        // Awake doesn't run in edit-mode tests, so look the ship up here too
        private void FindShip()
        {
            if (_ship == null) _ship = GetComponent<ShipController>();
        }
    }
}
