using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>How somebody from town behaves, on a bare floor and without a body.</summary>
    public class TownspeopleTests
    {
        const float Step = 1f / 60f;
        readonly List<GameObject> spawned = new List<GameObject>();
        readonly List<string> said = new List<string>();
        Townsperson person;
        Transform wren;

        class Cart : Vehicle
        {
            public float Pace;
            public override float Speed => Pace;
            public override float NoiseRadius => 0f;
            public override float SafeToLeave => 1f;
            public override void Drive(float steer, float pedal, bool hard) { }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(200f, 1f, 200f);
            spawned.Add(floor);
            wren = new GameObject("Wren").transform;
            wren.position = new Vector3(60f, 0f, 60f);
            spawned.Add(wren.gameObject);
            Townsperson.Said += Listen;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Townsperson.Said -= Listen;
            foreach (var go in spawned) if (go != null) Object.DestroyImmediate(go);
            spawned.Clear();
            said.Clear();
        }

        void Listen(Townsperson who, string words) => said.Add(words);

        Townsperson Somebody(bool seated = false, params Townsperson.Stop[] round)
        {
            var it = new GameObject("Somebody");
            it.SetActive(false);
            spawned.Add(it);
            person = it.AddComponent<Townsperson>();
            person.enabled = false; // the test moves them
            person.Live("ADA", round, new Vector3(-12f, 0f, 0f), new[] { "ONE", "TWO" }, seated);
            person.Knows(wren);
            it.SetActive(true);
            Physics.SyncTransforms();
            return person;
        }

        static Townsperson.Stop At(float x, float z, float yaw, float seconds) => new Townsperson.Stop { at = new Vector3(x, 0f, z), yaw = yaw, seconds = seconds, doing = Townsperson.Doing.Idle };

        void Live(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) person.Tick(Step);
        }

        [Test]
        public void TheyWalkTheirRoundAndRestAtEachStop()
        {
            Somebody(false, At(0f, 0f, 90f, 2f), At(0f, 6f, 180f, 3f));
            Live(1.5f);
            Assert.Less(person.transform.position.magnitude, 0.05f, "left too early");
            Assert.Less(Quaternion.Angle(person.transform.rotation, Quaternion.Euler(0f, 90f, 0f)), 5f);
            Live(2.5f);
            Assert.That(person.Speed, Is.InRange(1f, 1.7f), "that is not walking pace");
            Assert.Greater(person.transform.forward.z, 0.95f, "walks sideways");
            Live(4.2f);
            Assert.Less(Vector3.Distance(person.transform.position, new Vector3(0f, 0f, 6f)), 0.1f);
            Assert.AreEqual(0f, person.Speed, 0.01f);
            Assert.Less(Quaternion.Angle(person.transform.rotation, Quaternion.Euler(0f, 180f, 0f)), 8f, "does not turn to what is there");
            float back = 99f;
            for (float t = 0f; t < 9f; t += Step)
            {
                person.Tick(Step);
                back = Mathf.Min(back, person.transform.position.magnitude);
            }
            Assert.Less(back, 0.1f, "does not go round again");
        }

        [Test]
        public void TheyLookAtWrenWhenSheIsNear()
        {
            Somebody(false, At(0f, 0f, 0f, 99f));
            Live(0.5f);
            Assert.IsFalse(person.Notices);
            wren.position = new Vector3(1f, 0f, 3.5f);
            Live(0.5f);
            Assert.IsTrue(person.Notices);
            wren.position = new Vector3(0f, 0f, -5f);
            Live(3f);
            Assert.IsFalse(person.Notices, "has eyes in the back of the head");
        }

        [Test]
        public void TheyTalkToHerOnceEachTimeSheComesOver()
        {
            Somebody(false, At(0f, 0f, 0f, 99f));
            wren.position = new Vector3(0f, 0f, 2f);
            Live(12f);
            CollectionAssert.AreEqual(new[] { "ONE" }, said);
            wren.position = new Vector3(0f, 0f, 20f);
            Live(8f);
            wren.position = new Vector3(0f, 0f, 2f);
            Live(8f);
            CollectionAssert.AreEqual(new[] { "ONE", "TWO" }, said);
        }

        [Test]
        public void AShotSendsThemHomeAndLaterTheyComeBack()
        {
            Somebody(false, At(0f, 0f, 0f, 99f));
            Live(0.5f);
            WorldSound.Make(new WorldSound(null, 0, new Vector3(20f, 0f, 0f), 140f));
            Live(1.5f);
            Assert.IsTrue(person.Afraid);
            Assert.Greater(person.Speed, 4f, "strolls away from a shot");
            Live(4f);
            Assert.Less(Vector3.Distance(person.transform.position, new Vector3(-12f, 0f, 0f)), 0.3f, "did not get home");
            Assert.AreEqual(0f, person.Speed, 0.01f);
            Live(32f);
            Assert.IsFalse(person.Afraid);
            Assert.Less(person.transform.position.magnitude, 0.2f, "never came back");
        }

        [Test]
        public void ABarkOrASoundFarAwayFrightensNobody()
        {
            Somebody(false, At(0f, 0f, 0f, 99f));
            WorldSound.Make(new WorldSound(null, 0, new Vector3(5f, 0f, 0f), 45f));
            WorldSound.Make(new WorldSound(null, 0, new Vector3(135f, 0f, 0f), 140f));
            Live(1f);
            Assert.IsFalse(person.Afraid);
            Assert.AreEqual(0f, person.Speed, 0.01f);
        }

        [Test]
        public void WhoeverSitsStaysSeated()
        {
            Somebody(true, At(0f, 0f, 0f, 1f));
            WorldSound.Make(new WorldSound(null, 0, new Vector3(5f, 0f, 0f), 140f));
            Live(3f);
            Assert.Less(person.transform.position.magnitude, 0.01f);
        }

        [Test]
        public void TheyJumpOutOfTheWayOfACar([Values(-0.5f, 0.6f)] float beside)
        {
            Somebody(false, At(0f, 0f, 0f, 99f));
            var it = new GameObject("Cart");
            spawned.Add(it);
            var cart = it.AddComponent<Cart>();
            cart.Pace = 12f;
            cart.transform.position = new Vector3(beside, 0f, -30f);
            float nearest = 99f;
            for (float t = 0f; t < 4f; t += Step)
            {
                cart.transform.position += Vector3.forward * cart.Pace * Step;
                person.Tick(Step);
                Vector3 off = person.transform.position - cart.transform.position;
                if (Mathf.Abs(off.z) < 2.9f) nearest = Mathf.Min(nearest, Mathf.Abs(off.x));
            }
            Assert.Greater(nearest, 1.25f, "run over");
            cart.Pace = 0f;
            Live(8f);
            Assert.Less(person.transform.position.magnitude, 0.2f, "does not go back to what they were doing");
        }

        [Test]
        public void NobodyWalksThroughWren()
        {
            Somebody(false, At(0f, 0f, 0f, 0.5f), At(0f, 8f, 0f, 99f));
            wren.position = new Vector3(0f, 0f, 4f);
            Live(8f);
            Assert.Less(person.transform.position.z, 3.4f);
            wren.position = new Vector3(6f, 0f, 4f);
            Live(8f);
            Assert.Greater(person.transform.position.z, 7.8f, "waits for ever");
        }
    }
}
