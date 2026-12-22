using UnityEngine;

namespace KngChak.Sandbox
{
    /// <summary>
    /// Sandbox preview of the background art (#86): the nebula follows the camera with a slow drift,
    /// and the star layers lag behind it for parallax.
    /// </summary>
    [DefaultExecutionOrder(100)] // after ArenaCamera has moved
    public class SandboxBackdrop : MonoBehaviour
    {
        [SerializeField] private Transform _camera;
        [SerializeField] private Transform _nebula;
        [SerializeField] private Transform _starsFar;
        [SerializeField] private Transform _starsNear;

        [Tooltip("How far a star layer slides across the screen when the camera moves 1 unit.")]
        [SerializeField, Range(0f, 1f)] private float _farParallax = 0.12f;
        [SerializeField, Range(0f, 1f)] private float _nearParallax = 0.3f;

        [SerializeField] private float _driftDistance = 4f;
        [SerializeField] private float _driftSeconds = 90f; // one slow lap

        private void LateUpdate()
        {
            Vector2 cam = _camera.position;
            float angle = Time.time / _driftSeconds * 2f * Mathf.PI;
            _nebula.position = cam + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * _driftDistance;
            _starsFar.position = cam * (1f - _farParallax);
            _starsNear.position = cam * (1f - _nearParallax);
        }
    }
}
