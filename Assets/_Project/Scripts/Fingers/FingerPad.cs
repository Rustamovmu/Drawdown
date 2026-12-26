using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

namespace Drawdown
{
    /// <summary>What a button on the glass does. The number is its place in <see cref="FingerPadState.keys"/>.</summary>
    public enum FingerKey { Strike, Kick, Jump, Sneak, Run, Aim, Draw, Next, Record, Play, PutDown, Throw, Torch, Use, Map, Stop, Call, Gas, Brake, Left, Right }

    /// <summary>What the thumbs do right now. To the rest of the game it is a gamepad like any other.</summary>
    public struct FingerPadState : IInputStateTypeInfo
    {
        public FourCC format => new FourCC('F', 'N', 'G', 'R');

        [InputControl(name = "move", layout = "Vector2")]
        public Vector2 move;

        /// <summary>Degrees in this frame, not a speed.</summary>
        [InputControl(name = "look", layout = "Vector2")]
        public Vector2 look;

        [InputControl(name = "strike", layout = "Button", bit = (uint)FingerKey.Strike)]
        [InputControl(name = "kick", layout = "Button", bit = (uint)FingerKey.Kick)]
        [InputControl(name = "jump", layout = "Button", bit = (uint)FingerKey.Jump)]
        [InputControl(name = "sneak", layout = "Button", bit = (uint)FingerKey.Sneak)]
        [InputControl(name = "run", layout = "Button", bit = (uint)FingerKey.Run)]
        [InputControl(name = "aim", layout = "Button", bit = (uint)FingerKey.Aim)]
        [InputControl(name = "draw", layout = "Button", bit = (uint)FingerKey.Draw)]
        [InputControl(name = "next", layout = "Button", bit = (uint)FingerKey.Next)]
        [InputControl(name = "record", layout = "Button", bit = (uint)FingerKey.Record)]
        [InputControl(name = "play", layout = "Button", bit = (uint)FingerKey.Play)]
        [InputControl(name = "putDown", layout = "Button", bit = (uint)FingerKey.PutDown)]
        [InputControl(name = "throw", layout = "Button", bit = (uint)FingerKey.Throw)]
        [InputControl(name = "torch", layout = "Button", bit = (uint)FingerKey.Torch)]
        [InputControl(name = "use", layout = "Button", bit = (uint)FingerKey.Use)]
        [InputControl(name = "map", layout = "Button", bit = (uint)FingerKey.Map)]
        [InputControl(name = "stop", layout = "Button", bit = (uint)FingerKey.Stop)]
        [InputControl(name = "call", layout = "Button", bit = (uint)FingerKey.Call)]
        public uint keys;
    }

    [InputControlLayout(stateType = typeof(FingerPadState), displayName = "Fingers")]
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoad]
#endif
    public class FingerPad : InputDevice
    {
        static FingerPad() => InputSystem.RegisterLayout<FingerPad>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MakeItKnown() { } // whoever calls this has called the line above
    }
}
