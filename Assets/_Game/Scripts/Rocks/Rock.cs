using System;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Combat;
using UnityEngine;

namespace KngChak.Rocks
{
    /// <summary>
    /// A falling rock. Reads its size and tint from a RockTypeDefinition,
    /// and can be primed for a while and broken once.
    /// Also raises GameEvents.RockPrimed, GameEvents.RockBroken and GameEvents.RockLanded.
    /// </summary>
    public class Rock : MonoBehaviour
    {
        [SerializeField] private RockTypeDefinition _rockType;
        [SerializeField] private ArenaConfig _arena;

        // Shared by every rock, so the scene is searched once instead of once per rock
        private static PlanetHealth s_planet;
        private bool _warnedNoPlanet;
        private bool _landed; // hit the planet this frame; Destroy only applies at the end of the frame

        // Extra movement on top of the fall, slowing to nothing (see Fling)
        private Vector2 _flingVelocity;
        private float _flingTime;
        private float _flingLeft;

        private float _hangLeft; // counts down while the rock hangs still (see Hang)

        private float _safeTimeLeft; // counts down while nothing can touch the rock (see MakeSafe)

        private SpriteRenderer _sr;

        /// <summary>The data this rock was made from (fall speed, damage, score...).</summary>
        public RockTypeDefinition RockType => _rockType;

        public bool IsPrimed { get; private set; }

        /// <summary>Seconds until the prime wears off. 0 when the rock isn't primed.</summary>
        public float PrimeTimeLeft { get; private set; }

        public bool IsBroken { get; private set; }

        /// <summary>True while the orbit flare holds the rock still: it doesn't fall.</summary>
        public bool IsHanging => _hangLeft > 0f;

        /// <summary>True while the rock is falling: not broken and not landed on the planet.</summary>
        public bool IsInPlay => !IsBroken && !_landed;

        /// <summary>How fast the rock falls right now: its type's speed, slowed while it's primed if the type says so.</summary>
        public float FallSpeed
        {
            get
            {
                if (_rockType == null) return 0f;
                return IsPrimed ? _rockType.FallSpeed * _rockType.PrimedSpeedFactor : _rockType.FallSpeed;
            }
        }

        /// <summary>True for a rock type that falls slower while it's primed (the comet).</summary>
        public bool SlowsWhenPrimed => _rockType != null && _rockType.PrimedSpeedFactor < 1f;

        /// <summary>
        /// Seconds until the rock hits the planet at its current speed if nothing stops it. Never below 0.
        /// Infinity when it can't hit: it's out of play, doesn't fall, or the scene has no planet.
        /// </summary>
        public float TimeToImpact
        {
            get
            {
                if (!IsInPlay || _arena == null || _rockType == null || FallSpeed <= 0f)
                    return float.PositiveInfinity;
                PlanetHealth planet = FindPlanet();
                if (planet == null) return float.PositiveInfinity;

                float distance = Vector2.Distance(transform.position, planet.transform.position) - HitDistance;
                return Mathf.Max(0f, distance) / FallSpeed + _hangLeft;
            }
        }

        // Centre to centre distance at which the rock touches the planet
        private float HitDistance => _arena.PlanetRadius + _rockType.Size;

        /// <summary>Raised when an unprimed rock is primed, so again if it wore off in between.</summary>
        public event Action Primed;

        /// <summary>Raised once, when the rock is broken.</summary>
        public event Action Broken;

        /// <summary>
        /// Sets the rock type when a spawner creates the rock, and applies its size and tint.
        /// Keeps the prefab's type when given null.
        /// </summary>
        public void Init(RockTypeDefinition rockType)
        {
            if (rockType == null) return;
            _rockType = rockType;
            // a random look from the type's sprites, so a wave isn't one shape copied (#22)
            Sprite[] looks = rockType.Sprites;
            if (looks != null && looks.Length > 1)
            {
                if (_sr == null) _sr = GetComponent<SpriteRenderer>();
                _sr.sprite = looks[UnityEngine.Random.Range(0, looks.Length)];
            }
            ApplyDefinition();
        }

        /// <summary>
        /// Throws the rock at <paramref name="velocity"/>, slowing to nothing over <paramref name="time"/> seconds.
        /// It keeps falling toward the planet meanwhile.
        /// </summary>
        public void Fling(Vector2 velocity, float time)
        {
            _flingVelocity = velocity;
            _flingTime = time;
            _flingLeft = time;
        }

        /// <summary>
        /// Stops the rock's fall for <paramref name="duration"/> seconds. On a rock that already hangs it restarts the timer.
        /// </summary>
        public void Hang(float duration) => _hangLeft = duration;

        /// <summary>Counts the hang down by <paramref name="dt"/> seconds; the rock falls again at 0.</summary>
        public void TickHang(float dt) => _hangLeft = Mathf.Max(0f, _hangLeft - dt);

