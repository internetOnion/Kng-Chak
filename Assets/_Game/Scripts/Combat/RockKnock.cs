using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Added to a rock when the soft nose bumps it. Slides the rock away, slowing to a stop,
    /// while Rock keeps falling it toward the planet.
    /// </summary>
    public class RockKnock : MonoBehaviour
    {
        private Vector2 _velocity;
        private float _time;
        private float _timeLeft;

        /// <summary>Starts a slide at <paramref name="velocity"/> that stops after <paramref name="time"/> seconds.</summary>
        public void Begin(Vector2 velocity, float time)
        {
            _velocity = velocity;
            _time = time;
            _timeLeft = time;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Moves the rock for <paramref name="dt"/> seconds of the slide.</summary>
        public void Tick(float dt)
        {
            if (_timeLeft <= 0f) return;
            transform.position += (Vector3)(_velocity * (_timeLeft / _time * dt));
            _timeLeft -= dt;
        }
    }
}
