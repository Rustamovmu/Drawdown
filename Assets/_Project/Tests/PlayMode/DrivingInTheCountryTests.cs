using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The real cars and the real bicycle, where they stand, with Wren in them.</summary>
    public class DrivingInTheCountryTests
    {
        PlayerMotor motor;
        Rider rider;
        Animator body;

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
            foreach (var guard in Object.FindObjectsByType<Guard>(FindObjectsInactive.Include, FindObjectsSortMode.None)) guard.gameObject.SetActive(false); // they walk about on these roads
            rider = motor.GetComponent<Rider>();
            body = motor.GetComponentInChildren<Animator>();
            Assert.IsNotNull(rider, "Wren cannot drive");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        static Vehicle Named(string name)
        {
            var one = Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None).FirstOrDefault(v => v.name == name);
            Assert.IsNotNull(one, "there is no " + name);
            return one;
        }

        [UnityTest]
        public IEnumerator TheyStandOnTheGroundAndBelongToPellLake()
        {
            var all = Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(all.OfType<Car>().Count(), 5);
            Assert.GreaterOrEqual(all.OfType<Bicycle>().Count(), 2);
            var before = all.ToDictionary(v => v, v => v.transform.position);
            yield return Wait(3f);
            foreach (var one in all)
            {
                Vector3 moved = one.transform.position - before[one];
                Assert.Less(new Vector2(moved.x, moved.z).magnitude, 0.25f, one.name + " rolled away or was pushed out of something");
                Assert.Less(Mathf.Abs(moved.y), 0.35f, one.name + " fell or was thrown up");
                Assert.Greater(one.transform.up.y, 0.95f, one.name + " does not stand upright");
                Assert.AreEqual(Town.PellLake, one.GetComponentInParent<BelongsTo>().town);
                CollectionAssert.Contains(one.GetComponentInParent<BelongsTo>().minds, one, one.name + " would fall through the other town");
                Assert.IsTrue(one.WayOut(out _), "nobody can get out of " + one.name);
                if (one is Car car)
                    foreach (var wheel in car.Wheels)
                    {
                        bool found = Physics.Raycast(wheel.position, Vector3.down, out RaycastHit road, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        Assert.IsTrue(found && Mathf.Abs(road.distance - car.WheelRadius) < 0.1f, $"{car.name}: {wheel.name} is {road.distance - car.WheelRadius:F2} m off the ground");
                    }
            }
        }

        /// <summary>Otherwise it backs half a metre into a wall, or something nobody can see stops it in front of one.</summary>
        [UnityTest]
        public IEnumerator ACarIsAsLongAsItLooks()
        {
            yield return null;
            foreach (var car in Object.FindObjectsByType<Car>(FindObjectsSortMode.None))
            {
                var seen = car.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "Body");
                float front = float.MinValue, back = float.MaxValue;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = seen.localBounds.center + Vector3.Scale(seen.localBounds.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1));
                    float z = car.transform.InverseTransformPoint(seen.transform.TransformPoint(corner)).z;
                    front = Mathf.Max(front, z);
                    back = Mathf.Min(back, z);
                }
                Assert.AreEqual(front, Touched(car, 1f), 0.05f, car.name + ", in front");
                Assert.AreEqual(back, Touched(car, -1f), 0.05f, car.name + ", behind");
            }
        }

        /// <summary>Where a wall in front of it (1) or behind it (-1) would touch it.</summary>
        static float Touched(Car car, float end)
        {
            var from = new Ray(car.transform.TransformPoint(new Vector3(0f, 0.7f, end * 6f)), car.transform.forward * -end);
            float nearest = float.MaxValue;
            foreach (var part in car.GetComponents<Collider>())
                if (part.Raycast(from, out RaycastHit hit, 6f)) nearest = Mathf.Min(nearest, hit.distance);
            return end * (6f - nearest);
        }

        [UnityTest]
        public IEnumerator EveryPartIsDrawnInItsOwnTown()
        {
            yield return null;
            foreach (var one in Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None))
                foreach (var part in one.GetComponentsInChildren<MeshRenderer>().Where(r => r.name != "Shade" && r.GetComponentsInParent<Transform>().All(t => t.name != "What keeps the lake out")))
                    foreach (var material in part.sharedMaterials)
                    {
                        if (!one.Floats) Assert.AreEqual("Drawdown/Lifelike", material.shader.name, one.name + ": " + part.name); // the boat is painted wood
                        Assert.AreEqual((float)Town.PellLake, material.GetFloat("_World"), one.name + ": " + part.name);
                    }
        }

        [UnityTest]
        public IEnumerator SheSitsBehindTheWheelWithHerHandsOnIt([Values("Saloon", "Estate", "Pickup", "Cruiser")] string name)
        {
            var car = (Car)Named(name);
            yield return Enter(car);
            yield return Wait(1.2f);
            Sits(car, name, 0.06f);
            Vector3 head = car.transform.InverseTransformPoint(Bone(HumanBodyBones.Head));
            float roof = name == "Pickup" ? 1.78f : 1.40f;
            Assert.Less(head.y + 0.17f, roof, "her head goes through the roof");
            Assert.Greater(head.y, 0.98f, "she cannot see over the wheel");
            Assert.That(head.z, Is.InRange(-0.25f, 0.45f), "she leans too far");
            car.Drive(1f, 0f, false);
            yield return Wait(0.8f);
            Sits(car, name + ", steering", 0.09f);
        }

        [UnityTest]
        public IEnumerator SheRidesWithHerHandsOnTheBarsAndHerFeetOnThePedals()
        {
            var bike = (Bicycle)Named("Wren's bicycle");
            yield return Enter(bike);
            bike.Drive(0f, 1f, false);
            for (int i = 0; i < 100; i++)
            {
                yield return null;
                if (i > 40) Sits(bike, "bicycle", 0.07f);
            }
            Assert.Greater(bike.Speed, 2f);
            Assert.Greater(bike.Cranked, 180f, "she does not pedal");
            Vector3 head = bike.transform.InverseTransformPoint(Bone(HumanBodyBones.Head));
            Assert.That(head.y, Is.InRange(1.3f, 1.65f));
        }

        void Sits(Vehicle vehicle, string where, float close)
        {
            Vector3 hips = vehicle.transform.InverseTransformPoint(Bone(HumanBodyBones.Hips)), seat = vehicle.transform.InverseTransformPoint(vehicle.Seat.position);
            Assert.That(hips.y - seat.y, Is.InRange(0.03f, 0.2f), where + ": her hips are not on the seat");
            Assert.Less(new Vector2(hips.x - seat.x, hips.z - seat.z).magnitude, 0.12f, where + ": she sits beside the seat");
            var parts = Object.FindFirstObjectByType<PlayerMotor>().GetComponentsInChildren<Transform>();
            var ends = new[] { parts.First(t => t.name == "Left palm").position, parts.First(t => t.name == "Palm").position, Bone(HumanBodyBones.LeftFoot), Bone(HumanBodyBones.RightFoot) };
            var called = new[] { "left palm", "right palm", "left foot", "right foot" };
            for (int i = 0; i < 4; i++)
            {
                float off = Vector3.Distance(ends[i], vehicle.Holds[i].position);
                Assert.Less(off, i < 2 ? close - 0.02f : close + 0.04f, $"{where}: her {called[i]} is {off:F2} m from where it belongs");
            }
        }

        Vector3 Bone(HumanBodyBones bone) => body.GetBoneTransform(bone).position;

        [UnityTest]
        public IEnumerator SheTakesTheSaloonDownTheStreet()
        {
            var car = (Car)Named("Saloon");
            yield return Enter(car);
            Vector3 from = car.transform.position;
            car.Drive(0f, 1f, false);
            yield return Wait(4f);
            Assert.Greater(Vector3.Distance(from, car.transform.position), 14f, "it got stuck");
            Assert.Less(Vector3.Distance(motor.transform.position, car.Seat.position), 0.1f);
            Assert.AreEqual(car.CameraDistance, Object.FindFirstObjectByType<CinemachineOrbitalFollow>().Radius, 0.3f, "the camera does not step back");
        }

        [UnityTest]
        public IEnumerator FromBehindAllOfACarIsInThePicture([Values("Saloon", "Estate", "Pickup")] string name)
        {
            var car = Named(name);
            yield return Enter(car);
            yield return Wait(3f);
            Camera view = Camera.main;
            Assert.AreEqual(0f, Mathf.DeltaAngle(view.transform.eulerAngles.y, car.transform.eulerAngles.y), 12f, "it is not seen from behind");
            foreach (var shell in car.GetComponents<Collider>())
                for (int i = 0; i < 8; i++)
                {
                    Bounds size = shell is BoxCollider box ? new Bounds(box.center, box.size) : ((MeshCollider)shell).sharedMesh.bounds;
                    var corner = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f);
                    Vector3 at = view.WorldToViewportPoint(shell.transform.TransformPoint(size.center + Vector3.Scale(size.size, corner)));
                    Assert.Greater(at.z, 0f, "the camera is inside it");
                    Assert.That(at.y, Is.InRange(0.04f, 0.96f), $"{name} is cut off at the edge of the screen");
                }
        }

        /// <summary>With a pole just behind it the camera comes so close that half of the car is out of the picture.</summary>
        [UnityTest]
        public IEnumerator NothingStandsWhereTheCameraWantsToBeBehindACar()
        {
            yield return null;
            var cars = Object.FindObjectsByType<Car>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(cars.Length, 12);
            var faults = new System.Collections.Generic.List<string>();
            foreach (var car in cars)
                foreach (var hit in Physics.SphereCastAll(car.Seat.position + Vector3.up, 0.4f, Quaternion.Euler(14f, car.transform.eulerAngles.y, 0f) * Vector3.back, car.CameraDistance, ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(car.transform)) faults.Add($"{car.name}: {hit.collider.name}, {hit.distance:0.0} m behind it");
            Assert.IsEmpty(faults, string.Join("\n", faults));
        }

        // ---- what she runs into ----

        [UnityTest]
        public IEnumerator WhatIsThinGivesWayAndWhatIsNotDoesNot()
        {
            yield return null;
            WakeAll();
            var all = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (string name in new[] { "ParkingMeter", "NewsBox", "TrashCan", "TownLamp", "Mailbox", "SignBend", "SignTown", "SignFair", "SignCamp", "SignHospital", "SignStop", "SignDamRoad" })
            {
                var these = all.Where(c => c.name == name).ToArray();
                Assert.IsNotEmpty(these, name);
                foreach (var one in these)
                {
                    Assert.IsNotNull(one.GetComponent<GivesWay>(), $"{name} at {one.transform.position} stops a car");
                    Assert.IsTrue(!(one is MeshCollider mesh) || mesh.convex, name + " cannot fall");
                }
            }
            foreach (string name in new[] { "PowerPole", "PhoneBox", "Hydrant", "GuardRail", "Bench", "WelcomeSign" })
                Assert.IsEmpty(all.Where(c => c.name == name && c.GetComponentInParent<GivesWay>(true) != null), name + " flies away");
        }

        [UnityTest]
        public IEnumerator SheDrivesOnThroughWhatIsThin([Values("ParkingMeter", "Mailbox", "SignBend", "TownLamp", "NewsBox")] string name)
        {
            WakeAll();
            var car = (Car)Named("Saloon");
            yield return Enter(car);
            var thin = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == name).Select(r => r.GetComponentInParent<Collider>()).Where(c => c != null)
                .OrderByDescending(c => name == "NewsBox" ? -c.transform.position.x : c.transform.position.x).First().transform; // one with room in front of it
            // A sign looks at whoever drives past it, everything else looks at the road.
            Vector3 along = name == "SignBend" ? -thin.forward : thin.right, foot = thin.position;
            foreach (var other in Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None)) if (other != car && Vector3.Distance(other.transform.position, foot) < 25f) other.gameObject.SetActive(false);
            AudioClip heard = null;
            string label = null;
            car.Crashed += (clip, how) => heard = clip;
            Action<WorldSound> ears = sound => { if (sound.Cue != null && sound.Cue.name == "Knock") label = sound.Cue.label; };
            WorldSound.Made += ears;
            Put(car, foot - along * 12f + (name == "NewsBox" ? thin.forward * 0.9f : Vector3.zero), along, 11f); // that one stands in front of a shop
            float slowest = float.MaxValue;
            car.Drive(0f, 1f, false);
            for (float t = 0f; t < 1.6f; t += Time.captureDeltaTime)
            {
                yield return null;
                slowest = Mathf.Min(slowest, car.Speed);
            }
            WorldSound.Made -= ears;
            Assert.IsTrue(thin.GetComponent<GivesWay>() is GivesWay it && it.Down, name + " still stands");
            Assert.Greater(slowest, 7.5f, name + " holds her up");
            Assert.IsNotNull(heard, "nobody hears it");
            StringAssert.StartsWith("KnockTake", heard.name);
            Assert.AreEqual("CLANG", label, "the recorder does not know what to call it");
            car.Drive(0f, -1f, false);
            yield return Wait(6f);
            if (name != "NewsBox") Assert.Less(Mathf.Abs(thin.up.y), 0.75f, name + " stands up again"); // a box may land on its feet, or lean on the shop
            else Assert.Greater(Vector3.Distance(thin.position, foot), 1f, name + " is still where it was");
            Assert.Less(Mathf.Abs(thin.position.y - foot.y), 2.5f, name + " hangs in the air or has fallen through the ground");
            if (name == "TownLamp") Assert.IsFalse(thin.Find("Bulb").gameObject.activeInHierarchy, "it still burns");
        }

        /// <summary>All of it, everywhere in town, from both sides: nothing hangs in the air, nothing sinks into the grass, no post stands up again.</summary>
        [UnityTest]
        public IEnumerator WhateverIsKnockedOverLiesOnTheGround([Values(5f, 12f, 20f)] float speed, [Values(1f, -1f)] float way)
        {
            WakeAll();
            foreach (var it in Object.FindObjectsByType<Lamplighter>(FindObjectsSortMode.None)) it.gameObject.SetActive(false);
            yield return null;
            var was = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            var thin = Object.FindObjectsByType<GivesWay>(FindObjectsSortMode.None).OrderBy(g => g.name).ThenBy(g => g.transform.position.z).ToArray();
            Assert.Greater(thin.Length, 45);
            for (int i = 0; i < thin.Length; i++)
            {
                Vector3 along = (thin[i].name.StartsWith("Sign") ? -thin[i].transform.forward : thin[i].transform.right) * way; // the way a car comes along
                Assert.IsTrue(thin[i].Fall((along + Vector3.Cross(Vector3.up, along) * (i % 2 == 0 ? 0.2f : -0.2f)) * speed));
            }
            for (float t = 0f; t < 9f; t += 1f / 50f)
            {
                foreach (var one in thin) one.Step(1f / 50f);
                Physics.Simulate(1f / 50f);
            }
            Physics.SyncTransforms();
            Physics.simulationMode = was;
            var wrong = new List<string>();
            foreach (var one in thin)
            {
                Collider its = one.GetComponentInChildren<Collider>();
                Bounds all = its.bounds;
                string on = string.Join(", ", Physics.OverlapBox(all.center, all.extents + Vector3.one * 0.05f, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore).Where(c => c != its).Select(c => c.name));
                float ground = Land.Drawn(all.center.x, all.center.z);
                string where = $"{one.name} at {all.center.x:0.0}, {all.center.z:0.0}, from {all.min.y - ground:0.00} to {all.max.y - ground:0.00} m, with [{on}],";
                if (all.max.y - ground < -0.02f) wrong.Add(where + " is under the ground");
                if (on == "") wrong.Add(where + " hangs in the air");
                if (one.name != "TrashCan" && one.name != "NewsBox" && all.max.y - ground > 2.2f) wrong.Add(where + " stands"); // those may land on their feet, and a lamp may lie on a hydrant
                if (!one.GetComponent<Rigidbody>().isKinematic) wrong.Add(where + " never lies still");
            }
            Assert.IsEmpty(string.Join("\n", wrong));
        }

        [UnityTest]
        public IEnumerator APoleStopsHerAndEverybodyHearsIt()
        {
            WakeAll();
            var car = (Car)Named("Saloon");
            yield return Enter(car);
            var pole = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "PowerPole").OrderBy(r => Vector3.Distance(r.transform.position, new Vector3(51f, 0f, -41f))).First().transform; // always the same one, beside the County road
            Vector3 along = Vector3.Cross(Vector3.up, pole.right).normalized;
            if (Physics.Raycast(pole.position - along * 12f + Vector3.up, along, 10.5f)) along = -along;
            AudioClip heard = null;
            float hard = 0f, carries = 0f;
            car.Crashed += (clip, how) => (heard, hard) = (clip, Mathf.Max(hard, how));
            Action<WorldSound> ears = sound => { if (sound.Cue != null && sound.Cue.label == "CRASH") carries = Mathf.Max(carries, sound.Carry); };
            WorldSound.Made += ears;
            Put(car, pole.position - along * 10f, along, 12f);
            car.Drive(0f, 1f, false);
            yield return Wait(1.5f);
            WorldSound.Made -= ears;
            Assert.Less(car.Speed, 4f, "it is made of paper");
            Assert.Greater(hard, 0.8f);
            Assert.IsNotNull(heard);
            StringAssert.StartsWith("CrashTake", heard.name);
            Assert.Greater(carries, 45f, "the monsters do not hear it");
            foreach (var one in Object.FindObjectsByType<Car>(FindObjectsSortMode.None))
                Assert.IsTrue(one.GetComponentsInChildren<AudioSource>().Any(a => a.name == "Scrape" && a.clip != null && a.loop), one.name + " makes no noise along a wall");
        }

        /// <summary>The careless ones ended up behind it, or stopped dead at every joint of it.</summary>
        [UnityTest]
        public IEnumerator TheGuardRailLeadsHerAlongAllOfIt([Values(1.5f, 5.5f)] float beside, [Values(7f, 20f)] float careless)
        {
            WakeAll();
            var car = (Car)Named("Saloon");
            yield return Enter(car);
            var road = Land.Roads.First(r => r.Name == "Dam road");
            int start = Enumerable.Range(1, road.Points.Length - 1).OrderBy(i => Mathf.Abs(road.Points[i].z - 14f)).First();
            Vector3 along = Flat(road.Points[start] - road.Points[start - 1]);
            Put(car, road.Points[start] + LeftOf(along) * beside, along, 11f);
            float slowest = float.MaxValue, loudest = 0f, off = 0f;
            bool touched = false;
            car.Crashed += (clip, how) =>
            {
                if (touched) loudest = Mathf.Max(loudest, how);
                touched = true;
            };
            for (float t = 0f; t < 14f && car.transform.position.z < 96f; t += Time.captureDeltaTime)
            {
                int near = Enumerable.Range(1, road.Points.Length - 1).OrderBy(i => (road.Points[i] - car.transform.position).sqrMagnitude).First();
                along = Flat(road.Points[near] - road.Points[near - 1]);
                off = Vector3.Dot(car.transform.position - road.Points[near], LeftOf(along));
                // As if somebody looked at the lake: always a little to the left of where the road goes.
                float astray = Vector3.SignedAngle(Quaternion.Euler(0f, car.transform.position.z > 30f ? -careless : 0f, 0f) * along, car.transform.forward, Vector3.up);
                car.Drive(Mathf.Clamp(-astray / 18f, -1f, 1f), car.Speed < 11f ? 1f : 0f, false);
                yield return null;
                slowest = Mathf.Min(slowest, car.Speed);
                Assert.Less(off, 8f, $"she is behind it at {car.transform.position}");
            }
            Assert.GreaterOrEqual(car.transform.position.z, 96f, $"she stands at {car.transform.position}");
            Assert.IsTrue(touched || car.Scraping > 0f, "she never came near it");
            Assert.Less(off, 3f, "she is behind it");
            Assert.Greater(slowest, 6.5f, "something holds her");
            Assert.Less(loudest, 0.45f, "every joint is a crash");
        }

        /// <summary>How far her bumper is from a joint when the clock ticks is a matter of centimetres, and it should not matter.</summary>
        [UnityTest]
        public IEnumerator NoJointOfTheGuardRailHoldsHer([Values(5.46f, 5.48f)] float beside)
        {
            WakeAll();
            var car = (Car)Named("Saloon");
            yield return Enter(car);
            var road = Land.Roads.First(r => r.Name == "Dam road");
            int start = Enumerable.Range(1, road.Points.Length - 1).OrderBy(i => Mathf.Abs(road.Points[i].z - 14f)).First();
            for (float later = 0f; later < 0.22f; later += 0.02f) // at this pace that is as far as she comes from one step to the next
            {
                Vector3 along = Flat(road.Points[start] - road.Points[start - 1]);
                Put(car, road.Points[start] + LeftOf(along) * beside + along * later, along, 11f);
                yield return null;
                float slowest = float.MaxValue;
                for (float t = 0f; t < 4f && car.transform.position.z < 31f; t += Time.captureDeltaTime)
                {
                    int near = Enumerable.Range(1, road.Points.Length - 1).OrderBy(i => (road.Points[i] - car.transform.position).sqrMagnitude).First();
                    float astray = Vector3.SignedAngle(Flat(road.Points[near] - road.Points[near - 1]), car.transform.forward, Vector3.up);
                    car.Drive(Mathf.Clamp(-astray / 18f, -1f, 1f), car.Speed < 11f ? 1f : 0f, false);
                    yield return null;
                    slowest = Mathf.Min(slowest, car.Speed);
                }
                Assert.Less(slowest, 10.7f, "she never came near it");
                Assert.Greater(slowest, 7.5f, $"begun {later * 100f:0} centimetres further on, she is held at {car.transform.position}");
            }
        }

        [UnityTest]
        public IEnumerator TheGuardRailIsThereFromBothSides()
        {
            yield return null;
            WakeAll();
            foreach (var rail in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "GuardRail"))
                foreach (float side in new[] { -1f, 1f })
                    foreach (float along in new[] { -1.6f, 0f, 1.6f })
                    {
                        Vector3 at = rail.transform.TransformPoint(new Vector3(along, 0.5f, 0f)), from = at + rail.transform.forward * (side * 1.5f);
                        Assert.IsTrue(Physics.Raycast(from, at - from, out RaycastHit hit, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), $"one walks through it at {at}");
                        Assert.That(hit.distance, Is.InRange(1.2f, 1.6f), $"it is not where one sees it, at {at}: {hit.collider.name}");
                    }
        }

        static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z).normalized;
        static Vector3 LeftOf(Vector3 along) => new Vector3(-along.z, 0f, along.x);

        /// <summary>Nothing sleeps because it is far away.</summary>
        static void WakeAll()
        {
            var pieces = Object.FindFirstObjectByType<Pieces>(FindObjectsInactive.Include);
            if (pieces != null) pieces.enabled = false;
            foreach (var one in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (one.name == "Main Street" || one.name == "Out of town") one.gameObject.SetActive(true);
            Physics.SyncTransforms();
        }

        /// <summary>Under way already, on the ground there.</summary>
        static void Put(Car car, Vector3 at, Vector3 along, float speed)
        {
            at.y += 6f;
            foreach (var hit in Physics.RaycastAll(at, Vector3.down, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (hit.normal.y > 0.8f && hit.transform.root != car.transform.root || hit.collider.name == "Ground" || hit.collider.name.EndsWith("road"))
                {
                    at.y = hit.point.y + 0.12f;
                    break;
                }
            car.transform.SetPositionAndRotation(at, Quaternion.LookRotation(along));
            car.Body.position = at;
            car.Body.rotation = car.transform.rotation;
            Physics.SyncTransforms();
            car.Body.linearVelocity = along * speed;
            car.Body.angularVelocity = Vector3.zero;
        }

        [UnityTest]
        public IEnumerator TheRecorderRidesBesideHerAndStillWorks()
        {
            var car = Named("Saloon");
            var carrier = motor.GetComponent<RecorderCarrier>();
            yield return Enter(car);
            yield return Wait(0.5f);
            Assert.IsTrue(carrier.Stowed);
            Assert.IsTrue(carrier.WithinReach, "she cannot reach it");
            Assert.Less(Vector3.Distance(carrier.Recorder.transform.position, car.Shelf.position), 0.05f);
            Assert.IsTrue(rider.GetInOrOut());
            yield return Wait(1.2f);
            Assert.IsTrue(carrier.Holding, "she forgot it in the car");
            Assert.AreEqual(3.4f, Object.FindFirstObjectByType<CinemachineOrbitalFollow>().Radius, 0.4f);
        }

        [UnityTest]
        public IEnumerator WhenTheOtherTownComesSheStandsOnTheRoad()
        {
            var car = Named("Saloon");
            yield return Enter(car);
            Object.FindFirstObjectByType<Crossing>().SnapTo(Town.LowTown);
            yield return Wait(0.3f);
            Assert.IsNull(rider.Riding);
            Assert.IsNull(motor.transform.parent);
            Assert.IsTrue(motor.GetComponent<CharacterController>().enabled);
            Assert.IsFalse(car.GetComponentInChildren<MeshRenderer>().enabled);
            Object.FindFirstObjectByType<Crossing>().SnapTo(Town.PellLake);
            yield return Wait(2f);
            Assert.IsTrue(car.isActiveAndEnabled);
            Assert.Greater(car.transform.up.y, 0.95f, "it did not wait where she left it");
        }

        [UnityTest]
        public IEnumerator TheScreenSaysWhichKeyGetsHerIn()
        {
            var hint = Object.FindFirstObjectByType<RideHud>();
            Assert.IsNotNull(hint);
            yield return Wait(0.3f);
            Assert.AreEqual("", hint.Words);
            var car = Named("Saloon");
            Beside(car);
            yield return Wait(0.2f);
            StringAssert.Contains("GET IN", hint.Words);
            rider.GetInOrOut();
            yield return Wait(0.2f);
            StringAssert.Contains("GET OUT", hint.Words);
        }

        IEnumerator Enter(Vehicle vehicle)
        {
            yield return Wait(1.2f);
            Beside(vehicle);
            rider.Tick(0f);
            Assert.AreSame(vehicle, rider.Near, "she cannot reach " + vehicle.name);
            Assert.IsTrue(rider.GetInOrOut());
            yield return Wait(0.4f);
        }

        void Beside(Vehicle vehicle)
        {
            var it = motor.GetComponent<CharacterController>();
            it.enabled = false;
            motor.transform.position = vehicle.Doors[0].position + Vector3.up * 0.2f;
            motor.Rest();
            it.enabled = true;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.captureDeltaTime) yield return null;
        }
    }
}
