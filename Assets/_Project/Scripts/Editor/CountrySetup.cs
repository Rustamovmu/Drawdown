using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>Puts the places outside town on their plots: the filling station, the diner, the sheriff, the school, the houses in the woods and the dam.</summary>
    static class CountrySetup
    {
        static readonly Color Lamp = new Color(1f, 0.70f, 0.40f), Tube = new Color(1f, 0.86f, 0.64f);

        public static void Add(Transform parent)
        {
            // Lights are measured on the Blender model, like the plots in town: x along the front, y negative towards the front.
            var station = Building(parent, "FillingStation", "Filling station", Surface.Road);
            Light(station, -3f, 5f, 2.6f, Tube, 5f, 8f);
            Light(station, 3.8f, 5.4f, 2.7f, Tube, 4f, 8f);
            Light(station, -0.2f, -3.6f, 3.7f, Tube, 14f, 12f);
            var yard = Land.Plot.Named("Filling station");
            var apron = GreyboxStreetBuilder.Box("Forecourt", GreyboxStreetBuilder.plots, new Vector3(yard.Centre.x, yard.Height - 0.56f, yard.Centre.y + 3.5f), new Vector3(yard.Half.x * 2f, 1.2f, yard.Half.y * 2f + 5f), GreyboxStreetBuilder.Mat("Forecourt", 0.4f, 0.39f, 0.37f));
            apron.transform.rotation = Quaternion.Euler(0f, yard.Yaw, 0f);
            var diner = Building(parent, "Diner", "Diner", Surface.Wood);
            foreach (float x in new[] { -4.4f, 0f, 4.4f }) Light(diner, x, 2.2f, 2.35f, Lamp, 5f, 7f);
            Light(diner, 0f, 0f, 4.6f, new Color(1f, 0.45f, 0.3f), 3f, 8f);
            var sheriff = Building(parent, "Sheriff", "Sheriff", Surface.Wood);
            Light(sheriff, -2.6f, 1.2f, 2.9f, Tube, 5f, 8f);
            Light(sheriff, 1.6f, 0.6f, 2.9f, Tube, 3f, 6f);
            Building(parent, "School", "School", Surface.Road);
            var pumps = Building(parent, "PumpStation", "Pump station", Surface.Road);
            Light(pumps, -2.4f, 2.4f, 3.1f, Tube, 4f, 7f);
            Light(pumps, 2.2f, 2.4f, 3.1f, Tube, 3f, 7f);
            Light(Building(parent, "HoltCabin", "Holt cabin", Surface.Wood), -0.3f, 0.6f, 2.2f, Lamp, 4f, 6.5f);
            var marsh = Building(parent, "MarshHouse", "Marsh house", Surface.Wood);
            Light(marsh, -2.6f, 0.2f, 2.1f, Lamp, 4f, 6f);
            Light(marsh, 1.9f, 0.9f, 2.4f, Lamp, 4f, 6f);
            var kline = Building(parent, "KlineHouse", "Kline house", Surface.Wood);
            Light(kline, 3f, 0.4f, 2.3f, Lamp, 4f, 6f);
            Light(kline, -2.2f, 0.8f, 2.6f, Lamp, 4f, 7f);
            Building(parent, "LakeCabin", "Lake cabin", Surface.Wood);
            Building(parent, "WaterTower", "Water tower", Surface.Road);

            var park = Land.Plot.Named("Trailer park");
            var names = new[] { "TrailerA", "TrailerB", "TrailerC" };
            for (int i = 0; i < names.Length; i++)
            {
                Vector2 at = park.Centre + park.Turned(new Vector2((i - 1) * 17.2f, i == 1 ? -3.5f : -1.5f));
                var home = PellLakeArt.Place(names[i], parent, new Vector3(at.x, park.Height, at.y), park.Yaw + (i - 1) * 7f, Surface.Wood).transform;
                Light(home, -4.6f, -2.6f, 2.2f, Lamp, 2.5f, 5f);
            }

            // The dam. Its top is level with the road that led over it.
            var dam = PellLakeArt.Place("Dam", parent, new Vector3(Land.DamX, Land.DamCrest, (Land.DamSouth + Land.DamNorth) * 0.5f), 90f);
            for (int i = 0; i <= 21; i += 6) Light(dam.transform, -76.6f + i * 7f, 1.1f, 4.4f, Lamp, 9f, 11f);
            Debug.Log($"[Drawdown] Dam top {Land.DamCrest:F2}, ground beside it {Land.Drawn(Land.DamX, 113f):F2} and {Land.Drawn(Land.DamX, 271f):F2}");

            BesideTheRoads(parent);
        }

        static Transform Building(Transform parent, string model, string plotName, Surface floor)
        {
            var plot = Land.Plot.Named(plotName);
            var building = PellLakeArt.Place(model, parent, new Vector3(plot.Centre.x, plot.Height, plot.Centre.y), plot.Yaw, floor);
            building.name = plotName;
            return building.transform;
        }

        static void Light(Transform building, float x, float y, float z, Color colour, float strength, float range)
        {
            var turn = Quaternion.Euler(0f, building.eulerAngles.y, 0f);
            GreyboxStreetBuilder.PointLight(building.parent, building.name + " light", building.position + turn * new Vector3(-x, z, -y), colour, strength, range);
        }

        // ---- poles, rails, signs ----

        static void BesideTheRoads(Transform parent)
        {
            var county = Land.Roads.First(r => r.Name == "County road");
            var damRoad = Land.Roads.First(r => r.Name == "Dam road");

            Poles(parent, county, 12f, 0f, 1f, "CountyLines");
            Poles(parent, Land.Roads.First(r => r.Name == "Ridge road"), 18f, 14f, 1f, "RidgeLines");
            Poles(parent, Land.Roads.First(r => r.Name == "North shore road"), 40f, 20f, -1f, "ShoreLines");

            GuardRail(parent, damRoad, damRoad.Length - 80f, damRoad.Length - 12f); // it runs along the drop for its last stretch

            float At(Land.Road road, float x, float z) => Nearest(road, new Vector2(x, z));
            Sign(parent, "WelcomeSign", county, At(county, -430f, -70f), 5.2f, 1f);
            Sign(parent, "WelcomeSign", county, At(county, 536f, -80f), 5.2f, -1f);
            Sign(parent, "SignBend", county, At(county, -230f, -50f), 1.7f, 1f);
            Sign(parent, "SignBend", county, At(county, 186f, -50f), 1.7f, -1f);
            Sign(parent, "SignTown", county, At(county, -46f, -36f), 2.2f, 1f);
            Sign(parent, "SignFair", county, At(county, 262f, -60f), 2.2f, 1f);
            var shore = Land.Roads.First(r => r.Name == "North shore road");
            var ridge = Land.Roads.First(r => r.Name == "Ridge road");
            Sign(parent, "SignCamp", shore, At(shore, 28f, 344f), 2.2f, 1f);
            Sign(parent, "SignHospital", ridge, At(ridge, -58f, -276f), 1.8f, 1f);
            Sign(parent, "SignHospital", ridge, At(ridge, 58f, -276f), 1.8f, -1f);
            Sign(parent, "SignStop", ridge, At(ridge, -420f, -45f), 1.7f, -1f);
            Sign(parent, "SignStop", ridge, ridge.Length - 6f, 1.7f, 1f);
            Sign(parent, "SignDamRoad", county, Nearest(county, new Vector2(131f, -56f)), 1.9f, 1f);
            Sign(parent, "SignStop", damRoad, 7f, 1.7f, -1f);
            PlacesSetup.GivesWay(PellLakeArt.Place("SignStop", parent, new Vector3(-6.3f, GreyboxStreetBuilder.GroundY(-27.5f), -27.5f), 0f));

            foreach (var (name, side) in new[] { ("Holt cabin", 5f), ("Marsh house", -5f), ("Kline house", 5f), ("Trailer park", 8f), ("Trailer park", 8.6f), ("Trailer park", 9.2f) })
            {
                var plot = Land.Plot.Named(name);
                var road = name == "Trailer park" ? Land.Roads.First(r => r.Name == "Back lane") : county;
                var (at, along) = On(road, Nearest(road, plot.Centre) + side);
                Vector3 towards = new Vector3(plot.Centre.x - at.x, 0f, plot.Centre.y - at.z);
                Vector3 across = new Vector3(along.z, 0f, -along.x);
                if (Vector3.Dot(across, towards) < 0f) across = -across;
                PlacesSetup.GivesWay(PellLakeArt.Place("Mailbox", parent, Stand(at + across * (road.Width * 0.5f + 1f)), Mathf.Atan2(-across.x, -across.z) * Mathf.Rad2Deg));
            }
        }

        /// <summary>
        /// Four metres at a time, end to end on the left of a road. It begins out in the grass, so that nobody gets behind it by mistake.
        /// What stops a car is one smooth wall without a corner: with a wall for each piece it would catch on an edge at every joint.
        /// </summary>
        static void GuardRail(Transform parent, Land.Road road, float from, float to)
        {
            const float Piece = 4f, Bends = 9f; // metres, and degrees for each of the pieces in the grass
            var ends = new List<Vector3>();
            for (float d = from; d < to + 0.1f; d += Piece)
            {
                var (at, along) = On(road, d);
                ends.Add(Stand(at + new Vector3(-along.z, 0f, along.x) * (road.Width * 0.5f + 0.8f)));
            }
            Vector3 away = ends[0] - ends[1];
            away.y = 0f;
            for (int i = 0; i < 4; i++) ends.Insert(0, Stand(ends[0] + (away = Quaternion.Euler(0f, Bends, 0f) * away.normalized) * Piece));

            for (int i = 1; i < ends.Count; i++)
            {
                Vector3 along = ends[i] - ends[i - 1], front = Front(along);
                var piece = PellLakeArt.Place("GuardRail", parent, (ends[i - 1] + ends[i]) * 0.5f, 0f);
                piece.transform.rotation = Quaternion.LookRotation(front, Vector3.Cross(along, front)) * piece.transform.rotation;
                piece.transform.localScale = new Vector3(along.magnitude / Piece, 1f, 1f);
                Object.DestroyImmediate(piece.GetComponent<Collider>());
            }
            GreyboxStreetBuilder.Group("Guard rail", parent).gameObject.AddComponent<MeshCollider>().sharedMesh = PellLakeArt.Keep(Wall(Bodywork.Eased(ends, 4f)), "GuardRailWall");
        }

        /// <summary>To the right of whoever goes this way.</summary>
        static Vector3 Front(Vector3 along) => Vector3.Cross(Vector3.up, along).normalized;

        /// <summary>As thick and as high as the rail with its posts, from end to end, closed all round.</summary>
        static Mesh Wall(List<Vector3> feet)
        {
            var around = new[] { new Vector2(0.08f, -0.4f), new Vector2(0.08f, 0.75f), new Vector2(-0.16f, 0.75f), new Vector2(-0.16f, -0.4f) }; // in front and up, clockwise
            var corners = new List<Vector3>();
            var faces = new List<int>();
            for (int i = 0; i < feet.Count; i++)
            {
                Vector3 front = Front(feet[Mathf.Min(i + 1, feet.Count - 1)] - feet[Mathf.Max(i - 1, 0)]);
                corners.AddRange(around.Select(p => feet[i] + front * p.x + Vector3.up * p.y));
                for (int side = 0; i > 0 && side < 4; side++)
                {
                    int a = i * 4 - 4 + side, b = i * 4 - 4 + (side + 1) % 4;
                    faces.AddRange(new[] { a, b, a + 4, b, b + 4, a + 4 });
                }
            }
            int last = corners.Count - 4;
            faces.AddRange(new[] { 0, 2, 1, 0, 3, 2, last, last + 1, last + 2, last, last + 2, last + 3 });
            return new Mesh { vertices = corners.ToArray(), triangles = faces.ToArray() };
        }

        /// <summary>Along one side of a road (1 is on the right), with the wires between them. Birds like them.</summary>
        static void Poles(Transform parent, Land.Road road, float from, float leaves, float side, string name)
        {
            var insulators = new[] { -1.05f, -0.55f, 0.55f, 1.05f };
            var anchors = new List<Vector3[]>();
            for (float d = from; d < road.Length - 8f - leaves; d += 34f)
            {
                var (at, along) = On(road, d);
                Vector3 beside = new Vector3(along.z, 0f, -along.x) * side;
                Vector3 foot = Stand(at + beside * (road.Width * 0.5f + 2.9f));
                for (int tries = 0; tries < 4 && InTheWay(foot, road); tries++) foot = Stand(foot + along * 7f);
                float yaw = Mathf.Atan2(beside.x, beside.z) * Mathf.Rad2Deg;
                PellLakeArt.Place("PowerPole", parent, foot, yaw);
                anchors.Add(insulators.Select(i => foot + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-0.15f, 8.84f, i)).ToArray());
            }
            PellLakeArt.StringWires(parent, anchors, name);
        }

        /// <summary>On another road, or in a yard.</summary>
        static bool InTheWay(Vector3 foot, Land.Road mine)
        {
            var at = new Vector2(foot.x, foot.z);
            foreach (var road in Land.Roads)
                if (road != mine && road.Points.Any(p => Vector2.Distance(new Vector2(p.x, p.z), at) < road.Width * 0.5f + 2f)) return true;
            return Mathf.Abs(at.x) < 9f && at.y > -34f || Land.Plots.Any(p => p.Outside(at.x, at.y) < 0.6f);
        }

        /// <summary>A sign for whoever drives along the road (way 1) or back along it (way -1), on their right.</summary>
        static void Sign(Transform parent, string model, Land.Road road, float distance, float beside, float way)
        {
            var (at, along) = On(road, distance);
            along *= way;
            Vector3 right = new Vector3(along.z, 0f, -along.x);
            var sign = PellLakeArt.Place(model, parent, Stand(at + right * (road.Width * 0.5f + beside)), Mathf.Atan2(-along.x, -along.z) * Mathf.Rad2Deg);
            if (model != "WelcomeSign") PlacesSetup.GivesWay(sign); // that one stands on stones
        }

        static Vector3 Stand(Vector3 at) => new Vector3(at.x, Land.Drawn(at.x, at.z), at.z);

        internal static (Vector3 at, Vector3 along) On(Land.Road road, float distance)
        {
            for (int i = 1; i < road.Points.Length; i++)
            {
                float step = Vector3.Distance(road.Points[i - 1], road.Points[i]);
                if (distance > step && i < road.Points.Length - 1)
                {
                    distance -= step;
                    continue;
                }
                Vector3 along = road.Points[i] - road.Points[i - 1];
                along.y = 0f;
                return (Vector3.Lerp(road.Points[i - 1], road.Points[i], distance / step), along.normalized);
            }
            return (road.Points[0], Vector3.forward);
        }

        internal static float Nearest(Land.Road road, Vector2 to)
        {
            float best = float.MaxValue, at = 0f, gone = 0f;
            for (int i = 0; i < road.Points.Length; i++)
            {
                if (i > 0) gone += Vector3.Distance(road.Points[i - 1], road.Points[i]);
                float away = Vector2.Distance(new Vector2(road.Points[i].x, road.Points[i].z), to);
                if (away >= best) continue;
                best = away;
                at = gone;
            }
            return at;
        }
    }
}
