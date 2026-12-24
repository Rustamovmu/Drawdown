using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Mood = Drawdown.Director.Mood;
using Sign = Drawdown.Director.Sign;

namespace Drawdown.Tests
{
    /// <summary>When something comes, where it comes from and when it leaves her alone, on an empty plain.</summary>
    public class FearTests
    {
        const float Step = 1f / 20f, Walks = 1.7f, StepEvery = 0.55f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        Transform wren, eyes;
        SoundCue hers, its, shot;
        Drowned[] visitors;
        Stalker stalker;
        Director director;
        float now, nextStep;
        Vector3 way;
        bool walking;
        int caught;

        [SetUp]
        public void SetUp()
        {
            var plain = Spawn("Plain");
            plain.AddComponent<BoxCollider>().size = new Vector3(60000f, 1f, 60000f);
            plain.transform.position = Vector3.down * 0.5f;
            wren = Spawn("Wren").transform;
            eyes = Spawn("Eyes").transform;
            hers = Cue("hers", 30f);
            its = Cue("its", 7f);
            shot = Cue("shot", 160f);
            stalker = Spawn("Stalker").AddComponent<Stalker>();
            stalker.enabled = false;
            stalker.Configure(wren, eyes, hers, its);
            visitors = Enumerable.Range(1, 6).Select(i => Visitor("Visitor " + i)).ToArray();
            now = nextStep = 0f;
            walking = true;
            way = Vector3.forward;
            caught = 0;
            Look(Vector3.forward);
            director = TheDirector(1);
            heard.Clear();
            WorldSound.Made += heard.Add;
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            Dread.Level = Dread.Mourning = 0f;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        // ---- the director ----

        [Test]
        public void OneLongScreamIsOneNoiseToTheDirector()
        {
            float once = UntilItIsUneasy(goesOn: true), often = UntilItIsUneasy(goesOn: false);
            Assert.Greater(once, often * 1.5f, "every moment of it counts again");
        }

        float UntilItIsUneasy(bool goesOn)
        {
            Object.DestroyImmediate(director.gameObject);
            director = TheDirector(1);
            float from = now, next = now;
            Go(200f, () =>
            {
                if (now >= next && now - from < 10f)
                {
                    WorldSound.Make(new WorldSound(shot, 0, wren.position, 66f, goesOn: goesOn && now > from + 0.1f));
                    next += 0.25f;
                }
                return director.State == Mood.Unease;
            });
            return now - from;
        }

        [Test]
        public void ItIsQuietThenUneasyAndOnlyThenSomethingComesAndAfterwardsThereIsRest()
        {
            var moods = new List<Mood> { director.State };
            Go(1200f, () =>
            {
                if (moods[moods.Count - 1] != director.State) moods.Add(director.State);
                if (director.State == Mood.Attack) RunAway();
                return moods.Count(m => m == Mood.Attack) == 3 && director.State == Mood.Rest;
            });
            Assert.AreEqual(Mood.Quiet, moods[0]);
            Assert.AreEqual(3, moods.Count(m => m == Mood.Attack), "nothing comes: " + string.Join(" ", moods));
            for (int i = 1; i < moods.Count; i++)
            {
                if (moods[i] == Mood.Unease) Assert.AreEqual(Mood.Quiet, moods[i - 1], "no peace before it");
                if (moods[i] == Mood.Attack) Assert.AreEqual(Mood.Unease, moods[i - 1], "it comes without a warning");
                if (moods[i] == Mood.Quiet) Assert.AreEqual(Mood.Rest, moods[i - 1]);
            }
        }

        [Test]
        public void ANewEveningBeginsWithoutTheFearOfTheLast()
        {
            Dread.Level = 0.7f;
            Dread.Mourning = 1f;
            var another = new GameObject("Another evening").AddComponent<Director>();
            Assert.AreEqual(0f, Dread.Level + Dread.Mourning, 0.001f, "the grief of the last evening is still there");
            Object.DestroyImmediate(another.gameObject);
        }

        [Test]
        public void NothingHappensAsLongAsTheStoryNeedsHer()
        {
            director.Watching = false;
            Go(900f, () => director.State != Mood.Quiet);
            Assert.AreEqual(Mood.Quiet, director.State);
            Assert.AreEqual(0f, Dread.Level);
        }

        [Test]
        public void BeforeAnybodyHasWarnedHerThereAreOnlySigns()
        {
            director.Bold = false;
            int uneasy = 0;
            var last = Mood.Quiet;
            Go(1500f, () =>
            {
                if (director.State != last && director.State == Mood.Unease) uneasy++;
                last = director.State;
                Assert.AreNotEqual(Mood.Attack, director.State);
                Assert.IsNull(director.With, "somebody stands there already");
                return false;
            });
            Assert.Greater(uneasy, 4, "she feels nothing at all");
        }

        [Test]
        public void AShotBringsThemSooner()
        {
            float Until(bool shooting, int seed)
            {
                director = TheDirector(seed);
                float began = now, next = now + 10f;
                Go(400f, () =>
                {
                    if (shooting && now > next)
                    {
                        next = now + 10f;
                        WorldSound.Make(new WorldSound(shot, 0, wren.position, shot.carry));
                    }
                    return director.State == Mood.Unease;
                });
                return now - began;
            }
            float quiet = Enumerable.Range(1, 5).Average(i => Until(false, i)), loud = Enumerable.Range(1, 5).Average(i => Until(true, i));
            Assert.Greater(quiet, 45f, "she has no time to breathe");
            Assert.Less(loud, quiet * 0.6f, $"every shot is a dinner bell ({loud:0} s, {quiet:0} s without)");
        }

        [Test]
        public void WhatTheOtherTownSoundsLikeDoesNotCallThem()
        {
            float began = now;
            Go(400f, () =>
            {
                WorldSound.Make(new WorldSound(shot, 0, wren.position, shot.carry, echo: true));
                return director.State == Mood.Unease;
            });
            Assert.Greater(now - began, 45f);
        }

        [Test]
        public void ItNeverComesInTheSamePlaceTwice()
        {
            // Up and down the same two hundred metres all evening.
            int came = 0;
            var last = Mood.Quiet;
            Go(6000f, () =>
            {
                if (Mathf.Abs(wren.position.z) > 100f) way = wren.position.z > 0f ? Vector3.back : Vector3.forward;
                if (director.State == Mood.Attack && last != Mood.Attack) came++;
                last = director.State;
                if (director.State == Mood.Attack) RunAway();
                return came >= 4;
            });
            Assert.GreaterOrEqual(came, 3, "it came only " + came + " times");
            Assert.AreEqual(came, director.Places.Count);
            for (int i = 0; i < director.Places.Count; i++)
                for (int k = 0; k < i; k++)
                    Assert.Greater(Vector3.Distance(director.Places[i], director.Places[k]), 39f, "it stood there before");
        }

        [Test]
        public void ItRemembersTheOtherEvenings()
        {
            // Everywhere within reach of this road something has already been.
            director.Remember(Enumerable.Range(-40, 100).Select(i => new Vector3(0f, 0f, i * 30f)));
            Go(900f, () => { Assert.AreNotEqual(Mood.Attack, director.State); return false; });
        }

        [Test]
        public void ItComesFromWhereSheIsNotLooking()
        {
            int came = 0;
            for (int seed = 1; seed < 20 && came < 6; seed++)
            {
                director = TheDirector(seed);
                Go(1200f, () => director.State == Mood.Attack);
                Assert.AreEqual(Mood.Attack, director.State);
                if (director.Shows == Sign.Figure) continue; // she has walked up to that one herself
                came++;
                Vector3 there = director.With.transform.position - wren.position;
                Assert.Greater(Vector3.Angle(eyes.forward, there), 75f, "she sees it appear");
                Assert.That(there.magnitude, Is.InRange(6f, 16f));
                Assert.IsTrue(director.With.gameObject.activeInHierarchy);
                director.With.gameObject.SetActive(false);
            }
            Assert.AreEqual(6, came);
        }

        [Test]
        public void SometimesThereWasNothing()
        {
            int alarms = 0, attacks = 0, inARow = 0, longest = 0;
            var last = Mood.Quiet;
            Go(9000f, () =>
            {
                if (last == Mood.Unease && director.State == Mood.Rest) { alarms++; longest = Mathf.Max(longest, ++inARow); }
                if (last == Mood.Unease && director.State == Mood.Attack) { attacks++; inARow = 0; }
                last = director.State;
                if (director.State == Mood.Attack) RunAway();
                return alarms + attacks >= 24;
            });
            Assert.That(alarms, Is.InRange(4, 14), $"{alarms} times nothing, {attacks} times something");
            Assert.LessOrEqual(longest, 2, "she stops believing in it");
        }

        [Test]
        public void TheFirstTimeThereIsNothingThere()
        {
            for (int seed = 1; seed < 6; seed++)
            {
                director = TheDirector(seed);
                Go(400f, () => director.State == Mood.Unease);
                Go(120f, () => director.State != Mood.Unease);
                Assert.AreEqual(Mood.Rest, director.State);
            }
        }

        [Test]
        public void AfterwardsItLeavesHerInPeaceHoweverLoudSheIs()
        {
            Attack();
            Vector3 from = wren.position;
            Go(120f, () => { RunAway(); return director.State == Mood.Rest; });
            Assert.AreEqual(Mood.Rest, director.State, "it does not give up");
            Assert.IsNull(director.With);
            Assert.Greater(Vector3.Distance(from, wren.position), 20f);
            float began = now;
            Go(300f, () =>
            {
                WorldSound.Make(new WorldSound(shot, 0, wren.position, shot.carry));
                return director.State != Mood.Rest;
            });
            Assert.Greater(now - began, 35f);
        }

        [Test]
        public void WhenSheKeepsStillAndDoesNotLookItGoesAway()
        {
            Attack();
            var it = director.With;
            walking = false;
            Go(1.5f);
            Vector3 stood = it.transform.position;
            Go(8f);
            Assert.AreEqual(stood, it.transform.position, "it may only move while she does");
            Assert.AreEqual(Mood.Attack, director.State);
            Go(40f, () => director.State == Mood.Rest);
            Assert.AreEqual(Mood.Rest, director.State);
            Assert.IsFalse(it.gameObject.activeInHierarchy, "it still stands there");
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void ADogThatBarksSomewhereDoesNotKeepItThere()
        {
            Attack();
            walking = false;
            float next = now;
            Go(40f, () =>
            {
                if (now > next)
                {
                    next = now + 4f;
                    WorldSound.Make(new WorldSound(shot, 0, wren.position + Vector3.right * 45f, 30f));
                }
                return director.State == Mood.Rest;
            });
            Assert.AreEqual(Mood.Rest, director.State, "it walks about behind her for ever");
        }

        [Test]
        public void AsLongAsSheLooksAtItItStaysThere()
        {
            Attack();
            var it = director.With;
            walking = false;
            Go(90f, () =>
            {
                Look(it.transform.position - wren.position);
                return director.State != Mood.Attack;
            });
            Assert.AreEqual(Mood.Attack, director.State, "it vanished before her eyes");
            Assert.IsTrue(it.gameObject.activeInHierarchy);
        }

        [Test]
        public void SheCannotSimplyWalkAwayFromIt()
        {
            Attack();
            var it = director.With;
            float before = Vector3.Distance(it.transform.position, wren.position);
            Go(3f);
            Assert.Less(Vector3.Distance(it.transform.position, wren.position), before - 1f, "it does not gain on her");
            Go(60f, () => caught > 0);
            Assert.AreEqual(1, caught, "it never reaches somebody who just walks on");
            Go(5f, () => director.State == Mood.Rest);
            Assert.AreEqual(Mood.Rest, director.State, "one attack at a time");
        }

        [Test]
        public void WhoHasBeenEndedDoesNotComeAgain()
        {
            var came = new List<string>();
            Go(9000f, () =>
            {
                if (director.State == Mood.Attack && !director.With.Dead)
                {
                    came.Add(director.With.name);
                    director.With.Struck(new Blow(director.With.transform.position + Vector3.up, wren.forward, 9f));
                }
                return came.Count == visitors.Length;
            });
            Assert.AreEqual(visitors.Length, came.Count);
            CollectionAssert.AllItemsAreUnique(came);
            Go(1500f, () => { Assert.AreNotEqual(Mood.Attack, director.State, "there is nobody left to come"); return false; });
        }

        [Test]
        public void WhoLiesThereStaysUntilTheMudHasIt()
        {
            Attack();
            var it = director.With;
            it.Struck(new Blow(it.transform.position + Vector3.up, wren.forward, 9f));
            Go(2f);
            Assert.AreEqual(Mood.Rest, director.State);
            Assert.IsTrue(it.gameObject.activeInHierarchy, "it is gone before it can say anything");
            Assert.Greater(Dread.Mourning, 0.5f, "nobody is sorry");
        }

        [Test]
        public void SomebodyFarAwayStandsThereAndIsGoneWhenSheLooksAgain()
        {
            int figures = 0;
            for (int seed = 1; seed < 40 && figures < 3; seed++)
            {
                director = TheDirector(seed);
                walking = true;
                Go(400f, () => director.State == Mood.Unease);
                Go(120f, () => director.State != Mood.Unease); // the first time there is nothing
                Go(400f, () => director.State == Mood.Unease);
                Go(4f, () => director.With != null);
                if (director.Shows != Sign.Figure || director.With == null) continue;
                figures++;
                var it = director.With;
                walking = false;
                Vector3 there = it.transform.position - wren.position;
                Assert.That(there.magnitude, Is.InRange(22f, 45f));
                Assert.Less(Vector3.Angle(eyes.forward, there), 50f, "she cannot see it");
                Look(there);
                Go(3f);
                Assert.IsTrue(it.gameObject.activeInHierarchy, "it goes while she looks");
                Look(-there);
                Go(2f);
                Assert.IsFalse(it.gameObject.activeInHierarchy, "it still stands there");
                Look(Vector3.forward);
            }
            Assert.AreEqual(3, figures, "nobody ever stands there");
        }

        [Test]
        public void WhoeverWalksUpToAFigureWakesIt()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                director = TheDirector(seed);
                Go(900f, () => director.Shows == Sign.Figure && director.With != null);
                if (director.With == null) continue;
                var it = director.With;
                Assert.AreEqual(Mood.Unease, director.State);
                int before = director.Places.Count;
                Go(60f, () =>
                {
                    way = Vector3.ProjectOnPlane(it.transform.position - wren.position, Vector3.up).normalized;
                    Look(way);
                    return director.State != Mood.Unease;
                });
                Assert.AreEqual(Mood.Attack, director.State);
                Assert.AreSame(it, director.With, "somebody else comes");
                Assert.AreEqual(before + 1, director.Places.Count, "it might stand there again");
                return;
            }
            Assert.Fail("nobody ever stands there");
        }

