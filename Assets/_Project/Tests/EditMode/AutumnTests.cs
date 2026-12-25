using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>Late October: maples among the firs, smoke where somebody is at home, fireflies by the shore, mist on the water.</summary>
    public class AutumnTests
    {
        Forest forest;

        [OneTimeSetUp]
        public void Open()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/PellLake_Street.unity");
            Physics.SyncTransforms();
            forest = Object.FindFirstObjectByType<Forest>();
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [Test]
        public void MaplesStandInTheGardens()
        {
            var planted = forest.Planted.Where(p => Forest.IsMaple(p.kind)).ToArray();
            Assert.GreaterOrEqual(planted.Length, 12);
            Assert.GreaterOrEqual(planted.Count(p => Mathf.Abs(p.at.x) < 24f && p.at.z > -20f && p.at.z < 80f), 4, "on Water Street");
            foreach (var maple in planted)
            {
                Assert.IsTrue(Physics.Raycast(maple.at + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 4f, ~0, QueryTriggerInteraction.Ignore), "nothing under it: " + maple.at);
                Assert.AreEqual(ground.point.y, maple.at.y, 0.05f, "it floats or is buried: " + maple.at);
                var near = Physics.OverlapCapsule(maple.at + Vector3.up * 0.9f, maple.at + Vector3.up * 3f, 0.35f, ~0, QueryTriggerInteraction.Ignore);
                Assert.IsEmpty(near.Select(c => c.name), "it grows through something at " + maple.at);
                Assert.Greater(Land.RoadEdge(maple.at.x, maple.at.z), 0.6f, "it stands on the road: " + maple.at);
            }
        }

        [Test]
        public void SomeGrowWhereTheFirsLetLightIn()
        {
            var all = forest.AllTrees.ToArray();
            var maples = all.Where(t => Forest.IsMaple(forest.KindOf(t).name)).ToArray();
            Assert.That(maples.Length / (float)all.Length, Is.InRange(0.01f, 0.08f));
            Assert.Less(maples.Count(t => Forest.Thickness(t.At.x, t.At.z) > 0.8f), 1, "deep in the forest it is too dark for them");
        }

        [Test]
        public void LeavesLieUnderThem()
        {
            var fallen = forest.Planted.Where(p => p.kind == Forest.Fallen).ToArray();
            foreach (var maple in forest.Planted.Where(p => Forest.IsMaple(p.kind)))
                Assert.GreaterOrEqual(fallen.Count(p => Flat(p.at, maple.at) < 6f), 5, "swept clean at " + maple.at);
            foreach (var patch in fallen)
            {
                Assert.IsTrue(Physics.Raycast(patch.at + Vector3.up, Vector3.down, out RaycastHit ground, 2f, ~0, QueryTriggerInteraction.Ignore), "nothing under " + patch.at);
                Assert.AreEqual(ground.point.y, patch.at.y, 0.04f, "leaves in the air at " + patch.at);
            }
        }

        // ---- smoke ----

        static ParticleSystem[] Smoke() => Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(p => p.name == "Chimney smoke").ToArray();

        [TestCase("Ada's house", true)]
        [TestCase("Wren's house", true)]
        [TestCase("Holt cabin", true)]
        [TestCase("Marsh house", true)]
        [TestCase("Kline house", true)]
        [TestCase("House A", true)]
        [TestCase("House C", true)]
        [TestCase("House B", false)]
        [TestCase("Empty house", false)]
        [TestCase("Farmhouse", false)]
        public void SmokeRisesWhereSomebodyIsAtHome(string house, bool home)
        {
            Transform there = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == house && t.GetComponentsInChildren<MeshFilter>().Any());
            var near = Smoke().Where(s => Flat(s.transform.position, there.position) < 9f).ToArray();
            Assert.AreEqual(home ? 1 : 0, near.Length);
            if (!home) return;
            // It comes out of the pipe: something is right under it, and nothing over it.
            Vector3 mouth = near[0].transform.position;
            var points = there.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))).Where(p => Flat(p, mouth) < 0.2f).ToArray();
            Assert.IsNotEmpty(points, "it comes out of the roof");
            Assert.AreEqual(points.Max(p => p.y), mouth.y, 0.12f);
        }

        [Test]
        public void ItRisesAndGoesWithTheWind()
        {
            var one = Smoke()[0];
            one.Simulate(30f, true, true);
            var parts = new ParticleSystem.Particle[one.main.maxParticles];
            int many = one.GetParticles(parts);
            Assert.Greater(many, 15);
            var top = parts.Take(many).Select(p => one.main.simulationSpace == ParticleSystemSimulationSpace.Local ? one.transform.TransformVector(p.position) : p.position - one.transform.position).OrderByDescending(p => p.y).First();
            Assert.That(top.y, Is.InRange(5f, 25f));
            Assert.Greater(Vector3.Dot(top, Breeze.Way), 2f, "against the wind");
            Assert.IsTrue(parts.Take(many).All(p => p.position.y > -0.1f), "it falls down");
        }

        // ---- fireflies ----

        [Test]
        public void FirefliesLiveOnTheShore()
        {
            var all = Object.FindFirstObjectByType<Fireflies>();
            Assert.IsNotNull(all);
            var homes = all.Homes.ToArray();
            Assert.Greater(homes.Length, 200);
            foreach (Vector3 home in homes)
            {
                Assert.That(Land.Inshore(home.x, home.z), Is.InRange(-12f, 8f), "not by the water: " + home);
                Assert.That(home.y - Mathf.Max(Land.Drawn(home.x, home.z), Lake.Full), Is.InRange(0.2f, 3f), "too low or too high: " + home);
            }
            Assert.Greater(homes.Count(h => Mathf.Abs(h.x) < 40f), 25, "where the street ends");
        }

        // ---- mist on the water ----

        [Test]
        public void MistDriftsOnTheWater()
        {
            var wisps = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(p => p.name == "Mist on the water").ToArray();
            Assert.Greater(wisps.Length, 5);
            Rect lake = Lake.Covers;
            foreach (var one in wisps)
            {
                Assert.IsTrue(lake.Contains(new Vector2(one.transform.position.x, one.transform.position.z)), "not on the lake");
                Assert.IsTrue(one.main.prewarm, "it would only begin when somebody comes");
            }
        }
    }
}
