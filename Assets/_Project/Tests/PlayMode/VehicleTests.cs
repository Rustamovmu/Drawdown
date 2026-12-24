using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>A car, a bicycle and whoever rides them, on a bare floor.</summary>
    public class VehicleTests
    {
        const float Step = 1f / 60f, Physical = 1f / 50f;
        readonly List<GameObject> spawned = new List<GameObject>();
        SimulationMode before;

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

        // ---- car ----

        [Test]
        public void ACarSettlesOnItsWheels()
        {
            Floor();
            var car = NewCar(0.4f);
            Run(car, 2.5f);
            Assert.Greater(car.transform.up.y, 0.999f, "it does not stand level");
            foreach (var wheel in car.Wheels) Assert.AreEqual(car.WheelRadius, wheel.position.y, 0.03f, wheel.name + " is not on the ground");
            Assert.Less(car.Body.linearVelocity.magnitude, 0.02f, "it never comes to rest");
        }

        [Test]
        public void AParkedCarStaysWhereItIsOnAHill()
        {
            Floor(8f);
            var car = NewCar(0.4f);
            Run(car, 2f);
            Vector3 at = car.transform.position;
            Run(car, 6f);
            Assert.Less(Vector3.Distance(at, car.transform.position), 0.03f);
        }

        [Test]
        public void ItPullsAwayAndDoesNotGoFasterThanAnOldCarShould()
        {
            Floor();
            var car = Manned(0.4f);
            car.Drive(0f, 1f, false);
            Run(car, 4f);
            Assert.That(car.Speed, Is.InRange(8f, 18f), "after four seconds");
            Assert.Greater(car.transform.position.z, 12f, "it drives where it looks");
            Run(car, 22f);
            Assert.That(car.Speed, Is.InRange(20f, 30f), "its top speed");
        }

        [Test]
        public void ItStopsAndThenBacksUp()
        {
            Floor();
            var car = Manned(0.4f);
            car.Drive(0f, 1f, false);
            while (car.Speed < 15f) Run(car, 0.1f);
            float from = car.transform.position.z;
            car.Drive(0f, -1f, false);
            float seconds = 0f;
            while (car.Speed > 0.1f && seconds < 8f) { Run(car, Physical); seconds += Physical; }
            Assert.That(car.transform.position.z - from, Is.InRange(9f, 26f), "how far it takes to stop from 54 km/h");
            Run(car, 3f);
            Assert.Less(car.Speed, -1.5f, "it does not back up");
            Assert.Greater(car.Speed, -8f, "it backs up like a racing car");
        }

        [Test]
        public void ItTurnsTheWayOneSteersAndNeverRollsOver([Values(-1f, 1f)] float way)
        {
            Floor();
            var car = Manned(0.4f);
            car.Drive(0f, 1f, false);
            Run(car, 5f);
            float yaw = car.transform.eulerAngles.y, lowest = 1f;
            car.Drive(way, 1f, false);
            for (float t = 0f; t < 6f; t += Physical)
            {
                Run(car, Physical);
                lowest = Mathf.Min(lowest, car.transform.up.y);
                if (t < 1f) Assert.GreaterOrEqual(Mathf.DeltaAngle(yaw, car.transform.eulerAngles.y) * way, -0.5f);
            }
            Assert.Greater(lowest, 0.95f, "it tipped over");
            Assert.Greater(Mathf.Abs(car.Speed), 5f, "steering stopped it dead");
        }

        [Test]
        public void ItDoesNotSlideSidewaysLikeOnIce()
        {
            Floor();
            var car = Manned(0.4f);
            car.Drive(0f, 1f, false);
            Run(car, 3f);
            car.Drive(0.5f, 0.3f, false);
            Run(car, 2f);
            Vector3 v = car.Body.linearVelocity;
            Assert.Less(Vector3.Angle(car.transform.forward, v), 9f, "it is drifting");
        }

        [Test]
        public void ItsWheelsRollAndTheFrontOnesTurn()
        {
            Floor();
            var car = Manned(0.4f);
            Run(car, 1f);
            Quaternion rest = car.Wheels[2].localRotation, straight = car.Wheels[0].localRotation;
            car.Drive(1f, 0f, false);
            Run(car, 1f);
            Assert.Greater(Quaternion.Angle(straight, car.Wheels[0].localRotation), 20f, "the front wheels do not turn");
            Assert.Less(Quaternion.Angle(rest, car.Wheels[2].localRotation), 3f, "the back wheels turned as well, or it crept away");
            car.Drive(0f, 1f, false);
            float turned = 0f;
            Quaternion last = car.Wheels[2].localRotation;
            float from = car.transform.position.z;
            for (int i = 0; i < 60; i++)
            {
                Run(car, Physical);
                turned += Quaternion.Angle(last, car.Wheels[2].localRotation);
                last = car.Wheels[2].localRotation;
            }
            Assert.AreEqual((car.transform.position.z - from) / car.WheelRadius * Mathf.Rad2Deg, turned, 40f, "the wheels slip over the road");
        }

        [Test]
        public void AnEngineIsLoudAndASilentCarIsNot()
        {
            Floor();
            var car = NewCar(0.4f);
            Run(car, 1f);
            Assert.AreEqual(0f, car.NoiseRadius);
            car.GetIn();
            Run(car, 1f);
            float idle = car.NoiseRadius;
            Assert.Greater(idle, 8f);
            car.Drive(0f, 1f, false);
            Run(car, 2f);
            Assert.Greater(car.NoiseRadius, idle * 2f);
            var heard = new List<WorldSound>();
            WorldSound.Made += heard.Add;
            Run(car, 2f);
            WorldSound.Made -= heard.Add;
            Assert.That(heard.Count, Is.InRange(2, 8), "the world does not hear the engine");
            car.GetOut();
            Run(car, 0.1f);
            Assert.AreEqual(0f, car.NoiseRadius, "the engine still runs");
        }

        [Test]
        public void ACarLeftRollingComesToRest()
        {
            Floor();
            var car = Manned(0.4f);
            car.Drive(0f, 1f, false);
            Run(car, 2f);
            car.GetOut();
            Run(car, 6f);
            Assert.Less(Mathf.Abs(car.Speed), 0.05f);
        }

        // ---- bicycle ----

        [Test]
        public void ABicycleGoesFasterThanSheRunsAndAlmostSilently()
        {
            Floor();
            var bike = NewBicycle();
            bike.GetIn();
            bike.Drive(0f, 1f, false);
            Pedal(bike, 5f);
            Assert.That(bike.Speed, Is.InRange(5.2f, 7.5f), "an easy pace");
            Assert.Less(bike.NoiseRadius, NoiseModel.Radius(5f, Stance.Standing, Surface.Road) * 0.6f, "it is as loud as running");
            bike.Drive(0f, 1f, true);
            Pedal(bike, 5f);
            Assert.That(bike.Speed, Is.InRange(7.8f, 10.5f), "as hard as she can");
        }

        [Test]
        public void ItLeansIntoABend([Values(-1f, 1f)] float way)
        {
            Floor();
            var bike = NewBicycle();
            bike.GetIn();
            bike.Drive(0f, 1f, false);
            Pedal(bike, 3f);
            bike.Drive(way * 0.6f, 1f, false);
            float yaw = bike.transform.eulerAngles.y;
            Pedal(bike, 0.6f);
            Assert.Greater(Mathf.DeltaAngle(yaw, bike.transform.eulerAngles.y) * way, 5f, "it does not turn");
            Vector3 right = Vector3.Cross(Vector3.up, bike.transform.forward);
            Assert.That(Vector3.Dot(bike.transform.up, right) * way, Is.InRange(0.06f, 0.6f), "it does not lean to the inside");
        }

        [Test]
        public void HillsAreHardWork()
        {
            Floor(-7f);
            var up = NewBicycle();
            up.GetIn();
            up.Drive(0f, 1f, false);
            Pedal(up, 6f);
            Assert.That(up.Speed, Is.InRange(2f, 5.2f), "uphill");
            Assert.Greater(up.transform.position.y, 1f);
            Assert.Greater(up.transform.forward.y, 0.08f, "it does not follow the slope");
        }

        [Test]
        public void AWallStopsABicycle()
        {
            Floor();
            Box("Wall", new Vector3(0f, 1.5f, 12f), new Vector3(8f, 3f, 0.5f));
            var bike = NewBicycle();
            bike.GetIn();
            bike.Drive(0f, 1f, true);
            Pedal(bike, 5f);
            Assert.Less(bike.transform.position.z, 11.5f);
            Assert.Less(Mathf.Abs(bike.Speed), 1f, "its wheels go on turning against the wall");
        }

        [Test]
        public void ItStopsWhenOneBrakesAndCreepsBackwards()
        {
            Floor();
            var bike = NewBicycle();
            bike.GetIn();
            bike.Drive(0f, 1f, false);
            Pedal(bike, 4f);
            float from = bike.transform.position.z;
            bike.Drive(0f, -1f, false);
            Pedal(bike, 1.6f);
            Assert.Less(bike.transform.position.z - from, 7f);
            Pedal(bike, 2f);
            Assert.That(bike.Speed, Is.InRange(-1.5f, -0.3f));
        }

        // ---- getting in and out ----

        [Test]
        public void SheCanOnlyGetIntoWhatIsBesideHer()
        {
            Floor();
            var car = NewCar(0.4f);
            Run(car, 1f);
            var rider = NewRider(new Vector3(-6f, 0.05f, 0f));
            rider.Tick(Step);
            Assert.IsNull(rider.Near);
            Assert.IsFalse(rider.GetInOrOut());
            Put(rider, new Vector3(-1.7f, 0.05f, 0.4f));
            rider.Tick(Step);
            Assert.AreSame(car, rider.Near);
            Assert.IsTrue(rider.GetInOrOut());
            Assert.AreSame(car, rider.Riding);
            Assert.IsTrue(car.Occupied);
        }

        [Test]
        public void SheGoesWhereTheCarGoesAndStepsOutBesideIt()
        {
            Floor();
            var car = NewCar(0.4f);
            Run(car, 1f);
            var rider = NewRider(new Vector3(-1.7f, 0.05f, 0.4f));
            rider.Tick(Step);
            rider.GetInOrOut();
            car.Drive(0f, 1f, false);
            Run(car, 3f);
            rider.Tick(Step);
            Assert.Less(Vector3.Distance(rider.transform.position, car.Seat.position), 0.05f, "she was left behind");
            car.Drive(0f, -1f, false);
            while (car.Speed > 0.5f) Run(car, Physical);
            Assert.IsTrue(rider.GetInOrOut());
            Assert.IsNull(rider.Riding);
            Assert.IsNull(rider.transform.parent);
            Vector3 beside = car.transform.InverseTransformPoint(rider.transform.position);
            Assert.That(-beside.x, Is.InRange(1.1f, 2.4f), "she gets out on the driver's side");
            Assert.AreEqual(0f, rider.transform.position.y, 0.1f);
            Assert.AreEqual(1f, rider.transform.up.y, 0.001f, "she stands crooked");
            Assert.IsTrue(rider.GetComponent<CharacterController>().enabled);
        }

        [Test]
        public void GettingOutFurtherDownTheHillIsNotAFall()
        {
            Floor();
            GameObject hill = Box("Hill", new Vector3(0f, 3f, 0f), new Vector3(12f, 6f, 14f));
            var car = NewCar(6.4f);
            Run(car, 1f);
            var rider = NewRider(new Vector3(-1.7f, 6.05f, 0.4f));
            var motor = rider.GetComponent<PlayerMotor>();
            float fell = 0f;
            motor.Landed += metres => fell = Mathf.Max(fell, metres);
            rider.Tick(Step);
            Assert.IsTrue(rider.GetInOrOut());
            Object.DestroyImmediate(hill); // and there she goes, six metres down, sitting comfortably
            Run(car, 4f);
            Assert.Less(rider.transform.position.y, 2f);
            Assert.IsTrue(rider.GetInOrOut());
            for (int i = 0; i < 60; i++) motor.Tick(Vector2.zero, false, false, 0f, Step);
            Assert.Less(fell, 1f);
        }

        [Test]
        public void IfADoorIsBlockedSheUsesTheOther()
        {
            Floor();
            var car = NewCar(0.4f);
            Run(car, 1f);
            var rider = NewRider(new Vector3(-1.7f, 0.05f, 0.4f));
            rider.Tick(Step);
            rider.GetInOrOut();
            Box("Wall", new Vector3(-1.75f, 1.5f, 0f), new Vector3(0.5f, 3f, 12f));
            Physics.SyncTransforms();
            Assert.IsTrue(rider.GetInOrOut());
            Assert.Greater(car.transform.InverseTransformPoint(rider.transform.position).x, 1f);
        }

        [Test]
        public void NobodyJumpsOutOfAFastCar()
        {
            Floor();
            var car = NewCar(0.4f);
            Run(car, 1f);
            var rider = NewRider(new Vector3(-1.7f, 0.05f, 0.4f));
            rider.Tick(Step);
            rider.GetInOrOut();
            car.Drive(0f, 1f, false);
            Run(car, 4f);
            Assert.IsFalse(rider.GetInOrOut());
            Assert.AreSame(car, rider.Riding);
        }

        // ---- things to test with ----

        void Run(Car car, float seconds)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Physical)
            {
                car.Step(Physical);
                Physics.Simulate(Physical);
            }
        }

        static void Pedal(Bicycle bike, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) bike.Step(Step);
        }

        Car Manned(float height)
        {
            var car = NewCar(height);
            Run(car, 1f);
            car.GetIn();
            return car;
        }

        Car NewCar(float height)
        {
            var it = new GameObject("Car");
            it.SetActive(false);
            spawned.Add(it);
            it.transform.position = Vector3.up * height;
            var shell = it.AddComponent<BoxCollider>();
            shell.center = new Vector3(0f, 0.72f, -0.1f);
            shell.size = new Vector3(1.9f, 0.75f, 5.3f);
            var wheels = new[] { (-1f, 1f), (1f, 1f), (-1f, -1f), (1f, -1f) }.Select((p, i) => Child(it, "Wheel " + i, new Vector3(p.Item1 * 0.84f, 0.345f, p.Item2 * 1.48f))).ToArray();
            var car = it.AddComponent<Car>();
            car.Configure(wheels, 0.345f, 1650f);
            car.Seats(Child(it, "Seat", new Vector3(-0.4f, 0.6f, 0f)), new[] { Child(it, "Left door", new Vector3(-1.55f, 0f, 0.3f)), Child(it, "Right door", new Vector3(1.55f, 0f, 0.3f)) });
            it.SetActive(true);
            return car;
        }

        Bicycle NewBicycle()
        {
            var it = new GameObject("Bicycle");
            it.SetActive(false);
            spawned.Add(it);
            it.transform.position = Vector3.up * 0.05f;
            var bike = it.AddComponent<Bicycle>();
            bike.Seats(Child(it, "Seat", new Vector3(0f, 0.9f, -0.3f)), new[] { Child(it, "Left", new Vector3(-0.7f, 0f, 0f)), Child(it, "Right", new Vector3(0.7f, 0f, 0f)) });
            it.SetActive(true);
            Physics.SyncTransforms();
            return bike;
        }

        Rider NewRider(Vector3 at)
        {
            var it = new GameObject("Wren");
            spawned.Add(it);
            it.transform.position = at;
            it.AddComponent<PlayerMotor>();
            var rider = it.AddComponent<Rider>();
            Physics.SyncTransforms();
            return rider;
        }

        static void Put(Rider rider, Vector3 at)
        {
            var body = rider.GetComponent<CharacterController>();
            body.enabled = false;
            rider.transform.position = at;
            body.enabled = true;
        }

        static Transform Child(GameObject of, string name, Vector3 at)
        {
            var child = new GameObject(name).transform;
            child.SetParent(of.transform, false);
            child.localPosition = at;
            return child;
        }

        void Floor(float degrees = 0f)
        {
            var floor = Box("Floor", Vector3.zero, new Vector3(1200f, 1f, 1200f));
            floor.transform.rotation = Quaternion.Euler(degrees, 0f, 0f);
            floor.transform.position = -floor.transform.up * 0.5f;
            Physics.SyncTransforms();
        }

        GameObject Box(string name, Vector3 centre, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = centre;
            box.transform.localScale = size;
            spawned.Add(box);
            Physics.SyncTransforms();
            return box;
        }
    }
}
