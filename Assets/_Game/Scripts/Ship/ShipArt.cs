using KngChak.Flow;
using UnityEngine;

namespace KngChak.Ship
{
    /// <summary>
    /// The dragon's looks (#80), on the Ship prefab: it flaps in cruise, rolls with folded wings in a boost and
    /// opens them again after it. With the GOLD NOSE skin on, it shows the same frames with a golden head. FlameView draws its flame, and ShipController greys it while it's stunned.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the ship has updated
    [RequireComponent(typeof(ShipController))]
    public class ShipArt : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _body;

        [Header("Frames")]
        [SerializeField] private Sprite[] _cruise;
        [SerializeField] private Sprite[] _roll;   // the boost; holds its last frame until the boost ends
        [SerializeField] private Sprite[] _unfold; // after the boost
        [Header("The same frames with the GOLD NOSE skin")]
        [SerializeField] private Sprite[] _goldCruise;
        [SerializeField] private Sprite[] _goldRoll;
        [SerializeField] private Sprite[] _goldUnfold;

        [Header("Speed")]
        [SerializeField, Min(1f)] private float _cruiseFps = 15f;
        [SerializeField, Min(1f)] private float _rollFps = 30f;

        private ShipController _ship;
        private bool _wearsGold;
        private bool _wasBoosting;
        private float _boostStart;
        private float _boostEnd = float.NegativeInfinity;

        private const int PortraitFrame = 12; // wings evenly spread

        private void OnEnable()
        {
            Cosmetics.Changed += WearSkin;
            WearSkin();
        }

        private void OnDisable() => Cosmetics.Changed -= WearSkin;

        /// <summary>Puts on the nose skin the player chose.</summary>
        public void WearSkin() => _wearsGold = Cosmetics.Equipped(ShipPart.Nose) == Cosmetics.GoldNose;

        /// <summary>The dragon with its wings spread, nose up. For the skins screen.</summary>
        public Sprite Portrait(bool gold) => (gold ? _goldCruise : _cruise)[PortraitFrame];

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
            Sprite[] cruise = _wearsGold ? _goldCruise : _cruise;
            Sprite[] roll = _wearsGold ? _goldRoll : _roll;
            Sprite[] unfold = _wearsGold ? _goldUnfold : _unfold;
            if (boosting) return roll[Mathf.Min((int)((now - _boostStart) * _rollFps), roll.Length - 1)];
            float opened = (now - _boostEnd) * _cruiseFps;
            return opened < unfold.Length ? unfold[(int)opened] : cruise[(int)(now * _cruiseFps) % cruise.Length];
        }
    }
}
