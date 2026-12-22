using KngChak.Combat;
using KngChak.Flow;
using UnityEngine;

namespace KngChak.Ship
{
    /// <summary>
    /// The dragon's looks (#80), on the Ship prefab: it flaps in cruise, rolls with folded wings in a boost and
    /// opens them again after it. A lance of light grows on its snout while the spear is out.
    /// ShipController tints it grey while it's stunned.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the ship and the spear have updated
    public class ShipArt : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _body;

        [Header("Frames")]
        [SerializeField] private Sprite[] _cruise;
        [SerializeField] private Sprite[] _roll;   // the boost; holds its last frame until the boost ends
        [SerializeField] private Sprite[] _unfold; // after the boost
        [SerializeField, Min(1f)] private float _cruiseFps = 15f;
        [SerializeField, Min(1f)] private float _rollFps = 30f;

        [Header("Spear")]
        [SerializeField] private SpriteRenderer _spear; // on the snout, pointing forward
        [SerializeField] private Color _spearColor = new Color32(0xff, 0xf0, 0xc0, 0xff);
        [SerializeField] private Color _goldNose = new Color32(0xff, 0xb8, 0x20, 0xff); // the GOLD NOSE skin
        [SerializeField, Min(0.01f)] private float _spearSeconds = 0.08f; // to grow or shrink

        private ShipController _ship;
        private ShipRam _ram;
        private bool _wasBoosting;
        private float _boostStart;
        private float _boostEnd = float.NegativeInfinity;
        private float _spearLength; // 0–1

        private void Awake() => Find();

        private void OnEnable()
        {
            GameEvents.OnRunStarted += WearSkin;
            WearSkin();
        }

        private void OnDisable() => GameEvents.OnRunStarted -= WearSkin;

        private void LateUpdate() => Refresh(Time.time, Time.deltaTime);

        /// <summary>Shows the right frame and spear at <paramref name="now"/> seconds.</summary>
        public void Refresh(float now, float dt)
        {
            Find();
            bool boosting = _ship.IsBoosting;
            if (boosting && !_wasBoosting) _boostStart = now;
            if (!boosting && _wasBoosting) _boostEnd = now;
            _wasBoosting = boosting;
            _body.sprite = Frame(boosting, now);

            _spearLength = Mathf.MoveTowards(_spearLength, _ram.IsSpearOut ? 1f : 0f, dt / _spearSeconds);
            _spear.enabled = _spearLength > 0f;
            _spear.transform.localScale = new Vector3(Mathf.Lerp(0.5f, 1f, _spearLength), _spearLength, 1f);
        }

        private Sprite Frame(bool boosting, float now)
        {
            if (boosting) return _roll[Mathf.Min((int)((now - _boostStart) * _rollFps), _roll.Length - 1)];
            float opened = (now - _boostEnd) * _cruiseFps;
            return opened < _unfold.Length ? _unfold[(int)opened] : _cruise[(int)(now * _cruiseFps) % _cruise.Length];
        }

        private void WearSkin()
        {
            _spear.color = Cosmetics.Equipped(ShipPart.Nose) == "nose_gold" ? _goldNose : _spearColor;
        }

        // Awake doesn't run in edit-mode tests, so look them up here too
        private void Find()
        {
            if (_ship != null) return;
            _ship = GetComponent<ShipController>();
            _ram = GetComponent<ShipRam>();
        }
    }
}
