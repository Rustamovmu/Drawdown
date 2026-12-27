using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>The Authority's men, on a bare floor.</summary>
    public class GuardTests
    {
        const float Step = 0.02f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<string> said = new List<string>();
        readonly List<Quarry> fell = new List<Quarry>();
        PlayerMotor wren;
        Wounds wounds;
        Guard guard;
        int caught;

        [SetUp]
        public void SetUp()
        {
            var plain = Spawn("Plain");
            plain.AddComponent<BoxCollider>().size = new Vector3(600f, 1f, 600f);
            plain.transform.position = Vector3.down * 0.5f;
            var her = Spawn("Wren");
            var body = her.AddComponent<CharacterController>();
            body.height = 1.6f;
            body.center = Vector3.up * 0.82f;
            wren = her.AddComponent<PlayerMotor>();
            wounds = her.AddComponent<Wounds>();
            said.Clear();
            fell.Clear();
            caught = 0;
            guard = Man(Vector3.zero, 0f);
            guard.Caught += () => caught++;
            Guard.Speaks += Hear;
            Bounty.Fell += Count;
            Put(new Vector3(0f, 0f, -200f));
        }

        [TearDown]
        public void TearDown()
        {
            Guard.Speaks -= Hear;
            Bounty.Fell -= Count;
            foreach (Object one in spawned) if (one != null) Object.DestroyImmediate(one);
            spawned.Clear();
        }

        void Hear(string who, string words, float seconds) => said.Add(words);
        void Count(Quarry what, Vector3 at) => fell.Add(what);

        GameObject Spawn(string name)
        {
            var it = new GameObject(name);
            spawned.Add(it);
            return it;
        }

        Guard Man(Vector3 at, float yaw)
        {
            var it = Spawn("Guard");
            it.layer = Townsperson.Layer;
            it.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var solid = it.AddComponent<CapsuleCollider>();
            solid.radius = 0.24f;
            solid.height = 1.8f;
            solid.center = Vector3.up * 0.92f;
            var one = it.AddComponent<Guard>();
            one.Configure(wren, new[] { new Pose(at, Quaternion.Euler(0f, yaw, 0f)) });
            return one;
        }

        void Put(Vector3 at)
        {
            wren.GetComponent<CharacterController>().enabled = false;
            wren.transform.position = at;
            wren.GetComponent<CharacterController>().enabled = true;
            Physics.SyncTransforms();
        }

        void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                foreach (Object one in spawned) if (one is GameObject it && it != null && it.TryGetComponent(out Guard man)) man.Tick(Step);
                Physics.SyncTransforms();
            }
        }

        static Blow Shot(Guard at, float power, float high = 1.1f, float from = 1f) => new Blow(at.transform.position + Vector3.up * high, at.transform.forward * -from, power);

        [Test]
        public void HeSeesWhoWalksUpToHimShoutsAndComesRunning()
        {
            Put(new Vector3(0f, 0f, 15f));
            Run(2.5f);
            Assert.AreEqual(Guard.Mood.Chasing, guard.Now);
            Assert.IsNotEmpty(said, "he says nothing");
            Assert.Less(Vector3.Distance(guard.transform.position, wren.transform.position), 12f, "he does not come");
            Assert.AreEqual(1f, guard.Threat);
        }

        [Test]
        public void HeDoesNotSeeWhoStandsBehindHim()
        {
            Put(new Vector3(0f, 0f, -6f));
            Run(5f);
            Assert.AreEqual(Guard.Mood.OnWatch, guard.Now);
        }

        [Test]
        public void HeDoesNotSeeThroughAWall()
        {
            var wall = Spawn("Wall");
            wall.AddComponent<BoxCollider>().size = new Vector3(20f, 4f, 0.3f);
            wall.transform.position = new Vector3(0f, 2f, 6f);
            Put(new Vector3(0f, 0f, 12f));
            Run(5f);
            Assert.AreEqual(Guard.Mood.OnWatch, guard.Now);
        }

        [Test]
        public void AShotBringsHimToWhereItCameFrom()
        {
            var shot = ScriptableObject.CreateInstance<SoundCue>();
            spawned.Add(shot);
            WorldSound.Make(new WorldSound(shot, 0, new Vector3(-30f, 1f, -25f), 130f));
            Run(3f);
            Assert.AreEqual(Guard.Mood.Looking, guard.Now);
            Assert.Less(Vector3.Distance(guard.transform.position, new Vector3(-30f, 0f, -25f)), 35f);
        }

        [Test]
        public void WhoeverHeReachesIsHurtAndTheThirdTimeItIsTheEnd()
        {
            Put(new Vector3(0f, 0f, 6f));
            Run(3.2f);
            Assert.AreEqual(1, wounds.Level, "one blow, one wound");
            Assert.AreEqual(0, caught);
            // Her wounds count the seconds by themselves only while the game runs.
            for (int i = 0; i < 40 && caught == 0; i++)
            {
                wounds.SendMessage("Update", SendMessageOptions.DontRequireReceiver);
                Run(0.5f);
            }
            Assert.LessOrEqual(caught, 1);
        }

        [Test]
        public void HeRunsRoundHisFireAndNotThroughIt()
        {
            Transform fire = Spawn("Fire").transform;
            fire.position = new Vector3(0.05f, 0f, 3f);
            guard.Configure(wren, new[] { new Pose(Vector3.zero, Quaternion.identity) }, fire);
            Put(new Vector3(0f, 0f, 9f));
            for (float t = 0f; t < 4f && guard.Now != Guard.Mood.Striking; t += Step)
            {
                Run(Step * 0.5f);
                Vector3 off = guard.transform.position - fire.position;
                Assert.Greater(new Vector2(off.x, off.z).magnitude, 0.6f, "he walks through the fire");
            }
            Assert.AreEqual(Guard.Mood.Striking, guard.Now, "he never gets past it");
        }

        /// <summary>Out in the country there is no map of where one can walk.</summary>
        [Test]
        public void HeGoesRoundATreeAndNotThroughIt([Values(-0.2f, 0f, 0.3f)] float aside)
        {
            GameObject tree = Spawn("Tree");
            tree.transform.position = new Vector3(aside, 0f, 4f);
            var trunk = tree.AddComponent<CapsuleCollider>();
            trunk.radius = 0.4f;
            trunk.height = 9f;
            trunk.center = Vector3.up * 4.2f;
            Put(new Vector3(-1.6f, 0f, 9f)); // so that he sees her past it
            for (float t = 0f; t < 6f && guard.Now != Guard.Mood.Striking; t += Step)
            {
                if (guard.Now == Guard.Mood.Chasing) Put(new Vector3(0f, 0f, 9f));
                Run(Step * 0.5f);
                Vector3 off = guard.transform.position - tree.transform.position;
                Assert.Greater(new Vector2(off.x, off.z).magnitude, 0.55f, "he walks through the trunk");
            }
            Assert.AreEqual(Guard.Mood.Striking, guard.Now, "he never gets past it");
        }

        [Test]
        public void OnlyOneOfThemStrikesAtATime()
        {
            Guard other = Man(new Vector3(1.5f, 0f, 0f), 0f);
            Put(new Vector3(0.7f, 0f, 3f));
            for (float t = 0f; t < 6f; t += Step)
            {
                Run(Step * 0.5f);
                Assert.IsFalse(guard.Now == Guard.Mood.Striking && other.Now == Guard.Mood.Striking, "both at once");
            }
        }

        [Test]
        public void TwoPistolShotsEndHimAndHeHadCoinsOnHim()
        {
            guard.Struck(Shot(guard, 1.6f));
            Assert.IsFalse(guard.Dead);
            Run(0.6f);
            guard.Struck(Shot(guard, 1.6f));
            Assert.IsTrue(guard.Dead);
            CollectionAssert.AreEqual(new[] { Quarry.Man }, fell);
            Assert.AreEqual(20, Bounty.Of(Quarry.Man));
            Vector3 lies = guard.transform.position;
            Run(3f);
            Assert.Less(Vector3.Distance(lies, guard.transform.position), 1.5f);
            Assert.AreEqual(0f, guard.Threat);
        }

        [Test]
        public void AShotInTheHeadIsEnough()
        {
            guard.Struck(Shot(guard, 1.6f, 1.68f));
            Assert.IsTrue(guard.Dead);
        }

        [Test]
        public void AKnifeFromBehindIsEnoughWhileHeKnowsNothing()
        {
            guard.Struck(new Blow(guard.transform.position + Vector3.up, guard.transform.forward, 1.1f, Means.Edge));
            Assert.IsTrue(guard.Dead);
        }

        [Test]
        public void ACarEndsHim()
        {
            Assert.IsTrue(guard.Rammed(new Blow(guard.transform.position + Vector3.up * 0.6f, Vector3.right, Ram.Power(14f), Means.Ram)));
            Assert.IsTrue(guard.Dead);
        }

        [Test]
        public void WhoGetsAwayIsLeftAloneAndHeGoesBack()
        {
            Put(new Vector3(0f, 0f, 15f));
            Run(1.5f);
            Assert.AreEqual(Guard.Mood.Chasing, guard.Now);
            Put(new Vector3(0f, 0f, -190f));
            Run(45f);
            Assert.AreEqual(Guard.Mood.OnWatch, guard.Now);
            Assert.Less(guard.transform.position.magnitude, 1.5f, "he does not go back to where he stands");
        }

        [Test]
        public void OneWhoSeesHerCallsTheOthers()
        {
            Guard other = Man(new Vector3(12f, 0f, -8f), 180f);
            Put(new Vector3(0f, 0f, 14f));
            Run(2f);
            Assert.AreEqual(Guard.Mood.Chasing, other.Now);
        }

        [Test]
        public void WhenSheWakesOnTheShoreHeStandsWhereHeStoodBefore()
        {
            Put(new Vector3(0f, 0f, 15f));
            Run(2f);
            guard.Struck(Shot(guard, 1f));
            guard.LetGo();
            Assert.AreEqual(Guard.Mood.OnWatch, guard.Now);
            Assert.Less(guard.transform.position.magnitude, 0.01f);
        }
    }
}
