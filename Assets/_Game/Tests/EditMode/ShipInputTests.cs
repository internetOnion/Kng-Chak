using System.Collections.Generic;
using System.Reflection;
using KngChak.Data;
using KngChak.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace KngChak.Tests
{
    /// <summary>
    /// The mouse and the fingers, through ShipInput and the real Ship.inputactions, to the Move, Boost and Brake actions.
    /// </summary>
    public class ShipInputTests : InputTestFixture // a clean input system for each test, with only the devices added here
    {
        private const float CursorDeadzone = 2.5f;
        private const float CursorFullRange = 12f;
        private const float StickDeadzone = 0.015f;
        private const float StickRadius = 0.12f;
        private const float Tolerance = 1e-3f;

        private readonly List<Object> _made = new List<Object>();
        private ShipInput _input;
        private Camera _cam;
        private InputActionAsset _controls;
        private InputAction _move, _boost, _brake;
        private Mouse _mouse;
        private Touchscreen _screen;
        private EventSystem _events;
        private HitsEverything _cover;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _screen = null; // added by the first touch, so the mouse tests run without one

            // set here, not read from the data asset, so tuning the game doesn't break the tests
            var config = Make(ScriptableObject.CreateInstance<ShipConfig>());
            SetField(config, "<CursorDeadzone>k__BackingField", CursorDeadzone);
            SetField(config, "<CursorFullRange>k__BackingField", CursorFullRange);
            SetField(config, "<StickDeadzone>k__BackingField", StickDeadzone);
            SetField(config, "<StickRadius>k__BackingField", StickRadius);

            _cam = Make(new GameObject("Camera")).AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = 30f;
            _cam.transform.position = new Vector3(0f, 0f, -10f);

            // a copy, so the asset itself isn't left switched on
            _controls = Make(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Game/Data/Ship.inputactions")));
            _move = _controls.FindAction("Ship/Move", throwIfNotFound: true);
            _boost = _controls.FindAction("Ship/Boost", throwIfNotFound: true);
            _brake = _controls.FindAction("Ship/Brake", throwIfNotFound: true);

            _input = Make(new GameObject("Ship")).AddComponent<ShipInput>();
            _input.transform.position = new Vector2(5f, -3f); // not the middle, so the cursor has to be measured from the ship
            SetField(_input, "_config", config);
            SetField(_input, "_controls", _controls);
            SetField(_input, "_cam", _cam);
            Call("OnEnable"); // doesn't run by itself in edit mode
        }

        public override void TearDown()
        {
            Call("OnDisable");
            if (_cover != null) CallOn(_cover, "OnDisable"); // or the next test still finds them
            if (_events != null) CallOn(_events, "OnDisable");
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            base.TearDown();
        }

        // ── Mouse ────────────────────────────────────────────────────

        [TestCase(CursorDeadzone - 0.1f, 0f)]                    // too close to the ship: coast
        [TestCase(CursorDeadzone + CursorFullRange / 2f, 0.5f)]
        [TestCase(CursorDeadzone + CursorFullRange + 5f, 1f)]    // further out isn't stronger
        public void Cursor_distance_sets_how_hard_the_ship_flies(float distance, float strength)
        {
            Vector2 direction = new Vector2(-0.6f, 0.8f);
            PointAt((Vector2)_input.transform.position + direction * distance);

            Frame();

            AssertMove(direction * strength);
        }

        [Test]
        public void Left_click_boosts_once()
        {
            PressAndHold(_mouse.leftButton);
            Frame();
            Assert.IsTrue(_boost.WasPressedThisFrame());

            Frame(); // still held
            Assert.IsFalse(_boost.WasPressedThisFrame());
        }

        [Test]
        public void Right_click_brakes_while_held()
        {
            Frame();
            Assert.IsFalse(_brake.IsPressed());

            PressAndHold(_mouse.rightButton);
            Frame();
            Frame();
            Assert.IsTrue(_brake.IsPressed());

            Release(_mouse.rightButton, queueEventOnly: true);
            Frame();
            Assert.IsFalse(_brake.IsPressed());
        }

        [Test]
        public void A_click_on_a_button_is_not_for_the_ship()
        {
            CoverScreenWithUi();
            PointAt(new Vector2(20f, 10f));
            PressAndHold(_mouse.leftButton);

            Frame();

            Assert.IsFalse(_boost.WasPressedThisFrame());
            AssertMove(Vector2.zero);
        }

        // ── Touch ────────────────────────────────────────────────────

        [TestCase(StickDeadzone * 0.9f, 0f)]
        [TestCase((StickDeadzone + StickRadius) / 2f, 0.5f)]
        [TestCase(StickRadius * 2f, 1f)]
        public void Dragging_the_stick_steers_from_where_the_finger_landed(float drag, float strength)
        {
            Vector2 start = OnScreen(0.2f, 0.4f);
            Vector2 direction = new Vector2(0.8f, 0.6f);
            Touch(1, TouchPhase.Began, start);
            Frame();
            AssertMove(Vector2.zero);

            Touch(1, TouchPhase.Moved, start + direction * drag * Screen.height);
            Frame();

            AssertMove(direction * strength);
            Assert.IsFalse(_brake.IsPressed());
            Assert.IsFalse(_boost.WasPressedThisFrame());
        }

        [Test]
        public void The_touch_controls_can_follow_the_finger()
        {
            Frame();
            Assert.IsFalse(_input.IsTouch);

            Vector2 start = OnScreen(0.2f, 0.4f), end = OnScreen(0.3f, 0.6f);
            Touch(1, TouchPhase.Began, start);
            Frame();
            Touch(1, TouchPhase.Moved, end);
            Frame();
            Assert.IsTrue(_input.IsTouch);
            Assert.IsTrue(_input.IsStickHeld);
            Assert.Less(Vector2.Distance(start, _input.StickOrigin), 0.1f);
            Assert.Less(Vector2.Distance(end, _input.StickPosition), 0.1f);

            Touch(1, TouchPhase.Ended, end);
            Frame();
            Frame();
            Assert.IsTrue(_input.IsTouch);
            Assert.IsFalse(_input.IsStickHeld);
        }

        [Test]
        public void Letting_go_of_the_stick_brakes()
        {
            Touch(1, TouchPhase.Began, OnScreen(0.2f, 0.4f));
            Touch(1, TouchPhase.Moved, OnScreen(0.3f, 0.6f));
            Frame();
            Assert.IsFalse(_brake.IsPressed());

            Touch(1, TouchPhase.Ended, OnScreen(0.3f, 0.6f));
            Frame();
            Frame();

            Assert.IsTrue(_brake.IsPressed());
            AssertMove(Vector2.zero);
        }

        [Test]
        public void Tapping_the_right_half_boosts_while_the_stick_steers()
        {
            Touch(1, TouchPhase.Began, OnScreen(0.2f, 0.4f));
            Frame();
            Touch(1, TouchPhase.Moved, OnScreen(0.2f, 0.9f));
            Touch(2, TouchPhase.Began, OnScreen(0.8f, 0.5f));
            Frame();

            Assert.IsTrue(_boost.WasPressedThisFrame());
            AssertMove(Vector2.up);

            Frame(); // the finger is still down
            Assert.IsFalse(_boost.WasPressedThisFrame());
            AssertMove(Vector2.up);
        }

        [Test]
        public void Taps_on_two_frames_in_a_row_are_two_boosts()
        {
            Touch(1, TouchPhase.Began, OnScreen(0.7f, 0.5f));
            Frame();
            Assert.IsTrue(_boost.WasPressedThisFrame());

            Touch(2, TouchPhase.Began, OnScreen(0.8f, 0.5f));
            Frame();
            Assert.IsTrue(_boost.WasPressedThisFrame());
        }

        [Test]
        public void A_tap_on_a_button_is_not_for_the_ship()
        {
            CoverScreenWithUi();
            Touch(1, TouchPhase.Began, OnScreen(0.8f, 0.5f));
            Frame();
            Assert.IsFalse(_boost.WasPressedThisFrame());

            Touch(2, TouchPhase.Began, OnScreen(0.2f, 0.4f));
            Frame();
            Touch(2, TouchPhase.Moved, OnScreen(0.2f, 0.9f));
            Frame();
            AssertMove(Vector2.zero);
        }

        [Test]
        public void The_last_used_device_flies_the_ship()
        {
            PointAt((Vector2)_input.transform.position + Vector2.right * 20f);
            Frame();
            AssertMove(Vector2.right);

            Touch(1, TouchPhase.Began, OnScreen(0.2f, 0.4f));
            Frame();
            AssertMove(Vector2.zero); // the finger hasn't moved yet; the cursor no longer counts

            Touch(1, TouchPhase.Ended, OnScreen(0.2f, 0.4f));
            Frame();
            Frame();
            AssertMove(Vector2.zero);

            PressAndHold(_mouse.leftButton);
            Frame();
            AssertMove(Vector2.right);
            Assert.IsTrue(_boost.WasPressedThisFrame());
        }

        // ── Helpers ──────────────────────────────────────────────────

        // one frame: the new input arrives, then ShipInput reads it
        private void Frame()
        {
            InputSystem.Update();
            _input.Read();
        }

        private void AssertMove(Vector2 expected)
        {
            Vector2 move = _move.ReadValue<Vector2>();
            Assert.AreEqual(expected.x, move.x, Tolerance, $"move {move}");
            Assert.AreEqual(expected.y, move.y, Tolerance, $"move {move}");
        }

        private void PointAt(Vector2 world) =>
            Move(_mouse.position, _cam.WorldToScreenPoint(world), queueEventOnly: true);

        private void PressAndHold(UnityEngine.InputSystem.Controls.ButtonControl button) =>
            Press(button, queueEventOnly: true);

        private void Touch(int id, TouchPhase phase, Vector2 position)
        {
            _screen ??= InputSystem.AddDevice<Touchscreen>();
            SetTouch(id, phase, position, screen: _screen, queueEventOnly: true);
        }

        private static Vector2 OnScreen(float x, float y) => new Vector2(Screen.width * x, Screen.height * y);

        // stands in for a button under the cursor or finger
        private void CoverScreenWithUi()
        {
            _events = Make(new GameObject("EventSystem")).AddComponent<EventSystem>();
            _cover = _events.gameObject.AddComponent<HitsEverything>();
            CallOn(_events, "OnEnable");
            CallOn(_cover, "OnEnable");
        }

        private class HitsEverything : BaseRaycaster
        {
            public override Camera eventCamera => null;

            public override void Raycast(PointerEventData eventData, List<RaycastResult> results) =>
                results.Add(new RaycastResult { gameObject = gameObject, module = this });
        }

        private void Call(string method) => CallOn(_input, method);

        private static void CallOn(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        private T Make<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"no field {name} on {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
