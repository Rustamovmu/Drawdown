using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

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
        public void AParkedCarStaysWhereItIsOnAHill([Values(8f, 20f, 28f)] float steep)
        {
            Floor(steep);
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

        /// <summary>Whoever drives with thumbs brushes against something every minute.</summary>
        [Test]
        public void AWallLeadsACarAlongAndDoesNotHoldIt([Values(10f, 20f, 30f, 45f)] float degrees)
        {
            Floor();
            var car = Manned(0.4f);
            Vector3 along = LongWall(degrees);
            car.Body.linearVelocity = Vector3.forward * 10f;
            car.Drive(0f, 1f, false);
            Run(car, 5f);
            Assert.Greater(Vector3.Dot(car.Body.linearVelocity, along), 8f, "the wall holds it");
            Assert.Less(Vector3.Angle(car.transform.forward, along), 8f, "it does not turn along the wall");
            Assert.Greater(car.transform.up.y, 0.98f, "it climbs the wall");
        }

        [Test]
        public void AWallStraightAheadStopsACar()
        {
            Floor();
            var car = Manned(0.4f);
            Box("Wall", new Vector3(0f, 1.5f, 24f), new Vector3(30f, 3f, 0.5f));
            car.Body.linearVelocity = Vector3.forward * 10f;
            car.Drive(0f, 1f, false);
            Run(car, 4f);
            Assert.Less(car.Body.linearVelocity.magnitude, 0.5f, "it slides on along the wall");
            Assert.Less(car.transform.position.z, 21.5f, "it is in the wall");
        }

        [Test]
        public void TheHarderItHitsTheFurtherItIsHeard()
        {
            Floor();
            var (brush, _) = Hits(10f, 10f);
            var (slow, near) = Hits(4f, 90f);
            var (fast, far) = Hits(14f, 90f);
            Assert.That(slow, Is.InRange(0.2f, 0.6f));
            Assert.Greater(fast, 0.9f);
            Assert.Less(brush, slow, "a brush is as loud as a crash");
            Assert.That(near, Is.InRange(12f, 40f), "metres");
            Assert.That(far, Is.InRange(near + 10f, 70f), "metres");
        }

        /// <summary>How hard it hits a wall, 0 to 1, and how far away that is heard.</summary>
        (float hard, float carries) Hits(float speed, float degrees)
        {
            var car = Manned(0.4f);
            LongWall(degrees);
            float hard = 0f, carries = 0f;
            car.Crashed += (clip, how) => hard = Mathf.Max(hard, how);
            Action<WorldSound> heard = sound => { if (sound.Position.z > car.transform.position.z + 1f) carries = Mathf.Max(carries, sound.Carry); };
            WorldSound.Made += heard;
            for (float t = 0f; t < 25f / speed + 1f && hard == 0f; t += Physical)
            {
                car.Body.linearVelocity = new Vector3(car.Body.linearVelocity.x, car.Body.linearVelocity.y, speed);
                Run(car, Physical);
            }
            WorldSound.Made -= heard;
            foreach (var one in spawned.Where(o => o != null && o.name != "Floor").ToArray()) Object.DestroyImmediate(one);
            return (hard, carries);
        }

        [Test]
        public void ABumpInTheRoadIsNoCrash()
        {
            Floor();
            var car = Manned(0.4f);
            Box("Kerb", new Vector3(0f, 0.06f, 20f), new Vector3(30f, 0.12f, 6f));
            bool crashed = false;
            car.Crashed += (clip, how) => crashed = true;
            car.Body.linearVelocity = Vector3.forward * 9f;
            car.Drive(0f, 0.3f, false);
            Run(car, 4f);
            Assert.Greater(car.transform.position.z, 26f, "it did not get over it");
            Assert.IsFalse(crashed);
        }

        [Test]
        public void ItScrapesForAsLongAsItTouchesTheWall()
        {
            Floor();
            var car = Manned(0.4f);
            Vector3 along = LongWall(20f);
            car.Body.linearVelocity = Vector3.forward * 10f;
            car.Drive(0f, 1f, false);
            Run(car, 1f);
            Assert.AreEqual(0f, car.Scraping, "there is nothing beside it yet");
            float most = 0f;
            for (float t = 0f; t < 2f; t += Physical)
            {
                Run(car, Physical);
                most = Mathf.Max(most, car.Scraping);
            }
            Assert.Greater(most, 0.3f, "one does not hear it");
            car.Body.position += Vector3.Cross(along, Vector3.up) * 3f; // away from the wall
            Run(car, 1f);
            Assert.AreEqual(0f, car.Scraping, 0.001f, "it scrapes along nothing");
        }

        // ---- what a car takes along ----

        GivesWay Meter(Vector3 foot)
        {
            var meter = Box("Meter", foot + Vector3.up * 0.7f, new Vector3(0.12f, 1.4f, 0.12f)).AddComponent<GivesWay>();
            Physics.SyncTransforms();
            return meter;
        }

        void Run(Car car, GivesWay thing, float seconds)
        {
            for (float t = 0f; t < seconds - 0.001f; t += Physical)
            {
                thing.Step(Physical);
                Run(car, Physical);
            }
        }

        [Test]
        public void AParkingMeterGoesDownAndTheCarGoesOn([Values(0f, 0.6f, -0.9f)] float beside)
        {
            Floor();
            var car = Manned(0.4f);
            var meter = Meter(new Vector3(beside, 0f, 20f));
            float loud = 0f, slowest = float.MaxValue;
            car.Crashed += (clip, how) => loud = Mathf.Max(loud, how);
            car.Body.linearVelocity = Vector3.forward * 10f;
            car.Drive(0f, 1f, false);
            for (int i = 0; i < 80; i++)
            {
                Run(car, meter, Physical);
                slowest = Mathf.Min(slowest, car.Speed);
            }
            Assert.IsTrue(meter.Down);
            Assert.Greater(slowest, 8f, "it holds the car up");
            Assert.Greater(loud, 0.15f, "nobody hears it");
            Run(car, meter, 6f);
            Assert.Less(Mathf.Abs(meter.transform.up.y), 0.4f, "it still stands");
            Assert.That(meter.transform.position.y, Is.InRange(0f, 0.5f), "it does not lie on the ground");
            Assert.IsTrue(meter.GetComponent<Rigidbody>().isKinematic, "it never comes to rest");
        }

        [Test]
        public void ACarThatOnlyCreepsIsHeldByItUntilShePressesOn()
        {
            Floor();
            var car = Manned(0.4f);
            var meter = Meter(new Vector3(0f, 0f, 6f));
            car.Body.linearVelocity = Vector3.forward * 1.5f;
            for (float t = 0f; t < 5f; t += Physical)
            {
                car.Drive(0f, car.Speed < 1.5f ? 0.2f : 0f, false);
                Run(car, meter, Physical);
            }
            Assert.IsFalse(meter.Down);
            Assert.Less(car.transform.position.z, 4f);
            car.Drive(0f, -1f, false);
            Run(car, meter, 0.5f);
            Assert.IsFalse(meter.Down, "she backs away from it");
            car.Drive(0f, 1f, false);
            Run(car, meter, 3f);
            Assert.IsTrue(meter.Down, "it holds her for good");
            Assert.Greater(car.transform.position.z, 7f);
        }

        [Test]
        public void BackwardsItTakesItAlongToo()
        {
            Floor();
            var car = Manned(0.4f);
            var meter = Meter(new Vector3(0.3f, 0f, -14f));
            car.Drive(0f, -1f, false);
            Run(car, meter, 5f);
            Assert.IsTrue(meter.Down);
            Assert.Less(car.transform.position.z, -15f);
        }

        [Test]
        public void IfTheOtherTownComesWhileItFliesItLiesOnTheGroundAfterwards()
        {
            Floor();
            var car = Manned(0.4f);
            var meter = Meter(new Vector3(0f, 0f, 12f));
            car.Body.linearVelocity = Vector3.forward * 10f;
            car.Drive(0f, 1f, false);
            for (int i = 0; i < 200 && !meter.Down; i++) Run(car, meter, Physical);
            Run(car, meter, 0.2f);
            var solid = meter.GetComponent<Collider>();
            solid.enabled = false; // as TwoTowns does it
            Run(car, meter, 3f);
            solid.enabled = true;
            Physics.SyncTransforms();
            Run(car, meter, 1f);
            Assert.That(meter.transform.position.y, Is.InRange(0f, 0.5f));
            Assert.Less(Mathf.Abs(meter.transform.up.y), 0.4f, "it stands again");
        }

        [Test]
        public void ALampPostGoesOverAndItsLightGoesOut()
        {
            Floor();
            var car = Manned(0.4f);
            var light = new GameObject("Light");
            spawned.Add(light);
            var post = new GameObject("Post");
            post.SetActive(false);
            spawned.Add(post);
            post.transform.position = new Vector3(0.4f, 0f, 20f);
            var solid = post.AddComponent<BoxCollider>();
            solid.center = Vector3.up * 2.1f;
            solid.size = new Vector3(0.2f, 4.2f, 0.2f);
            var thin = post.AddComponent<GivesWay>();
            thin.Burns(light);
            post.SetActive(true);
            Physics.SyncTransforms();
            car.Body.linearVelocity = Vector3.forward * 10f;
            car.Drive(0f, 1f, false);
            Run(car, thin, 1f);
            Assert.IsTrue(light.activeSelf);
            Run(car, thin, 4f);
            Assert.IsFalse(light.activeSelf);
            Assert.Less(Mathf.Abs(post.transform.up.y), 0.3f, "it still stands");
            Assert.Less(Mathf.Abs(post.transform.position.z - 20f), 12f, "something as heavy as that does not fly");
            Assert.Greater(car.transform.position.z, 35f);
        }

        /// <summary>For a moment at the top of a bounce nothing moves. That is not lying still.</summary>
        [Test]
        public void ALampPostLiesFlatHoweverSlowlyItWasHit([Values(3.2f, 5f, 8f, 14f)] float speed)
        {
            Floor();
            var post = Box("Post", new Vector3(0f, 2.1f, 0f), new Vector3(0.2f, 4.2f, 0.2f)).AddComponent<GivesWay>();
            Assert.IsTrue(post.Fall(Vector3.forward * speed));
            Assert.IsFalse(post.Fall(Vector3.forward * speed), "it cannot be knocked over while it falls");
            for (float t = 0f; t < 9f; t += Physical)
            {
                post.Step(Physical);
                Physics.Simulate(Physical);
            }
            Assert.Less(Mathf.Abs(post.transform.up.y), 0.05f, "it hangs in the air");
            Assert.That(post.transform.position.y, Is.InRange(0.05f, 0.2f));
            Assert.IsTrue(post.Fall(Vector3.back * speed), "it cannot be pushed out of the way any more");
        }

        /// <summary>Its foot is in the earth, and the earth is as thin as paper: whatever turns over down there stays under it.</summary>
        [Test]
        public void ASignLiesOnTheGrassAndNotUnderIt([Values(5f, 12f, 20f)] float speed, [Values(0f, 180f, 90f)] float from)
        {
            var grass = GameObject.CreatePrimitive(PrimitiveType.Plane);
            grass.transform.localScale = Vector3.one * 10f;
            spawned.Add(grass);
            var sign = Box("Sign", new Vector3(0f, 1.15f, 0f), new Vector3(1f, 3f, 0.06f)).AddComponent<GivesWay>(); // 35 cm deep
            Physics.SyncTransforms();
            sign.Fall(Quaternion.Euler(0f, from, 0f) * Vector3.forward * speed);
            for (float t = 0f; t < 9f; t += Physical)
            {
                sign.Step(Physical);
                Physics.Simulate(Physical);
            }
            Assert.Less(Mathf.Abs(sign.transform.up.y), 0.1f, "it still stands");
            Assert.That(sign.transform.position.y, Is.InRange(0f, 0.2f));
        }

        [Test]
        public void AParkingMeterDoesNotFlyDownTheWholeStreet([Values(10f, 25f)] float speed)
        {
            Floor();
            var meter = Meter(Vector3.zero);
            meter.Fall(Vector3.forward * speed);
            for (float t = 0f; t < 9f; t += Physical)
            {
                meter.Step(Physical);
                Physics.Simulate(Physical);
            }
            Assert.That(new Vector2(meter.transform.position.x, meter.transform.position.z).magnitude, Is.InRange(1f, 22f));
        }

        /// <summary>Or it would hang in the air as soon as somebody drives the car away.</summary>
        [Test]
        public void NothingEverComesToRestOnAParkedCar()
        {
            Floor();
            var parked = NewCar(0.4f);
            parked.transform.position = new Vector3(0f, 0.4f, 7f);
            Physics.SyncTransforms();
            Run(parked, 3f);
            var meter = Meter(new Vector3(0f, 0f, 3.8f));
            meter.Fall(Vector3.forward * 5f);
            for (float t = 0f; t < 9f; t += Physical)
            {
                meter.Step(Physical);
                Physics.Simulate(Physical);
            }
            Assert.Less(meter.transform.position.y, 0.2f, "it lies on the car");
        }

        [Test]
        public void AParkedCarIsPushedAlong()
        {
            Floor();
            var other = NewCar(0.4f);
            other.transform.position = new Vector3(0.3f, 0.4f, 18f);
            Physics.SyncTransforms();
            Run(other, 3f);
            var car = NewCar(0.4f);
            void Both(float seconds)
            {
                for (float t = 0f; t < seconds - 0.001f; t += Physical)
                {
                    other.Step(Physical);
                    Run(car, Physical);
                }
            }
            Both(1f);
            Assert.IsTrue(other.Body.isKinematic, "it is not parked");
            car.GetIn();
            float from = other.transform.position.z;
            car.Drive(0f, 1f, false);
            Both(7f);
            Assert.Greater(other.transform.position.z - from, 5f, "it stands like a house");
            Assert.Greater(car.Speed, 1.5f, "she stands");
            car.Drive(0f, -1f, false);
            Both(1f);
            car.GetOut();
            Both(4f);
            Vector3 rests = other.transform.position;
            Both(2f);
            Assert.Less(Vector3.Distance(rests, other.transform.position), 0.03f, "it rolls away");
            Assert.IsTrue(other.Body.isKinematic, "it is never parked again");
        }

        /// <summary>Upside down there is no way out of it.</summary>
        [Test]
        public void ACarThatHasTippedOverComesBackOntoItsWheels([Values(180f, 130f, -130f)] float degrees)
        {
            Floor();
            var car = Manned(0.4f);
            car.Body.position = new Vector3(0f, 1.6f, 0f);
            car.Body.rotation = Quaternion.Euler(0f, 30f, degrees);
            car.transform.SetPositionAndRotation(car.Body.position, car.Body.rotation);
            Physics.SyncTransforms();
            Run(car, 0.6f);
            Assert.Less(car.transform.up.y, 0.4f, "it has not tipped over");
            Run(car, 5f);
            Assert.Greater(car.transform.up.y, 0.99f, "it stays on its roof");
            foreach (var wheel in car.Wheels) Assert.AreEqual(car.WheelRadius, wheel.position.y, 0.06f, wheel.name + " is not on the ground");
            Assert.AreEqual(30f, car.transform.eulerAngles.y, 25f, "it looks somewhere else");
            car.Drive(0f, 1f, false);
            Run(car, 2f);
            Assert.Greater(car.Speed, 4f, "it does not go any more");
        }

        [Test]
        public void WhatIsPutOnAParkedCarStaysThere()
        {
            Floor(14f);
            var car = Manned(0.4f);
            car.GetOut();
            Run(car, 2f);
            var recorder = Box("Recorder", car.transform.TransformPoint(new Vector3(0f, 1.15f, 0.8f)), new Vector3(0.2f, 0.1f, 0.3f));
            recorder.transform.rotation = car.transform.rotation;
            recorder.AddComponent<Rigidbody>().mass = 1f;
            Run(car, 1f);
            Vector3 lies = recorder.transform.position;
            Assert.Greater(car.transform.InverseTransformPoint(lies).y, 1f, "it is not on the car");
            Run(car, 3f);
            Assert.Less(Vector3.Distance(lies, recorder.transform.position), 0.05f, "it slides off");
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
        public void AWallLeadsABicycleAlongAndDoesNotHoldIt([Values(10f, 20f, 30f, 45f)] float degrees)
        {
            Floor();
            Vector3 along = LongWall(degrees);
            var bike = NewBicycle();
            bike.GetIn();
            bike.Drive(0f, 1f, true);
            Pedal(bike, 6f);
            Vector3 ahead = bike.transform.forward;
            ahead.y = 0f;
            Assert.Greater(bike.Speed, 4f, "the wall holds her");
            Assert.Less(Vector3.Angle(ahead, along), 5f, "she does not turn along the wall");
        }

        /// <summary>She stands with the front wheel against a wall, and presses forwards and to one side. She should not have to back away first.</summary>
        [Test]
        public void WhoStandsBeforeAWallGetsRoundWithoutBackingAway([Values(-1f, 1f)] float way, [Values(0f, 7f)] float askew)
        {
            Floor();
            Box("Wall", new Vector3(0f, 1.5f, 6f), new Vector3(60f, 3f, 0.5f)).transform.rotation = Quaternion.Euler(0f, askew, 0f);
            var bike = NewBicycle();
            bike.GetIn();
            bike.Drive(0f, 1f, false);
            Pedal(bike, 4f);
            Assert.Less(Mathf.Abs(bike.Speed), 0.5f, "it does not stand");
            float from = bike.transform.position.x;
            bike.Drive(way, 1f, false);
            Pedal(bike, 0.7f);
            bike.Drive(0f, 1f, false);
            Pedal(bike, 2f);
            Assert.Greater((bike.transform.position.x - from) * way, 2f, "she stands there and pedals");
            Assert.Greater(bike.Speed, 2f);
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

        /// <summary>She backs away from a wall and wants to ride on. It went on rolling backwards, all along the street, until she let go of the pedals.</summary>
        [Test]
        public void WhoRollsBackwardsAndPushesForwardsRidesForwards([Values(0f, -7f)] float degrees)
        {
            Floor(degrees);
            var bike = NewBicycle();
            bike.GetIn();
            bike.Drive(0f, -1f, false);
            Pedal(bike, 1.5f);
            Assert.Less(bike.Speed, -0.6f, "it does not roll backwards at all");
            float from = bike.transform.position.z;
            bike.Drive(0f, 1f, false);
            Pedal(bike, 1.5f);
            Assert.Greater(bike.Speed, 1f, "she pushes forwards and it goes on rolling backwards");
            Assert.Greater(bike.transform.position.z, from + 0.4f);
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

        /// <summary>Whoever goes straight on from the middle meets it after some twenty metres, at this angle. Returns which way it runs.</summary>
        Vector3 LongWall(float degrees)
        {
            Quaternion turn = Quaternion.Euler(0f, -degrees, 0f);
            Box("Wall", new Vector3(3f, 1.5f, 24f) + turn * new Vector3(0.25f, 0f, 40f), new Vector3(0.5f, 3f, 140f)).transform.rotation = turn;
            Physics.SyncTransforms();
            return turn * Vector3.forward;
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
