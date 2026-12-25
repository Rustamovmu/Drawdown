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
        public const float West = -600f, East = 600f, South = -570f, North = 630f;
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
        /// <summary>How high the new town lies. It was levelled in 1953, when they knew where the water would come to.</summary>
        public const float TownLevel = 2.2f;
        const float RimHeight = 24f, RimWidth = 66f, WestEnd = -96f, EastEnd = -92f; // the hills round the map, and where the county road leaves it
        static readonly Vector2 Deep = new Vector2(98f, 192f);
        const float DeepRadius = 78f, DeepestBy = 6f, GorgeFloor = -27f;

        public class Road
        {
            public string Name;
            public float Width;
            public Surface Surface;
            /// <summary>The middle of the road, about every three metres.</summary>
            public Vector3[] Points;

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

        // The first ones are levelled first, and the others join them.
        public static readonly Road[] Roads =
        {
            Drawn("County road", 7f, Surface.Road, (-600, WestEnd), (-520, -78), (-440, -44), (-370, -22), (-300, -28), (-225, -54), (-145, -54), (-70, -38), (0, -34), (70, -38), (142, -60), (222, -66), (300, -42), (372, -26), (450, -48), (530, -84), (600, EastEnd)),
            Drawn("Main Street", 10f, Surface.Road, (0, -34), (0, -160), (0, -286)),
            Drawn("Ridge road", 6f, Surface.Road, (-424, -39), (-421, -90), (-392, -150), (-330, -200), (-250, -236), (-160, -268), (-80, -284), (0, -286), (80, -284), (160, -262), (240, -220), (310, -170), (352, -110), (366, -62), (372, -26)),
            Drawn("Dam road", 5.4f, Surface.Road, (142, -60), (166, -22), (182, 26), (180, 62), (167, 84), (155, 100), (DamX, DamSouth - 9f)),
            Drawn("North shore road", 5.4f, Surface.Road, (DamX, DamNorth + 9f), (151, 300), (128, 330), (80, 340), (10, 346), (-60, 344), (-130, 330), (-194, 302), (-224, 240), (-234, 180), (-229, 110), (-238, 40), (-250, -6), (-249, -47)),
            Drawn("Back lane", 4f, Surface.Gravel, (-145, -54), (-164, -12), (-158, 34), (-118, 58), (-70, 62), (-44, 62), (-5.6f, 62)),
            Drawn("Chapel Street", 6f, Surface.Road, (0, -160), (-50, -160), (-104, -174), (-148, -212), (-166, -266)),
            Drawn("School lane", 6f, Surface.Road, (0, -160), (50, -160), (100, -146), (128, -108), (132, -57)),
            Drawn("Camp lane", 4f, Surface.Gravel, (10, 346), (12, 372), (16, 398)),
            Drawn("Mill lane", 4.4f, Surface.Gravel, (-234, 180), (-262, 187), (-296, 192)),
            Drawn("Cemetery lane", 4f, Surface.Gravel, (-199, 297), (-219, 316), (-240, 328)),
            Drawn("Farm lane", 4f, Surface.Gravel, (-504, -73), (-507, -110), (-507, -176)),
            Drawn("Logging track", 3.6f, Surface.Gravel, (-262, 187), (-280, 232), (-332, 266), (-374, 334), (-352, 412), (-270, 454), (-170, 464), (-80, 456), (-2, 454)),
            Drawn("Club lane", 4f, Surface.Gravel, (272, -50.6f), (276, -36), (280, -23), (283, -8)),
            Drawn("Fair lane", 5f, Surface.Gravel, (452, -48), (449, -36), (447, -24)),
        };

        /// <summary>Main Street is a row of fronts a pavement away from the road.</summary>
        const float Fronts = 8.8f;

        static Plot West_(string name, float from, float to, float deep) => new Plot { Name = name, Centre = new Vector2(-Fronts - deep * 0.5f, (from + to) * 0.5f), Half = new Vector2(Mathf.Abs(to - from) * 0.5f, deep * 0.5f), Yaw = 90f, Gravel = true };
        static Plot East_(string name, float from, float to, float deep) => new Plot { Name = name, Centre = new Vector2(Fronts + deep * 0.5f, (from + to) * 0.5f), Half = new Vector2(Mathf.Abs(to - from) * 0.5f, deep * 0.5f), Yaw = -90f, Gravel = true };

        public static readonly Plot[] Plots =
        {
            new Plot { Name = "Filling station", Centre = new Vector2(-31f, -52f), Half = new Vector2(14f, 11f), Yaw = 0f },
            new Plot { Name = "Diner", Centre = new Vector2(33f, -52f), Half = new Vector2(14f, 11f), Yaw = 0f, Gravel = true },
            new Plot { Name = "Sheriff", Centre = new Vector2(-84f, -18.5f), Half = new Vector2(12f, 11f), Yaw = 186f, Gravel = true },
            new Plot { Name = "School", Centre = new Vector2(98f, -16f), Half = new Vector2(22f, 14f), Yaw = 168f, Gravel = true },
            new Plot { Name = "Trailer park", Centre = new Vector2(-188f, 14f), Half = new Vector2(26f, 14f), Yaw = 92f, Gravel = true },
            new Plot { Name = "Pump station", Centre = new Vector2(187f, 98f), Half = new Vector2(16f, 11f), Yaw = 180f, Gravel = true },
            new Plot { Name = "Holt cabin", Centre = new Vector2(-116f, -72f), Half = new Vector2(10f, 10f), Yaw = -12f },
            new Plot { Name = "Marsh house", Centre = new Vector2(104f, -72f), Half = new Vector2(10f, 10f), Yaw = 16f },
            new Plot { Name = "Kline house", Centre = new Vector2(212f, -40f), Half = new Vector2(10f, 10f), Yaw = 184f },
            new Plot { Name = "Lake cabin", Centre = new Vector2(-104f, 80f), Half = new Vector2(10f, 9f), Yaw = 160f },
            new Plot { Name = "Water tower", Centre = new Vector2(-64f, -108f), Half = new Vector2(8f, 8f), Yaw = 0f, Gravel = true },

            West_("Hardware", -70f, -83f, 16f), West_("Records", -83f, -97f, 13f), West_("Cinema", -97f, -115f, 27f), West_("Arcade", -119f, -131f, 16f), West_("Launderette", -131f, -142f, 13f),
            East_("Water Authority", -70f, -90f, 16f), East_("Drugstore", -90f, -102f, 14f), East_("Bank", -102f, -120f, 13f), East_("Car park", -120f, -137f, 20f), East_("Hotel", -137f, -152f, 15f),
            new Plot { Name = "Green", Centre = new Vector2(-24f, -186f), Half = new Vector2(15f, 16f), Yaw = 90f },
            new Plot { Name = "Church", Centre = new Vector2(-66f, -190f), Half = new Vector2(9f, 15f), Yaw = 8f },
            new Plot { Name = "House A", Centre = new Vector2(-58f, -140f), Half = new Vector2(10f, 11f), Yaw = 180f },
            new Plot { Name = "House B", Centre = new Vector2(54f, -140f), Half = new Vector2(10f, 11f), Yaw = 176f },
            new Plot { Name = "House C", Centre = new Vector2(42f, -182f), Half = new Vector2(10f, 11f), Yaw = 0f },
            new Plot { Name = "House D", Centre = new Vector2(84f, -176f), Half = new Vector2(10f, 11f), Yaw = 14f },
            new Plot { Name = "Hospital", Centre = new Vector2(0f, -315f), Half = new Vector2(26f, 18f), Yaw = 0f, Gravel = true },
            new Plot { Name = "Motel", Centre = new Vector2(314f, -66f), Half = new Vector2(25f, 13f), Yaw = 8f, Gravel = true },
            new Plot { Name = "Gun club", Centre = new Vector2(284f, 22f), Half = new Vector2(26f, 46f), Yaw = 0f },
            new Plot { Name = "Fairground", Centre = new Vector2(446f, 12f), Half = new Vector2(44f, 34f), Yaw = 180f },
            new Plot { Name = "Farmhouse", Centre = new Vector2(-526f, -118f), Half = new Vector2(11f, 11f), Yaw = 90f },
            new Plot { Name = "Barn", Centre = new Vector2(-531f, -158f), Half = new Vector2(13f, 15f), Yaw = 90f, Gravel = true },
            new Plot { Name = "Sawmill", Centre = new Vector2(-322f, 196f), Half = new Vector2(26f, 24f), Yaw = 96f, Gravel = true },
            new Plot { Name = "Cemetery", Centre = new Vector2(-268f, 344f), Half = new Vector2(27f, 21f), Yaw = 118f },
            new Plot { Name = "Camp lodge", Centre = new Vector2(18f, 424f), Half = new Vector2(12f, 12f), Yaw = 180f },
            new Plot { Name = "Cabin 1", Centre = new Vector2(-14f, 402f), Half = new Vector2(6.5f, 6.5f), Yaw = 100f },
            new Plot { Name = "Cabin 2", Centre = new Vector2(-18f, 430f), Half = new Vector2(6.5f, 6.5f), Yaw = 118f },
            new Plot { Name = "Cabin 3", Centre = new Vector2(48f, 404f), Half = new Vector2(6.5f, 6.5f), Yaw = 256f },
            new Plot { Name = "Cabin 4", Centre = new Vector2(52f, 432f), Half = new Vector2(6.5f, 6.5f), Yaw = 240f },
        };

        /// <summary>Corn in rows: a field one can disappear in.</summary>
        public static readonly Rect Corn = Rect.MinMaxRect(-501f, -204f, -437f, -100f);

        /// <summary>Metres to the edge of the field, less than nothing in it.</summary>
        public static float FromCorn(float x, float z) => Mathf.Max(Mathf.Max(Corn.xMin - x, x - Corn.xMax), Mathf.Max(Corn.yMin - z, z - Corn.yMax));

        // Which roads and yards are anywhere near, so that nobody has to look through all of them.
        const float Square = 24f, RoadReach = 45f, YardReach = 17f;
        struct Stretch { public Road Of; public int End; }
        static readonly Dictionary<int, List<Stretch>> stretches = new Dictionary<int, List<Stretch>>();
        static readonly Dictionary<int, List<Plot>> yards = new Dictionary<int, List<Plot>>();
        static readonly List<Plot> none = new List<Plot>();

        static int Key(float x, float z) => Mathf.FloorToInt((x - West) / Square) + 4000 * Mathf.FloorToInt((z - South) / Square);

        static void Remember<T>(Dictionary<int, List<T>> into, T what, float x0, float x1, float z0, float z1)
        {
            for (float x = x0; x < x1 + Square; x += Square)
                for (float z = z0; z < z1 + Square; z += Square)
                {
                    int key = Key(x, z);
                    if (!into.TryGetValue(key, out var list)) into[key] = list = new List<T>();
                    if (!list.Contains(what)) list.Add(what);
                }
        }

        /// <summary>The yards whose edge is less than about fifteen metres from here.</summary>
        public static List<Plot> PlotsNear(float x, float z) => yards.TryGetValue(Key(x, z), out var here) ? here : none;

        static Land()
        {
            // The roads follow the hills, but gently. The plots take their height from the road beside them.
            foreach (var road in Roads)
            {
                Grade(road);
                for (int i = 1; i < road.Points.Length; i++)
                {
                    Vector3 a = road.Points[i - 1], b = road.Points[i];
                    Remember(stretches, new Stretch { Of = road, End = i }, Mathf.Min(a.x, b.x) - RoadReach, Mathf.Max(a.x, b.x) + RoadReach, Mathf.Min(a.z, b.z) - RoadReach, Mathf.Max(a.z, b.z) + RoadReach);
                }
            }
            foreach (var plot in Plots)
            {
                Nearest(plot.Centre.x, plot.Centre.y, out float away, out float y, out _);
                float own = Raw(plot.Centre.x, plot.Centre.y);
                plot.Height = Mathf.Lerp(y + 0.12f, own, Mathf.InverseLerp(30f, 60f, away));
                float reach = plot.Half.magnitude + YardReach;
                Remember(yards, plot, plot.Centre.x - reach, plot.Centre.x + reach, plot.Centre.y - reach, plot.Centre.y + reach);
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
            foreach (var plot in PlotsNear(x, z))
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

            land = Mathf.Lerp(land, TownLevel, 1f - Smooth(0f, 40f, Beyond(x, z, 58f, -338f, -62f)));
            land += RimHeight * Rim(x, z);
            land = Mathf.Lerp(DamCrest - 0.05f, land, fromDam);

            if (x > DamX - 1f)
            {
                float middle = (1f - Smooth(42f, 74f, Mathf.Abs(z - (DamSouth + DamNorth) * 0.5f))) * (1f - Smooth(400f, 530f, x)), gorge = Smooth(DamX - 1f, DamX + 9f, x) * middle;
                return Mathf.Lerp(Mathf.Lerp(land, LakebedY, middle), GorgeFloor + 2f * Hills(x, z, 24f), gorge);
            }
            float inshore = Inshore(x, z);
            if (inshore <= 0f) return land;
            return Mathf.Lerp(land, Lakebed(x, z), Mathf.Clamp01(inshore / BankLength));
        }

        /// <summary>Metres outside a strip round x = 0.</summary>
        static float Beyond(float x, float z, float half, float south, float north)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x) - half), dz = Mathf.Max(0f, Mathf.Max(south - z, z - north));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>1 on the hills at the end of the map, 0 everywhere else and where the county road goes through them.</summary>
        static float Rim(float x, float z)
        {
            float edge = Mathf.Min(Mathf.Min(x - West, East - x), Mathf.Min(z - South, North - z));
            if (edge > RimWidth) return 0f;
            float pass = x < -400f ? Smooth(14f, 80f, Mathf.Abs(z - WestEnd)) : x > 400f ? Smooth(14f, 80f, Mathf.Abs(z - EastEnd)) : 1f;
            return (1f - Smooth(8f, RimWidth, edge)) * pass * (0.72f + 0.56f * Hills(x, z, 60f));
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
            foreach (var plot in PlotsNear(x, z))
                if (plot.Outside(x, z) < 0f) return plot.Gravel ? Surface.Gravel : Surface.Grass;
            if (which != null && away < which.Width * 0.5f + 1.3f) return Surface.Gravel;
            if (Inshore(x, z) > 1f) return Surface.Mud;
            return Forest.Thickness(x, z) > 0.35f ? Surface.Leaves : Surface.Grass;
        }

        /// <summary>The nearest road within reach, how far its middle is, and how high it is there.</summary>
        public static void Nearest(float x, float z, out float away, out float height, out Road which)
        {
            float best = RoadReach * RoadReach;
            which = null;
            height = 0f;
            if (stretches.TryGetValue(Key(x, z), out var near))
                foreach (Stretch one in near)
                {
                    Vector3 from = one.Of.Points[one.End - 1], to = one.Of.Points[one.End];
                    float bx = to.x - from.x, bz = to.z - from.z;
                    float t = Mathf.Clamp01(((x - from.x) * bx + (z - from.z) * bz) / (bx * bx + bz * bz));
                    float dx = from.x + bx * t - x, dz = from.z + bz * t - z, d = dx * dx + dz * dz;
                    if (d >= best) continue;
                    best = d;
                    which = one.Of;
                    height = from.y + (to.y - from.y) * t;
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
            for (int pass = 0; pass < (road.Name == "County road" ? 3 : 7); pass++)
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
            if (road.Name == "County road")
                for (int i = 0; i < p.Length; i++)
                    p[i].y = Mathf.Lerp(StreetY(-30.5f) + 0.04f, p[i].y, Smooth(12f, 60f, Mathf.Abs(p[i].x)));
            else if (!InTown(p[p.Length - 1].x, p[p.Length - 1].z)) Join(p, p.Length - 1);
            if (road.Name != "County road") Join(p, 0);
            // It may also run past the end of one that is already there.
            foreach (var other in Roads)
            {
                if (other == road) break;
                foreach (Vector3 end in new[] { other.Points[0], other.Points[other.Points.Length - 1] })
                {
                    int at = 0;
                    for (int i = 1; i < p.Length; i++)
                        if (Flat(p[i], end) < Flat(p[at], end)) at = i;
                    if (Flat(p[at], end) > 4f || at == 0 || at == p.Length - 1) continue;
                    for (int i = 0; i < p.Length; i++) p[i].y = Mathf.Lerp(end.y, p[i].y, Smooth(2f, 45f, Mathf.Abs(i - at) * 3f));
                }
            }
            if (road.Name != "County road") Ease(p);
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>Nowhere steeper than a car likes: hills are cut into and hollows filled up. The ends stay as high as they are.</summary>
        static void Ease(Vector3[] p)
        {
            const float Steepest = 0.12f;
            float last = p[p.Length - 1].y;
            for (int i = 1; i < p.Length; i++) p[i].y = Mathf.Clamp(p[i].y, p[i - 1].y - Steepest * Flat(p[i], p[i - 1]), p[i - 1].y + Steepest * Flat(p[i], p[i - 1]));
            p[p.Length - 1].y = last;
            for (int i = p.Length - 2; i > 0; i--) p[i].y = Mathf.Clamp(p[i].y, p[i + 1].y - Steepest * Flat(p[i], p[i + 1]), p[i + 1].y + Steepest * Flat(p[i], p[i + 1]));
        }

        /// <summary>Where it meets a road that is already there, or the dam, it is as high as that.</summary>
        static void Join(Vector3[] p, int end)
        {
            float meets = 0f, best = 7f * 7f;
            var at = new Vector2(p[end].x, p[end].z);
            foreach (var other in Roads)
            {
                if (other.Points == p) break; // the rest are not levelled yet
                foreach (var q in other.Points)
                {
                    float d = (new Vector2(q.x, q.z) - at).sqrMagnitude;
                    if (d < best) { best = d; meets = q.y; }
                }
            }
            foreach (float z in new[] { DamSouth - 9f, DamNorth + 9f })
                if ((new Vector2(DamX, z) - at).magnitude < 3f) { best = 0f; meets = DamCrest - 0.03f; }
            if (best >= 7f * 7f) return; // it ends in somebody's yard
            float within = p.Length > 150 ? 90f : 45f; // a long road has the time to climb slowly
            for (int i = 0; i < p.Length; i++) p[i].y = Mathf.Lerp(meets, p[i].y, Smooth(2f, within, Mathf.Abs(i - end) * 3f));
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
