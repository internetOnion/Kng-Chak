using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace KngChak.Ship
{
    /// <summary>
    /// A made-up controller with only the ship's controls: move, boost and brake.
    /// <see cref="ShipInput"/> sets it from the mouse or the touchscreen, and the actions in Ship.inputactions are bound to it.
    /// </summary>
    [InputControlLayout(displayName = "Ship Controls", stateType = typeof(State))]
    public class ShipInputDevice : InputDevice
    {
        public struct State : IInputStateTypeInfo
        {
            public FourCC format => new FourCC('S', 'H', 'I', 'P');

            /// <summary>Where to steer, with its length (0–1) as how hard. Zero = no direction held.</summary>
            [InputControl(layout = "Vector2")] public Vector2 move;

            [InputControl(layout = "Button")] public float boost; // 1 on the frame of a tap
            [InputControl(layout = "Button")] public float brake; // 1 while braking
        }

#if UNITY_EDITOR
        // adding the device registers it, but the Input Actions window needs to know it outside Play mode too
        [UnityEditor.InitializeOnLoadMethod]
        private static void Register() => InputSystem.RegisterLayout<ShipInputDevice>();
#endif
    }
}
