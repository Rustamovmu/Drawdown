using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The cassette recorder: hears the world where it is, and plays it back where it is later.</summary>
    public class TapeRecorder : MonoBehaviour
    {
        public enum State { Stopped, Recording, Playing }

        public const int TapeCount = 4;
        const float ShortestRecording = 0.4f;
        const float SpeakerStrength = 0.6f;
        const float NeedleFallPerSecond = 1.6f;

        readonly Tape[] tapes = new Tape[TapeCount];
        Tape recording;
        int nextMark;

        /// <summary>Raised as each sound comes off the tape, for whoever makes it audible.</summary>
        public event Action<Tape.Mark> Played;

        public State Mode { get; private set; }
        public int Selected { get; private set; }

        /// <summary>Seconds from the start of the tape.</summary>
        public float Position { get; private set; }

        /// <summary>The level needle, 0 to 1.</summary>
        public float Needle { get; private set; }

        /// <summary>The tape in the machine. While recording, the new recording.</summary>
        public Tape Current => recording ?? tapes[Selected];

        public Tape TapeAt(int index) => tapes[index];

        void Awake()
        {
            for (int i = 0; i < tapes.Length; i++) tapes[i] = new Tape();
            WorldSound.Made += Hear;
        }

        void OnDestroy() => WorldSound.Made -= Hear;

        void Update() => Tick(Time.deltaTime);

        public void StartRecording()
        {
            if (Mode == State.Recording) return;
            Stop();
            recording = new Tape();
            Mode = State.Recording;
        }

        public void StopRecording()
        {
            if (Mode == State.Recording) Stop();
        }

        public void TogglePlay()
        {
            if (Mode == State.Playing) Stop();
            else if (Mode == State.Stopped && !Current.IsBlank) Mode = State.Playing;
        }

        public void ChangeTape(int step)
        {
            Stop();
            Selected = (Selected + step % TapeCount + TapeCount) % TapeCount;
        }

        /// <summary>Somebody gives her a tape. What was in that place is gone.</summary>
        public void Insert(int place, Tape tape)
        {
            if (place == Selected) Stop();
            tapes[place] = tape;
        }

        public void Tick(float deltaTime)
        {
            Needle = Mathf.MoveTowards(Needle, 0f, NeedleFallPerSecond * deltaTime);
            if (Mode == State.Recording) Record(deltaTime);
            else if (Mode == State.Playing) Play(deltaTime);
        }

        void Record(float deltaTime)
        {
            recording.Advance(deltaTime);
            Position = recording.Length;
            if (recording.IsFull) Stop();
        }

        void Play(float deltaTime)
        {
            Tape tape = Current;
            Position += deltaTime;
            while (nextMark < tape.Marks.Count && tape.Marks[nextMark].At <= Position)
            {
                Tape.Mark mark = tape.Marks[nextMark++];
                Needle = Mathf.Max(Needle, mark.Loudness);
                Played?.Invoke(mark);
                WorldSound.Make(new WorldSound(mark.Cue, mark.Take, transform.position,
                    mark.Cue.carry * mark.Loudness * SpeakerStrength, fromTape: true));
            }
            if (Position >= tape.Length) Stop();
        }

        void Stop()
        {
            // A quick accidental press leaves the old recording alone.
            if (recording != null && recording.Length >= ShortestRecording) tapes[Selected] = recording;
            recording = null;
            Mode = State.Stopped;
            Position = 0f;
            nextMark = 0;
        }

        void Hear(WorldSound sound)
        {
            if (Mode != State.Recording) return;
            float loudness = sound.LoudnessAt(transform.position);
            if (loudness <= 0f) return;
            recording.Write(sound.Cue, sound.Take, loudness);
            Needle = Mathf.Max(Needle, loudness);
        }
    }
}
