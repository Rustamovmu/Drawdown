using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    public class PlayerMotorTests
    {
        const float Step = 1f / 60f;
        readonly List<GameObject> spawned = new List<GameObject>();
        PlayerMotor motor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Box("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f));
            var player = new GameObject("Player");
            spawned.Add(player);
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            motor = player.AddComponent<PlayerMotor>();
            yield return null;
            Simulate(0.5f, Vector2.zero);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in spawned) Object.DestroyImmediate(go);
            spawned.Clear();
        }

        [Test]
        public void WalksAtWalkingSpeed()
        {
            Assert.AreEqual(2.2f, DistanceCovered(1f, Vector2.up), 0.15f);
        }

        [Test]
        public void RunningDiagonallyIsNotFasterThanStraight()
        {
            float straight = DistanceCovered(1f, Vector2.up, run: true);
            float diagonal = DistanceCovered(1f, new Vector2(1f, 1f), run: true);
            Assert.AreEqual(straight, diagonal, 0.05f);
        }

        [Test]
        public void MovesRelativeToTheCamera()
        {
            Vector3 start = motor.transform.position;
            Simulate(1f, Vector2.up, yaw: 90f);
            Vector3 moved = motor.transform.position - start;
            Assert.Greater(moved.x, 1.9f);
            Assert.AreEqual(0f, moved.z, 0.05f);
        }

        [Test]
        public void HoldingRunWhileCrouchedStaysAtCrouchSpeed()
        {
            Simulate(0.2f, Vector2.zero, crouch: true);
            Assert.AreEqual(1.2f, DistanceCovered(1f, Vector2.up, run: true, crouch: true), 0.1f);
        }

        [Test]
        public void StaysCrouchedUnderALowCeilingAndStandsOnceClear()
        {
            Simulate(0.2f, Vector2.zero, crouch: true);
            var ceiling = Box("Ceiling", new Vector3(0f, 1.7f, 0f), new Vector3(4f, 1f, 4f));

            Simulate(0.2f, Vector2.zero);
            Assert.AreEqual(Stance.Crouching, motor.Stance, "stood up through the ceiling");

            ceiling.transform.position += Vector3.up * 5f;
            Physics.SyncTransforms();
            Simulate(0.2f, Vector2.zero);
            Assert.AreEqual(Stance.Standing, motor.Stance, "did not stand once there was room");
        }

        [Test]
        public void FallsToTheGroundAfterWalkingOffALedge()
        {
            Box("Ledge", new Vector3(20f, 0.25f, 0f), new Vector3(2f, 0.5f, 4f));
            Teleport(new Vector3(20f, 0.6f, 0f));
            Simulate(0.3f, Vector2.zero);
            Assert.Greater(motor.transform.position.y, 0.4f, "should start on top of the ledge");

            Simulate(2f, Vector2.right);
            Assert.AreEqual(0f, motor.transform.position.y, 0.1f);
        }

        [Test]
        public void MakesNoNoiseWhenStillOrPushingAgainstAWall()
        {
            Assert.AreEqual(0f, motor.NoiseRadius, 0.001f);
            Box("Wall", new Vector3(0f, 1f, 1.5f), new Vector3(6f, 2f, 1f));
            Simulate(2f, Vector2.up);
            Assert.AreEqual(0f, motor.NoiseRadius, 0.1f);
        }

        [Test]
        public void GravelUnderfootIsLouderThanRoad()
        {
            Simulate(0.5f, Vector2.up);
            float road = motor.NoiseRadius;
            var gravel = Box("Gravel", new Vector3(0f, -0.45f, 0f), new Vector3(60f, 1f, 60f));
            gravel.AddComponent<SurfaceTag>().surface = Surface.Gravel;
            Teleport(new Vector3(0f, 0.1f, 0f));
            Simulate(0.5f, Vector2.up);
            Assert.Greater(motor.NoiseRadius, road);
        }

        [Test]
        public void GapBetweenBoardsStillSoundsLikeWood()
        {
            Teleport(new Vector3(0f, 0.1f, 0f));
            Simulate(0.5f, Vector2.up);
            float road = motor.NoiseRadius;
            foreach (float side in new[] { -1f, 1f })
            {
                var board = Box("Board", new Vector3(side * 5.1f, 2f, 0f), new Vector3(10f, 0.1f, 60f));
                board.AddComponent<SurfaceTag>().surface = Surface.Wood;
            }
            Teleport(new Vector3(0f, 2.1f, 0f));
            Simulate(0.5f, Vector2.up);
            Assert.AreEqual(road * 1.25f, motor.NoiseRadius, 0.1f);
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

        void Teleport(Vector3 position)
        {
            var controller = motor.GetComponent<CharacterController>();
            controller.enabled = false;
            motor.transform.position = position;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        void Simulate(float seconds, Vector2 move, bool run = false, bool crouch = false, float yaw = 0f)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++) motor.Tick(move, run, crouch, yaw, Step);
        }

        float DistanceCovered(float seconds, Vector2 move, bool run = false, bool crouch = false)
        {
            Simulate(0.5f, Vector2.zero, crouch: crouch);
            Vector3 start = motor.transform.position;
            Simulate(seconds, move, run, crouch);
            Vector3 moved = motor.transform.position - start;
            moved.y = 0f;
            return moved.magnitude;
        }
    }
}