        [Test]
        public void AFigureThatGoesToSomeOtherNoiseIsNotAnAttack()
        {
            for (int seed = 1; seed < 40; seed++)
            {
                director = TheDirector(seed);
                walking = true;
                Go(900f, () => director.Shows == Sign.Figure && director.With != null);
                if (director.With == null) continue;
                walking = false;
                var it = director.With;
                Vector3 dog = it.transform.position + (it.transform.position - wren.position).normalized * 12f, stood = it.transform.position;
                Look(it.transform.position - wren.position);
                Go(3f, () => { WorldSound.Make(new WorldSound(shot, 0, dog, 20f)); return false; });
                Assert.Greater(Vector3.Distance(stood, it.transform.position), 1f, "it did not hear it in this test");
                Assert.AreEqual(Mood.Unease, director.State);
                Look(wren.position - it.transform.position);
                Go(2f);
                Assert.IsFalse(it.gameObject.activeInHierarchy, "it still wanders about");
                return;
            }
            Assert.Fail("nobody ever stands there");
        }

        [Test]
        public void TheFearGrowsAndGoesAgain()
        {
            Go(400f, () => director.State == Mood.Unease);
            Assert.Less(Dread.Level, 0.3f, "it comes all at once");
            Go(8f);
            Assert.Greater(Dread.Level, 0.3f);
            Go(120f, () => director.State == Mood.Rest);
            Go(15f);
            Assert.AreEqual(0f, Dread.Level, 0.001f, "it does not go");
        }

