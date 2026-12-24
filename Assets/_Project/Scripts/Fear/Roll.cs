using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Who stayed in Old Pell. She only finds out by playing a tape of the last thing they say, and all of it.</summary>
    public class Roll : MonoBehaviour
    {
        const float Enough = 0.9f; // share of the sentence

        /// <summary>A tape speaks: who it is, as far as she knows, what they say, and for how long.</summary>
        public static event Action<string, string, float> Speaks;

        [SerializeField] TapeRecorder recorder;

        readonly List<string> known = new List<string>(), written = new List<string>();
        readonly HashSet<Lost> thisTime = new HashSet<Lost>();
        Lost speaking;
        float left;

        public event Action<Lost> Learned;
        /// <summary>The name stands on the stone.</summary>
        public event Action<Lost> Wrote;
        /// <summary>The tape ended before they did.</summary>
        public event Action BrokeOff;

        public IReadOnlyList<string> Known => known;
        public IReadOnlyList<string> Written => written;
        public bool Knows(string mortal) => known.Contains(mortal);

        /// <summary>Somebody whose name she has, and the stone has not.</summary>
        public Lost NextToWrite
        {
            get
            {
                foreach (string one in known) if (!written.Contains(one)) return Lost.Of(one);
                return null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Speaks = null;

        public void Configure(TapeRecorder theRecorder)
        {
            if (recorder != null) recorder.Played -= Hear;
            recorder = theRecorder;
            recorder.Played += Hear;
        }

        void Awake()
        {
            if (recorder != null) recorder.Played += Hear;
        }

        void OnDestroy()
        {
            if (recorder != null) recorder.Played -= Hear;
        }

        public void Restore(IEnumerable<string> whoSheKnows, IEnumerable<string> whoIsWritten)
        {
            known.Clear();
            known.AddRange(whoSheKnows);
            written.Clear();
            written.AddRange(whoIsWritten);
        }

        public void Write(Lost one)
        {
            if (written.Contains(one.Key)) return;
            written.Add(one.Key);
            Wrote?.Invoke(one);
        }

        void Hear(Tape.Mark mark)
        {
            Lost one = Lost.On(mark.Cue);
            if (one == null || !thisTime.Add(one)) return;
            speaking = one;
            float seconds = mark.Cue.clips[mark.Take].length;
            left = seconds * Enough;
            Speaks?.Invoke(known.Contains(one.Key) ? one.Name : "SOMEBODY", one.Words, seconds);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            bool playing = recorder.Mode == TapeRecorder.State.Playing;
            if (!playing) thisTime.Clear();
            if (speaking == null) return;
            Lost one = speaking;
            left -= deltaTime;
            if (left > 0f && playing) return;
            speaking = null;
            if (known.Contains(one.Key)) return;
            if (left > 0f)
            {
                BrokeOff?.Invoke();
                return;
            }
            known.Add(one.Key);
            Learned?.Invoke(one);
        }
    }
}
