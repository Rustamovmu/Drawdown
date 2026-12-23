using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    public class DogTests
    {
        const float Step = 1f / 60f;
        readonly List<WorldSound> heard = new List<WorldSound>();
        Dog dog;
        SoundCue bark;

        [SetUp]
        public void SetUp()
        {
            bark = ScriptableObject.CreateInstance<SoundCue>();
            dog = new GameObject("Dog").AddComponent<Dog>();
            dog.enabled = false; // the tests move time along themselves
            dog.transform.position = new Vector3(20f, 0f, 5f);
            dog.Configure(bark);
            heard.Clear();
            WorldSound.Made += heard.Add;
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            Object.DestroyImmediate(dog.gameObject);
            Object.DestroyImmediate(bark);
        }

        [Test]
        public void BarksOftenEnoughToRecord()
        {
            for (int tenSeconds = 0; tenSeconds < 6; tenSeconds++)
            {
                heard.Clear();
                Run(10f);
                Assert.GreaterOrEqual(heard.Count, 2);
                Assert.IsTrue(heard.All(s => s.Cue == bark && !s.FromTape));
                Assert.Less(Vector3.Distance(heard[0].Position, dog.transform.position), 1.5f);
            }
        }

        [Test]
        public void StopsToListenWhenItHearsItselfOnTape()
        {
            PlayTape(metresAway: 6f);
            Assert.IsTrue(dog.IsListening);
            heard.Clear();
            Run(1.5f);
            Assert.IsEmpty(heard, "should be quiet while it listens");
        }

        [Test]
        public void AnswersTheTapeAfterListening()
        {
            PlayTape(metresAway: 6f);
            heard.Clear();
            Run(3.5f);
            Assert.IsFalse(dog.IsListening);
            Assert.IsNotEmpty(heard);
        }

        [Test]
        public void TakesNoNoticeOfATapeTooFarAwayToHear()
        {
            PlayTape(metresAway: 13f);
            Assert.IsFalse(dog.IsListening);
        }

        [Test]
        public void DoesNotFoolItselfWithItsOwnBark()
        {
            for (int i = 0; i < 20 * 60; i++)
            {
                dog.Tick(Step);
                Assert.IsFalse(dog.IsListening);
            }
            Assert.IsNotEmpty(heard);
        }

        void PlayTape(float metresAway) =>
            WorldSound.Make(new WorldSound(bark, 0, dog.transform.position + Vector3.forward * metresAway, 12f, fromTape: true));

        void Run(float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++) dog.Tick(Step);
        }
    }
}
