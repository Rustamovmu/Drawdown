using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>Fists, breath, wounds and getting free: what Wren can do with nothing in her hands, on an empty floor.</summary>
    public class FightTests
    {
        const float Step = 1f / 60f;

        class Target : MonoBehaviour, ITakesAHit
        {
            public readonly List<Blow> Blows = new List<Blow>();
            public void Struck(Blow blow) => Blows.Add(blow);
        }

        class Neighbour : MonoBehaviour, ISpared { }

        class Hands : IHoldsOn
        {
            public int shaken;
            public Vector3 At => new Vector3(0f, 0f, 1f);
            public void ShakenOff() => shaken++;
        }

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        PlayerMotor motor;
        Breath breath;
        Wounds wounds;
        Struggle struggle;
        Fists fists;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(400f, 1f, 400f));
            var player = Spawn("Wren");
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            motor = player.AddComponent<PlayerMotor>();
            breath = player.AddComponent<Breath>();
            breath.Configure(Cue("BREATHING"));
            wounds = player.AddComponent<Wounds>();
            struggle = player.AddComponent<Struggle>();
            fists = player.AddComponent<Fists>();
            fists.Configure(Cue("THUD"));
            foreach (var part in new MonoBehaviour[] { breath, wounds, struggle, fists }) part.enabled = false; // the tests move time along themselves
            yield return null;
            WorldSound.Made += heard.Add;
            heard.Clear();
            Go(0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            WorldSound.Made -= heard.Add;
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        // ---- fists and feet ----

        [Test]
        public void APunchHitsWhatIsInFrontOfHerAndNothingElse()
        {
            var near = At(new Vector3(0f, 1.2f, 0.8f));
            var far = At(new Vector3(0f, 1.2f, 2.6f));
            var behind = At(new Vector3(0f, 1.2f, -0.8f));
            Assert.IsTrue(fists.Punch());
            Assert.IsEmpty(near.Blows, "her fist is not there yet");
            Go(0.6f);
            Assert.AreEqual(1, near.Blows.Count);
            Assert.AreEqual(Means.Fist, near.Blows[0].With);
            Assert.Greater(near.Blows[0].Way.z, 0.9f);
            Assert.IsEmpty(far.Blows);
            Assert.IsEmpty(behind.Blows);
            Assert.AreEqual(1, heard.Count(s => s.Cue.label == "THUD"));
        }

        [Test]
        public void ThreeQuickPunchesAreLeftRightAndAHookThatHitsHarder()
        {
            var near = At(new Vector3(0f, 1.2f, 0.8f));
            var thrown = new List<Fists.Move>();
            fists.Threw += thrown.Add;
            for (int i = 0; i < 3; i++)
            {
                for (int wait = 0; wait < 120 && !fists.Punch(); wait++) Go(Step);
                Go(0.1f);
            }
            Go(0.8f);
            Assert.AreEqual(new[] { Fists.Move.Jab, Fists.Move.Cross, Fists.Move.Hook }, thrown.ToArray());
            Assert.AreEqual(3, near.Blows.Count);
            Assert.Greater(near.Blows[2].Power, near.Blows[0].Power * 1.4f);
        }

        [Test]
        public void AKickThrowsThemBack()
        {
            var near = At(new Vector3(0f, 1f, 1f));
            Assert.IsTrue(fists.Kick());
            Assert.IsFalse(fists.Kick());
            Assert.IsFalse(fists.Punch(), "she stands on one leg");
            Go(1f, Vector2.up);
            Assert.AreEqual(1, near.Blows.Count);
            Assert.Greater(near.Blows[0].Push, 1f);
            Assert.IsTrue(fists.Kick());
        }

        [Test]
        public void SheTurnsToWhatIsBesideHerWhenSheStrikes()
        {
            var aside = At(new Vector3(0.75f, 1.2f, 0.75f));
            Assert.IsTrue(fists.Punch(0f));
            Go(0.6f);
            Assert.AreEqual(1, aside.Blows.Count, "half to the right of where she looks is close enough");
            var behind = At(new Vector3(0f, 1.2f, -0.9f));
            Go(1f);
            fists.Kick(0f);
            Go(0.8f);
            Assert.IsEmpty(behind.Blows);
        }

        [Test]
        public void SheNeverHitsAPerson()
        {
            var friend = Box(new Vector3(0f, 1f, 0.9f), new Vector3(0.6f, 1.8f, 0.6f));
            friend.AddComponent<Neighbour>();
            Assert.IsFalse(fists.Punch());
            Assert.IsFalse(fists.Kick());
        }

        [Test]
        public void SheHitsOnlyWithBothFeetOnTheGround()
        {
            motor.Jump();
            Go(0.2f);
            Assert.IsFalse(fists.Punch());
            Assert.IsFalse(fists.Kick());
        }

        // ---- breath ----

        [Test]
        public void RunningTakesHerBreathAwayAndThenEverybodyHearsHer()
        {
            Go(6f, Vector2.up, run: true);
            Assert.IsFalse(breath.Spent);
            Assert.AreEqual(5f, motor.Speed, 0.2f);
            Go(6f, Vector2.up, run: true);
            Assert.IsTrue(breath.Spent);
            Assert.That(motor.Speed, Is.InRange(3f, 3.8f), "she can go on, but not as fast");
            heard.Clear();
            Go(3f);
            var gasps = heard.Where(s => s.Cue.label == "BREATHING").ToArray();
            Assert.That(gasps.Length, Is.InRange(1, 4));
            Assert.Greater(gasps[0].Carry, 6f);
        }

        [Test]
        public void SheGetsHerBreathBackByStandingStill()
        {
            Go(12f, Vector2.up, run: true);
            Go(9f);
            Assert.IsFalse(breath.Spent);
            Assert.Greater(breath.Left, 0.9f);
            heard.Clear();
            Go(4f);
            Assert.IsEmpty(heard.Where(s => s.Cue.label == "BREATHING"));
        }

        [Test]
        public void WalkingAndCreepingCostNothing()
        {
            Go(20f, Vector2.up);
            Assert.AreEqual(1f, breath.Left);
        }

        [Test]
        public void ADodgeCostsBreath()
        {
            motor.Dodge(Vector2.up, 0f);
            Go(Step);
            Assert.Less(breath.Left, 0.9f);
        }

        // ---- wounds ----

        [Test]
        public void AWoundMakesHerLimpAndTheThirdIsTooMuch()
        {
            Assert.IsTrue(wounds.Hurt(1));
            Go(1.5f);
            Assert.AreEqual(1, motor.Limp);
            Assert.IsTrue(wounds.Hurt(1));
            Go(1.5f);
            Assert.AreEqual(2, motor.Limp);
            Assert.IsFalse(wounds.Hurt(1), "she can take two and no more");
        }

        [Test]
        public void TwoBlowsAtTheSameMomentAreOne()
        {
            wounds.Hurt(1);
            wounds.Hurt(1);
            Assert.AreEqual(1, wounds.Level);
        }

        [Test]
        public void ABandageTakesAMomentAndHelps()
        {
            wounds.Hurt(2);
            Assert.IsFalse(wounds.Bind(), "she has none");
            wounds.Take();
            Assert.AreEqual(1, wounds.Bandages);
            Assert.IsTrue(wounds.Bind());
            Go(1f);
            Assert.AreEqual(2, wounds.Level, "it takes longer than that");
            Go(2.5f);
            Assert.AreEqual(1, wounds.Level);
            Assert.AreEqual(0, wounds.Bandages);
            Assert.AreEqual(1, motor.Limp);
        }

        [Test]
        public void SheHasToStandStillForABandage()
        {
            wounds.Hurt(1);
            wounds.Take();
            wounds.Bind();
            Go(3.5f, Vector2.up);
            Assert.AreEqual(1, wounds.Level);
            Assert.AreEqual(1, wounds.Bandages, "she still has it");
        }

        [Test]
        public void SheCarriesThreeBandagesAtMost()
        {
            for (int i = 0; i < 3; i++) Assert.IsTrue(wounds.Take());
            Assert.IsFalse(wounds.Take());
        }

        [Test]
        public void ALimpGoesAwayByItselfButABadWoundDoesNot()
        {
            wounds.Hurt(1);
            for (int i = 0; i < 100; i++) wounds.Tick(1f);
            Assert.AreEqual(0, wounds.Level);
            wounds.Hurt(2);
            for (int i = 0; i < 300; i++) wounds.Tick(1f);
            Assert.AreEqual(2, wounds.Level);
        }

        [Test]
        public void AHighFallHurtsAndAJumpDoesNot()
        {
            motor.Jump();
            Go(1.2f);
            Assert.AreEqual(0, wounds.Level);
            var body = motor.GetComponent<CharacterController>();
            body.enabled = false;
            motor.transform.position = new Vector3(0f, 6f, 0f);
            body.enabled = true;
            Go(2f);
            Assert.AreEqual(1, wounds.Level);
        }

        [Test]
        public void BeingPutSomewhereElseIsNotAFall()
        {
            Go(0.5f);
            var body = motor.GetComponent<CharacterController>();
            body.enabled = false;
            motor.transform.position = new Vector3(0f, 9f, 0f);
            body.enabled = true;
            Go(0.2f); // she is in the middle of falling
            body.enabled = false;
            motor.transform.position = new Vector3(5f, 0.05f, 0f);
            motor.Rest();
            body.enabled = true;
            Go(1f);
            Assert.AreEqual(0, wounds.Level);
        }

        [Test]
        public void ABandageLiesThereUntilSheTakesIt()
        {
            var lies = Spawn("Bandage").AddComponent<Bandage>();
            lies.Tick(motor.transform);
            Assert.IsTrue(lies.Offer.Open);
            StringAssert.Contains("BANDAGE", lies.Offer.Words);
            int took = 0;
            void Count(Bandage _) => took++;
            Bandage.Took += Count;
            lies.Offer.Use();
            Bandage.Took -= Count;
            Assert.AreEqual(1, wounds.Bandages);
            Assert.AreEqual(1, took);
            Assert.IsFalse(lies.gameObject.activeSelf);

            while (wounds.Take()) { }
            var another = Spawn("Bandage").AddComponent<Bandage>();
            another.Tick(motor.transform);
            Assert.IsFalse(another.Offer.Open, "she cannot carry any more");
        }

        // ---- getting free ----

        [Test]
        public void SheGetsFreeIfSheFightsBack()
        {
            var hands = new Hands();
            Assert.IsTrue(struggle.Seize(hands));
            Assert.IsTrue(struggle.Held);
            float taken = 0f;
            while (struggle.Held && taken < 5f)
            {
                struggle.Pull();
                Go(0.2f, Vector2.up);
                taken += 0.2f;
            }
            Assert.AreEqual(1, hands.shaken);
            Assert.That(taken, Is.InRange(0.8f, 2.3f), "it should be close, and it should be possible");
        }

        [Test]
        public void SheDoesNotGetFreeByWaiting()
        {
            var hands = new Hands();
            struggle.Seize(hands);
            struggle.Pull();
            struggle.Pull();
            Vector3 before = motor.transform.position;
            Go(4f, Vector2.up, run: true);
            Assert.IsTrue(struggle.Held);
            Assert.AreEqual(0f, struggle.Share, 0.01f);
            Assert.Less(Vector3.Distance(before, motor.transform.position), 0.3f, "she cannot walk away from it");
            Assert.IsFalse(motor.Jump());
            Assert.IsFalse(fists.Punch());
        }

        [Test]
        public void ADodgeSlipsOutOfTheirHands()
        {
            motor.Dodge(Vector2.right, 0f);
            Assert.IsFalse(struggle.Seize(new Hands()));
            Assert.IsFalse(struggle.Held);
        }

        // ---- helpers ----

        void Go(float seconds, Vector2 move = default, bool run = false)
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt(seconds / Step));
            for (int i = 0; i < steps; i++)
            {
                struggle.Tick(Step);
                fists.Tick(Step);
                breath.Tick(Step);
                wounds.Tick(Step);
                motor.Tick(move, run, false, 0f, Step);
            }
        }

        Target At(Vector3 place)
        {
            var target = Box(place, Vector3.one * 0.5f).AddComponent<Target>();
            target.GetComponent<Collider>().isTrigger = true;
            return target;
        }

        GameObject Box(Vector3 centre, Vector3 size)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(box);
            box.transform.position = centre;
            box.transform.localScale = size;
            Physics.SyncTransforms();
            return box;
        }

        SoundCue Cue(string label)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.label = label;
            cue.clips = new[] { AudioClip.Create("take", 4410, 1, 44100, false) };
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
