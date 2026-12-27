using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A thumb on glass is not as exact as a mouse. So for whoever plays with fingers the sight goes to what they nearly had in it:
    /// at once when they shoot, gently while they only aim, and then it goes along with it. A thumb that moves away is always stronger.
    /// </summary>
    public class AimHelp
    {
        const float Reach = 45f;                                // metres
        const float Beside = 8f, Arm = 1.9f;                    // so many degrees, and so many metres, it may be out
        const float Dangerous = 2.5f, SameAsBefore = 1f;        // degrees that these are ahead of the others
        const float Inside = 0.65f;                             // not only to its edge: this share of the way to its middle
        const float ForAShot = 0.3f;                            // seconds
        const float AtOnce = 26f, Gently = 10f, Fastest = 45f;  // shares of the way in a second, and degrees in a second
        const float GoesAlong = 0.85f, NobodyRunsLikeThis = 20f; // of the way that it goes itself; metres a second
        const float Means = 8f, MeansWhileShooting = 60f;       // degrees a second: a thumb as fast as this knows where it is going
        const float LetsGo = 0.35f;                             // seconds
        const float Shoulder = 1.35f;

        static readonly Collider[] around = new Collider[48];

        ITakesAHit whose;
        Vector3 stood, she; // where it was in the last picture, and where Wren was
        float shot, free;

        /// <summary>What the player has chosen.</summary>
        public static bool Wanted { get; set; } = true;

        /// <summary>For a shot that goes before the picture has come round: straight at it. Otherwise nothing.</summary>
        public Vector3? Way { get; private set; }

        /// <summary>How far the picture turns by itself, in degrees to the right and up.</summary>
        /// <param name="thumb">How far the thumb turns it in this moment.</param>
        /// <param name="shoots">She has just been told to shoot.</param>
        public Vector2 Pull(Armed armed, Vector3 eye, Vector3 look, Vector2 thumb, bool shoots, float deltaTime)
        {
            shot -= deltaTime;
            free -= deltaTime;
            Way = null;
            Weapon gun = armed.InHand;
            bool helps = Wanted && gun != null && !gun.Can.Swings && !armed.Loading;
            if (helps && shoots)
            {
                shot = ForAShot;
                free = 0f;
            }
            if (!helps || !armed.Levelled && shot <= 0f)
            {
                shot = 0f;
                whose = null;
                return Vector2.zero;
            }

            ITakesAHit before = whose;
            bool inTheSight = Find(armed, eye, look, out Vector3 at);
            if (whose == null) return Vector2.zero;
            Vector2 left = !inTheSight ? Between(look, at - eye) : shot > 0f ? FromItsEdge(armed, eye, look) : Vector2.zero;
            if (Vector2.Dot(thumb, left) < 0f && thumb.magnitude > (shot > 0f ? MeansWhileShooting : Means) * deltaTime)
            {
                free = LetsGo;
                shot = 0f;
            }

            Vector3 stands = ((Component)whose).transform.position, her = armed.transform.position;
            Vector3 gone = whose == before ? stands - stood - (her - she) : Vector3.zero;
            stood = stands;
            she = her;
            if (free > 0f) return Vector2.zero;

            if (shot > 0f && left != Vector2.zero) Way = inTheSight ? Turned(look, left) : (at - eye).normalized;
            Vector2 pull = left * (1f - Mathf.Exp(-(shot > 0f ? AtOnce : Gently) * deltaTime));
            if (shot <= 0f) pull = Vector2.ClampMagnitude(pull, Fastest * deltaTime);
            if (gone.magnitude < NobodyRunsLikeThis * deltaTime) pull += Between(at - gone - eye, at - eye) * GoesAlong;
            return pull;
        }

        /// <summary>No gun shoots quite straight. So for a shot it goes on until what she has in the sight is still hit then.</summary>
        Vector2 FromItsEdge(Armed armed, Vector3 eye, Vector3 look)
        {
            float middle = Between(look, ((Component)whose).transform.position - eye).x, strays = armed.InHand.Can.Spread, side = Mathf.Sign(middle);
            bool Misses(float right, float up) => armed.Meets(eye, Turned(look, new Vector2(right, up)), out _) != whose;
            return new Vector2(Misses(-side * strays, 0f) ? side * Mathf.Min(strays, Mathf.Abs(middle)) : 0f, Misses(0f, strays) ? -strays : 0f);
        }

        static Vector3 Turned(Vector3 look, Vector2 by) =>
            Quaternion.AngleAxis(by.x, Vector3.up) * Quaternion.AngleAxis(-by.y, Vector3.Cross(Vector3.up, look).normalized) * look;

        /// <summary>What she has in the sight, or nearly. False if it is only nearly.</summary>
        bool Find(Armed armed, Vector3 eye, Vector3 look, out Vector3 at)
        {
            ITakesAHit last = whose;
            whose = armed.Meets(eye, look, out at);
            if (whose != null) return true;

            // What stands between the picture and her does not count.
            float skip = Mathf.Max(0f, Vector3.Dot(armed.transform.position + Vector3.up * Shoulder - eye, look));
            int count = Physics.OverlapCapsuleNonAlloc(eye + look * skip, eye + look * (skip + Reach), Arm, around, 1 << Townsperson.Layer, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider one = around[i];
                var it = one.GetComponentInParent<ITakesAHit>();
                if (it == null || it is IUnmarked { Unmarked: true }) continue;
                Vector3 middle = one.bounds.center;
                float deep = Vector3.Dot(middle - eye, look);
                if (deep < skip) continue;
                Vector3 there = eye + look * deep, near = one.ClosestPoint(there);
                float beside = Vector3.Angle(look, near - eye);
                if (beside > Beside || Vector3.Distance(near, there) > Arm) continue;
                float counts = beside - (it is IHunter || it is IHoldsOn ? Dangerous : 0f) - (it == last ? SameAsBefore : 0f);
                Vector3 inside = Vector3.Lerp(near, middle, Inside);
                if (counts >= best || !armed.CanHit(eye, inside, it)) continue;
                best = counts;
                whose = it;
                at = inside;
            }
            return false;
        }

        /// <summary>From one way to another, in degrees to the right and up.</summary>
        static Vector2 Between(Vector3 from, Vector3 to) =>
            new Vector2(Mathf.DeltaAngle(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), Up(to) - Up(from));

        static float Up(Vector3 way) => Mathf.Asin(Mathf.Clamp(way.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
    }
}
