using UnityEngine;

namespace KngChak.Ship
{
    /// <summary>
    /// The dragon's looks (#80), on the Ship prefab: it flaps in cruise, rolls with folded wings and a golden head in
    /// a boost, and opens them again after it. FlameView draws its flame, and ShipController greys it while it's stunned.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the ship has updated
    [RequireComponent(typeof(ShipController))]
    public class ShipArt : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _body;

        [Header("Frames")]
        [SerializeField] private Sprite[] _cruise;
        [SerializeField] private Sprite[] _roll;   // the boost, with a golden head; holds its last frame until the boost ends
        [SerializeField] private Sprite[] _unfold; // after the boost
        [SerializeField, Min(1f)] private float _cruiseFps = 15f;
        [SerializeField, Min(1f)] private float _rollFps = 30f;

        private ShipController _ship;
        private bool _wasBoosting;
        private float _boostStart;
        private float _boostEnd = float.NegativeInfinity;

        private const int PortraitFrame = 12; // wings evenly spread

        /// <summary>The dragon with its wings spread, nose up. For the skins screen.</summary>
        public Sprite Portrait => _cruise[PortraitFrame];

        private void LateUpdate() => Refresh(Time.time);

        /// <summary>Shows the right frame at <paramref name="now"/> seconds.</summary>
        public void Refresh(float now)
        {
            if (_ship == null) _ship = GetComponent<ShipController>();
            bool boosting = _ship.IsBoosting;
            if (boosting && !_wasBoosting) _boostStart = now;
            if (!boosting && _wasBoosting) _boostEnd = now;
            _wasBoosting = boosting;
            _body.sprite = Frame(boosting, now);
        }

        private Sprite Frame(bool boosting, float now)
        {
            if (boosting) return _roll[Mathf.Min((int)((now - _boostStart) * _rollFps), _roll.Length - 1)];
            float opened = (now - _boostEnd) * _cruiseFps;
            return opened < _unfold.Length ? _unfold[(int)opened] : _cruise[(int)(now * _cruiseFps) % _cruise.Length];
        }
    }
}
