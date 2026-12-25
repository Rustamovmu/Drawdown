using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// Thousands of firs, and what grows under them. Nothing is stored: every plant's place follows from <see cref="Land"/> and a few numbers,
    /// so the forest is the same every time. Trees are drawn as real models close by, simple ones further off, and pictures in the distance.
    /// </summary>
    [ExecuteAlways]
    public class Forest : MonoBehaviour
    {
        public const float CellSize = 20f;
        const float TreeSpacing = 3.9f, UndergrowthSpacing = 1.05f;
        const float NearEnds = 22f, MiddleEnds = 60f, Blend = 5f;      // metres
        const float UndergrowthNear = 9f, UndergrowthEnds = 38f, TreesEnd = 330f, ShadowsEnd = 44f;
        const float RealShadowsEnd = 17f; // from there on the picture of a tree casts it: two triangles instead of two thousand
        const float TrunkReach = 9f;

        public enum Grows { AsTree, Under }

        [Serializable]
        public class Kind
        {
            public string name;
            public Grows grows;
            public Mesh near, middle;
            [Tooltip("How often it is chosen, compared with the others.")]
            public float share = 1f;
            public Vector2 size = Vector2.one;
            [Tooltip("The trunk at chest height, in metres. 0 for something to walk through.")]
            public float trunk;
            [Tooltip("How deep it sits in the ground.")]
            public float sunk;
            [Tooltip("Where it likes to grow: 1 only deep in the forest, -1 only in the open.")]
            public float shade;
            [Tooltip("Which row of the picture sheet shows it from far away.")]
            public int row;
            [Tooltip("Width and height of that picture, in metres.")]
            public Vector2 picture;
        }

        public struct Tree
        {
            public Vector3 At;
            public float Yaw, Size;
            public int Kind;
            internal Matrix4x4 Place;
        }

        class Cell
        {
            public Bounds Around;
            public float Away;
            public readonly List<Tree> Trees = new List<Tree>();
            public List<Tree> Under;
            public Vector2Int At;
        }

        [SerializeField] Kind[] kinds = new Kind[0];
        [SerializeField] Material material, picture;
        [SerializeField] Mesh card;
        [SerializeField] Crossing crossing;

        readonly Dictionary<Vector2Int, Cell> cells = new Dictionary<Vector2Int, Cell>();
        readonly List<Cell> close = new List<Cell>();
        readonly Plane[] frustum = new Plane[6];
        readonly List<CapsuleCollider> trunks = new List<CapsuleCollider>();
        readonly List<Tree> reached = new List<Tree>();
        readonly List<int> under = new List<int>(), trees = new List<int>();
        List<Matrix4x4>[] near, middle, far, shadow, farShadow;
        MaterialPropertyBlock nearFade, middleFade, farFade, underNearFade, underFade, shadowFade, farShadowFade;
        Transform trunkHolder;

        static readonly int Fade = Shader.PropertyToID("_Fade");

        /// <summary>Whoever can walk or drive into a tree. Only the trunks around them are solid.</summary>
        public static readonly List<Transform> Walkers = new List<Transform>();

        public int TreeCount { get; private set; }

        /// <summary>What the last picture cost: triangles to be seen, and triangles that only cast a shadow. The shadows are drawn once for every ring of the sun's shadow map.</summary>
        public long Seen { get; private set; }
        public long Shaded { get; private set; }

        public IEnumerable<Tree> AllTrees
        {
            get
            {
                foreach (var cell in cells.Values)
                    foreach (var tree in cell.Trees) yield return tree;
            }
        }

        public Kind KindOf(Tree tree) => kinds[tree.Kind];

        public void Configure(Kind[] ofKinds, Material ofPlants, Material ofPictures, Mesh ofCard, Crossing theCrossing)
        {
            kinds = ofKinds;
            material = ofPlants;
            picture = ofPictures;
            card = ofCard;
            crossing = theCrossing;
            Plant();
        }

        void OnEnable()
        {
            Plant();
            RenderPipelineManager.beginCameraRendering += Draw;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            if (trunkHolder == null) return;
            if (Application.isPlaying) Destroy(trunkHolder.gameObject);
            else DestroyImmediate(trunkHolder.gameObject);
            trunks.Clear();
        }

        // ---- where things grow ----

        /// <summary>How thick the forest is here: 0 is open ground, 1 is deep forest.</summary>
        public static float Thickness(float x, float z)
        {
            float room = Mathf.Min(Land.RoadEdge(x, z) - 4.5f, -Land.Inshore(x, z) - 7f);
            if (x > Land.DamX - 6f && z > Land.DamSouth - 12f && z < Land.DamNorth + 12f) room = Mathf.Min(room, x - Land.DamX - 24f);
            if (z > -34f && z < 104f) room = Mathf.Min(room, Mathf.Abs(x) - 25f);
            foreach (var plot in Land.PlotsNear(x, z)) room = Mathf.Min(room, plot.Outside(x, z) - 4f);
            room = Mathf.Min(room, Land.FromCorn(x, z) - 3f);
            room = Mathf.Min(room, Haunts.Outside(x, z));
            if (room <= 0f) return 0f;
            float clearing = Land.Smooth(0.30f, 0.44f, Mathf.PerlinNoise(x / 47f + 13.1f, z / 47f + 57.7f));
            return Land.Smooth(0f, 9f, room) * Mathf.Lerp(0.18f, 1f, clearing);
        }

        void Plant()
        {
            cells.Clear();
            under.Clear();
            trees.Clear();
            TreeCount = 0;
            for (int i = 0; i < kinds.Length; i++) (kinds[i].grows == Grows.AsTree ? trees : under).Add(i);
            near = Lists();
            middle = Lists();
            far = Lists();
            shadow = Lists();
            farShadow = Lists();
            if (trees.Count == 0) return;
            int wide = Mathf.CeilToInt((Land.East - Land.West) / CellSize), deep = Mathf.CeilToInt((Land.North - Land.South) / CellSize);
            for (int i = 0; i < wide; i++)
                for (int k = 0; k < deep; k++)
                {
                    var at = new Vector2Int(i, k);
                    var cell = new Cell();
                    Vector3 corner = new Vector3(Land.West + i * CellSize, 0f, Land.South + k * CellSize);
                    Scatter(cell.Trees, at, corner, TreeSpacing, trees, 11);
                    float y = Land.Height(corner.x + CellSize * 0.5f, corner.z + CellSize * 0.5f);
                    cell.At = at;
                    cell.Around = new Bounds(new Vector3(corner.x + CellSize * 0.5f, y + 8f, corner.z + CellSize * 0.5f), new Vector3(CellSize + 7f, 44f, CellSize + 7f));
                    cells[at] = cell;
                    TreeCount += cell.Trees.Count;
                }
        }

        List<Matrix4x4>[] Lists()
        {
            var lists = new List<Matrix4x4>[kinds.Length];
            for (int i = 0; i < lists.Length; i++) lists[i] = new List<Matrix4x4>();
            return lists;
        }

        void Scatter(List<Tree> into, Vector2Int cell, Vector3 corner, float spacing, List<int> choice, int salt)
        {
            int rows = Mathf.FloorToInt(CellSize / spacing);
            float step = CellSize / rows;
            var dice = new System.Random(cell.x * 73856093 ^ cell.y * 19349663 ^ salt * 83492791);
            float Roll() => (float)dice.NextDouble();
            for (int i = 0; i < rows; i++)
                for (int k = 0; k < rows; k++)
                {
                    float x = corner.x + (i + 0.08f + 0.84f * Roll()) * step, z = corner.z + (k + 0.08f + 0.84f * Roll()) * step;
                    float luck = Roll(), pick = Roll(), yaw = Roll() * 360f, size = Roll();
                    if (Bare(x, z)) continue;
                    float thick = Thickness(x, z);
                    if (salt == 11 && luck > thick * 0.92f) continue;
                    float total = 0f;
                    foreach (int c in choice) total += Likes(kinds[c], thick);
                    if (total <= 0f || salt != 11 && luck > Mathf.Min(1f, total)) continue;
                    pick *= total;
                    int kind = choice[choice.Count - 1];
                    foreach (int c in choice)
                    {
                        pick -= Likes(kinds[c], thick);
                        if (pick > 0f) continue;
                        kind = c;
                        break;
                    }
                    var of = kinds[kind];
                    float scale = Mathf.Lerp(of.size.x, of.size.y, size);
                    var foot = new Vector3(x, Land.Drawn(x, z) - of.sunk * scale, z);
                    into.Add(new Tree { At = foot, Yaw = yaw, Size = scale, Kind = kind, Place = Matrix4x4.TRS(foot, Quaternion.Euler(0f, yaw, 0f), new Vector3(scale, scale, scale)) });
                }
        }

        static float Likes(Kind kind, float thick) =>
            kind.share * (kind.shade >= 0f ? Mathf.Lerp(1f, thick * thick, kind.shade) : Mathf.Lerp(1f, (1f - thick) * (1f - thick), -kind.shade));

        /// <summary>Roads, yards, the lakebed: nothing grows there.</summary>
        static bool Bare(float x, float z)
        {
            if (Land.RoadEdge(x, z) < 0.7f || Land.Inshore(x, z) > -1.5f && x < Land.DamX + 4f) return true;
            if (Mathf.Abs(x) < 23f && z > -31f && z < 104f) return true;
            if (Mathf.Abs(x) < 10f && z > -205f && z < -40f) return true; // the pavements of Main Street
            if (x > Land.DamX - 8f && x < Land.DamX + 18f && z > Land.DamSouth - 10f && z < Land.DamNorth + 10f) return true;
            foreach (var plot in Land.PlotsNear(x, z))
                if (plot.Outside(x, z) < 0.4f) return true;
            if (Land.FromCorn(x, z) < 0.5f) return true;
            return false;
        }

        // ---- drawing ----

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (material == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection) return;
            if (crossing != null && Application.isPlaying && !crossing.Underway && crossing.Here == Town.LowTown) return;
            if (!Application.isPlaying && Shader.GetGlobalFloat("_LowTownShare") >= 1f) return;
            foreach (var lists in new[] { near, middle, far, shadow, farShadow })
                foreach (var list in lists) list.Clear();

            Vector3 eye = camera.transform.position;
            GeometryUtility.CalculateFrustumPlanes(camera, frustum);
            float undergrowthReach = UndergrowthEnds + CellSize;
            close.Clear();
            foreach (Cell cell in cells.Values)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(eye.x - cell.Around.center.x) - CellSize * 0.5f), dz = Mathf.Max(0f, Mathf.Abs(eye.z - cell.Around.center.z) - CellSize * 0.5f);
                float away = Mathf.Sqrt(dx * dx + dz * dz);
                if (away > TreesEnd) continue;
                cell.Away = away;
                close.Add(cell);
            }
            // The nearest first: what stands behind them is then skipped early.
            close.Sort((a, b) => a.Away.CompareTo(b.Away));
            foreach (Cell cell in close)
            {
                float away = cell.Away;
                bool seen = GeometryUtility.TestPlanesAABB(frustum, cell.Around);
                if (away < ShadowsEnd)
                    foreach (var tree in cell.Trees)
                    {
                        float d = (tree.At.x - eye.x) * (tree.At.x - eye.x) + (tree.At.z - eye.z) * (tree.At.z - eye.z);
                        if (d < RealShadowsEnd * RealShadowsEnd) shadow[tree.Kind].Add(tree.Place);
                        if (d > (RealShadowsEnd - Blend) * (RealShadowsEnd - Blend)) farShadow[tree.Kind].Add(OnCard(tree));
                    }
                if (!seen) continue;
                foreach (var tree in cell.Trees) Sort(tree, eye);
                if (away > undergrowthReach) continue;
                if (cell.Under == null)
                {
                    cell.Under = new List<Tree>();
                    Scatter(cell.Under, cell.At, new Vector3(Land.West + cell.At.x * CellSize, 0f, Land.South + cell.At.y * CellSize), UndergrowthSpacing, under, 29);
                }
                foreach (var plant in cell.Under)
                {
                    float d = (plant.At - eye).sqrMagnitude;
                    if (d > UndergrowthEnds * UndergrowthEnds || OutOfSight(plant.At, 1f, 1.3f)) continue;
                    if (d < (UndergrowthNear + 2f) * (UndergrowthNear + 2f)) near[plant.Kind].Add(plant.Place);
                    if (d > (UndergrowthNear - 2f) * (UndergrowthNear - 2f)) middle[plant.Kind].Add(plant.Place);
                }
            }

            Prepare();
            Seen = Shaded = 0;
            for (int i = 0; i < kinds.Length; i++)
            {
                bool tree = kinds[i].grows == Grows.AsTree;
                Send(camera, material, kinds[i].near, near[i], tree ? nearFade : underNearFade, ShadowCastingMode.Off);
                Send(camera, material, kinds[i].middle, middle[i], tree ? middleFade : underFade, ShadowCastingMode.Off);
                Send(camera, material, kinds[i].middle, shadow[i], shadowFade, ShadowCastingMode.ShadowsOnly);
                Send(camera, picture, card, farShadow[i], farShadowFade, ShadowCastingMode.ShadowsOnly);
                Send(camera, picture, card, far[i], farFade, ShadowCastingMode.Off);
            }
        }

        void Sort(Tree tree, Vector3 eye)
        {
            var kind = kinds[tree.Kind];
            if (OutOfSight(tree.At, kind.picture.y * tree.Size, kind.picture.x * tree.Size * 0.55f + 0.5f)) return;
            float d = Mathf.Sqrt((tree.At.x - eye.x) * (tree.At.x - eye.x) + (tree.At.z - eye.z) * (tree.At.z - eye.z));
            if (d < NearEnds) near[tree.Kind].Add(tree.Place);
            if (d > NearEnds - Blend && d < MiddleEnds) middle[tree.Kind].Add(tree.Place);
            if (d > MiddleEnds - Blend) far[tree.Kind].Add(OnCard(tree));
        }

        /// <summary>Beside, above or below what the camera sees. A tree is a line from its foot to its top, with its branches round it.</summary>
        bool OutOfSight(Vector3 foot, float tall, float wide)
        {
            for (int i = 0; i < 4; i++)
            {
                float off = frustum[i].GetDistanceToPoint(foot);
                if (off < -wide && off + frustum[i].normal.y * tall < -wide) return true;
            }
            return false;
        }

        Matrix4x4 OnCard(Tree tree)
        {
            var kind = kinds[tree.Kind];
            // The card carries its size, its row on the sheet and its turn where a model carries its shape.
            var m = Matrix4x4.identity;
            m.m00 = kind.picture.x * tree.Size;
            m.m11 = kind.picture.y * tree.Size;
            m.m02 = tree.Yaw * Mathf.Deg2Rad;
            m.m12 = kind.row;
            m.m03 = tree.At.x;
            m.m13 = tree.At.y;
            m.m23 = tree.At.z;
            return m;
        }

        void Prepare()
        {
            if (nearFade != null) return;
            // From where to where it comes in, and from where to where it goes.
            nearFade = Faded(-2f, -1f, NearEnds - Blend, NearEnds);
            middleFade = Faded(NearEnds - Blend, NearEnds, MiddleEnds - Blend, MiddleEnds);
            farFade = Faded(MiddleEnds - Blend, MiddleEnds, 9998f, 9999f);
            shadowFade = Faded(-2f, -1f, RealShadowsEnd - Blend, RealShadowsEnd);
            farShadowFade = Faded(RealShadowsEnd - Blend, RealShadowsEnd, 9998f, 9999f);
            underNearFade = Faded(-2f, -1f, UndergrowthNear - 2f, UndergrowthNear + 2f);
            underFade = Faded(UndergrowthNear - 2f, UndergrowthNear + 2f, UndergrowthEnds - 14f, UndergrowthEnds);
        }

        static MaterialPropertyBlock Faded(float inFrom, float inTo, float outFrom, float outTo)
        {
            var block = new MaterialPropertyBlock();
            block.SetVector(Fade, new Vector4(inFrom, inTo, outFrom, outTo));
            return block;
        }

        void Send(Camera camera, Material with, Mesh mesh, List<Matrix4x4> places, MaterialPropertyBlock fade, ShadowCastingMode shadows)
        {
            if (mesh == null || places.Count == 0) return;
            long triangles = mesh.GetIndexCount(0) / 3 * places.Count;
            if (shadows == ShadowCastingMode.ShadowsOnly) Shaded += triangles;
            else Seen += triangles;
            var how = new RenderParams(with)
            {
                camera = camera, matProps = fade, shadowCastingMode = shadows, receiveShadows = true,
                worldBounds = new Bounds(camera.transform.position, Vector3.one * 2000f)
            };
            const int Most = 511;
            for (int start = 0; start < places.Count; start += Most)
                Graphics.RenderMeshInstanced(how, mesh, 0, places, Mathf.Min(Most, places.Count - start), start);
        }

        // ---- trunks to walk into ----

        void Update()
        {
            if (!Application.isPlaying) return;
            bool here = crossing == null || crossing.Here == Town.PellLake;
            reached.Clear();
            if (here)
                foreach (Transform walker in Walkers)
                {
                    if (walker == null || !walker.gameObject.activeInHierarchy) continue;
                    Vector3 at = walker.position;
                    int i0 = Mathf.FloorToInt((at.x - TrunkReach - Land.West) / CellSize), i1 = Mathf.FloorToInt((at.x + TrunkReach - Land.West) / CellSize);
                    int k0 = Mathf.FloorToInt((at.z - TrunkReach - Land.South) / CellSize), k1 = Mathf.FloorToInt((at.z + TrunkReach - Land.South) / CellSize);
                    for (int i = i0; i <= i1; i++)
                        for (int k = k0; k <= k1; k++)
                        {
                            if (!cells.TryGetValue(new Vector2Int(i, k), out Cell cell)) continue;
                            foreach (var tree in cell.Trees)
                                if (kinds[tree.Kind].trunk > 0f && (tree.At.x - at.x) * (tree.At.x - at.x) + (tree.At.z - at.z) * (tree.At.z - at.z) < TrunkReach * TrunkReach) reached.Add(tree);
                        }
                }
            for (int i = 0; i < reached.Count; i++)
            {
                if (i == trunks.Count) trunks.Add(NewTrunk());
                var trunk = trunks[i];
                float radius = kinds[reached[i].Kind].trunk * reached[i].Size;
                if (trunk.transform.position != reached[i].At) trunk.transform.position = reached[i].At;
                if (trunk.radius != radius) trunk.radius = radius;
                if (!trunk.enabled) trunk.enabled = true;
            }
            for (int i = reached.Count; i < trunks.Count; i++)
                if (trunks[i].enabled) trunks[i].enabled = false;
        }

        CapsuleCollider NewTrunk()
        {
            if (trunkHolder == null) trunkHolder = new GameObject("Trunks near whoever walks") { hideFlags = HideFlags.DontSave }.transform;
            var trunk = new GameObject("Trunk").AddComponent<CapsuleCollider>();
            trunk.transform.SetParent(trunkHolder, false);
            trunk.height = 6f;
            trunk.center = Vector3.up * 2f;
            return trunk;
        }
    }
}
