using KngChak.Flow;
using KngChak.Ship;
using UnityEngine;
using UnityEngine.UI;

namespace KngChak.UI
{
    /// <summary>
    /// Shows the touch controls while playing by touch: the stick on the left, which moves to where the thumb lands,
    /// and the boost ring on the right, dimmed when there is too little fuel. With the thumb lifted it says the ship is braking.
    /// Only a picture: ShipInput reads the fingers, and anywhere on each half of the screen still works.
    /// Builds its own canvas from code, without a raycaster, so taps go through to the ship.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        [Tooltip("Jost (the .ttf): the labels. Empty or missing = Unity's built-in font.")]
        [SerializeField] private Font _uiFont;

        private const float RestFromSide = 0.22f;    // where the rings rest, as fractions of the screen height
        private const float RestFromBottom = 0.24f;
        private const float BoostSize = 0.16f;
        private const float RestAlpha = 0.4f;
        private const float HeldAlpha = 0.75f;
        private const float NoFuelAlpha = 0.18f;
        private const float PulseTime = 0.25f;

        private GameFlow _flow;
        private ShipInput _input;
        private ShipController _ship;
        private RectTransform _canvas;
        private Image _stick;
        private Image _knob;
        private Image _boost;
        private Image _boostDot;
        private Text _stickLabel;
        private Text _boostLabel;
        private bool _hasSteered;
        private bool _wasBoosting;
        private float _pulseLeft;

        public bool IsShowing => _canvas != null && _canvas.gameObject.activeSelf;
        public string StickLabel => _stickLabel.text;
        public float BoostAlpha => _boost.color.a;
        public Vector2 StickAt => _stick.rectTransform.anchoredPosition;
        public Vector2 KnobAt => _knob.rectTransform.anchoredPosition;
        public float StickSize => _stick.rectTransform.sizeDelta.x;

        private void Awake()
        {
            _flow = FindFirstObjectByType<GameFlow>();
            _input = FindFirstObjectByType<ShipInput>();
            _ship = FindFirstObjectByType<ShipController>();
            Build();
        }

        private void LateUpdate()
        {
            bool playing = _flow == null || _flow.Current == GameFlow.State.Playing;
            bool show = playing && _input != null && _input.IsTouch;
            _canvas.gameObject.SetActive(show);
            if (!show) return;

            bool boosting = _ship != null && _ship.IsBoosting;
            if (boosting && !_wasBoosting) _pulseLeft = PulseTime;
            _wasBoosting = boosting;
            _pulseLeft = Mathf.Max(0f, _pulseLeft - Time.deltaTime);

            ShowStick(_input.IsStickHeld, _input.StickOrigin, _input.StickPosition, _input.StickRadius);
            ShowBoost(_ship == null || _ship.CanBoost);
        }

        /// <summary>
        /// Draws the stick. While <paramref name="held"/> it sits where the finger landed, with the knob under the finger
        /// but never outside the ring. Positions are in screen pixels, the radius a fraction of the screen height.
        /// </summary>
        public void ShowStick(bool held, Vector2 origin, Vector2 finger, float radius)
        {
            Build();
            _hasSteered |= held;
            Rect safe = Screen.safeArea;
            if (!held) origin = finger = new Vector2(safe.xMin + RestFromSide * Screen.height, safe.yMin + RestFromBottom * Screen.height);
            Vector2 drag = Vector2.ClampMagnitude(finger - origin, radius * Screen.height);

            Put(_stick, origin, radius * 2f);
            Put(_knob, origin + drag, radius * 0.9f);
            _stick.color = WithAlpha(UiBuild.Atmos, held ? HeldAlpha : RestAlpha);
            _knob.color = WithAlpha(UiBuild.Ice, held ? HeldAlpha : RestAlpha);
            _stickLabel.text = held ? "" : _hasSteered ? "BRAKING" : "STEER";
            PutLabel(_stickLabel, _stick);
        }

        public void ShowBoost(bool enoughFuel)
        {
            Build();
            Rect safe = Screen.safeArea;
            var at = new Vector2(safe.xMax - RestFromSide * Screen.height, safe.yMin + RestFromBottom * Screen.height);
            float pulse = 1f + 0.25f * _pulseLeft / PulseTime;
            float alpha = _pulseLeft > 0f ? HeldAlpha : enoughFuel ? RestAlpha : NoFuelAlpha;
            Put(_boost, at, BoostSize * pulse);
            Put(_boostDot, at, BoostSize * 0.55f);
            _boost.color = WithAlpha(UiBuild.Ember, alpha);
            _boostDot.color = WithAlpha(UiBuild.Ice, alpha);
            _boostLabel.color = WithAlpha(UiBuild.Ice, Mathf.Min(1f, alpha * 2f));
            PutLabel(_boostLabel, _boost);
        }

        /// <summary>Makes the canvas once. Safe to call again.</summary>
        public void Build()
        {
            if (_canvas != null) return;
            _canvas = UiBuild.Canvas(transform, "TouchControlsCanvas", 4);   // under the callouts (5) and the HUD (10)
            var raycaster = _canvas.GetComponent<GraphicRaycaster>();
            raycaster.enabled = false;   // off for this frame too: Destroy waits until its end
            if (Application.isPlaying) Destroy(raycaster);
            _stick = Shape("Stick", UiShapes.Ring);
            _knob = Shape("Knob", UiShapes.Circle);
            _boost = Shape("Boost", UiShapes.Ring);
            _boostDot = Shape("BoostDot", UiShapes.Circle);
            _stickLabel = UiBuild.Text(_canvas, "StickLabel", "", _uiFont, 32, WithAlpha(UiBuild.Ice, RestAlpha * 2f));
            _boostLabel = UiBuild.Text(_canvas, "BoostLabel", "BOOST", _uiFont, 32, UiBuild.Ice);
            _canvas.gameObject.SetActive(false);
        }

        private Image Shape(string name, Sprite sprite)
        {
            var image = UiBuild.Image(_canvas, name, Color.white);
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        // From screen pixels to the canvas; the size is a fraction of the screen height
        private void Put(Image image, Vector2 pixels, float size)
        {
            Vector2 canvas = _canvas.rect.size;
            var at = new Vector2(pixels.x / Screen.width - 0.5f, pixels.y / Screen.height - 0.5f);
            UiBuild.Place(image.rectTransform, new Vector2(0.5f, 0.5f), Vector2.one * (size * canvas.y)).anchoredPosition = at * canvas;
        }

        private static void PutLabel(Text label, Image under)
        {
            RectTransform ring = under.rectTransform;
            UiBuild.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(300f, 44f)).anchoredPosition =
                ring.anchoredPosition - new Vector2(0f, ring.sizeDelta.y * 0.5f + 30f);
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
