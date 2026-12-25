using System;
using UnityEngine;
using UnityEngine.AI;

namespace Drawdown
{
    /// <summary>Knows where something could stand near Wren: whether it could walk from there, whether she would see it, and whether anybody is about.</summary>
    public class Spots
    {
        const float SeesWithin = 50f, SeesFor = 60f;            // degrees, metres
        const float Climbs = 3f, Shoulders = 0.4f, AmongPeople = 12f;
        const int Tries = 18;

        readonly Transform wren, eyes;
        readonly Crossing crossing;
        readonly LayerMask solid;
        readonly System.Random dice;
        NavMeshPath path;

        /// <summary>The people of the town, and what she drives.</summary>
        public Townsperson[] Folk { get; set; } = new Townsperson[0];
        public Rider Rider { get; set; }

        public Spots(Transform prey, Transform herEyes, Crossing theCrossing, LayerMask whatIsSolid, System.Random chance)
        {
            wren = prey;
            eyes = herEyes;
            crossing = theCrossing;
            solid = whatIsSolid;
            dice = chance;
        }

        /// <param name="from">Degrees from where she looks to.</param>
        /// <param name="fits">What else it has to be.</param>
        public bool Find(float from, float to, float nearest, float furthest, bool inSight, Predicate<Vector3> fits, out Vector3 there)
        {
            for (int i = 0; i < Tries; i++)
            {
                Vector3 way = Quaternion.Euler(0f, eyes.eulerAngles.y + Between(from, to), 0f) * Vector3.forward;
                there = wren.position + way * Between(nearest, furthest);
                if (Good(ref there, inSight, fits)) return true;
            }
            there = default;
            return false;
        }

        /// <summary>One can stand there and walk from there to her, under the open sky, and nobody is about.</summary>
        public bool Good(ref Vector3 there, bool inSight, Predicate<Vector3> fits) => Good(ref there, wren.position, inSight, inSight ? 2f * Climbs : Climbs, fits);

        /// <summary>The same, for somebody who has to get to another place than hers.</summary>
        /// <param name="climbs">How much higher or lower than that place it may be.</param>
        public bool Good(ref Vector3 there, Vector3 to, bool inSight, float climbs, Predicate<Vector3> fits)
        {
            Vector3 at = there;
            if (!Footpath.Beyond(at) && NavMesh.SamplePosition(to, out _, 3f, NavMesh.AllAreas))
            {
                if (!Footpath.Leads(at, to, 3f, path ??= new NavMeshPath(), out at)) return false;
            }
            else if (!inSight && !WayIsClear(at, to)) return false;
            if (!Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out RaycastHit floor, 4f, solid, QueryTriggerInteraction.Ignore)) return false;
            at.y = floor.point.y;
            if (Mathf.Abs(at.y - to.y) > climbs) return false;
            if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.up, 6f, solid, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.CheckSphere(at + Vector3.up * 1.1f, 0.45f, solid, QueryTriggerInteraction.Ignore)) return false;
            if (!fits(at) || AnybodyWithin(at, AmongPeople)) return false;
            there = at;
            return Sees(at) == inSight;
        }

        /// <summary>In open country nobody has drawn a map. Then no tree may stand between them.</summary>
        bool WayIsClear(Vector3 from, Vector3 to)
        {
            Vector3 begins = from + Vector3.up * 1.1f, way = to + Vector3.up * 1.1f - begins;
            return !Physics.SphereCast(begins, Shoulders, way, out _, way.magnitude - 1f, solid, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Whether it would be in the picture, and nothing stands before it.</summary>
        public bool Sees(Vector3 there, Transform who = null)
        {
            Vector3 way = there + Vector3.up * 1.3f - Head;
            return way.magnitude <= SeesFor && Vector3.Angle(Footpath.Flat(eyes.forward), Footpath.Flat(way)) <= SeesWithin && InTheOpen(there, who);
        }

        /// <summary>Whether she looks that way, however far it is.</summary>
        public bool Ahead(Vector3 there) => Vector3.Angle(Footpath.Flat(eyes.forward), Footpath.Flat(there - Head)) <= SeesWithin;

        /// <summary>Nothing stands between her and that, whichever way she looks.</summary>
        public bool InTheOpen(Vector3 there, Transform who = null)
        {
            Vector3 way = there + Vector3.up * 1.3f - Head, from = Head + way.normalized * Mathf.Min(0.6f, way.magnitude * 0.5f); // out of herself
            return !Physics.Linecast(from, there + Vector3.up * 1.3f, out RaycastHit hit, solid, QueryTriggerInteraction.Ignore)
                || hit.collider.transform.IsChildOf(wren) || (who != null && hit.collider.transform.IsChildOf(who));
        }

        Vector3 Head => wren.position + Vector3.up * 1.55f;

        /// <summary>In the other town, in a car, or with people about her.</summary>
        public bool Safe() => (crossing != null && (crossing.Underway || crossing.Here != Town.PellLake)) || (Rider != null && Rider.Riding != null) || AnybodyWithin(wren.position, AmongPeople);

        bool AnybodyWithin(Vector3 at, float metres)
        {
            foreach (Townsperson one in Folk)
                if (one != null && one.isActiveAndEnabled && (one.transform.position - at).sqrMagnitude < metres * metres) return true;
            return false;
        }

        public float Between(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());
    }
}
