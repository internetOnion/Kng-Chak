using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
using KngChak.Data;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace KngChak.Ship
{
    /// <summary>
    /// Turns the mouse (PC) or the fingers (touch) into the Move, Boost and Brake actions.
    /// The only place that reads those devices for flying; everything else reads the actions.
    /// </summary>
    [DefaultExecutionOrder(-1)] // before ShipController, so the ship flies on this frame's input
    public class ShipInput : MonoBehaviour
    {
        [SerializeField] private ShipConfig _config;

        [SerializeField] private InputActionAsset _controls; // Ship.inputactions

        private Camera _cam;
        private ShipInputDevice _device;

        private bool _touchMode;        // true once a finger touched the screen, until the mouse is clicked again
        private int _stickTouchId = -1; // the finger holding the stick; -1 = none
        private Vector2 _stickOrigin;   // where that finger landed, in screen pixels

        private PointerEventData _uiPointer;                          // reused for UI checks, so no garbage each tap
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        // What the on-screen touch controls show
        /// <summary>True while the ship is flown by touch: on a phone, or after a finger touched the screen.</summary>
        public bool IsTouch => _touchMode || Application.isMobilePlatform;
        public bool IsStickHeld => _touchMode && _stickTouchId >= 0;
        /// <summary>Where the stick's finger landed, in screen pixels.</summary>
        public Vector2 StickOrigin => _stickOrigin;
        /// <summary>Where the stick's finger is now, in screen pixels.</summary>
        public Vector2 StickPosition { get; private set; }
        /// <summary>The drag for full throttle, as a fraction of screen height.</summary>
        public float StickRadius => _config.StickRadius;

        private void Awake() => _cam = Camera.main;

        // EnhancedTouch reports a touch's Began phase even when it goes down and up within one frame
        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            _device = InputSystem.AddDevice<ShipInputDevice>();
            _controls.Enable();
        }

        private void OnDisable()
        {
            _controls.Disable();
            InputSystem.RemoveDevice(_device);
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            // Time is frozen on the start, game over and pause screens: a click there isn't for the ship
            if (Time.deltaTime <= 0f) Send(default);
            else Read();
        }

        /// <summary>
        /// Reads the mouse or the fingers, and sets the actions from them right away.
        /// </summary>
        public void Read()
        {
            // touch controls when a finger was the last input, otherwise the PC mouse controls
            if (!TryReadTouch(out Vector2 move, out bool boost, out bool brake))
                ReadMouse(out move, out boost, out brake);

            if (boost) Send(default); // let go first, so taps on two frames in a row are two presses
            Send(new ShipInputDevice.State { move = move, boost = boost ? 1f : 0f, brake = brake ? 1f : 0f });
        }

        // Changes the device at once. A queued event would only arrive next frame.
        private void Send(ShipInputDevice.State state) => InputState.Change(_device, state);

        // Mouse: the ship flies toward the cursor, left click = boost (a tap), right click = brake (hold).
        private void ReadMouse(out Vector2 move, out bool boost, out bool brake)
        {
            move = default;
            boost = brake = false;

            var mouse = Mouse.current;
            if (mouse == null) return;

            brake = mouse.rightButton.isPressed;

            Vector2 screen = mouse.position.ReadValue();
            if (IsOverUI(screen)) return; // the cursor is on a button (e.g. pause): don't steer toward it or boost

            boost = mouse.leftButton.wasPressedThisFrame;
            Vector2 toCursor = _cam.ScreenToWorldPoint(screen) - transform.position;
            move = ToMove(toCursor, _config.CursorDeadzone, _config.CursorFullRange);
        }

        // Touch (landscape): a floating stick on the left half of the screen, measured from where the finger lands;
        // a tap on the right half boosts; no finger on the stick brakes.
        // Returns false when the mouse should be used instead (no touchscreen, or the mouse was clicked last).
        private bool TryReadTouch(out Vector2 move, out bool boost, out bool brake)
        {
            move = default;
            boost = brake = false;

            if (Touchscreen.current == null) return false;

            var touches = ETouch.activeTouches;
            bool anyBegan = false;
            bool stickAlive = false;
            foreach (ETouch touch in touches)
            {
                if (touch.began) anyBegan = true;
                if (touch.touchId == _stickTouchId && touch.isInProgress) stickAlive = true;
            }

            var mouse = Mouse.current;
            bool wasTouchMode = _touchMode;
            if (anyBegan)
                _touchMode = true;
            else if (mouse != null && touches.Count == 0
                && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                _touchMode = false;
            if (_touchMode != wasTouchMode) _stickTouchId = -1;   // a stick from the other mode is stale
            if (!_touchMode) return false;

            // stick finger lifted: free the stick before new fingers are handled, so one landing this frame takes over
            if (!stickAlive) _stickTouchId = -1;

            foreach (ETouch touch in touches)
            {
                Vector2 pos = touch.screenPosition;

                if (touch.began && !IsOverUI(pos))   // taps on buttons are for the buttons, not the ship
                {
                    if (pos.x >= Screen.width * 0.5f)
                        boost = true;                  // right half: boost
                    else if (_stickTouchId < 0)
                    {
                        _stickTouchId = touch.touchId; // left half: this finger becomes the stick
                        _stickOrigin = pos;
                    }
                }

                // screen and world share axes (the camera never rotates), so the drag is the direction
                if (touch.touchId != _stickTouchId || !touch.isInProgress) continue;
                StickPosition = pos;
                move = ToMove((pos - _stickOrigin) / Screen.height,
                    _config.StickDeadzone, _config.StickRadius - _config.StickDeadzone);
            }

            brake = _stickTouchId < 0;   // no finger on the stick: brake
            return true;
        }

        // Nothing inside the deadzone; from its edge, the strength grows from 0 to 1 over the range.
        private static Vector2 ToMove(Vector2 offset, float deadzone, float range) =>
            offset.normalized * Mathf.Clamp01((offset.magnitude - deadzone) / Mathf.Max(0.0001f, range));

        // True when a UI element (button, panel...) is under this screen point.
        // Raycasts directly: the UI input module may not have seen a brand-new touch yet this frame.
        private bool IsOverUI(Vector2 screenPos)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            _uiPointer ??= new PointerEventData(eventSystem);
            _uiPointer.position = screenPos;
            _uiHits.Clear();
            eventSystem.RaycastAll(_uiPointer, _uiHits);
            return _uiHits.Count > 0;
        }
    }
}
