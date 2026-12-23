using KngChak.Ship;
using UnityEngine;

namespace KngChak.Sandbox
{
    /// <summary>
    /// Sandbox preview of the dragon ship (#80), as frames rendered from kc_dragon_realistic.blend:
    /// flaps in cruise, rolls in a boost, unfolds its wings after it. FlameView draws the flame, as in the game.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the ship has moved
    public class SandboxShipArt : MonoBehaviour
    {
        [SerializeField] private ShipController _ship;
        [SerializeField] private SpriteRenderer _body;

        [Header("Frames")]
        [SerializeField] private Sprite[] _cruise;
        [SerializeField] private Sprite[] _roll;   // the boost
        [SerializeField] private Sprite[] _unfold; // after the boost
        [SerializeField] private float _cruiseFps = 15f;
        [SerializeField] private float _rollFps = 30f;

        private bool _wasBoosting;
        private float _boostStart = float.NegativeInfinity;
        private float _boostEnd = float.NegativeInfinity;

        private void LateUpdate()
        {
            bool boosting = _ship.IsBoosting;
            if (boosting && !_wasBoosting) _boostStart = Time.time;
            if (!boosting && _wasBoosting) _boostEnd = Time.time;
            _wasBoosting = boosting;

            _body.sprite = BodyFrame(boosting);
        }

        private Sprite BodyFrame(bool boosting)
        {
            if (boosting) return _roll[Mathf.Min((int)((Time.time - _boostStart) * _rollFps), _roll.Length - 1)];
            int unfold = (int)Mathf.Min((Time.time - _boostEnd) * _cruiseFps, _unfold.Length);
            return unfold < _unfold.Length ? _unfold[unfold] : Loop(_cruise, _cruiseFps);
        }

        private static Sprite Loop(Sprite[] frames, float fps) => frames[(int)(Time.time * fps) % frames.Length];
    }
}
