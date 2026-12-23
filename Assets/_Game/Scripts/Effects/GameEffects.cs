using System;
using System.Collections.Generic;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using KngChak.Ship;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KngChak.Effects
{
    /// <summary>
    /// The effects (#85): breaks, the slice on a rock that gets hot, clang, planet and shield hits from GameEvents, and
    /// the boost cone from the ship's state. Adds itself when the game starts, from Resources/GameEffects, so no scene needs it.
    /// Every effect is emitted from a few shared particle systems with one material, to stay cheap on a phone.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the ship has moved
    public class GameEffects : MonoBehaviour
    {
        public const string PrefabPath = "GameEffects"; // in a Resources folder

        private const float NormalWidth = 2.8f; // of a plain rock, in world units
        private const float MaxWidth = 3.8f;    // a break never looks bigger than on a rock this wide, not even the Inferno's core

        /// <summary>How one kind of break looks.</summary>
        [Serializable]
        public class BreakLook
        {
            public Color Outer = Color.white;
            public Color Inner = Color.white;
            public Color Spark = Color.white;
            [Min(0f)] public float Size = 2f;  // the flash, in rock widths
            [Min(0f)] public float Ring;       // the shock ring, in rock widths; 0 = none
            [Min(0)] public int Sparks = 10;
        }

        [Header("Particle systems, all emitted from code")]
        [SerializeField] private ParticleSystem _rings;
        [SerializeField] private ParticleSystem _puffs;
        [SerializeField] private ParticleSystem _flashes;    // the outer colour
        [SerializeField] private ParticleSystem _flashCores; // the inner colour, on top
        [SerializeField] private ParticleSystem _shards;
        [SerializeField] private ParticleSystem _sparks;
        [SerializeField] private ParticleSystem _slices; // curved like the front of the flame
        [SerializeField] private ParticleSystem _cones;
        [SerializeField] private InfernoBlast _infernoBlast;

        [Header("Breaks, in the order of BreakKind")]
        [SerializeField] private BreakLook[] _breaks =
        {
            new BreakLook { Outer = new Color32(0x8f, 0xa8, 0xb8, 0xff), Inner = new Color32(0xdf, 0xee, 0xf5, 0xff), Spark = new Color32(0xdf, 0xee, 0xf5, 0xff), Size = 2f, Sparks = 8 },
            new BreakLook { Outer = new Color32(0xff, 0x9d, 0x2e, 0xff), Inner = new Color32(0xff, 0xe0, 0x8a, 0xff), Spark = new Color32(0xff, 0xe0, 0x8a, 0xff), Size = 2.4f, Sparks = 12 },
            new BreakLook { Outer = new Color32(0x2b, 0x5f, 0xe0, 0xff), Inner = new Color32(0x7f, 0xe6, 0xff, 0xff), Spark = new Color32(0x7f, 0xe6, 0xff, 0xff), Size = 2.6f, Ring = 3.4f, Sparks = 14 },
            new BreakLook { Outer = new Color32(0xff, 0x3f, 0xc4, 0xff), Inner = Color.white, Spark = new Color32(0xff, 0xd7, 0x5a, 0xff), Size = 3f, Ring = 4.5f, Sparks = 26 },
        };

        [Header("Other colours")]
        [SerializeField] private Color _boost = new Color32(0xff, 0xe0, 0x8a, 0xff);
        [SerializeField] private Color _slingshot = new Color32(0x5f, 0xb8, 0xff, 0xff);
        [SerializeField] private Color _slice = new Color32(0xff, 0x3f, 0xc4, 0xff);     // PrimeGlow's magenta
        [SerializeField] private Color _sliceCore = new Color32(0xff, 0xf1, 0xc4, 0xff);
        [SerializeField] private Color _steel = new Color32(0xdc, 0xe6, 0xf2, 0xff);
        [SerializeField] private Color _steelDark = new Color32(0x8f, 0xa3, 0xb8, 0xff);
        [SerializeField] private Color _fireEdge = new Color32(0xc0, 0x26, 0x0e, 0xff);
        [SerializeField] private Color _fire = new Color32(0xff, 0x5a, 0x1f, 0xff);
        [SerializeField] private Color _fireCore = new Color32(0xff, 0xb0, 0x40, 0xff);
        [SerializeField] private Color _dust = new Color32(0xb0, 0x8a, 0x68, 0xff);
        [SerializeField] private Color _shield = new Color32(0x4f, 0xd8, 0xe8, 0xff);

        [Header("Sizes, in world units (the planet is at 0,0)")]
        [SerializeField] private float _shieldRadius = 12.4f; // where PlanetArt draws the plates
        [SerializeField] private float _planetRadius = 10f;
        [SerializeField] private float _tail = 1.9f;          // behind the ship's centre
        [SerializeField] private float _sliceLength = 3.2f;   // in rock widths
        [SerializeField] private float _boostCone = 10f;      // how long the cone behind a boost gets
        [SerializeField] private float _slingshotCone = 13f;

        private ShipController _ship;
        private Inferno _inferno;
        private bool _wasBoosting;
        private Vector2 _coldRock;    // where the spear last hit a rock it couldn't break; a clang follows at once
        private int _shieldNow;
        private int _soaked;          // how much the shield just took
        private int _soakedFrame = -1;
        private readonly HashSet<Rock> _landed = new HashSet<Rock>(); // landed this frame and already shown
        private int _landedFrame = -1;
        private readonly HashSet<Rock> _hot = new HashSet<Rock>(); // primed, and already sliced

        /// <summary>How many particles are alive.</summary>
        public int Alive
        {
            get
            {
                int count = 0;
                foreach (ParticleSystem system in Systems) count += system.particleCount;
                return count;
            }
        }

        private ParticleSystem[] Systems => _systems ??= new[] { _rings, _puffs, _flashes, _flashCores, _shards, _sparks, _slices, _cones };
        private ParticleSystem[] _systems;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var prefab = Resources.Load<GameEffects>(PrefabPath);
            if (prefab == null) return;
            GameEffects effects = Instantiate(prefab);
            effects.name = prefab.name;
            DontDestroyOnLoad(effects.gameObject);
        }

        private void OnEnable()
        {
            GameEvents.OnRockBroken += ShowBreak;
            GameEvents.OnRockPrimed += HandleRockPrimed;
            GameEvents.OnRockTooCold += RememberColdRock;
            GameEvents.OnRockClanged += HandleClang;
            GameEvents.OnShieldChanged += HandleShield;
            GameEvents.OnPlanetHit += HandlePlanetHit;
            GameEvents.OnInfernoBeaten += HandleInfernoBeaten;
            GameEvents.OnEndlessRequested += RunOnGameTime;
            _infernoBlast.Burst += ShowInfernoBurst;
            GameEvents.OnRunStarted += Clear;
            GameEvents.OnReturnedToTitle += Clear; // time is frozen on the title, so they would hang there
        }

        private void OnDisable()
        {
            GameEvents.OnRockBroken -= ShowBreak;
            GameEvents.OnRockPrimed -= HandleRockPrimed;
            GameEvents.OnRockTooCold -= RememberColdRock;
            GameEvents.OnRockClanged -= HandleClang;
            GameEvents.OnShieldChanged -= HandleShield;
            GameEvents.OnPlanetHit -= HandlePlanetHit;
            GameEvents.OnInfernoBeaten -= HandleInfernoBeaten;
            GameEvents.OnEndlessRequested -= RunOnGameTime;
            _infernoBlast.Burst -= ShowInfernoBurst;
            GameEvents.OnRunStarted -= Clear;
            GameEvents.OnReturnedToTitle -= Clear;
        }

        private void LateUpdate()
        {
            _hot.RemoveWhere(IsCold); // so a rock that is heated again gets a new slice
            if (_ship == null) _ship = FindAnyObjectByType<ShipController>();
            if (_ship == null || Time.timeScale <= 0f) return; // a pause doesn't end the boost

            Vector2 tail = (Vector2)_ship.transform.position - _ship.Facing * _tail;
            bool boosting = _ship.IsBoosting;
            if (boosting && !_wasBoosting) ShowBoost(tail, _ship.Facing, _ship.IsSlingshotting);
            _wasBoosting = boosting;
        }

        /// <summary>Removes every effect that is still showing.</summary>
        public void Clear()
        {
            foreach (ParticleSystem system in Systems) system.Clear();
            _infernoBlast.Stop();
            RunOnGameTime();
            _hot.Clear();
            _wasBoosting = false;
        }

        /// <summary>A flash and sparks in the colour of the break. The better the break, the bigger.</summary>
        public void ShowBreak(BreakKind kind, RockTypeDefinition rockType, Vector2 position)
        {
            BreakLook look = _breaks[Mathf.Clamp((int)kind, 0, _breaks.Length - 1)];
            float width = EffectWidth(rockType);
            Flash(position, width * look.Size, look.Outer, look.Inner);
            if (look.Ring > 0f) Ring(position, width * look.Ring, look.Spark);
            Sparks(position, Vector2.up, 360f, look.Sparks, 16f + 3f * width, look.Spark);
        }

        /// <summary>A cut across a rock that just got hot. It curves like the front of the flame, which comes from <paramref name="heat"/>.</summary>
        public void ShowSlice(RockTypeDefinition rockType, Vector2 position, Vector2 heat)
        {
            float turn = Turn(Vector2.up, Spread(position - heat, 20f)); // the slash is drawn bulging up
            float length = EffectWidth(rockType) * _sliceLength;
            Slice(position, new Vector2(length, length), turn, _slice);
            // 0.8 long and 0.8 x 0.8 high keeps the core on the edge's curve
            Slice(position, new Vector2(length * 0.8f, length * 0.64f), turn, _sliceCore);
        }

        /// <summary>The cone a boost or a slingshot dive leaves behind, in the shape of the flame, with sparks out of the tail.</summary>
        public void ShowBoost(Vector2 tail, Vector2 facing, bool slingshot)
        {
            Color color = slingshot ? _slingshot : _boost;
            float length = slingshot ? _slingshotCone : _boostCone;
            Emit(_cones, tail - facing * (length / 2f), length, color, Vector2.zero, Turn(Vector2.right, -facing)); // drawn opening to the right
            Sparks(tail, -facing, 70f, slingshot ? 14 : 8, 24f, color);
        }

        /// <summary>A hard white flash and steel sparks that bounce back toward the ship.</summary>
        public void ShowClang(Vector2 position, Vector2 back)
        {
            Flash(position, 4.5f, _steelDark, Color.white);
            Sparks(position, back, 130f, 14, 26f, _steel);
        }

        /// <summary>Fire, dust and a shock ring where a rock hit. The more damage, the bigger.</summary>
        public void ShowPlanetImpact(Vector2 position, int damage)
        {
            float scale = Mathf.Lerp(0.8f, 1.6f, damage / 20f);
            Vector2 up = position.normalized;
            Emit(_puffs, position + up * scale, 7f * scale, _dust, Vector2.zero, Random.Range(-20f, 20f));
            Flash(position, 6f * scale, _fire, _fireCore);
            Ring(position, 11f * scale, _fireCore);
            Sparks(position, up, 150f, Mathf.RoundToInt(12f * scale), 20f, _fireCore);
        }

        /// <summary>A cyan ring and plate shards where a rock hit the shield.</summary>
        public void ShowShieldHit(Vector2 direction)
        {
            direction.Normalize();
            Vector2 position = direction * _shieldRadius;
            Flash(position, 4.5f, _shield, Color.white);
            Ring(position, 10f, _shield);
            for (int i = 0; i < 7; i++)
                Emit(_shards, position, Random.Range(0.7f, 1.3f), _shield, Spread(direction, 160f) * Random.Range(6f, 13f), Random.Range(0f, 360f));
        }

        // RockPrimed doesn't say which rock: it's the one that is primed and not sliced yet
        private void HandleRockPrimed()
        {
            if (_ship == null) _ship = FindAnyObjectByType<ShipController>();
            Vector2 heat = _ship != null ? (Vector2)_ship.transform.position : Vector2.zero;
            foreach (Rock rock in FindObjectsByType<Rock>(FindObjectsSortMode.None))
                if (rock.IsPrimed && !rock.IsBroken && _hot.Add(rock)) ShowSlice(rock.RockType, rock.transform.position, heat);
        }

        private static readonly Predicate<Rock> IsCold = rock => rock == null || !rock.IsPrimed; // kept, so no garbage each frame

        private void RememberColdRock(Vector2 position) => _coldRock = position;

        private void HandleClang()
        {
            if (_ship == null) _ship = FindAnyObjectByType<ShipController>();
            Vector2 ship = _ship != null ? (Vector2)_ship.transform.position : _coldRock;
            ShowClang(Vector2.Lerp(ship, _coldRock, 0.5f), ship - _coldRock);
        }

        private void HandleShield(int shield)
        {
            if (shield < _shieldNow)
            {
                _soaked = _shieldNow - shield;
                _soakedFrame = Time.frameCount;
            }
            _shieldNow = shield;
        }

        // Right after the shield took its part, in the same frame
        private void HandlePlanetHit(int damage)
        {
            int soaked = _soakedFrame == Time.frameCount ? Mathf.Min(_soaked, damage) : 0;
            _soaked = 0;

            if (!TryFindLandedRock(out Vector2 position))
            {
                // hit by something that isn't a rock: a ring round the whole planet, and an impact on the side the Inferno is on
                Ring(Vector2.zero, 44f, soaked > 0 ? _shield : _fireCore);
                if (!FindInferno() || _inferno.Current == Inferno.Phase.None) return;
                position = ((Vector2)_inferno.transform.position).normalized * _planetRadius;
            }
            if (soaked > 0) ShowShieldHit(position);
            if (damage > soaked) ShowPlanetImpact(position, damage - soaked);
        }

        // The run is won and time stands still from here, so the effects switch to unscaled time
        private void HandleInfernoBeaten()
        {
            if (!FindInferno()) return;
            SetUnscaledTime(true);
            _infernoBlast.Play(_inferno.transform.position); // it is hidden by now, but still where it was
        }

        // One huge blast, a smaller one beside it, and the last one breaks what is left of the core
        private void ShowInfernoBurst(int number)
        {
            Vector2 position = _infernoBlast.transform.position;
            if (number == 1) position += Random.insideUnitCircle.normalized * 7f;
            float size = number == 0 ? 30f : 16f;
            Emit(_flashes, position, size * 1.3f, _fireEdge, Vector2.zero, Random.Range(0f, 360f));
            Flash(position, size, _fire, _fireCore);
            Ring(position, size * 1.7f, _fireCore);
            Sparks(position, Vector2.up, 360f, number == 0 ? 50 : 18, number == 0 ? 60f : 34f, _fireCore);
        }

        private bool FindInferno()
        {
            if (_inferno == null) _inferno = FindAnyObjectByType<Inferno>();
            return _inferno != null;
        }

        private void RunOnGameTime() => SetUnscaledTime(false);

        private void SetUnscaledTime(bool on)
        {
            foreach (ParticleSystem system in Systems)
            {
                ParticleSystem.MainModule main = system.main;
                main.useUnscaledTime = on;
            }
        }

        // PlanetHit doesn't say where. The rock is still there until the end of the frame, no longer in play but not broken.
        private bool TryFindLandedRock(out Vector2 position)
        {
            if (_landedFrame != Time.frameCount) _landed.Clear();
            _landedFrame = Time.frameCount;
            foreach (Rock rock in FindObjectsByType<Rock>(FindObjectsSortMode.None))
            {
                if (rock.IsInPlay || rock.IsBroken || !_landed.Add(rock)) continue;
                position = rock.transform.position;
                return true;
            }
            position = default;
            return false;
        }

        // Grows slower than the rock, so the effect on a big one doesn't hide what is around it
        private static float EffectWidth(RockTypeDefinition rockType)
        {
            float rockWidth = 2f * (rockType != null ? rockType.Size : 1f);
            return Mathf.Min(Mathf.Sqrt(NormalWidth * rockWidth), MaxWidth);
        }

        // Particles turn clockwise
        private static float Turn(Vector2 from, Vector2 to) => -Vector2.SignedAngle(from, to);

        private void Slice(Vector2 position, Vector2 size, float turn, Color color)
        {
            var particle = new ParticleSystem.EmitParams
            {
                position = position,
                startSize3D = new Vector3(size.x, size.y, 1f),
                startColor = color,
                velocity = Vector3.zero,
                rotation = turn,
            };
            _slices.Emit(particle, 1);
        }

        private void Flash(Vector2 position, float size, Color outer, Color inner)
        {
            float turn = Random.Range(0f, 360f);
            Emit(_flashes, position, size, outer, Vector2.zero, turn);
            Emit(_flashCores, position, size * 0.6f, inner, Vector2.zero, turn + 14f);
        }

        private void Ring(Vector2 position, float size, Color color) =>
            Emit(_rings, position, size, color, Vector2.zero, Random.Range(0f, 360f));

        private void Sparks(Vector2 position, Vector2 direction, float spreadDeg, int count, float speed, Color color)
        {
            for (int i = 0; i < count; i++)
                Emit(_sparks, position, Random.Range(0.35f, 0.7f), color, Spread(direction, spreadDeg) * (speed * Random.Range(0.5f, 1.2f)), 0f);
        }

        // A direction within the spread, length 1
        private static Vector2 Spread(Vector2 direction, float spreadDeg)
        {
            if (direction.sqrMagnitude < 1e-6f) direction = Vector2.up;
            return Quaternion.Euler(0f, 0f, Random.Range(-0.5f, 0.5f) * spreadDeg) * direction.normalized;
        }

        private static void Emit(ParticleSystem system, Vector2 position, float size, Color color, Vector2 velocity, float turn)
        {
            var particle = new ParticleSystem.EmitParams
            {
                position = position,
                startSize = size,
                startColor = color,
                velocity = velocity,
                rotation = turn,
            };
            system.Emit(particle, 1);
        }
    }
}
