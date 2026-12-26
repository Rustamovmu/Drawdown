using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Leaves that come down from the maples near whoever looks, more of them in a gust. They lie on what is under them,
    /// and fly up again for the wind, for running feet and for cars. A stray one comes on the wind wherever she is outside.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer)), DefaultExecutionOrder(75)]
    public class Leaves : MonoBehaviour
    {
        public enum Is { Gone, Falling, Lying }

        public struct Leaf
        {
            public Is now;
            public Vector3 at;
            internal Vector3 way, up;
            internal Quaternion turn;
            internal float phase, swing, size, age, ground, untilLook, stays;
            internal int picture;
        }

        public const int Most = 180;
        const float From = 38f, Forgotten = 48f;                    // metres: which maples let go of leaves, and from where on nobody sees one
        const float Sheds = 0.55f, ShedsInAGust = 3.2f;             // leaves a second, for one maple
        const float Strays = 0.35f;
        const float Sinks = 0.95f, LookEvery = 0.4f, Shrinks = 1.2f;
        const float Lifts = 0.8f;                                   // from this gust on the wind picks one up
        const float Feet = 0.75f, Wheels = 2.4f, FastEnough = 2.2f; // metres, metres a second
        const float Long = 0.17f;                                   // metres, stem and all: a little more than life size, or nobody would see them
        const float Step = 0.45f;                                   // metres: what stands this much higher than a leaf is no ground for it
        const float Clear = 0.06f;                                  // metres it keeps from a wall
        const int Corners = 6;

        // Where each leaf lies on its picture, in 1024ths: x, y, width, height. See make_maple_leaves.py.
        static readonly int[] Pictures =
        {
            11, 4, 225, 122, 290, 26, 167, 84, 536, 14, 180, 95, 790, 8, 217, 111, 10, 133, 227, 109, 274, 142, 204, 96, 558, 159, 163, 73, 783, 139, 231, 105,
            12, 264, 221, 113, 280, 260, 209, 112, 524, 271, 228, 97, 769, 265, 234, 111, 4, 387, 247, 117, 284, 394, 196, 100, 523, 389, 224, 109, 792, 392, 182, 111
        };

        [SerializeField] Forest forest;
        [SerializeField] Crossing crossing;

        readonly Leaf[] all = new Leaf[Most];
        readonly Vector3[] points = new Vector3[Most * Corners], normals = new Vector3[Most * Corners];
        readonly Vector2[] pictures = new Vector2[Most * Corners];
        readonly List<Forest.Tree> maples = new List<Forest.Tree>();
        readonly List<int> near = new List<int>();
        readonly Dictionary<Transform, Vector3> walked = new Dictionary<Transform, Vector3>();
        Mesh mesh;
        MeshRenderer drawn;
        float untilNear, owes, owesStray;
        int next, turn;

        public IReadOnlyList<Leaf> All => all;

        void Awake()
        {
            drawn = GetComponent<MeshRenderer>();
            mesh = new Mesh { name = "Leaves in the wind" };
            mesh.MarkDynamic();
            var colours = new Color[Most * Corners];
            for (int i = 0; i < colours.Length; i++) colours[i] = new Color(0.9f, 0f, 0f, Forest.LeafPicture / 15f);
            var faces = new int[Most * 12];
            for (int i = 0; i < Most; i++)
            {
                int c = i * Corners, f = i * 12;
                int[] one = { 0, 1, 3, 0, 3, 2, 1, 0, 4, 1, 4, 5 }; // two halves, folded along the vein in the middle
                for (int k = 0; k < one.Length; k++) faces[f + k] = c + one[k];
            }
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.uv = pictures;
            mesh.colors = colours;
            mesh.triangles = faces;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void Start()
        {
            foreach (var tree in forest.AllTrees)
                if (Forest.IsMaple(forest.KindOf(tree).name)) maples.Add(tree);
        }

        void OnDestroy() => Destroy(mesh);

        void LateUpdate()
        {
            Camera camera = Camera.main;
            float dt = Time.deltaTime;
            if (camera == null || dt <= 0f) return;
            bool here = crossing.Underway || crossing.Here == Town.PellLake;
            drawn.enabled = here;
            if (!here)
            {
                for (int i = 0; i < Most; i++) all[i].now = Is.Gone;
                return;
            }
            Vector3 eye = camera.transform.position;
            float time = Time.time;
            Shed(eye, time, dt);
            Stir(dt);
            for (int i = 0; i < Most; i++)
            {
                if (all[i].now == Is.Falling) Fall(ref all[i], time, dt);
                else if (all[i].now == Is.Lying) Lie(ref all[i], eye, time, dt);
                if (all[i].now != Is.Gone && (all[i].at - eye).sqrMagnitude > Forgotten * Forgotten) all[i].now = Is.Gone;
                Shape(i);
            }
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, pictures);
            mesh.bounds = new Bounds(eye, Vector3.one * Forgotten * 2f);
        }

        // ---- where they come from ----

        void Shed(Vector3 eye, float time, float dt)
        {
            untilNear -= dt;
            if (untilNear <= 0f)
            {
                untilNear = 1f;
                near.Clear();
                for (int i = 0; i < maples.Count; i++)
                    if ((maples[i].At - eye).sqrMagnitude < From * From) near.Add(i);
            }
            foreach (int i in near)
            {
                float gust = Breeze.Gust(maples[i].At, time);
                owes += Mathf.Lerp(Sheds, ShedsInAGust, gust) * dt / Mathf.Max(1f, near.Count / 4f);
                if (owes < 1f) continue;
                owes -= 1f;
                // From the outside of its crown.
                Bounds crown = forest.KindOf(maples[i]).near.bounds;
                float size = maples[i].Size, round = Random.value * Mathf.PI * 2f, out_ = Mathf.Sqrt(Random.Range(0.2f, 1f)) * crown.extents.x * 0.85f * size;
                LetGo(maples[i].At + new Vector3(Mathf.Cos(round) * out_, crown.max.y * size * Random.Range(0.4f, 0.85f), Mathf.Sin(round) * out_));
            }
            owesStray += Strays * dt;
            if (owesStray < 1f) return;
            owesStray -= 1f;
            Vector3 across = Vector3.Cross(Vector3.up, Breeze.Way);
            Vector3 from = eye - Breeze.Way * Random.Range(4f, 16f) + across * Random.Range(-14f, 14f);
            from.y = Mathf.Max(Land.Drawn(from.x, from.z), eye.y - 1.7f) + Random.Range(3f, 7f);
            if (!Physics.Raycast(from, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore)) LetGo(from); // not out of somebody's ceiling
        }

        void LetGo(Vector3 from)
        {
            // The one after the last that was let go: the oldest is taken back first.
            for (int i = 0; i < Most && all[next].now != Is.Gone; i++)
            {
                if (i == 40) break;
                next = (next + 1) % Most;
            }
            ref Leaf leaf = ref all[next];
            next = (next + 1) % Most;
            leaf = new Leaf
            {
                now = Is.Falling, at = from, up = Vector3.up, turn = Random.rotation, phase = Random.value * 6.28f, swing = Random.Range(2.4f, 3.6f), size = Random.Range(0.75f, 1.2f),
                stays = Random.Range(40f, 90f), picture = Random.Range(0, 16)
            };
            Look(ref leaf, from.y);
        }

        // ---- in the air ----

        void Fall(ref Leaf leaf, float time, float dt)
        {
            leaf.untilLook -= dt;
            if (leaf.untilLook <= 0f) Look(ref leaf, leaf.at.y);
            // It slides from side to side, and sinks fastest between two turns.
            float t = leaf.phase + time * leaf.swing;
            Vector3 side = Quaternion.Euler(0f, leaf.phase * 57.3f, 0f) * Vector3.right;
            Vector3 wish = Breeze.At(leaf.at, time) + side * (Mathf.Sin(t) * 1.1f) + Vector3.down * (Sinks * (0.45f + 0.85f * Mathf.Abs(Mathf.Sin(t))));
            leaf.way = Vector3.Lerp(leaf.way, wish, 1f - Mathf.Exp(-3f * dt));
            Vector3 goes = leaf.way * dt, along = new Vector3(goes.x, 0f, goes.z);
            if (Physics.Raycast(leaf.at + Vector3.up * 0.04f, along, out RaycastHit wall, along.magnitude + 0.1f, ~0, QueryTriggerInteraction.Ignore) && wall.normal.y < 0.5f)
            {
                // Down along it, not through it, and never so close that it touches.
                Vector3 off = new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
                float room = Vector3.Dot(leaf.at - wall.point, off);
                goes = off * Mathf.Max(0f, Clear - room) + Vector3.up * goes.y;
                leaf.way -= off * Mathf.Min(0f, Vector3.Dot(leaf.way, off));
            }
            leaf.at += goes;
            Quaternion rocks = Quaternion.AngleAxis(leaf.phase * 57.3f + time * 40f * (leaf.picture % 2 == 0 ? 1f : -1f), Vector3.up) * Quaternion.Euler(Mathf.Cos(t) * 55f, 0f, Mathf.Sin(t * 0.7f) * 35f);
            leaf.turn = Quaternion.Slerp(leaf.turn, rocks, 1f - Mathf.Exp(-6f * dt));
            if (leaf.at.y > leaf.ground + 0.02f || leaf.way.y > 0f) return;
            Look(ref leaf, leaf.at.y); // the wind may have carried it off that wall since
            if (leaf.at.y < leaf.ground) Look(ref leaf, leaf.ground); // it has sunk in a little, and from down there it misses a ledge right above
            if (leaf.at.y > leaf.ground + 0.05f) return;
            if (leaf.at.y < leaf.ground - Step)
            {
                leaf.now = Is.Gone; // it got into something after all
                return;
            }
            leaf.now = Is.Lying;
            leaf.age = 0f;
            leaf.at.y = leaf.ground + 0.02f;
            leaf.turn = Quaternion.FromToRotation(Vector3.up, leaf.up) * Quaternion.Euler(Random.Range(-9f, 9f), Random.value * 360f, Random.Range(-9f, 9f));
        }

        /// <summary>What is under it: a roof, a car park, the road.</summary>
        /// <param name="height">What stands a step higher than this is no ground for it.</param>
        static void Look(ref Leaf leaf, float height)
        {
            leaf.untilLook = LookEvery * Random.Range(0.7f, 1.3f);
            leaf.ground = Land.Drawn(leaf.at.x, leaf.at.z);
            leaf.up = Vector3.up;
            if (!Physics.Raycast(new Vector3(leaf.at.x, height + Step + 0.1f, leaf.at.z), Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider is CharacterController || hit.rigidbody != null) return; // somebody's head goes on, and the leaf would hang in the air
            leaf.ground = hit.point.y;
            leaf.up = hit.normal.y > 0.5f ? hit.normal : Vector3.up;
        }

        // ---- on the ground ----

        void Lie(ref Leaf leaf, Vector3 eye, float time, float dt)
        {
            leaf.age += dt;
            if (leaf.age > leaf.stays) leaf.now = Is.Gone;
            else if (Breeze.Gust(leaf.at, time) > Lifts && Random.value < 0.35f * dt) Up(ref leaf, Breeze.At(leaf.at, time) * 1.1f, Random.Range(0.7f, 1.7f));
        }

        void Up(ref Leaf leaf, Vector3 way, float high)
        {
            leaf.now = Is.Falling;
            leaf.way = way + Vector3.up * high;
            leaf.phase = Random.value * 6.28f;
            leaf.untilLook = 0f;
            leaf.at.y += 0.03f;
        }

        /// <summary>Running feet and wheels.</summary>
        void Stir(float dt)
        {
            turn = (turn + 1) % 3;
            foreach (Transform walker in Forest.Walkers)
            {
                if (walker == null) continue;
                Vector3 at = walker.position;
                Vector3 went = walked.TryGetValue(walker, out Vector3 was) ? (at - was) / dt : Vector3.zero;
                walked[walker] = at;
                went.y = 0f;
                float fast = went.magnitude;
                if (fast < FastEnough || fast > 60f) continue;
                float reach = fast > 9f ? Wheels : Feet;
                for (int i = turn; i < Most; i += 3)
                {
                    if (all[i].now != Is.Lying || Mathf.Abs(all[i].at.y - at.y) > 1f) continue;
                    Vector3 off = all[i].at - at;
                    off.y = 0f;
                    if (off.sqrMagnitude > reach * reach) continue;
                    Up(ref all[i], went * Random.Range(0.15f, 0.4f) + off.normalized * Random.Range(0.3f, 1.2f), Random.Range(0.8f, 1.6f) * Mathf.Min(1.6f, fast / 5f));
                }
            }
        }

        // ---- what is drawn ----

        void Shape(int i)
        {
            int c = i * Corners;
            ref Leaf leaf = ref all[i];
            if (leaf.now == Is.Gone)
            {
                for (int k = 0; k < Corners; k++) points[c + k] = Vector3.zero;
                return;
            }
            int p = leaf.picture * 4;
            float x = Pictures[p], y = Pictures[p + 1], wide = Pictures[p + 2], high = Pictures[p + 3];
            float size = Long * leaf.size * Mathf.Clamp01(leaf.now == Is.Lying ? (leaf.stays - leaf.age) / Shrinks : 1f);
            float half = wide / 220f * size * 0.5f, side = high / 220f * size * 0.5f, fold = side * 0.45f;
            Vector3 along = leaf.turn * new Vector3(half, 0f, 0f), across = leaf.turn * new Vector3(0f, fold, side), back = leaf.turn * new Vector3(0f, fold, -side);
            points[c] = leaf.at - along;
            points[c + 1] = leaf.at + along;
            points[c + 2] = leaf.at - along + across;
            points[c + 3] = leaf.at + along + across;
            points[c + 4] = leaf.at - along + back;
            points[c + 5] = leaf.at + along + back;
            Vector3 up = leaf.turn * Vector3.up;
            if (up.y < 0f) up = -up;
            for (int k = 0; k < Corners; k++) normals[c + k] = up;
            const float One = 1f / 1024f;
            pictures[c] = new Vector2(x * One, 1f - (y + high * 0.5f) * One);
            pictures[c + 1] = new Vector2((x + wide) * One, 1f - (y + high * 0.5f) * One);
            pictures[c + 2] = new Vector2(x * One, 1f - y * One);
            pictures[c + 3] = new Vector2((x + wide) * One, 1f - y * One);
            pictures[c + 4] = new Vector2(x * One, 1f - (y + high) * One);
            pictures[c + 5] = new Vector2((x + wide) * One, 1f - (y + high) * One);
        }
    }
}
