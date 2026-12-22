using KngChak.Combat;
using KngChak.Ship;
using UnityEngine;

namespace KngChak.Sandbox
{
    /// <summary>
    /// Sandbox preview of the dragon ship (#80), as frames rendered from kc_dragon_realistic.blend:
    /// flaps in cruise, rolls in a boost, unfolds its wings after it. Also draws the hand-drawn flame at
    /// the reach of <see cref="FlamePush"/>, in place of FlameView's placeholder.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the ship has moved
    public class SandboxShipArt : MonoBehaviour
    {
        [SerializeField] private ShipController _ship;
        [SerializeField] private FlamePush _push;
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private SpriteRenderer _flame;

        [Header("Frames")]
        [SerializeField] private Sprite[] _cruise;
        [SerializeField] private Sprite[] _roll;   // the boost
        [SerializeField] private Sprite[] _unfold; // after the boost
        [SerializeField] private Sprite[] _flameCruise;
        [SerializeField] private Sprite[] _flameBoost;
        [SerializeField] private float _cruiseFps = 15f;
        [SerializeField] private float _rollFps = 30f;
        [SerializeField] private float _flameFps = 10f;

        [Header("Flame, in world units from the ship's centre")]
        [SerializeField] private float _flameStart = 1f;        // where the drawings start
        [SerializeField] private float _flameCruiseReach = 10f; // the reach they were drawn at
        [SerializeField] private float _flameBoostReach = 12f;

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
            DrawFlame(boosting);
        }

        private Sprite BodyFrame(bool boosting)
        {
            if (boosting) return _roll[Mathf.Min((int)((Time.time - _boostStart) * _rollFps), _roll.Length - 1)];
            int unfold = (int)Mathf.Min((Time.time - _boostEnd) * _cruiseFps, _unfold.Length);
            return unfold < _unfold.Length ? _unfold[unfold] : Loop(_cruise, _cruiseFps);
        }

        private void DrawFlame(bool boosting)
        {
            _flame.enabled = _push.IsOn;
            if (!_push.IsOn) return;

            _flame.sprite = Loop(boosting ? _flameBoost : _flameCruise, _flameFps);
            float drawn = boosting ? _flameBoostReach : _flameCruiseReach;
            float reach = _push.Reach;
            Transform ship = _ship.transform;
            _flame.transform.SetPositionAndRotation(ship.position - ship.up * _flameStart, ship.rotation);
            _flame.transform.localScale = new Vector3(reach / drawn, (reach - _flameStart) / (drawn - _flameStart), 1f);
        }

        private static Sprite Loop(Sprite[] frames, float fps) => frames[(int)(Time.time * fps) % frames.Length];
    }
}
