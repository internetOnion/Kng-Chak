using KngChak.Rocks;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Added to a rock when the flame primes it. Lights the rock's cracks gold shifting to magenta,
    /// blinks when the prime is about to wear off, then turns them off.
    /// A rock without crack art gets its whole sprite tinted instead.
    /// </summary>
    public class PrimeGlow : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
        private static readonly Color Magenta = new Color(1f, 0.2f, 0.8f);
        private const float ShiftSeconds = 0.6f; // time to go from gold to magenta and back is twice this
        private const float BlinkWindow = 2f;    // blink during the last seconds of the prime
        private const float BlinkSeconds = 0.15f; // time the glow stays on, then off

        private Rock _rock;
        private SpriteRenderer _sr;
        private RockArt _art;  // null: no crack art
        private Color _normal; // the rock's tint before the glow

        private void Awake()
        {
            _rock = GetComponent<Rock>();
            _sr = GetComponent<SpriteRenderer>();
            _art = GetComponent<RockArt>();
            if (_sr != null) _normal = _sr.color;
        }

        private void Update()
        {
            if (_sr == null) return;

            float left = _rock.PrimeTimeLeft;
            bool blinkedOff = left < BlinkWindow && Mathf.Repeat(left, 2f * BlinkSeconds) < BlinkSeconds;
            Color glow = Color.Lerp(Gold, Magenta, Mathf.PingPong(Time.time / ShiftSeconds, 1f));
            SpriteRenderer cracks = _art != null ? _art.Cracks : null;
            if (cracks != null)
            {
                cracks.enabled = !blinkedOff;
                cracks.color = glow;
            }
            else _sr.color = blinkedOff ? _normal : glow;
            if (!_rock.IsPrimed) enabled = false; // left is 0 here, so the glow is already off
        }
    }
}
