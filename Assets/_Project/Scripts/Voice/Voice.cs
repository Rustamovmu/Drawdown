using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// What the player says out loud, Wren says. It is off until they say yes, it is off again the next time the game starts,
    /// it is never written to the disk and never leaves the computer, and when the game closes it is gone.
    /// </summary>
    public class Voice : MonoBehaviour
    {
        const float Mouth = 1.45f;
        const float SaysAgain = 0.25f;          // seconds between two noises while she goes on speaking
        const float Before = 0.38f, After = 0.15f; // seconds kept from before it was sure, and of the silence behind it
        const float Longest = 4f, Sentence = 0.5f, Kept = 0.8f, MostHelp = 24f;
        const float Deaf = 3f;                  // seconds of nothing at all: a microphone always hears a little
        const int Remembers = 6;

        // Decibels, and how many metres away somebody hears that: a whisper, talking, shouting, a scream.
        static readonly Vector2[] Carries =
        {
            new Vector2(-52f, 2f), new Vector2(-44f, 3.5f), new Vector2(-36f, 7f), new Vector2(-27f, 13f), new Vector2(-18f, 24f), new Vector2(-10f, 44f), new Vector2(-4f, 66f), new Vector2(0f, 72f)
        };

        /// <summary>The player has said yes since the game was started. That is not written down either.</summary>
        public static bool Agreed { get; set; }

        /// <summary>How well it hears, 1 to 10.</summary>
        public static int Keen { get; set; } = 5;

        readonly Speech speech = new Speech();
        readonly List<SoundCue> alive = new List<SoundCue>(), said = new List<SoundCue>();
        readonly List<float> samples = new List<float>();
        IEar ear;
        float[] frame = new float[0];
        SoundCue saying;
        float untilAgain, loudest, spoke, nothing;
        bool asking, away, taping;

        public bool On { get; private set; }
        /// <summary>The computer does not let it listen, or there is nothing to listen with.</summary>
        public bool Refused { get; private set; }
        /// <summary>That is because there is no microphone.</summary>
        public bool Missing => Refused && !ear.There;
        /// <summary>She is talking to somebody, or time stands still: what is said now is not said in Pell Lake.</summary>
        public bool Quiet { get; set; }
        /// <summary>How loud the game itself is, in decibels, so that it does not listen to itself.</summary>
        public float GameLevel { get; set; } = -100f;
        /// <summary>0 to 1, for the sign on the screen.</summary>
        public float Level => On && !away ? Mathf.InverseLerp(-60f, -4f, Heard) : 0f;
        /// <summary>It takes this for somebody speaking.</summary>
        public bool Speaking => On && speech.Speaking;
        /// <summary>The last few things she said, the newest last.</summary>
        public IReadOnlyList<SoundCue> Said => said;
        /// <summary>One of them that somebody else has taken. It is kept as long as they have it.</summary>
        public SoundCue Taken { get; set; }

        float Heard => speech.Level + (Keen - 5) * 3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NobodyHasBeenAsked() => Agreed = false;

        /// <summary>Whose ear it is. Without this it is the real one.</summary>
        public void Listen(IEar with)
        {
            TurnOff();
            ear = with;
        }

        void Start()
        {
            if (Agreed) TurnOn(); // the street has been loaded again in the same evening
        }

        void OnDestroy()
        {
            ear?.Close();
            foreach (SoundCue cue in alive.ToArray()) Erase(cue);
        }

        void OnDisable()
        {
            if (On) PlayerIsHere(false);
        }

        void OnEnable()
        {
            if (On) PlayerIsHere(true);
        }

        void OnApplicationFocus(bool focus) => PlayerIsHere(focus);
        void OnApplicationQuit() => ear?.Close();

        // ---- yes and no ----

        /// <summary>Only ever because the player has just said so.</summary>
        public void TurnOn()
        {
            if (On || asking) return;
            ear ??= new Ear();
            asking = true;
            Refused = false;
            ear.Ask(yes =>
            {
                if (this == null || !asking) return; // gone, or taken back in the meantime
                asking = false;
                Agreed = On = yes && ear.Open();
                Refused = !On;
                Fresh();
            });
        }

        public void TurnOff()
        {
            asking = On = Agreed = Refused = false;
            Finish();
            ear?.Close();
        }

        /// <summary>What is said while another program is in front is meant for somebody else.</summary>
        public void PlayerIsHere(bool here)
        {
            if (away == !here) return;
            away = !here;
            if (!On) return;
            Finish();
            if (away) ear.Close();
            else ear.Open();
            Fresh();
        }

        void Fresh()
        {
            speech.Clear();
            samples.Clear();
            nothing = 0f;
        }

        // ---- listening ----

        void Update()
        {
            if (On) GameLevel = Playing();
            Tick(Time.unscaledDeltaTime);
        }

        static readonly float[] Left = new float[1024];

        static float Playing()
        {
            AudioListener.GetOutputData(Left, 0);
            return Speech.Decibels(Left, Left.Length);
        }

        public void Tick(float deltaTime)
        {
            if (!On || away) return;
            int size = Mathf.RoundToInt(ear.Rate * Speech.Frame);
            if (frame.Length != size) frame = new float[size];
            nothing += deltaTime;
            for (int read = ear.Read(frame); read == size; read = ear.Read(frame)) Hear();
            if (nothing < Deaf) return;
            // Perhaps the computer is still asking. Then it has to be opened again afterwards.
            Refused = true;
            ear.Open();
            Fresh();
        }

        void Hear()
        {
            float level = Speech.Decibels(frame, frame.Length);
            if (level > -99f)
            {
                nothing = 0f;
                Refused = false;
            }
            speech.Hear(level, GameLevel);
            samples.AddRange(frame);

            // A tape begins where the button is pressed, and not at the beginning of the word.
            bool now = TapeRecorder.All.Any(r => r.Mode == TapeRecorder.State.Recording);
            if (now != taping)
            {
                taping = now;
                Finish();
                samples.Clear();
            }

            if (!speech.Speaking || Quiet)
            {
                Finish();
                int most = Mathf.RoundToInt(Before * ear.Rate);
                if (samples.Count > most) samples.RemoveRange(0, samples.Count - most);
                return;
            }
            if (saying == null) Begin();
            untilAgain -= Speech.Frame;
            if (speech.Loud)
            {
                spoke += Speech.Frame;
                loudest = Mathf.Max(loudest, Heard);
            }
            if (untilAgain <= 0f && loudest > -99f) Sound(goesOn: true);
            if (samples.Count >= Longest * ear.Rate) Finish();
        }

        // ---- what she says ----

        void Begin()
        {
            saying = ScriptableObject.CreateInstance<SoundCue>();
            saying.name = "Said out loud";
            saying.label = "MY OWN VOICE";
            saying.spoken = true;
            saying.carry = 0f;
            saying.lasts = Longest;
            saying.clips = new AudioClip[1];
            alive.Add(saying);
            spoke = Speech.Sure;
            loudest = Heard;
            Sound(goesOn: false);
        }

        void Sound(bool goesOn)
        {
            float carry = CarryOf(loudest);
            saying.carry = Mathf.Max(saying.carry, carry);
            untilAgain = SaysAgain;
            loudest = -100f;
            WorldSound.Make(new WorldSound(saying, 0, transform.position + Vector3.up * Mouth, carry, goesOn: goesOn));
        }

        void Finish()
        {
            if (saying == null) return;
            SoundCue one = saying;
            saying = null;
            int length = samples.Count;
            if (!speech.Speaking) length -= Mathf.RoundToInt((Speech.Breath - After) * ear.Rate);
            length = Mathf.Max(1, length);
            one.clips[0] = AudioClip.Create(one.name, length, 1, ear.Rate, false);
            one.clips[0].SetData(Louder(samples, length), 0);
            one.lasts = one.clips[0].length;
            samples.Clear();
            if (spoke >= Sentence) said.Add(one);
            if (said.Count > Remembers) said.RemoveAt(0);
            foreach (SoundCue old in alive.Where(c => !said.Contains(c) && c != Taken && !TapeRecorder.All.Any(r => r.Has(c))).ToArray()) Erase(old);
        }

        void Erase(SoundCue cue)
        {
            alive.Remove(cue);
            said.Remove(cue);
            if (cue == null) return;
            foreach (AudioClip clip in cue.clips) if (clip != null) DestroyImmediate(clip);
            DestroyImmediate(cue);
        }

        /// <summary>However far away the microphone stands, on the tape she is as near as everything else.</summary>
        static float[] Louder(List<float> from, int length)
        {
            var all = new float[length];
            float most = 0.0001f;
            for (int i = 0; i < length && i < from.Count; i++)
            {
                all[i] = from[i];
                most = Mathf.Max(most, Mathf.Abs(from[i]));
            }
            float by = Mathf.Min(MostHelp, Kept / most);
            for (int i = 0; i < length; i++) all[i] *= by;
            return all;
        }

        /// <summary>How many metres away somebody hears that.</summary>
        public static float CarryOf(float decibels)
        {
            for (int i = 1; i < Carries.Length; i++)
                if (decibels < Carries[i].x) return Mathf.Lerp(Carries[i - 1].y, Carries[i].y, Mathf.InverseLerp(Carries[i - 1].x, Carries[i].x, decibels));
            return Carries[Carries.Length - 1].y;
        }
    }
}
