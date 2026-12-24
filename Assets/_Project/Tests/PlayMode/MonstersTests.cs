using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What the Drowned, the stag and the hill do, on an empty plain with no bodies and no map.</summary>
    public class MonstersTests
    {
        const float Step = 1f / 30f;
        static readonly float RunOnMud = NoiseModel.Radius(5f, Stance.Standing, Surface.Mud);
        static readonly float WalkOnMud = NoiseModel.Radius(1.7f, Stance.Standing, Surface.Mud);
        static readonly float CrouchOnMud = NoiseModel.Radius(1f, Stance.Crouching, Surface.Mud);

        /// <summary>Something with headlights that stands where it is put.</summary>
        class Lamps : Vehicle
        {
            public bool on = true;
            public float outFor;
            public override float Speed => 0f;
            public override float NoiseRadius => 0f;
            public override float SafeToLeave => 1f;
            public override bool Lit => on && outFor <= 0f;
            public override void LightsOut(float seconds) => outFor = seconds;
            public override void Drive(float steer, float pedal, bool hard) { }
        }

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        Transform wren;
        SoundCue steps, itsStep;
        int caught;

        [SetUp]
        public void SetUp()
        {
            var plain = Spawn("Plain");
            plain.AddComponent<BoxCollider>().size = new Vector3(600f, 1f, 600f);
            plain.transform.position = Vector3.down * 0.5f;
            wren = Spawn("Wren").transform;
            wren.position = new Vector3(0f, 0f, -200f);
            steps = Cue(30f);
            itsStep = Cue(22f);
            caught = 0;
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

        // ---- the Drowned ----

        [Test]
        public void TheDrownedStandStillAsLongAsNothingMakesASound()
        {
            var one = TheDrowned(Vector3.zero);
            wren.position = new Vector3(0f, 0f, 1.2f);
            float stride = one.Stride;
            Run(one, 10f);
            Assert.AreEqual(Vector3.zero, one.transform.position);
            Assert.AreEqual(stride, one.Stride, "it may not even move a finger");
            Assert.AreEqual(0, caught, "whoever keeps still is safe right beside it");
        }

        [Test]
        public void TheDrownedOnlyMoveWhileThereIsNoise()
        {
            var one = TheDrowned(Vector3.zero);
            var place = new Vector3(0f, 0f, 12f);
            Steps(one, 4f, place, RunOnMud);
            float gone = one.transform.position.z;
            Assert.Greater(gone, 2f, "it should have come towards the steps");
            Run(one, 1.2f);
            Vector3 stands = one.transform.position;
            Assert.IsFalse(one.Moving);
            Assert.Less(stands.z - gone, 1.6f, "it should stop as soon as it is quiet");
            float stride = one.Stride;
            Run(one, 6f);
            Assert.AreEqual(stands, one.transform.position);
            Assert.AreEqual(stride, one.Stride, "it should stop in the middle of a step");
        }

        [Test]
        public void TheDrownedComeFasterTheLouderItIs()
        {
            var one = TheDrowned(Vector3.zero);
            var other = TheDrowned(new Vector3(100f, 0f, 0f));
            Steps(one, 2f, new Vector3(0f, 0f, 14f), 60f);
            Steps(other, 2f, new Vector3(100f, 0f, 14f), RunOnMud);
            Assert.Greater(one.transform.position.z, other.transform.position.z * 1.4f);
            Assert.Greater(other.transform.position.z, 0.5f);
        }

        [Test]
        public void SheCanCreepPastTheDrownedButNotWalkPast()
        {
            var one = TheDrowned(Vector3.zero);
            Steps(one, 3f, new Vector3(2.6f, 0f, 0f), CrouchOnMud);
            Assert.AreEqual(Vector3.zero, one.transform.position, "it should not hear her creep past");
            Steps(one, 3f, new Vector3(2.6f, 0f, 0f), WalkOnMud);
            Assert.Greater(one.transform.position.magnitude, 0.5f, "it should hear her walk past");
        }

        [Test]
        public void TheDrownedFollowARecording()
        {
            var one = TheDrowned(Vector3.zero);
            wren.position = new Vector3(0f, 0f, -14f);
            var tape = new Vector3(0f, 0f, 12f);
            for (float t = 0f; t < 6f; t += 0.5f)
            {
                WorldSound.Make(new WorldSound(steps, 0, tape, 30f, fromTape: true));
                Run(one, 0.5f);
            }
            Assert.Less(Vector3.Distance(one.transform.position, tape), 2.5f);
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void TheDrownedTakeHerWhenSheMakesASoundBesideThem()
        {
            var one = TheDrowned(Vector3.zero);
            wren.position = new Vector3(0f, 0f, 1.6f);
            Run(one, 3f);
            Assert.AreEqual(0, caught);
            Steps(one, 2f, wren.position, WalkOnMud);
            Assert.AreEqual(1, caught);
        }

        [Test]
        public void TheDrownedDoNotListenToTheLamplighter()
        {
            var one = TheDrowned(Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                WorldSound.Make(new WorldSound(itsStep, 0, new Vector3(0f, 0f, 5f), 22f));
                Run(one, 0.5f);
            }
            Assert.AreEqual(Vector3.zero, one.transform.position);
        }

        [Test]
        public void ABlowStopsTheDrownedForAWhile()
        {
            var one = TheDrowned(Vector3.zero);
            var place = new Vector3(0f, 0f, 30f);
            Steps(one, 1f, place, 60f);
            one.Struck(new Blow(one.transform.position + Vector3.up, Vector3.back, 2f));
            Vector3 hit = one.transform.position;
            Steps(one, 1.4f, place, 60f);
            Assert.Less(Vector3.Distance(hit, one.transform.position), 0.9f);
            Assert.LessOrEqual(one.transform.position.z, hit.z + 0.01f, "it should have been pushed back, not on");
            Steps(one, 5f, place, 60f);
            Assert.Greater(one.transform.position.z, hit.z + 3f, "it gets up again");
        }

        [Test]
        public void TheDrownedGoBackToTheirPlaceWhenTheyLetGo()
        {
            var one = TheDrowned(Vector3.zero);
            Steps(one, 4f, new Vector3(0f, 0f, 12f), 60f);
            Assert.Greater(one.transform.position.z, 3f);
            one.LetGo();
            Run(one, 0.1f);
            Assert.AreEqual(Vector3.zero, one.transform.position);
        }

        // ---- the stag ----

        [Test]
        public void TheStagLetsHerPassInTheDark()
        {
            var stag = TheStag();
            for (int i = 0; i < 16; i++)
            {
                wren.position = new Vector3(-8f + i, 0f, 7f);
                WorldSound.Make(new WorldSound(steps, 0, wren.position, 10f));
                Run(stag, 0.6f);
            }
            Assert.That(stag.State, Is.EqualTo(Stag.Mood.Standing).Or.EqualTo(Stag.Mood.Watching));
            Assert.AreEqual(Vector3.zero, stag.transform.position);
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void TheStagWarnsAndThenChargesAtHeadlights()
        {
            var stag = TheStag();
            var car = Car(new Vector3(0f, 0f, 34f), 180f);
            Run(stag, 0.7f);
            Assert.AreEqual(Stag.Mood.Warning, stag.State);
            Assert.AreEqual(Vector3.zero, stag.transform.position, "first it only warns");
            Run(stag, 1.4f);
            Assert.AreEqual(Stag.Mood.Charging, stag.State);
            Run(stag, 1f);
            Assert.Greater(stag.Speed, 8f);
            Assert.Less(Vector3.Distance(stag.transform.position, car.transform.position), 26f);
        }

        [Test]
        public void TheStagPutsTheLightsOutAndRunsOn()
        {
            var stag = TheStag();
            var car = Car(new Vector3(0f, 0f, 30f), 180f);
            var body = car.GetComponent<Rigidbody>();
            Run(stag, 7f, () => stag.State == Stag.Mood.Leaving);
            Assert.AreEqual(Stag.Mood.Leaving, stag.State);
            Assert.Greater(car.outFor, 2f, "the headlights are still on");
            Assert.AreEqual(1, stag.Hits);
            Assert.Greater(body.GetAccumulatedForce(Step).magnitude, 500f, "the car did not feel it");
            Vector3 there = stag.transform.position;
            Run(stag, 2f);
            Assert.Greater(Vector3.Distance(there, stag.transform.position), 12f, "it should run on, not stop");
            Assert.AreEqual(1, stag.Hits);
        }

        [Test]
        public void TheStagDoesNotMindLightThatPointsElsewhere()
        {
            var stag = TheStag();
            Car(new Vector3(0f, 0f, 20f), 80f);
            Car(new Vector3(0f, 0f, 90f), 180f);
            var dark = Car(new Vector3(6f, 0f, 20f), 197f);
            dark.on = false;
            Run(stag, 3f);
            Assert.That(stag.State, Is.EqualTo(Stag.Mood.Standing).Or.EqualTo(Stag.Mood.Watching));
        }

        [Test]
        public void TheStagDoesNotSeeLightThroughAWall()
        {
            var stag = TheStag();
            var wall = Spawn("Wall");
            wall.AddComponent<BoxCollider>().size = new Vector3(12f, 6f, 0.4f);
            wall.transform.position = new Vector3(0f, 3f, 12f);
            Physics.SyncTransforms();
            Car(new Vector3(0f, 0f, 30f), 180f);
            Run(stag, 3f);
            Assert.AreNotEqual(Stag.Mood.Warning, stag.State);
            Assert.AreNotEqual(Stag.Mood.Charging, stag.State);
        }

        [Test]
        public void TheStagCalmsDownWhenTheLightGoesOutInTime()
        {
            var stag = TheStag();
            var car = Car(new Vector3(0f, 0f, 30f), 180f);
            Run(stag, 0.6f);
            Assert.AreEqual(Stag.Mood.Warning, stag.State);
            car.on = false;
            Run(stag, 4f);
            Assert.That(stag.State, Is.EqualTo(Stag.Mood.Standing).Or.EqualTo(Stag.Mood.Watching));
            Assert.AreEqual(Vector3.zero, stag.transform.position);
        }

        [Test]
        public void TheStagRunsHerDownIfSheShootsAndStaysWhereSheIs()
        {
            var stag = TheStag();
            wren.position = new Vector3(0f, 0f, 24f);
            Armed.Flash(wren.position + Vector3.up * 1.4f);
            Run(stag, 6f, () => caught > 0);
            Assert.AreEqual(1, caught);
        }

        [Test]
        public void SheCanStepOutOfItsWay()
        {
            var stag = TheStag();
            wren.position = new Vector3(0f, 0f, 24f);
            Armed.Flash(wren.position + Vector3.up * 1.4f);
            bool aside = false;
            Run(stag, 6f, () =>
            {
                float away = Vector3.Distance(stag.transform.position, wren.position);
                aside |= stag.State == Stag.Mood.Charging && away < 9f;
                if (aside && wren.position.x < 4f) wren.position += Vector3.right * (5f * Step); // she runs at 5
                return false;
            });
            Assert.IsTrue(aside, "it never came near her");
            Assert.AreEqual(0, caught, "nobody could get out of the way of that");
        }

        [Test]
        public void TheStagComesBackSomewhereElse()
        {
            var stag = TheStag();
            stag.Struck(new Blow(Vector3.up, Vector3.back, 2f));
            Assert.AreEqual(Stag.Mood.Leaving, stag.State, "it runs from a bullet");
            Run(stag, 14f);
            Assert.AreEqual(Stag.Mood.Away, stag.State);
            Run(stag, 90f, () => stag.State == Stag.Mood.Standing);
            Assert.AreEqual(Stag.Mood.Standing, stag.State);
            Assert.Less(Vector3.Distance(stag.transform.position, new Vector3(60f, 0f, 0f)), 0.5f);
        }

        // ---- the hill ----

        [Test]
        public void TheHillSleepsWhileSheWalksPast()
        {
            var hill = TheHill();
            bool heardByIt = false;
            for (int i = 0; i < 40; i++)
            {
                var step = new WorldSound(steps, 0, new Vector3(-10f + i * 0.5f, 0f, 3.2f), NoiseModel.Radius(1.7f, Stance.Standing, Surface.Leaves));
                heardByIt |= step.LoudnessAt(hill.transform.position + Vector3.up * 1.5f) > 0f;
                WorldSound.Make(step);
                Run(hill, 0.5f);
                Assert.That(hill.State, Is.EqualTo(MossGiant.Mood.Sleeping).Or.EqualTo(MossGiant.Mood.Stirring));
            }
            Assert.IsTrue(heardByIt, "she has to pass close enough to be heard, or this proves nothing");
        }

        [Test]
        public void NoiseAddsUpUntilTheHillGetsUp()
        {
            var hill = TheHill();
            bool stirred = false;
            for (float t = 0f; t < 14f && hill.State != MossGiant.Mood.Rising; t += 0.55f)
            {
                WorldSound.Make(new WorldSound(steps, 0, new Vector3(0f, 0f, 20f), 40f)); // an engine, twenty metres away
                Run(hill, 0.55f);
                stirred |= hill.State == MossGiant.Mood.Stirring;
                if (t < 2.5f) Assert.AreNotEqual(MossGiant.Mood.Rising, hill.State, "not at the first sound");
            }
            Assert.IsTrue(stirred, "it gave no warning");
            Assert.AreEqual(MossGiant.Mood.Rising, hill.State);
        }

        [Test]
        public void TheHillGoesBackToSleepWhenItIsQuietAgain()
        {
            var hill = TheHill();
            for (int i = 0; i < 40 && hill.State == MossGiant.Mood.Sleeping; i++)
            {
                WorldSound.Make(new WorldSound(steps, 0, new Vector3(0f, 0f, 20f), 40f));
                Run(hill, 0.3f);
            }
            Assert.AreEqual(MossGiant.Mood.Stirring, hill.State);
            Run(hill, 25f);
            Assert.AreEqual(MossGiant.Mood.Sleeping, hill.State);
            Assert.AreEqual(Vector3.zero, hill.transform.position);
        }

        [Test]
        public void AShotWakesTheHillAtOnceAndItFollowsItsWay()
        {
            var hill = TheHill();
            var shot = new Vector3(26f, 0f, 34f);
            WorldSound.Make(new WorldSound(steps, 0, shot, 160f));
            Run(hill, 1.5f);
            Assert.AreEqual(MossGiant.Mood.Rising, hill.State);
            float furthest = 0f;
            int falls = 0;
            hill.FootFell += _ => falls++;
            heard.Clear();
            Run(hill, 30f, () =>
            {
                Vector3 at = hill.transform.position;
                furthest = Mathf.Max(furthest, Mathf.Min(Mathf.Abs(at.x) + Mathf.Max(0f, at.z - 30f), Mathf.Abs(at.z - 30f) + Mathf.Max(0f, -at.x)));
                return hill.State == MossGiant.Mood.Smashing;
            });
            Assert.AreEqual(MossGiant.Mood.Smashing, hill.State);
            Assert.Less(Vector3.Distance(hill.transform.position, shot), 8f, "it did not go where the shot was");
            Assert.Less(furthest, 6.5f, "it should keep to its way between the trees");
            Assert.Greater(falls, 8);
            Assert.IsTrue(heard.Any(s => s.Carry >= 60f && !s.FromTape), "its steps should frighten people");
        }

        [Test]
        public void TheHillStrikesWhereItHeardHer()
        {
            var hill = TheHill();
            wren.position = new Vector3(0f, 0f, 26f);
            WorldSound.Make(new WorldSound(steps, 0, wren.position, 160f));
            Run(hill, 40f, () => caught > 0);
            Assert.AreEqual(1, caught);
        }

        [Test]
        public void SheCanGetAwayFromTheHillIfSheIsQuiet()
        {
            var hill = TheHill();
            WorldSound.Make(new WorldSound(steps, 0, new Vector3(0f, 0f, 26f), 160f));
            wren.position = new Vector3(12f, 0f, 20f);
            var body = Spawn("Car").AddComponent<Rigidbody>();
            body.gameObject.AddComponent<BoxCollider>();
            body.useGravity = false;
            body.mass = 1600f;
            body.transform.position = new Vector3(0f, 1f, 26f);
            Physics.SyncTransforms();
            bool struck = false;
            hill.Smashed += _ => struck = true;
            Run(hill, 40f, () => struck);
            Assert.IsTrue(struck);
            Assert.Greater(body.GetAccumulatedForce(Step).magnitude, 500f, "whatever stands there should be thrown about");
            Run(hill, 60f, () => hill.State == MossGiant.Mood.Sleeping);
            Assert.AreEqual(MossGiant.Mood.Sleeping, hill.State);
            Assert.AreEqual(0, caught);
            Assert.Less(hill.transform.position.magnitude, 0.6f, "it should lie down where it lay");
            Assert.Less(Quaternion.Angle(Quaternion.identity, hill.transform.rotation), 4f);
        }

        [Test]
        public void ABulletOnlyTellsTheHillWhereSheIs()
        {
            var hill = TheHill();
            ((ITakesAHit)hill).Struck(new Blow(new Vector3(0f, 2f, 3f), Vector3.back, 4f));
            Run(hill, 1.2f);
            Assert.AreEqual(MossGiant.Mood.Rising, hill.State);
            Assert.Greater(hill.Goal.z, 5f, "it should look for whoever shot, on the side the bullet came from");
        }

        // ---- helpers ----

        Drowned TheDrowned(Vector3 at)
        {
            var one = Spawn("One of the Drowned").AddComponent<Drowned>();
            one.enabled = false;
            one.transform.position = at;
            one.Configure(wren, new[] { itsStep });
            one.Caught += () => caught++;
            return one;
        }

        Stag TheStag()
        {
            var stag = Spawn("Stag").AddComponent<Stag>();
            stag.enabled = false;
            stag.Configure(wren, new[] { new Pose(Vector3.zero, Quaternion.identity), new Pose(new Vector3(60f, 0f, 0f), Quaternion.identity) });
            stag.Caught += () => caught++;
            return stag;
        }

        MossGiant TheHill()
        {
            var hill = Spawn("Hill").AddComponent<MossGiant>();
            hill.enabled = false;
            hill.Configure(wren, itsStep, new[] { Vector3.zero, new Vector3(0f, 0f, 30f), new Vector3(60f, 0f, 30f) });
            hill.Caught += () => caught++;
            return hill;
        }

        Lamps Car(Vector3 at, float yaw)
        {
            var it = Spawn("Car");
            it.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var body = it.AddComponent<Rigidbody>();
            body.mass = 1600f;
            var shell = it.AddComponent<BoxCollider>();
            shell.center = Vector3.up * 0.7f;
            shell.size = new Vector3(1.9f, 1.2f, 5.4f);
            var car = it.AddComponent<Lamps>();
            Physics.SyncTransforms();
            return car;
        }

        void Steps(Drowned one, float seconds, Vector3 at, float carry)
        {
            for (float t = 0f; t < seconds; t += 0.5f)
            {
                WorldSound.Make(new WorldSound(steps, 0, at, carry));
                Run(one, 0.5f);
            }
        }

        static void Run(Drowned one, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) one.Tick(Step);
        }

        static void Run(Stag stag, float seconds, System.Func<bool> until = null)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                if (until != null && until()) return;
                stag.Tick(Step);
            }
        }

        static void Run(MossGiant hill, float seconds, System.Func<bool> until = null)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                if (until != null && until()) return;
                hill.Tick(Step);
            }
        }

        SoundCue Cue(float carry)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.carry = carry;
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
