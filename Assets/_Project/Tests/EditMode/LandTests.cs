using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>The country around Pell Lake: the street has to stay where it was, and every road has to be fit to drive on.</summary>
    public class LandTests
    {
        static readonly float Slope = Mathf.Tan(4f * Mathf.Deg2Rad);

        [Test]
        public void TheOldStreetStaysExactlyWhereItWas()
        {
            for (float z = -20f; z <= 90f; z += 5f)
                for (float x = -44f; x <= 44f; x += 11f)
                    Assert.AreEqual(-z * Slope, Land.Height(x, z), 0.01f, $"at {x}, {z}");
        }

        [Test]
        public void TheLakebedIsWhereOldPellStands()
        {
            for (float z = 106f; z <= 220f; z += 6f)
                for (float x = -40f; x <= 40f; x += 8f)
                    Assert.AreEqual(Land.LakebedY, Land.Height(x, z), 0.01f, $"at {x}, {z}");
        }

        [Test]
        public void ItIsTwelveHundredMetresAcross()
        {
            Assert.GreaterOrEqual(Land.East - Land.West, 1200f);
            Assert.GreaterOrEqual(Land.North - Land.South, 1200f);
            Assert.Greater(Land.Roads.Sum(r => r.Length), 4900f, "there is hardly any road to drive on");
            Assert.GreaterOrEqual(Land.Plots.Length, 35, "there is hardly anywhere to go");
            foreach (string name in new[] { "Cinema", "Arcade", "Hardware", "Drugstore", "Launderette", "Water Authority", "Hospital", "Church", "Motel", "Sawmill", "Camp lodge", "Fairground", "Farmhouse", "Barn", "Cemetery" })
                Assert.DoesNotThrow(() => Land.Plot.Named(name), "there is no " + name);
        }

        static Land.Road Road(string name) => Land.Roads.First(r => r.Name == name);

        static float Away(Vector3 a, float x, float z) => new Vector2(a.x - x, a.z - z).magnitude;

        [Test]
        public void TheRingRoadGoesOverTheDamAndRoundTheLake()
        {
            Land.Road dam = Road("Dam road"), north = Road("North shore road"), county = Road("County road");
            Assert.Less(Away(dam.Points.Last(), Land.DamX, Land.DamSouth - 8f), 4f, "the dam road does not reach the dam");
            Assert.AreEqual(Land.DamCrest, dam.Points.Last().y, 0.12f, "there is a step up to the dam");
            Assert.Less(Away(north.Points[0], Land.DamX, Land.DamNorth + 8f), 4f, "the north shore road does not start at the dam");
            Assert.AreEqual(Land.DamCrest, north.Points[0].y, 0.12f, "there is a step down from the dam");
            Assert.Less(county.Points.Min(p => Vector3.Distance(p, north.Points.Last())), 4f, "the ring is not closed");
            foreach (var p in north.Points.Where(p => p.x < 130f)) Assert.Less(Land.Inshore(p.x, p.z), -12f, $"it runs through the lake at {p}");
        }

        [Test]
        public void MainStreetIsLevelAndGoesOnFromTheOldStreet()
        {
            var main = Road("Main Street");
            Assert.Less(Away(main.Points[0], 0f, -34f), 3f);
            Assert.Greater(main.Length, 220f);
            Assert.Less(main.Points.Max(p => p.y) - main.Points.Min(p => p.y), 0.25f, "the shops would stand on steps");
            foreach (var p in main.Points) Assert.AreEqual(0f, p.x, 0.01f, "it is not straight");
        }

        [Test]
        public void NobodyCanSeeOverTheEdge()
        {
            // The hills go up towards the end of the map, except where the county road leaves it.
            float edge = 0f, inside = 0f;
            int n = 0;
            for (float t = 0.05f; t < 1f; t += 0.05f)
                foreach (var (from, to) in new[] { (new Vector2(Land.West, Land.South), new Vector2(Land.East, Land.South)), (new Vector2(Land.West, Land.North), new Vector2(Land.East, Land.North)), (new Vector2(Land.West, Land.South), new Vector2(Land.West, Land.North)), (new Vector2(Land.East, Land.South), new Vector2(Land.East, Land.North)) })
                {
                    Vector2 at = Vector2.Lerp(from, to, t), middle = new Vector2(0f, 30f), inwards = (middle - at).normalized;
                    if (Land.RoadEdge(at.x, at.y) < 60f || at.x > 590f && Mathf.Abs(at.y - 192f) < 120f) continue;
                    edge += Land.Height(at.x + inwards.x * 6f, at.y + inwards.y * 6f);
                    inside += Land.Height(at.x + inwards.x * 80f, at.y + inwards.y * 80f);
                    n++;
                }
            Assert.Greater((edge - inside) / n, 9f, "one looks straight over the edge of the world");
        }

        [Test]
        public void AskingForTheHeightIsQuick()
        {
            // The ground has 230,000 points and is made when the game starts.
            Land.Height(0f, 0f);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 40000; i++) Land.Height(-590f + i * 7.3f % 1180f, -560f + i * 3.1f % 1180f);
            Assert.Less(clock.ElapsedMilliseconds, 400, "the game would take long to start");
        }

        [Test]
        public void EveryRoadCanBeDriven()
        {
            foreach (var road in Land.Roads)
            {
                for (int i = 2; i < road.Points.Length; i++)
                {
                    Vector3 a = road.Points[i - 1], b = road.Points[i];
                    float run = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                    Assert.Less(Mathf.Abs(b.y - a.y) / run, 0.13f, $"{road.Name} is too steep near {b}");
                    Assert.Less(Vector3.Angle(b - a, a - road.Points[i - 2]), 16f, $"{road.Name} has a kink near {b}");
                    Assert.Less(Mathf.Abs(Land.Height(b.x, b.z) - b.y), 0.12f, $"{road.Name} floats or is buried near {b}");
                }
            }
        }

        [Test]
        public void TheRoadsMeet()
        {
            Assert.Less(Road("County road").Points.Min(p => new Vector2(p.x, p.z + 34f).magnitude), 3f, "the street does not reach the county road");
            foreach (var road in Land.Roads.Where(r => r.Name != "County road" && r.Name != "North shore road"))
                Assert.Less(Land.Roads.Where(r => r != road).SelectMany(r => r.Points).Min(p => Vector3.Distance(p, road.Points[0])), 4f, road.Name + " starts nowhere");
            foreach (string through in new[] { "Ridge road", "Chapel Street", "School lane" })
                Assert.Less(Land.Roads.Where(r => r != Road(through)).SelectMany(r => r.Points).Min(p => Vector3.Distance(p, Road(through).Points.Last())), 4f, through + " leads nowhere");
        }

        [Test]
        public void EveryPlotIsLevelAndDryAndOffTheRoad()
        {
            foreach (var plot in Land.Plots)
            {
                foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), Vector2.zero })
                {
                    Vector2 at = plot.Centre + plot.Turned(Vector2.Scale(corner, plot.Half * 0.95f));
                    Assert.AreEqual(plot.Height, Land.Height(at.x, at.y), 0.35f, $"{plot.Name} is not level at {at}");
                    Assert.Less(Land.Inshore(at.x, at.y), 0f, plot.Name + " stands in the lake");
                    Assert.Greater(Land.RoadEdge(at.x, at.y), -0.5f, plot.Name + " stands on a road");
                }
            }
        }

        [Test]
        public void ThereAreNoCliffsWhereSheCanWalk()
        {
            int steep = 0, all = 0;
            for (float z = Land.South + 6f; z < 100f; z += 6f)
                for (float x = Land.West + 6f; x < 150f; x += 6f)
                {
                    all++;
                    float dx = Land.Height(x + 1f, z) - Land.Height(x - 1f, z), dz = Land.Height(x, z + 1f) - Land.Height(x, z - 1f);
                    if (Mathf.Atan(new Vector2(dx, dz).magnitude / 2f) * Mathf.Rad2Deg > 42f) steep++;
                }
            Assert.Less(steep, all * 0.01f, "too steep to walk");
        }

        [Test]
        public void TheGroundSoundsLikeWhatItIs()
        {
            Assert.AreEqual(Surface.Road, Land.SurfaceAt(0f, -34f));
            Assert.AreEqual(Surface.Gravel, Land.SurfaceAt(Land.Roads.First(r => r.Name == "Back lane").Points[20].x, Land.Roads.First(r => r.Name == "Back lane").Points[20].z));
            Assert.AreEqual(Surface.Mud, Land.SurfaceAt(0f, 150f));
            Assert.AreEqual(Surface.Leaves, Land.SurfaceAt(-190f, -150f), "under the trees");
            Assert.AreEqual(Surface.Grass, Land.SurfaceAt(-10f, 40f), "beside the street");
        }
    }
}
