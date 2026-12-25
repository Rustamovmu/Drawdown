using System.Collections.Generic;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The way of whoever follows her: over the map of the streets, off it, and on to it again.</summary>
    public class FootpathTests
    {
        readonly List<GameObject> spawned = new List<GameObject>();

        [SetUp]
        public void SetUp() => Box("Plain", Vector3.down * 0.5f, new Vector3(400f, 1f, 400f));

        [TearDown]
        public void TearDown()
        {
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        [TestCase(0.02f)]
        [TestCase(0.14f)]
        public void WhereTheMapEndsOneWalksOn(float step)
        {
            spawned.Add(Map(20f));
            Vector3 at = Walk(Vector3.zero, new Vector3(30f, 0f, 3f), step);
            Assert.Less(Vector3.Distance(at, new Vector3(30f, 0f, 3f)), 0.5f, "the end of the map holds it at " + at);
            at = Walk(at, Vector3.zero, step);
            Assert.Less(at.magnitude, 0.5f, "it does not come back, it is at " + at);
        }

        [Test]
        public void SheStandsOnlyJustOutsideTheMap()
        {
            spawned.Add(Map(20f));
            Vector3 at = Walk(Vector3.zero, new Vector3(12f, 0f, 0f), 0.05f);
            Assert.Less(Vector3.Distance(at, new Vector3(12f, 0f, 0f)), 0.5f, "it waits for her at the edge, at " + at);
        }

        [Test]
        public void OnTheWayOutItGoesRoundTheHouses()
        {
            Box("House", new Vector3(5f, 1.5f, -3f), new Vector3(0.3f, 3f, 14f)); // open on one side only
            spawned.Add(Map(20f));
            Vector3 before = Vector3.zero;
            Vector3 at = Walk(before, new Vector3(40f, 0f, 0f), 0.05f, now =>
            {
                Assert.IsFalse(Physics.Linecast(before + Vector3.up, now + Vector3.up), "it walks through the house at " + now);
                before = now;
            });
            Assert.Greater(at.x, 39f, "it stands behind the house, at " + at);
        }

        [Test]
        public void FromASmallMapOneSeesFurtherThanItsEnd()
        {
            spawned.Add(Map(20f)); // round a farm, and the fields begin behind it
            Transform wren = Put("Wren"), eyes = Put("Eyes");
            var spots = new Spots(wren, eyes, null, Physics.DefaultRaycastLayers, new System.Random(4));
            Assert.IsTrue(spots.Find(120f, 240f, 25f, 40f, false, _ => true, out Vector3 there), "nothing ever comes to a farm");
            Assert.Greater(there.magnitude, 20f);
        }

        /// <summary>One like those in the game, round the middle of the world.</summary>
        internal static GameObject Map(float wide)
        {
            Physics.SyncTransforms();
            var it = new GameObject("Map");
            var surface = it.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = Vector3.zero;
            surface.size = new Vector3(wide, 10f, wide);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.defaultArea = Footpath.Streets;
            surface.BuildNavMesh();
            return it;
        }

        static Vector3 Walk(Vector3 from, Vector3 to, float step, System.Action<Vector3> each = null)
        {
            var way = new Footpath(true);
            for (int i = 0; i < 80f / step && Vector3.Distance(from, to) > 0.3f; i++)
            {
                Vector3 ahead = Footpath.Flat(way.Next(from, to) - from);
                from = Footpath.OnGround(from + Vector3.ClampMagnitude(ahead, step), Physics.DefaultRaycastLayers, true);
                each?.Invoke(from);
            }
            return from;
        }

        Transform Put(string name)
        {
            var it = new GameObject(name);
            spawned.Add(it);
            return it.transform;
        }

        void Box(string name, Vector3 at, Vector3 size)
        {
            var box = Put(name).gameObject.AddComponent<BoxCollider>();
            box.transform.position = at;
            box.size = size;
            Physics.SyncTransforms();
        }
    }
}
