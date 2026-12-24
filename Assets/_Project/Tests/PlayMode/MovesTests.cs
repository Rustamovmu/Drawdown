using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>Jumping, climbing, dodging and being knocked over, on an empty floor with boxes on it.</summary>
    public class MovesTests
    {
        const float Step = 1f / 60f;
        readonly List<GameObject> spawned = new List<GameObject>();
        PlayerMotor motor;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Box("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f));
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

        // ---- jumping ----

        [Test]
        public void SheJumpsAboutAsHighAsHerHipsAndComesDownAgain()
        {
            Assert.IsTrue(motor.Jump());
            Assert.That(Highest(1.2f, Vector2.zero), Is.InRange(0.7f, 1f));
            Assert.AreEqual(0f, Feet.y, 0.1f);
            Assert.IsFalse(motor.Airborne);
        }

        [Test]
        public void SheCannotJumpAgainInTheAir()
        {
            motor.Jump();
            Simulate(0.2f, Vector2.zero);
            Assert.IsTrue(motor.Airborne);
            Assert.IsFalse(motor.Jump());
        }

        [Test]
        public void ARunningJumpClearsAGapAndMakesNoStepsInTheAir()
        {
            Simulate(1f, Vector2.up, run: true);
            float from = Feet.z;
            motor.Jump();
            Simulate(0.3f, Vector2.up, run: true);
            Assert.AreEqual(0f, motor.NoiseRadius, "there is nothing under her to make a noise on");
            while (motor.Airborne) Simulate(Step, Vector2.up, run: true);
            Assert.That(Feet.z - from, Is.InRange(2.2f, 3.6f));
        }

        [Test]
        public void SheTellsHowFarSheFell()
        {
            float fell = -1f;
            motor.Landed += metres => fell = metres;
            Teleport(new Vector3(0f, 5f, 0f));
            Simulate(2f, Vector2.zero);
            Assert.AreEqual(5f, fell, 0.3f);
        }

        [Test]
        public void SheDoesNotJumpWhileSheCrouches()
        {
            Simulate(0.2f, Vector2.zero, crouch: true);
            Assert.IsFalse(motor.Jump());
        }

        // ---- climbing ----

        [Test]
        public void SheClimbsOntoAWallAsHighAsHerHead()
        {
            Box("Wall", new Vector3(0f, 0.8f, 2.5f), new Vector3(4f, 1.6f, 4f)); // its face is half a metre ahead
            Assert.IsTrue(motor.Jump());
            Assert.AreEqual(PlayerMotor.Act.Climbing, motor.Doing);
            Simulate(1.6f, Vector2.zero);
            Assert.AreEqual(PlayerMotor.Act.None, motor.Doing);
            Assert.AreEqual(1.6f, Feet.y, 0.1f);
            Assert.Greater(Feet.z, 0.6f);
        }

        [Test]
        public void SheClimbsOverAFenceAndDownTheOtherSide()
        {
            Box("Fence", new Vector3(0f, 0.6f, 0.6f), new Vector3(6f, 1.2f, 0.08f));
            Assert.IsTrue(motor.Jump());
            Simulate(1.6f, Vector2.zero);
            Assert.AreEqual(0f, Feet.y, 0.1f);
            Assert.Greater(Feet.z, 0.85f, "she is still on the same side of it");
        }

        [Test]
        public void SheOnlyJumpsAtAWallThatIsTooHigh()
        {
            Box("House", new Vector3(0f, 2f, 2.5f), new Vector3(4f, 4f, 4f));
            motor.Jump();
            Assert.AreNotEqual(PlayerMotor.Act.Climbing, motor.Doing);
            Simulate(1.2f, Vector2.up);
            Assert.AreEqual(0f, Feet.y, 0.1f);
            Assert.Less(Feet.z, 0.5f);
        }

        [Test]
        public void SheGoesThroughAnOpeningAndStaysLowWhereItIsLow()
        {
            Box("Under the window", new Vector3(0f, 0.5f, 1.6f), new Vector3(6f, 1f, 2.2f));
            Box("Over the window", new Vector3(0f, 3.15f, 1.6f), new Vector3(6f, 2f, 2.2f)); // 1.15 m high
            Assert.IsTrue(motor.Jump());
            Assert.AreEqual(PlayerMotor.Act.Climbing, motor.Doing);
            Simulate(1.6f, Vector2.zero);
            Assert.AreEqual(1f, Feet.y, 0.1f);
            Assert.AreEqual(Stance.Crouching, motor.Stance);
        }

        [Test]
        public void SheDoesNotClimbWhereThereIsNoRoomForHer()
        {
            Box("Shelf", new Vector3(0f, 0.6f, 2.5f), new Vector3(6f, 1.2f, 4f));
            Box("Next shelf", new Vector3(0f, 2.6f, 2.5f), new Vector3(6f, 2f, 4f)); // 0.4 m between them
            motor.Jump();
            Assert.AreNotEqual(PlayerMotor.Act.Climbing, motor.Doing);
        }

        [Test]
        public void SheStaysWhereSheIsPutInTheMiddleOfAClimb()
        {
            Box("Wall", new Vector3(0f, 0.8f, 2.5f), new Vector3(4f, 1.6f, 4f));
            motor.Jump();
            Simulate(0.3f, Vector2.zero);
            Teleport(new Vector3(20f, 0.05f, 20f));
            Simulate(0.1f, Vector2.zero);
            Assert.AreEqual(20f, motor.transform.position.x, 0.1f, "the wall has pulled her back");
            Simulate(1.4f, Vector2.zero);
            Assert.AreEqual(20f, Feet.x, 0.1f);
            Assert.AreEqual(0f, Feet.y, 0.1f);
            Assert.AreEqual(1.7f, Walks(), 0.2f);
        }

        // ---- dodging ----

        [Test]
        public void SheDodgesTheWaySheIsGoing()
        {
            Assert.IsTrue(motor.Dodge(Vector2.right, 0f));
            Assert.IsTrue(motor.Slips, "nothing gets hold of her now");
            Simulate(1f, Vector2.zero);
            Assert.That(Feet.x, Is.InRange(2.4f, 3.8f));
            Assert.AreEqual(0f, Feet.z, 0.1f);
            Assert.IsFalse(motor.Slips);
        }

        [Test]
        public void WithoutAWayToGoSheDodgesBackwards()
        {
            motor.Dodge(Vector2.zero, 0f);
            Simulate(1f, Vector2.zero);
            Assert.Less(Feet.z, -2f);
        }

        [Test]
        public void SheCannotDodgeAllTheTime()
        {
            motor.Dodge(Vector2.up, 0f);
            Simulate(0.3f, Vector2.zero);
            Assert.IsFalse(motor.Dodge(Vector2.up, 0f));
            Simulate(1.2f, Vector2.zero);
            Assert.IsTrue(motor.Dodge(Vector2.up, 0f));
        }

        [Test]
        public void ADodgeEndsAtAWall()
        {
            Box("Wall", new Vector3(0f, 1.5f, 2.5f), new Vector3(8f, 3f, 1f));
            motor.Dodge(Vector2.up, 0f);
            Simulate(1f, Vector2.zero);
            Assert.Less(Feet.z, 1.8f);
        }

        // ---- being thrown about ----

        [Test]
        public void KnockedOverSheFliesFallsAndGetsUpAgain()
        {
            motor.KnockOver(Vector3.right * 5f);
            Assert.AreEqual(PlayerMotor.Act.Down, motor.Doing);
            Simulate(0.8f, Vector2.up, run: true);
            Assert.That(Feet.x, Is.InRange(0.8f, 4f));
            Assert.AreEqual(0f, Feet.z, 0.05f, "she cannot run while she lies there");
            Assert.IsFalse(motor.Jump());
            Simulate(2f, Vector2.zero);
            Assert.AreEqual(PlayerMotor.Act.None, motor.Doing);
        }

        [Test]
        public void ALimpMakesHerSlower()
        {
            float well = Runs();
            motor.Limp = 1;
            float hurt = Runs();
            motor.Limp = 2;
            float badly = Runs();
            Assert.AreEqual(5f, well, 0.2f);
            Assert.That(hurt, Is.InRange(3.1f, 3.7f), "she can still get away from most things");
            Assert.That(badly, Is.InRange(2.2f, 2.7f));
        }

        // ---- helpers ----

        Vector3 Feet => motor.transform.position;

        float Walks() => Goes(false);
        float Runs() => Goes(true);

        float Goes(bool run)
        {
            Teleport(new Vector3(0f, 0.05f, -30f));
            Simulate(0.8f, Vector2.up, run);
            float from = Feet.z;
            Simulate(1f, Vector2.up, run);
            return Feet.z - from;
        }

        float Highest(float seconds, Vector2 move)
        {
            float most = 0f;
            for (float t = 0f; t < seconds; t += Step)
            {
                Simulate(Step, move);
                most = Mathf.Max(most, Feet.y);
            }
            return most;
        }

        void Box(string name, Vector3 centre, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = centre;
            box.transform.localScale = size;
            spawned.Add(box);
            Physics.SyncTransforms();
        }

        void Teleport(Vector3 position)
        {
            var controller = motor.GetComponent<CharacterController>();
            controller.enabled = false;
            motor.transform.position = position;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        void Simulate(float seconds, Vector2 move, bool run = false, bool crouch = false)
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt(seconds / Step));
            for (int i = 0; i < steps; i++) motor.Tick(move, run, crouch, 0f, Step);
        }
    }
}
