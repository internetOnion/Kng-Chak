using KngChak.Rocks;
using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Added to a rock when the flame primes it. Tints the rock's sprite gold shifting to magenta,
    /// blinks when the prime is about to wear off, then puts the rock's own tint back.
    /// </summary>
    // shortcut: tints the whole sprite as a placeholder; swap for the prime mask overlay when area 4's art lands
    public class PrimeGlow : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
        private static readonly Color Magenta = new Color(1f, 0.2f, 0.8f);
        private const float ShiftSeconds = 0.6f; // time to go from gold to magenta and back is twice this
        private const float BlinkWindow = 2f;    // blink during the last seconds of the prime
        private const float BlinkSeconds = 0.15f; // time the glow stays on, then off

        private Rock _rock;
        private SpriteRenderer _sr;
        private Color _normal; // the rock's tint before the glow

        private void Awake()
        {
            _rock = GetComponent<Rock>();
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _normal = _sr.color;
        }

        private void Update()
        {
            if (_sr == null) return;

            float left = _rock.PrimeTimeLeft;
            bool blinkedOff = left < BlinkWindow && Mathf.Repeat(left, 2f * BlinkSeconds) < BlinkSeconds;
            _sr.color = blinkedOff ? _normal : Color.Lerp(Gold, Magenta, Mathf.PingPong(Time.time / ShiftSeconds, 1f));
            if (!_rock.IsPrimed) enabled = false; // left is 0 here, so the normal tint is already back
        }
    }
}
