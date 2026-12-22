using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using KngChak.Data;
using KngChak.Flow;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace KngChak.Ship
{
    public class ShipController : MonoBehaviour
    {
        /// <summary>
        /// tell the direction and how fast the ship going in world units per second
        /// </summary>
        public Vector2 Velocity { get; private set; }

        /// <summary>
        /// tell how hard the engine is pushing the ship the range is between 0 and 1
        /// </summary>
        public float Throttle
        {
            get => _throttle;
            private set => _throttle = Mathf.Clamp01(value);
        }

        /// <summary>
        /// fuel tank of the ship 0 - 100
        /// </summary>
        public float Fuel { get; private set; }

        /// <summary>
        ///  the direction that the head of the ship pointing to
        /// transform.up always has length 1, and with 2D rotation only around z, dropping z keeps it at length 1
        /// </summary>
        public Vector2 Facing => transform.up;

        /// <summary>
        /// True while a boost burst is active. A slingshot dive counts as one too, so the spear comes out for it.
        /// </summary>
        public bool IsBoosting { get; private set; }

        /// <summary>
        /// True while the burst is a slingshot dive out of orbit: breaks during it are dive breaks.
        /// </summary>
        public bool IsSlingshotting => IsBoosting && _burstIsSlingshot;

        /// <summary>
        /// True while the ship is locked into orbit: it circles the planet by itself and refuels faster.
        /// Leaving goes in three stages. On a quick pass, steering outward or boosting launches a slingshot dive
        /// (a plain exit while the dive cools down). Then steering outward just leaves.
        /// In the end the orbit holds the ship until it boosts. A bump always ends it.
        /// </summary>
        public bool IsInOrbit { get; private set; }

        /// <summary>
        /// True while a clang has stunned the ship: no steering, thrust, brake or boost, and it shows grey.
        /// </summary>
        public bool IsStunned => _stunTimeLeft > 0f;

        /// <summary>
        /// The direction the player is holding (stick or cursor), length 1. Zero when none is held or the ship is stunned.
        /// </summary>
        public Vector2 HeldDirection { get; private set; }

        /// <summary>
        /// Degrees the nose steers away from the held direction. Set by the spear's aim assist, 0 = raw aim.
        /// </summary>
        public float AimBend { get; set; }

        /// <summary>
        /// Raised after the ship is bumped. The value is the impulse:
        /// the direction the ship is pushed, with its length as the strength.
        /// </summary>
        public event Action<Vector2> Bumped;

        [SerializeField] private ShipConfig _config;

        [SerializeField] private ArenaConfig _arena;

        private Camera _cam;

        private float _throttle;

        private float _boostTimeLeft;   // counts down while boosting; ≤ 0 = not boosting
        private bool _burstIsSlingshot; // the current (or last) burst is a slingshot dive, not a boost
        private float _slingshotCooldownLeft; // counts down after a launch; ≤ 0 = ready
        private float _stunTimeLeft;    // counts down while stunned; ≤ 0 = not stunned

        private float _orbitTime;       // seconds since the ship locked on
        private float _orbitDir = 1f;   // which way the ship circles: 1 = counter-clockwise, -1 = clockwise
        private float _relockTimeLeft;  // counts down after leaving orbit; > 0 = can't lock on yet

        private static readonly Color StunGrey = new Color(0.5f, 0.5f, 0.5f);
        private SpriteRenderer _sprite;
        private Color _spriteColor;     // the ship's own tint, put back when the stun ends

        private bool _touchMode;        // true once a finger touched the screen, until the mouse is clicked again
        private int _stickTouchId = -1; // the finger holding the stick; -1 = none
        private Vector2 _stickOrigin;   // where that finger landed, in screen pixels

        private PointerEventData _uiPointer;                          // reused for UI checks, so no garbage each tap
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        private Vector3 _startPosition; // where a new run puts the ship back
        private Quaternion _startRotation;

        /// <summary>
        /// Fuel as 0–1 (0 = empty, 1 = full), for bars and arcs.
        /// </summary>
        public float Fuel01 => MaxFuel > 0f ? Fuel / MaxFuel : 0f;

        /// <summary>
        /// How much fuel a full tank holds.
        /// </summary>
        public float MaxFuel => _config.FuelMax;

        /// <summary>
        /// True when there's enough fuel for one boost burst.
        /// </summary>
        public bool CanBoost => Fuel >= _config.BoostCost;

        /// <summary>
        /// Fuel one boost burst uses: one segment of the fuel arc.
        /// </summary>
        public float BoostCost => _config.BoostCost;

        private void Awake()
        {
            _cam = Camera.main;
            Fuel = _config.FuelMax;
            _startPosition = transform.position;
            _startRotation = transform.rotation;
            _sprite = GetComponent<SpriteRenderer>();
            if (_sprite != null) _spriteColor = _sprite.color;
        }

        // EnhancedTouch reports a touch's Began phase even when it goes down and up within one frame
        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            GameEvents.OnRunStarted += ResetForRun;
            GameEvents.OnRockBroken += RefuelOnPrimedBreak;
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            GameEvents.OnRunStarted -= ResetForRun;
            GameEvents.OnRockBroken -= RefuelOnPrimedBreak;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            // Time is frozen on the start, game over and pause screens: ignore input there,
            // so a click on those screens doesn't turn the ship or spend fuel on a boost
            if (dt <= 0f) return;

            // touch controls when a finger was the last input, otherwise the PC mouse controls
            if (!TryReadTouch(out bool hasWant, out Vector2 want, out float wantThrottle,
                    out bool boostPressed, out bool braking))
            {
                hasWant = TryReadCursor(out want, out wantThrottle);
                ReadButtons(out boostPressed, out braking);
            }

            Step(hasWant, want, wantThrottle, boostPressed, braking, dt);
        }

        /// <summary>
        /// Moves the ship by <paramref name="dt"/> seconds with these controls.
        /// </summary>
        public void Step(bool hasWant, Vector2 want, float wantThrottle, bool boostPressed, bool braking, float dt)
        {
            // stunned: the ship drifts on its bounce, ignoring every control
            if (IsStunned)
            {
                hasWant = boostPressed = braking = false;
                _stunTimeLeft -= dt;
                if (!IsStunned && _sprite != null) _sprite.color = _spriteColor; // only touch the tint when the stun ends
            }

            HeldDirection = hasWant ? want : Vector2.zero;

            _relockTimeLeft -= dt;
            _slingshotCooldownLeft -= dt;
            if (IsInOrbit)
            {
                _orbitTime += dt;
                bool steersOutward = SteersOutward(transform.position);
                if ((steersOutward || boostPressed) && CanSlingshot) Slingshot(transform.position, steersOutward);
                else if (steersOutward && !IsHeldByOrbit) LeaveOrbit();
            }

            // turn the nose toward the cursor, bent a little toward a rock by the aim assist
            if (hasWant && !IsInOrbit)
                TurnNose(Mathf.DeltaAngle(0f, Vector2.SignedAngle(Facing, want) + AimBend), dt);

            // boost: a tap starts a short burst along the nose
            if (boostPressed && !IsBoosting && CanBoost)
            {
                Fuel -= _config.BoostCost;
                _boostTimeLeft = _config.BoostDuration;
                _burstIsSlingshot = false;
                // boost = instant sharp turn: fire where you aim, not where the nose was.
                // Out of orbit it fires along the track, unless the aim is outward: any other aim is no way out
                if (IsInOrbit)
                {
                    PointNose(SteersOutward(transform.position) ? HeldDirection : TrackDirection(transform.position));
                    LeaveOrbit();
                }
                else if (hasWant) PointNose(want);
            }
            IsBoosting = _boostTimeLeft > 0f;

            // refuel while not boosting, faster in orbit, never past a full tank
            if (!IsBoosting)
            {
                float regen = _config.FuelRegen * (IsInOrbit ? _config.OrbitRefuelMultiplier : 1f);
                Fuel = Mathf.Min(_config.FuelMax, Fuel + regen * dt);
            }

            if (IsInOrbit)
            {
                FollowOrbit(dt);
                return;
            }

            if (IsBoosting)
            {
                Throttle = 1f;                                   // engine flat out
                Velocity = Facing * (_burstIsSlingshot ? _config.SlingshotSpeed : _config.BoostSpeed); // steers with the nose
                _boostTimeLeft -= dt;
                if (_boostTimeLeft <= 0f)
                    Velocity = Velocity.normalized * _config.MaxSpeed;   // boost over: back to cruise
            }
            else
            {
                // thrust, only once the nose is roughly pointing the right way
                bool thrust = hasWant && wantThrottle > 0.02f
                    && Mathf.Abs(Vector2.SignedAngle(Facing, want)) < _config.ThrustConeDeg;
                Throttle = thrust ? wantThrottle : 0f; // the flame push zone (#19) will read this

                float cap = _config.MaxSpeed * Mathf.Max(wantThrottle, 0.15f); // speed the cursor asks for
                float speed = Velocity.magnitude;
                if (thrust && speed < cap)
                    Velocity += Facing * Mathf.Min(_config.ThrustAccel * dt, cap - speed);

                // grip: bend momentum toward the nose (same speed, new direction)
                if (hasWant && Velocity.sqrMagnitude > 0.0001f)
                {
                    Vector2 alongNose = Facing * Velocity.magnitude;
                    float t = Mathf.Min(1f, _config.Grip * (thrust ? 1.6f : 1f) * dt);
                    Velocity = Vector2.Lerp(Velocity, alongNose, t);
                }

                // drag: braking > coasting > thrusting
                float damp = braking ? _config.Brake : _config.Drag * (thrust ? 0.2f : 1f);
                Velocity *= Mathf.Max(0f, 1f - damp * dt);
            }

            // move, then keep the ship inside the ring
            Vector2 pos = (Vector2)transform.position + Velocity * dt;
            KeepInArena(ref pos);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);

            if (CanLockOn(pos)) EnterOrbit(pos);
        }

        // Points the nose this way at once.
        private void PointNose(Vector2 direction) =>
            transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, direction));

        // Turns the nose by this much, as far as TurnRate allows this frame.
        private void TurnNose(float degrees, float dt)
        {
            float maxStep = _config.TurnRate * dt;
            transform.Rotate(0f, 0f, Mathf.Clamp(degrees, -maxStep, maxStep));
        }

        // True when the player holds a direction that points away from the planet.
        private bool SteersOutward(Vector2 pos) =>
            HeldDirection != Vector2.zero && Vector2.Angle(pos, HeldDirection) < _config.OrbitExitConeDeg;

        // Inside the band, unless the ship just left orbit, is being steered out, or is drifting from a stun.
        private bool CanLockOn(Vector2 pos)
        {
            float r = pos.magnitude;
            return r < _arena.OrbitRadius && r > 0.0001f // dead centre: no track direction
                && _relockTimeLeft <= 0f && !IsStunned && !SteersOutward(pos);
        }

        // Only a quick pass through orbit slings the ship.
        private bool CanSlingshot => _orbitTime <= _config.SlingshotWindow && _slingshotCooldownLeft <= 0f;

        // After a long stay the ship can't steer out any more: it takes a boost.
        private bool IsHeldByOrbit => _orbitTime > _config.OrbitHoldDelay;

        // Locks on, circling the way the ship was already moving around the planet.
        private void EnterOrbit(Vector2 pos)
        {
            IsInOrbit = true;
            _orbitTime = 0f;
            _orbitDir = Vector2.Dot(Velocity, Vector2.Perpendicular(pos)) >= 0f ? 1f : -1f;
            _boostTimeLeft = 0f; // the orbit catches a boosting ship
            IsBoosting = false;
        }

        private void LeaveOrbit()
        {
            IsInOrbit = false;
            _relockTimeLeft = _config.OrbitRelockDelay;
        }

        // Launches a dive out of orbit: a free burst toward the aim, or 45° out and ahead when the aim isn't outward.
        // shortcut: speed and cooldown come straight from ShipConfig; read them from the run values once #76 lands (Long Dive, Quick Release)
        private void Slingshot(Vector2 pos, bool aimsOutward)
        {
            PointNose(aimsOutward ? HeldDirection : pos.normalized + TrackDirection(pos));
            LeaveOrbit();
            _boostTimeLeft = _config.SlingshotDuration;
            _burstIsSlingshot = true;
            IsBoosting = true;
            _slingshotCooldownLeft = _config.SlingshotCooldown;
        }

        // One frame of circling the planet: eases onto the track and up (or down) to orbit speed.
        private void FollowOrbit(float dt)
        {
            // the orbit carries the ship, so the engine and its flame are off
            // shortcut: the flame that fans outward in orbit comes with the orbit flare (#65)
            Throttle = 0f;

            Vector2 pos = transform.position;
            float speed = Mathf.Max(0f, Vector2.Dot(Velocity, TrackDirection(pos)));
            speed = Mathf.MoveTowards(speed, _config.OrbitSpeed, _config.ThrustAccel * dt);

            float r = Mathf.Lerp(pos.magnitude, _arena.OrbitTrackRadius, _config.OrbitSettle * dt);
            float angle = Mathf.Atan2(pos.y, pos.x) + _orbitDir * speed / r * dt;
            pos = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);

            Vector2 along = TrackDirection(pos);
            Velocity = along * speed;
            TurnNose(Vector2.SignedAngle(Facing, along), dt);
        }

        // Which way the track runs at this point, length 1.
        private Vector2 TrackDirection(Vector2 pos) => Vector2.Perpendicular(pos).normalized * _orbitDir;

        // Editor-only: show the arena edge, orbit band and orbit track when the ship is selected.
        private void OnDrawGizmosSelected()
        {
            if (_arena == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(Vector3.zero, _arena.ArenaRadius);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Vector3.zero, _arena.OrbitRadius);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(Vector3.zero, _arena.OrbitTrackRadius);
        }



        /// <summary>
        /// Bumps the ship away with an impulse (direction × strength),
        /// for example when a rock hits its back half.
        /// </summary>
        public void Bump(Vector2 impulse)
        {
            _boostTimeLeft = 0f; // a bump cuts a boost short, or the boost would overwrite the shove next frame
            IsBoosting = false;
            if (IsInOrbit) LeaveOrbit(); // knocked off the track, or the orbit would overwrite the shove
            Velocity += impulse;
            Bumped?.Invoke(impulse);
        }

        /// <summary>
        /// Stuns the ship for <paramref name="seconds"/>: it can't steer, thrust, brake or boost, and shows grey.
        /// A longer stun already running is kept.
        /// </summary>
        public void Stun(float seconds)
        {
            _stunTimeLeft = Mathf.Max(_stunTimeLeft, seconds);
            if (IsStunned && _sprite != null) _sprite.color = StunGrey;
        }

        // Breaking a primed rock gives fuel back, never past a full tank. Plain rams and dive breaks give nothing,
        // so boosting without combos still runs the tank down. Called on GameEvents.RockBroken.
        private void RefuelOnPrimedBreak(BreakKind kind, RockTypeDefinition rockType, Vector2 position)
        {
            if (kind != BreakKind.PushBreak && kind != BreakKind.Perfect) return;
            Fuel = Mathf.Min(MaxFuel, Fuel + _config.PrimedBreakFuel);
        }

        // A new run: back to the start spot, full tank, standing still. Called on GameEvents.RunStarted.
        private void ResetForRun()
        {
            transform.SetPositionAndRotation(_startPosition, _startRotation);
            Velocity = Vector2.zero;
            Throttle = 0f;
            Fuel = _config.FuelMax;
            _boostTimeLeft = 0f;
            IsBoosting = false;
            _stunTimeLeft = 0f;
            IsInOrbit = false;
            _relockTimeLeft = 0f;
            _slingshotCooldownLeft = 0f;
            AimBend = 0f;
            if (_sprite != null) _sprite.color = _spriteColor;
        }

        // Where the cursor wants the ship to go, and how hard (0–1).
        // Returns false when there's no mouse, the cursor is on top of the ship, or it's over a UI button.
        private bool TryReadCursor(out Vector2 want, out float throttle)
        {
            want = default;
            throttle = 0f;

            var mouse = Mouse.current;
            if (mouse == null) return false;
            Vector2 screen = mouse.position.ReadValue();
            if (IsOverUI(screen)) return false;   // the cursor is on a button (e.g. pause): don't steer toward it

            Vector2 cursor = _cam.ScreenToWorldPoint(screen);
            Vector2 toCursor = cursor - (Vector2)transform.position;
            float dist = toCursor.magnitude;
            if (dist < _config.CursorDeadzone) return false;

            want = toCursor / dist; // length 1: direction only
            throttle = Mathf.Clamp01((dist - _config.CursorDeadzone) / _config.CursorFullRange);
            return true;
        }

        // Touch (landscape): a floating stick on the left half of the screen, measured from where the finger lands;
        // a tap on the right half boosts; no finger on the stick brakes.
        // Returns false when the mouse should be used instead (no touchscreen, or the mouse was clicked last).
        private bool TryReadTouch(out bool hasWant, out Vector2 want, out float throttle,
            out bool boostPressed, out bool braking)
        {
            hasWant = false;
            want = default;
            throttle = 0f;
            boostPressed = false;
            braking = false;

            if (Touchscreen.current == null) return false;

            var touches = ETouch.activeTouches;
            bool anyBegan = false;
            bool stickAlive = false;
            foreach (ETouch touch in touches)
            {
                if (touch.began) anyBegan = true;
                if (touch.touchId == _stickTouchId && touch.isInProgress) stickAlive = true;
            }

            var mouse = Mouse.current;
            bool wasTouchMode = _touchMode;
            if (anyBegan)
                _touchMode = true;
            else if (mouse != null && touches.Count == 0
                && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                _touchMode = false;
            if (_touchMode != wasTouchMode) _stickTouchId = -1;   // a stick from the other mode is stale
            if (!_touchMode) return false;

            // stick finger lifted: free the stick before new fingers are handled, so one landing this frame takes over
            if (!stickAlive) _stickTouchId = -1;

            foreach (ETouch touch in touches)
            {
                Vector2 pos = touch.screenPosition;

                if (touch.began && !IsOverUI(pos))   // taps on buttons are for the buttons, not the ship
                {
                    if (pos.x >= Screen.width * 0.5f)
                        boostPressed = true;           // right half: boost
                    else if (_stickTouchId < 0)
                    {
                        _stickTouchId = touch.touchId; // left half: this finger becomes the stick
                        _stickOrigin = pos;
                    }
                }

                if (touch.touchId != _stickTouchId || !touch.isInProgress) continue;

                // screen and world share axes (the camera never rotates), so the drag is the direction
                Vector2 drag = (pos - _stickOrigin) / Screen.height;
                float dist = drag.magnitude;
                if (dist < _config.StickDeadzone) continue;

                hasWant = true;
                want = drag / dist;
                float range = Mathf.Max(0.0001f, _config.StickRadius - _config.StickDeadzone);
                throttle = Mathf.Clamp01((dist - _config.StickDeadzone) / range);
            }

            braking = _stickTouchId < 0;   // no finger on the stick: brake
            return true;
        }

        // True when a UI element (button, panel...) is under this screen point.
        // Raycasts directly: the UI input module may not have seen a brand-new touch yet this frame.
        private bool IsOverUI(Vector2 screenPos)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            _uiPointer ??= new PointerEventData(eventSystem);
            _uiPointer.position = screenPos;
            _uiHits.Clear();
            eventSystem.RaycastAll(_uiPointer, _uiHits);
            return _uiHits.Count > 0;
        }

        // Left click = boost (a tap), right click = brake (hold).
        private void ReadButtons(out bool boostPressed, out bool braking)
        {
            var mouse = Mouse.current;
            // a click on a button (e.g. pause) is for the button, not a boost
            boostPressed = mouse != null && mouse.leftButton.wasPressedThisFrame
                && !IsOverUI(mouse.position.ReadValue());
            braking = mouse != null && mouse.rightButton.isPressed;
        }

        // Slide along the arena edge (no bounce), and never go below the orbit track.
        private void KeepInArena(ref Vector2 pos)
        {
            float r = pos.magnitude; // distance from the planet at (0,0)
            if (r < 0.0001f) return; // dead centre: no outward direction
            Vector2 normal = pos / r; // points from planet to ship, length 1

            if (r > _arena.ArenaRadius)
            {
                pos = normal * _arena.ArenaRadius; // pull back onto the edge
                float outward = Vector2.Dot(Velocity, normal);
                if (outward > 0f) Velocity -= normal * outward;
            }
            else if (r < _arena.OrbitTrackRadius)
            {
                pos = normal * _arena.OrbitTrackRadius; // can't go below the orbit track
                float inward = Vector2.Dot(Velocity, normal);
                if (inward < 0f) Velocity -= normal * inward;
            }
        }
    }
}
