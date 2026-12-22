using UnityEngine;

namespace KngChak.Arena
{
    /// <summary>
    /// The space behind the game (#86): the nebula follows the camera with a slow drift, and the two star layers
    /// lag behind it for parallax. Adds itself to any scene with an ArenaCamera, from Resources/Backdrop.
    /// </summary>
    [DefaultExecutionOrder(100)] // after ArenaCamera has moved
    public class Backdrop : MonoBehaviour
    {
        public const string PrefabPath = "Backdrop"; // in a Resources folder

        [SerializeField] private SpriteRenderer _nebula;
        [SerializeField] private Transform _starsFar;
        [SerializeField] private Transform _starsNear;

        [Tooltip("How far a star layer slides across the screen when the camera moves 1 unit.")]
        [SerializeField, Range(0f, 1f)] private float _farParallax = 0.12f;
        [SerializeField, Range(0f, 1f)] private float _nearParallax = 0.3f;

        [SerializeField, Min(0f)] private float _driftDistance = 4f;
        [SerializeField, Min(1f)] private float _driftSeconds = 90f; // one slow lap

        private Camera _camera;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<ArenaCamera>() == null || FindAnyObjectByType<Backdrop>() != null) return;
            var prefab = Resources.Load<Backdrop>(PrefabPath);
            if (prefab != null) Instantiate(prefab).name = prefab.name;
        }

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) Follow(_camera.transform.position, _camera.orthographicSize, _camera.aspect, Time.time);
        }

        /// <summary>Places every layer for a camera at <paramref name="cam"/>.</summary>
        public void Follow(Vector2 cam, float halfHeight, float aspect, float time)
        {
            float angle = time / _driftSeconds * 2f * Mathf.PI;
            _nebula.transform.position = cam + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * _driftDistance;

            // grow the nebula on extra wide or tall screens, so its edge never shows
            Vector2 half = _nebula.sprite.bounds.extents;
            float need = Mathf.Max((halfHeight * aspect + _driftDistance) / half.x, (halfHeight + _driftDistance) / half.y);
            _nebula.transform.localScale = Vector3.one * Mathf.Max(1f, need);

            _starsFar.position = cam * (1f - _farParallax);
            _starsNear.position = cam * (1f - _nearParallax);
        }
    }
}
