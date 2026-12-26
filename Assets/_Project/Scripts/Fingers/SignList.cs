using UnityEngine;

namespace Drawdown
{
    /// <summary>What the signs on the glass mean. When somebody plays with fingers it is there instead of the list of keys.</summary>
    public class SignList : MonoBehaviour
    {
        public static readonly (FingerSign sign, string does)[] Lines =
        {
            (FingerSign.Walk, "LEFT THUMB, WALK"),
            (FingerSign.Look, "RIGHT THUMB, LOOK"),
            (FingerSign.Run, "RUN, PUSH FURTHER"),
            (FingerSign.Sneak, "SNEAK, DODGE"),
            (FingerSign.Jump, "JUMP, CLIMB"),
            (FingerSign.Punch, "PUNCH"),
            (FingerSign.Kick, "KICK"),
            (FingerSign.Use, "TAKE, TALK, BIND"),
            (FingerSign.Map, "MAP"),
            (FingerSign.Record, "HOLD TO RECORD"),
            (FingerSign.Play, "PLAY THE TAPE"),
            (FingerSign.PutDown, "PUT IT DOWN"),
            (FingerSign.Throw, "THROW IT"),
            (FingerSign.Draw, "DRAW A WEAPON"),
            (FingerSign.Shoot, "SHOOT"),
            (FingerSign.Aim, "AIM"),
            (FingerSign.Load, "LOAD"),
            (FingerSign.Light, "FLASHLIGHT")
        };

        [SerializeField] GameObject keys, signs;
        bool quiet;

        /// <summary>There is a list of something else, and in large writing it needs the whole page.</summary>
        public bool Quiet
        {
            set
            {
                if (quiet == value) return;
                quiet = value;
                Choose();
            }
        }

        void OnEnable()
        {
            Fingers.Changed += Choose;
            Choose();
        }

        void OnDisable() => Fingers.Changed -= Choose;

        void Choose()
        {
            keys.SetActive(!Fingers.On && !quiet);
            signs.SetActive(Fingers.On && !quiet);
        }
    }
}
