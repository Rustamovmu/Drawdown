using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>One sound happening at one place. Anything with ears listens to <see cref="Made"/>.</summary>
    public readonly struct WorldSound
    {
        public static event Action<WorldSound> Made;

        public readonly SoundCue Cue;
        public readonly int Take;
        public readonly Vector3 Position;
        public readonly float Carry;
        public readonly bool FromTape;

        public WorldSound(SoundCue cue, int take, Vector3 position, float carry, bool fromTape = false)
        {
            Cue = cue;
            Take = take;
            Position = position;
            Carry = carry;
            FromTape = fromTape;
        }

        public static void Make(WorldSound sound) => Made?.Invoke(sound);

        /// <summary>1 right beside it, fading to 0 where it can no longer be heard.</summary>
        public float LoudnessAt(Vector3 ear) =>
            Carry <= 0f ? 0f : Mathf.Clamp01(1f - Vector3.Distance(Position, ear) / Carry);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Made = null;
    }
}
