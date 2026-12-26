using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What it hears and what it does about it, on an empty plain with no body and no map.</summary>
    public class LamplighterTests
    {
        const float Step = 1f / 30f;
        static readonly float RunOnMud = NoiseModel.Radius(5f, Stance.Standing, Surface.Mud);
        static readonly float CrouchOnMud = NoiseModel.Radius(1f, Stance.Crouching, Surface.Mud);

        readonly List<Object> spawned = new List<Object>();
        Lamplighter it;
        Transform wren;
        SoundCue bark, itsStep;
        int caught;

        [SetUp]
        public void SetUp()
        {
            bark = Cue(30f);
            itsStep = Cue(22f);
            wren = Spawn("Wren").transform;
            wren.position = new Vector3(0f, 0f, -60f);
            it = Spawn("Lamplighter").AddComponent<Lamplighter>();
            it.enabled = false; // the tests move time along themselves
            it.Configure(wren, itsStep, new[] { new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, 0f), new Vector3(8f, 0f, 8f) });
            it.Caught += () => caught++;
            caught = 0;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        [Test]
        public void WalksFromLampToLampWhenNothingMakesASound()
        {
            var visited = new HashSet<int>();
            var lamps = new[] { new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, 0f), new Vector3(8f, 0f, 8f) };
            float fastest = 0f;
            Run(70f, () =>
            {
                for (int i = 0; i < 3; i++) if (Vector3.Distance(it.transform.position, lamps[i]) < 1f) visited.Add(i);
                fastest = Mathf.Max(fastest, it.Speed);
            });
            Assert.AreEqual(3, visited.Count, "it did not get round to every lamp");
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State);
            Assert.That(fastest, Is.InRange(0.5f, 1.4f), "it should be slow");
        }

        [Test]
        public void HearsHerRunButNotCreepPast()
        {
            Assert.Greater(RunOnMud, 8f);
            Sound(bark, new Vector3(0f, 0f, 6f), CrouchOnMud);
            Run(0.5f);
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State, "crouching should not be heard from 6 m");
            Sound(bark, new Vector3(0f, 0f, 6f), RunOnMud);
            Run(0.1f);
            Assert.AreNotEqual(Lamplighter.Mood.Patrolling, it.State, "running should be heard from 6 m");
        }

        [Test]
        public void StopsToListenToAFaintSoundThenGoesToLook()
        {
            var place = new Vector3(0f, 0f, 9f);
            Sound(bark, place, 11f);
            Run(0.7f);
            Assert.AreEqual(Lamplighter.Mood.Listening, it.State);
            Assert.Less(it.Speed, 0.2f, "it should stand still to listen");
            Run(2f);
            Assert.AreEqual(Lamplighter.Mood.Investigating, it.State);
            Run(12f);
            Assert.Less(Vector3.Distance(it.transform.position, place), 1.6f, "it never went to look");
        }

        [Test]
        public void HuntsALoudSoundAtOnceAndFast()
        {
            Sound(bark, new Vector3(0f, 0f, 12f), 30f);
            Assert.AreEqual(Lamplighter.Mood.Hunting, it.State);
            float fastest = 0f;
            Run(2.5f, () => fastest = Mathf.Max(fastest, it.Speed));
            Assert.That(fastest, Is.InRange(3f, 4.6f), "slower than she runs, faster than she walks");
        }

        [Test]
        public void ReelsWhenItIsHitAndThenComesForTheShot()
        {
            var shot = new Vector3(0f, 0f, 14f);
            Sound(bark, shot, 160f);
            it.Struck(new Blow(it.transform.position + Vector3.up, Vector3.back, 4f));
            Assert.AreEqual(Lamplighter.Mood.Reeling, it.State);
            Vector3 before = it.transform.position;
            wren.position = it.transform.position + Vector3.forward;
            Run(2.5f);
            Assert.AreEqual(Lamplighter.Mood.Reeling, it.State, "it got over that too soon");
            Assert.Less(Vector3.Distance(before, it.transform.position), 1.2f);
            Assert.AreEqual(0, caught, "it takes nobody while it reels");
            wren.position = new Vector3(0f, 0f, -60f);
            Run(3f);
            Assert.AreEqual(Lamplighter.Mood.Hunting, it.State);
            Run(3f);
            Assert.Less(Vector3.Distance(it.transform.position, shot), 4f, "it did not come for the shot");
        }

        [Test]
        public void EveryBlowBuysLessTimeThanTheLast()
        {
            float Reels()
            {
                it.Struck(new Blow(it.transform.position, Vector3.back, 4f));
                float t = 0f;
                while (it.State == Lamplighter.Mood.Reeling && t < 20f) { it.Tick(Step); t += Step; }
                return t;
            }
            float first = Reels(), second = Reels(), third = Reels();
            Assert.Less(second, first * 0.9f);
            Assert.Less(third, second * 0.95f);
            Assert.Greater(third, 0.4f, "a blow always does something");
        }

        [Test]
        public void WithoutItsLampItLosesHerForAWhile()
        {
            Sound(bark, new Vector3(0f, 0f, 14f), 160f);
            Run(1f);
            Assert.AreEqual(Lamplighter.Mood.Hunting, it.State);
            Assert.IsFalse(it.Unmarked);
            it.LampOut();
            Assert.AreEqual(Lamplighter.Mood.Dark, it.State);
            Assert.IsTrue(it.Unmarked, "without its lamp a bullet does nothing to it");
            wren.position = it.transform.position + it.transform.forward * 1.1f;
            for (int i = 0; i < 18; i++)
            {
                Sound(bark, wren.position, 30f);
                Run(1f);
            }
            Assert.AreEqual(Lamplighter.Mood.Dark, it.State);
            Assert.AreEqual(0, caught, "it cannot find her without its light");
            wren.position = new Vector3(0f, 0f, -60f);
            Run(4f);
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State, "it has lit it again");
        }

        [Test]
        public void NothingKillsIt()
        {
            for (int i = 0; i < 60; i++)
            {
                it.Struck(new Blow(it.transform.position, Vector3.back, 6f));
                Run(0.5f);
            }
            wren.position = new Vector3(0f, 0f, -60f);
            Run(12f);
            Assert.AreNotEqual(Lamplighter.Mood.Reeling, it.State);
        }

        [Test]
        public void ManyPelletsAreOneBlow()
        {
            for (int i = 0; i < 8; i++) it.Struck(new Blow(it.transform.position, Vector3.back, 0.6f));
            Run(3f);
            Assert.AreEqual(Lamplighter.Mood.Reeling, it.State);
            Run(6f);
            Assert.AreNotEqual(Lamplighter.Mood.Reeling, it.State);
        }

        [Test]
        public void IsBlindSoItGoesWhereTheSoundWasAndNotWhereSheIs()
        {
            var place = new Vector3(0f, 0f, 10f);
            wren.position = new Vector3(5f, 0f, 6f);
            Sound(bark, place, 30f);
            float closest = float.MaxValue;
            Run(3.5f, () => closest = Mathf.Min(closest, Vector3.Distance(it.transform.position, place)));
            Assert.Less(closest, 1.2f, "it did not reach the place the sound came from");
            Assert.AreEqual(0, caught, "it found her without hearing her");
        }

        [Test]
        public void LosesTrackAndGoesBackToItsRounds()
        {
            Sound(bark, new Vector3(0f, 0f, 10f), 30f);
            Run(4.5f);
            Assert.AreEqual(Lamplighter.Mood.Searching, it.State, "it should look about where the trail ends");
            Run(9f);
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State, "it never gave up");
        }

        [Test]
        public void TurnsToTheLouderOfTwoSounds()
        {
            var tape = new Vector3(-9f, 0f, 0f);
            Sound(bark, tape, 30f);
            Sound(bark, new Vector3(6f, 0f, 0f), 9f);
            Assert.Less(Vector3.Distance(it.Goal, tape), 0.1f, "a quiet step should not drown out a loud bark");
            Sound(bark, new Vector3(2.5f, 0f, 0f), 30f);
            Assert.Greater(it.Goal.x, 0f, "it should turn to something louder");
        }

        [Test]
        public void ARecordingLeadsItAwayFromHer()
        {
            var recorder = Spawn("Recorder").AddComponent<TapeRecorder>();
            recorder.enabled = false;
            recorder.transform.position = new Vector3(-100f, 0f, 0f);
            recorder.StartRecording();
            for (int i = 0; i < 6; i++)
            {
                Sound(bark, new Vector3(-99f, 0f, 0f), 30f);
                recorder.Tick(1f);
            }
            recorder.StopRecording();
            wren.position = new Vector3(5f, 0f, 0f);
            recorder.transform.position = new Vector3(-9f, 0f, 0f);
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State);

            recorder.TogglePlay();
            float nearestToHer = float.MaxValue;
            Run(5.5f, () =>
            {
                recorder.Tick(Step);
                nearestToHer = Mathf.Min(nearestToHer, Vector3.Distance(it.transform.position, wren.position));
            });
            Assert.Less(Vector3.Distance(it.transform.position, recorder.transform.position), 1.5f, "it was not fooled");
            Assert.Greater(nearestToHer, 3f, "it came towards her");
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void StandsOverTheRecorderForAsLongAsItPlays()
        {
            var place = new Vector3(0f, 0f, 5f);
            for (int i = 0; i < 20; i++)
            {
                WorldSound.Make(new WorldSound(bark, 0, place, 16f, fromTape: true));
                Run(1f);
                if (i > 4) Assert.Less(Vector3.Distance(it.transform.position, place), 1.5f, "it lost interest after " + i + " s");
            }
        }

        [Test]
        public void CatchesHerWhenItHearsHerCloseBy()
        {
            wren.position = new Vector3(0f, 0f, 6f);
            for (int i = 0; i < 20 && caught == 0; i++)
            {
                Sound(bark, wren.position, RunOnMud);
                Run(0.3f);
            }
            Assert.AreEqual(1, caught);
            Assert.AreEqual(Lamplighter.Mood.Taking, it.State);
            Run(0.5f);
            Assert.AreEqual(1, caught, "caught twice");
            wren.position = new Vector3(0f, 0f, -60f);
            Run(5f);
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State, "it should go back to its rounds");
        }

        [Test]
        public void WalksPastHerIfSheKeepsStill()
        {
            wren.position = new Vector3(4f, 0f, 1.6f); // beside its way to the next lamp
            bool passed = false;
            Run(20f, () => passed |= it.transform.position.x > 5f);
            Assert.IsTrue(passed, "it never came by");
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void TakesNoNoticeOfItsOwnStepsUnlessTheyComeOffATape()
        {
            Sound(itsStep, new Vector3(0f, 0f, 3f), 22f);
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State);
            WorldSound.Make(new WorldSound(itsStep, 0, new Vector3(0f, 0f, 3f), 12f, fromTape: true));
            Assert.AreNotEqual(Lamplighter.Mood.Patrolling, it.State, "there is only one of it, so it should wonder");
        }

        // ---- helpers ----

        void Run(float seconds, System.Action each = null)
        {
            for (int i = 0, n = Mathf.RoundToInt(seconds / Step); i < n; i++)
            {
                it.Tick(Step);
                each?.Invoke();
            }
        }

        static void Sound(SoundCue cue, Vector3 at, float carry) => WorldSound.Make(new WorldSound(cue, 0, at, carry));

        SoundCue Cue(float carry)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.carry = carry;
            spawned.Add(cue);
            return cue;
        }

        GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            spawned.Add(go);
            return go;
        }
    }
}
