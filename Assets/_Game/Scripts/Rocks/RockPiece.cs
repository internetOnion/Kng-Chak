using KngChak.Flow;
using UnityEngine;

namespace KngChak.Rocks
{
    /// <summary>A piece of a broken rock: flies off, spins, fades out and removes itself. Only for show, it hits nothing.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class RockPiece : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Vector2 _velocity;
        private float _spinDeg; // per second
        private float _seconds;
        private float _left;

        // time is frozen on the title, so a piece still flying would hang there
        private void OnEnable() => GameEvents.OnReturnedToTitle += Remove;
        private void OnDisable() => GameEvents.OnReturnedToTitle -= Remove;
        private void Remove() => Destroy(gameObject);

        public void Launch(Vector2 velocity, float spinDeg, float seconds)
        {
            _sr = GetComponent<SpriteRenderer>();
            _velocity = velocity;
            _spinDeg = spinDeg;
            _seconds = seconds;
            _left = seconds;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
            if (_left <= 0f) Destroy(gameObject);
        }

        /// <summary>Moves, turns and fades the piece by <paramref name="dt"/> seconds.</summary>
        public void Tick(float dt)
        {
            _left -= dt;
            transform.position += (Vector3)(_velocity * dt);
            transform.Rotate(0f, 0f, _spinDeg * dt);
            Color color = _sr.color;
            color.a = Mathf.Clamp01(_left / _seconds);
            _sr.color = color;
        }
    }
}
