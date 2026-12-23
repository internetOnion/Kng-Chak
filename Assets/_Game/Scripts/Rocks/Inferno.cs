using System.Collections.Generic;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using UnityEngine;

namespace KngChak.Rocks
{
    /// <summary>
    /// The boss after the last wave: a burning meteor that drifts at the planet through three phases.
    /// Armour: break its plates. Burn-off: it also sheds rocks. Core: three PERFECTs crack it, and the orbit flare holds it still.
    /// When it reaches the planet it does damage and bounces back to the arena edge; what is broken stays broken.
    /// Plates and core are Rocks, so the flame heats them and the spear breaks them like any other rock.
    /// Starts on GameEvents.InfernoStarted and raises GameEvents.InfernoBeaten.
    /// Keep the object active: GameFlow only waits for a boss that listens. It hides itself until it starts.
    /// </summary>
    public class Inferno : MonoBehaviour
    {
        public enum Phase
        {
            None,    // not in play
            Armour,
            BurnOff,
            Core,
        }

        [SerializeField] private InfernoConfig _config;
        [SerializeField] private ArenaConfig _arena;
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private SpriteRenderer _fire;
        [SerializeField] private RockSpawner _spawner; // empty: found in the scene

        private const int PartOrder = 1; // plates and core go over the body; their cracks one higher

        private readonly List<Rock> _plates = new List<Rock>(); // the ones left
        private PlanetHealth _planet;
        private Rock _core;
        private int _coreStage;       // PERFECTs so far
        private Vector2 _direction;   // from the planet to the boss, length 1
        private float _fallSpeed;     // units per second
        private float _shedLeft;      // seconds until the next shed rock
        private float _fireTime;
        private bool _beaten;         // raised on the next Tick, so the last PERFECT's score counts first

        // a bounce, or the move to where the core opens; no falling meanwhile
        private float _moveLeft;
        private float _moveSeconds;
        private float _moveFrom;
        private float _moveTo;

        public Phase Current { get; private set; }

        /// <summary>From the planet's centre to the boss's middle.</summary>
        public float Distance { get; private set; }

        /// <summary>The plates not broken yet.</summary>
        public IReadOnlyList<Rock> Plates => _plates;

        /// <summary>The core to crack now. Null outside the core phase.</summary>
        public Rock Core => _core;

        private float EdgeDistance => _arena.ArenaRadius + _config.BodyRadius;
        private float ImpactDistance => _arena.PlanetRadius + _config.BodyRadius;
        private Vector2 PlanetPosition => _planet != null ? (Vector2)_planet.transform.position : Vector2.zero;

        private void Awake()
        {
            if (_config == null || _arena == null || _body == null || _fire == null)
            {
                Debug.LogError("Inferno: assign Config, Arena Config, Body and Fire", this);
                enabled = false; // GameFlow then ends the run after the last wave
                return;
            }
            Show(false);
        }

        private void OnEnable()
        {
            GameEvents.OnInfernoStarted += Begin;
            GameEvents.OnRunStarted += Stop;
            GameEvents.OnGameOver += Stop;
            GameEvents.OnReturnedToTitle += Stop;
        }

