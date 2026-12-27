using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The real saloon, and whatever stands in its way in the real town.</summary>
    public class CrashesInTheStreetTests
    {
        PlayerMotor motor;
        Rider rider;
        Car car;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 50f;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            motor = Object.FindFirstObjectByType<PlayerMotor>();
            motor.GetComponent<PlayerInputReader>().enabled = false;
            Object.FindFirstObjectByType<Dog>().enabled = false;
            rider = motor.GetComponent<Rider>();
            car = (Car)Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None).First(v => v.name == "Saloon");
            yield return Wait(1.2f);
            motor.GetComponent<CharacterController>().enabled = false;
            motor.transform.position = car.Doors[0].position + Vector3.up * 0.2f;
            Physics.SyncTransforms();
            rider.Tick(0f);
            Assert.IsTrue(rider.GetInOrOut());
            yield return Wait(0.3f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.captureDeltaTime) yield return null;
        }

        /// <summary>On Water Street, looking north, already as fast as this.</summary>
        void Drive(float speed, Vector3 at) => Drive(speed, at, Vector3.forward);

        void Drive(float speed, Vector3 at, Vector3 along)
        {
            at.y = Floor(at) + 0.1f;
            car.transform.SetPositionAndRotation(at, Quaternion.LookRotation(along));
            car.Body.position = at;
            car.Body.rotation = Quaternion.LookRotation(along);
            Physics.SyncTransforms();
            car.Body.linearVelocity = along * speed;
            car.Body.angularVelocity = Vector3.zero;
        }

        static float Floor(Vector3 at) => Physics.RaycastAll(at + Vector3.up * 8f, Vector3.down, 20f, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore).Where(h => h.normal.y > 0.8f && h.collider.GetComponentInParent<Vehicle>() == null).Max(h => h.point.y);

        /// <summary>Forty metres of straight and level road where nobody lives.</summary>
        static (Vector3 at, Vector3 along) DarkRoad()
        {
            foreach (var road in Land.Roads)
                for (int i = 1; i < road.Points.Length - 1; i++)
                {
                    Vector3 at = road.Points[i], along = road.Points[i + 1] - road.Points[i - 1];
                    along.y = 0f;
                    along.Normalize();
                    if (Land.PlotsNear(at.x, at.z).Any() || Mathf.Abs(at.x) < 120f || Mathf.Abs(at.x) > 480f) continue; // and neither end of the world
                    bool straight = Enumerable.Range(0, 10).All(k =>
                    {
                        Vector3 there = at + along * (k * 4f);
                        return Land.RoadEdge(there.x, there.z) < -1.6f && Mathf.Abs(Land.Drawn(there.x, there.z) - Land.Drawn(at.x, at.z)) < 1.5f && Home.Of(there) == null;
                    });
                    if (!straight || Physics.CheckCapsule(at + Vector3.up * 1.6f, at + along * 40f + Vector3.up * 1.6f, 1f, ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore)) continue;
                    if (Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None).All(p => Vector3.Distance(p.transform.position, at) > 70f)) return (at, along);
                }
            throw new InvalidOperationException("every road bends");
        }

        /// <summary>It stands there and thinks of nothing.</summary>
        T InTheMiddle<T>(float z) where T : MonoBehaviour
        {
            T sample = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
            foreach (Transform up in sample.GetComponentsInParent<Transform>(true)) up.gameObject.SetActive(true);
            sample.enabled = false;
            Vector3 at = new Vector3(0f, 0f, z);
            at.y = Floor(at);
            sample.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f));
            Assert.IsNotNull(sample.GetComponent<InTheRoad>(), typeof(T).Name + ": a car goes right through it");
            return sample;
        }

        [UnityTest]
        public IEnumerator TheDrownedAndTheDogsDieUnderAFastCar()
        {
            var drowned = InTheMiddle<Drowned>(22f);
            int fell = 0;
            Bounty.Fell += Count;
            void Count(Quarry what, Vector3 at) => fell++;
            Drive(16f, new Vector3(0f, 0f, 6f));
            yield return Wait(1.6f);
            Assert.IsTrue(drowned.Dead);
            Assert.Greater(car.Speed, 9f, "it stopped the car");
            yield return Wait(1.2f);
            Assert.Greater(Vector3.Distance(drowned.transform.position, new Vector3(0f, drowned.transform.position.y, 22f)), 4f, "the car went right through it");
            Assert.AreEqual(Floor(drowned.transform.position), drowned.transform.position.y, 0.15f, "it lies in the air or in the ground");
            var (at, along) = DarkRoad();
            Drive(0f, at, along);
            yield return Wait(0.5f);
            var pack = Object.FindObjectsByType<Pack>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(p => p.GetComponentInParent<Hunt>(true) == null && p.transform.parent.gameObject.activeInHierarchy); // the hunt has packs of its own, asleep
            pack.gameObject.SetActive(true);
            pack.ComeFrom(at + along * 25f);
            yield return Wait(0.1f);
            var hound = Object.FindObjectsByType<Hound>(FindObjectsSortMode.None).First(h => h.Now != Hound.Mood.Away);
            Drive(14f, hound.transform.position - along * 7f, along); // the pack goes on thinking: without it they are gone
            yield return Wait(1.6f);
            Bounty.Fell -= Count;
            Assert.IsTrue(hound.Dead, $"the car went from {at} along {along} to {car.transform.position}, the dog is {hound.Now} at {hound.transform.position}");
            Assert.GreaterOrEqual(fell, 2, "no coins for it"); // or for several of them at once
        }

        [UnityTest]
        public IEnumerator TheStagIsHurtAndTheCarComesToAStop()
        {
            var stag = InTheMiddle<Stag>(24f);
            int hurt = 0;
            stag.Wounded += () => hurt++;
            Drive(10f, new Vector3(0f, 0f, 6f));
            yield return Wait(2f);
            Assert.AreEqual(1, hurt);
            Assert.AreEqual(Stag.Mood.Dazed, stag.State);
            Assert.Less(car.transform.position.z, 24f, "it drove through it");
            Assert.IsTrue(motor.GetComponent<Wounds>().Level <= 1);
        }

        [UnityTest]
        public IEnumerator TheLamplighterReelsAndTheEchoBreaks()
        {
            var lamplighter = InTheMiddle<Lamplighter>(22f);
            int before = lamplighter.Blows;
            Drive(13f, new Vector3(0f, 0f, 6f));
            yield return Wait(1.6f);
            Assert.Greater(lamplighter.Blows, before);
            lamplighter.gameObject.SetActive(false);
            var echo = Object.FindObjectsByType<Echo>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(e => e.GetComponentInParent<Hunt>(true) == null); // and not the one that is hunted
            echo.gameObject.SetActive(true);
            Vector3 at = new Vector3(0f, 0f, 6f), along = Vector3.forward;
            foreach (var one in Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None)) one.gameObject.SetActive(false); // it never comes among people
            Drive(0f, at);
            yield return Wait(0.5f);
            Assert.IsTrue(rider.GetInOrOut(), "in a car with its lights on she is safe from it");
            car.enabled = false;
            echo.ComesNow();
            for (int i = 0; i < 1500 && echo.Now == Echo.Mood.Away; i++) yield return null;
            Assert.AreNotEqual(Echo.Mood.Away, echo.Now, $"it does not come: awake {echo.isActiveAndEnabled}, she rides {rider.Riding}, at {motor.transform.position}");
            car.enabled = true;
            motor.GetComponent<CharacterController>().enabled = false;
            motor.transform.position = car.Doors[0].position + Vector3.up * 0.1f;
            Physics.SyncTransforms();
            rider.Tick(0f);
            Assert.IsTrue(rider.GetInOrOut());
            Vector3 there = at + along * 8f;
            echo.transform.position = new Vector3(there.x, Floor(there), there.z);
            int broke = 0;
            echo.Broke += way => broke++;
            Assert.AreNotEqual(Echo.Mood.Away, echo.Now, $"it does not come to {at} along {along}, where she stands at {motor.transform.position}");
            Drive(16f, at, along);
            yield return Wait(1.6f);
            Assert.AreEqual(1, broke);
        }

        [UnityTest]
        public IEnumerator SomebodyGrownIsThrownOverGetsUpAndRunsHome()
        {
            var lyle = Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None).First(p => p.CalledBy == "LYLE");
            lyle.transform.position = new Vector3(0f, Floor(new Vector3(0f, 0f, 30f)), 30f);
            string said = null;
            Townsperson.Said += Listen;
            void Listen(Townsperson who, string words) { if (who == lyle) said = words; }
            Drive(14f, new Vector3(0f, 0f, 26.2f)); // too close to jump
            yield return Wait(0.5f);
            Assert.IsTrue(lyle.Lies, "he stands there as if nothing had happened");
            yield return Wait(1f);
            Vector3 lies = lyle.transform.position;
            Assert.Greater(lies.z, 32f, "he was not thrown");
            Assert.AreEqual(Floor(lies), lies.y, 0.12f, "he lies in the air or in the ground");
            yield return Wait(7f);
            Townsperson.Said -= Listen;
            Assert.IsFalse(lyle.Lies, "he never gets up again");
            Assert.IsNotNull(said, "he has nothing to say to that");
            Assert.Greater(Vector3.Distance(lies, lyle.transform.position), 3f, "he stays in the road");
        }

        [UnityTest]
        public IEnumerator ChildrenAndTheDogCanNeverBeHit()
        {
            yield return null;
            Assert.IsNull(Object.FindFirstObjectByType<Dog>().GetComponent<InTheRoad>());
            Assert.IsNull(motor.GetComponent<InTheRoad>());
            foreach (var person in Object.FindObjectsByType<Townsperson>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool child = person.CalledBy == "GUS" || person.CalledBy == "MINA";
                Assert.AreEqual(child, person.IsChild, person.CalledBy);
                if (child) Assert.IsNull(person.GetComponent<InTheRoad>(), person.CalledBy);
            }
        }

        [UnityTest]
        public IEnumerator AThinTreeBreaksAndAThickOneDoesNot()
        {
            var forest = Object.FindFirstObjectByType<Forest>();
            foreach (bool thin in new[] { true, false })
            {
                Forest.Tree tree = default;
                Vector3 from = default;
                bool found = false;
                foreach (var one in forest.AllTrees)
                {
                    float wide = forest.KindOf(one).trunk * one.Size;
                    if (!forest.KindOf(one).name.StartsWith("Fir") || (thin ? wide > 0.1f : wide < 0.24f)) continue;
                    // Ten metres of open and level ground before it.
                    from = one.At + Vector3.back * 9f;
                    if (Mathf.Abs(Land.Drawn(from.x, from.z) - one.At.y) > 0.8f || Physics.CheckBox(one.At + new Vector3(0f, 1.6f, -5f), new Vector3(1.3f, 0.9f, 6f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    if (forest.AllTrees.Count(t => Mathf.Abs(t.At.x - one.At.x) < 2f && t.At.z > one.At.z - 14f && t.At.z < one.At.z + 5f) > 1) continue;
                    tree = one;
                    found = true;
                    break;
                }
                Assert.IsTrue(found, "no such tree stands by itself");
                int stood = forest.TreeCount;
                car.Mend();
                Drive(12f, from);
                yield return Wait(1.3f);
                bool gone = !forest.AllTrees.Any(t => (t.At - tree.At).sqrMagnitude < 0.01f);
                Assert.AreEqual(thin, gone, "at " + tree.At);
                if (thin)
                {
                    Assert.Greater(car.transform.position.z, tree.At.z, "it stopped the car");
                    Assert.AreEqual(stood - 1, forest.TreeCount);
                    var lying = Object.FindObjectsByType<FelledTree>(FindObjectsSortMode.None);
                    Assert.AreEqual(1, lying.Length);
                    yield return Wait(3f);
                    Assert.Less(lying[0].transform.up.y, 0.4f, "it stands in the air");
                }
                else Assert.Less(car.Health, 0.95f, "nothing happened to the car");
            }
        }

        [UnityTest]
        public IEnumerator EveryCarCanBeDentedSmokesWhenItIsBrokenAndIsMendedAtTheFillingStation()
        {
            foreach (var one in Object.FindObjectsByType<Car>(FindObjectsSortMode.None))
            {
                Assert.IsNotNull(one.GetComponent<Dents>(), one.name);
                var body = one.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Body");
                Mesh was = body.sharedMesh;
                Assert.IsTrue(was.isReadable, one.name + " keeps its shape whatever happens");
                Vector3 nose = one.transform.TransformPoint(new Vector3(0f, 0.6f, 2.6f));
                one.GetComponent<Dents>().Push(nose, -one.transform.forward, 0.2f, 0.75f);
                Assert.AreNotSame(was, body.sharedMesh);
                Assert.Greater(was.vertices.Zip(body.sharedMesh.vertices, (a, b) => (a - b).magnitude * body.transform.lossyScale.x).Max(), 0.08f, one.name);
            }
            car.Harm(0.8f);
            yield return Wait(1f);
            Assert.Greater(car.GetComponentInChildren<CarSmoke>().Thick, 0.3f);
            Transform shop = Object.FindFirstObjectByType<Workshop>().transform;
            Vector3 at = shop.position;
            Drive(0f, at);
            yield return Wait(6f);
            Assert.AreEqual(1f, car.Health, 0.001f);
            Assert.AreEqual(0f, car.GetComponentInChildren<CarSmoke>().Thick, 0.05f);
        }
    }
}
