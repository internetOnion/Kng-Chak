using UnityEngine;
using KngChak.Data;
using KngChak.Flow;
using System.Collections.Generic;

namespace KngChak.Rocks
{
    /// <summary>
    /// Plays a WaveDefinition: spawns its rocks just outside the arena edge at random angles,
    /// never more than MaxInFlight at once. Starts the wave on GameEvents.RunStarted,
    /// raises GameEvents.WaveStarted, and GameEvents.WaveCleared once every rock is spawned and gone.
    /// </summary>
    public class RockSpawner : MonoBehaviour
    {

        [SerializeField] private Rock _rockPrefab;
        [SerializeField] private ArenaConfig _arena;
        [SerializeField] private WaveDefinition _wave;

        [SerializeField, Min(0f)] private float _spawnMargin = 3f;

        private float _timer;
        private int _spawned;      // rocks spawned so far in this wave
        private bool _running;     // true from WaveStarted until WaveCleared or game over
        private readonly List<Rock> _rockInFlight = new List<Rock>();
        private float SpawnRadius => _arena.ArenaRadius + _spawnMargin;




        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {

        }

        private void Awake()
        {
            if (_rockPrefab == null || _arena == null || _wave == null)
            {
                Debug.LogError("RockSpawner: assign Rock Prefab, Arena Config and Wave", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnRunStarted += StartWave;
            GameEvents.OnGameOver += StopWave;
        }

        private void OnDisable()
        {
            GameEvents.OnRunStarted -= StartWave;
            GameEvents.OnGameOver -= StopWave;
        }

        // Update is called once per frame
        private void Update()
        {
            if (!_running) return;

            _rockInFlight.RemoveAll(rock => rock == null || rock.IsBroken);
            _timer -= Time.deltaTime;

            bool allSpawned = _spawned >= _wave.TotalRocks;
            if (!allSpawned && _timer <= 0f && _rockInFlight.Count < _wave.MaxInFlight)

            {
                spawnRock();
                _timer = _wave.SpawnInterval;
            }

            if (allSpawned && _rockInFlight.Count == 0)
            {
                _running = false;
                GameEvents.WaveCleared();
            }

        }

        /// <summary>Clears any rocks left from the last run and starts the wave from its first rock.</summary>
        public void StartWave()
        {
            // only rocks: leave any sprite or helper a designer put under the spawner.
            // Deactivate first: Destroy waits for the end of the frame, and an old rock could still hit the planet this frame.
            foreach (Rock rock in GetComponentsInChildren<Rock>())
            {
                rock.gameObject.SetActive(false);
                Destroy(rock.gameObject);
            }
            _rockInFlight.Clear();

            _spawned = 0;
            _timer = 0f;   // first rock right away
            _running = true;
            GameEvents.WaveStarted(_wave.WaveNumber);
        }

        private void StopWave()
        {
            _running = false;
        }

        private void spawnRock()
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 position = direction * SpawnRadius;


            Rock rock = Instantiate(_rockPrefab, position, Quaternion.identity, transform);
            rock.Init(_wave.PickRockType());

            _rockInFlight.Add(rock);
            _spawned++;
        }

        private void OnDrawGizmosSelected()
        {
            if(_arena == null) return ;
            Gizmos.DrawWireSphere(transform.position, SpawnRadius);
        }
    };
}
