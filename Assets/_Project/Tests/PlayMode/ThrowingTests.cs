using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    public class ThrowingTests
    {
        const float Step = 1f / 60f;
        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        RecorderCarrier carrier;
        TapeRecorder recorder;
        Transform player;
        SoundCue clatter;

        [SetUp]
        public void SetUp()
        {
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f));
            player = Spawn("Player").transform;
            player.gameObject.AddComponent<CharacterController>().center = Vector3.up;
            var hand = Spawn("Hand").transform;
            hand.SetParent(player, false);
            recorder = Spawn("Recorder").AddComponent<TapeRecorder>();
            recorder.enabled = false;
            clatter = ScriptableObject.CreateInstance<SoundCue>();
            clatter.carry = 12f;
            clatter.clips = new AudioClip[2];
            spawned.Add(clatter);
            carrier = player.gameObject.AddComponent<RecorderCarrier>();
            carrier.enabled = false;
            carrier.Configure(recorder, hand);
            carrier.Clatters(clatter);
            Physics.SyncTransforms();
            heard.Clear();
            WorldSound.Made += heard.Add;
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        [Test]
        public void LandsOnItsFeetAStonesThrowAway()
        {
            carrier.Throw(Vector3.forward);
            Run(4f);
            Assert.IsFalse(carrier.Holding);
            Assert.IsFalse(carrier.InFlight);
            Vector3 at = recorder.transform.position;
            Assert.That(at.z, Is.InRange(7f, 16f), "landed at " + at);
            Assert.AreEqual(0f, at.x, 0.7f);
            Assert.AreEqual(0f, at.y, 0.03f, "not lying on the ground");
            Assert.Greater(Vector3.Dot(recorder.transform.up, Vector3.up), 0.98f, "it should end up the right way round, or nobody can press the keys");
        }

        [Test]
        public void SwingsHerArmBeforeItLeavesHerHand()
        {
            carrier.Throw(Vector3.forward);
            Assert.IsTrue(carrier.Holding);
            float back = 0f;
            for (int i = 0; i < 60 && carrier.Holding; i++)
            {
                carrier.Tick(Step);
                back = Mathf.Min(back, carrier.Grip.position.z);
            }
            Assert.Less(back, -0.1f, "no swing");
            Assert.IsTrue(carrier.InFlight);
        }

        [Test]
        public void MakesANoiseWhereItLands()
        {
            carrier.Throw(Vector3.forward);
            Run(4f);
            var bang = heard.Single(s => s.Cue == clatter);
            Assert.AreEqual(12f, bang.Carry);
            Assert.Less(Vector3.Distance(bang.Position, recorder.transform.position), 4f);
            Assert.Greater(bang.Position.z, 5f);
        }

        [Test]
        public void DoesNotFlyThroughAWall()
        {
            Box(new Vector3(0f, 3f, 5f), new Vector3(20f, 6f, 0.3f));
            carrier.Throw(Vector3.forward);
            Run(4f);
            Assert.Less(recorder.transform.position.z, 4.86f);
            Assert.Greater(recorder.transform.position.z, 0.5f);
            Assert.AreEqual(0f, recorder.transform.position.y, 0.03f);
        }

        [Test]
        public void KeepsPlayingWhileItFlies()
        {
            recorder.StartRecording();
            recorder.Tick(1f);
            WorldSound.Make(new WorldSound(clatter, 0, recorder.transform.position, 12f));
            recorder.Tick(5f);
            recorder.StopRecording();
            recorder.TogglePlay();
            carrier.Throw(Vector3.forward);
            Run(1f);
            Assert.AreEqual(TapeRecorder.State.Playing, recorder.Mode);
        }

        [Test]
        public void ThrowingEndsTheRecording()
        {
            recorder.StartRecording();
            recorder.Tick(2f);
            carrier.Throw(Vector3.forward);
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
            Assert.AreEqual(2f, recorder.Current.Length, 0.01f);
        }

        [Test]
        public void CanBeFetchedAndThrownAgain()
        {
            carrier.Throw(Vector3.forward);
            Run(4f);
            carrier.Throw(Vector3.right);
            Run(1f);
            Assert.IsFalse(carrier.InFlight, "threw something she was not holding");
            player.position = recorder.transform.position - Vector3.forward;
            carrier.PutDownOrPickUp();
            Assert.IsTrue(carrier.Holding);
            carrier.Throw(Vector3.right);
            Run(4f);
            Assert.Greater(recorder.transform.position.x, 7f);
        }

        [Test]
        public void CannotBeCaughtInTheAir()
        {
            carrier.Throw(Vector3.forward);
            for (int i = 0; i < 60 && !carrier.InFlight; i++) carrier.Tick(Step);
            Assert.IsTrue(carrier.InFlight);
            Assert.IsFalse(carrier.WithinReach);
            carrier.PutDownOrPickUp();
            Assert.IsFalse(carrier.Holding);
        }

        [Test]
        public void ComesBackIfItFallsOutOfTheWorld()
        {
            player.position = new Vector3(0f, 0f, 38f);
            Physics.SyncTransforms();
            carrier.Throw(Vector3.forward);
            Run(12f);
            Assert.IsFalse(carrier.InFlight);
            Assert.IsTrue(carrier.Holding, "lost for ever at " + recorder.transform.position);
        }

        void Run(float seconds)
        {
            for (int i = 0, n = Mathf.RoundToInt(seconds / Step); i < n; i++) carrier.Tick(Step);
        }

        GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            spawned.Add(go);
            return go;
        }

        void Box(Vector3 centre, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(box);
            box.transform.position = centre;
            box.transform.localScale = size;
            Physics.SyncTransforms();
        }
    }
}
