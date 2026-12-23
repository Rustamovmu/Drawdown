using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    public class RecorderCarrierTests
    {
        readonly List<GameObject> spawned = new List<GameObject>();
        RecorderCarrier carrier;
        TapeRecorder recorder;
        Transform player, hand;

        [SetUp]
        public void SetUp()
        {
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f));
            player = Spawn("Player").transform;
            player.gameObject.AddComponent<CharacterController>().center = Vector3.up;
            hand = Spawn("Hand").transform;
            hand.SetParent(player, false);
            hand.localPosition = new Vector3(0.3f, 0.9f, 0f);
            recorder = Spawn("Recorder").AddComponent<TapeRecorder>();
            carrier = player.gameObject.AddComponent<RecorderCarrier>();
            carrier.Configure(recorder, hand);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in spawned) if (go != null) Object.DestroyImmediate(go);
            spawned.Clear();
        }

        [Test]
        public void StartsInTheHandAndMovesWithThePlayer()
        {
            player.position = new Vector3(3f, 0f, 4f);
            Assert.IsTrue(carrier.Holding);
            Assert.Less(Vector3.Distance(hand.position, recorder.transform.position), 0.01f);
        }

        [Test]
        public void HangsAtHerSideFromTheStart()
        {
            hand.localPosition = Vector3.zero;
            carrier.Configure(recorder, hand);
            Assert.That(recorder.transform.position.y, Is.InRange(0.6f, 1.1f), "should hang by her hip, not lie at her feet");
            Assert.Greater(recorder.transform.position.x, 0.2f, "should be beside her, not inside her");
        }

        [Test]
        public void StaysWhereItWasPutDown()
        {
            carrier.PutDownOrPickUp();
            Vector3 spot = recorder.transform.position;
            player.position = new Vector3(0f, 0f, -8f);

            Assert.IsFalse(carrier.Holding);
            Assert.AreEqual(spot, recorder.transform.position);
            Assert.AreEqual(0f, spot.y, 0.02f, "not standing on the ground");
            Assert.Greater(spot.z, 0.3f, "should be in front of the player");
        }

        [Test]
        public void IsNotPushedThroughAWall()
        {
            Box(new Vector3(0f, 1f, 0.55f), new Vector3(4f, 2f, 0.1f));
            carrier.PutDownOrPickUp();
            Assert.IsFalse(carrier.Holding);
            Assert.Less(recorder.transform.position.z, 0.45f);
        }

        [Test]
        public void CannotBeReachedFromFarAway()
        {
            carrier.PutDownOrPickUp();
            Assert.IsTrue(carrier.WithinReach);
            player.position = new Vector3(0f, 0f, -8f);
            Assert.IsFalse(carrier.WithinReach);
            carrier.PutDownOrPickUp();
            Assert.IsFalse(carrier.Holding);
        }

        [Test]
        public void GoesBackInTheHandWhenPickedUp()
        {
            carrier.PutDownOrPickUp();
            carrier.PutDownOrPickUp();
            Assert.IsTrue(carrier.Holding);
            Assert.Less(Vector3.Distance(hand.position, recorder.transform.position), 0.01f);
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
