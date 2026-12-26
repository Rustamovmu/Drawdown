using System;
using System.Collections;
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
            foreach (var shell in car.GetComponentsInChildren<BoxCollider>())
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f);
                    Vector3 at = view.WorldToViewportPoint(shell.transform.TransformPoint(shell.center + Vector3.Scale(shell.size, corner)));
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
