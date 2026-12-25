using UnityEngine;

namespace Drawdown
{
    /// <summary>Which key does what, in her own writing. It is there whenever the evening is stopped.</summary>
    public class KeyList : MonoBehaviour
    {
        public class Line
        {
            /// <summary>What it is called among the input actions.</summary>
            public readonly string Action;
            public readonly string Key, Does;

            public Line(string action, string key, string does)
            {
                Action = action;
                Key = key;
                Does = does;
            }
        }

        public static readonly Line[] Lines =
        {
            new Line("Move", "W A S D", "WALK"),
            new Line("Look", "MOUSE", "LOOK AROUND"),
            new Line("Sprint", "SHIFT", "RUN, HOLD IT OR TAP IT"),
            new Line("Crouch", "C", "SNEAK"),
            new Line("Jump", "SPACE", "JUMP, CLIMB, BREAK FREE"),
            new Line("Dodge", "CONTROL", "DODGE"),
            new Line("Attack", "LEFT BUTTON", "PUNCH, STAB, SHOOT"),
            new Line("Aim", "RIGHT BUTTON", "DRAW, AIM"),
            new Line("Kick", "V", "KICK"),
            new Line("Draw", "X", "DRAW, PUT AWAY"),
            new Line("Interact", "E", "TAKE, TALK, GET IN"),
            new Line("Bind", "H", "BIND A WOUND"),
            new Line("Torch", "T", "FLASHLIGHT"),
            new Line("Record", "R", "HOLD TO RECORD"),
            new Line("Play", "F", "PLAY THE TAPE"),
            new Line("Map", "M", "MAP"),
        };
    }
}
