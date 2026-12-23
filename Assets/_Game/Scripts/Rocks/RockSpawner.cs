using UnityEngine;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using System.Collections.Generic;

namespace KngChak.Rocks
{
    /// <summary>
    /// Plays a WaveDefinition: spawns its rocks just outside the arena edge at random angles,
    /// never more than MaxInFlight at once. WaveDirector tells it which wave to play. It
    /// raises GameEvents.WaveStarted, and GameEvents.WaveCleared once every rock is spawned and gone.
    /// A rock that splits (cluster) leaves its pieces in the same wave, so they have to go too.
    /// So does the wave's bonus rock (golden), which comes on top of its rock count.
    /// The radar and threat chevron read ActiveRocks and SoonestImpact.
    /// </summary>
    public class RockSpawner : MonoBehaviour
    {

        [SerializeField] private Rock _rockPrefab;
        [SerializeField] private ArenaConfig _arena;

        [SerializeField, Min(0f)] private float _spawnMargin = 3f;

        private WaveDefinition _wave;   // the wave being played; null until the first StartWave
        private int _waveNumber;
        private float _timer;
        private int _spawned;      // rocks spawned so far in this wave
        private int _bonusIndex;   // the bonus rock comes together with this rock of the wave; -1: none
        private float _heading;    // degrees; where the first side of the section playing now is
        private bool _running;     // true from WaveStarted until WaveCleared or game over
        private PlanetHealth _planet;
        private readonly List<Rock> _rockInFlight = new List<Rock>();

        /// <summary>True from the start of a wave until it's cleared or the game is over.</summary>
        public bool IsPlaying => _running;

        /// <summary>
        /// Every rock in play now, in spawn order. Broken and landed rocks are already left out.
        /// This is a live view, not a copy: read it again each frame instead of keeping it.
        /// For each rock use RockType (dot colour), transform.position and TimeToImpact.
        /// </summary>
        public IReadOnlyList<Rock> ActiveRocks
        {
            get
            {
                RemoveGoneRocks();
                return _rockInFlight;
            }
        }

        /// <summary>
        /// The rock that will hit the planet first, or null when no rock is going to hit.
        /// A golden rock never counts: it does no damage.
        /// It can change from frame to frame, because rock types fall at different speeds.
        /// </summary>
        public Rock SoonestImpact
        {
            get
            {
                Rock soonest = null;
                float soonestTime = float.PositiveInfinity;
                foreach (Rock rock in ActiveRocks)
                {
                    if (rock.RockType != null && rock.RockType.PerfectOnly) continue;
                    float time = rock.TimeToImpact;
                    if (time >= soonestTime) continue;
                    soonest = rock;
                    soonestTime = time;
                }
                return soonest;
            }
        }

        private float SpawnRadius => _arena.ArenaRadius + _spawnMargin;

        // Rocks spawn on a ring around the planet; falls back to the spawner's own position if there is no planet.
        private Vector2 Center => _planet != null ? (Vector2)_planet.transform.position : (Vector2)transform.position;

        private void Awake()
        {
            if (_rockPrefab == null || _arena == null)
            {
                Debug.LogError("RockSpawner: assign Rock Prefab and Arena Config", this);
                enabled = false;
            }
        }

        private void Start()
        {
            _planet = FindAnyObjectByType<PlanetHealth>();
            if (_planet == null) Debug.Log("RockSpawner: no planet in the scene, spawning around the spawner", this);
        }

        private void OnEnable()
        {
            GameEvents.OnGameOver += StopWave;
            GameEvents.OnReturnedToTitle += StopWave;
        }

        private void OnDisable()
        {
            GameEvents.OnGameOver -= StopWave;
            GameEvents.OnReturnedToTitle -= StopWave;
        }

        // Update is called once per frame
        private void Update()
        {
            if (!_running) return;

            RemoveGoneRocks();
            if (_rockInFlight.Count == 0 && _spawned > 0) _timer = Mathf.Min(_timer, _wave.EmptyIntervalAfter(_spawned - 1));
            _timer -= Time.deltaTime;

            bool allSpawned = _spawned >= _wave.TotalRocks;
            if (!allSpawned && _timer <= 0f && _rockInFlight.Count < _wave.MaxInFlight)

            {
                _timer = _wave.IntervalAfter(_spawned);
                spawnRock();
            }

            if (allSpawned && _rockInFlight.Count == 0)
            {
                _running = false;
                int heal = _wave.ClearHeal;
                GameEvents.WaveHeal(heal);
                GameEvents.WaveCleared(_waveNumber);
                GameEvents.PlanetHealRequested(heal); // after WaveCleared, so it doesn't look like the last break's heal
            }

        }

