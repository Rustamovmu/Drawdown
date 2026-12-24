using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>One sound happening at one place. Anything with ears listens to <see cref="Made"/>.</summary>
    public readonly struct WorldSound
    {
        public static event Action<WorldSound> Made;

        /// <summary>How well the air carries. In Low Town everything is heard from further away.</summary>
        public static float Air { get; internal set; } = 1f;

        public readonly SoundCue Cue;
        public readonly int Take;
        public readonly Vector3 Position;
        public readonly float Carry;
        public readonly bool FromTape;
        /// <summary>A sound of the other town, coming through where the street is thin. Only a person or a tape can catch it.</summary>
        public readonly bool Echo;
        /// <summary>The same sound is still going on. Whoever has already taken note of it need not do so again.</summary>
        public readonly bool GoesOn;

        public WorldSound(SoundCue cue, int take, Vector3 position, float carry, bool fromTape = false, bool echo = false, bool goesOn = false)
        {
            Cue = cue;
            Take = take;
            Position = position;
            Carry = carry;
            FromTape = fromTape;
            Echo = echo;
            GoesOn = goesOn;
        }

        public static void Make(WorldSound sound) => Made?.Invoke(sound);

        /// <summary>1 right beside it, fading to 0 where it can no longer be heard.</summary>
        public float LoudnessAt(Vector3 ear) =>
            Carry <= 0f ? 0f : Mathf.Clamp01(1f - Vector3.Distance(Position, ear) / (Carry * Air));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners()
        {
            Made = null;
            Air = 1f;
        }
    }
}
