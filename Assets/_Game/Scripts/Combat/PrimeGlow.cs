using UnityEngine;

namespace KngChak.Combat
{
    /// <summary>
    /// Added to a rock when the flame primes it. Tints the rock's sprite gold shifting to magenta.
    /// </summary>
    // shortcut: tints the whole sprite as a placeholder; swap for the prime mask overlay when area 4's art lands
    public class PrimeGlow : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
        private static readonly Color Magenta = new Color(1f, 0.2f, 0.8f);
        private const float ShiftSeconds = 0.6f; // time to go from gold to magenta and back is twice this

        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (_sr != null) _sr.color = Color.Lerp(Gold, Magenta, Mathf.PingPong(Time.time / ShiftSeconds, 1f));
        }
    }
}
