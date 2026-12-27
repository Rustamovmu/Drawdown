using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drawdown
{
    /// <summary>The keys for everything that is not walking: talks, lists, and looking up what she wanted to do.</summary>
    public sealed class MenuKeys : IDisposable
    {
        readonly InputActionMap map = new InputActionMap("Menu");
        readonly InputAction up, down, left, right, choose, back, goal, rub, click, point, chart, pan;
        readonly InputAction[] numbers = new InputAction[10];
        const int Answers = 3;

        public MenuKeys()
        {
            up = Key("Up", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/dpad/up", "<Gamepad>/leftStick/up");
            down = Key("Down", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/dpad/down", "<Gamepad>/leftStick/down");
            left = Key("Left", "<Keyboard>/a", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left");
            right = Key("Right", "<Keyboard>/d", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right");
            choose = Key("Choose", "<Keyboard>/e", "<Keyboard>/enter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            rub = Key("Rub", "<Keyboard>/backspace");
            back = Key("Back", "<Keyboard>/escape", "<Gamepad>/start", "<FingerPad>/stop");
            goal = Key("Goal", "<Keyboard>/tab", "<FingerPad>/call");
            chart = Key("Map", "<Keyboard>/m", "<Gamepad>/select", "<FingerPad>/map"); // on it is also written what she wants to do
            click = Key("Click", "<Mouse>/leftButton");
            point = map.AddAction("Point", InputActionType.Value, "<Mouse>/position");
            for (int i = 0; i < numbers.Length; i++) numbers[i] = Key("Number " + (i + 1) % 10, "<Keyboard>/" + (i + 1) % 10);
            pan = map.AddAction("Pan", InputActionType.Value);
            foreach (string keys in new[] { "w s a d", "upArrow downArrow leftArrow rightArrow" })
            {
                string[] way = keys.Split(' ');
                pan.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/" + way[0]).With("Down", "<Keyboard>/" + way[1]).With("Left", "<Keyboard>/" + way[2]).With("Right", "<Keyboard>/" + way[3]);
            }
            pan.AddBinding("<Gamepad>/leftStick");
            map.Enable();
        }

        InputAction Key(string name, params string[] keys)
        {
            InputAction action = map.AddAction(name, InputActionType.Button);
            foreach (string key in keys) action.AddBinding(key);
            return action;
        }

        public int UpOrDown => up.WasPressedThisFrame() ? -1 : down.WasPressedThisFrame() ? 1 : 0;
        public int LeftOrRight => left.WasPressedThisFrame() ? -1 : right.WasPressedThisFrame() ? 1 : 0;
        public bool Choose => choose.WasPressedThisFrame();
        /// <summary>With the mouse, or a finger that has just come down.</summary>
        public bool Click => click.WasPressedThisFrame() || Fingers.Tapped;
        public bool Back => back.WasPressedThisFrame();
        /// <summary>The way back that a phone has itself: a swipe from its edge, or its own button. It comes as the escape key.</summary>
        public bool PhonesBack => Phone.Here && back.WasPressedThisFrame() && back.activeControl?.device is Keyboard;
        public bool Goal => goal.IsPressed();
        public bool Map => chart.WasPressedThisFrame();
        /// <summary>For as long as it is held: x to the right, y up.</summary>
        public Vector2 Pan => pan.ReadValue<Vector2>();
        public Vector2 Pointer => Fingers.On && Fingers.Real ? Fingers.At : point.ReadValue<Vector2>();

        /// <summary>0 for the 1 key, and so on; less than nothing if none was pressed.</summary>
        public int Number
        {
            get
            {
                for (int i = 0; i < Answers; i++)
                    if (numbers[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }

        /// <summary>What has been typed: 0 to 9, or less than nothing.</summary>
        public int Digit
        {
            get
            {
                for (int i = 0; i < numbers.Length; i++)
                    if (numbers[i].WasPressedThisFrame()) return (i + 1) % 10;
                return -1;
            }
        }

        /// <summary>The last digit was wrong.</summary>
        public bool Rub => rub.WasPressedThisFrame();

        public void Dispose() => map.Dispose();
    }
}
