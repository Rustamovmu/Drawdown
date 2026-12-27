using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Drawdown
{
    /// <summary>The way from here to there over the map of where one can walk. Without a map it is a straight line.</summary>
    public class Footpath
    {
        const float MapReach = 40f, TownReach = 3f, WayOut = 12f, Rounds = 0.4f, AtIt = 0.12f, Rim = 0.25f, NewerIsBetter = 1f, CloseBy = 1.5f, Slides = 0.3f;

        /// <summary>The number of the map of today's streets. The Lamplighter, and those who stand in the mud, do not have it: they stay by the lake.</summary>
        public const int Streets = 3;

        readonly bool knowsTheStreets;

        public Footpath(bool knowsTheStreets = false) => this.knowsTheStreets = knowsTheStreets;

        static int Maps(bool streets) => streets ? NavMesh.AllAreas : NavMesh.AllAreas & ~(1 << Streets);

        NavMeshPath path;
        Vector3[] corners = new Vector3[0];
        Vector3 goal, stands;
        int corner, map; // which of the maps it has found its way on

        /// <summary>
        /// The whole way from here to there. Around the lake the map of today's streets lies over the older one, and no way leads from one to the other:
        /// so it is looked for on each of them. Today's is right about every house; the older one is taken where today's does not reach.
        /// </summary>
        public static bool Leads(Vector3 from, Vector3 to, float reach, NavMeshPath path, out Vector3 begins) => Leads(from, to, reach, path, out begins, out _);

        static bool Leads(Vector3 from, Vector3 to, float reach, NavMeshPath path, out Vector3 begins, out int best)
        {
            begins = from;
            best = 0;
            float off = float.MaxValue;
            foreach (int map in new[] { 1 << Streets, Maps(false) })
            {
                if (!Nearest(from, TownReach, map, out NavMeshHit one) || !Nearest(to, reach, map, out NavMeshHit other)) continue;
                float aside = Flat(one.position - from).magnitude + Flat(other.position - to).magnitude + (map == 1 << Streets ? 0f : NewerIsBetter);
                if (aside >= off || !NavMesh.CalculatePath(one.position, other.position, map, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                off = aside;
                best = map;
                begins = one.position;
            }
            if (best == 0 || !Nearest(to, reach, best, out NavMeshHit ends)) return false;
            return NavMesh.CalculatePath(begins, ends.position, best, path);
        }

        /// <summary>First close by: asked for everything within three metres, Unity takes the roof right above her before the floor a step beside her, and no way leads up there.</summary>
        static bool Nearest(Vector3 at, float reach, int map, out NavMeshHit on) =>
            NavMesh.SamplePosition(at, out on, Mathf.Min(reach, CloseBy), map) || reach > CloseBy && NavMesh.SamplePosition(at, out on, reach, map);

        /// <summary>The next place to walk to.</summary>
        public Vector3 Next(Vector3 from, Vector3 to)
        {
            stands = from;
            bool leaves = knowsTheStreets && Beyond(to);
            if (leaves && Beyond(from))
            {
                Forget();
                return to;
            }
            if (!Same(to, goal) || corners.Length == 0)
            {
                goal = to;
                corner = 1;
                path ??= new NavMeshPath();
                path.ClearCorners();
                // Where there is no way over the map, whoever follows her goes straight.
                if (knowsTheStreets) corners = Leads(from, leaves ? Gate(from, to) : to, leaves ? WayOut : TownReach, path, out _, out map) ? path.corners : new Vector3[0];
                else
                {
                    int maps = Maps(false);
                    if (NavMesh.SamplePosition(from, out NavMeshHit begins, 3f, maps) && NavMesh.SamplePosition(to, out NavMeshHit ends, MapReach, maps))
                        NavMesh.CalculatePath(begins.position, ends.position, maps, path);
                    corners = path.corners;
                }
            }
            if (corners.Length < 2) return to;
            while (corner < corners.Length - 1 && Passed(from)) corner++;
            if (leaves && corner == corners.Length - 1 && Flat(corners[corner] - from).magnitude < Rounds) return to;
            return corners[Mathf.Min(corner, corners.Length - 1)];
        }

        /// <summary>A corner may be cut a little, but not through the wall it goes round.</summary>
        bool Passed(Vector3 from)
        {
            float away = Flat(corners[corner] - from).magnitude;
            if (away < AtIt || away < Rounds && !knowsTheStreets) return true;
            return away < Rounds && NavMesh.SamplePosition(from, out NavMeshHit on, Rounds, map) && !NavMesh.Raycast(on.position, corners[corner + 1], out _, map);
        }

        /// <summary>Keeps to the map it has found its way on, and puts the foot on the ground.</summary>
        public Vector3 Keeps(Vector3 to, LayerMask ground)
        {
            if (!knowsTheStreets || corners.Length < 2 || Beyond(to) || !NavMesh.SamplePosition(to, out NavMeshHit on, 0.6f, map)) return OnGround(to, ground, knowsTheStreets);
            return Down(Blocked(to, on.position) ? OverTheCorner((to - stands).magnitude) : on.position, ground);
        }

        /// <summary>It has cut the last corner so closely that the edge of the map lies across its way.</summary>
        bool Blocked(Vector3 to, Vector3 on)
        {
            float wants = Flat(to - stands).magnitude, off = Flat(corners[Mathf.Min(corner, corners.Length) - 1] - stands).magnitude;
            return wants > 0.001f && off > 0.01f && off < Rounds + AtIt && Flat(on - stands).magnitude < wants * Slides;
        }

        /// <summary>From the corner itself the next piece of the way is free.</summary>
        Vector3 OverTheCorner(float step) => Vector3.MoveTowards(stands, corners[Mathf.Min(corner, corners.Length) - 1], step);

        /// <summary>As close to it as the map allows.</summary>
        public bool There(Vector3 from, Vector3 to, float within) => Flat(to - from).magnitude < within
            || (corners.Length > 0 && Same(goal, to) && Flat(corners[corners.Length - 1] - from).magnitude < within);

        public void Forget() => corners = new Vector3[0];

        /// <summary>No map has told it the way, so whoever walks has to look for himself what stands in it.</summary>
        public bool Straight => corners.Length < 2;

        /// <summary>Open country: the maps of today's streets have ended. Nobody walks round anything there, and nothing holds them.</summary>
        public static bool Beyond(Vector3 at) => !On(at, out _, out bool any) && any;

        static bool On(Vector3 at, out Bounds map, out bool any)
        {
            map = default;
            any = false;
            foreach (NavMeshSurface one in NavMeshSurface.activeSurfaces)
            {
                if (one.defaultArea != Streets) continue;
                any = true;
                map = new Bounds(one.transform.position + one.center, one.size - new Vector3(Rim, 0f, Rim) * 2f);
                if (at.x > map.min.x && at.x < map.max.x && at.z > map.min.z && at.z < map.max.z) return true;
            }
            return false;
        }

        /// <summary>Where one leaves the map to get there.</summary>
        static Vector3 Gate(Vector3 from, Vector3 to)
        {
            if (!On(from, out Bounds map, out _)) return to;
            Vector3 gate = map.ClosestPoint(to);
            return new Vector3(gate.x, from.y, gate.z);
        }

        /// <summary>Keeps to the map, if there is one, and puts the foot on the ground.</summary>
        public static Vector3 OnGround(Vector3 to, LayerMask ground, bool knowsTheStreets = false)
        {
            if (!(knowsTheStreets && Beyond(to)) && NavMesh.SamplePosition(to, out NavMeshHit onMap, knowsTheStreets ? 0.6f : 1.5f, Maps(knowsTheStreets))) to = onMap.position;
            return Down(to, ground);
        }

        static Vector3 Down(Vector3 to, LayerMask ground)
        {
            if (Physics.Raycast(to + Vector3.up * 0.8f, Vector3.down, out RaycastHit floor, 2f, ground, QueryTriggerInteraction.Ignore)) to.y = floor.point.y;
            return to;
        }

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static bool Same(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 0.09f;
    }
}
