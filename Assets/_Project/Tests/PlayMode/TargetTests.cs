using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>What one shoots at when nothing is after one: tins that fly, and steel that rings.</summary>
    public class TargetTests
    {
        readonly List<GameObject> made = new List<GameObject>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        SoundCue ring, clatter;

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            WorldSound.Made += heard.Add;
            ring = ScriptableObject.CreateInstance<SoundCue>();
            clatter = ScriptableObject.CreateInstance<SoundCue>();
            ring.carry = 70f;
            clatter.carry = 20f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            WorldSound.Made -= heard.Add;
            heard.Clear();
            foreach (GameObject one in made) Object.Destroy(one);
            made.Clear();
        }

        GameObject Make(string name, Vector3 at)
        {
            var thing = new GameObject(name);
            thing.transform.position = at;
            made.Add(thing);
            return thing;
        }

        Tin ATin()
        {
            GameObject floor = Make("Floor", new Vector3(0f, -0.5f, 0f)), rail = Make("Rail", new Vector3(0f, 0.95f, 0f));
            floor.AddComponent<BoxCollider>().size = new Vector3(40f, 1f, 40f);
            rail.AddComponent<BoxCollider>().size = new Vector3(3f, 0.1f, 0.24f);
            var tin = Make("Tin", new Vector3(0f, 1.001f, 0f));
            var box = tin.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.0575f, 0f);
            box.size = new Vector3(0.072f, 0.115f, 0.072f);
            tin.AddComponent<Rigidbody>().mass = 0.06f;
            var it = tin.AddComponent<Tin>();
            it.Configure(clatter);
            return it;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += 1f / 30f) yield return null;
        }

        [UnityTest]
        public IEnumerator ATinStaysOnTheRailUntilItIsHit()
        {
            Tin tin = ATin();
            yield return Wait(2f);
            Assert.IsFalse(tin.Fell);
            Assert.Less((tin.transform.position - new Vector3(0f, 1f, 0f)).magnitude, 0.03f);
        }

        [UnityTest]
        public IEnumerator AShotSendsItFlyingTheWayTheShotWentAndItClatters()
        {
            Tin tin = ATin();
            yield return Wait(0.3f);
            for (int i = 0; i < 9; i++) tin.Struck(new Blow(tin.transform.position + Vector3.up * 0.06f, Vector3.forward, 0.7f)); // a shotgun
            yield return Wait(1.5f);
            Assert.IsTrue(tin.Fell);
            Assert.Greater(tin.transform.position.z, 0.8f);
            Assert.Less(tin.transform.position.z, 12f, "it is not a cannonball");
            Assert.AreEqual(1, heard.Count(s => s.Cue == clatter));
        }

        [UnityTest]
        public IEnumerator ItCanBeStoodUpAgain()
        {
            Tin tin = ATin();
            yield return Wait(0.3f);
            tin.Struck(new Blow(tin.transform.position, Vector3.forward, 1.6f));
            yield return Wait(1f);
            tin.StandsUp();
            yield return Wait(1f);
            Assert.IsFalse(tin.Fell);
            Assert.Less((tin.transform.position - new Vector3(0f, 1f, 0f)).magnitude, 0.03f);
            Assert.Less(Vector3.Angle(tin.transform.up, Vector3.up), 2f);
        }

        SteelPlate APlate()
        {
            var it = Make("Plate", new Vector3(0f, 1.5f, 0f)).AddComponent<SteelPlate>();
            it.Configure(ring);
            return it;
        }

        [UnityTest]
        public IEnumerator SteelRingsAndSwingsAwayFromTheShotAndComesToRest()
        {
            SteelPlate plate = APlate();
            plate.Struck(new Blow(new Vector3(0f, 0.9f, 0f), Vector3.forward, 1.6f));
            WorldSound rang = heard.Single(s => s.Cue == ring);
            Assert.AreEqual(70f, rang.Carry);
            Assert.IsFalse(rang.Echo, "whatever hunts hears it");
            float most = 0f, back = 0f;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                float along = Vector3.Dot(plate.transform.rotation * Vector3.down, Vector3.forward);
                most = Mathf.Max(most, along);
                back = Mathf.Min(back, along);
            }
            Assert.That(most, Is.InRange(0.15f, 0.9f), "how far it swings away from her");
            Assert.Less(back, -0.05f, "it does not swing back");
            yield return Wait(9f);
            Assert.Less(Vector3.Angle(plate.transform.up, Vector3.up), 1f, "it swings for ever");
        }

        [Test]
        public void AShotgunRingsItOnceAndNotNineTimes()
        {
            SteelPlate plate = APlate();
            for (int i = 0; i < 9; i++) plate.Struck(new Blow(new Vector3(0f, 0.9f, 0f), Vector3.forward, 0.7f));
            Assert.AreEqual(1, heard.Count(s => s.Cue == ring));
        }

        [UnityTest]
        public IEnumerator AHeavyRifleSwingsItFurtherThanAPistol()
        {
            float[] far = new float[2];
            for (int k = 0; k < 2; k++)
            {
                SteelPlate plate = APlate();
                plate.Struck(new Blow(new Vector3(0f, 0.9f, 0f), Vector3.forward, k == 0 ? 1.6f : 4.5f));
                for (int i = 0; i < 40; i++)
                {
                    yield return null;
                    far[k] = Mathf.Max(far[k], Vector3.Angle(plate.transform.up, Vector3.up));
                }
            }
            Assert.Greater(far[1], far[0] * 1.3f);
            Assert.Less(far[1], 85f, "it would hit the pipe");
        }
    }
}
