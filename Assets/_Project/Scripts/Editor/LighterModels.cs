using System.Collections.Generic;
using System.Linq;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>Houses here are built like real ones, from thousands of boards and stones. A phone can't draw every edge of each of them all the way down the street, and nobody would see it if it did.
    /// This finds out for every triangle how large a dot of the screen has to be before nobody misses it, and makes simpler versions for the distance: what is narrower than a dot is left out.
    /// What is hidden by something else is never there at all. Everything that stays, stays exactly where it is.</summary>
    public static class LighterModels
    {
        /// <summary>How large a dot is, in metres, where the first simpler version is good enough. Each further one is for dots twice as large.</summary>
        public const float First = 0.024f;
        public const int Simpler = 4;
        /// <summary>A phone may ask to leave out what is narrower than so many lines of its screen, and not more.</summary>
        public const float MostLines = 3f;
        /// <summary>That is so much, in metres, at a distance of one metre, for the camera of the game with its fifty degrees.</summary>
        internal const float Worst = MostLines * 2f * 0.4663f / 720f;
        /// <summary>If more than this is still there in the last one, it is something round, and Unity knows better how to make that simpler.</summary>
        const float Most = 0.7f;
        /// <summary>A side of more triangles than this is something large or carved. Nobody has to try whether it can be seen.</summary>
        const int Many = 64;
        /// <summary>And a model that is mostly one thing of more triangles than this isn't built of pieces at all.</summary>
        const int Carved = 2000;
        /// <summary>So many times somebody looks at a model from anywhere around and inside it.</summary>
        const int Looks = 12000000;

        public static bool IsGlass(Material material) => material != null && material.name.Contains("Glass");

        /// <summary>Gives a model its simpler versions. glass: for each part of it, whether one can look through. False if this isn't the right way for it; then nothing has changed.</summary>
        public static bool Make(Mesh mesh, bool[] glass)
        {
            int parts = mesh.subMeshCount;
            var corners = Enumerable.Range(0, parts).Select(p => mesh.GetTopology(p) == MeshTopology.Triangles ? mesh.GetTriangles(p) : null).ToArray();
            if (corners.Contains(null)) return false;
            var clear = corners.SelectMany((its, p) => Enumerable.Repeat(p < glass.Length && glass[p], its.Length / 3)).ToArray();
            var gone = GoneAt(mesh.vertices, corners.SelectMany(its => its).ToArray(), clear);
            if (gone.Length == 0 || gone.Count(g => g > Dot(Simpler)) > gone.Length * Most) return false;

            var versions = new int[parts][][];
            for (int part = 0, first = 0; part < parts; first += corners[part].Length / 3, part++)
            {
                var (its, from) = (corners[part], first);
                versions[part] = Enumerable.Range(0, Simpler + 1).Select(level => its.Where((_, i) => gone[from + i / 3] > Dot(level)).ToArray()).ToArray();
            }
            Give(mesh, versions);
            mesh.lodSelectionCurve = Shown(mesh.bounds.size.magnitude);
            return true;
        }

        /// <summary>Writes these versions into a model, each one after the one before. corners: for each part of it and each version, three numbers for every triangle.</summary>
        public static void Give(Mesh mesh, int[][][] corners)
        {
            var all = new List<int>();
            var levels = new MeshLodRange[corners.Length][];
            var where = new SubMeshDescriptor[corners.Length];
            for (int part = 0; part < corners.Length; part++)
            {
                int start = all.Count;
                if (part < mesh.subMeshCount) where[part] = mesh.GetSubMesh(part);
                levels[part] = new MeshLodRange[corners[part].Length];
                for (int level = 0; level < levels[part].Length; level++)
                {
                    levels[part][level] = new MeshLodRange((uint)(all.Count - start), (uint)corners[part][level].Length);
                    all.AddRange(corners[part][level]);
                }
                where[part].topology = MeshTopology.Triangles;
                where[part].baseVertex = 0;
                where[part].indexStart = start;
                where[part].indexCount = all.Count - start;
            }
            const MeshUpdateFlags AsItIs = MeshUpdateFlags.DontRecalculateBounds;
            mesh.lodCount = 1; // or the old versions would have to fit into the new list
            mesh.SetIndexBufferParams(all.Count, mesh.indexFormat);
            if (mesh.indexFormat == IndexFormat.UInt16) mesh.SetIndexBufferData(all.ConvertAll(i => (ushort)i), 0, 0, all.Count, AsItIs);
            else mesh.SetIndexBufferData(all, 0, 0, all.Count, AsItIs);
            mesh.SetSubMeshes(where, AsItIs);
            mesh.lodCount = levels[0].Length;
            for (int part = 0; part < corners.Length; part++) mesh.SetLods(levels[part], part, AsItIs);
        }

        /// <summary>One version of one part of a model. Read from the list as it is: Unity's own GetIndices writes past the end of what it is given.</summary>
        public static int[] Corners(Mesh mesh, int part, int level)
        {
            using var data = Mesh.AcquireReadOnlyMeshData(mesh);
            var its = mesh.GetSubMesh(part);
            var (from, count) = mesh.lodCount > 1 ? ((int)mesh.GetLod(part, level).indexStart, (int)mesh.GetLod(part, level).indexCount) : (0, its.indexCount);
            var corners = new int[count];
            if (mesh.indexFormat == IndexFormat.UInt16)
            {
                var list = data[0].GetIndexData<ushort>();
                for (int i = 0; i < count; i++) corners[i] = its.baseVertex + list[its.indexStart + from + i];
            }
            else
            {
                var list = data[0].GetIndexData<int>();
                for (int i = 0; i < count; i++) corners[i] = its.baseVertex + list[its.indexStart + from + i];
            }
            return corners;
        }

        static float Dot(int level) => level == 0 ? 0f : First * (1 << (level - 1));

        /// <summary>
        /// Unity measures to the middle of a thing and asks how large a dot is there, compared with the whole thing. What counts is the part that is nearest: only from its outermost end on the distance may begin.
        /// It is made for a phone with 1080 lines on Medium. On Low and with 720 lines everything comes sooner, but somebody who stands right in front of one end still has to see all of it.
        /// </summary>
        static Mesh.LodSelectionCurve Shown(float size)
        {
            const float Dot = 2f * 2f * 0.4663f / 1080f;
            float first = Mathf.Max(size * 0.5f + First / Dot, (size * 0.5f + 1f) * Worst / Dot), last = Mathf.Max(size * 0.5f + LighterModels.Dot(Simpler) / Dot, first * 2f);
            float slope = (Simpler - 1) / Mathf.Log(last / first, 2f);
            return new Mesh.LodSelectionCurve(slope, 1f - slope * Mathf.Log(Dot * first / size, 2f));
        }

        /// <summary>For each triangle: from which size of a dot on, in metres, nobody misses it. Zero if it can't be seen at all. Nothing at all for a model that isn't built of pieces.
        /// corners: three numbers for each of them. glass: which ones one can look through.</summary>
        public static float[] GoneAt(Vector3[] points, int[] corners, bool[] glass = null)
        {
            int count = corners.Length / 3;
            if (count == 0) return new float[0];
            Vector3 low = points[corners[0]], high = low;
            foreach (int corner in corners)
            {
                low = Vector3.Min(low, points[corner]);
                high = Vector3.Max(high, points[corner]);
            }
            // The model in small cells, with some empty ones all round.
            float3 size = high - low;
            float cell = math.max(0.1f, math.pow((size.x + 0.5f) * (size.y + 0.5f) * (size.z + 0.5f) / 1.2e7f, 1f / 3f));
            var cells = (int3)(size / cell) + 4;

            const Allocator Now = Allocator.TempJob;
            using var its = new NativeArray<Vector3>(points, Now);
            using var numbers = new NativeArray<int>(corners, Now);
            using var clear = new NativeArray<bool>(glass ?? new bool[count], Now);
            using var ways = new NativeArray<float3>(AllRound(), Now);
            using var normals = new NativeArray<float3>(count, Now);
            using var order = new NativeArray<int>(count, Now);
            using var sides = new NativeList<int2>(count, Now);
            using var pieces = new NativeList<int2>(count, Now);
            using var a = new NativeArray<float3>(count, Now);
            using var u = new NativeArray<float3>(count, Now);
            using var v = new NativeArray<float3>(count, Now);
            using var first = new NativeArray<int>(cells.x * cells.y * cells.z + 1, Now);
            using var work = new NativeArray<int>(first.Length, Now);
            using var air = new NativeArray<bool>(first.Length, Now);
            using var inside = new NativeList<int>(count * 4, Now);
            using var seen = new NativeArray<bool>(count, Now);
            using var gone = new NativeArray<float>(count, Now);
            using var walkers = new NativeArray<float3>(AllAround(), Now);

            using var carved = new NativeReference<int>(Now);
            new Sorting { Points = its.Reinterpret<float3>(), Corners = numbers, Normals = normals, Order = order, Sides = sides, Pieces = pieces, InCarved = carved }.Schedule().Complete();
            if (carved.Value > count / 2) return new float[0];
            new Filling { Points = its.Reinterpret<float3>(), Corners = numbers, Glass = clear, A = a, U = u, V = v, First = first, Work = work, Air = air, Inside = inside, Cells = cells, Cell = cell, Low = (float3)low - cell * 1.5f }.Schedule().Complete();
            using var shown = new NativeArray<float>(sides.Length, Now);
            using var places = new NativeArray<float3>(sides.Length * Weighing.Tries, Now);
            using var found = new NativeArray<int>(sides.Length, Now);
            using var turned = new NativeArray<float3x3>(pieces.Length, Now);
            using var wide = new NativeArray<float3>(pieces.Length, Now);
            var room = new Room { A = a, U = u, V = v, First = first, Inside = inside.AsArray(), Air = air, Cells = cells, Cell = cell, Low = (float3)low - cell * 1.5f };
            int free = 0;
            for (int i = 0; i < air.Length; i++) if (air[i]) free++;
            new Looking { Around = room, Each = math.min(Looks / (float)free, 60f), Seen = seen }.Schedule(air.Length, 256).Complete();
            var weighing = new Weighing
            {
                Points = its.Reinterpret<float3>(), Corners = numbers, Normals = normals, Order = order, Sides = sides.AsArray(), Pieces = pieces.AsArray(), Ways = ways, Walkers = walkers,
                Seen = seen, Shown = shown, Places = places, Found = found, Turned = turned, Size = wide, Gone = gone,
                Around = room
            };
            weighing.Schedule(pieces.Length, 16).Complete(); // what can be seen at all
            weighing.Looked = true;
            weighing.Schedule(pieces.Length, 16).Complete(); // and what there is behind it
            return gone.ToArray();
        }

        /// <summary>Where one can look at a side from, close by: straight ahead first, because that is free most of the time.</summary>
        static float3[] AllRound()
        {
            var ways = new List<float3> { new(0f, 0f, 1f) };
            foreach (var (high, from) in new[] { (45f, 0f), (20f, 0f), (40f, 45f), (70f, 45f) })
                for (int i = 0; i < 4; i++)
                {
                    math.sincos(math.radians(from + i * 90f), out float y, out float x);
                    math.sincos(math.radians(high), out float up, out float along);
                    ways.Add(new float3(x * along, y * along, up));
                }
            return ways.ToArray();
        }

        /// <summary>Where people are who look at the house, seen from any place of it: all round, across the street, further down the street and up on a hill. In three groups, with some of each kind.</summary>
        static float3[] AllAround() => Enumerable.Range(0, 3 * Weighing.Group).Select(i =>
        {
            int group = i / Weighing.Group;
            math.sincos(math.radians((i % Weighing.Group + group / 3f) * 360f / Weighing.Group), out float x, out float z);
            var (far, eyes) = ((i % Weighing.Group + group) % 3) switch { 0 => (12f, 1.7f), 1 => (40f, 1.7f), _ => (40f, 15f) };
            return new float3(x * far, eyes, z * far);
        }).ToArray();

        /// <summary>Which triangles lie side by side on one flat side, and which sides belong to the same board or stone.</summary>
        [BurstCompile(CompileSynchronously = true)]
        struct Sorting : IJob
        {
            [ReadOnly] public NativeArray<float3> Points;
            [ReadOnly] public NativeArray<int> Corners;
            public NativeArray<float3> Normals;
            /// <summary>The triangles, side after side and piece after piece.</summary>
            public NativeArray<int> Order;
            /// <summary>The first one of each, and how many: of the triangles in the order, and of the sides.</summary>
            public NativeList<int2> Sides, Pieces;
            /// <summary>How many triangles belong to large carved things.</summary>
            public NativeReference<int> InCarved;

            public void Execute()
            {
                // The same place is the same corner, whatever its colour is.
                var known = new NativeHashMap<int3, int>(Points.Length, Allocator.Temp);
                var place = new NativeArray<int>(Points.Length, Allocator.Temp);
                for (int i = 0; i < place.Length; i++)
                {
                    var key = (int3)math.round(Points[i] * 10000f);
                    if (!known.TryGetValue(key, out int its)) known.Add(key, its = known.Count);
                    place[i] = its;
                }
                int count = Normals.Length;
                var piece = Alone(known.Count);
                var side = Alone(count);
                var edges = new NativeHashMap<int2, int>(count * 3, Allocator.Temp);
                for (int i = 0; i < count; i++)
                {
                    int a = Corners[i * 3], b = Corners[i * 3 + 1], c = Corners[i * 3 + 2];
                    Normals[i] = math.normalizesafe(math.cross(Points[b] - Points[a], Points[c] - Points[a]));
                    (a, b, c) = (place[a], place[b], place[c]);
                    piece[Top(piece, a)] = Top(piece, b);
                    piece[Top(piece, b)] = Top(piece, c);
                    Meet(edges, side, i, a, b);
                    Meet(edges, side, i, b, c);
                    Meet(edges, side, i, c, a);
                }
                var keys = new NativeArray<ulong>(count, Allocator.Temp);
                for (int i = 0; i < count; i++) keys[i] = ((ulong)Top(piece, place[Corners[i * 3]]) << 42) | ((ulong)Top(side, i) << 21) | (uint)i;
                keys.Sort();
                for (int i = 0; i < count; i++)
                {
                    bool nextPiece = i == 0 || keys[i] >> 42 != keys[i - 1] >> 42;
                    if (nextPiece) Pieces.Add(new int2(Sides.Length, 0));
                    if (nextPiece || keys[i] >> 21 != keys[i - 1] >> 21)
                    {
                        Sides.Add(new int2(i, 0));
                        Pieces.ElementAt(Pieces.Length - 1).y++;
                    }
                    Sides.ElementAt(Sides.Length - 1).y++;
                    Order[i] = (int)(keys[i] & 0x1FFFFF);
                }
                for (int i = 0; i < Pieces.Length; i++)
                {
                    int its = 0;
                    for (int s = 0; s < Pieces[i].y; s++) its += Sides[Pieces[i].x + s].y;
                    if (its > Carved) InCarved.Value += its;
                }
            }

            static NativeArray<int> Alone(int count)
            {
                var all = new NativeArray<int>(count, Allocator.Temp);
                for (int i = 0; i < count; i++) all[i] = i;
                return all;
            }

            static int Top(NativeArray<int> of, int i)
            {
                while (of[i] != i) i = of[i] = of[of[i]];
                return i;
            }

            void Meet(NativeHashMap<int2, int> edges, NativeArray<int> side, int i, int a, int b)
            {
                var key = new int2(math.min(a, b), math.max(a, b));
                if (!edges.TryGetValue(key, out int other)) edges.Add(key, i);
                else if (math.dot(Normals[other], Normals[i]) > 0.9995f) side[Top(side, i)] = Top(side, other);
            }
        }

        /// <summary>Puts the model into cells and lets air in from outside. It gets through every gap wider than a hand, and glass doesn't stop it.</summary>
        [BurstCompile(CompileSynchronously = true)]
        struct Filling : IJob
        {
            [ReadOnly] public NativeArray<float3> Points;
            [ReadOnly] public NativeArray<int> Corners;
            [ReadOnly] public NativeArray<bool> Glass;
            public NativeArray<float3> A, U, V;
            public NativeArray<int> First, Work;
            public NativeArray<bool> Air;
            public NativeList<int> Inside;
            public int3 Cells;
            public float Cell;
            public float3 Low;

            public void Execute()
            {
                for (int i = 0; i < A.Length; i++)
                {
                    A[i] = Points[Corners[i * 3]];
                    U[i] = Points[Corners[i * 3 + 1]] - A[i];
                    V[i] = Points[Corners[i * 3 + 2]] - A[i];
                }
                // Twice: first how many there are in each cell, then which ones.
                for (int i = 0; i < A.Length; i++) Put(i, false);
                for (int i = 1; i < First.Length; i++) First[i] += First[i - 1];
                Inside.Resize(First[^1], NativeArrayOptions.UninitializedMemory);
                Work.CopyFrom(First);
                for (int i = 0; i < A.Length; i++) Put(i, true);
                int waiting = 0;
                Into(0, ref waiting);
                while (waiting > 0)
                {
                    int at = Work[--waiting], x = at % Cells.x, y = at / Cells.x % Cells.y, z = at / Cells.x / Cells.y;
                    if (x > 0) Into(at - 1, ref waiting);
                    if (x < Cells.x - 1) Into(at + 1, ref waiting);
                    if (y > 0) Into(at - Cells.x, ref waiting);
                    if (y < Cells.y - 1) Into(at + Cells.x, ref waiting);
                    if (z > 0) Into(at - Cells.x * Cells.y, ref waiting);
                    if (z < Cells.z - 1) Into(at + Cells.x * Cells.y, ref waiting);
                }
            }

            void Put(int i, bool known)
            {
                if (Glass[i]) return;
                float3 p = (A[i] - Low) / Cell, q = p + U[i] / Cell, r = p + V[i] / Cell, normal = math.normalizesafe(math.cross(U[i], V[i]));
                float reach = math.csum(math.abs(normal)) * 0.5f + 1e-3f;
                int3 from = (int3)math.min(p, math.min(q, r)), to = (int3)math.max(p, math.max(q, r));
                for (int z = from.z; z <= to.z; z++)
                    for (int y = from.y; y <= to.y; y++)
                        for (int x = from.x; x <= to.x; x++)
                        {
                            if (math.abs(math.dot(normal, new float3(x, y, z) + 0.5f - p)) > reach) continue;
                            int at = (z * Cells.y + y) * Cells.x + x;
                            if (known) Inside[Work[at]++] = i;
                            else First[at + 1]++;
                        }
            }

            void Into(int at, ref int waiting)
            {
                if (Air[at] || First[at] != First[at + 1]) return;
                Air[at] = true;
                Work[waiting++] = at;
            }
        }

        /// <summary>The model in cells, for asking whether a look gets out of it.</summary>
        struct Room
        {
            [ReadOnly] public NativeArray<float3> A, U, V;
            [ReadOnly] public NativeArray<int> First, Inside;
            [ReadOnly] public NativeArray<bool> Air;
            public int3 Cells;
            public float Cell;
            public float3 Low;

            /// <summary>Whether a look gets to the air outside. In a cell with nothing in it that is known. After three metres between boards it isn't worth anything any more.</summary>
            public bool GetsOut(float3 from, float3 way) => Gets(from, way, 3f, true, false, default);

            /// <summary>Whether a look gets all the way out into the open.</summary>
            public bool GetsAway(float3 from, float3 way) => Gets(from, way, float.MaxValue, false, false, default);

            /// <summary>The same for the look of somebody outside that goes through a hole: there, only the outer sides of things are drawn, and only what can be seen at all.</summary>
            public bool GetsThrough(float3 from, float3 way, NativeArray<bool> seen) => Gets(from, way, float.MaxValue, false, true, seen);

            bool Gets(float3 from, float3 way, float farthest, bool untilAir, bool outerSides, NativeArray<bool> seen)
            {
                float3 at = (from - Low) / Cell, each = Cell / math.max(math.abs(way), 1e-6f);
                var cell = (int3)math.floor(at);
                var step = math.select(new int3(-1), new int3(1), way > 0f);
                float3 into = at - cell, next = each * math.select(into, 1f - into, way > 0f);
                float gone = 0f;
                while (gone < farthest)
                {
                    if (math.any(cell < 0) || math.any(cell >= Cells)) return true;
                    int place = (cell.z * Cells.y + cell.y) * Cells.x + cell.x;
                    if (untilAir && First[place] == First[place + 1]) return Air[place];
                    float leaves = math.cmin(next) + 1e-4f;
                    for (int k = First[place]; k < First[place + 1]; k++)
                        if (Hits(Inside[k], from, way, leaves, outerSides) && (!outerSides || seen[Inside[k]])) return false;
                    int axis = next.x < next.y && next.x < next.z ? 0 : next.y < next.z ? 1 : 2;
                    gone = next[axis];
                    next[axis] += each[axis];
                    cell[axis] += step[axis];
                }
                return false;
            }

            /// <summary>The triangle somebody sees who looks from here, or less than nothing.</summary>
            public int Meets(float3 from, float3 way)
            {
                float3 at = (from - Low) / Cell, each = Cell / math.max(math.abs(way), 1e-6f);
                var cell = (int3)math.floor(at);
                var step = math.select(new int3(-1), new int3(1), way > 0f);
                float3 into = at - cell, next = each * math.select(into, 1f - into, way > 0f);
                while (math.all(cell >= 0) && math.all(cell < Cells))
                {
                    int place = (cell.z * Cells.y + cell.y) * Cells.x + cell.x, nearest = -1;
                    float before = math.cmin(next) + 1e-4f;
                    for (int k = First[place]; k < First[place + 1]; k++)
                        if (Hits(Inside[k], from, way, before, true, out float far)) (nearest, before) = (Inside[k], far);
                    if (nearest >= 0) return nearest;
                    int axis = next.x < next.y && next.x < next.z ? 0 : next.y < next.z ? 1 : 2;
                    next[axis] += each[axis];
                    cell[axis] += step[axis];
                }
                return -1;
            }

            bool Hits(int i, float3 from, float3 way, float before, bool outerSide) => Hits(i, from, way, before, outerSide, out _);

            bool Hits(int i, float3 from, float3 way, float before, bool outerSide, out float far)
            {
                far = 0f;
                float3 p = math.cross(way, V[i]), t = from - A[i];
                float d = math.dot(U[i], p); // more than nothing: the look comes from outside
                if ((outerSide ? d : math.abs(d)) < 1e-10f) return false;
                float x = math.dot(t, p) / d;
                if (x < -1e-4f || x > 1.0001f) return false;
                float3 q = math.cross(t, U[i]);
                float y = math.dot(way, q) / d;
                far = math.dot(V[i], q) / d;
                return y >= -1e-4f && x + y <= 1.0001f && far > 1e-5f && far < before;
            }
        }

        /// <summary>Looks from every place with air in it in all directions. Whatever is met can be seen, even if it is only a strip behind a gap: the larger something looks, the more often it is met.</summary>
        [BurstCompile(CompileSynchronously = true)]
        struct Looking : IJobParallelFor
        {
            public Room Around;
            /// <summary>How often, from each of the cells.</summary>
            public float Each;
            [NativeDisableParallelForRestriction] public NativeArray<bool> Seen;

            public void Execute(int index)
            {
                if (!Around.Air[index]) return;
                var chance = Unity.Mathematics.Random.CreateFromIndex((uint)index);
                var cell = new int3(index % Around.Cells.x, index / Around.Cells.x % Around.Cells.y, index / Around.Cells.x / Around.Cells.y);
                for (float left = Each; left > 0f; left -= 1f)
                {
                    if (left < 1f && chance.NextFloat() > left) return;
                    int met = Around.Meets(Around.Low + (cell + chance.NextFloat3()) * Around.Cell, chance.NextFloat3Direction());
                    if (met >= 0) Seen[met] = true;
                }
            }
        }

        /// <summary>Goes twice over every piece. First: which sides of it can be seen, and how large they look to people who walk by. Then: how thin it is, and what there is behind its edges.</summary>
        [BurstCompile(CompileSynchronously = true)]
        struct Weighing : IJobParallelFor
        {
            /// <summary>Each place is looked at by so many people, and the next one by the next so many. A few places of each side are asked what there is behind them.</summary>
            public const int Group = 16, Tries = 4;
            /// <summary>How large a side looks to the average one of them, if it is an ordinary side of a house: half of them don't see it at all, and the others from an angle.</summary>
            const float Ordinary = 0.1f;

            [ReadOnly] public NativeArray<float3> Points, Normals, Ways, Walkers;
            [ReadOnly] public NativeArray<int> Corners, Order;
            [ReadOnly] public NativeArray<int2> Sides, Pieces;
            public Room Around;
            public bool Looked;
            /// <summary>For each triangle.</summary>
            [NativeDisableParallelForRestriction] public NativeArray<bool> Seen;
            [NativeDisableParallelForRestriction] public NativeArray<float> Gone;
            /// <summary>For each side: how large it looks to the average one of those people, compared with what it is. How many places are kept that somebody sees, or less than nothing if it can't be seen from anywhere. And these places.</summary>
            [NativeDisableParallelForRestriction] public NativeArray<float> Shown;
            [NativeDisableParallelForRestriction] public NativeArray<int> Found;
            [NativeDisableParallelForRestriction] public NativeArray<float3> Places;
            /// <summary>For each piece: its own three directions, and how far what people see of it reaches in each of them.</summary>
            public NativeArray<float3x3> Turned;
            public NativeArray<float3> Size;

            public void Execute(int index)
            {
                int first = Pieces[index].x, end = first + Pieces[index].y;
                if (Looked)
                {
                    Weigh(index, first, end);
                    return;
                }
                // Its directions are those of its largest side.
                float largest = 0f;
                Turned[index] = float3x3.identity;
                for (int s = first; s < end; s++)
                {
                    var its = Lies(Sides[s], out float2 low, out float2 high);
                    float area = (high.x - low.x) * (high.y - low.y);
                    if (area > largest) (largest, Turned[index]) = (area, its);
                }
                float3 least = float.MaxValue, most = float.MinValue;
                for (int s = first; s < end; s++) Look(s, Turned[index], ref least, ref most);
                Size[index] = math.max(0f, most - least);
            }

            void Weigh(int index, int first, int end)
            {
                var own = Turned[index];
                float3 size = Size[index], shown = 0f; // the largest one of the sides across each direction
                for (int s = first; s < end; s++) shown = math.max(shown, math.select(0f, Shown[s], math.abs(math.mul(Normals[Order[Sides[s].x]], own)) > 0.7f));
                // Its front lies across the thinnest way through it. It has to be a side people really look at: of a brick in a wall not the top, of a window frame not the inside.
                int thin = -1;
                for (int a = 0; a < 3; a++)
                    if (shown[a] > 0f && shown[a] >= math.cmax(shown) * 0.6f && (thin < 0 || size[a] / shown[a] < size[thin] / shown[thin])) thin = a;
                // An edge goes as soon as it is thinner than a dot. Of something as thin as a pole there has to be something left until it is only half a dot wide.
                float longest = math.cmax(size), edge = thin < 0 ? 0f : math.csum(size) - longest - size[thin] < 2f * size[thin] ? 2f * size[thin] : size[thin];
                for (int s = first; s < end; s++)
                {
                    // What hardly anybody sees counts for less. In a room that goes for fronts too, a little: whoever does look in still sees them. In the open a front always stays, however small: it may be a brick of a chimney.
                    float often = math.min(1f, Shown[s] / Ordinary);
                    bool front = thin < 0 || math.abs(math.dot(Normals[Order[Sides[s].x]], own[thin])) > 0.5f;
                    float gone = !front ? often * edge * (IsBeforeTheSky(s) ? 4f : 1f) : often < 1f ? math.sqrt(often) * longest : float.PositiveInfinity;
                    if (Found[s] < 0) gone = 0f;
                    else gone = math.max(gone, 0.001f);
                    for (int i = 0; i < Sides[s].y; i++) Gone[Order[Sides[s].x + i]] = gone;
                }
            }

            /// <summary>Whether there is nothing but the sky behind a side for those who see it. A gap there would shine. Who looks down has the ground behind it.</summary>
            bool IsBeforeTheSky(int s)
            {
                int looks = 0, through = 0;
                float3 normal = Normals[Order[Sides[s].x]];
                for (int i = 0; i < Found[s]; i++)
                    for (int w = 0; w < Walkers.Length; w++)
                    {
                        float3 place = Places[s * Tries + i];
                        if (!Sees(w, place, normal, out float3 way)) continue;
                        looks++;
                        if (way.y < 0f && Around.GetsThrough(place - normal * 0.002f, -way, Seen)) through++;
                    }
                return through * 4 > looks;
            }

            bool Sees(int walker, float3 place, float3 normal, out float3 way)
            {
                way = math.normalize(Walkers[walker] - new float3(0f, place.y, 0f));
                return math.dot(normal, way) > 0.02f && Around.GetsAway(place, way);
            }

            /// <summary>The directions of a side: along its longest edge, across it and out of it. And from where to where it reaches, as seen from its first corner.</summary>
            float3x3 Lies(int2 side, out float2 low, out float2 high)
            {
                float best = 0f, any = 0f;
                float3 along = default, longest = default, normal = Normals[Order[side.x]], origin = Points[Corners[Order[side.x] * 3]];
                for (int i = 0; i < side.y; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        float3 p = Points[Corners[Order[side.x + i] * 3 + k]], q = Points[Corners[Order[side.x + i] * 3 + (k + 1) % 3]];
                        float length = math.lengthsq(q - p);
                        if (length > any) (any, longest) = (length, q - p);
                        if (length > best && !(side.y is > 1 and <= Many && IsWithin(side, i, p, q))) (best, along) = (length, q - p);
                    }
                if (best == 0f) along = longest; // the same side twice at the same place: every edge is one between two triangles
                along = math.normalizesafe(along - normal * math.dot(normal, along)); // no board is quite flat
                var turned = new float3x3(along, math.cross(normal, along), normal);
                (low, high) = (float.MaxValue, float.MinValue);
                for (int i = 0; i < side.y; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        float3 p = Points[Corners[Order[side.x + i] * 3 + k]] - origin;
                        var at = new float2(math.dot(p, turned.c0), math.dot(p, turned.c1));
                        (low, high) = (math.min(low, at), math.max(high, at));
                    }
                return turned;
            }

            /// <summary>Whether this edge is only the line between two triangles of the same side.</summary>
            bool IsWithin(int2 side, int self, float3 p, float3 q)
            {
                for (int i = 0; i < side.y; i++)
                {
                    if (i == self) continue;
                    int same = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        float3 r = Points[Corners[Order[side.x + i] * 3 + k]];
                        if (math.lengthsq(r - p) < 1e-8f || math.lengthsq(r - q) < 1e-8f) same++;
                    }
                    if (same == 2) return true;
                }
                return false;
            }

            /// <summary>Tries places all over a side. least and most grow to where the outermost ones are that people see.</summary>
            void Look(int s, float3x3 own, ref float3 least, ref float3 most)
            {
                int2 side = Sides[s];
                float3 normal = Normals[Order[side.x]];
                Found[s] = -1;
                if (math.lengthsq(normal) < 0.5f) return; // only a line
                var its = Lies(side, out float2 low, out float2 high);
                var found = new NativeList<float3>(64, Allocator.Temp);
                float3 origin = Points[Corners[Order[side.x] * 3]];
                int tried = 0;
                bool known = false;
                for (int i = 0; i < side.y; i++) known |= Seen[Order[side.x + i]];
                float sum = 0f;
                if (side.y > Many)
                    for (int i = 0; i < side.y; i++)
                    {
                        int t = Order[side.x + i];
                        float3 a = Points[Corners[t * 3]], b = Points[Corners[t * 3 + 1]], c = Points[Corners[t * 3 + 2]], place = (a + b + c) / 3f + Normals[t] * 0.0004f;
                        known = true;
                        if (!IsLookedAt(place, normal, tried++, ref sum)) continue;
                        found.Add(place);
                        Reach(a, own, ref least, ref most);
                        Reach(b, own, ref least, ref most);
                        Reach(c, own, ref least, ref most);
                    }
                else
                {
                    int across = Borders(high.x - low.x), up = Borders(high.y - low.y);
                    for (int j = 0; j < up; j++)
                        for (int i = 0; i < across; i++)
                        {
                            float2 from = Corner(i, j, across, up, high - low), to = Corner(i + 1, j + 1, across, up, high - low);
                            float3 place = origin + math.mul(its, new float3(low + (from + to) * 0.5f, 0f));
                            if (!IsOn(side, ref place)) continue;
                            bool looked = IsLookedAt(place, normal, tried++, ref sum);
                            known = known || looked || CanBeSeen(place, its);
                            if (!looked) continue;
                            found.Add(place);
                            Reach(origin + math.mul(its, new float3(low + from, 0f)), own, ref least, ref most);
                            Reach(origin + math.mul(its, new float3(low + to, 0f)), own, ref least, ref most);
                        }
                }
                if (!known) return;
                for (int i = 0; i < side.y; i++) Seen[Order[side.x + i]] = true;
                Found[s] = math.min(found.Length, Tries);
                for (int i = 0; i < Found[s]; i++) Places[s * Tries + i] = found[(i * 2 + 1) * found.Length / (Found[s] * 2)];
                if (found.Length > 0) Shown[s] = sum / (found.Length * Group);
            }

            /// <summary>Whether one of the people who look at this place sees it. sum grows by how large it looks to each of them.</summary>
            bool IsLookedAt(float3 place, float3 normal, int number, ref float sum)
            {
                float before = sum;
                for (int w = number % 3 * Group, end = w + Group; w < end; w++)
                    if (Sees(w, place, normal, out float3 way)) sum += math.dot(normal, way);
                return sum > before;
            }

            static void Reach(float3 place, float3x3 own, ref float3 least, ref float3 most)
            {
                float3 at = math.mul(place, own); // how far along each of the three directions
                least = math.min(least, at);
                most = math.max(most, at);
            }

            bool CanBeSeen(float3 place, float3x3 its)
            {
                for (int i = 0; i < Ways.Length; i++)
                    if (Around.GetsOut(place, math.mul(its, Ways[i]))) return true;
                return false;
            }

            /// <summary>Whether there is something of the side at this place. Then the place moves right in front of it.</summary>
            bool IsOn(int2 side, ref float3 place)
            {
                for (int i = 0; i < side.y; i++)
                {
                    int t = Order[side.x + i];
                    float3 a = Points[Corners[t * 3]], b = Points[Corners[t * 3 + 1]], c = Points[Corners[t * 3 + 2]];
                    if (math.dot(math.cross(b - a, place - a), Normals[t]) < 0f || math.dot(math.cross(c - b, place - b), Normals[t]) < 0f || math.dot(math.cross(a - c, place - c), Normals[t]) < 0f) continue;
                    place += Normals[t] * (math.dot(Normals[t], a - place) + 0.0004f);
                    return true;
                }
                return false;
            }

            /// <summary>A side is looked at in squares of eight centimetres, and more closely along its edges: often nothing but an edge looks out of a wall.</summary>
            static int Borders(float length) => length < 0.1f ? 6 : 4 + math.clamp((int)math.ceil((length - 0.08f) / 0.08f), 1, 200);

            static float2 Corner(int i, int j, int across, int up, float2 size) => new(Border(i, across, size.x), Border(j, up, size.y));

            static float Border(int i, int of, float length)
            {
                if (length < 0.1f) return length * i / of;
                if (i <= 1) return i * 0.012f;
                if (i >= of - 1) return length - (of - i) * 0.012f;
                return 0.04f + (length - 0.08f) * (i - 2) / (of - 4);
            }
        }
    }
}
