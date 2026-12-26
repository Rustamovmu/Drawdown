using System.Linq;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>Unity makes simpler versions of a model, but it is far too careful about showing them: a filing cabinet would have to be three hundred metres away.
    /// This measures how far each of them is off where somebody can see it, keeps the ones that are worth it, and lets them be shown as soon as nobody can tell.
    /// Not only the shape counts. A place has a colour, lies somewhere on a picture and faces the light. Each of these is a distance too, so that every place has twelve numbers instead of three.</summary>
    public static class Likeness
    {
        const int Looks = 8000;
        /// <summary>How many metres black is away from white, for each of the three colours; one way of facing from another; one material from the next; and a picture that has slipped by a metre. A lot of it looks the same a little further on.</summary>
        const float Paint = 0.1f, Facing = 0.03f, Material = 0.5f, Slipped = 0.15f;

        /// <summary>If more than this of what one sees isn't there, or shouldn't be, the model has fallen apart.</summary>
        const float Apart = 0.12f;

        /// <summary>How far each version is off, in metres. Of a hundred places that people see two may be off by more, and none by more than twice as much.
        /// One that has fallen apart is off by all of its size. glass: for each part of the model, whether one can look through.</summary>
        public static float[] Off(Mesh mesh, bool[] glass) => Off(mesh, glass, out _);

        /// <summary>missing: the share of all looks that meet something in only one of the two.</summary>
        public static float[] Off(Mesh mesh, bool[] glass, out float[] missing)
        {
            var off = new float[mesh.lodCount];
            missing = new float[off.Length];
            if (off.Length < 2 || mesh.vertexCount == 0) return off;
            var points = Everything(mesh);
            using var whole = new Version(mesh, points, glass, 0);
            var (from, way) = LookedAt(mesh.bounds, math.clamp(60000000 / math.max(whole.A.Length, 1), 1500, Looks));
            using (from)
            using (way)
            {
                using var seen = whole.Seen(from, way);
                for (int level = 1; level < off.Length; level++)
                {
                    using var simpler = new Version(mesh, points, glass, level);
                    using var its = simpler.Seen(from, way);
                    off[level] = math.max(simpler.HowFar(seen), whole.HowFar(its)); // something may be missing, or be there although it shouldn't
                    int all = 0, one = 0;
                    for (int i = 0; i < seen.Length; i += 2)
                    {
                        bool before = Met(seen, i), now = Met(its, i);
                        if (before) all++;
                        if (before != now) one++;
                    }
                    missing[level] = one / (float)math.max(all, 1);
                    if (missing[level] > Apart) off[level] = math.max(off[level], mesh.bounds.size.magnitude);
                }
            }
            return off;
        }

        static bool Met(NativeArray<float4x3> seen, int look) => !math.isnan(seen[look].c0.x) || !math.isnan(seen[look + 1].c0.x);

        /// <summary>Keeps those versions that save most, and says from where on each is shown: from where what is wrong with it is smaller than the dots a phone lets go (<see cref="Choices.Rough"/>).</summary>
        public static void Fit(Mesh mesh, bool[] glass)
        {
            if (mesh.lodCount < 2) return;
            float size = mesh.bounds.size.magnitude;
            // Unity compares a dot with the whole thing, both at its middle. The nearest part is half of it closer, and whoever stands a metre in front of that sees everything.
            var from = Off(mesh, glass).Select(off => math.log2(math.max(off, LighterModels.Worst) / size + LighterModels.Worst * 0.5f)).ToArray();
            var left = from.Select((_, level) => Enumerable.Range(0, mesh.subMeshCount).Sum(part => (long)mesh.GetLod(part, level).indexCount)).ToArray();
            double least = double.PositiveInfinity;
            int[] best = null;
            var curve = mesh.lodSelectionCurve;
            for (int set = 1; set < 1 << (from.Length - 1); set++)
            {
                var its = Enumerable.Range(0, from.Length).Where(level => level == 0 || (set >> (level - 1) & 1) == 1).ToArray();
                for (float slope = 0.1f; slope < 30f; slope *= 1.12f)
                {
                    float bias = float.PositiveInfinity;
                    for (int i = 1; i < its.Length; i++) bias = math.min(bias, i - slope * from[its[i]]);
                    double all = 0;
                    for (float far = 2f; far < 250f; far *= 1.15f) all += left[its[math.clamp((int)math.floor(slope * math.log2(Medium * far / size) + bias), 0, its.Length - 1)]];
                    if (all >= least) continue;
                    (least, best, curve) = (all, its, new Mesh.LodSelectionCurve(slope, bias - 0.001f));
                }
            }
            LighterModels.Give(mesh, Enumerable.Range(0, mesh.subMeshCount).Select(part => best.Select(level => LighterModels.Corners(mesh, part, level)).ToArray()).ToArray());
            mesh.lodSelectionCurve = curve;
        }

        /// <summary>Two of 720 lines, at one metre: what most phones will show.</summary>
        const float Medium = 2f * 2f * 0.4663f / 720f;

        /// <summary>People stand around it on the same ground, close by and across the street, and some look down from a hill or a window. Each looks at some place of it.</summary>
        static (NativeArray<float3> from, NativeArray<float3> way) LookedAt(Bounds bounds, int looks)
        {
            var from = new NativeArray<float3>(looks, Allocator.TempJob);
            var way = new NativeArray<float3>(looks, Allocator.TempJob);
            var chance = new Unity.Mathematics.Random(1987);
            for (int i = 0; i < looks; i++)
            {
                float far = 3f * math.pow(13f, chance.NextFloat());
                math.sincos(chance.NextFloat() * 2f * math.PI, out float x, out float z);
                float3 eye = (float3)bounds.center + new float3(x, 0f, z) * (far + bounds.extents.magnitude);
                eye.y = bounds.min.y + 1.7f + (i % 3 == 0 ? far * 0.35f : 0f);
                float3 at = (float3)bounds.min + (float3)bounds.size * chance.NextFloat3();
                (from[i], way[i]) = (eye, math.normalizesafe(at - eye));
            }
            return (from, way);
        }

        /// <summary>For each point of a model: where it is, where on its picture (as large as that is on the model), its colour and which way it faces. The place for the material is still free.</summary>
        static float4x3[] Everything(Mesh mesh)
        {
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            var uv = mesh.uv;
            var colours = mesh.colors;
            float large = 0f, onPicture = 0f;
            var corners = Enumerable.Range(0, mesh.subMeshCount).SelectMany(part => LighterModels.Corners(mesh, part, 0)).ToArray();
            for (int i = 0; i < corners.Length && uv.Length > 0; i += 3)
            {
                var (a, b, c) = (corners[i], corners[i + 1], corners[i + 2]);
                large += Vector3.Cross(points[b] - points[a], points[c] - points[a]).magnitude;
                onPicture += Mathf.Abs((uv[b].x - uv[a].x) * (uv[c].y - uv[a].y) - (uv[b].y - uv[a].y) * (uv[c].x - uv[a].x));
            }
            float picture = onPicture > 1e-9f ? Mathf.Sqrt(large / onPicture) * Slipped : 0f;
            return points.Select((point, i) =>
            {
                Vector2 on = uv.Length > 0 ? uv[i] * picture : default;
                var colour = colours.Length > 0 ? colours[i] * Paint : default;
                var faces = normals.Length > 0 ? normals[i] * Facing : default;
                return new float4x3(new float4(point, 0f), new float4(on.x, on.y, colour.r, colour.g), new float4(colour.b, faces.x, faces.y, faces.z));
            }).ToArray();
        }

        /// <summary>One version of a model: a corner of each triangle, and the ways to its two others.</summary>
        readonly struct Version : System.IDisposable
        {
            public readonly NativeArray<float3> A, U, V;
            /// <summary>The same with all twelve numbers.</summary>
            readonly NativeArray<float4x3> a, u, v;
            /// <summary>A ball round each of them.</summary>
            readonly NativeArray<float4> balls;
            readonly NativeArray<bool> clear;

            public Version(Mesh mesh, float4x3[] points, bool[] glass, int level)
            {
                var parts = Enumerable.Range(0, mesh.subMeshCount).Select(part => LighterModels.Corners(mesh, part, level)).ToArray();
                int count = parts.Sum(p => p.Length / 3), at = 0;
                A = new NativeArray<float3>(count, Allocator.TempJob);
                U = new NativeArray<float3>(count, Allocator.TempJob);
                V = new NativeArray<float3>(count, Allocator.TempJob);
                (a, u, v) = (new NativeArray<float4x3>(count, Allocator.TempJob), new NativeArray<float4x3>(count, Allocator.TempJob), new NativeArray<float4x3>(count, Allocator.TempJob));
                balls = new NativeArray<float4>(count, Allocator.TempJob);
                clear = new NativeArray<bool>(count, Allocator.TempJob);
                for (int part = 0; part < parts.Length; part++)
                    for (int i = 0; i < parts[part].Length; i += 3, at++)
                    {
                        float4x3 one = points[parts[part][i]], two = points[parts[part][i + 1]], three = points[parts[part][i + 2]];
                        one.c0.w = two.c0.w = three.c0.w = part * Material;
                        (a[at], u[at], v[at]) = (one, two - one, three - one);
                        (A[at], U[at], V[at]) = (one.c0.xyz, u[at].c0.xyz, v[at].c0.xyz);
                        float3 middle = (one.c0.xyz + two.c0.xyz + three.c0.xyz) / 3f;
                        balls[at] = new float4(middle, math.sqrt(math.max(math.distancesq(middle, one.c0.xyz), math.max(math.distancesq(middle, two.c0.xyz), math.distancesq(middle, three.c0.xyz)))));
                        clear[at] = part < glass.Length && glass[part];
                    }
            }

            public NativeArray<float4x3> Seen(NativeArray<float3> from, NativeArray<float3> way)
            {
                var seen = new NativeArray<float4x3>(from.Length * 2, Allocator.TempJob);
                new Looking { A = A, U = U, V = V, All = a, AllU = u, AllV = v, Clear = clear, From = from, Way = way, Seen = seen }.Schedule(from.Length, 16).Complete();
                return seen;
            }

            /// <summary>How far away from this version what is seen of another one is.</summary>
            public float HowFar(NativeArray<float4x3> seen)
            {
                using var far = new NativeArray<float>(seen.Length, Allocator.TempJob);
                new Nearest { A = a, U = u, V = v, Balls = balls, Seen = seen, Far = far }.Schedule(seen.Length, 16).Complete();
                var its = far.Where(f => f >= 0f).OrderBy(f => f).ToArray();
                return its.Length == 0 ? 0f : math.max(its[(int)((its.Length - 1) * 0.98f)], its[its.Length - 1] * 0.5f);
            }

            public void Dispose()
            {
                A.Dispose();
                U.Dispose();
                V.Dispose();
                a.Dispose();
                u.Dispose();
                v.Dispose();
                balls.Dispose();
                clear.Dispose();
            }
        }

        /// <summary>What each of them sees. Two places for each look: one on a pane of glass, and one on what is behind it.</summary>
        [BurstCompile(CompileSynchronously = true)]
        struct Looking : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float3> A, U, V, From, Way;
            [ReadOnly] public NativeArray<float4x3> All, AllU, AllV;
            [ReadOnly] public NativeArray<bool> Clear;
            [NativeDisableParallelForRestriction] public NativeArray<float4x3> Seen;

            public void Execute(int i)
            {
                float3 from = From[i], way = Way[i];
                float2 far = float.PositiveInfinity;
                int2 its = -1;
                float2x2 where = default;
                for (int t = 0; t < A.Length; t++)
                {
                    float3 p = math.cross(way, V[t]), to = from - A[t];
                    float d = math.dot(U[t], p), x = math.dot(to, p);
                    if (d < 1e-12f || x < 0f || x > d) continue; // from behind nobody sees a triangle
                    float3 q = math.cross(to, U[t]);
                    float y = math.dot(way, q);
                    if (y < 0f || x + y > d) continue;
                    float away = math.dot(V[t], q) / d;
                    int which = Clear[t] ? 0 : 1;
                    if (away <= 0f || away >= far[which]) continue;
                    far[which] = away;
                    its[which] = t;
                    where[which] = new float2(x, y) / d;
                }
                for (int which = 0; which < 2; which++)
                    Seen[i * 2 + which] = its[which] < 0 || far[which] > far.y ? new float4x3(float.NaN) : All[its[which]] + AllU[its[which]] * where[which].x + AllV[its[which]] * where[which].y;
            }
        }

        /// <summary>How far it is from each place somebody sees to the nearest one that looks the same. Less than nothing if nothing was seen.</summary>
        [BurstCompile(CompileSynchronously = true)]
        struct Nearest : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float4x3> A, U, V, Seen;
            [ReadOnly] public NativeArray<float4> Balls;
            public NativeArray<float> Far;

            public void Execute(int i)
            {
                var place = Seen[i];
                Far[i] = -1f;
                if (math.isnan(place.c0.x)) return;
                float best = 1e8f;
                for (int t = 0; t < A.Length; t++)
                {
                    float gap = math.distance(place.c0.xyz, Balls[t].xyz) - Balls[t].w;
                    if (gap <= 0f || gap * gap < best) best = math.min(best, ToTriangle(place - A[t], U[t], V[t]));
                }
                Far[i] = math.sqrt(best);
            }

            static float Dot(in float4x3 a, in float4x3 b) => math.dot(a.c0, b.c0) + math.dot(a.c1, b.c1) + math.dot(a.c2, b.c2);

            /// <summary>The square of the distance to a triangle. to: the way from its first corner. Nothing but lengths and angles, so it works with twelve numbers as well as with three.</summary>
            static float ToTriangle(in float4x3 to, in float4x3 u, in float4x3 v)
            {
                float uu = Dot(u, u), uv = Dot(u, v), vv = Dot(v, v), pu = Dot(to, u), pv = Dot(to, v), pp = Dot(to, to);
                float all = uu * vv - uv * uv, x = vv * pu - uv * pv, y = uu * pv - uv * pu;
                if (all > 1e-14f && x >= 0f && y >= 0f && x + y <= all) return Left(x / all, y / all, uu, uv, vv, pu, pv, pp);
                // Beside it: on one of its three edges.
                float one = math.saturate(pu / math.max(uu, 1e-14f)), two = math.saturate(pv / math.max(vv, 1e-14f));
                float three = math.saturate((pv - pu - uv + uu) / math.max(uu + vv - 2f * uv, 1e-14f));
                return math.min(Left(one, 0f, uu, uv, vv, pu, pv, pp), math.min(Left(0f, two, uu, uv, vv, pu, pv, pp), Left(1f - three, three, uu, uv, vv, pu, pv, pp)));
            }

            /// <summary>What is left of the way after so much of each side.</summary>
            static float Left(float x, float y, float uu, float uv, float vv, float pu, float pv, float pp) => math.max(0f, pp + x * x * uu + y * y * vv + 2f * (x * y * uv - x * pu - y * pv));
        }
    }
}
