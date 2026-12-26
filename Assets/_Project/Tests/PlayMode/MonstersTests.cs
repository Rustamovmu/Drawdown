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

        [Test]
        public void TwoPistolShotsEndOneOfTheDrowned()
        {
            var one = TheDrowned(Vector3.zero);
            int died = 0;
            one.Died += _ => died++;
            one.Struck(new Blow(Vector3.up, Vector3.back, 1.6f));
            Assert.IsFalse(one.Dead);
            Run(one, 2f);
            one.Struck(new Blow(Vector3.up, Vector3.back, 1.6f));
            Assert.IsTrue(one.Dead);
            one.Struck(new Blow(Vector3.up, Vector3.back, 1.6f));
            Assert.AreEqual(1, died);
            wren.position = new Vector3(0f, 0f, 1f);
            Vector3 lies = one.transform.position;
            Steps(one, 6f, new Vector3(0f, 0f, 8f), 60f);
            Assert.AreEqual(0, caught);
            Assert.Less(Vector3.Distance(lies, one.transform.position), 0.6f, "it should stay where it fell");
            Assert.AreEqual(0f, one.Threat);
        }

        [Test]
        public void ABladeFromBehindEndsOneOfTheDrownedWhileItStandsStill()
        {
            var one = TheDrowned(Vector3.zero); // it looks along z
            one.Struck(new Blow(Vector3.up, Vector3.back, 1.1f, Means.Edge));
            Assert.IsFalse(one.Dead, "not from the front");
            one = TheDrowned(new Vector3(20f, 0f, 0f));
            one.Struck(new Blow(new Vector3(20f, 1f, 0f), Vector3.forward, 1.1f, Means.Edge));
            Assert.IsTrue(one.Dead);
            one = TheDrowned(new Vector3(40f, 0f, 0f));
            Steps(one, 1.5f, new Vector3(40f, 0f, 14f), 60f);
            Assert.IsTrue(one.Moving);
            one.Struck(new Blow(one.transform.position + Vector3.up, Vector3.forward, 1.1f, Means.Edge));
            Assert.IsFalse(one.Dead, "not while it walks");
        }

        [Test]
        public void FistsOnlyPushTheDrownedBack()
        {
            var one = TheDrowned(Vector3.zero);
            for (int i = 0; i < 12; i++)
            {
                one.Struck(new Blow(one.transform.position + Vector3.up, Vector3.back, 1.1f, Means.Fist, 1.5f));
                Run(one, 2f);
            }
            Assert.IsFalse(one.Dead);
            Assert.Less(one.transform.position.z, -8f, "a kick should throw it back");
        }

        [Test]
        public void SheCanFightFreeOfTheDrownedAndIsHurt()
        {
            var one = TheDrowned(Vector3.zero);
            var (motor, wounds, struggle) = Real(new Vector3(0f, 0f, 1.4f));
            Steps(one, 1f, wren.position, WalkOnMud);
            Assert.IsTrue(struggle.Held);
            Assert.AreEqual(1, wounds.Level);
            Assert.AreEqual(0, caught, "not yet");
            for (int i = 0; i < 20 && struggle.Held; i++) struggle.Pull();
            Assert.IsFalse(one.Taking);
            Assert.IsTrue(one.Down, "she should have kicked it away");
            Run(one, 4f);
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void TheDrownedHaveHerIfSheDoesNotGetFree()
        {
            var one = TheDrowned(Vector3.zero);
            var (motor, wounds, struggle) = Real(new Vector3(0f, 0f, 1.4f));
            Steps(one, 1f, wren.position, WalkOnMud);
            Assert.IsTrue(struggle.Held);
            Run(one, 4f);
            Assert.AreEqual(1, caught);
            Assert.IsFalse(struggle.Held);
        }

        [Test]
        public void TheThirdTimeTheDrownedKeepHer()
        {
            var one = TheDrowned(Vector3.zero);
            var (motor, wounds, struggle) = Real(new Vector3(0f, 0f, 1.4f));
            wounds.Hurt(2);
            for (int i = 0; i < 3; i++) wounds.Tick(1f);
            Steps(one, 1f, wren.position, WalkOnMud);
            Assert.AreEqual(1, caught);
        }

        // ---- the stag ----

        [Test]
        public void TheStagRunsIntoTheTreeSheStoodInFrontOf()
        {
            var stag = Charged(out _);
            Assert.AreEqual(Stag.Mood.Dazed, stag.State);
            Assert.AreEqual(0f, stag.Speed);
            Assert.Greater(stag.transform.position.z, 20f);
            Run(stag, 8f);
            Assert.That(stag.State, Is.EqualTo(Stag.Mood.Leaving).Or.EqualTo(Stag.Mood.Away), "it comes to itself again");
        }

        [Test]
        public void ARifleEndsTheStagWhileItIsDazedAndOnlyThen()
        {
            var stag = Charged(out int crashes);
            Assert.AreEqual(1, crashes);
            Assert.IsFalse(stag.Unmarked);
            stag.Struck(new Blow(stag.transform.position + Vector3.up, Vector3.right, 4.4f));
            Assert.IsTrue(stag.Dead);
            Assert.IsTrue(stag.Unmarked, "nobody needs to shoot at it again");
            Vector3 lies = stag.transform.position;
            Run(stag, 90f);
            Assert.AreEqual(lies, stag.transform.position);
            Assert.AreEqual(0f, stag.Threat);

            var other = TheStag();
            for (int i = 0; i < 4; i++) other.Struck(new Blow(Vector3.up, Vector3.back, 4.4f));
            Assert.IsFalse(other.Dead, "while it can see her, a bullet only drives it away");
            Assert.AreEqual(Stag.Mood.Leaving, other.State);
        }

        [Test]
        public void TheStagKnocksHerOverAndTheSecondTimeItIsTheEnd()
        {
            var stag = TheStag();
            var (motor, wounds, _) = Real(new Vector3(0f, 0f, 24f));
            Armed.Flash(wren.position + Vector3.up * 1.4f);
            Run(stag, 6f, () => wounds.Level > 0);
            Assert.AreEqual(2, wounds.Level);
            Assert.AreEqual(PlayerMotor.Act.Down, motor.Doing);
            Assert.AreEqual(0, caught);
            for (int i = 0; i < 3; i++) wounds.Tick(1f);
            stag = TheStag();
            Armed.Flash(wren.position + Vector3.up * 1.4f);
            Run(stag, 6f, () => caught > 0);
            Assert.AreEqual(1, caught);
        }

        [Test]
        public void TheStagMissesHerWhileSheRolls()
        {
            var stag = TheStag();
            var (motor, wounds, _) = Real(new Vector3(0f, 0f, 24f));
            Armed.Flash(wren.position + Vector3.up * 1.4f);
            Run(stag, 6f, () =>
            {
                if (stag.State == Stag.Mood.Charging && Vector3.Distance(stag.transform.position, wren.position) < 3.2f) motor.Dodge(Vector2.up, 0f); // straight at it, and under it
                return stag.State == Stag.Mood.Leaving;
            });
            Assert.AreEqual(0, wounds.Level);
            Assert.AreEqual(0, caught);
        }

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
            Run(stag, 7f, () => stag.State == Stag.Mood.Dazed);
            Assert.AreEqual(Stag.Mood.Dazed, stag.State, "a car is harder than it is");
            Assert.Greater(car.outFor, 2f, "the headlights are still on");
            Assert.AreEqual(1, stag.Hits);
            Assert.Greater(body.GetAccumulatedForce(Step).magnitude, 500f, "the car did not feel it");
            Vector3 there = stag.transform.position;
            Run(stag, 7f, () => stag.State == Stag.Mood.Leaving);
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

        [Test]
        public void TheHillOpensAfterItStruckAndOnlyThenItCanBeHurt()
        {
            var hill = Opened();
            hill.Struck(FromBehind(hill, 0.7f, Means.Fist));
            hill.Struck(new Blow(hill.transform.position + Vector3.up * 2f, -hill.transform.forward, 4.5f));
            Assert.AreEqual(0, hill.Hurts, "not with her fists, and not from the front");
            Assert.AreEqual(MossGiant.Mood.Open, hill.State);
            hill.Struck(FromBehind(hill, 2f, Means.Edge));
            Assert.AreEqual(1, hill.Hurts);
            Assert.AreNotEqual(MossGiant.Mood.Open, hill.State, "it closes as soon as it feels something");
            hill.Struck(FromBehind(hill, 4.5f, Means.Shot));
            Assert.AreEqual(1, hill.Hurts);
        }

        [Test]
        public void TheHillClosesAgainByItself()
        {
            var hill = Opened();
            Run(hill, 8f, () => hill.State != MossGiant.Mood.Open);
            Assert.AreEqual(MossGiant.Mood.Listening, hill.State);
        }

        [Test]
        public void ThreeGoodHitsAndItIsAHillForEver()
        {
            var hill = Opened();
            int died = 0;
            hill.Died += _ => died++;
            for (int i = 0; i < 3; i++)
            {
                Run(hill, 60f, () =>
                {
                    if (hill.State == MossGiant.Mood.Listening || hill.State == MossGiant.Mood.Walking) WorldSound.Make(new WorldSound(steps, 0, new Vector3(0f, 0f, 22f), 160f));
                    return hill.State == MossGiant.Mood.Open;
                });
                Assert.AreEqual(MossGiant.Mood.Open, hill.State, "it did not strike for the " + (i + 1) + ". time");
                hill.Struck(FromBehind(hill, 2f, Means.Blunt));
            }
            Assert.AreEqual(3, hill.Hurts);
            Assert.AreEqual(1, died);
            Assert.IsTrue(hill.Dead);
            Assert.IsTrue(hill.Unmarked, "it is a hill now");
            Vector3 lies = hill.transform.position;
            for (int i = 0; i < 20; i++)
            {
                WorldSound.Make(new WorldSound(steps, 0, new Vector3(0f, 0f, 8f), 160f));
                Run(hill, 1f);
            }
            Assert.AreEqual(MossGiant.Mood.Dead, hill.State);
            Assert.AreEqual(lies, hill.transform.position);
            Assert.AreEqual(0f, hill.Threat);
        }

        // ---- helpers ----

        static Blow FromBehind(MossGiant hill, float power, Means with) => new Blow(hill.transform.position + Vector3.up * 2f - hill.transform.forward * 1.5f, hill.transform.forward, power, with);

        MossGiant Opened()
        {
            var hill = TheHill();
            WorldSound.Make(new WorldSound(steps, 0, new Vector3(0f, 0f, 26f), 160f));
            Run(hill, 40f, () => hill.State == MossGiant.Mood.Open);
            Assert.AreEqual(MossGiant.Mood.Open, hill.State);
            return hill;
        }

        /// <summary>She shoots with her back to a tree, and steps aside in time.</summary>
        Stag Charged(out int crashes)
        {
            var stag = TheStag();
            var tree = Spawn("Tree").AddComponent<CapsuleCollider>();
            tree.radius = 0.4f;
            tree.height = 12f;
            tree.transform.position = new Vector3(0f, 6f, 26f);
            Physics.SyncTransforms();
            wren.position = new Vector3(0f, 0f, 24.6f);
            Armed.Flash(wren.position + Vector3.up * 1.4f);
            int count = 0;
            stag.Crashed += _ => count++;
            Run(stag, 6f, () =>
            {
                if (stag.State == Stag.Mood.Charging && Vector3.Distance(stag.transform.position, wren.position) < 8f) wren.position = new Vector3(5f, 0f, 24.6f);
                return stag.State == Stag.Mood.Dazed;
            });
            Assert.AreEqual(0, caught);
            crashes = count;
            return stag;
        }

        /// <summary>Wren with legs, wounds and hands to fight with, standing where the others look for her.</summary>
        (PlayerMotor, Wounds, Struggle) Real(Vector3 at)
        {
            wren.position = at;
            var motor = wren.gameObject.AddComponent<PlayerMotor>();
            var wounds = wren.gameObject.AddComponent<Wounds>();
            var struggle = wren.gameObject.AddComponent<Struggle>();
            foreach (var part in new MonoBehaviour[] { motor, wounds, struggle }) part.enabled = false;
            Physics.SyncTransforms();
            return (motor, wounds, struggle);
        }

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
