using UnityEngine;
using Mood = Drawdown.Lamplighter.Mood;

namespace Drawdown
{
    /// <summary>The music. Its parts run side by side all the time; what is happening decides which of them can be heard.</summary>
    public class Score : MonoBehaviour
    {
        public enum Part { Piano, Bass, Drums, Lead, Guitar, Echoes }
        public enum Feeling { Opening, Wandering, Uneasy, Hunted, LowTown, Listening, Mourning }

        const float OpeningLasts = 96f; // once through the theme
        const float Master = 0.6f;
        const float Breath = 140f;      // on a long walk the music goes and comes back

        static readonly float[][] Levels =
        {
            //            piano  bass   drums  lead   guitar echoes
            new[] { 0.85f, 0.65f, 0.40f, 0.55f, 0.80f, 0f },  // opening
            new[] { 0.65f, 0f,    0f,    0.22f, 0.25f, 0f },  // wandering
            new[] { 0f,    0.80f, 0f,    0.50f, 0f,    0f },  // uneasy
            new[] { 0f,    1.00f, 0.95f, 0.85f, 0f,    0f },  // hunted
            new[] { 0f,    0f,    0f,    0f,    0f,    0.8f }, // Low Town
            new[] { 0f,    0f,    0f,    0f,    0f,    0f },   // something is near: nothing plays, so that she hears it
            new[] { 0.75f, 0f,    0f,    0f,    0.15f, 0f }    // one of them has been ended
        };

        [SerializeField] AudioSource[] parts;
        [SerializeField] Crossing crossing;
        [SerializeField] Lamplighter it;

        float since;

        public Feeling Now { get; private set; }

        /// <summary>Somebody is talking, or something else has to be heard.</summary>
        public bool Hushed { get; set; }

        public static float Level(Feeling feeling, Part part) => Levels[(int)feeling][(int)part];

        public static Feeling Feel(float lowTownShare, Mood mood, float nearness, float sinceStart)
        {
            if (mood == Mood.Hunting || mood == Mood.Taking) return Feeling.Hunted;
            if (lowTownShare > 0.5f) return Feeling.LowTown;
            if (mood != Mood.Patrolling || nearness > 0.12f) return Feeling.Uneasy;
            return sinceStart < OpeningLasts ? Feeling.Opening : Feeling.Wandering;
        }

        public void Configure(AudioSource[] inOrder, Crossing theCrossing, Lamplighter theLamplighter)
        {
            parts = inOrder;
            crossing = theCrossing;
            it = theLamplighter;
        }

        void Start()
        {
            // One start for all of them, a moment ahead, or they would never be together.
            double when = AudioSettings.dspTime + 0.25;
            foreach (var part in parts)
            {
                part.volume = 0f;
                part.PlayScheduled(when);
            }
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            since += deltaTime;
            Now = Feel(crossing.LowTownShare, it.State, it.Nearness, since);
            float threat = Hunters.Threat;
            if (threat > 0.7f) Now = Feeling.Hunted;
            else if (threat > 0.3f && Now < Feeling.Uneasy) Now = Feeling.Uneasy;
            if (Dread.Mourning > 0f && Now != Feeling.Hunted) Now = Feeling.Mourning;
            else if (Dread.Level > 0.05f && Now != Feeling.Hunted && Now != Feeling.LowTown) Now = Feeling.Listening;
            float breath = Now == Feeling.Wandering ? Mathf.Lerp(0.3f, 1f, 0.5f + 0.5f * Mathf.Cos((since - OpeningLasts) / Breath * 2f * Mathf.PI)) : 1f;
            float seconds = Now == Feeling.Hunted ? 0.7f : Now == Feeling.Listening ? 1.5f : Now == Feeling.Mourning ? 2.5f : Now == Feeling.Opening ? 3f : 6f;
            for (int i = 0; i < parts.Length; i++)
                parts[i].volume = Mathf.MoveTowards(parts[i].volume, Level(Now, (Part)i) * breath * Master * (Hushed ? 0.12f : 1f), deltaTime / (Hushed ? 2f : seconds));
        }
    }
}
