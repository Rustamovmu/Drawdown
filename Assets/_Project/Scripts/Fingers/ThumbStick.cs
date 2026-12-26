using UnityEngine;

namespace Drawdown
{
    /// <summary>A stick that is wherever the thumb comes down. Pushed well beyond its ring it means running.</summary>
    public class ThumbStick
    {
        /// <summary>From the middle to the ring, on a screen of 1600 by 900.</summary>
        public const float Reach = 92f;
        const float Trembles = 0.1f, RunsFrom = 1.4f, RunsUntil = 1.2f, ComesAlong = 1.7f; // shares of the reach

        public Vector2 Middle { get; private set; }
        public Vector2 Thumb { get; private set; }
        /// <summary>Which way, and how fast: 1 is as fast as she walks.</summary>
        public Vector2 Way { get; private set; }
        public bool Beyond { get; private set; }

        public void Down(Vector2 at)
        {
            Middle = Thumb = at;
            Way = Vector2.zero;
            Beyond = false;
        }

        public void Drag(Vector2 at)
        {
            Thumb = at;
            Vector2 off = at - Middle;
            float far = off.magnitude / Reach;
            if (far > ComesAlong)
            {
                Middle = at - off.normalized * (Reach * ComesAlong);
                far = ComesAlong;
            }
            Way = far < Trembles ? Vector2.zero : off.normalized * Mathf.InverseLerp(Trembles, 1f, far);
            Beyond = far > (Beyond ? RunsUntil : RunsFrom);
        }

        public void Up()
        {
            Way = Vector2.zero;
            Beyond = false;
        }
    }
}
