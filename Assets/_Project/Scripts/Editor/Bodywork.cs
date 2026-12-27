using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// What stands for the bodywork of a car when it meets a wall: its own outline, seen from above.
    /// So nothing of it sinks into a wall, no air stops it in front of one, and its corners are as round as they look.
    /// </summary>
    public static class Bodywork
    {
        const int Ways = 40;            // in so many directions the outermost point is looked for
        const float Same = 0.015f;      // metres: two points this close are one corner
        const float Eases = 0.5f;       // metres before and after a bend

        /// <summary>Whatever sticks out between these two heights counts; a mirror above them does not.</summary>
        public static Mesh Around(IEnumerable<Vector3> seen, float low, float high)
        {
            var from = seen.Where(p => p.y > low && p.y < high).Select(p => new Vector2(p.x, p.z)).ToArray();
            var outline = new List<Vector2>();
            for (int i = 0; i < Ways; i++)
            {
                float turn = i * Mathf.PI * 2f / Ways;
                var way = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)); // clockwise from straight ahead
                Vector2 furthest = from[0];
                foreach (Vector2 p in from)
                    if (Vector2.Dot(p, way) > Vector2.Dot(furthest, way)) furthest = p;
                if (outline.All(p => (p - furthest).magnitude > Same)) outline.Add(furthest);
            }

            // Every corner once at the bottom and once at the top.
            var corners = outline.SelectMany(p => new[] { new Vector3(p.x, low, p.y), new Vector3(p.x, high, p.y) }).ToArray();
            var faces = new List<int>();
            for (int i = 0; i < outline.Count; i++)
            {
                int here = i * 2, next = (i + 1) % outline.Count * 2;
                faces.AddRange(new[] { here, here + 1, next, next, here + 1, next + 1 });
                if (i > 0 && i < outline.Count - 1) faces.AddRange(new[] { 1, next + 1, here + 1, 0, here, next });
            }
            var shell = new Mesh { vertices = corners, triangles = faces.ToArray() };
            shell.RecalculateBounds();
            return shell;
        }

        /// <summary>The same outline, but nowhere thinner than this.</summary>
        public static Mesh Thick(Mesh it, float least)
        {
            Bounds its = it.bounds;
            Vector3 more = Vector3.Max(Vector3.zero, Vector3.one * least - its.size) * 0.5f;
            if (more == Vector3.zero) return it;
            var corners = it.vertices;
            for (int i = 0; i < corners.Length; i++)
                for (int side = 0; side < 3; side++)
                    corners[i][side] += corners[i][side] < its.center[side] ? -more[side] : more[side];
            var thick = new Mesh { vertices = corners, triangles = it.triangles };
            thick.RecalculateBounds();
            return thick;
        }

        /// <summary>
        /// The same line along the ground, but it never turns by more than this many degrees at once. Where two faces of a wall meet more
        /// sharply than about six, Unity takes the joint for a corner, and a car that glides along can catch on it and lose half its speed.
        /// </summary>
        public static List<Vector3> Eased(IReadOnlyList<Vector3> line, float most)
        {
            var eased = new List<Vector3> { line[0] };
            for (int i = 1; i < line.Count - 1; i++)
            {
                Vector3 before = line[i] - line[i - 1], after = line[i + 1] - line[i];
                float bend = Vector2.Angle(new Vector2(before.x, before.z), new Vector2(after.x, after.z));
                int parts = Mathf.CeilToInt(Mathf.Tan(bend * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(most * 0.5f * Mathf.Deg2Rad)); // it turns fastest in its middle
                if (parts < 2) eased.Add(line[i]);
                for (int n = 0; parts > 1 && n <= parts; n++) // a curve that leaves the one straight and arrives on the other
                {
                    float t = n / (float)parts;
                    eased.Add(line[i] + (t * t * after.normalized - (1f - t) * (1f - t) * before.normalized) * Eases);
                }
            }
            eased.Add(line[line.Count - 1]);
            return eased;
        }
    }
}
