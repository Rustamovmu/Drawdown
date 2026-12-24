using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>Doors, window panes, lamps with a bad contact, and places that sleep while nobody is near: on an empty floor.</summary>
    public class DoorTests
    {
        const float Step = 1f / 60f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        PlayerMotor motor;
        Fists fists;
        Handy handy;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Box("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(400f, 1f, 400f));
            // A wall along x with a doorway in the middle.
            Box("Wall", new Vector3(-5.52f, 1.5f, 0f), new Vector3(10f, 3f, 0.2f));
            Box("Wall", new Vector3(5.52f, 1.5f, 0f), new Vector3(10f, 3f, 0.2f));
            Box("Lintel", new Vector3(0f, 2.6f, 0f), new Vector3(1.04f, 0.9f, 0.2f));
            var player = Spawn("Wren");
            player.transform.position = new Vector3(0f, 0.05f, -2f);
            motor = player.AddComponent<PlayerMotor>();
            handy = player.AddComponent<Handy>();
            fists = player.AddComponent<Fists>();
            fists.Configure(null);
            fists.enabled = false;
            yield return null;
            WorldSound.Made += heard.Add;
            heard.Clear();
            Go(0.3f);
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            foreach (var pieces in Object.FindObjectsByType<Splinters>(FindObjectsSortMode.None)) Object.DestroyImmediate(pieces.gameObject);
            spawned.Clear();
        }

        // ---- doors ----

        [Test]
        public void AShutDoorIsInTheWayUntilSheOpensIt()
        {
            var door = Hang();
            Go(2f, door, Vector2.up);
            Assert.Less(motor.transform.position.z, 0f, "she walked through a shut door");
            door.Use();
            Go(1f, door);
            Assert.IsFalse(door.Shut);
            Go(2f, door, Vector2.up);
            Assert.Greater(motor.transform.position.z, 1f, "the open door is still in the way");
        }

        [Test]
        public void OpeningItIsHeardAndDoingItCrouchedIsNot()
        {
            var door = Hang();
            door.Use();
            float loud = heard.Max(s => s.Carry);
            Go(1.2f, door);
            heard.Clear();
            door.Use(quietly: true);
            float soft = heard.Max(s => s.Carry);
            Assert.Greater(loud, 7f);
            Assert.Less(soft, 3f);
            Go(0.6f, door);
            Assert.IsFalse(door.Shut, "quietly takes longer");
            Go(1.6f, door);
            Assert.IsTrue(door.Shut);
        }

        [UnityTest]
        public IEnumerator WhatSheIsOfferedIsTheDoorAndWhatItCanDo()
        {
            var door = Hang();
            yield return null;
            yield return null;
            Assert.IsNotNull(handy.Near, "nothing is offered to her in front of a door");
            StringAssert.Contains("OPEN", handy.Near.Words);
            Assert.IsTrue(handy.Use());
            Go(1f, door);
            Assert.IsFalse(door.Shut);
            StringAssert.Contains("SHUT", handy.Near.Words);
            foreach (string words in new[] { Door.WordsShut, Door.WordsOpen, Door.WordsTry, Door.WordsLocked, Door.WordsSteel }) Assert.IsTrue(words.All(c => c == ' ' || HandAlphabet.CanWrite(c)), words);
            motor.transform.position = new Vector3(0f, 0.05f, -6f);
            yield return null;
            Assert.IsNull(handy.Near);
        }

        [Test]
        public void ALockedDoorOnlyRattlesUntilSheKicksItIn()
        {
            var door = Hang(locked: true);
            door.Use();
            Go(1f, door);
            Assert.IsTrue(door.Shut);
            Assert.IsTrue(heard.Any(s => s.Carry > 2f), "a handle that is tried makes a sound");
            heard.Clear();
            motor.transform.position = new Vector3(0f, 0.05f, -0.8f);
            Physics.SyncTransforms();
            int kicks = 0;
            for (; kicks < 8 && !door.Broken; kicks++)
            {
                Assert.IsTrue(fists.Kick());
                Go(1.2f, door);
            }
            Assert.IsTrue(door.Broken);
            Assert.That(kicks, Is.InRange(2, 5));
            Assert.Greater(heard.Max(s => s.Carry), 30f, "everybody hears a door give way");
            Go(1f, door);
            Go(2f, door, Vector2.up);
            Assert.Greater(motor.transform.position.z, 1f, "the way in is not free");
        }

        [Test]
        public void KickingADoorThatIsNotLockedThrowsItOpen()
        {
            var door = Hang();
            motor.transform.position = new Vector3(0f, 0.05f, -0.8f);
            Physics.SyncTransforms();
            Assert.IsTrue(fists.Kick());
            Go(1f, door);
            Assert.IsFalse(door.Shut);
            Assert.IsFalse(door.Broken);
            Assert.Greater(heard.Max(s => s.Carry), 15f);
        }

        [Test]
        public void ADoorNeverShutsSolidOnHer()
        {
            var door = Hang(ajar: true);
            motor.transform.position = new Vector3(0f, 0.05f, 0f);
            Physics.SyncTransforms();
            door.Use();
            Go(1.5f, door);
            Assert.IsTrue(door.GetComponentInChildren<BoxCollider>().isTrigger, "it is solid while she stands in it");
            Go(1.5f, door, Vector2.up);
            Assert.Greater(motor.transform.position.z, 0.8f, "she is stuck in the door");
            Go(0.5f, door);
            motor.transform.position = new Vector3(0f, 0.05f, 2f);
            Physics.SyncTransforms();
            Go(2.5f, door, Vector2.down);
            Assert.Greater(motor.transform.position.z, 0f, "once she is out of it, it has to be shut");
        }

        [Test]
        public void AShutDoorHoldsUpWhatHuntsHerAndThenGivesWay()
        {
            var door = Hang();
            motor.transform.position = new Vector3(0f, 0.05f, 6f);
            Physics.SyncTransforms();
            var one = Hunter(new Vector3(0f, 0f, -4f));
            float reached = -1f, broken = -1f;
            for (float t = 0f; t < 25f && broken < 0f; t += Step)
            {
                if (Mathf.RoundToInt(t / Step) % 15 == 0) WorldSound.Make(new WorldSound(null, 0, new Vector3(0f, 0f, 6f), 60f));
                one.Tick(Step);
                door.Tick(Step);
                if (reached < 0f && one.transform.position.z > -1.1f) reached = t;
                if (!door.Broken) Assert.Less(one.transform.position.z, 0f, "it walked through a shut door");
                else broken = t;
            }
            Assert.Greater(reached, 0f, "it never came to the door");
            Assert.Greater(broken, 0f, "it never got through");
            Assert.That(broken - reached, Is.InRange(2f, 6f));
            for (float t = 0f; t < 5f; t += Step)
            {
                if (Mathf.RoundToInt(t / Step) % 15 == 0) WorldSound.Make(new WorldSound(null, 0, new Vector3(0f, 0f, 6f), 60f));
                one.Tick(Step);
                door.Tick(Step);
            }
            Assert.Greater(one.transform.position.z, 1f, "the broken door still holds it");
        }

        [Test]
        public void ItsOwnBangingIsNoNewsToIt()
        {
            var door = Hang();
            heard.Clear();
            for (int i = 0; i < 300; i++)
            {
                Door.Holds(new Vector3(0f, 0f, -0.45f), new Vector3(0f, 0f, -0.4f), Step);
                door.Tick(Step);
            }
            Assert.IsTrue(door.Broken, "it banged for five seconds");
            Assert.IsEmpty(heard, "otherwise it goes for the door it is banging on");
        }

        [Test]
        public void NothingGrabsHerThroughAShutDoor()
        {
            var door = Hang();
            int caught = 0;
            motor.transform.position = new Vector3(0f, 0.05f, 0.4f);
            Physics.SyncTransforms();
            var one = Hunter(new Vector3(0f, 0f, -0.4f));
            one.Caught += () => caught++;
            for (int i = 0; i < 40; i++)
            {
                WorldSound.Make(new WorldSound(null, 0, motor.transform.position, 60f));
                one.Tick(Step);
            }
            Assert.AreEqual(0, caught);
            door.Use();
            Go(1f, door);
            for (int i = 0; i < 40; i++)
            {
                WorldSound.Make(new WorldSound(null, 0, motor.transform.position, 60f));
                one.Tick(Step);
            }
            Assert.Greater(caught, 0, "with the door open it should have her");
        }

        // ---- glass ----

        [Test]
        public void AFistGoesThroughAWindowAndEverybodyHearsIt()
        {
            var pane = Glass(new Vector3(0f, 1.3f, 0f), 1.04f, 1.6f);
            motor.transform.position = new Vector3(0f, 0.05f, -0.75f);
            Physics.SyncTransforms();
            Assert.IsTrue(fists.Punch());
            Go(0.8f);
            Assert.IsTrue(pane.Broken);
            Assert.Greater(heard.Max(s => s.Carry), 25f);
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 1.3f, -0.3f), Vector3.forward, 2f, ~(1 << 2)), "there is still something in the frame");
        }

        [Test]
        public void ThickGlassTakesMoreThanAFist()
        {
            var pane = Glass(new Vector3(0f, 1.3f, 0f), 1.04f, 1.6f, strong: true);
            pane.Struck(new Blow(pane.transform.position, Vector3.forward, 0.5f, Means.Fist));
            pane.Struck(new Blow(pane.transform.position, Vector3.forward, 0.7f, Means.Fist));
            Assert.IsFalse(pane.Broken);
            Assert.IsNotEmpty(heard, "but it is heard");
            pane.Struck(new Blow(pane.transform.position, Vector3.forward, 2f, Means.Blunt));
            Assert.IsTrue(pane.Broken);
        }

        [Test]
        public void BrokenGlassStaysBrokenWhateverTheTownsDo()
        {
            var pane = Glass(new Vector3(0f, 1.3f, 0f), 1.04f, 1.6f);
            pane.Struck(new Blow(pane.transform.position, Vector3.forward, 1f));
            foreach (var part in pane.GetComponentsInChildren<Collider>(true)) part.enabled = true; // what TwoTowns does when she comes back
            Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 1.3f, -1f), Vector3.forward, 2f, ~(1 << 2)));
        }

        [Test]
        public void SheClimbsThroughABrokenWindow()
        {
            Box("Under the window", new Vector3(0f, 0.44f, 0f), new Vector3(1.04f, 0.88f, 0.2f));
            var pane = Glass(new Vector3(0f, 1.52f, 0f), 1.04f, 1.28f);
            motor.transform.position = new Vector3(0f, 0.05f, -0.6f);
            Physics.SyncTransforms();
            Go(0.2f);
            motor.Jump();
            Go(1.5f, null, Vector2.up);
            Assert.Less(motor.transform.position.z, 0f, "she climbed through glass");
            pane.Struck(new Blow(pane.transform.position, Vector3.forward, 1f));
            Physics.SyncTransforms();
            motor.transform.position = new Vector3(0f, 0.05f, -0.6f);
            Physics.SyncTransforms();
            Go(0.2f);
            motor.Jump();
            Go(2f, null, Vector2.up);
            Assert.Greater(motor.transform.position.z, 0.3f, "she could not get through the broken window");
        }

        [Test]
        public void TheRailOfASashDoesNotKeepHerOut()
        {
            Box("Under the window", new Vector3(0f, 0.65f, 0f), new Vector3(1.1f, 1.3f, 0.2f));
            Box("Rail", new Vector3(0f, 1.325f, 0.04f), new Vector3(1.1f, 0.05f, 0.04f));
            Box("Over the window", new Vector3(0f, 2.5f, 0f), new Vector3(1.1f, 1f, 0.2f));
            motor.transform.position = new Vector3(0f, 0.05f, -0.6f);
            Physics.SyncTransforms();
            Go(0.2f);
            motor.Jump();
            Go(2.5f, null, Vector2.up);
            Assert.Greater(motor.transform.position.z, 0.3f, "a rail of five centimetres kept her out");
        }

        [Test]
        public void ABarHigherThanARailStillKeepsHerOut()
        {
            Box("Under the window", new Vector3(0f, 0.65f, 0f), new Vector3(1.1f, 1.3f, 0.2f));
            Box("Bar", new Vector3(0f, 1.6f, 0.04f), new Vector3(1.1f, 0.05f, 0.04f));
            Box("Over the window", new Vector3(0f, 2.5f, 0f), new Vector3(1.1f, 1f, 0.2f));
            motor.transform.position = new Vector3(0f, 0.05f, -0.6f);
            Physics.SyncTransforms();
            Go(0.2f);
            motor.Jump();
            Go(2.5f, null, Vector2.up);
            Assert.Less(motor.transform.position.z, 0f, "she went through a bar");
        }

        // ---- lamps and far places ----

        [UnityTest]
        public IEnumerator ALampWithABadContactGoesOutNowAndThenButNeverShinesBrighter()
        {
            var lamp = Spawn("Lamp").AddComponent<Light>();
            lamp.intensity = 4f;
            lamp.gameObject.AddComponent<BadContact>();
            Time.captureDeltaTime = 1f / 30f;
            float least = 99f, most = 0f;
            for (int i = 0; i < 400; i++)
            {
                yield return null;
                least = Mathf.Min(least, lamp.intensity);
                most = Mathf.Max(most, lamp.intensity);
            }
            Time.captureDeltaTime = 0f;
            Assert.Less(least, 1.5f);
            Assert.That(most, Is.InRange(3.5f, 4.01f), "it should shine as it was meant to between two failures");
        }

        [Test]
        public void FarPlacesSleepAndWakeAgainWhenSheComes()
        {
            var near = Spawn("Near");
            var far = Spawn("Far");
            far.transform.position = new Vector3(500f, 0f, 0f);
            var pieces = Spawn("Pieces").AddComponent<Pieces>();
            pieces.Configure(new[] { new Pieces.Piece(near, near.transform.position, 10f, 100f), new Pieces.Piece(far, far.transform.position, 10f, 100f) });
            pieces.Look(Vector3.zero, all: true);
            Assert.IsTrue(near.activeSelf);
            Assert.IsFalse(far.activeSelf);
            pieces.Look(new Vector3(395f, 0f, 0f), all: true);
            Assert.IsTrue(far.activeSelf);
            pieces.Look(new Vector3(386f, 0f, 0f), all: true);
            Assert.IsTrue(far.activeSelf, "it should not blink while she walks to and fro on the edge");
            pieces.Look(new Vector3(340f, 0f, 0f), all: true);
            Assert.IsFalse(far.activeSelf);
            Assert.IsFalse(near.activeSelf);
        }

        [Test]
        public void TheWheelTurnsAndItsCarsHangStraight()
        {
            var wheel = Spawn("Wheel").AddComponent<Turning>();
            var car = new GameObject("Car").transform;
            car.SetParent(wheel.transform, false);
            car.localPosition = new Vector3(5f, 0f, 0f);
            wheel.Configure(Vector3.forward, 30f, new[] { car });
            for (int i = 0; i < 90; i++) wheel.Tick(1f / 30f);
            Assert.Less(Vector3.Distance(car.position, new Vector3(0f, 5f, 0f)), 0.05f);
            Assert.Greater(Vector3.Dot(car.up, Vector3.up), 0.999f, "whoever sits in it falls out");
        }

        [Test]
        public void AWarningLampIsOnHalfTheTime()
        {
            var lamp = Spawn("Lamp").AddComponent<Light>();
            lamp.intensity = 5f;
            var bulb = Spawn("Bulb");
            var blinks = lamp.gameObject.AddComponent<Blinks>();
            blinks.Configure(bulb, 1f, 0f);
            int lit = 0, agrees = 0;
            for (int i = 0; i < 300; i++)
            {
                lamp.intensity = 5f; // what TwoTowns does
                blinks.Tick(1f / 30f);
                if (lamp.intensity > 1f) lit++;
                if (lamp.intensity > 1f == bulb.activeSelf) agrees++;
            }
            Assert.That(lit, Is.InRange(130, 170));
            Assert.AreEqual(300, agrees, "the bulb and its light belong together");
            lamp.enabled = false; // its town is gone
            for (int i = 0; i < 60; i++)
            {
                blinks.Tick(1f / 30f);
                Assert.IsFalse(lamp.enabled, "it shines in a town it does not belong to");
            }
        }

        // ---- helpers ----

        Drowned Hunter(Vector3 at)
        {
            var one = Spawn("Drowned").AddComponent<Drowned>();
            one.transform.position = at;
            one.Configure(motor.transform, new SoundCue[0]);
            one.enabled = false;
            return one;
        }

        /// <summary>Hung on the left as seen from outside (-z), it opens inwards.</summary>
        Door Hang(bool locked = false, bool ajar = false)
        {
            var root = Spawn("Door");
            root.transform.position = new Vector3(-0.52f, 0f, 0f);
            var leaf = new GameObject("Leaf").transform;
            leaf.SetParent(root.transform, false);
            var wood = leaf.gameObject.AddComponent<BoxCollider>();
            wood.center = new Vector3(0.52f, 1.06f, 0f);
            wood.size = new Vector3(1.04f, 2.12f, 0.05f);
            var hand = new GameObject("Handle").AddComponent<Usable>();
            hand.transform.SetParent(root.transform, false);
            hand.transform.localPosition = new Vector3(0.52f, 0f, 0f);
            var door = root.AddComponent<Door>();
            door.Configure(leaf, wood, hand, -100f, locked, ajar);
            Physics.SyncTransforms();
            return door;
        }

        Pane Glass(Vector3 centre, float wide, float high, bool strong = false)
        {
            var root = Spawn("Pane");
            root.transform.position = centre;
            var glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glass.transform.SetParent(root.transform, false);
            glass.transform.localScale = new Vector3(wide, high, 0.02f);
            var pane = root.AddComponent<Pane>();
            pane.Configure(glass, wide, high, strong);
            Physics.SyncTransforms();
            return pane;
        }

        void Go(float seconds, Door door = null, Vector2 move = default)
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt(seconds / Step));
            for (int i = 0; i < steps; i++)
            {
                fists.Tick(Step);
                motor.Tick(move, false, false, 0f, Step);
                if (door == null) continue;
                door.Tick(Step);
                Physics.SyncTransforms();
            }
        }

        GameObject Box(string name, Vector3 centre, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            spawned.Add(box);
            box.transform.position = centre;
            box.transform.localScale = size;
            Physics.SyncTransforms();
            return box;
        }

        GameObject Spawn(string name)
        {
            var thing = new GameObject(name);
            spawned.Add(thing);
            return thing;
        }
    }
}
