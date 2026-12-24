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
        public void ThereIsMuchMoreOfItThanBefore()
        {
            Assert.GreaterOrEqual(Land.East - Land.West, 560f);
            Assert.GreaterOrEqual(Land.North - Land.South, 560f);
            float length = Land.Roads.Sum(r => r.Length);
            Assert.Greater(length, 900f, "there is hardly any road to drive on");
            Assert.GreaterOrEqual(Land.Plots.Length, 9, "there is hardly anywhere to go");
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
            var county = Land.Roads.First(r => r.Name == "County road");
            Assert.Less(county.Points.Min(p => new Vector2(p.x, p.z + 34f).magnitude), 3f, "the street does not reach the county road");
            foreach (var road in Land.Roads.Where(r => r != county))
                Assert.Less(county.Points.Min(p => Vector3.Distance(p, road.Points[0])), 4f, road.Name + " starts nowhere");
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
