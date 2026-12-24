using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What they say when they are ended, what a tape makes of it, and the names on the stone.</summary>
    public class LostTests
    {
        const float Step = 1f / 30f, Speaks = 4f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        readonly List<string> learned = new List<string>();
        Transform wren;
        Drowned one;
        LastWords last;
        TapeRecorder recorder;
        Roll roll;
        SoundCue words;
        int brokeOff;

        [SetUp]
        public void SetUp()
        {
            var plain = Spawn("Plain");
            plain.AddComponent<BoxCollider>().size = new Vector3(100f, 1f, 100f);
            plain.transform.position = Vector3.down * 0.5f;
            words = Cue("TomHadley", 14f, Speaks);
            one = Spawn("The Drowned 1").AddComponent<Drowned>();
            one.enabled = false;
            wren = Spawn("Wren").transform;
            wren.position = new Vector3(1f, 0f, 1f);
            one.Configure(wren, new SoundCue[0]);
            recorder = Spawn("Recorder").AddComponent<TapeRecorder>();
            recorder.enabled = false;
            recorder.transform.position = new Vector3(1.5f, 0f, 1f);
            roll = Spawn("Roll").AddComponent<Roll>();
            roll.enabled = false;
            roll.Configure(recorder);
            last = Spawn("Its voice").AddComponent<LastWords>();
            last.enabled = false;
            last.Configure(one, words, wren, roll);
            roll.Learned += who => learned.Add(who.Name);
            roll.BrokeOff += () => brokeOff++;
            brokeOff = 0;
            learned.Clear();
            heard.Clear();
            WorldSound.Made += heard.Add;
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        [Test]
        public void ItOnlySpeaksWhenItIsEnded()
        {
            Go(20f);
            Assert.IsEmpty(heard);
            End();
            Go(15f);
            Assert.AreEqual(2, heard.Count, "twice at once, so that she has time to press the key");
            Assert.IsTrue(heard.All(s => s.Cue == words && s.Echo), "the others may not come to it");
        }

        [Test]
        public void ItMurmursAgainWhenSheComesBackUntilSheHasItOnTape()
        {
            one.transform.position = new Vector3(4f, 0f, 3f);
            End();
            Go(15f);
            one.gameObject.SetActive(false); // the mud has it
            wren.position = new Vector3(60f, 0f, 0f);
            Go(90f);
            Assert.AreEqual(2, heard.Count, "nobody is there to hear it");
            wren.position = new Vector3(5f, 0f, 3f);
            Go(45f);
            Assert.That(heard.Count, Is.InRange(3, 5), "a name that was missed once is lost for ever");
            Assert.Less(Vector3.Distance(heard[heard.Count - 1].Position, new Vector3(4f, 0f, 3f)), 1.6f, "it is not where it fell");
            roll.Restore(new[] { "The Drowned 1" }, new string[0]);
            heard.Clear();
            Go(90f);
            Assert.IsEmpty(heard, "it has been heard. It may rest");
        }

        [Test]
        public void WhoFellOnAnotherEveningStillMurmurs()
        {
            one.Gone();
            Go(3f);
            Assert.IsEmpty(heard);
            Go(40f);
            Assert.That(heard.Count, Is.InRange(1, 3));
        }

        [Test]
        public void SomebodyElsesEndDoesNotMakeItSpeak()
        {
            var other = Spawn("The Drowned 2").AddComponent<Drowned>();
            other.enabled = false;
            other.Configure(wren, new SoundCue[0]);
            other.Struck(new Blow(Vector3.up, Vector3.forward, 9f));
            Go(15f);
            Assert.IsEmpty(heard);
        }

        [Test]
        public void ATapeOfItTellsHerWhoItWas()
        {
            End();
            recorder.StartRecording();
            Go(Speaks + 2.5f);
            recorder.StopRecording();
            Assert.IsEmpty(learned, "the tape has not been played yet");
            recorder.TogglePlay();
            Go(Speaks + 3f);
            CollectionAssert.AreEqual(new[] { Lost.Of("The Drowned 1").Name }, learned);
            CollectionAssert.AreEqual(new[] { "The Drowned 1" }, roll.Known);
            recorder.TogglePlay();
            Go(Speaks + 3f);
            Assert.AreEqual(1, learned.Count, "she knows that already");
        }

        [Test]
        public void WithoutATapeNobodyEverKnows()
        {
            End();
            Go(30f);
            Assert.IsEmpty(learned);
            Assert.IsEmpty(roll.Known);
        }

        [Test]
        public void HalfASentenceIsNotEnough()
        {
            End();
            recorder.StartRecording();
            Go(2.6f);
            recorder.StopRecording();
            Assert.AreSame(words, recorder.Current.Loudest, "she was too late in this test");
            recorder.TogglePlay();
            Go(Speaks + 3f);
            Assert.IsEmpty(learned);
            Assert.AreEqual(1, brokeOff, "nobody tells her why");
        }

        [Test]
        public void StoppingTheTapeInTheMiddleIsNotEnoughEither()
        {
            End();
            recorder.StartRecording();
            Go(Speaks + 2.5f);
            recorder.StopRecording();
            recorder.TogglePlay();
            Go(2.5f);
            recorder.TogglePlay();
            Go(Speaks);
            Assert.IsEmpty(learned);
        }

        [Test]
        public void WhatTheTapeSaysCanBeRead()
        {
            var said = new List<(string who, string words)>();
            void Note(string who, string what, float seconds)
            {
                said.Add((who, what));
                Assert.Greater(seconds, Speaks * 0.9f);
            }
            Roll.Speaks += Note;
            try
            {
                End();
                recorder.StartRecording();
                Go(Speaks + 2.5f);
                recorder.StopRecording();
                for (int i = 0; i < 2; i++)
                {
                    recorder.TogglePlay();
                    Go(Speaks + 3f);
                }
            }
            finally
            {
                Roll.Speaks -= Note;
            }
            Assert.AreEqual(2, said.Count);
            Assert.AreEqual("SOMEBODY", said[0].who, "she cannot know who that is yet");
            Assert.AreEqual(Lost.Of("The Drowned 1").Name, said[1].who);
            Assert.AreEqual(Lost.Of("The Drowned 1").Words, said[1].words);
        }

        [Test]
        public void TheNamesAreWrittenOnTheStoneOneAfterTheOther()
        {
            var (stone, hand) = Stone();
            stone.Tick(Step);
            Assert.IsFalse(hand.Open, "there is no name to write yet");

            roll.Restore(new[] { "The Drowned 1", "The stag" }, new string[0]);
            stone.Tick(Step);
            Assert.AreEqual("WRITE DOWN TOM HADLEY", hand.Words);
            hand.Use();
            Assert.IsTrue(stone.Writing);
            stone.Tick(Step);
            Assert.IsFalse(hand.Open, "her hand is busy");
            for (float t = 0f; t < 1f; t += Step) stone.Tick(Step);
            Assert.That(stone.Rows[0].Letters, Is.InRange(1, "TOM HADLEY".Length - 1), "it is there all at once");
            CollectionAssert.IsEmpty(roll.Written);
            for (float t = 0f; t < 6f; t += Step) stone.Tick(Step);
            Assert.IsFalse(stone.Writing);
            Assert.AreEqual("TOM HADLEY", stone.Rows[0].Words);
            Assert.GreaterOrEqual(stone.Rows[0].Letters, "TOM HADLEY".Length);
            CollectionAssert.AreEqual(new[] { "The Drowned 1" }, roll.Written);
            Assert.AreEqual("WRITE DOWN CAL HOLLIS", hand.Words);
            hand.Use();
            for (float t = 0f; t < 8f; t += Step) stone.Tick(Step);
            Assert.AreEqual("CAL HOLLIS", stone.Rows[1].Words);
            Assert.IsFalse(hand.Open);
        }

        [Test]
        public void OnAnotherEveningTheNamesStillStandThere()
        {
            var (stone, hand) = Stone();
            roll.Restore(new[] { "The stag", "The Drowned 1" }, new[] { "The stag" });
            stone.Tick(Step);
            Assert.AreEqual("CAL HOLLIS", stone.Rows[0].Words);
            Assert.GreaterOrEqual(stone.Rows[0].Letters, 10);
            Assert.AreEqual("WRITE DOWN TOM HADLEY", hand.Words);
        }

        // ---- helpers ----

        void End() => one.Struck(new Blow(Vector3.up, Vector3.forward, 9f));

        void Go(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                recorder.Tick(Step);
                last.Tick(Step);
                roll.Tick(Step);
            }
        }

        (Memorial, Usable) Stone()
        {
            var it = Spawn("Stone").AddComponent<Memorial>();
            it.enabled = false;
            var hand = it.gameObject.AddComponent<Usable>();
            var rows = Enumerable.Range(0, Lost.All.Length).Select(i =>
            {
                var row = Spawn("Row " + i).AddComponent<ChalkWriting>();
                row.Size(0.5f, 0.05f);
                return row;
            }).ToArray();
            it.Configure(roll, hand, rows);
            return (it, hand);
        }

        SoundCue Cue(string name, float carry, float seconds)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.name = name;
            cue.carry = carry;
            cue.clips = new[] { AudioClip.Create(name, (int)(8000 * seconds), 1, 8000, false) };
            spawned.Add(cue.clips[0]);
            spawned.Add(cue);
            return cue;
        }

        GameObject Spawn(string name)
        {
            var it = new GameObject(name);
            spawned.Add(it);
            return it;
        }
    }
}
