using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drawdown
{
    /// <summary>The keys for everything that is not walking: talks, lists, and looking up what she wanted to do.</summary>
    public sealed class MenuKeys : IDisposable
    {
        readonly InputActionMap map = new InputActionMap("Menu");
        readonly InputAction up, down, left, right, choose, back, goal, click, point;
        readonly InputAction[] numbers = new InputAction[3];

        public MenuKeys()
        {
            up = Key("Up", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/dpad/up", "<Gamepad>/leftStick/up");
            down = Key("Down", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/dpad/down", "<Gamepad>/leftStick/down");
            left = Key("Left", "<Keyboard>/a", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left");
            right = Key("Right", "<Keyboard>/d", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right");
            choose = Key("Choose", "<Keyboard>/e", "<Keyboard>/enter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            back = Key("Back", "<Keyboard>/escape", "<Gamepad>/start");
            goal = Key("Goal", "<Keyboard>/tab", "<Gamepad>/select");
            click = Key("Click", "<Mouse>/leftButton");
            point = map.AddAction("Point", InputActionType.Value, "<Mouse>/position");
            for (int i = 0; i < numbers.Length; i++) numbers[i] = Key("Number " + (i + 1), "<Keyboard>/" + (i + 1));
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
        public bool Click => click.WasPressedThisFrame();
        public bool Back => back.WasPressedThisFrame();
        public bool Goal => goal.IsPressed();
        public Vector2 Pointer => point.ReadValue<Vector2>();

        /// <summary>0 for the 1 key, and so on; less than nothing if none was pressed.</summary>
        public int Number
        {
            get
            {
                for (int i = 0; i < numbers.Length; i++)
                    if (numbers[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }

        public void Dispose() => map.Dispose();
    }
}
