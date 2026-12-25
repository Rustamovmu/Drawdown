using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>What a hollow cast falls into. The pieces lie about for a while, and then the ground takes them.</summary>
    public class Shards : MonoBehaviour
    {
        const int Plaster = 28, Tries = 6, Layer = 2;            // nobody looks for the ground on layer 2
        const float Lies = 40f, SinksFor = 5f, SinksBy = 0.25f;
        const float Hard = 2.2f, Outwards = 1.3f, Uneven = 0.35f;

        readonly List<Mesh> made = new List<Mesh>();
        float since, air;
        int pieces;

        /// <param name="her">She walks over them.</param>
        /// <param name="air">How much the air holds them up: nothing for plaster, a lot for paper.</param>
        public static Shards Of(SkinnedMeshRenderer skin, Vector3 push, Collider her, int pieces = Plaster, float air = 0f)
        {
            var root = new GameObject("What is left of it").AddComponent<Shards>();
            root.pieces = pieces;
            root.air = air;
            root.Make(skin, push, her);
            return root;
        }

        void Make(SkinnedMeshRenderer skin, Vector3 push, Collider her)
        {
            var whole = new Mesh();
            skin.BakeMesh(whole, true);
            Vector3[] points = whole.vertices.Select(skin.transform.TransformPoint).ToArray();
            Vector3[] normals = whole.normals.Select(n => skin.transform.TransformDirection(n)).ToArray();
            Vector2[] uvs = whole.uv;
            var corners = Enumerable.Range(0, whole.subMeshCount).Select(whole.GetTriangles).ToArray();
            Destroy(whole);

            Vector3 Middle(int[] of, int i) => (points[of[i]] + points[of[i + 1]] + points[of[i + 2]]) / 3f;
            var middles = corners.SelectMany(of => Enumerable.Range(0, of.Length / 3).Select(i => Middle(of, i * 3))).ToArray();
            var seeds = new List<Vector3>();
            while (seeds.Count < pieces) // of a few places always the one furthest from the others, so that no piece is much bigger than the rest
                seeds.Add(Enumerable.Range(0, Tries).Select(_ => middles[Random.Range(0, middles.Length)]).OrderByDescending(p => seeds.Count == 0 ? 0f : seeds.Min(s => (s - p).sqrMagnitude)).First());

            var parts = new List<int>[pieces, corners.Length];
            for (int m = 0; m < corners.Length; m++)
                for (int i = 0; i < corners[m].Length; i += 3)
                {
                    int piece = Owner(seeds, Middle(corners[m], i));
                    (parts[piece, m] ??= new List<int>()).AddRange(new[] { corners[m][i], corners[m][i + 1], corners[m][i + 2] });
                }
            Vector3 centre = skin.bounds.center;
            for (int p = 0; p < pieces; p++)
            {
                var mine = Enumerable.Range(0, corners.Length).Where(m => parts[p, m] != null).ToArray();
                if (mine.Length == 0) continue;
                Piece(seeds[p], mine.Select(m => parts[p, m]).ToArray(), mine.Select(m => skin.sharedMaterials[m]).ToArray(), points, normals, uvs, push * Hard + (seeds[p] - centre) * Outwards, her);
            }
        }

        /// <summary>The nearest, but not quite: plaster does not break along straight lines.</summary>
        static int Owner(List<Vector3> seeds, Vector3 at)
        {
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < seeds.Count; i++)
            {
                float away = (seeds[i] - at).magnitude * (1f + Uneven * (Mathf.PerlinNoise(at.x * 19f + i * 7.3f, (at.y + at.z) * 19f) - 0.5f));
                if (away >= least) continue;
                least = away;
                best = i;
            }
            return best;
        }

        void Piece(Vector3 at, List<int>[] corners, Material[] wears, Vector3[] points, Vector3[] normals, Vector2[] uvs, Vector3 speed, Collider her)
        {
            var place = new List<Vector3>();
            var up = new List<Vector3>();
            var paint = new List<Vector2>();
            var sides = corners.Select(_ => new List<int>()).ToArray();
            for (int m = 0; m < corners.Length; m++)
            {
                var known = new Dictionary<int, int>();
                for (int i = 0; i < corners[m].Count; i += 3)
                {
                    var t = new int[3];
                    for (int c = 0; c < 3; c++)
                    {
                        int from = corners[m][i + c];
                        if (!known.TryGetValue(from, out t[c]))
                        {
                            known[from] = t[c] = place.Count;
                            foreach (float side in new[] { 1f, -1f }) // outside and inside: it is a shell
                            {
                                place.Add(points[from] - at);
                                up.Add(normals[from] * side);
                                paint.Add(uvs[from]);
                            }
                        }
                    }
                    sides[m].AddRange(new[] { t[0], t[1], t[2], t[0] + 1, t[2] + 1, t[1] + 1 });
                }
            }
            var mesh = new Mesh { name = "A piece of plaster", subMeshCount = sides.Length };
            made.Add(mesh);
            mesh.SetVertices(place);
            mesh.SetNormals(up);
            mesh.SetUVs(0, paint);
            for (int m = 0; m < sides.Length; m++) mesh.SetTriangles(sides[m], m);
            mesh.RecalculateTangents();

            var piece = new GameObject("Piece", typeof(MeshFilter), typeof(MeshRenderer)) { layer = Layer };
            piece.transform.SetParent(transform, false);
            piece.transform.position = at;
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            piece.GetComponent<MeshRenderer>().sharedMaterials = wears;
            var solid = piece.AddComponent<BoxCollider>();
            solid.center = mesh.bounds.center;
            solid.size = Vector3.Max(mesh.bounds.size * 0.75f, Vector3.one * 0.03f);
            if (her != null) Physics.IgnoreCollision(solid, her);
            var body = piece.AddComponent<Rigidbody>();
            body.mass = air > 0f ? 0.05f : 0.6f;
            body.linearDamping = air * Random.Range(0.75f, 1.25f);
            body.linearVelocity = speed + Random.insideUnitSphere * 0.7f + Vector3.up * 0.6f;
            body.angularVelocity = Random.insideUnitSphere * (air > 0f ? 11f : 7f);
        }

        void Update()
        {
            float before = since;
            since += Time.deltaTime;
            if (since < Lies) return;
            if (before < Lies) foreach (Rigidbody one in GetComponentsInChildren<Rigidbody>()) one.isKinematic = true;
            transform.position += Vector3.down * (SinksBy / SinksFor * Time.deltaTime);
            if (since > Lies + SinksFor) Destroy(gameObject);
        }

        void OnDestroy()
        {
            foreach (Mesh one in made) Destroy(one);
        }
    }
}
