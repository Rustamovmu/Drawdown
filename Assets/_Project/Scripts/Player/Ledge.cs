using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Something in front of Wren that she can get over: a fence, a wall she can stand on, or an opening she can get through.
    /// </summary>
    public struct Ledge
    {
        const float Lowest = 0.45f, Highest = 1.95f;        // metres above her shoes; anything lower she simply steps on
        const float Reaches = 0.75f;                        // from her chest to the wall
        const float Steep = 0.5f, Flat = 0.7f;              // how much of a slope still counts as a wall, and as a floor
        const float DeepestDrop = 3f, StepsIn = 0.42f, Thickest = 0.6f;
        const float LeastRoom = 0.32f;                      // over the edge, or she cannot get her body through
        const float Rail = 0.08f;                           // a sash has one on its sill, and she lifts her knee over it
        static readonly float[] Heights = { 0.55f, 0.95f, 1.35f };
        static readonly Collider[] touched = new Collider[12];

        /// <summary>The way over it, and the edge her hands are on.</summary>
        public Vector3 Ahead, Edge;
        /// <summary>Where her shoes are afterwards.</summary>
        public Vector3 Lands;
        /// <summary>There is only room for her bent double.</summary>
        public bool Low;
        public float Seconds;

        public static bool Find(Transform her, MovementSettings settings, LayerMask mask, out Ledge found)
        {
            found = default;
            Vector3 feet = her.position, ahead = Vector3.ProjectOnPlane(her.forward, Vector3.up).normalized;
            float body = settings.radius;

            // The nearest face, at whichever height it is.
            RaycastHit wall = default;
            float nearest = float.MaxValue;
            foreach (float height in Heights)
            {
                if (!Physics.SphereCast(feet + Vector3.up * height, 0.1f, ahead, out RaycastHit hit, Reaches, mask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.transform.IsChildOf(her) || Mathf.Abs(hit.normal.y) > Steep || hit.distance >= nearest) continue;
                nearest = hit.distance;
                wall = hit;
            }
            if (nearest == float.MaxValue) return false;
            Vector3 into = Vector3.ProjectOnPlane(-wall.normal, Vector3.up).normalized;
            if (Vector3.Dot(into, ahead) < 0.55f) return false; // she runs along it, not at it

            // Its top, and whether there is anything above that.
            Vector3 over = new Vector3(wall.point.x, feet.y, wall.point.z) + into * 0.05f;
            if (!Top(over, feet.y, mask, out float top)) return false;
            Vector3 sees = new Vector3(feet.x, top + LeastRoom * 0.5f + 0.02f, feet.z);
            float through = Vector3.ProjectOnPlane(wall.point - feet, Vector3.up).magnitude + StepsIn;
            if (Physics.SphereCast(sees, LeastRoom * 0.45f, into, out _, through, mask, QueryTriggerInteraction.Ignore) &&
                Physics.SphereCast(sees + Vector3.up * Rail, LeastRoom * 0.45f, into, out _, through, mask, QueryTriggerInteraction.Ignore)) return false;

            found.Ahead = into;
            found.Edge = new Vector3(wall.point.x, top, wall.point.z);
            // Is it wide enough to stand on? If not, she goes down on the other side.
            Vector3 on = found.Edge + into * StepsIn;
            if (Physics.Raycast(on + Vector3.up * 0.3f, Vector3.down, out RaycastHit floor, 0.55f, mask, QueryTriggerInteraction.Ignore) && floor.normal.y > Flat) found.Lands = floor.point;
            else if (Physics.Raycast(found.Edge + into * (Thickest + body * 0.5f) + Vector3.up * 0.1f, Vector3.down, out floor, top - feet.y + DeepestDrop, mask, QueryTriggerInteraction.Ignore) && floor.normal.y > Flat) found.Lands = floor.point;
            else return false;

            if (!Fits(her, found.Lands, settings.standingHeight, body, mask))
            {
                if (!Fits(her, found.Lands, settings.crouchingHeight, body, mask)) return false;
                found.Low = true;
            }
            found.Lands += Vector3.up * 0.02f;
            found.Seconds = 0.55f + 0.3f * (top - feet.y);
            return true;
        }

        /// <summary>The highest thing here that is within her reach, seen from above.</summary>
        static bool Top(Vector3 at, float feet, LayerMask mask, out float top)
        {
            top = 0f;
            float from = feet + Highest + 0.05f;
            while (from > feet + Lowest)
            {
                var start = new Vector3(at.x, from, at.z);
                if (Physics.CheckSphere(start, 0.02f, mask, QueryTriggerInteraction.Ignore))
                {
                    from -= 0.15f; // inside something: the wall over a window, or a wall that goes on up
                    continue;
                }
                if (!Physics.Raycast(start, Vector3.down, out RaycastHit hit, from - feet - Lowest, mask, QueryTriggerInteraction.Ignore) || hit.normal.y < Flat) return false;
                top = hit.point.y;
                return true;
            }
            return false;
        }

        static bool Fits(Transform her, Vector3 feet, float tall, float radius, LayerMask mask)
        {
            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (radius + 0.06f), feet + Vector3.up * (tall - radius), radius * 0.95f, touched, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!touched[i].transform.IsChildOf(her)) return false;
            return true;
        }

        /// <summary>Up first, then over, then down.</summary>
        public Vector3 At(Vector3 from, float share)
        {
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.55f, share)), over = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, share)), down = Mathf.InverseLerp(0.68f, 1f, share);
            Vector3 at = Vector3.Lerp(from, Lands, over);
            at.y = Mathf.Lerp(Mathf.Lerp(from.y, Edge.y, up), Lands.y, down * down);
            return at;
        }
    }
}
