using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// The planet's HP as a bar, with the shield (#63) laid over it from the left.
    /// Built by Hud; the maths is in static methods so it can be tested without a scene.
    /// </summary>
    public class HpBar : MonoBehaviour
    {
        public const int MaxHP = 100;
        public const int LowHP = 30;          // at or below this the bar turns ember red
        public const float FlashTime = 0.15f; // a hit flashes the fill white this long

        public static readonly Color Healthy = new Color32(0x5c, 0xb8, 0x5a, 0xff); // Ember land, brighter to read on the dark bar
        public static readonly Color Low = new Color32(0xff, 0x5a, 0x1f, 0xff);     // heat soft
        public static readonly Color Shield = new Color32(0x4f, 0xd8, 0xe8, 0xff);  // atmosphere
        public static readonly Color Track = new Color(1f, 1f, 1f, 0.15f);

        private RectTransform _hpFill;
        private Image _hpImage;
        private RectTransform _shieldFill;
        private float _flash;

        public int HP { get; private set; } = MaxHP;
        public int ShieldAmount { get; private set; }

        /// <summary>How far across the bar HP and shield reach, each 0–1 of the bar's width.</summary>
        public static (float hp, float shield) Widths(int hp, int shield)
        {
            float h = Mathf.Clamp(hp, 0, MaxHP) / (float)MaxHP;
            float s = Mathf.Clamp(shield, 0, MaxHP) / (float)MaxHP;
            return (h, s);
        }

        /// <summary>The fill colour for this much HP, before any hit flash.</summary>
        public static Color FillColor(int hp) => hp <= LowHP ? Low : Healthy;

        /// <summary>Called by Hud once it has made the images.</summary>
        public void Init(RectTransform hpFill, Image hpImage, RectTransform shieldFill)
        {
            _hpFill = hpFill;
            _hpImage = hpImage;
            _shieldFill = shieldFill;
            Refresh();
        }

        public void SetHP(int hp)
        {
            if (hp < HP) _flash = FlashTime;
            HP = hp;
            Refresh();
        }

        public void SetShield(int shield)
        {
            ShieldAmount = shield;
            Refresh();
        }

        private void Update()
        {
            if (_flash <= 0f) return;
            _flash -= Time.deltaTime;
            Refresh();
        }

        private void Refresh()
        {
            var (h, s) = Widths(HP, ShieldAmount);
            if (_hpFill != null) _hpFill.anchorMax = new Vector2(h, 1f);
            if (_hpImage != null) _hpImage.color = _flash > 0f ? Color.white : FillColor(HP);
            if (_shieldFill != null)
            {
                _shieldFill.anchorMax = new Vector2(s, 1f);
                _shieldFill.gameObject.SetActive(s > 0f);
            }
        }
    }
}