        // ---- steps ----

        [Test]
        public void SomebodyWalksWhenSheWalksAndStopsWhenSheStops()
        {
            Go(12f);
            stalker.Begin(8f);
            heard.Clear();
            Go(10f);
            int mine = heard.Count(s => s.Cue == hers), others = heard.Count(s => s.Cue == its);
            Assert.That(others, Is.InRange(mine - 2, mine + 1), "one step behind each of hers");
            Assert.IsTrue(heard.Where(s => s.Cue == its).All(s => s.Echo), "the others would walk towards it");
            walking = false;
            heard.Clear();
            Go(6f);
            Assert.LessOrEqual(heard.Count(s => s.Cue == its), 1, "it goes on when she has stopped");
        }

        [Test]
        public void TheStepsAreWhereSheWasAMomentAgo()
        {
            Go(12f);
            stalker.Begin(8f);
            heard.Clear();
            for (int turn = 0; turn < 3; turn++)
            {
                way = Quaternion.Euler(0f, 70f, 0f) * way;
                Look(way);
                Go(4f);
            }
            var steps = heard.Where(s => s.Cue == its).ToArray();
            Assert.Greater(steps.Length, 8);
            foreach (var step in steps) Assert.Less(heard.Where(s => s.Cue == hers).Select(s => Vector3.Distance(s.Position, step.Position)).Append(Vector3.Distance(step.Position, Vector3.ProjectOnPlane(step.Position, Vector3.right))).Min(), 1.2f, "it has left her way");
            Assert.That(Vector3.Distance(stalker.At, wren.position), Is.InRange(3f, 9f));
        }

