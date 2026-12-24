using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>What a window breaks into: long pieces that run out from where it was hit. A few of them stay in the frame.</summary>
    public class Splinters : MonoBehaviour
    {
        const int Rays = 11, Layer = 2;                 // nobody looks for the ground on layer 2
        const float Lies = 9f, Stays = 0.3f, Hard = 2.6f;

        readonly List<Mesh> made = new List<Mesh>();
        float since;

        /// <param name="window">Its middle, its right and its up.</param>
        /// <param name="hit">Where it was hit, measured from there.</param>
        public static Splinters Of(Transform window, Vector2 size, Vector2 hit, Vector3 push, Material material)
        {
            var root = new GameObject("Broken glass").AddComponent<Splinters>();
            root.transform.SetPositionAndRotation(window.position, window.rotation);
            root.Break(window, size * 0.5f, hit, push, material);
            return root;
        }

        void Break(Transform window, Vector2 half, Vector2 hit, Vector3 push, Material material)
        {
            var her = FindFirstObjectByType<CharacterController>();
            var middle = new Vector2(Mathf.Clamp(hit.x, -half.x * 0.8f, half.x * 0.8f), Mathf.Clamp(hit.y, -half.y * 0.8f, half.y * 0.8f));
            var rim = new Vector2[Rays];
            var ring = new Vector2[Rays];
            var angles = new float[Rays];
            for (int i = 0; i < Rays; i++)
            {
                angles[i] = (i + Random.Range(-0.35f, 0.35f)) * Mathf.PI * 2f / Rays;
                rim[i] = ToTheEdge(middle, angles[i], half);
                ring[i] = Vector2.Lerp(middle, rim[i], Random.Range(0.22f, 0.5f));
            }
            for (int i = 0; i < Rays; i++)
            {
                int n = (i + 1) % Rays;
                Piece(new List<Vector2> { middle, ring[i], ring[n] }, window, push, material, her, false);
                var outer = new List<Vector2> { ring[i], rim[i] };
                foreach (var corner in Corners(middle, half, angles[i], angles[n] + (n == 0 ? Mathf.PI * 2f : 0f))) outer.Add(corner);
                outer.Add(rim[n]);
                outer.Add(ring[n]);
                Piece(outer, window, push, material, her, Random.value < Stays);
            }
        }

        static Vector2 ToTheEdge(Vector2 from, float angle, Vector2 half)
        {
            var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float x = Mathf.Abs(way.x) < 0.0001f ? float.MaxValue : ((way.x > 0f ? half.x : -half.x) - from.x) / way.x;
            float y = Mathf.Abs(way.y) < 0.0001f ? float.MaxValue : ((way.y > 0f ? half.y : -half.y) - from.y) / way.y;
            return from + way * Mathf.Min(x, y);
        }

        /// <summary>The corners of the window that lie between two of the rays, in the order in which they come.</summary>
        static List<Vector2> Corners(Vector2 middle, Vector2 half, float from, float to)
        {
            var found = new List<(float, Vector2)>();
            foreach (var corner in new[] { new Vector2(half.x, half.y), new Vector2(-half.x, half.y), new Vector2(-half.x, -half.y), new Vector2(half.x, -half.y) })
            {
                float angle = Mathf.Atan2(corner.y - middle.y, corner.x - middle.x);
                while (angle < from) angle += Mathf.PI * 2f;
                if (angle < to) found.Add((angle, corner));
            }
            found.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return found.ConvertAll(f => f.Item2);
        }

        void Piece(List<Vector2> outline, Transform window, Vector3 push, Material material, Collider her, bool stays)
        {
            Vector2 centre = Vector2.zero;
            foreach (var p in outline) centre += p / outline.Count;
            var points = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var p in outline) points.Add(p - centre);
            for (int i = 1; i + 1 < outline.Count; i++) triangles.AddRange(new[] { 0, i, i + 1, 0, i + 1, i });
            var mesh = new Mesh { name = "Splinter" };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var normals = new Vector3[points.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.forward;
            mesh.normals = normals;
            made.Add(mesh);

            var piece = new GameObject("Splinter", typeof(MeshFilter), typeof(MeshRenderer)) { layer = Layer };
            piece.transform.SetParent(transform, false);
            piece.transform.localPosition = centre;
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            var look = piece.GetComponent<MeshRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            if (stays) return;
            var body = piece.AddComponent<BoxCollider>();
            body.size = new Vector3(Mathf.Max(0.02f, mesh.bounds.size.x * 0.8f), Mathf.Max(0.02f, mesh.bounds.size.y * 0.8f), 0.012f);
            body.center = mesh.bounds.center;
            if (her != null) Physics.IgnoreCollision(body, her);
            var falls = piece.AddComponent<Rigidbody>();
            falls.mass = 0.2f;
            falls.linearVelocity = push * (Hard * Random.Range(0.3f, 1f)) + Random.insideUnitSphere * 0.6f;
            falls.angularVelocity = Random.insideUnitSphere * 7f;
            Destroy(piece, Lies + Random.Range(0f, 3f));
        }

        void OnDestroy()
        {
            foreach (var mesh in made) Destroy(mesh);
        }
    }
}
