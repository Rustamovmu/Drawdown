using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Drawdown
{
    /// <summary>The way from here to there over the map of where one can walk. Without a map it is a straight line.</summary>
    public class Footpath
    {
        const float MapReach = 40f, TownReach = 3f, WayOut = 12f, Rounds = 0.4f, Rim = 0.25f;

        /// <summary>The number of the map of today's streets. The Lamplighter, and those who stand in the mud, do not have it: they stay by the lake.</summary>
        public const int Streets = 3;

        readonly bool knowsTheStreets;

        public Footpath(bool knowsTheStreets = false) => this.knowsTheStreets = knowsTheStreets;

        static int Maps(bool streets) => streets ? NavMesh.AllAreas : NavMesh.AllAreas & ~(1 << Streets);

        NavMeshPath path;
        Vector3[] corners = new Vector3[0];
        Vector3 goal;
        int corner;

        /// <summary>The next place to walk to.</summary>
        public Vector3 Next(Vector3 from, Vector3 to)
        {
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
                int maps = Maps(knowsTheStreets);
                if (NavMesh.SamplePosition(from, out NavMeshHit begins, 3f, maps)
                    && NavMesh.SamplePosition(leaves ? Gate(from, to) : to, out NavMeshHit ends, leaves ? WayOut : knowsTheStreets ? TownReach : MapReach, maps))
                    NavMesh.CalculatePath(begins.position, ends.position, maps, path);
                // Where there is no way over the map, whoever follows her goes straight.
                corners = knowsTheStreets && path.status != NavMeshPathStatus.PathComplete ? new Vector3[0] : path.corners;
            }
            if (corners.Length < 2) return to;
            while (corner < corners.Length - 1 && Flat(corners[corner] - from).magnitude < Rounds) corner++;
            if (leaves && corner == corners.Length - 1 && Flat(corners[corner] - from).magnitude < Rounds) return to;
            return corners[Mathf.Min(corner, corners.Length - 1)];
        }

        /// <summary>As close to it as the map allows.</summary>
        public bool There(Vector3 from, Vector3 to, float within) => Flat(to - from).magnitude < within
            || (corners.Length > 0 && Same(goal, to) && Flat(corners[corners.Length - 1] - from).magnitude < within);

        public void Forget() => corners = new Vector3[0];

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
            if (Physics.Raycast(to + Vector3.up * 0.8f, Vector3.down, out RaycastHit floor, 2f, ground, QueryTriggerInteraction.Ignore)) to.y = floor.point.y;
            return to;
        }

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static bool Same(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 0.09f;
    }
}
