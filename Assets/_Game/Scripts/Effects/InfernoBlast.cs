using System;
using UnityEngine;

namespace KngChak.Effects
{
    /// <summary>
    /// The end of the Inferno (#84): it draws a breath, then blows apart in chunks. The run is already won and time is
    /// frozen by then, so it runs on unscaled time. ResultsScreen waits for it before it covers the arena.
    /// Lives on the GameEffects prefab, which adds the flashes and rings through <see cref="Burst"/>.
    /// </summary>
    public class InfernoBlast : MonoBehaviour
    {
        public const float Seconds = 2.1f; // until the last chunk has faded
        public static readonly float[] BurstTimes = { 0.3f, 0.72f, 1.15f }; // the blasts in kc_sfx_inferno_explode

        [SerializeField] private SpriteRenderer _fire;     // behind the chunks, pointing up
        [SerializeField] private SpriteRenderer[] _chunks; // together they are the whole boss
        [SerializeField, Min(0f)] private float _reach = 30f; // how far the chunks fly, in units
        [SerializeField, Min(0f)] private float _shake = 0.35f;

        private const float FadeFrom = 1.2f;
        private const float MaxStep = 0.05f; // a slow frame doesn't skip the start

        private Vector3[] _home;
        private float _age = float.PositiveInfinity;
        private int _bursts;

        /// <summary>Raised at each blast, with its number from 0.</summary>
        public event Action<int> Burst;

        public bool IsPlaying => _age < Seconds;

        /// <summary>Blows the boss up at <paramref name="position"/>. The planet is at 0,0 and the fire points away from it.</summary>
        public void Play(Vector2 position)
        {
            if (_home == null) _home = Array.ConvertAll(_chunks, chunk => chunk.transform.localPosition);
            transform.position = position;
            _fire.transform.rotation = Quaternion.LookRotation(Vector3.forward, position);
            _age = 0f;
            _bursts = 0;
            Draw();
        }

        public void Stop()
        {
            _age = float.PositiveInfinity;
            Draw();
        }

        private void Update()
        {
            if (IsPlaying) Tick(Mathf.Min(Time.unscaledDeltaTime, MaxStep));
        }

        /// <summary>Moves the blast on by <paramref name="dt"/> seconds. Public so tests can drive it.</summary>
        public void Tick(float dt)
        {
            if (!IsPlaying) return;
            _age += dt;
            while (_bursts < BurstTimes.Length && _age >= BurstTimes[_bursts]) Burst?.Invoke(_bursts++);
            Draw();
        }

        private void Draw()
        {
            bool on = IsPlaying;
            float flying = _age - BurstTimes[0]; // below 0: still drawing its breath
            _fire.enabled = on && flying < 0.35f;
            if (_fire.enabled)
            {
                // sucked in, then thrown out
                _fire.transform.localScale = Vector3.one * (flying < 0f ? Mathf.Lerp(0.8f, 1f, -flying / BurstTimes[0]) : 1f + flying * 1.5f);
                SetAlpha(_fire, 1f - Mathf.Max(0f, flying) / 0.35f);
            }

            float flown = on && flying > 0f ? 1f - Mathf.Exp(-2.4f * flying) : 0f; // fast at first
            float alpha = 1f - Mathf.InverseLerp(FadeFrom, Seconds, _age);
            for (int i = 0; i < _chunks.Length; i++)
            {
                SpriteRenderer chunk = _chunks[i];
                bool isCore = _home != null && _home[i].magnitude < 1f; // the middle chunk, which the last blast breaks
                chunk.enabled = on && !(isCore && _age >= BurstTimes[2]);
                if (!chunk.enabled) continue;
                Vector3 place = _home[i];
                if (flying < 0f)
                {
                    float shake = _shake * _age / BurstTimes[0];
                    place += new Vector3(Mathf.Sin(_age * 90f + i), Mathf.Cos(_age * 77f + i * 2f)) * shake;
                }
                // the outer chunks go farther than the middle one, and each one turns its own way
                float far = _reach * Mathf.Clamp01(_home[i].magnitude / 4f) * (0.75f + 0.25f * ((i * 3) % 4) / 3f);
                chunk.transform.localPosition = place + _home[i].normalized * (far * flown);
                chunk.transform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (60f + 25f * i) * flown);
                chunk.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, flown);
                SetAlpha(chunk, alpha);
            }
        }

        private static void SetAlpha(SpriteRenderer sprite, float alpha)
        {
            Color color = sprite.color;
            color.a = alpha;
            sprite.color = color;
        }
    }
}
