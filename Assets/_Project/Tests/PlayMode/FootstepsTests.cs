using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    public class FootstepsTests
    {
        const float Step = 1f / 60f;
        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        PlayerMotor motor;
        Footsteps steps;
        SoundCue cue;
        SurfaceTag floor;

        [SetUp]
        public void SetUp()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            floor = ground.AddComponent<SurfaceTag>();
            spawned.Add(ground);
            var player = new GameObject("Player", typeof(CharacterController));
            spawned.Add(player);
            motor = player.AddComponent<PlayerMotor>();
            cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.clips = new AudioClip[Footsteps.TakesPerSurface * System.Enum.GetValues(typeof(Surface)).Length];
            spawned.Add(cue);
            steps = player.AddComponent<Footsteps>();
            steps.Configure(cue);
            Physics.SyncTransforms();
            heard.Clear();
            WorldSound.Made += heard.Add;
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            foreach (var thing in spawned) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        [Test]
        public void AStepIsHeardAsFarAwayAsTheNoiseSheMakes()
        {
            Walk(Vector2.up, run: true);
            steps.Land(motor.transform.position);
            Assert.AreEqual(1, heard.Count);
            Assert.AreEqual(motor.NoiseRadius, heard[0].Carry, 0.01f);
            Assert.Greater(heard[0].Carry, 9f);
            Assert.AreSame(cue, heard[0].Cue);
            Assert.IsFalse(heard[0].FromTape);
        }

        [Test]
        public void StandingStillMakesNoSound()
        {
            Walk(Vector2.zero);
            steps.Land(motor.transform.position);
            Assert.IsEmpty(heard);
        }

        [Test]
        public void SneakingDownAKerbIsNotALanding()
        {
            var kerb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            kerb.transform.position = new Vector3(0f, 0.15f, 0f);
            kerb.transform.localScale = new Vector3(2f, 0.3f, 2f);
            spawned.Add(kerb);
            Put(new Vector3(0f, 0.38f, 0.5f));
            for (int i = 0; i < 120; i++) motor.Tick(Vector2.up, false, true, 0f, Step);
            Assert.Less(motor.transform.position.y, 0.15f, "she is still up there");
            Assert.IsEmpty(heard);
        }

        [Test]
        public void BeingSetDownIsNotALanding()
        {
            Put(new Vector3(0f, 0.3f, 0f));
            motor.Rest();
            Walk(Vector2.zero);
            Assert.IsEmpty(heard);
        }

        [Test]
        public void ComingDownAfterAJumpIsHeard()
        {
            Walk(Vector2.zero);
            heard.Clear();
            Assert.IsTrue(motor.Jump());
            Assert.IsEmpty(heard, "not before she is down again");
            Walk(Vector2.zero);
            Assert.AreEqual(1, heard.Count);
            Assert.That(heard[0].Carry, Is.InRange(5f, 14f));
        }

        [Test]
        public void ARollIsHeardButNotFar()
        {
            Walk(Vector2.zero);
            heard.Clear();
            motor.Dodge(Vector2.up, 0f);
            Assert.AreEqual(1, heard.Count);
            Assert.That(heard[0].Carry, Is.InRange(3f, 7f));
        }

        [Test]
        public void EveryGroundHasItsOwnSound([Values] Surface surface)
        {
            floor.surface = surface;
            Walk(Vector2.up);
            for (int i = 0; i < 12; i++) steps.Land(motor.transform.position);
            foreach (var sound in heard) Assert.AreEqual((int)surface, sound.Take / Footsteps.TakesPerSurface);
            Assert.AreEqual(12, heard.Count);
        }

        [Test]
        public void RunningSoundsLikeRunning([Values] bool run)
        {
            Walk(Vector2.up, run);
            for (int i = 0; i < 20; i++) steps.Land(motor.transform.position);
            foreach (var sound in heard) Assert.AreEqual(run, sound.Take % Footsteps.TakesPerSurface >= Footsteps.WalkingTakes);
            for (int i = 1; i < heard.Count; i++) Assert.AreNotEqual(heard[i - 1].Take, heard[i].Take, "the same step twice running");
        }

        void Put(Vector3 at)
        {
            var body = motor.GetComponent<CharacterController>();
            body.enabled = false;
            motor.transform.position = at;
            body.enabled = true;
            Physics.SyncTransforms();
        }

        void Walk(Vector2 way, bool run = false)
        {
            for (int i = 0; i < 90; i++) motor.Tick(way, run, false, 0f, Step);
        }
    }
}
