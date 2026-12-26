using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Walks out of town: the roads have to carry her, the trees have to stop her, and nothing may grow in the wrong place.</summary>
    public class CountryTests
    {
        const float Step = 1f / 60f;

        PlayerMotor motor;
        Forest forest;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            motor = Object.FindFirstObjectByType<PlayerMotor>();
            motor.GetComponent<PlayerInputReader>().enabled = false;
            forest = Object.FindFirstObjectByType<Forest>();
            foreach (var it in Object.FindObjectsByType<Lamplighter>(FindObjectsSortMode.None)) it.gameObject.SetActive(false);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        [UnityTest]
        public IEnumerator EveryRoadCarriesHer()
        {
            Physics.SyncTransforms();
            foreach (var road in Land.Roads)
                foreach (var point in road.Points.Where(p => p.x > Land.West + 6f && p.x < Land.East - 6f && p.z > Land.South + 6f && p.z < Land.North - 6f))
                {
                    Assert.IsTrue(Physics.Raycast(point + Vector3.up * 3f, Vector3.down, out var hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), $"{road.Name} has a hole at {point}");
                    Assert.AreEqual(point.y, hit.point.y, 0.3f, $"{road.Name} at {point} is covered by {hit.collider.name}");
                }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ACarGetsAlongEveryRoad()
        {
            Physics.SyncTransforms();
            var half = new Vector3(0.95f, 0.45f, 1.5f); // as wide as a car, and above what its wheels roll over
            var stuck = new System.Collections.Generic.List<string>();
            foreach (var road in Land.Roads)
                for (int i = 1; i < road.Points.Length - 1; i++)
                {
                    Vector3 point = road.Points[i], along = (road.Points[i + 1] - road.Points[i - 1]).normalized;
                    if (Mathf.Abs(point.x) > 560f) continue; // the road ends at a barrier out there
                    var turn = Quaternion.LookRotation(along);
                    float room = road.Width * 0.5f - half.x;
                    string what = null;
                    bool free = false;
                    foreach (float aside in new[] { 0f, -0.5f, 0.5f, -1f, 1f })
                    {
                        var there = Physics.OverlapBox(point + turn * new Vector3(aside * room, 0.95f, 0f), half, turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            .FirstOrDefault(c => c.GetComponentInParent<Vehicle>() == null && !c.transform.IsChildOf(motor.transform));
                        if (there == null) free = true;
                        else what = there.name;
                    }
                    if (!free) stuck.Add($"{road.Name} at {point} {what}");
                }
            CollectionAssert.IsEmpty(stuck, string.Join("\n", stuck));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SheCanWalkFromTheStreetToTheFillingStationAndIntoTheForest()
        {
            Put(new Vector3(0f, Land.StreetY(-10f) + 0.2f, -10f));
            foreach (var goal in new[] { new Vector2(0f, -32f), new Vector2(-24f, -36f), new Vector2(-30f, -47f), new Vector2(-64f, -52f), new Vector2(-72f, -84f) })
                yield return WalkTo(goal);
            Assert.AreEqual(Surface.Leaves, motor.Underfoot);
            Assert.Greater(Forest.Thickness(-72f, -84f), 0.1f);
        }

        [UnityTest]
        public IEnumerator ATreeStopsHer()
        {
            var tree = forest.AllTrees.Where(t => forest.KindOf(t).name == "FirTall" && t.At.z < -60f && t.At.z > -160f && Mathf.Abs(t.At.x) < 90f)
                .OrderByDescending(t => forest.AllTrees.Where(o => o.At != t.At).Min(o => Flat(o.At - t.At).magnitude)).First();
            float radius = forest.KindOf(tree).trunk * tree.Size;
            Put(new Vector3(tree.At.x, Land.Drawn(tree.At.x, tree.At.z - 2.2f) + 0.2f, tree.At.z - 2.2f));
            yield return null;
            yield return null;
            Physics.SyncTransforms();
            float closest = float.MaxValue;
            for (int i = 0; i < 120; i++)
            {
                motor.Tick(Vector2.up, false, false, 0f, Step);
                closest = Mathf.Min(closest, Flat(motor.transform.position - tree.At).magnitude);
                yield return null;
            }
            Assert.Greater(closest, radius + 0.2f, "she walked through the trunk");
            Assert.Less(closest, radius + 0.7f, "something else stopped her first");
        }

        [UnityTest]
        public IEnumerator TheForestIsBigAndKeepsOutOfTheWay()
        {
            var trees = forest.AllTrees.ToArray();
            Assert.Greater(trees.Length, 14000, "that is not a forest");
            var gardens = forest.Planted.Select(p => p.at).ToArray(); // these were put where they are on purpose, see AutumnTests
            foreach (var tree in trees)
            {
                if (Forest.IsMaple(forest.KindOf(tree).name) && gardens.Any(g => (g - tree.At).sqrMagnitude < 0.01f)) continue;
                float x = tree.At.x, z = tree.At.z;
                Assert.Greater(Land.RoadEdge(x, z), 1f, $"{forest.KindOf(tree).name} in the road at {tree.At}");
                Assert.IsFalse(Mathf.Abs(x) < 22f && z > -31f && z < 104f, "a tree in a front garden at " + tree.At);
                foreach (var plot in Land.Plots) Assert.Greater(plot.Outside(x, z), 0f, $"a tree in the yard of {plot.Name}");
                Assert.IsFalse(Land.Inshore(x, z) > 0f && x < Land.DamX, "a tree in the lake at " + tree.At);
            }
            yield return null;
        }

        // Where the door is on the Blender model: metres along the front, how far in front to start, and how far in she has to get.
        static readonly TestCaseData[] Doors =
        {
            new TestCaseData("Filling station", -4.75f, 0.5f, 3.6f), new TestCaseData("Filling station", 3.7f, 0.5f, 4.4f),
            new TestCaseData("Diner", 0f, -2.6f, 1.6f), new TestCaseData("Sheriff", 0f, -4.6f, -0.6f), new TestCaseData("Pump station", -2.4f, -2.4f, 1f),
            new TestCaseData("Holt cabin", 1.2f, -5.6f, -0.6f), new TestCaseData("Marsh house", 1.1f, -5.4f, -1f),
            new TestCaseData("Kline house", 0f, -6.6f, -1.6f), new TestCaseData("Lake cabin", 0f, -5.8f, -0.8f)
        };

        [UnityTest]
        public IEnumerator EveryOpenDoorLeadsInside()
        {
            foreach (var door in Doors)
            {
                var plot = Land.Plot.Named((string)door.Arguments[0]);
                float along = (float)door.Arguments[1], from = (float)door.Arguments[2], to = (float)door.Arguments[3];
                Vector2 start = plot.Centre + plot.Turned(new Vector2(-along, -from)), goal = plot.Centre + plot.Turned(new Vector2(-along, -to));
                Put(new Vector3(start.x, Mathf.Max(plot.Height, Land.Drawn(start.x, start.y)) + 0.3f, start.y));
                Vector2 way = goal - start;
                float yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, left = way.magnitude;
                for (int i = 0; i < 360 && left > 0.4f; i++)
                {
                    motor.Tick(Vector2.up, false, false, yaw, Step);
                    left = Vector2.Dot(goal - new Vector2(motor.transform.position.x, motor.transform.position.z), way.normalized);
                }
                Assert.Less(left, 0.45f, $"{plot.Name}: something is in the doorway at {along}, she stopped {left:F1} m short");
                Assert.Greater(motor.transform.position.y, plot.Height - 0.05f, plot.Name + " has no floor");
                Assert.IsTrue(Physics.Raycast(motor.transform.position + Vector3.up, Vector3.up, 4.5f), plot.Name + " has no ceiling");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SheCanWalkAcrossTheDam()
        {
            Put(new Vector3(Land.DamX, Land.DamCrest + 0.3f, Land.DamSouth - 10f));
            for (int i = 0; i < 40 * 60 && motor.transform.position.z < Land.DamNorth + 4f; i++) motor.Tick(Vector2.up, true, false, 0f, Step);
            Assert.Greater(motor.transform.position.z, Land.DamNorth + 3f, "stuck on the dam at " + motor.transform.position);
            Assert.AreEqual(Land.DamCrest, motor.transform.position.y, 1.6f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NobodyFallsOffTheDam()
        {
            for (float z = Land.DamSouth - 5f; z < Land.DamNorth + 6f; z += 7.5f)
            {
                Put(new Vector3(Land.DamX, Land.DamCrest + 0.4f, z));
                for (int i = 0; i < 4 * 60; i++) motor.Tick(Vector2.up, true, false, 90f, Step);
                Assert.Less(motor.transform.position.x, Land.DamX + 5.5f, "over the edge at " + motor.transform.position);
                Assert.Greater(motor.transform.position.y, Land.DamCrest - 2f, "down into the gorge at " + motor.transform.position);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SheCannotLeaveTheMap()
        {
            foreach (var (from, yaw) in new[] { (new Vector2(-585f, -96f), -90f), (new Vector2(585f, -92f), 90f), (new Vector2(0f, -555f), 180f), (new Vector2(30f, 615f), 0f), (new Vector2(170f, 110f), 0f) })
            {
                Put(new Vector3(from.x, Land.Drawn(from.x, from.y) + 0.3f, from.y));
                for (int i = 0; i < 12 * 60; i++) motor.Tick(Vector2.up, true, false, yaw, Step);
                Vector3 at = motor.transform.position;
                Assert.Greater(at.y, Land.Height(at.x, at.z) - 1f, "fell out of the world from " + from);
                Assert.IsTrue(at.x > Land.West && at.x < Land.East && at.z > Land.South && at.z < Land.North, "left the map at " + at);
            }
            yield return null;
        }

        IEnumerator WalkTo(Vector2 goal)
        {
            float past = 0f;
            for (int i = 0; i < 40 * 60; i++)
            {
                Vector2 way = goal - new Vector2(motor.transform.position.x, motor.transform.position.z);
                if (way.magnitude < 1f) yield break;
                // Like anyone in a forest, she steps round what is in the way.
                past = motor.Speed < 1f ? Mathf.Min(past + 2f, 80f) : Mathf.Max(past - 0.5f, 0f);
                motor.Tick(Vector2.up, true, false, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg + past, Step);
                if (i % 10 == 0) yield return null;
            }
            Assert.Fail($"got stuck at {motor.transform.position} on the way to {goal}");
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Put(Vector3 position)
        {
            var body = motor.GetComponent<CharacterController>();
            body.enabled = false;
            motor.transform.position = position;
            motor.Rest();
            body.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
