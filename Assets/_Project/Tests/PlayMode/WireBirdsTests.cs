using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Mood = Drawdown.WireBirds.Mood;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>They sit on the wires, and they tell.</summary>
    public class WireBirdsTests
    {
        const float Step = 1f / 20f;
        const float High = 8.4f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        SoundCue scream, engine, steps;
        WireBirds birds;

        [SetUp]
        public void SetUp()
        {
            scream = Cue("SCREAM");
            engine = Cue("ENGINE");
            steps = Cue("STEPS");
            birds = Spawn("Birds").AddComponent<WireBirds>();
            var near = Enumerable.Range(0, 40).Select(i => new Vector3(-10f + i * 0.5f, High, 0f)).ToArray();
            var far = near.Select(p => p + Vector3.forward * 200f).ToArray();
            birds.Configure(new[] { new WireBirds.Flock { perches = near }, new WireBirds.Flock { perches = far } }, scream, new[] { engine });
            birds.enabled = false;
            WorldSound.Made += heard.Add;
            heard.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        [Test]
        public void WhoeverWalksUnderThemIsLetPass()
        {
            for (int i = 0; i < 40; i++) Noise(steps, new Vector3(-10f + i * 0.5f, 0f, 1f), 4f);
            Assert.AreEqual(Mood.Sitting, birds.Of(0));
            Assert.IsFalse(Screams().Any());
        }

        [Test]
        public void WhoeverRunsHasOneMomentToStop()
        {
            Noise(steps, Vector3.zero, 10.7f);
            Assert.AreEqual(Mood.Uneasy, birds.Of(0), "nobody could know that they have heard her");
            Assert.IsFalse(Screams().Any());
            Go(8f);
            Assert.AreEqual(Mood.Sitting, birds.Of(0), "they are never quiet again");
            Assert.IsFalse(Screams().Any());
        }

        [Test]
        public void WhoeverRunsOnIsToldOnFarAndWide()
        {
            Run(Vector3.zero);
            Assert.AreEqual(Mood.Screaming, birds.Of(0));
            WorldSound first = Screams().First();
            Assert.IsFalse(first.Echo, "nobody would come");
            Assert.Greater(first.Carry, 80f);
            Assert.Less(Footpath.Flat(first.Position).magnitude, 2f, "they come to the wrong place");
            Assert.AreEqual(Mood.Sitting, birds.Of(1), "the others are far away");
        }

        [Test]
        public void ATapeUnderTheWiresSendsThemToTheTape()
        {
            Vector3 there = new Vector3(6f, 0f, 3f);
            for (int i = 0; i < 6; i++)
            {
                WorldSound.Make(new WorldSound(engine, 0, there, 20f, fromTape: true));
                Go(0.4f);
            }
            Assert.IsTrue(Screams().Any());
            Assert.Less(Footpath.Flat(Screams().First().Position - there).magnitude, 2f);
        }

        [Test]
        public void AShotWakesThemAtOnce()
        {
            Noise(steps, new Vector3(0f, 1f, 30f), 130f);
            Assert.AreEqual(Mood.Screaming, birds.Of(0));
        }

        [Test]
        public void TheyKnowCars()
        {
            for (int i = 0; i < 20; i++) Noise(engine, Vector3.zero, 48f);
            Assert.AreEqual(Mood.Sitting, birds.Of(0));
        }

        [Test]
        public void WhatHasNoBodyDoesNotWakeThemNorDoTheirOwnScreams()
        {
            WorldSound.Make(new WorldSound(steps, 0, Vector3.zero, 90f, echo: true));
            Assert.AreEqual(Mood.Sitting, birds.Of(0));
            Run(new Vector3(0f, 0f, 200f));
            Go(12f);
            Assert.AreEqual(Mood.Sitting, birds.Of(0), "one flock wakes the next, and so on for ever");
        }

        [Test]
        public void TheyFlyUpAndComeBackToTheSameWire()
        {
            Vector3 perch = birds.Where(0, 7);
            Run(Vector3.zero);
            Go(3f);
            Assert.Greater(Vector3.Distance(perch, birds.Where(0, 7)), 2f, "they stay where they are");
            Go(60f);
            Assert.AreEqual(Mood.Sitting, birds.Of(0));
            Assert.Less(Vector3.Distance(perch, birds.Where(0, 7)), 0.01f);
            Assert.Less(Screams().Count(), 12);
        }

        [Test]
        public void AShotIntoThemBringsSomeDownAndTheyDoNotComeBack()
        {
            int before = birds.Alive(0);
            birds.Struck(0, new Blow(new Vector3(0f, High, 0f), Vector3.up, 0.7f));
            Assert.Less(birds.Alive(0), before);
            Assert.AreEqual(Mood.Screaming, birds.Of(0));
            Go(60f);
            Assert.Less(birds.Alive(0), before);
            for (int i = 0; i < 40; i++) birds.Struck(0, new Blow(birds.Where(0, i), Vector3.up, 0.7f));
            Go(60f);
            Assert.AreEqual(Mood.Gone, birds.Of(0), "somebody sits there still, as if nothing had happened");
            heard.Clear();
            Run(Vector3.zero);
            Assert.IsFalse(Screams().Any());
        }

        // ---- helpers ----

        IEnumerable<WorldSound> Screams() => heard.Where(s => s.Cue == scream);

        void Run(Vector3 at)
        {
            for (int i = 0; i < 8; i++) Noise(steps, at, 10.7f);
        }

        void Noise(SoundCue what, Vector3 at, float carry)
        {
            WorldSound.Make(new WorldSound(what, 0, at, carry));
            Go(0.3f);
        }

        void Go(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) birds.Tick(Step);
        }

        SoundCue Cue(string label)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.label = label;
            cue.clips = new AudioClip[1];
            spawned.Add(cue);
            return cue;
        }

        GameObject Spawn(string name)
        {
            var thing = new GameObject(name);
            spawned.Add(thing);
            return thing;
        }
    }
}
