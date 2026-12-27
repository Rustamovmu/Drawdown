using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A stick that stays where it is, as in the shooters people know from their phones. Past its ring she runs, and slid up to the running figure
    /// and left there for a moment she runs on by herself, until it is touched again.
    /// </summary>
    public class ThumbStick
    {
        /// <summary>From the middle to the ring, on a screen of 1600 by 900, unless the player wants it larger or smaller.</summary>
        public const float Reach = 130f;
        const float Trembles = 0.12f, Walks = 0.8f, RunsFrom = 1.08f, RunsUntil = 0.9f, Further = 0.1f, Figure = 1.75f, Corner = 1.7f; // shares of the reach
        const float Near = 46f, NearEnough = 60f, Rests = 0.25f; // units, and seconds
        const float Below = 2.6f; // so far below and beside it a thumb still means the stick

        bool held, beganThere;
        float landed, rested;

        /// <summary>Where it is. It never goes there by itself.</summary>
        public Vector2 Middle { get; set; }
        /// <summary>Times as large as usual.</summary>
        public float Size { get; set; } = 1f;
        /// <summary>From the middle to the ring now.</summary>
        public float Far => Reach * Size;
        /// <summary>How far the knob is pushed: 1 is the ring, and no further.</summary>
        public Vector2 Knob { get; private set; }
        /// <summary>Which way, and how fast: 1 is as fast as she walks.</summary>
        public Vector2 Way { get; private set; }
        public bool Beyond { get; private set; }
        /// <summary>She runs although nobody touches it.</summary>
        public bool RunsOn { get; private set; }
        /// <summary>The running figure, over the ring.</summary>
        public Vector2 Sign => Middle + Vector2.up * (Far * Figure);
        /// <summary>Whether the running figure is there to be seen.</summary>
        public bool Offers => RunsOn || Beyond && Knob.y > Mathf.Abs(Knob.x) * 0.6f;
        /// <summary>If the thumb let go now, she would run on.</summary>
        public bool WouldRunOn => rested >= Rests;

        /// <summary>Whether a thumb that lands here means the stick.</summary>
        public bool Takes(Vector2 at) =>
            at.x <= Middle.x + Far * Corner && at.y <= Middle.y + Far * Corner && at.x >= Middle.x - Far * Below && at.y >= Middle.y - Far * Below || Offers && Vector2.Distance(at, Sign) <= NearEnough;

        public void Down(Vector2 at)
        {
            held = true;
            RunsOn = Beyond = false;
            rested = 0f;
            landed = Vector2.Distance(at, Middle) / Far;
            beganThere = OnTheFigure(at);
            Feel(at);
        }

        public void Drag(Vector2 at, float seconds)
        {
            if (!held) return;
            Feel(at);
            float far = Vector2.Distance(at, Middle) / Far;
            if (far < 1f) landed = 0f;
            // A thumb that has missed the ring does not mean to run. It has to be pushed.
            Beyond = far > (Beyond ? RunsUntil : Mathf.Max(RunsFrom, landed + Further));
            bool there = OnTheFigure(at);
            if (!there) beganThere = false;
            rested = there && !beganThere ? rested + seconds : 0f;
        }

        public void Up()
        {
            if (!held) return;
            held = false;
            RunsOn = Beyond = WouldRunOn;
            Way = Knob = RunsOn ? Vector2.up : Vector2.zero;
            rested = 0f;
        }

        /// <summary>She has something else to do now than to run on.</summary>
        public void Drop()
        {
            if (!RunsOn) return;
            RunsOn = Beyond = false;
            Way = Knob = Vector2.zero;
        }

        void Feel(Vector2 at)
        {
            Vector2 off = (at - Middle) / Far;
            Knob = Vector2.ClampMagnitude(off, 1f);
            Way = off.normalized * Mathf.InverseLerp(Trembles, Walks, off.magnitude);
        }

        bool OnTheFigure(Vector2 at) => Vector2.Distance(at, Sign) <= Near;
    }
}
