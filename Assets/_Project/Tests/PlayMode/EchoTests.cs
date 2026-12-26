using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Mood = Drawdown.Echo.Mood;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>It calls in the voice of somebody she knows. Whoever answers has told it where they are.</summary>
    public class EchoTests
    {
        const float Step = 1f / 20f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        readonly List<string> speakers = new List<string>();
        Transform wren, eyes;
        SoundCue odells, odellGoes, adas, adaGoes, breaks, hers, bark;
        Echo echo;
        int caught, broke;

        [SetUp]
        public void SetUp()
        {
            var plain = Spawn("Plain");
            plain.AddComponent<BoxCollider>().size = new Vector3(4000f, 1f, 4000f);
            plain.transform.position = Vector3.down * 0.5f;
            wren = Spawn("Wren").transform;
            eyes = Spawn("Eyes").transform;
            odells = Cue("Odell calls", 48f, 2);
            odellGoes = Cue("Odell goes", 40f, 1);
            adas = Cue("Ada calls", 48f, 2);
            adaGoes = Cue("Ada goes", 40f, 1);
            breaks = Cue("breaks", 45f, 1);
            hers = Cue("hers", 30f, 1);
            bark = Cue("bark", 30f, 1);
            Look(Vector3.forward);
            echo = TheEcho(3);
            heard.Clear();
            speakers.Clear();
            caught = broke = 0;
            WorldSound.Made += heard.Add;
            Echo.Speaks += Spoken;
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            Echo.Speaks -= Spoken;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
            map.Remove();
        }

        void Spoken(string who, string words, float seconds) => speakers.Add(who);

        // ---- it calls ----

        [Test]
        public void ItCallsFromWhereSheCannotSeeIt()
        {
            for (int seed = 1; seed < 12; seed++)
            {
                echo = TheEcho(seed);
                heard.Clear();
                UntilItCalls();
                WorldSound call = Calls().Last();
                Assert.IsTrue(call.Echo, "the others would come running");
                Assert.IsFalse(call.FromTape);
                Vector3 there = Footpath.Flat(call.Position - wren.position);
                Assert.That(there.magnitude, Is.InRange(13f, 31f));
                Assert.Greater(Vector3.Angle(eyes.forward, there), 50f, "it stands in front of her");
                Assert.Greater(call.LoudnessAt(wren.position), 0.2f, "she cannot hear it");
            }
        }

        [Test]
        public void ItWouldRatherStandBehindSomething()
        {
            var wall = Spawn("Wall");
            wall.AddComponent<BoxCollider>().size = new Vector3(60f, 5f, 0.4f);
            wall.transform.position = new Vector3(0f, 2.5f, -12f);
            Physics.SyncTransforms();
            DrawAMap();
            int behind = 0;
            for (int seed = 1; seed < 12; seed++)
            {
                echo = TheEcho(seed);
                UntilItCalls();
                if (echo.transform.position.z < -12f) behind++;
            }
            Assert.Greater(behind, 8);
        }

        [Test]
        public void TheFirstTimeItIsOdellAndHeOnlyAsksOnce()
        {
            UntilItCalls();
            Go(60f);
            Assert.AreEqual(Mood.Away, echo.Now);
            Assert.AreEqual(1, Calls().Count(s => s.Cue == odells));
            Assert.AreEqual(1, heard.Count(s => s.Cue == odellGoes), "it goes without a word");
            Assert.IsTrue(speakers.All(s => s == "ODELL?"), string.Join(", ", speakers));
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void WhoeverDoesNotAnswerIsLeftAlone()
        {
            echo.Before = true;
            for (int visit = 0; visit < 6; visit++)
            {
                UntilItCalls();
                heard.Clear();
                Go(90f, () => echo.Now == Mood.Away);
                Assert.AreEqual(Mood.Away, echo.Now, "it stays for ever");
                Assert.LessOrEqual(Calls().Count(), 3);
            }
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void WhatSheDoesQuietlyIsNoAnswer()
        {
            UntilItCalls();
            Go(4f);
            for (int i = 0; i < 12; i++)
            {
                WorldSound.Make(new WorldSound(hers, 0, wren.position, 4f)); // she walks
                Go(0.5f);
            }
            Assert.AreNotEqual(Mood.Coming, echo.Now);
        }

        [Test]
        public void SheHasAMomentToStopRunning()
        {
            UntilItCalls();
            Go(0.5f);
            Answer(wren.position);
            Assert.AreEqual(Mood.Calling, echo.Now, "nobody could stop as fast as that");
        }

        [Test]
        public void TheOthersDoNotCount()
        {
            UntilItCalls();
            Go(4f);
            WorldSound.Make(new WorldSound(bark, 0, wren.position, 60f));
            Assert.AreEqual(Mood.Calling, echo.Now, "it answers the dog");
        }

        // ---- it comes ----

        [Test]
        public void WhoeverAnswersIsFound()
        {
            UntilItCalls();
            Go(4f);
            Answer(wren.position);
            Assert.AreEqual(Mood.Coming, echo.Now);
            Go(40f, () => caught > 0);
            Assert.AreEqual(1, caught);
            Assert.IsTrue(echo.Lesson.Length == 2 && echo.Lesson.All(l => l.All(HandAlphabet.CanWrite)));
        }

        [Test]
        public void ItAlwaysShowsHerItsBack()
        {
            UntilItCalls();
            Go(4f);
            Answer(wren.position);
            int looked = 0;
            Go(40f, () =>
            {
                Vector3 there = Footpath.Flat(wren.position - echo.transform.position);
                if (echo.Now != Mood.Coming || there.magnitude < 1.5f) return echo.Now != Mood.Coming;
                Assert.Less(Vector3.Dot(echo.transform.forward, there.normalized), -0.85f, "one can see that it has no face");
                looked++;
                return false;
            });
            Assert.Greater(looked, 40);
            Assert.AreEqual(1, caught);
        }

        [Test]
        public void ItGoesWhereTheAnswerCameFromAndNotToHer()
        {
            UntilItCalls();
            Go(4f);
            Vector3 there = wren.position;
            Answer(there);
            wren.position += Vector3.right * 7f; // without a sound
            int before = Calls().Count();
            float nearest = 99f;
            Go(60f, () =>
            {
                nearest = Mathf.Min(nearest, Vector3.Distance(echo.transform.position, there));
                return Calls().Count() > before;
            });
            Assert.Less(nearest, 1.2f);
            Assert.Greater(Calls().Count(), before, "it does not ask again");
            Assert.Less(Vector3.Distance(Calls().Last().Position, there), 3f);
            Go(90f, () => echo.Now == Mood.Away);
            Assert.AreEqual(0, caught);
            Assert.AreEqual(Mood.Away, echo.Now);
        }

        [Test]
        public void ATapeThatIsThrownAwayIsAnAnswerToo()
        {
            UntilItCalls();
            Go(4f);
            Vector3 there = wren.position + Vector3.right * 9f;
            WorldSound.Make(new WorldSound(hers, 0, there, 20f, fromTape: true));
            Go(60f, () => Vector3.Distance(echo.transform.position, there) < 1.2f);
            Assert.Less(Vector3.Distance(echo.transform.position, there), 1.2f);
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void ItIsSlowerThanSheIsWhenSheRuns()
        {
            UntilItCalls();
            Go(4f);
            float fastest = 0f;
            Go(10f, () =>
            {
                Answer(wren.position);
                wren.position += Vector3.right * (3f * Step);
                fastest = Mathf.Max(fastest, echo.Speed);
                return false;
            });
            Assert.That(fastest, Is.InRange(2f, 4.2f)); // she runs at five
        }

        [Test]
        public void WhoeverWalksUpToItHasAnsweredToo()
        {
            UntilItCalls();
            Go(4f);
            Vector3 its = echo.transform.position;
            wren.position = its + (wren.position - its).normalized * 3f;
            Go(6f, () => caught > 0);
            Assert.AreEqual(1, caught);
        }

        // ---- its own voice ----

        /// <summary>From behind it could still be them, and the sight of a gun must not know better.</summary>
        [Test]
        public void NothingTellsWhatItIsBeforeItStandsStill()
        {
            Assert.IsTrue(echo.Unmarked, "it is not even there");
            UntilItCalls();
            Assert.IsTrue(echo.Unmarked, "that tells her where it calls from");
            Comes();
            Go(1.5f);
            Assert.IsTrue(echo.Unmarked, "and that it is nobody she knows");
            Tape(odells, echo.transform.position + Vector3.right * 6f);
            Assert.AreEqual(Mood.Still, echo.Now);
            Assert.IsFalse(echo.Unmarked, "now is the time to break it");
        }

        [Test]
        public void ItsOwnVoiceMakesItStandStill()
        {
            Comes();
            Go(1.5f);
            Tape(odells, echo.transform.position + Vector3.right * 6f);
            Assert.AreEqual(Mood.Still, echo.Now);
            Vector3 there = echo.transform.position;
            Go(4f, () => { Answer(wren.position); return false; });
            Assert.Less(Vector3.Distance(there, echo.transform.position), 0.6f, "it comes all the same");
            Look(Vector3.ProjectOnPlane(there - wren.position, Vector3.up) * -1f);
            Go(8f);
            Assert.AreEqual(Mood.Away, echo.Now, "it does not go when nobody looks");
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void SomebodyElsesVoiceDoesNot()
        {
            Comes();
            Go(1.5f);
            Tape(hers, echo.transform.position + Vector3.right * 6f);
            Assert.AreEqual(Mood.Coming, echo.Now);
        }

        [Test]
        public void ASoundThatNobodyRecordedIsNotItsVoiceEither()
        {
            Comes();
            Go(1.5f);
            WorldSound.Make(new WorldSound(null, 0, echo.transform.position + Vector3.right * 6f, 20f, fromTape: true));
            Assert.AreEqual(Mood.Coming, echo.Now);
        }

        [Test]
        public void WhileSheLooksAtItItStaysWhereItIs()
        {
            Comes();
            Tape(odells, echo.transform.position + Vector3.right * 4f);
            Go(30f, () => { Look(echo.transform.position - wren.position); return false; });
            Assert.AreNotEqual(Mood.Away, echo.Now, "it vanishes before her eyes");
        }

        [Test]
        public void WhileItListensToItselfItBreaks()
        {
            Comes();
            Tape(odells, echo.transform.position + Vector3.right * 4f);
            Go(0.5f);
            Hit(Means.Blunt, 2.4f);
            Assert.AreEqual(1, broke);
            Assert.AreEqual(Mood.Away, echo.Now);
            Assert.AreEqual(1, heard.Count(s => s.Cue == breaks), "nobody hears it break");
            heard.Clear();
            Go(420f);
            Assert.AreEqual(0, Calls().Count(), "it is whole again already");
            Go(800f, () => Calls().Any());
            Assert.IsTrue(Calls().Any(), "an echo cannot be killed for good");
        }

        [Test]
        public void FistsDoNotBreakIt()
        {
            Comes();
            Tape(odells, echo.transform.position + Vector3.right * 4f);
            Hit(Means.Fist, 1f);
            Assert.AreEqual(0, broke);
        }

        [Test]
        public void WhileItComesOneBlowOnlyStopsItForAMoment()
        {
            Comes();
            Hit(Means.Shot, 1.6f);
            Assert.AreEqual(Mood.Down, echo.Now);
            Assert.AreEqual(0, broke);
            Go(4f);
            Assert.AreNotEqual(Mood.Down, echo.Now);
            for (int i = 0; i < 4; i++) Hit(Means.Shot, 1.6f);
            Assert.AreEqual(1, broke, "nothing ever helps");
        }

        [Test]
        public void SheCanGetFreeOfIt()
        {
            UntilItCalls();
            Go(4f);
            Answer(wren.position);
            Go(40f, () => echo.Now == Mood.Taking);
            echo.ShakenOff();
            Assert.AreEqual(Mood.Down, echo.Now);
            Go(2f);
            Assert.Greater(Vector3.Distance(echo.transform.position, wren.position), 1.2f);
        }

        // ---- whose voice ----

        [Test]
        public void ItOnlyUsesTheVoicesSheKnows()
        {
            echo.Before = true;
            for (int visit = 0; visit < 6; visit++) Visit();
            CollectionAssert.DoesNotContain(speakers, "ADA?");
            echo.Knows = 2;
            for (int visit = 0; visit < 10; visit++) Visit();
            CollectionAssert.Contains(speakers, "ADA?");
            CollectionAssert.Contains(speakers, "ODELL?");
        }

        [Test]
        public void SoonerOrLaterItCallsWithHerOwn()
        {
            var said = new List<SoundCue> { Spoken("first"), Spoken("second") };
            echo.Hers = () => said;
            echo.Before = true;
            SoundCue taken = null;
            for (int visit = 0; visit < 12 && taken == null; visit++)
            {
                UntilItCalls();
                taken = Calls().Select(s => s.Cue).FirstOrDefault(c => c.spoken);
                if (taken == null) Go(90f, () => echo.Now == Mood.Away);
            }
            Assert.IsNotNull(taken, "it never does");
            CollectionAssert.Contains(speakers, "YOU?");
            Assert.AreSame(taken, echo.Borrowed);
            Go(4f);
            Answer(wren.position);
            Tape(taken, echo.transform.position + Vector3.right * 4f);
            Assert.AreEqual(Mood.Still, echo.Now, "it does not know its own voice");
        }

        [Test]
        public void TheFirstTimeItDoesNot()
        {
            var said = new List<SoundCue> { Spoken("first") };
            echo.Hers = () => said;
            UntilItCalls();
            Assert.IsFalse(Calls().Last().Cue.spoken);
        }

        // ---- when ----

        [Test]
        public void ItsHeadStaysOverTheSameShoulderWhileItsBodyTurns()
        {
            Assert.AreEqual(-90f, EchoBody.OverTheShoulder(0f, -90f), 0.01f);
            Assert.AreEqual(185f, EchoBody.OverTheShoulder(170f, -175f), 0.01f, "right behind it, left and right are the same");
            Assert.AreEqual(220f, EchoBody.OverTheShoulder(185f, -140f), 0.01f, "it swings all the way round through the front");
            Assert.AreEqual(-220f, EchoBody.OverTheShoulder(-185f, 140f), 0.01f);
            Assert.AreEqual(-60f, EchoBody.OverTheShoulder(200f, -60f), 0.01f, "even plaster does not go round for ever");
        }

        [Test]
        public void WhileItIsAwayThereIsNothingToBeAfraidOf()
        {
            Assert.AreEqual(float.MaxValue, Hunters.Nearest(wren.position));
            UntilItCalls();
            Assert.Less(Hunters.Nearest(wren.position), 32f);
            Go(90f, () => echo.Now == Mood.Away);
            Assert.AreEqual(float.MaxValue, Hunters.Nearest(wren.position));
        }

        [Test]
        public void ItOnlyComesWhenTheDirectorLeavesHerAlone()
        {
            var stalker = Spawn("Stalker").AddComponent<Stalker>();
            stalker.enabled = false;
            stalker.Configure(wren, eyes, hers, bark);
            var director = Spawn("Director").AddComponent<Director>();
            director.enabled = false;
            director.Configure(wren, eyes, new Drowned[0], stalker, null, 4);
            echo.Configure(wren, eyes, Guises(), breaks, new[] { bark }, director, null, 5);
            director.Watching = true;
            Go(200f); // the director stands still in its first mood
            Assert.AreEqual(Mood.Away, echo.Now, "nobody has warned her");
            director.Bold = true;
            UntilItCalls();
            for (float t = 0f; t < 120f && echo.Now != Mood.Away; t += Step)
            {
                director.Tick(Step);
                echo.Tick(Step);
                Assert.AreEqual(Director.Mood.Quiet, director.State, "two things at once");
            }
            Assert.AreEqual(Mood.Away, echo.Now);
        }

        [Test]
        public void WhenSheTalksToSomebodyItGoes()
        {
            var director = Spawn("Director").AddComponent<Director>();
            director.enabled = false;
            var stalker = Spawn("Stalker").AddComponent<Stalker>();
            stalker.enabled = false;
            stalker.Configure(wren, eyes, hers, bark);
            director.Configure(wren, eyes, new Drowned[0], stalker, null, 4);
            director.Watching = director.Bold = true;
            echo.Configure(wren, eyes, Guises(), breaks, new[] { bark }, director, null, 5);
            UntilItCalls();
            director.Watching = false; // a word over the radio is not somebody who stands beside her
            Go(3f);
            Assert.AreNotEqual(Mood.Away, echo.Now, "the radio has sent it away");
            director.Busy = true;
            Go(3f);
            Assert.AreEqual(Mood.Away, echo.Now);
        }

        // ---- helpers ----

        NavMeshDataInstance map;

        /// <summary>So that there is a way round the wall.</summary>
        void DrawAMap()
        {
            var solid = new List<NavMeshBuildSource>();
            var within = new Bounds(Vector3.zero, new Vector3(90f, 12f, 90f));
            NavMeshBuilder.CollectSources(within, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), solid);
            map = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), solid, within, Vector3.zero, Quaternion.identity));
        }

        void Visit()
        {
            UntilItCalls();
            Go(90f, () => echo.Now == Mood.Away);
        }

        void Comes()
        {
            UntilItCalls();
            Go(4f);
            Answer(wren.position);
            Assert.AreEqual(Mood.Coming, echo.Now);
        }

        void UntilItCalls()
        {
            int before = Calls().Count();
            Go(1500f, () => Calls().Count() > before);
            Assert.Greater(Calls().Count(), before, "it never calls");
        }

        IEnumerable<WorldSound> Calls() => heard.Where(s => s.Echo && s.Cue != odellGoes && s.Cue != adaGoes);

        void Answer(Vector3 from) => WorldSound.Make(new WorldSound(hers, 0, from, 30f));
        void Tape(SoundCue cue, Vector3 at) => WorldSound.Make(new WorldSound(cue, 0, at, 14f, fromTape: true));
        void Hit(Means with, float power) => echo.Struck(new Blow(echo.transform.position + Vector3.up, Vector3.forward, power, with, 0.3f));

        void Look(Vector3 there)
        {
            eyes.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(there, Vector3.up));
            eyes.position = wren.position + Vector3.up * 1.6f;
        }

        void Go(float seconds, Func<bool> until = null)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                if (until != null && until()) return;
                eyes.position = wren.position + Vector3.up * 1.6f;
                echo.Tick(Step);
            }
        }

        Echo.Guise[] Guises() => new[] { new Echo.Guise { who = "ODELL?", call = odells, goes = odellGoes }, new Echo.Guise { who = "ADA?", call = adas, goes = adaGoes } };

        Echo TheEcho(int seed)
        {
            if (echo != null) Object.DestroyImmediate(echo.gameObject);
            var it = Spawn("Echo").AddComponent<Echo>();
            it.enabled = false;
            it.Configure(wren, eyes, Guises(), breaks, new[] { bark }, null, null, seed);
            it.Caught += () => { caught++; it.LetGo(); };
            it.Broke += _ => broke++;
            return it;
        }

        SoundCue Spoken(string name)
        {
            SoundCue cue = Cue(name, 13f, 1);
            cue.spoken = true;
            return cue;
        }

        SoundCue Cue(string name, float carry, int takes)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.name = name;
            cue.carry = carry;
            cue.clips = new AudioClip[takes];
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
