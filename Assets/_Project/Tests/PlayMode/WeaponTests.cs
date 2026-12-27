using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What Wren can do with a weapon, on an empty plain.</summary>
    public class WeaponTests
    {
        const float Step = 1f / 50f;

        class Target : MonoBehaviour, ITakesAHit
        {
            public readonly List<Blow> Blows = new List<Blow>();
            public void Struck(Blow blow) => Blows.Add(blow);
        }

        class Neighbour : MonoBehaviour, ISpared { }

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        Armed wren;
        RecorderCarrier carrier;
        SoundCue report, thud;

        [SetUp]
        public void SetUp()
        {
            WorldSound.Made += heard.Add;
            heard.Clear();
            Ground();
            report = Cue("GUNSHOT");
            thud = Cue("THUD");

            var player = Spawn("Wren");
            player.AddComponent<CharacterController>();
            player.AddComponent<PlayerMotor>().enabled = false;
            carrier = player.AddComponent<RecorderCarrier>();
            carrier.enabled = false;
            var hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);
            carrier.Configure(Spawn("Recorder").AddComponent<TapeRecorder>(), hand);
            carrier.Recorder.enabled = false;

            var rack = new[] { Make(Weapon.Kind.Rifle), Make(Weapon.Kind.Shotgun), Make(Weapon.Kind.Pistol), Make(Weapon.Kind.Hatchet), Make(Weapon.Kind.Bat), Make(Weapon.Kind.Knife) };
            foreach (var weapon in rack) weapon.transform.SetParent(player.transform, false);
            wren = player.AddComponent<Armed>();
            wren.enabled = false; // the tests move time along themselves
            var belt = new GameObject("Belt").transform;
            belt.SetParent(player.transform, false);
            wren.Configure(rack, carrier, belt);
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
        public void TakesWhatLiesInFrontOfHer()
        {
            var found = Lying(Weapon.Kind.Rifle, 3, new Vector3(0.6f, 0f, 0.8f));
            Wait(0.1f);
            Assert.AreSame(found, wren.Near);
            Assert.IsNull(wren.InHand);
            Assert.IsTrue(wren.Take());
            Assert.AreEqual(Weapon.Kind.Rifle, wren.InHand.Is);
            Assert.AreEqual(3, wren.InHand.Loaded);
            Assert.IsFalse(found.gameObject.activeInHierarchy, "it still lies there");
            Assert.IsTrue(carrier.Stowed, "she cannot hold the recorder as well");
            Wait(0.1f);
            Assert.IsNull(wren.Near);
        }

        [Test]
        public void CannotTakeWhatIsFarAwayOrBehindAWall()
        {
            Lying(Weapon.Kind.Rifle, 5, new Vector3(0f, 0f, 3f));
            Wait(0.1f);
            Assert.IsNull(wren.Near);
            Assert.IsFalse(wren.Take());
            Lying(Weapon.Kind.Pistol, 5, new Vector3(1.1f, 0f, 0f));
            Box(new Vector3(0.6f, 1f, 0f), new Vector3(0.1f, 3f, 3f));
            Wait(0.1f);
            Assert.IsNull(wren.Near, "she reaches through a wall");
        }

        [Test]
        public void HitsWhatSheAimsAtOnceAndUsesARound()
        {
            var target = At(new Vector3(0f, 1.3f, 30f));
            Give(Weapon.Kind.Rifle, 5);
            Aim(Vector3.forward);
            Assert.IsTrue(wren.Trigger());
            Assert.AreEqual(1, target.Blows.Count);
            Assert.Greater(target.Blows[0].Power, 3f);
            Assert.Greater(Vector3.Dot(target.Blows[0].Way, Vector3.forward), 0.99f);
            Assert.AreEqual(4, wren.InHand.Loaded);
        }

        [Test]
        public void ShootsWhereTheCameraLooksEvenFromBesideHer()
        {
            var target = At(new Vector3(6f, 1f, 20f));
            Give(Weapon.Kind.Rifle, 5);
            Vector3 eye = new Vector3(0.6f, 1.7f, -1.4f);
            Wait(0.6f, true, eye, target.transform.position - eye);
            Assert.IsTrue(wren.Trigger());
            Assert.AreEqual(1, target.Blows.Count);
        }

        [Test]
        public void AShotGoesThroughGlassAndBreaksIt()
        {
            var target = At(new Vector3(0f, 1.3f, 30f));
            var glass = Box(new Vector3(0f, 1.3f, 8f), new Vector3(2f, 2f, 0.02f));
            var window = Spawn("Window");
            window.transform.position = glass.transform.position;
            glass.transform.SetParent(window.transform, true);
            var pane = window.AddComponent<Pane>();
            pane.Configure(glass, 2f, 2f, false);
            Give(Weapon.Kind.Rifle, 5);
            Aim(Vector3.forward);
            Assert.IsTrue(wren.Trigger());
            Assert.IsTrue(pane.Broken);
            Assert.AreEqual(1, target.Blows.Count, "the glass stopped it");
            foreach (var pieces in Object.FindObjectsByType<Splinters>(FindObjectsSortMode.None)) Object.DestroyImmediate(pieces.gameObject);
        }

        [Test]
        public void AShotGoesWhereSheLooksNowAndNotWhereSheLookedBefore()
        {
            var target = At(new Vector3(3f, 1.3f, 12f));
            Give(Weapon.Kind.Pistol, 8);
            Aim(Vector3.forward);
            Vector3 eye = wren.transform.position + Vector3.up * 1.3f;
            wren.Point(true, eye, target.transform.position - eye);
            Assert.IsTrue(wren.Trigger());
            Assert.AreEqual(1, target.Blows.Count);
        }

        [Test]
        public void DoesNotShootThroughWalls()
        {
            var target = At(new Vector3(0f, 1.3f, 30f));
            Box(new Vector3(0f, 1f, 10f), new Vector3(4f, 4f, 0.2f));
            Give(Weapon.Kind.Rifle, 5);
            Aim(Vector3.forward);
            Assert.IsTrue(wren.Trigger());
            Assert.IsEmpty(target.Blows);
        }

        /// <summary>On a real phone the big button did nothing until one had touched "aim" first.</summary>
        [Test]
        public void OnePressIsEnoughToShoot()
        {
            var target = At(new Vector3(0f, 1.3f, 10f));
            Give(Weapon.Kind.Pistol, 8);
            Assert.IsTrue(wren.Trigger(), "she knows what to do with it");
            Assert.IsEmpty(target.Blows, "it is still down");
            Wait(0.5f, false, Vector3.up * 1.3f);
            Assert.AreEqual(1, target.Blows.Count);
            Assert.AreEqual(7, wren.InHand.Loaded);
            Assert.IsTrue(wren.Levelled, "it should stay up for the next one");
            wren.Trigger();
            Wait(0.1f, false, Vector3.up * 1.3f);
            Assert.AreEqual(2, target.Blows.Count);
            Wait(4f, false, Vector3.up * 1.3f);
            Assert.AreEqual(6, wren.InHand.Loaded, "it goes off by itself");
            Assert.IsFalse(wren.Levelled, "she never lets it down");
            Assert.AreEqual(0f, wren.Raise, 0.01f);
        }

        [Test]
        public void APressALittleTooEarlyIsNotLost()
        {
            var target = At(new Vector3(0f, 1.3f, 10f));
            Give(Weapon.Kind.Pistol, 8);
            Wait(Step, true, Vector3.up * 1.3f, Vector3.forward); // both buttons in the same moment
            wren.Trigger();
            Wait(0.5f, true, Vector3.up * 1.3f, Vector3.forward);
            Assert.AreEqual(1, target.Blows.Count);
            Assert.AreEqual(7, wren.InHand.Loaded);
        }

        [Test]
        public void OnePressIsNoShotAtSomebodyInTheWay()
        {
            var neighbour = Box(new Vector3(0f, 1f, 8f), new Vector3(0.6f, 2f, 0.6f)).AddComponent<Neighbour>();
            Give(Weapon.Kind.Pistol, 8);
            wren.Trigger();
            Wait(2f, false, Vector3.up * 1.3f);
            Assert.AreEqual(8, wren.InHand.Loaded);
            Object.DestroyImmediate(neighbour.gameObject);
            Physics.SyncTransforms();
            Wait(2f, false, Vector3.up * 1.3f);
            Assert.AreEqual(8, wren.InHand.Loaded, "she still wants to, long afterwards");
        }

        [Test]
        public void AfterAShotSheCanRunAwayAtOnce()
        {
            var motor = wren.GetComponent<PlayerMotor>();
            Give(Weapon.Kind.Pistol, 8);
            void Run(float seconds)
            {
                for (float t = 0f; t < seconds; t += Step)
                {
                    wren.Point(false, wren.transform.position + Vector3.up * 1.3f, Vector3.right, hurries: true);
                    wren.Tick(Step);
                    motor.Tick(new Vector2(0f, 1f), true, false, 0f, Step);
                }
            }
            Run(1f);
            wren.Trigger();
            Run(1.2f);
            Assert.AreEqual(7, wren.InHand.Loaded, "she cannot shoot because she runs");
            Assert.Greater(motor.Speed, 4f, "she stays behind with it at her shoulder");
        }

        /// <summary>Whoever shoots has to get out of the way as well.</summary>
        [TestCase(0f, 1f, 2f, 3.2f), TestCase(1f, 0f, 1.9f, 3f), TestCase(-1f, 0f, 1.9f, 3f), TestCase(0f, -1f, 1.6f, 2.4f)]
        public void SheIsQuickOnHerFeetWhileSheAims(float right, float ahead, float walks, float hurries)
        {
            var motor = wren.GetComponent<PlayerMotor>();
            Give(Weapon.Kind.Pistol, 8);
            foreach (bool hurry in new[] { false, true })
            {
                for (int i = 0; i < 50; i++)
                {
                    wren.Point(true, wren.transform.position + Vector3.up * 1.5f, Vector3.forward);
                    wren.Tick(Step);
                    motor.Tick(new Vector2(right, ahead), hurry, false, 0f, Step);
                }
                Assert.Greater(motor.Speed, hurry ? hurries : walks, hurry ? "in a hurry" : "without hurrying");
                Assert.Less(motor.Speed, 4f);
                Assert.Less(Vector3.Angle(wren.transform.forward, Vector3.forward), 4f, "she looks away from what she aims at");
            }
        }

        [Test]
        public void WhoeverShootsOnTheRunKeepsItUp()
        {
            var motor = wren.GetComponent<PlayerMotor>();
            Give(Weapon.Kind.Pistol, 8);
            float lowest = 1f;
            for (int i = 0; i < 100; i++)
            {
                if (i % 20 == 0) wren.Trigger();
                wren.Point(false, wren.transform.position + Vector3.up * 1.3f, Vector3.right, hurries: true);
                wren.Tick(Step);
                motor.Tick(new Vector2(0f, 1f), true, false, 0f, Step);
                if (i > 30) lowest = Mathf.Min(lowest, wren.Raise);
            }
            Assert.AreEqual(1f, lowest, 0.01f, "it goes up and down between two shots");
            Assert.Less(wren.InHand.Loaded, 5);
            Assert.Greater(motor.Speed, 2.9f, "she stands and shoots");
        }

        [Test]
        public void SheLetsItDownToLoadIt()
        {
            Give(Weapon.Kind.Pistol, 3, 8);
            wren.Trigger();
            Wait(0.4f, false, Vector3.up * 1.3f);
            wren.Reload();
            Assert.IsTrue(wren.Loading);
            Assert.IsFalse(wren.Trigger(), "with the magazine in the other hand");
            Wait(0.4f, false, Vector3.up * 1.3f);
            Assert.IsFalse(wren.Levelled);
            Assert.Less(wren.Raise, 0.05f);
        }

        [Test]
        public void HasToWorkTheBoltAndThenToLoadAgain()
        {
            Give(Weapon.Kind.Rifle, 2, 4);
            Aim(Vector3.forward);
            Assert.IsTrue(wren.Trigger());
            Assert.IsFalse(wren.Trigger(), "the bolt is not back yet");
            Wait(2f, true, Vector3.up * 1.4f, Vector3.forward);
            Assert.IsTrue(wren.Trigger());
            Wait(2f, true, Vector3.up * 1.4f, Vector3.forward);
            Assert.AreEqual(0, wren.InHand.Loaded);
            Assert.IsFalse(wren.Trigger(), "it is empty");
            wren.Reload();
            Assert.IsTrue(wren.Loading);
            Assert.IsFalse(wren.Trigger());
            Wait(4f, true, Vector3.up * 1.4f, Vector3.forward);
            Assert.IsFalse(wren.Loading);
            Assert.AreEqual(4, wren.InHand.Loaded, "it takes five, but she had only four");
            Assert.AreEqual(0, wren.InHand.Spare);
            wren.Reload();
            Assert.IsFalse(wren.Loading, "there is nothing left to load");
        }

        [Test]
        public void AShotIsHeardFarAwayAndASwingIsNot()
        {
            Give(Weapon.Kind.Pistol, 8);
            Aim(Vector3.forward);
            heard.Clear();
            wren.Trigger();
            Assert.AreEqual(1, heard.Count);
            Assert.AreSame(report, heard[0].Cue);
            Assert.Greater(heard[0].Carry, 100f);
            Assert.Less(Vector3.Distance(heard[0].Position, wren.transform.position), 2.5f);

            Give(Weapon.Kind.Bat, 0);
            At(new Vector3(0f, 1.2f, 1f));
            Aim(Vector3.forward);
            heard.Clear();
            Assert.IsTrue(wren.Trigger());
            Wait(1f, true, Vector3.up * 1.4f, Vector3.forward);
            Assert.AreEqual(1, heard.Count, "the blow is heard, once");
            Assert.Less(heard[0].Carry, 30f);
        }

        [Test]
        public void ABatOnlyReachesWhatIsClose()
        {
            var near = At(new Vector3(0.2f, 1.2f, 1.1f));
            var far = At(new Vector3(0.6f, 1.2f, 3.5f));
            var behind = At(new Vector3(0f, 1.2f, -1.1f));
            Give(Weapon.Kind.Bat, 0);
            Aim(Vector3.forward);
            Assert.IsTrue(wren.Trigger());
            Assert.IsEmpty(near.Blows, "the bat has not come round yet");
            Wait(1f, true, Vector3.up * 1.4f, Vector3.forward);
            Assert.AreEqual(1, near.Blows.Count);
            Assert.IsEmpty(far.Blows);
            Assert.IsEmpty(behind.Blows);
        }

        /// <summary>As with her fists: nobody has to look straight at what jumps at them.</summary>
        [Test]
        public void ABlowGoesToWhatStandsBesideWhereSheLooks([Values(Weapon.Kind.Knife, Weapon.Kind.Bat, Weapon.Kind.Hatchet)] Weapon.Kind with)
        {
            var beside = At(new Vector3(0.95f, 1.2f, 0.8f)); // fifty degrees to her right
            Give(with, 0);
            Assert.IsTrue(wren.Trigger());
            Wait(1.6f);
            Assert.AreEqual(1, beside.Blows.Count, "it stands a step away from her");
            Assert.Greater(Vector3.Dot(beside.Blows[0].Way, new Vector3(0.95f, 0f, 0.8f).normalized), 0.95f, "and she strikes past it");
        }

        [Test]
        public void ButNotToWhatStandsBehindHer()
        {
            var behind = At(new Vector3(0.7f, 1.2f, -0.8f));
            Give(Weapon.Kind.Bat, 0);
            Assert.IsTrue(wren.Trigger());
            Wait(1.6f);
            Assert.IsEmpty(behind.Blows);
        }

        /// <summary>Whoever stands between her and it is not struck in its place.</summary>
        [Test]
        public void SheDoesNotTurnABlowOnSomebodyBesideHer()
        {
            At(new Vector3(0.95f, 1.2f, 0.8f));
            var neighbour = Box(new Vector3(0.75f, 1f, 0.75f), new Vector3(0.4f, 2f, 0.4f));
            neighbour.AddComponent<Neighbour>();
            var hurt = neighbour.AddComponent<Target>();
            Give(Weapon.Kind.Bat, 0);
            wren.Trigger();
            Wait(1.6f);
            Assert.IsEmpty(hurt.Blows);
        }

        [Test]
        public void AKnifeCutsAndNobodyHearsIt()
        {
            var near = At(new Vector3(0f, 1.2f, 0.9f));
            Give(Weapon.Kind.Knife, 0);
            Aim(Vector3.forward);
            heard.Clear();
            Assert.IsTrue(wren.Trigger());
            Wait(0.7f, true, Vector3.up * 1.4f, Vector3.forward);
            Assert.AreEqual(1, near.Blows.Count);
            Assert.AreEqual(Means.Edge, near.Blows[0].With);
            Assert.IsTrue(heard.All(s => s.Carry <= 3f), "it should not be heard ten metres away");
        }

        [Test]
        public void SheCanStrikeWithoutRaisingItFirst()
        {
            var near = At(new Vector3(0f, 1.2f, 1.1f));
            Give(Weapon.Kind.Bat, 0);
            Assert.IsTrue(wren.Trigger(), "she knows what to do with it");
            Wait(1.4f);
            Assert.AreEqual(1, near.Blows.Count);
            Assert.AreEqual(Means.Blunt, near.Blows[0].With);
            Wait(1.5f);
            Assert.IsFalse(wren.Aiming, "and she lets it down again");
        }

        [Test]
        public void AShotgunIsStrongCloseByAndWeakFarAway()
        {
            float Hits(float away)
            {
                var target = At(new Vector3(0f, 1.3f, away));
                Give(Weapon.Kind.Shotgun, 2);
                Aim(Vector3.forward);
                wren.Trigger();
                float power = target.Blows.Sum(b => b.Power);
                Object.DestroyImmediate(target.gameObject);
                Physics.SyncTransforms();
                Wait(3f);
                return power;
            }
            Random.InitState(5);
            float close = Hits(4f), distant = Hits(25f);
            Assert.Greater(close, 3f);
            Assert.Less(distant, close * 0.5f);
        }

        [Test]
        public void NeverPointsItAtSomebody()
        {
            var neighbour = Box(new Vector3(0f, 1f, 8f), new Vector3(0.6f, 2f, 0.6f)).AddComponent<Neighbour>();
            Give(Weapon.Kind.Rifle, 5);
            Aim(Vector3.forward);
            Assert.IsTrue(wren.Lowered, "she points it at a neighbour");
            Assert.IsFalse(wren.Trigger());
            Assert.AreEqual(5, wren.InHand.Loaded);
            Object.DestroyImmediate(neighbour.gameObject);
            Physics.SyncTransforms();
            Wait(0.5f, true, Vector3.up * 1.4f, Vector3.forward);
            Assert.IsFalse(wren.Lowered);
            Assert.IsTrue(wren.Trigger());
        }

        [Test]
        public void ALoneMissNeverHitsABystander()
        {
            // Somebody just beside where she aims: the pellets that would reach them stop short.
            var bystander = Box(new Vector3(0.75f, 1f, 9f), new Vector3(0.5f, 2f, 0.5f));
            var hurt = bystander.AddComponent<Target>();
            bystander.AddComponent<Neighbour>();
            Give(Weapon.Kind.Shotgun, 2);
            for (int i = 0; i < 6; i++)
            {
                Aim(Vector3.forward);
                wren.Trigger();
                wren.InHand.Find(0, 2);
                wren.Reload();
                Wait(3f, true, Vector3.up * 1.4f, Vector3.forward);
            }
            Assert.IsEmpty(hurt.Blows);
        }

        [Test]
        public void PutsItAwayAndTakesTheRecorderBack()
        {
            Give(Weapon.Kind.Pistol, 8);
            Assert.IsTrue(carrier.Stowed);
            wren.PutAwayOrDraw();
            Assert.IsNull(wren.InHand);
            Assert.IsTrue(carrier.Holding);
            Assert.IsFalse(wren.Aiming);
            wren.PutAwayOrDraw();
            Assert.AreEqual(Weapon.Kind.Pistol, wren.InHand.Is);
            Assert.IsTrue(carrier.Stowed);
        }

        [Test]
        public void ChangesBetweenOnlyWhatSheHasFound()
        {
            wren.PutAwayOrDraw();
            Assert.IsNull(wren.InHand, "she has found nothing yet");
            Give(Weapon.Kind.Bat, 0);
            Give(Weapon.Kind.Rifle, 5);
            Assert.AreEqual(Weapon.Kind.Rifle, wren.InHand.Is);
            wren.Change(1);
            Assert.AreEqual(Weapon.Kind.Bat, wren.InHand.Is);
            wren.Change(1);
            Assert.AreEqual(Weapon.Kind.Rifle, wren.InHand.Is);
            wren.Change(-1);
            Assert.AreEqual(Weapon.Kind.Bat, wren.InHand.Is);
            Assert.AreEqual(1, wren.GetComponentsInChildren<Weapon>(true).Count(w => w.InUse), "only one is in her hands");
        }

        [Test]
        public void ABoxOfRoundsIsKeptForAGunSheHasNotFoundYet()
        {
            var box = Lying(Weapon.Kind.Rifle, 6, new Vector3(0f, 0f, 0.8f), onlyRounds: true);
            Wait(0.1f);
            Assert.IsTrue(wren.Take());
            Assert.IsNull(wren.InHand, "there is no gun in the box");
            Assert.IsFalse(box.gameObject.activeInHierarchy);
            Give(Weapon.Kind.Rifle, 5);
            Assert.AreEqual(5, wren.InHand.Loaded);
            Assert.AreEqual(6, wren.InHand.Spare);
        }

        [Test]
        public void ASecondGunOfTheSameKindGivesItsRounds()
        {
            Give(Weapon.Kind.Rifle, 5);
            Give(Weapon.Kind.Rifle, 4);
            Assert.AreEqual(5, wren.InHand.Loaded);
            Assert.AreEqual(4, wren.InHand.Spare);
        }

        [Test]
        public void FacesWhereSheAimsAndHurriesWithoutSprinting()
        {
            var motor = wren.GetComponent<PlayerMotor>();
            Give(Weapon.Kind.Rifle, 5);
            for (int i = 0; i < 60; i++)
            {
                wren.Point(true, wren.transform.position + Vector3.up * 1.5f, Vector3.right);
                wren.Tick(Step);
                motor.Tick(new Vector2(0f, 1f), true, false, 0f, Step); // she walks north and looks east
            }
            Assert.Less(Vector3.Angle(wren.transform.forward, Vector3.right), 4f);
            Assert.Greater(wren.transform.position.z, 0.8f);
            Assert.That(motor.Speed, Is.InRange(2.9f, 4f), "she creeps, or she sprints with a rifle at her shoulder");
            wren.Point(false, Vector3.up, Vector3.right);
            for (int i = 0; i < 60; i++) { wren.Tick(Step); motor.Tick(new Vector2(0f, 1f), true, false, 0f, Step); }
            Assert.Less(Vector3.Angle(wren.transform.forward, Vector3.forward), 4f);
            Assert.Greater(motor.Speed, 4f);
        }

        [Test]
        public void SheCannotShootWhileSheRollsOrIsHeld()
        {
            var motor = wren.GetComponent<PlayerMotor>();
            Give(Weapon.Kind.Pistol, 8);
            Aim(Vector3.forward);
            Assert.IsTrue(motor.Dodge(Vector2.up, 0f));
            wren.Point(true, wren.transform.position + Vector3.up * 1.3f, Vector3.forward);
            Assert.IsFalse(wren.Trigger(), "in the middle of a roll");
            Assert.AreEqual(8, wren.InHand.Loaded);
            for (int i = 0; i < 60; i++) { wren.Tick(Step); motor.Tick(Vector2.zero, false, false, 0f, Step); }
            Aim(Vector3.forward);
            Assert.IsTrue(wren.Trigger());
            for (int i = 0; i < 90; i++) { wren.Point(false, wren.transform.position + Vector3.up * 1.3f, Vector3.forward); wren.Tick(Step); motor.Tick(Vector2.zero, false, false, 0f, Step); }
            int loaded = wren.InHand.Loaded;
            wren.Trigger();
            Assert.IsTrue(motor.Dodge(Vector2.up, 0f));
            for (int i = 0; i < 90; i++) { wren.Tick(Step); motor.Tick(Vector2.zero, false, false, 0f, Step); }
            Assert.AreEqual(loaded, wren.InHand.Loaded, "whoever throws herself aside has changed her mind");
        }

        // ---- helpers ----

        void Give(Weapon.Kind kind, int rounds, int spare = 0)
        {
            var found = Lying(kind, rounds, wren.transform.position + Vector3.forward * 0.5f);
            Wait(0.05f);
            Assert.AreSame(found, wren.Near);
            wren.Take();
            if (spare > 0) wren.InHand.Find(0, spare);
            Wait(1f);
        }

        void Aim(Vector3 way) => Wait(1f, true, wren.transform.position + Vector3.up * 1.3f, way);

        void Wait(float seconds, bool aim = false, Vector3 eye = default, Vector3 look = default)
        {
            Physics.SyncTransforms();
            for (float t = 0f; t < seconds; t += Step)
            {
                wren.Point(aim, eye, aim ? look : Vector3.forward);
                wren.Tick(Step);
            }
        }

        Weapon Make(Weapon.Kind kind)
        {
            var weapon = Spawn(kind.ToString()).AddComponent<Weapon>();
            weapon.Configure(kind, Weapon.Of(kind).Swings ? thud : report);
            return weapon;
        }

        Found Lying(Weapon.Kind kind, int rounds, Vector3 at, bool onlyRounds = false)
        {
            var found = Spawn("Lying there").AddComponent<Found>();
            found.transform.position = at;
            found.Configure(kind, rounds, onlyRounds);
            return found;
        }

        Target At(Vector3 place)
        {
            var target = Box(place, Vector3.one * 0.6f).AddComponent<Target>();
            target.GetComponent<Collider>().isTrigger = true; // some of them she can walk through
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

        void Ground() => Box(new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f)).name = "Ground";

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
