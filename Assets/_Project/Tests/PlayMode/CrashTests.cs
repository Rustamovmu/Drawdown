using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>What a car does to whatever it runs into, and what that does to the car. On a bare floor.</summary>
    public class CrashTests
    {
        const float Physical = 1f / 50f;
        readonly List<GameObject> spawned = new List<GameObject>();
        SimulationMode before;

        class Dummy : MonoBehaviour, IRammed
        {
            public bool stands;
            public bool There => true;
            public readonly List<Blow> Felt = new List<Blow>();
            public bool Rammed(Blow blow)
            {
                Felt.Add(blow);
                return !stands;
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            before = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in spawned) if (go != null) Object.DestroyImmediate(go);
            spawned.Clear();
            Physics.simulationMode = before;
        }

        // ---- somebody in the road ----

        [Test]
        public void SpeedDecidesHowBadItIs()
        {
            Floor();
            float last = 0f;
            foreach (float speed in new[] { 6f, 12f, 20f })
            {
                var car = Rolling(speed);
                var one = InTheWay(12f, 75f);
                Run(car, 14f / speed);
                Assert.AreEqual(1, one.Felt.Count, "at " + speed + " m/s");
                Assert.Greater(one.Felt[0].Power, last * 1.5f, "at " + speed + " m/s");
                Assert.AreEqual(Means.Ram, one.Felt[0].With);
                Assert.Greater(Vector3.Dot(one.Felt[0].Way, Vector3.forward), 0.9f);
                last = one.Felt[0].Power;
                Object.DestroyImmediate(one.gameObject);
                Object.DestroyImmediate(car.gameObject);
            }
            Assert.Greater(last, 5f, "at 72 km/h hardly anything gets up again");
        }

        [Test]
        public void ACarThatCreepsHurtsNobodyAndDoesNotDriveThroughThem()
        {
            Floor();
            var car = Rolling(1.5f);
            var one = InTheWay(5f, 75f);
            car.Drive(0f, 0.1f, false);
            for (float t = 0f; t < 3f; t += Physical)
            {
                Run(car, Physical);
                if (car.Speed > Ram.From - 0.2f) break;
            }
            Assert.IsEmpty(one.Felt);
        }

        [Test]
        public void SomebodyLightHardlySlowsItAndWhatStandsLikeAWallStopsIt()
        {
            Floor();
            var car = Rolling(16f);
            InTheWay(12f, 40f);
            Run(car, 1.2f);
            Assert.That(car.Speed, Is.InRange(13f, 15.95f));
            Object.DestroyImmediate(car.gameObject);

            car = Rolling(16f);
            car.transform.position += Vector3.right * 30f;
            Physics.SyncTransforms();
            var giant = InTheWay(12f, 4000f, true, 30f);
            car.Drive(0f, 1f, false);
            Run(car, 3f);
            Assert.Less(car.transform.position.z, giant.transform.position.z, "it drove through it");
            Assert.GreaterOrEqual(giant.Felt.Count, 1);
        }

        /// <summary>Over the corner of the hood and off to the side, but never through the engine and the seats.</summary>
        static bool Inside(Car car, Vector3 middle)
        {
            Vector3 at = car.transform.InverseTransformPoint(middle);
            return Mathf.Abs(at.x) < 0.95f && at.z < 1.1f && at.z > -2.7f && at.y < 1.5f;
        }

        [Test]
        public void WhoeverIsHitIsThrownAsideAndTheCarNeverGoesThroughThem([Values(6f, 13f, 22f)] float speed, [Values(-0.5f, 0f, 0.5f)] float beside)
        {
            Floor();
            var car = Rolling(speed);
            var one = InTheWay(12f, 80f, false, beside);
            var road = one.GetComponent<InTheRoad>();
            float highest = 0f;
            for (float t = 0f; t < 18f / speed + 3f; t += Physical)
            {
                Run(car, Physical);
                road.Fly(Physical);
                highest = Mathf.Max(highest, one.transform.position.y);
                Assert.IsFalse(Inside(car, one.transform.position + Vector3.up * 0.6f), $"after {t:0.00} seconds they are at {car.transform.InverseTransformPoint(one.transform.position)} in the car");
            }
            Assert.AreEqual(1, one.Felt.Count);
            Assert.Greater(highest, 0.2f, "they were only pushed along");
            Assert.AreEqual(0f, one.transform.position.y, 0.03f, "they lie in the air");
            Assert.That(Vector3.Distance(new Vector3(beside, 0f, 12f), one.transform.position), Is.InRange(1.5f, 40f));
            Vector3 lies = one.transform.position;
            for (int i = 0; i < 50; i++) road.Fly(Physical);
            Assert.AreEqual(lies, one.transform.position, "they slide for ever");
        }

        [Test]
        public void NobodyIsThrownThroughAWall()
        {
            Floor();
            Wall(17f);
            var car = Rolling(16f);
            var one = InTheWay(12f, 80f);
            for (float t = 0f; t < 3f; t += Physical)
            {
                Run(car, Physical);
                one.GetComponent<InTheRoad>().Fly(Physical);
                Assert.Less(one.transform.position.z, 16.5f, "they are in the wall");
            }
        }

        // ---- the bicycle ----

        [Test]
        public void TheCarNeverGoesThroughTheBicycle([Values(9f, 14f, 20f)] float speed, [Values(-0.4f, 0f, 0.4f)] float beside)
        {
            Floor();
            var bike = NewBicycle(new Vector3(beside, 0.05f, 12f));
            var car = Rolling(speed);
            for (float t = 0f; t < 18f / speed + 1.5f; t += Physical)
            {
                Run(car, Physical);
                Vector3 middle = bike.transform.TransformPoint(new Vector3(0f, 0.5f, 0f));
                Assert.IsFalse(Inside(car, middle), $"after {t:0.00} seconds it is at {car.transform.InverseTransformPoint(middle)} in the car");
            }
        }

        [Test]
        public void ABicycleIsThrownAwayLiesThereAndCanBePickedUp()
        {
            Floor();
            var bike = NewBicycle(new Vector3(0.3f, 0.05f, 12f));
            Vector3 stood = bike.transform.position;
            var car = Rolling(13f);
            Run(car, 6f);
            Vector3 lies = bike.transform.position;
            Assert.Greater(Vector3.Distance(stood, lies), 4f, "it stood there like a rock");
            Assert.That(lies.y, Is.InRange(-0.1f, 0.6f));
            Assert.Less(bike.transform.up.y, 0.6f, "it stands");
            Assert.IsTrue(bike.CanBeTaken);
            Assert.Greater(car.Speed, 4f, "a bicycle stopped a car");
            bike.GetIn();
            for (int i = 0; i < 30; i++) bike.Step(1f / 60f);
            Assert.Greater(bike.transform.up.y, 0.9f, "she rides it lying down");
            Assert.That(bike.transform.position.y, Is.InRange(-0.1f, 0.3f));
        }

        // ---- the car itself ----

        [Test]
        public void ItIsDentedWhereItHitAndNowhereElse()
        {
            Floor();
            Wall(14f);
            var car = Rolling(15f, true);
            MeshFilter skin = car.GetComponentInChildren<MeshFilter>();
            Vector3[] was = skin.sharedMesh.vertices;
            Mesh shared = skin.sharedMesh;
            Run(car, 2f);
            Vector3[] now = skin.sharedMesh.vertices;
            float front = 0f, back = 0f;
            for (int i = 0; i < was.Length; i++)
            {
                float by = (was[i] - now[i]).magnitude;
                if (was[i].z > 2f) front = Mathf.Max(front, by);
                if (was[i].z < 0f) back = Mathf.Max(back, by);
            }
            Assert.That(front, Is.InRange(0.06f, Dents.Deepest + 0.001f));
            Assert.AreEqual(0f, back, 0.001f);
            Assert.AreEqual(was[0], shared.vertices[0], "every other car of its kind has been dented as well");
            car.Mend();
            Assert.AreEqual(was[was.Length - 1], skin.sharedMesh.vertices[was.Length - 1]);
        }

        /// <summary>A hood that is pressed together from the front stands up in the middle, and the roof does not.</summary>
        [Test]
        public void TheHoodBucklesWhenTheFrontIsPushedIn()
        {
            var it = new GameObject("Car");
            spawned.Add(it);
            var skin = Child(it, "Body", Vector3.zero).gameObject.AddComponent<MeshFilter>();
            var points = new List<Vector3>();
            for (float x = -0.9f; x <= 0.91f; x += 0.1f)
                for (float z = -1f; z <= 2.51f; z += 0.1f) points.Add(new Vector3(x, z > 1f ? 0.95f : 1.4f, z));
            skin.sharedMesh = new Mesh { vertices = points.ToArray(), normals = points.Select(p => Vector3.up).ToArray(), triangles = new[] { 0, 1, 40 } };
            var dents = it.AddComponent<Dents>();
            dents.Configure(skin);
            dents.Push(new Vector3(0f, 0.6f, 2.55f), Vector3.back, 0.3f, 0.75f);
            Vector3[] now = skin.sharedMesh.vertices;
            float hood = 0f, roof = 0f;
            for (int i = 0; i < now.Length; i++)
                if (points[i].z > 1f) hood = Mathf.Max(hood, now[i].y - points[i].y);
                else roof = Mathf.Max(roof, (now[i] - points[i]).magnitude);
            Assert.That(hood, Is.InRange(0.08f, 0.3f));
            Assert.AreEqual(0f, roof, 0.001f, "the roof is dented from the front");
            dents.Straighten();
            Assert.AreEqual(0f, Enumerable.Range(0, now.Length).Max(i => (skin.sharedMesh.vertices[i] - points[i]).magnitude), 0.0001f, "Pete cannot mend it");
        }

        [Test]
        public void AScratchCostsNothingAWallAtFullSpeedALot()
        {
            Floor();
            Wall(10f);
            var car = Rolling(2.5f);
            Run(car, 3f);
            Assert.AreEqual(1f, car.Health, 0.001f);
            Object.DestroyImmediate(car.gameObject);
            car = Rolling(20f);
            float jolt = 0f;
            car.Jolted += how => jolt = Mathf.Max(jolt, how);
            Run(car, 1.5f);
            Assert.That(car.Health, Is.InRange(0.3f, 0.75f));
            Assert.Greater(jolt, 12f, "nobody inside felt it");
        }

        /// <summary>It never leaves her stranded in the woods.</summary>
        [Test]
        public void AWreckStillLimpsHome()
        {
            Floor();
            var car = Rolling(0f);
            Run(car, 1f);
            car.Harm(5f);
            Assert.AreEqual(0f, car.Health);
            car.Drive(0f, 1f, false);
            Run(car, 14f);
            Assert.That(car.Speed, Is.InRange(5f, 13f));
        }

        // ---- helpers ----

        Dummy InTheWay(float z, float kilos, bool stands = false, float x = 0f)
        {
            var it = new GameObject("Somebody");
            it.SetActive(false);
            spawned.Add(it);
            it.transform.position = new Vector3(x, 0f, z);
            var one = it.AddComponent<Dummy>();
            one.stands = stands;
            it.AddComponent<InTheRoad>().Configure(kilos, 0.4f);
            it.SetActive(true);
            return one;
        }

        Car Rolling(float speed, bool withSkin = false)
        {
            var it = new GameObject("Car");
            it.SetActive(false);
            spawned.Add(it);
            it.transform.position = Vector3.up * 0.02f;
            var shell = it.AddComponent<BoxCollider>();
            shell.center = new Vector3(0f, 0.72f, -0.1f);
            shell.size = new Vector3(1.9f, 0.75f, 5.3f);
            var wheels = new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) }.Select((p, i) => Child(it, "Wheel " + i, new Vector3(p.Item1 * 0.84f, 0.345f, p.Item2 * 1.48f))).ToArray();
            if (withSkin)
            {
                var skin = Child(it, "Body", Vector3.zero).gameObject.AddComponent<MeshFilter>();
                skin.gameObject.AddComponent<MeshRenderer>();
                skin.sharedMesh = Skin();
                it.AddComponent<Dents>().Configure(skin);
            }
            var car = it.AddComponent<Car>();
            car.Configure(wheels, 0.345f, 1650f);
            car.Seats(Child(it, "Seat", new Vector3(-0.4f, 0.6f, 0f)), new[] { Child(it, "Left door", new Vector3(-1.55f, 0f, 0.3f)) });
            it.SetActive(true);
            car.GetIn();
            Physics.SyncTransforms();
            car.Body.linearVelocity = Vector3.forward * speed;
            return car;
        }

        /// <summary>The front, the back and the sides of a box, with points every ten centimetres.</summary>
        static Mesh Skin()
        {
            var points = new List<Vector3>();
            for (float x = -0.95f; x <= 0.951f; x += 0.1f)
                for (float y = 0.35f; y <= 1.101f; y += 0.1f)
                {
                    points.Add(new Vector3(x, y, 2.55f));
                    points.Add(new Vector3(x, y, -2.75f));
                }
            var mesh = new Mesh { vertices = points.ToArray(), normals = points.Select(p => p.z > 0f ? Vector3.forward : Vector3.back).ToArray() };
            mesh.triangles = new[] { 0, 2, 4 };
            return mesh;
        }

        Bicycle NewBicycle(Vector3 at)
        {
            var it = new GameObject("Bicycle");
            it.SetActive(false);
            spawned.Add(it);
            it.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 90f, 0f));
            var bike = it.AddComponent<Bicycle>();
            bike.Seats(Child(it, "Seat", new Vector3(0f, 0.9f, -0.3f)), new[] { Child(it, "Left", new Vector3(-0.7f, 0f, 0f)), Child(it, "Right", new Vector3(0.7f, 0f, 0f)) });
            it.SetActive(true);
            Physics.SyncTransforms();
            return bike;
        }

        void Run(Car car, float seconds)
        {
            var bikes = Object.FindObjectsByType<Bicycle>(FindObjectsSortMode.None);
            for (float t = 0f; t < seconds - 0.001f; t += Physical)
            {
                car.Step(Physical);
                foreach (var bike in bikes) bike.Lie(Physical);
                Physics.Simulate(Physical);
            }
        }

        static Transform Child(GameObject of, string name, Vector3 at)
        {
            var it = new GameObject(name).transform;
            it.SetParent(of.transform, false);
            it.localPosition = at;
            return it;
        }

        void Floor() => Box("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 600f));
        void Wall(float z) => Box("Wall", new Vector3(0f, 2f, z), new Vector3(12f, 4f, 1f));

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var it = new GameObject(name);
            spawned.Add(it);
            it.transform.position = centre;
            it.AddComponent<BoxCollider>().size = size;
            Physics.SyncTransforms();
        }
    }
}
