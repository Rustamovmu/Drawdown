using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// The view goes with her. To the side she turns and it turns with her, and when she turns back it comes round behind her once,
    /// so that one always sees what she sees. While she aims it stays where the player holds it, and then the stick only walks.
    /// </summary>
    public class ViewFollows
    {
        const float Straight = 12f, Side = 90f, Leads = 40f;    // degrees: up to here it is straight ahead; how far she turns ahead of the view
        const float TurnsBy = 150f;                             // degrees a second, with the stick all the way to the side
        const float IsBack = 130f, NoLongerBack = 100f;         // degrees of the stick
        const float ComesRound = 0.2f, Fastest = 560f, Steers = 240f; // seconds, degrees a second
        const float Waits = 0.6f, Looked = 0.02f;               // seconds after the player has looked round, and what counts as that
        const float Lies = 0.05f;                               // a stick that nobody pushes

        float free, back, held;
        bool turnedBack;

        /// <summary>What the player has chosen.</summary>
        public static bool Wanted { get; set; } = true;

        /// <summary>From which way the stick counts now, as a yaw.</summary>
        public float From { get; private set; }
        /// <summary>The stick, as it is meant from there.</summary>
        public Vector2 Stick { get; private set; }

        /// <summary>How far the view turns by itself now, in degrees to the right.</summary>
        /// <param name="looked">How far the player has just turned it. The yaw has that already.</param>
        /// <param name="aims">She looks along a weapon, or at somebody she fights.</param>
        public float Follow(Vector2 stick, float looked, bool aims, float yaw, float deltaTime)
        {
            From = yaw;
            Stick = stick;
            free = Mathf.Abs(looked) > Looked ? Waits : free - deltaTime;
            if (!Wanted || aims || stick.magnitude < Lies)
            {
                turnedBack = false;
                return 0f;
            }

            float way = Mathf.Atan2(stick.x, stick.y) * Mathf.Rad2Deg, off = Mathf.Abs(way), side = Mathf.Sign(way);
            if (turnedBack && off < NoLongerBack) turnedBack = false;
            else if (!turnedBack && off > IsBack)
            {
                turnedBack = true;
                back = yaw;
                held = way;
            }
            if (turnedBack)
            {
                // What was behind her is ahead of her now. So the stick goes on counting from where she turned, or she would turn for ever.
                back += looked;
                held = Mathf.MoveTowardsAngle(held, way, Steers * deltaTime);
                Goes(back + held, stick.magnitude);
                if (free > 0f) return 0f;
                return Mathf.Clamp(Mathf.DeltaAngle(yaw, back + held) * (1f - Mathf.Exp(-deltaTime / ComesRound)), -Fastest * deltaTime, Fastest * deltaTime);
            }
            if (off <= Straight) return 0f;
            float share = Mathf.InverseLerp(Straight, Side, off);
            if (free > 0f) return 0f; // the other thumb holds the view, so she goes where the stick points
            Goes(yaw + side * Mathf.Lerp(Straight, Leads, share), stick.magnitude);
            return side * Mathf.SmoothStep(0f, 1f, share) * TurnsBy * stick.magnitude * deltaTime;
        }

        void Goes(float way, float fast)
        {
            From = way;
            Stick = Vector2.up * fast;
        }

        /// <summary>She is somewhere else now.</summary>
        public void Forget()
        {
            turnedBack = false;
            free = 0f;
        }
    }
}
