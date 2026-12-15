using System;
using System.Collections.Generic;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KngChak.UI
{
    /// <summary>
    /// The upgrade pick after a wave: "WAVE N CLEARED" and 1–3 cards in a row. One tap picks.
    /// Registers itself as GameFlow's IUpgradePick. Taps are ignored for 0.6 s after the cards appear, and a pick
    /// happens on release over the card the press started on. Everything runs on unscaled time (time is frozen).
    /// Builds its own canvas from code, so the prefab only needs this component, the fonts and the UpgradeManager.
    /// </summary>
    public class UpgradeCardScreen : MonoBehaviour, IUpgradePick
    {
        public const float TapDelay = 0.6f;
        public const float DealTime = 0.3f;    // all cards in, staggered
        public const float PulseTime = 0.25f;  // the picked card pulses before the screen closes
        public const float CardGap = 48f;

        [SerializeField] private GameFlow _flow;
        [SerializeField] private UpgradeManager _upgrades;
        [Tooltip("Atomic Age (the .ttf): the heading. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _displayFont;
        [Tooltip("Jost (the .ttf): card text. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        private GameObject _root;
        private RectTransform _row;
        private UnityEngine.UI.Text _heading;
        private readonly List<UpgradeCardView> _cards = new List<UpgradeCardView>();
        private float _openedAt;
        private int _pressed = -1;
        private int _picked = -1;
        private float _pickedAt;

        /// <summary>Raised when a card is picked, before the screen closes.</summary>
        public event Action<UpgradeDefinition> Picked;

        public bool IsShowing => _root != null && _root.activeSelf;
        public IReadOnlyList<UpgradeCardView> Cards => _cards;
        public string Heading => _heading != null ? _heading.text : null;

        // ── IUpgradePick ────────────────────────────────────────────

        public bool PickAfter(int wave) => _upgrades != null && _upgrades.Pool != null && wave <= _upgrades.Pool.LastPickAfterWave;

        public int EmptyPoolHeal => _upgrades != null && _upgrades.Pool != null ? _upgrades.Pool.EmptyPoolHeal : 0;

        public bool Open(int wave)
        {
            if (_upgrades == null) return false;
            return Show(wave, _upgrades.DrawOffer(), UpgradeManager.Stats.Stacks, Time.unscaledTime);
        }

        public void Close()
        {
            Build();
            _root.SetActive(false);
            foreach (var card in _cards) if (card != null) DestroyNow(card.gameObject);
            _cards.Clear();
            _pressed = _picked = -1;
        }

        // ── Showing and picking (public so tests can drive them) ────

        /// <summary>Shows these cards. False (nothing shown) when the offer is empty.</summary>
        public bool Show(int wave, IReadOnlyList<UpgradeDefinition> offer, Func<UpgradeDefinition, int> stacks, float now)
        {
            Build();
            Close();
            if (offer == null || offer.Count == 0) return false;

            _heading.text = $"WAVE {wave} CLEARED";
            float total = offer.Count * UpgradeCardView.Width + (offer.Count - 1) * CardGap;
            for (int i = 0; i < offer.Count; i++)
            {
                var view = UpgradeCardView.Create(_row, offer[i], stacks != null ? stacks(offer[i]) : 0, _uiFont, _uiFont);
                view.Rect.anchoredPosition = new Vector2(-total / 2f + UpgradeCardView.Width / 2f + i * (UpgradeCardView.Width + CardGap), 0f);
                _cards.Add(view);
            }
            _openedAt = now;
            _root.SetActive(true);
            Tick(now);
            return true;
        }

        /// <summary>A press on card <paramref name="index"/> (-1 = no card). Ignored during the tap delay.</summary>
        public void Press(int index, float now)
        {
            if (!IsShowing || _picked >= 0) return;
            _pressed = now - _openedAt >= TapDelay ? index : -1;
        }

        /// <summary>A release over card <paramref name="index"/>. Picks it if the press started on the same card.</summary>
        /// <returns>True if a card was picked.</returns>
        public bool Release(int index, float now)
        {
            if (!IsShowing || _picked >= 0) return false;
            bool pick = _pressed >= 0 && _pressed == index;
            _pressed = -1;
            if (!pick) return false;

            _picked = index;
            _pickedAt = now;
            var card = _cards[index].Definition;
            if (_upgrades != null) _upgrades.Take(card);
            Picked?.Invoke(card);
            return true;
        }

        /// <summary>Animates the deal and the pulse, and closes the screen once the pulse is over.</summary>
        public void Tick(float now)
        {
            if (!IsShowing) return;
            for (int i = 0; i < _cards.Count; i++)
            {
                // each card deals in a little after the one before it, rising into place
                float start = DealTime * 0.4f * i / Mathf.Max(1, _cards.Count - 1);
                float u = Mathf.Clamp01((now - _openedAt - start) / (DealTime * 0.6f));
                float ease = 1f - (1f - u) * (1f - u);
                var card = _cards[i];
                card.Group.alpha = _picked >= 0 && i != _picked ? 0.35f : ease;
                float scale = 1f;
                if (i == _picked)
                {
                    float p = Mathf.Clamp01((now - _pickedAt) / PulseTime);
                    scale = 1f + 0.08f * Mathf.Sin(p * Mathf.PI);
                }
                card.Rect.localScale = Vector3.one * scale;
                var pos = card.Rect.anchoredPosition;
                card.Rect.anchoredPosition = new Vector2(pos.x, -80f * (1f - ease));
            }

            if (_picked >= 0 && now - _pickedAt >= PulseTime)
            {
                Close();
                if (_flow != null) _flow.CompletePick();
            }
        }

        // ── Unity ───────────────────────────────────────────────────

        private void Awake()
        {
            if (_flow == null) _flow = FindFirstObjectByType<GameFlow>();
            if (_upgrades == null) _upgrades = FindFirstObjectByType<UpgradeManager>();
            if (_flow != null) _flow.UpgradePick = this;
            Build();
        }

        private void OnDestroy()
        {
            if (_flow != null && ReferenceEquals(_flow.UpgradePick, this)) _flow.UpgradePick = null;
        }

        private void Update()
        {
            if (!IsShowing) return;
            float now = Time.unscaledTime;
            var pointer = Pointer.current;
            if (pointer != null)
            {
                Vector2 at = pointer.position.ReadValue();
                if (pointer.press.wasPressedThisFrame) Press(CardAt(at), now);
                if (pointer.press.wasReleasedThisFrame) Release(CardAt(at), now);
            }
            Tick(now);
        }

        /// <summary>The card under a screen point, or -1.</summary>
        public int CardAt(Vector2 screenPoint)
        {
            for (int i = 0; i < _cards.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_cards[i].Rect, screenPoint, null)) return i;
            return -1;
        }

        // ── Building the UI ─────────────────────────────────────────

        public void Build()
        {
            if (_root != null) return;
            var canvas = UiBuild.Canvas(transform, "UpgradeCanvas", 60);   // over the HUD, under the pause menu
            var dim = UiBuild.Image(canvas, "UpgradePick", new Color(UiBuild.Space.r, UiBuild.Space.g, UiBuild.Space.b, 0.78f));
            UiBuild.Stretch(dim.rectTransform);
            _root = dim.gameObject;

            _heading = UiBuild.Text(dim.rectTransform, "Heading", "", _displayFont, 96, UiBuild.Ice);
            UiBuild.Place(_heading.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(1600f, 130f));

            _row = UiBuild.Rect(dim.rectTransform, "Cards");
            UiBuild.Place(_row, new Vector2(0.5f, 0.44f), Vector2.zero);
            _root.SetActive(false);
        }

        private static void DestroyNow(GameObject go)
        {
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }
    }
}
