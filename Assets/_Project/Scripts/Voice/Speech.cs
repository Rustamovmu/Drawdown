using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Tells somebody speaking from the room, the keyboard and the game's own loudspeakers.
    /// It only measures how loud it is, in decibels below the loudest there is, and never what is said.
    /// </summary>
    public class Speech
    {
        /// <summary>Seconds that are measured at once.</summary>
        public const float Frame = 0.02f;
        /// <summary>Seconds it takes to be sure that this is somebody speaking.</summary>
        public const float Sure = 0.13f;
        /// <summary>Seconds of silence after which they have finished.</summary>
        public const float Breath = 0.4f;

        const float Silence = -100f, Least = -52f;
        const float OverTheRoom = 9f, OverTheGame = 6f;
        const float Between = 0.06f;            // seconds of silence that may be inside a word
        const int Smooth = 5;                   // frames
        const int Half = 25, Halves = 12;       // the room is the quietest half second of the last six
        const int Second = 50, Late = 15;       // frames; the game comes back out of the loudspeakers a little later
        const float Audible = -50f, Forgets = 1.5f; // decibels a second, in case somebody takes the headphones off

        readonly float[] rooms = new float[Halves], game = new float[Second], mine = new float[Second], last = new float[Smooth];
        float quietest, run, gap, comesBack;
        int frames;

        public bool Speaking { get; private set; }
        /// <summary>How loud it is right now, in decibels.</summary>
        public float Level { get; private set; }
        /// <summary>Louder than everything it should not listen to.</summary>
        public bool Loud { get; private set; }

        public Speech() => Clear();

        public void Clear()
        {
            Fill(rooms, 0f);
            Fill(game, Silence);
            Fill(mine, Silence);
            Fill(last, 0f);
            quietest = comesBack = run = gap = 0f;
            frames = 0;
            Speaking = Loud = false;
            Level = Silence;
        }

        /// <param name="level">What the microphone hears.</param>
        /// <param name="playing">What the game plays at the same moment.</param>
        public void Hear(float level, float playing)
        {
            Level = level;
            game[frames % Second] = playing;
            mine[frames % Second] = level;
            last[frames % Smooth] = level;
            Room();
            GameComesBack();
            frames++;

            float over = Mathf.Max(Least, Mathf.Min(quietest, Lowest(rooms)) + OverTheRoom, Peak(game, 0, Second / 2) + comesBack + OverTheGame);
            Loud = level > over;
            if (Loud)
            {
                run += Frame;
                gap = 0f;
            }
            else
            {
                gap += Frame;
                if (!Speaking && gap > Between) run = 0f;
            }
            if (!Speaking && run >= Sure) Speaking = true;
            if (Speaking && gap >= Breath)
            {
                Speaking = false;
                run = 0f;
            }
        }

        /// <summary>A fan or a street outside becomes part of the room after a few seconds. Nobody speaks that long without breathing.</summary>
        void Room()
        {
            if (frames >= Smooth) quietest = Mathf.Min(quietest, Peak(last, 0, Smooth));
            if (frames % Half != Half - 1) return;
            rooms[frames / Half % Halves] = quietest;
            quietest = 0f;
        }

        /// <summary>How much softer the game is once it has been through the loudspeakers and the air. With headphones: nearly gone.</summary>
        void GameComesBack()
        {
            float played = Peak(game, Late, Second);
            if (played < Audible) return;
            comesBack = Mathf.Min(0f, comesBack + Forgets * Frame, Peak(mine, 0, Second) - played);
        }

        /// <summary>The loudest between so many frames ago and so many more.</summary>
        float Peak(float[] of, int from, int to)
        {
            float most = Silence;
            for (int ago = from; ago < to; ago++) most = Mathf.Max(most, of[((frames - ago) % of.Length + of.Length) % of.Length]);
            return most;
        }

        static float Lowest(float[] of)
        {
            float least = 0f;
            foreach (float one in of) least = Mathf.Min(least, one);
            return least;
        }

        static void Fill(float[] all, float with)
        {
            for (int i = 0; i < all.Length; i++) all[i] = with;
        }

        public static float Decibels(float[] samples, int count)
        {
            float sum = 0f;
            for (int i = 0; i < count; i++) sum += samples[i] * samples[i];
            return count == 0 || sum <= 0f ? Silence : Mathf.Max(Silence, 10f * Mathf.Log10(sum / count));
        }
    }
}
