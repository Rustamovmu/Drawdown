using UnityEngine;
using UnityEngine.AI;

namespace Drawdown
{
    /// <summary>The way from here to there over the map of where one can walk. Without a map it is a straight line.</summary>
    public class Footpath
    {
        const float MapReach = 40f, Rounds = 0.4f;

        NavMeshPath path;
        Vector3[] corners = new Vector3[0];
        Vector3 goal;
        int corner;

        /// <summary>The next place to walk to.</summary>
        public Vector3 Next(Vector3 from, Vector3 to)
        {
            if (!Same(to, goal) || corners.Length == 0)
            {
                goal = to;
                corner = 1;
                path ??= new NavMeshPath();
                path.ClearCorners();
                if (NavMesh.SamplePosition(from, out NavMeshHit begins, 3f, NavMesh.AllAreas)
                    && NavMesh.SamplePosition(to, out NavMeshHit ends, MapReach, NavMesh.AllAreas))
                    NavMesh.CalculatePath(begins.position, ends.position, NavMesh.AllAreas, path);
                corners = path.corners;
            }
            if (corners.Length < 2) return to;
            while (corner < corners.Length - 1 && Flat(corners[corner] - from).magnitude < Rounds) corner++;
            return corners[Mathf.Min(corner, corners.Length - 1)];
        }

        /// <summary>As close to it as the map allows.</summary>
        public bool There(Vector3 from, Vector3 to, float within) => Flat(to - from).magnitude < within
            || (corners.Length > 0 && Same(goal, to) && Flat(corners[corners.Length - 1] - from).magnitude < within);

        public void Forget() => corners = new Vector3[0];

        /// <summary>Keeps to the map, if there is one, and puts the foot on the ground.</summary>
        public static Vector3 OnGround(Vector3 to, LayerMask ground)
        {
            if (NavMesh.SamplePosition(to, out NavMeshHit onMap, 1.5f, NavMesh.AllAreas)) to = onMap.position;
            if (Physics.Raycast(to + Vector3.up * 0.8f, Vector3.down, out RaycastHit floor, 2f, ground, QueryTriggerInteraction.Ignore)) to.y = floor.point.y;
            return to;
        }

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static bool Same(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 0.09f;
    }
}
