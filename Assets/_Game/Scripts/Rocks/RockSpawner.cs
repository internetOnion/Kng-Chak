using UnityEngine;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using System.Collections.Generic;

namespace KngChak.Rocks
{
    public class RockSpawner : MonoBehaviour
    {

        [SerializeField] private Rock _rockPrefab;
        [SerializeField] private ArenaConfig _arena;

        [Header("Tuning (moves to WaveDefinition in #17)")]
        [SerializeField, Min(1)] private int _maxInFlight = 4;
        [SerializeField, Min(0.1f)] private float _spawnInterval = 2f;
        [SerializeField, Min(0f)] private float _spawnMargin = 3f;

        private float _timer;
        private PlanetHealth _planet;
        private readonly List<Rock> _rockInFlight = new List<Rock>();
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
            GameEvents.OnGameOver += StopSpawning;
        }

        private void OnDisable()
        {
            GameEvents.OnGameOver -= StopSpawning;
        }

        private void StopSpawning()
        {
            enabled = false;

            // Clear rocks still falling so they don't land on the dead planet behind the game-over screen.
            foreach (Rock rock in _rockInFlight)
            {
                if (rock != null) Destroy(rock.gameObject);
            }
            _rockInFlight.Clear();
        }

        // Update is called once per frame
        private void Update()
        {
            // A rock stays counted until it is actually gone (hit the planet or destroyed on break).
            _rockInFlight.RemoveAll(rock => rock == null);
            _timer -= Time.deltaTime;

            if (_timer <= 0f && _rockInFlight.Count < _maxInFlight)

            {
                spawnRock();
                _timer = _spawnInterval;
            }

        }

        private void spawnRock()
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 position = Center + direction * SpawnRadius;


            Rock rock = Instantiate(_rockPrefab, position, Quaternion.identity, transform);
            rock.Broken += () => Destroy(rock.gameObject);

            _rockInFlight.Add(rock);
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