        [Test]
        public void ItComesALittleNearerAllTheTime()
        {
            Go(15f);
            stalker.Begin(9f);
            Go(2f);
            float first = Vector3.Distance(stalker.At, wren.position);
            Go(15f);
            Assert.Less(Vector3.Distance(stalker.At, wren.position), first - 1.5f);
        }

        [Test]
        public void WhenSheLooksBackThereIsNothing()
        {
            Go(12f);
            stalker.Begin(8f);
            Go(3f);
            Look(-way);
            Go(0.5f);
            heard.Clear();
            Go(5f);
            Assert.AreEqual(0, heard.Count(s => s.Cue == its), "she would see who walks there");
        }

        [Test]
        public void NobodyFollowsHerBeforeItIsTime()
        {
            Go(10f);
            Assert.AreEqual(0, heard.Count(s => s.Cue == its));
            stalker.Begin(8f);
            Go(5f);
            stalker.End();
            heard.Clear();
            Go(5f);
            Assert.AreEqual(0, heard.Count(s => s.Cue == its));
        }

        // ---- helpers ----

        void Attack()
        {
            Go(3000f, () => director.State == Mood.Attack);
            Assert.AreEqual(Mood.Attack, director.State, "nothing comes");
            caught = 0;
        }

        /// <summary>At five metres a second for one step, on top of her walk.</summary>
        void RunAway() => wren.position += way * (3.3f * Step);

