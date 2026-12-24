using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>What one recording holds: which sounds were heard, when, and how loudly. Silence counts too.</summary>
    public class Tape
    {
        public const float Capacity = 8f;

        public readonly struct Mark
        {
            public readonly float At;
            public readonly SoundCue Cue;
            public readonly int Take;
            public readonly float Loudness;

            public Mark(float at, SoundCue cue, int take, float loudness)
            {
                At = at;
                Cue = cue;
                Take = take;
                Loudness = loudness;
            }
        }

        readonly List<Mark> marks = new List<Mark>();

        public float Length { get; private set; }
        public IReadOnlyList<Mark> Marks => marks;
        public bool IsBlank => Length <= 0f;
        public bool IsFull => Length >= Capacity;

        /// <summary>The sound the tape gets named after, or null if it only caught silence.</summary>
        public SoundCue Loudest
        {
            get
            {
                SoundCue loudest = null;
                float most = 0f;
                foreach (Mark mark in marks)
                {
                    if (mark.Loudness <= most) continue;
                    most = mark.Loudness;
                    loudest = mark.Cue;
                }
                return loudest;
            }
        }

        public bool Holds(SoundCue cue) => marks.Exists(m => m.Cue == cue);

        public void Advance(float seconds) => Length = Mathf.Min(Capacity, Length + seconds);

        public void Write(SoundCue cue, int take, float loudness) => marks.Add(new Mark(Length, cue, take, loudness));
    }
}