        /// <summary>
        /// Switches the hit circle off for <paramref name="duration"/> seconds, so neither the ship nor its flame
        /// can touch the rock. If the ship is still on the rock when the circle comes back, that counts as a new touch.
        /// </summary>
        public void MakeSafe(float duration)
        {
            if (duration <= 0f) return;
            _safeTimeLeft = duration;
            SetHitCircle(false);
        }

        /// <summary>Counts the safe time down by <paramref name="dt"/> seconds and switches the hit circle back on at 0.</summary>
        public void TickSafe(float dt)
        {
            if (_safeTimeLeft <= 0f) return;
            _safeTimeLeft -= dt;
            if (_safeTimeLeft <= 0f) SetHitCircle(true);
        }

        private void SetHitCircle(bool on)
        {
            if (TryGetComponent(out CircleCollider2D hitCircle)) hitCircle.enabled = on;
        }

        /// <summary>
        /// Primes the rock for <paramref name="duration"/> seconds (forever when left out).
        /// On a rock that is already primed it only restarts the timer.
        /// </summary>
        public void Prime(float duration = float.PositiveInfinity)
        {
            if (IsBroken) return;
            PrimeTimeLeft = duration;
            if (IsPrimed) return;
            IsPrimed = true;
            Primed?.Invoke();
            GameEvents.RockPrimed();
        }

        /// <summary>Counts the prime down by <paramref name="dt"/> seconds and ends it at 0.</summary>
        public void TickPrime(float dt)
        {
            if (!IsPrimed) return;
            PrimeTimeLeft = Mathf.Max(0f, PrimeTimeLeft - dt);
            if (PrimeTimeLeft <= 0f) IsPrimed = false;
        }

        public void Break(BreakKind kind)
        {
            if (IsBroken || _landed) return;
            IsBroken = true;
            Broken?.Invoke();
            GameEvents.RockBroken(kind, _rockType, transform.position);
            gameObject.SetActive(false); // gone from play this frame
            if (Application.isPlaying) Destroy(gameObject); // edit-mode tests can't Destroy
        }

        void Awake()
        {
            ApplyDefinition();
        }

        void Update()
        {
            TickPrime(Time.deltaTime);
            TickSafe(Time.deltaTime);
            TickHang(Time.deltaTime);
            if (_arena == null || _rockType == null || IsBroken || _landed) return;
            PlanetHealth planet = FindPlanet();
            if (planet == null) return;

            Vector2 planetPos = planet.transform.position;
            Vector2 newPos = Vector2.MoveTowards(
                (Vector2)transform.position + FlingStep(Time.deltaTime), planetPos, FallStep(Time.deltaTime));
            transform.position = new Vector3(newPos.x, newPos.y, transform.position.z);

            if (Vector2.Distance(newPos, planetPos) <= HitDistance)
                HitPlanet(planet);
        }

        // How far the rock falls toward the planet this frame; a hanging rock doesn't
        private float FallStep(float deltaTime) => IsHanging ? 0f : FallSpeed * deltaTime;

        // How far the fling moves the rock this frame
        private Vector2 FlingStep(float deltaTime)
        {
            if (_flingLeft <= 0f) return Vector2.zero;
            Vector2 step = _flingVelocity * (_flingLeft / _flingTime * deltaTime);
            _flingLeft -= deltaTime;
            return step;
        }

        // Looks the planet up the first time a rock needs it, and again if it was destroyed,
        // so a rock created before the planet still finds it
        private PlanetHealth FindPlanet()
        {
            if (s_planet == null) s_planet = FindAnyObjectByType<PlanetHealth>();
            if (s_planet == null && !_warnedNoPlanet)
            {
                Debug.LogWarning("Rock: no PlanetHealth in the scene, so the rock can't fall", this);
                _warnedNoPlanet = true;
            }
            return s_planet;
        }

        void HitPlanet(PlanetHealth planet)
        {
            _landed = true;
            planet.TakeDamage(_rockType.DamagePercent);
            GameEvents.RockLanded();
            Destroy(gameObject);
        }
        // Runs when a value is changed in the Inspector: preview the rock type's size and tint without pressing Play.
        void OnValidate()
        {
            ApplyDefinition();
        }

        private void ApplyDefinition()
        {
            if (_rockType == null) return;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            _sr.color = _rockType.SpriteColor;

            // the type's own shape, so every type can be told apart by silhouette;
            // keeps a look Init already picked from the same list
            Sprite[] looks = _rockType.Sprites;
            if (looks != null && looks.Length > 0 && Array.IndexOf(looks, _sr.sprite) < 0 && looks[0] != null)
                _sr.sprite = looks[0];

            // Size is a radius: scale the sprite so its width = 2 × Size, whatever the sprite's own size
            float spriteWidth = _sr.sprite != null ? _sr.sprite.bounds.size.x : 1f;
            transform.localScale = Vector3.one * (2f * _rockType.Size / spriteWidth);

            // the hit circle matches the sprite, so its world radius is Size too
            if (TryGetComponent(out CircleCollider2D hitCircle)) hitCircle.radius = spriteWidth / 2f;
        }
    }
}
