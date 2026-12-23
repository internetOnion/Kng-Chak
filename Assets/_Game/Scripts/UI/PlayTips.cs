using System;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Ship;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// A one-line tip at the bottom of the screen the first time something happens: a rock glows, a cold break, a planet hit,
    /// an empty tank, the first orbit, the first combo. Each tip shows once per device.
    /// Only one message is up at a time, the wave banner included. A tip that finds the place taken, or is cut off by the
    /// banner, isn't used up: it shows the next time its moment comes.
    /// Runs on game time, so a tip waits while the game is paused.
    /// </summary>
    public class PlayTips : MonoBehaviour
    {
        /// <summary>The names are saved on the device, so don't rename them.</summary>
        public enum Tip { GlowingRock, ColdBreak, PlanetHit, LowFuel, Orbit, Combo }

        [Tooltip("Jost (the .ttf). Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        public const float Hold = 3f;      // seconds a tip stays up
        public const float FadeTime = 0.3f;
        public const float Gap = 1.5f;     // quiet seconds before another tip may show

        private GameFlow _flow;
        private ShipController _ship;
        private Hud _hud;
        private CanvasGroup _group;
        private Text _text;
        private Tip _tip;
        private float _age = float.MaxValue;
        private bool _couldBoost = true;
        private bool _wasInOrbit;

        /// <summary>The tip on screen, or empty.</summary>
        public string Showing => _age < Hold ? _text.text : "";

        private bool BannerIsUp
        {
            get
            {
                if (_hud == null) _hud = GetComponent<Hud>();
                return _hud != null && _hud.Banner != null && _hud.Banner.IsShowing;
            }
        }

        // ── Which tips were seen ────────────────────────────────────

        private static string Key(Tip tip) => Settings.KeyPrefix + "tip." + tip;
        public static bool WasSeen(Tip tip) => PlayerPrefs.GetInt(Key(tip), 0) == 1;

        /// <summary>Makes every tip show again.</summary>
        public static void ForgetAll()
        {
            foreach (Tip tip in Enum.GetValues(typeof(Tip))) PlayerPrefs.DeleteKey(Key(tip));
        }

        public static string TextFor(Tip tip) => tip switch
        {
            Tip.GlowingRock => "GLOWING! BOOST INTO IT",
            Tip.ColdBreak => "COLD BREAK! HEAT ROCKS FIRST",
            Tip.PlanetHit => "BREAK HOT ROCKS TO HEAL THE PLANET",
            Tip.LowFuel => "LOW FUEL! ORBIT TO REFILL FASTER",
            Tip.Orbit => "STEER AWAY QUICKLY TO SLINGSHOT",
            _ => "BREAK ANOTHER BEFORE THE BAR RUNS OUT",
        };

        /// <summary>Shows <paramref name="tip"/> if it is new and nothing else is up. Returns true when it does.</summary>
        public bool TryShow(Tip tip)
        {
            bool playing = _flow == null || _flow.Current == GameFlow.State.Playing;
            if (!playing || BannerIsUp || _age < Hold + Gap || WasSeen(tip)) return false;
            Build();
            _tip = tip;
            _text.text = TextFor(tip);
            _age = 0f;
            Apply();
            PlayerPrefs.SetInt(Key(tip), 1);
            PlayerPrefs.Save();
            return true;
        }

        // ── Events (public so tests can drive them) ─────────────────

        public void RockPrimed() => TryShow(Tip.GlowingRock);
        public void PlanetHit(int damage) => TryShow(Tip.PlanetHit);

        public void RockBroken(BreakKind kind, RockTypeDefinition type, Vector2 position)
        {
            if (kind == BreakKind.Ram) TryShow(Tip.ColdBreak);
        }

        public void ComboChanged(int count)
        {
            if (count == 2) TryShow(Tip.Combo);   // the counter and its bar just appeared
        }

        public void ResetRun()
        {
            _age = float.MaxValue;
            _couldBoost = true;
            _wasInOrbit = false;
            Build();
            Apply();
        }

        /// <summary>Moves the tip on by <paramref name="dt"/> seconds.</summary>
        public void Tick(float dt)
        {
            if (_age == float.MaxValue) return;
            if (_age < Hold && BannerIsUp)
            {
                PlayerPrefs.DeleteKey(Key(_tip));   // cut off, so it may come back
                _age = float.MaxValue;
                Apply();
                return;
            }
            _age += dt;
            if (_age >= Hold + Gap) _age = float.MaxValue;
            Apply();
        }

        // ── Unity ───────────────────────────────────────────────────

        private void Awake()
        {
            _flow = FindFirstObjectByType<GameFlow>();
            _ship = FindFirstObjectByType<ShipController>();
            Build();
        }

        private void OnEnable()
        {
            GameEvents.OnRockPrimed += RockPrimed;
            GameEvents.OnRockBroken += RockBroken;
            GameEvents.OnPlanetHit += PlanetHit;
            GameEvents.OnComboChanged += ComboChanged;
            GameEvents.OnRunStarted += ResetRun;
            if (_flow == null) return;
            _flow.StateChanged += ShowFor;
            ShowFor(_flow.Current);
        }

        private void OnDisable()
        {
            GameEvents.OnRockPrimed -= RockPrimed;
            GameEvents.OnRockBroken -= RockBroken;
            GameEvents.OnPlanetHit -= PlanetHit;
            GameEvents.OnComboChanged -= ComboChanged;
            GameEvents.OnRunStarted -= ResetRun;
            if (_flow != null) _flow.StateChanged -= ShowFor;
        }

        // Off on the title, results and pause menu; a paused tip carries on afterwards
        private void ShowFor(GameFlow.State state) => _group.gameObject.SetActive(state == GameFlow.State.Playing);

        private void Update()
        {
            Tick(Time.deltaTime);
            if (_ship == null || Time.deltaTime <= 0f) return;

            if (_couldBoost && !_ship.CanBoost) TryShow(Tip.LowFuel);
            _couldBoost = _ship.CanBoost;
            if (!_wasInOrbit && _ship.IsInOrbit) TryShow(Tip.Orbit);
            _wasInOrbit = _ship.IsInOrbit;
        }

        private void Apply()
        {
            if (_group == null) return;
            _group.alpha = _age >= Hold ? 0f : Mathf.Clamp01(Mathf.Min(_age, Hold - _age) / FadeTime);
        }

        /// <summary>Makes the canvas once. Safe to call again.</summary>
        public void Build()
        {
            if (_group != null) return;
            var canvas = UiBuild.Canvas(transform, "TipCanvas", 3);   // under the touch controls (4)
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            raycaster.enabled = false;   // taps go through to the ship
            if (Application.isPlaying) Destroy(raycaster);
            _group = canvas.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = _group.interactable = false;

            // plain words with a dark edge and no box, so rocks stay visible behind them;
            // between the thumbs, above the strip where the threat arrow moves
            _text = UiBuild.Text(canvas, "Tip", "", _uiFont, 34, UiBuild.Ice);
            UiBuild.Place(_text.rectTransform, new Vector2(0.5f, 0f), new Vector2(780f, 50f)).anchoredPosition = new Vector2(0f, 165f);
            var edge = _text.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.03f, 0.03f, 0.1f, 0.85f);
            edge.effectDistance = new Vector2(2f, -2f);
            Apply();
        }
    }
}