        /// <summary>
        /// Clears any rocks left from the last run and plays <paramref name="wave"/> from its first rock.
        /// <paramref name="waveNumber"/> is its place in the run, starting at 1.
        /// </summary>
        public void StartWave(WaveDefinition wave, int waveNumber)
        {
            _wave = wave;
            _waveNumber = waveNumber;

            // only rocks: leave any sprite or helper a designer put under the spawner.
            // Deactivate first: Destroy waits for the end of the frame, and an old rock could still hit the planet this frame.
            foreach (Rock rock in GetComponentsInChildren<Rock>())
            {
                rock.gameObject.SetActive(false);
                Destroy(rock.gameObject);
            }
            _rockInFlight.Clear();

            _spawned = 0;
            _bonusIndex = wave.RollBonusIndex();
            _timer = 0f;   // first rock right away
            _running = true;
            GameEvents.WaveHint(wave.Hint);
            GameEvents.WaveStarted(_waveNumber);
        }

        /// <summary>
        /// Drops one more rock at <paramref name="position"/>, outside any wave: the Inferno sheds these.
        /// It counts like any other rock in play and splits if its type does.
        /// </summary>
        public Rock Shed(RockTypeDefinition type, Vector2 position) => AddRock(type, position);

        /// <summary>
        /// Lists a rock made somewhere else (the Inferno's plates and core) in ActiveRocks, so the radar and the aim assist see it.
        /// Whoever made it moves and removes it, but a game over clears it with the rest.
        /// </summary>
        public void Track(Rock rock) => _rockInFlight.Add(rock);

        // Game over, or back to the title: stop the wave and clear rocks still falling, so they don't sit behind the screen.
        // Doesn't disable the spawner: WaveDirector starts it again on the restart.
        private void StopWave()
        {
            _running = false;
            foreach (Rock rock in _rockInFlight)
            {
                if (rock != null) Destroy(rock.gameObject);
            }
            _rockInFlight.Clear();
        }

        // A rock stops counting once it hit the planet or broke (Destroy only applies at the end of the frame).
        private void RemoveGoneRocks() => _rockInFlight.RemoveAll(rock => rock == null || !rock.IsInPlay);

        private void spawnRock()
        {
            AddRock(_wave.TypeFor(_spawned), EdgePoint(NextAngle()));
            // on top of the wave's own rocks, so it may go over MaxInFlight like a cluster's pieces
            if (_spawned == _bonusIndex) AddRock(_wave.BonusRock, EdgePoint(Random.Range(0f, 360f)));
            _spawned++;
        }

        // The spawn point at this angle around the planet
        private Vector2 EdgePoint(float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SpawnRadius;
        }

        // Degrees around the planet for the next rock. Each section picks a new heading, so its sides can't be learned.
        private float NextAngle()
        {
            WaveSection section = _wave.SectionOf(_spawned, out int place);
            if (place == 0) _heading = Random.Range(0f, 360f);
            if (section.Sides == 0) return Random.Range(0f, 360f);

            float side = _heading + 360f / section.Sides * (place % section.Sides);
            float halfWidth = _wave.SideWidthDeg * 0.5f;
            return side + Random.Range(-halfWidth, halfWidth);
        }

        private Rock AddRock(RockTypeDefinition type, Vector2 position)
        {
            Rock rock = Instantiate(_rockPrefab, position, Quaternion.identity, transform);
            rock.Init(type);   // Rock.Break destroys the rock itself
            rock.Broken += () => Split(rock);
            _rockInFlight.Add(rock);
            return rock;
        }

        // Replaces a broken cluster with its pieces, spread evenly in a circle and flying apart.
        // Pieces aren't part of TotalRocks and may go over MaxInFlight, but new rocks wait until there is room again.
        private void Split(Rock rock)
        {
            RockTypeDefinition type = rock.RockType;
            // after a game over the list is empty: a rock still touched in that frame leaves no pieces
            if (!_rockInFlight.Contains(rock) || type == null || type.SplitInto == null) return;

            float startAngle = Random.Range(0f, Mathf.PI * 2f);
            float offset = Mathf.Max(0f, type.Size - type.SplitInto.Size); // pieces start inside the old rock's outline
            for (int i = 0; i < type.SplitCount; i++)
            {
                float angle = startAngle + i * Mathf.PI * 2f / type.SplitCount;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Rock piece = AddRock(type.SplitInto, (Vector2)rock.transform.position + direction * offset);
                piece.Fling(direction * type.SplitSpeed, type.SplitTime);
                piece.MakeSafe(type.SplitSafeTime); // the ship is right here, so let the piece fly clear first
            }
        }

        private void OnDrawGizmosSelected()
        {
            if(_arena == null) return ;
            // In Play mode Start already looked the planet up; only search the scene while editing.
            if (_planet == null && !Application.isPlaying) _planet = FindAnyObjectByType<PlanetHealth>();
            Gizmos.DrawWireSphere(Center, SpawnRadius);
        }
    };
}
