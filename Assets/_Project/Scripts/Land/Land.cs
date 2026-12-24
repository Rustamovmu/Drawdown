using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// The shape of the country around Pell Lake. The ground, the forest and everything that drives ask here, so they always agree.
    /// The street keeps its place: it runs downhill from z = 0 to the old shoreline at z = 90, and the empty lake lies beyond.
    /// </summary>
    public static class Land
    {
        public const float West = -300f, East = 300f, South = -270f, North = 330f;
        public const float StreetLength = 90f, BankLength = 14f, BankDrop = 4f;
        public const float SlopeDegrees = 4f;
        /// <summary>Half the width of the strip the old street is built on. Nothing in there may move.</summary>
        public const float TownHalfWidth = 45f, TownSouth = -20f;

        public static readonly float Slope = Mathf.Tan(SlopeDegrees * Mathf.Deg2Rad);
        public static readonly float LakebedY = -StreetLength * Slope - BankDrop;
        /// <summary>What is left of the lake, out by the dam.</summary>
        public static readonly float WaterY = LakebedY - 1.1f;

        public const float DamX = 152f, DamSouth = 122f, DamNorth = 262f;
        /// <summary>The top of the dam, where one can walk across.</summary>
        public const float DamCrest = 0.9f;
        static readonly Vector2 Deep = new Vector2(98f, 192f);
        const float DeepRadius = 78f, DeepestBy = 6f, GorgeFloor = -27f;

        public class Road
        {
            public string Name;
            public float Width;
            public Surface Surface;
            /// <summary>The middle of the road, about every three metres.</summary>
            public Vector3[] Points;
            internal Rect Around;

            public float Length
            {
                get
                {
                    float sum = 0f;
                    for (int i = 1; i < Points.Length; i++) sum += Vector3.Distance(Points[i - 1], Points[i]);
                    return sum;
                }
            }
        }

        public class Plot
        {
            public string Name;
            public Vector2 Centre, Half;
            /// <summary>Which way the front looks, in degrees: 0 is towards the lake.</summary>
            public float Yaw;
            public bool Gravel;
            public float Height;

            public static Plot Named(string name)
            {
                foreach (var plot in Plots)
                    if (plot.Name == name) return plot;
                throw new KeyNotFoundException(name);
            }

            public Vector2 Turned(Vector2 v)
            {
                float a = Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                return new Vector2(c * v.x + s * v.y, -s * v.x + c * v.y);
            }

            /// <summary>Metres outside the edge, less than nothing inside.</summary>
            public float Outside(float x, float z)
            {
                float a = -Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                Vector2 d = new Vector2(x, z) - Centre;
                float px = Mathf.Abs(c * d.x + s * d.y) - Half.x, pz = Mathf.Abs(-s * d.x + c * d.y) - Half.y;
                return new Vector2(Mathf.Max(px, 0f), Mathf.Max(pz, 0f)).magnitude + Mathf.Min(Mathf.Max(px, pz), 0f);
            }
        }

        public static readonly Road[] Roads =
        {
            Drawn("County road", 7f, Surface.Road, (-300, -28), (-225, -54), (-145, -54), (-70, -38), (0, -34), (70, -38), (142, -60), (222, -66), (300, -42)),
            Drawn("Dam road", 5.4f, Surface.Road, (142, -60), (166, -22), (182, 26), (180, 66), (163, 84)),
            Drawn("Back lane", 4f, Surface.Gravel, (-145, -54), (-164, -12), (-158, 34), (-118, 58), (-70, 62), (-44, 62), (-5.6f, 62)),
        };

        public static readonly Plot[] Plots =
        {
            new Plot { Name = "Filling station", Centre = new Vector2(-31f, -52f), Half = new Vector2(14f, 11f), Yaw = 0f },
            new Plot { Name = "Diner", Centre = new Vector2(33f, -52f), Half = new Vector2(14f, 11f), Yaw = 0f, Gravel = true },
            new Plot { Name = "Sheriff", Centre = new Vector2(-84f, -18.5f), Half = new Vector2(12f, 11f), Yaw = 186f, Gravel = true },
            new Plot { Name = "School", Centre = new Vector2(98f, -16f), Half = new Vector2(22f, 14f), Yaw = 168f, Gravel = true },
            new Plot { Name = "Trailer park", Centre = new Vector2(-188f, 14f), Half = new Vector2(26f, 14f), Yaw = 92f, Gravel = true },
            new Plot { Name = "Pump station", Centre = new Vector2(166f, 101f), Half = new Vector2(16f, 11f), Yaw = 180f, Gravel = true },
            new Plot { Name = "Holt cabin", Centre = new Vector2(-116f, -72f), Half = new Vector2(10f, 10f), Yaw = -12f },
            new Plot { Name = "Marsh house", Centre = new Vector2(104f, -72f), Half = new Vector2(10f, 10f), Yaw = 16f },
            new Plot { Name = "Kline house", Centre = new Vector2(212f, -40f), Half = new Vector2(10f, 10f), Yaw = 184f },
            new Plot { Name = "Lake cabin", Centre = new Vector2(-104f, 80f), Half = new Vector2(10f, 9f), Yaw = 160f },
            new Plot { Name = "Water tower", Centre = new Vector2(-46f, -104f), Half = new Vector2(8f, 8f), Yaw = 0f, Gravel = true },
        };

        static Land()
        {
            // The roads follow the hills, but gently. The plots take their height from the road beside them.
            foreach (var road in Roads) Grade(road);
            foreach (var plot in Plots)
            {
                Nearest(plot.Centre.x, plot.Centre.y, out float away, out float y, out _);
                float own = Raw(plot.Centre.x, plot.Centre.y);
                plot.Height = Mathf.Lerp(y + 0.12f, own, Mathf.InverseLerp(30f, 60f, away));
            }
        }

        public static float StreetY(float z) => -z * Slope;

        // ---- height ----

        public static float Height(float x, float z)
        {
            float h = Raw(x, z);
            if (InTown(x, z)) return h;
            Nearest(x, z, out float away, out float road, out Road which);
            float onRoad = 0f;
            if (which != null)
            {
                float edge = which.Width * 0.5f;
                h = Mathf.Lerp(road, h, Smooth(edge + 1.3f, edge + 10f, away));
                onRoad = 1f - Smooth(edge + 0.6f, edge + 3f, away);
            }
            foreach (var plot in Plots)
            {
                float outside = plot.Outside(x, z);
                if (outside < 9f) h = Mathf.Lerp(h, plot.Height, (1f - Smooth(0.4f, 9f, outside)) * (1f - onRoad));
            }
            return h;
        }

        /// <summary>The height of the ground as it is drawn, which is flat between the points of the net.</summary>
        public static float Drawn(float x, float z)
        {
            if (InTown(x, z)) return Raw(x, z);
            float gx = (x - West) / Net, gz = (z - South) / Net;
            float x0 = Mathf.Floor(gx), z0 = Mathf.Floor(gz), u = gx - x0, v = gz - z0;
            float X = West + x0 * Net, Z = South + z0 * Net;
            float a = Height(X, Z), d = Height(X + Net, Z + Net);
            return u > v ? a + (Height(X + Net, Z) - a) * (u - v) + (d - a) * v : a + (Height(X, Z + Net) - a) * (v - u) + (d - a) * u;
        }

        /// <summary>How far apart the points of the ground are, in metres.</summary>
        public const float Net = 2.5f;

        static bool InTown(float x, float z) => Mathf.Abs(x) <= TownHalfWidth && z >= TownSouth && z <= 226f;

        static float Raw(float x, float z)
        {
            // Both banks are as high as the dam, or it would hold nothing.
            float bank = Mathf.Min(Vector2.Distance(new Vector2(x, z), new Vector2(DamX, DamSouth - 11f)), Vector2.Distance(new Vector2(x, z), new Vector2(DamX, DamNorth + 11f)));
            float h = Wild(x, z, Smooth(9f, 46f, bank));
            return bank < 16f ? Mathf.Lerp(DamCrest - 0.05f, h, Smooth(6.5f, 16f, bank)) : h;
        }

        static float Wild(float x, float z, float fromDam)
        {
            float beside = Mathf.Max(0f, Mathf.Abs(x) - TownHalfWidth), behind = Mathf.Max(0f, TownSouth - z), beyond = Mathf.Max(0f, z - 300f);
            float away = Mathf.Sqrt(beside * beside + behind * behind + beyond * beyond);
            float wild = Smooth(0f, 120f, away);
            float land = -Mathf.Clamp(z, -40f, StreetLength) * Slope
                + wild * (15f * (Hills(x, z, 150f) - 0.42f) + 5f * (Hills(x + 90f, z - 40f, 52f) - 0.5f)) + 0.6f * wild * (Hills(x, z, 17f) - 0.5f) + away * 0.035f;

            land = Mathf.Lerp(DamCrest - 0.05f, land, fromDam);

            if (x > DamX - 1f)
            {
                float middle = 1f - Smooth(42f, 74f, Mathf.Abs(z - (DamSouth + DamNorth) * 0.5f)), gorge = Smooth(DamX - 1f, DamX + 9f, x) * middle;
                return Mathf.Lerp(Mathf.Lerp(land, LakebedY, middle), GorgeFloor + 2f * Hills(x, z, 24f), gorge);
            }
            float inshore = Inshore(x, z);
            if (inshore <= 0f) return land;
            return Mathf.Lerp(land, Lakebed(x, z), Mathf.Clamp01(inshore / BankLength));
        }

        static float Lakebed(float x, float z)
        {
            float beside = Mathf.Max(0f, Mathf.Abs(x) - 50f), beyond = Mathf.Max(0f, z - 226f);
            float open = Smooth(0f, 45f, Mathf.Sqrt(beside * beside + beyond * beyond));
            float deep = 1f - Smooth(0.25f, 1f, Vector2.Distance(new Vector2(x, z), Deep) / DeepRadius);
            return LakebedY + open * (1.6f * (Hills(x, z, 34f) - 0.45f) - DeepestBy * deep);
        }

        /// <summary>Metres inside the old shoreline. Less than nothing on dry land.</summary>
        public static float Inshore(float x, float z)
        {
            float loose = Smooth(TownHalfWidth, TownHalfWidth + 40f, Mathf.Abs(x));
            float south = StreetLength + loose * (6f + 16f * (Hills(x, 7f, 55f) - 0.5f));
            float west = -168f + 34f * (Hills(3f, z, 60f) - 0.5f), north = 296f + 26f * (Hills(x, 11f, 70f) - 0.5f);
            float east = 146f + 20f * (Hills(19f, z, 48f) - 0.5f);
            // The dam holds the water back, not a bank.
            float dam = Smooth(DamSouth - 14f, DamSouth, z) * (1f - Smooth(DamNorth, DamNorth + 14f, z));
            east = Mathf.Lerp(east, DamX + BankLength + 6f, dam);
            return Mathf.Min(Mathf.Min(z - south, north - z), Mathf.Min(x - west, east - x));
        }

        // ---- roads ----

        /// <summary>Metres to the edge of the nearest road, less than nothing on it. The street counts too.</summary>
        public static float RoadEdge(float x, float z)
        {
            Nearest(x, z, out float away, out _, out Road which);
            float edge = which == null ? 1000f : away - which.Width * 0.5f;
            if (z > -34f && z < StreetLength) edge = Mathf.Min(edge, Mathf.Abs(x) - 5.5f);
            return edge;
        }

        public static Surface SurfaceAt(float x, float z)
        {
            Nearest(x, z, out float away, out _, out Road which);
            if (which != null && away < which.Width * 0.5f) return which.Surface;
            foreach (var plot in Plots)
                if (plot.Outside(x, z) < 0f) return plot.Gravel ? Surface.Gravel : Surface.Grass;
            if (which != null && away < which.Width * 0.5f + 1.3f) return Surface.Gravel;
            if (Inshore(x, z) > 1f) return Surface.Mud;
            return Forest.Thickness(x, z) > 0.35f ? Surface.Leaves : Surface.Grass;
        }

        /// <summary>The nearest road within reach, how far its middle is, and how high it is there.</summary>
        public static void Nearest(float x, float z, out float away, out float height, out Road which)
        {
            float best = 45f * 45f;
            which = null;
            height = 0f;
            foreach (var road in Roads)
            {
                if (!road.Around.Contains(new Vector2(x, z))) continue;
                var p = road.Points;
                for (int i = 1; i < p.Length; i++)
                {
                    float ax = p[i - 1].x, az = p[i - 1].z, bx = p[i].x - ax, bz = p[i].z - az;
                    float t = Mathf.Clamp01(((x - ax) * bx + (z - az) * bz) / (bx * bx + bz * bz));
                    float dx = ax + bx * t - x, dz = az + bz * t - z, d = dx * dx + dz * dz;
                    if (d >= best) continue;
                    best = d;
                    which = road;
                    height = p[i - 1].y + (p[i].y - p[i - 1].y) * t;
                }
            }
            away = Mathf.Sqrt(best);
        }

        static Road Drawn(string name, float width, Surface surface, params (float x, float z)[] through)
        {
            // A curve through every point, then even steps along it.
            var fine = new List<Vector2>();
            Vector2 P(int i) => i < 0 ? 2f * P(0) - P(1) : i >= through.Length ? 2f * P(through.Length - 1) - P(through.Length - 2) : new Vector2(through[i].x, through[i].z);
            for (int i = 0; i < through.Length - 1; i++)
                for (int k = 0; k < 60; k++)
                {
                    float t = k / 60f;
                    Vector2 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2);
                    fine.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            fine.Add(P(through.Length - 1));
            var points = new List<Vector3> { new Vector3(fine[0].x, 0f, fine[0].y) };
            float since = 0f;
            for (int i = 1; i < fine.Count; i++)
            {
                since += Vector2.Distance(fine[i - 1], fine[i]);
                if (since < 3f && i < fine.Count - 1) continue;
                points.Add(new Vector3(fine[i].x, 0f, fine[i].y));
                since = 0f;
            }
            return new Road { Name = name, Width = width, Surface = surface, Points = points.ToArray() };
        }

        static void Grade(Road road)
        {
            var p = road.Points;
            var own = new float[p.Length];
            for (int i = 0; i < p.Length; i++) own[i] = Settled(p[i].x, p[i].z);
            for (int pass = 0; pass < 3; pass++)
            {
                var next = (float[])own.Clone();
                for (int i = 0; i < p.Length; i++)
                {
                    float sum = 0f, weight = 0f;
                    for (int k = -9; k <= 9; k++)
                    {
                        int j = Mathf.Clamp(i + k, 0, p.Length - 1);
                        float w = 10f - Mathf.Abs(k);
                        sum += own[j] * w;
                        weight += w;
                    }
                    next[i] = sum / weight;
                }
                own = next;
            }
            for (int i = 0; i < p.Length; i++)
            {
                // In town it lies on the slope that is already there, and where two roads meet they are equally high.
                float y = own[i];
                if (InTown(p[i].x, p[i].z)) y = Raw(p[i].x, p[i].z);
                else y = Mathf.Lerp(Raw(p[i].x, p[i].z), y, Smooth(0f, 25f, Mathf.Max(Mathf.Abs(p[i].x) - TownHalfWidth, TownSouth - p[i].z)));
                p[i].y = y;
            }
            var county = Roads[0];
            if (road == county)
                for (int i = 0; i < p.Length; i++)
                    p[i].y = Mathf.Lerp(StreetY(-30.5f) + 0.04f, p[i].y, Smooth(12f, 60f, Mathf.Abs(p[i].x)));
            else
            {
                float meets = county.Points[0].y, best = float.MaxValue;
                foreach (var q in county.Points)
                {
                    float d = (new Vector2(q.x, q.z) - new Vector2(p[0].x, p[0].z)).sqrMagnitude;
                    if (d < best) { best = d; meets = q.y; }
                }
                for (int i = 0; i < p.Length; i++) p[i].y = Mathf.Lerp(meets, p[i].y, Smooth(2f, 45f, i * 3f));
            }
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var q in p) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); z0 = Mathf.Min(z0, q.z); z1 = Mathf.Max(z1, q.z); }
            road.Around = Rect.MinMaxRect(x0 - 45f, z0 - 45f, x1 + 45f, z1 + 45f);
        }

        /// <summary>Raw, but never down in the lake: a road does not follow the bank.</summary>
        static float Settled(float x, float z) => Inshore(x, z) > 0f ? -StreetLength * Slope : Raw(x, z);

        // ---- shapes ----

        /// <summary>Rolling between 0 and 1, about this many metres from hill to hill.</summary>
        static float Hills(float x, float z, float metres)
        {
            float a = Mathf.PerlinNoise(x / metres + 71.3f, z / metres + 38.9f);
            return Mathf.Clamp01(0.75f * a + 0.25f * Mathf.PerlinNoise(x / metres * 2.3f + 11.7f, z / metres * 2.3f + 93.1f));
        }

        public static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }
    }
}