        void Look(Vector3 there)
        {
            eyes.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(there, Vector3.up));
            eyes.position = wren.position + Vector3.up * 1.6f;
        }

        void Go(float seconds, System.Func<bool> until = null)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                if (until != null && until()) return;
                now += Step;
                if (walking)
                {
                    wren.position += way * (Walks * Step);
                    if (now > nextStep)
                    {
                        nextStep = now + StepEvery;
                        WorldSound.Make(new WorldSound(hers, 0, wren.position, NoiseModel.Radius(Walks, Stance.Standing, Surface.Road)));
                    }
                }
                eyes.position = wren.position + Vector3.up * 1.6f;
                stalker.Tick(Step);
                director.Tick(Step);
                foreach (var one in visitors) if (one.gameObject.activeInHierarchy) one.Tick(Step);
            }
        }

        Director TheDirector(int seed)
        {
            if (director != null) Object.DestroyImmediate(director.gameObject);
            Dread.Level = Dread.Mourning = 0f;
            var it = Spawn("Director").AddComponent<Director>();
            it.enabled = false;
            it.Configure(wren, eyes, visitors, stalker, null, seed);
            it.Watching = it.Bold = true;
            return it;
        }

        Drowned Visitor(string name)
        {
            var one = Spawn(name).AddComponent<Drowned>();
            one.enabled = false;
            one.Configure(wren, new[] { its });
            one.Sharpen(Director.Ears, Director.Legs);
            one.Caught += () => { caught++; one.LetGo(); };
            one.gameObject.SetActive(false);
            return one;
        }

        SoundCue Cue(string name, float carry)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.name = name;
            cue.carry = carry;
            cue.clips = new AudioClip[1];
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