        private void OnDisable()
        {
            GameEvents.OnInfernoStarted -= Begin;
            GameEvents.OnRunStarted -= Stop;
            GameEvents.OnGameOver -= Stop;
            GameEvents.OnReturnedToTitle -= Stop;
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>Enters at the arena edge, from a random side, with every plate on. Called on GameEvents.InfernoStarted.</summary>
        public void Begin()
        {
            Stop();
            if (_planet == null) _planet = FindAnyObjectByType<PlanetHealth>();
            if (_spawner == null) _spawner = FindAnyObjectByType<RockSpawner>();

            float angle = Random.Range(0f, 2f * Mathf.PI);
            _direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Place(EdgeDistance);

            for (int i = 0; i < _config.PlateOffsets.Length; i++)
            {
                Rock plate = MakePart("Plate" + (i + 1), _config.Plate, i, _config.PlateOffsets[i]);
                plate.Broken += () => LosePlate(plate);
                _plates.Add(plate);
            }
            Show(true);
            Enter(Phase.Armour);
        }

        /// <summary>Moves the boss on by <paramref name="dt"/> seconds. Public so tests can drive it.</summary>
        public void Tick(float dt)
        {
            if (Current == Phase.None) return;
            if (_beaten)
            {
                Stop();
                GameEvents.InfernoBeaten();
                return;
            }

            Animate(dt);
            if (Current == Phase.BurnOff) TickShed(dt);

            if (_moveLeft > 0f)
            {
                _moveLeft = Mathf.Max(0f, _moveLeft - dt);
                Place(Mathf.SmoothStep(_moveTo, _moveFrom, _moveLeft / _moveSeconds));
                if (_moveLeft <= 0f) StartFall();
                return;
            }

            if (_core != null && _core.IsHanging) return; // the orbit flare holds it
            Place(Distance - _fallSpeed * dt);
            if (Distance <= ImpactDistance) HitPlanet();
        }

        // Out of play, with nothing left behind. Called when a run starts, is lost or is quit to the title, too.
        private void Stop()
        {
            Current = Phase.None;
            _beaten = false;
            _moveLeft = 0f;
            _coreStage = 0;
            foreach (Rock plate in _plates) Remove(plate);
            _plates.Clear();
            Remove(_core);
            _core = null;
            Show(false);
        }

        private void Enter(Phase phase)
        {
            Current = phase;
            _body.sprite = _config.Bodies[(int)phase - 1];
            switch (phase)
            {
                case Phase.BurnOff:
                    _shedLeft = _config.ShedInterval;
                    break;
                case Phase.Core:
                    OpenCore();
                    MoveTo(_config.CoreDistance, _config.CoreMoveSeconds);
                    return;
            }
            // plates can break during a bounce: then the fall starts when it ends
            if (_moveLeft <= 0f) StartFall();
        }

        // Fast enough to reach the planet from here in the time this phase gives
        private void StartFall()
        {
            float seconds = Current switch
            {
                Phase.Armour => _config.ArmourSeconds,
                Phase.BurnOff => _config.BurnOffSeconds,
                _ => _config.CoreSeconds,
            };
            _fallSpeed = Mathf.Max(0f, Distance - ImpactDistance) / seconds;
        }

        private void MoveTo(float distance, float seconds)
        {
            _moveFrom = Distance;
            _moveTo = distance;
            _moveSeconds = _moveLeft = seconds;
        }

        private void HitPlanet()
        {
            MoveTo(EdgeDistance, _config.BounceSeconds); // first: the damage can end the run, and that stops everything
            if (_planet != null) _planet.TakeDamage(_config.ImpactDamage);
        }

        private void LosePlate(Rock plate)
        {
            _plates.Remove(plate);
            if (_plates.Count == 0) Enter(Phase.Core);
            else if (Current == Phase.Armour && _plates.Count <= _config.BurnOffPlates) Enter(Phase.BurnOff);
        }

        private void OpenCore()
        {
            _core = MakePart("Core", _config.Core, _coreStage, Vector2.zero);
            _core.Broken += CrackCore;
            _core.MakeSafe(_config.CoreSafeSeconds);
        }

        // Its rock type only breaks on a PERFECT, so every break here is one
        private void CrackCore()
        {
            _coreStage++;
            if (_coreStage < _config.Core.Sprites.Length) OpenCore();
            else
            {
                _core = null;
                _beaten = true;
            }
        }

        private void TickShed(float dt)
        {
            _shedLeft -= dt;
            if (_shedLeft > 0f || _spawner == null || _config.ShedTypes.Length == 0) return;
            _shedLeft += _config.ShedInterval;

            // from a random spot on the side that faces the planet
            float angle = Random.Range(-0.5f, 0.5f) * _config.ShedArcDeg;
            Vector2 side = Quaternion.Euler(0f, 0f, angle) * -_direction;
            _spawner.Shed(_config.ShedTypes[Random.Range(0, _config.ShedTypes.Length)],
                (Vector2)transform.position + side * _config.BodyRadius);
        }

        // The fire trails away from the planet. Only the fire turns: the other sprites have their light drawn in.
        private void Animate(float dt)
        {
            if (_config.Fire.Length == 0) return;
            _fireTime += dt;
            _fire.sprite = _config.Fire[(int)(_fireTime * _config.FireFps) % _config.Fire.Length];
            _fire.transform.rotation = Quaternion.LookRotation(Vector3.forward, _direction);
        }

        private void Place(float distance)
        {
            Distance = distance;
            Vector2 position = PlanetPosition + _direction * distance;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        // A plate or the core. It gets no ArenaConfig, so as a Rock it can be heated, held and broken but never falls or lands by itself.
        private Rock MakePart(string partName, RockTypeDefinition type, int look, Vector2 offset)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = offset;

            var sprite = go.AddComponent<SpriteRenderer>();
            sprite.sharedMaterial = _body.sharedMaterial;
            sprite.sortingLayerID = _body.sortingLayerID;
            sprite.sortingOrder = _body.sortingOrder + PartOrder;

            // the same physics as the rock prefab
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var hitCircle = go.AddComponent<CircleCollider2D>();
            hitCircle.isTrigger = true;

            var part = go.AddComponent<Rock>();
            part.Init(type);
            // Init picks a random look and scales it to the type's size: this part has its own, drawn to fit the body
            sprite.sprite = type.Sprites[look];
            go.transform.localScale = Vector3.one;
            hitCircle.radius = type.Size;
            go.AddComponent<RockArt>(); // the cracks that glow when it's heated

            if (_spawner != null) _spawner.Track(part);
            return part;
        }

        private static void Remove(Rock part)
        {
            if (part == null) return;
            part.gameObject.SetActive(false); // gone this frame; Destroy waits for its end
            if (Application.isPlaying) Destroy(part.gameObject);
            else DestroyImmediate(part.gameObject); // edit-mode tests
        }

        private void Show(bool on)
        {
            _body.enabled = on;
            _fire.enabled = on;
        }
    }
}
