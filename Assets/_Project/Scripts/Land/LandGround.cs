using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// Builds the ground, the roads and what is left of the lake from <see cref="Land"/> when the scene opens, so none of it has to be stored.
    /// Vertex colours tell the ground shader what lies there: red is mud, green is gravel, blue is needles and moss under the trees.
    /// </summary>
    [ExecuteAlways]
    public class LandGround : MonoBehaviour
    {
        const int Cells = 24; // squares along one side of a piece
        const float RoadLift = 0.045f;

        [SerializeField] Material land, tarmac, track, water;

        Transform built;
        static readonly int Flood = Shader.PropertyToID("_FloodLine");

        public void Configure(Material ofLand, Material ofTarmac, Material ofTrack, Material ofWater)
        {
            land = ofLand;
            tarmac = ofTarmac;
            track = ofTrack;
            water = ofWater;
            Build();
        }

        void OnEnable()
        {
            if (land != null && built == null) Build();
        }

        void OnDisable() => Clear();

        void Clear()
        {
            if (built == null) return;
            foreach (var filter in built.GetComponentsInChildren<MeshFilter>()) Remove(filter.sharedMesh);
            Remove(built.gameObject);
            built = null;
        }

        static void Remove(Object thing)
        {
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }

        void Build()
        {
            Clear();
            built = new GameObject("Land (built when the scene opens)") { hideFlags = HideFlags.DontSave }.transform;
            built.SetParent(transform, false);
            Shader.SetGlobalFloat(Flood, Land.LakebedY);

            int wide = Mathf.RoundToInt((Land.East - Land.West) / Land.Net) + 1, deep = Mathf.RoundToInt((Land.North - Land.South) / Land.Net) + 1;
            // One extra row all round, so that the light runs on over the seams.
            var heights = new float[wide + 2, deep + 2];
            var kinds = new Color32[wide, deep];
            Land.Height(0f, 0f); // the roads are laid once, before everybody asks at the same time
            System.Threading.Tasks.Parallel.For(0, wide + 2, i =>
            {
                for (int k = 0; k < deep + 2; k++)
                {
                    float x = Land.West + (i - 1) * Land.Net, z = Land.South + (k - 1) * Land.Net;
                    heights[i, k] = Land.Height(x, z);
                    if (i > 0 && k > 0 && i <= wide && k <= deep) kinds[i - 1, k - 1] = Kind(x, z);
                }
            });

            for (int i = 0; i < wide - 1; i += Cells)
                for (int k = 0; k < deep - 1; k += Cells) Piece(heights, kinds, i, k, Mathf.Min(Cells, wide - 1 - i), Mathf.Min(Cells, deep - 1 - k));
            foreach (var road in Land.Roads) Ribbon(road);
            Lake();
        }

        void Piece(float[,] heights, Color32[,] kindsHere, int i0, int k0, int wide, int deep)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var kinds = new List<Color32>();
            var triangles = new List<int>();
            for (int k = 0; k <= deep; k++)
                for (int i = 0; i <= wide; i++)
                {
                    int a = i0 + i + 1, b = k0 + k + 1;
                    float x = Land.West + (a - 1) * Land.Net, z = Land.South + (b - 1) * Land.Net;
                    points.Add(new Vector3(x, heights[a, b], z));
                    normals.Add(new Vector3(heights[a - 1, b] - heights[a + 1, b], 2f * Land.Net, heights[a, b - 1] - heights[a, b + 1]).normalized);
                    kinds.Add(kindsHere[a - 1, b - 1]);
                }
            for (int k = 0; k < deep; k++)
                for (int i = 0; i < wide; i++)
                {
                    float x = Land.West + (i0 + i) * Land.Net, z = Land.South + (k0 + k) * Land.Net;
                    if (AlreadyThere(x, z)) continue;
                    int a = k * (wide + 1) + i, b = a + 1, c = a + wide + 1, d = c + 1;
                    triangles.AddRange(new[] { a, d, b, a, c, d });
                }
            if (triangles.Count == 0) return;
            Add("Ground", points, normals, kinds, null, triangles, land).AddComponent<LandTag>();
        }

        /// <summary>The street, the bank below it and the floor of Old Pell are built by hand.</summary>
        static bool AlreadyThere(float x, float z) =>
            x >= -Land.TownHalfWidth && x + Land.Net <= Land.TownHalfWidth && z >= Land.TownSouth && z + Land.Net <= 226f;

        static Color32 Kind(float x, float z)
        {
            float inshore = Land.Inshore(x, z), edge = Land.RoadEdge(x, z), gravel = 1f - Land.Smooth(0.4f, 2.6f, edge);
            foreach (var plot in Land.PlotsNear(x, z))
                gravel = Mathf.Max(gravel, plot.Gravel ? 1f - Land.Smooth(-0.5f, 2.5f, plot.Outside(x, z)) : 0f);
            float mud = x > Land.DamX + 3f ? 0f : Land.Smooth(-3f, 5f, inshore);
            return new Color(mud, gravel, Forest.Thickness(x, z), 1f);
        }

        void Ribbon(Land.Road road)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var along = new List<Vector2>();
            var triangles = new List<int>();
            const int Across = 5;
            float lift = RoadLift - (road.Surface == Surface.Road ? 0f : 0.02f); // where they meet, the tarmac lies on top
            float metres = 0f, half = road.Width * 0.5f;
            for (int i = 0; i < road.Points.Length; i++)
            {
                Vector3 here = road.Points[i], way = road.Points[Mathf.Min(i + 1, road.Points.Length - 1)] - road.Points[Mathf.Max(i - 1, 0)];
                if (i > 0) metres += Vector3.Distance(here, road.Points[i - 1]);
                Vector3 side = Vector3.Cross(Vector3.up, way).normalized;
                for (int k = 0; k < Across; k++)
                {
                    float off = (k / (Across - 1f) * 2f - 1f) * half;
                    Vector3 p = here + side * off;
                    // Higher in the middle, so that the rain runs off.
                    p.y = Land.Drawn(p.x, p.z) + lift + 0.05f * (1f - off * off / (half * half));
                    points.Add(p);
                    normals.Add(Vector3.up);
                    along.Add(new Vector2(off, off / half));
                }
            }
            for (int i = 0; i + 1 < road.Points.Length; i++)
                for (int k = 0; k + 1 < Across; k++)
                {
                    int a = i * Across + k, b = a + 1, c = a + Across, d = c + 1;
                    triangles.AddRange(new[] { a, c, d, a, d, b });
                }
            var strip = Add(road.Name, points, normals, null, along, triangles, road.Surface == Surface.Road ? tarmac : track);
            strip.GetComponent<MeshFilter>().sharedMesh.RecalculateNormals();
            strip.AddComponent<SurfaceTag>().surface = road.Surface;
        }

        void Lake()
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var corner in new[] { (8f, 118f), (Land.DamX, 118f), (8f, 276f), (Land.DamX, 276f) })
            {
                points.Add(new Vector3(corner.Item1, Land.WaterY, corner.Item2));
                normals.Add(Vector3.up);
            }
            triangles.AddRange(new[] { 0, 2, 3, 0, 3, 1 });
            var lake = Add("What is left of the lake", points, normals, null, null, triangles, water);
            Remove(lake.GetComponent<Collider>());
        }

        GameObject Add(string name, List<Vector3> points, List<Vector3> normals, List<Color32> kinds, List<Vector2> along, List<int> triangles, Material material)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            if (kinds != null) mesh.SetColors(kinds);
            if (along != null) mesh.SetUVs(0, along);
            mesh.SetTriangles(triangles, 0);
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)) { hideFlags = HideFlags.DontSave };
            thing.transform.SetParent(built, false);
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            thing.GetComponent<MeshCollider>().sharedMesh = mesh;
            var part = thing.GetComponent<MeshRenderer>();
            part.sharedMaterial = material;
            part.shadowCastingMode = ShadowCastingMode.Off;
            return thing;
        }
    }
}
