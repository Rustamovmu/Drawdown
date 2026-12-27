using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What a deer, a fox and a crow do, on an empty plain.</summary>
    public class AnimalTests
    {
        const float Step = 1f / 30f;

        /// <summary>Something that hunts, wherever it is put.</summary>
        class Something : MonoBehaviour, IHunter
        {
            public event System.Action Caught;
            public string[] Lesson => new[] { "", "" };
            public float HoldsFor => 0f;
            public float Threat { get; set; } = 1f;
            public void LetGo() => Caught?.Invoke();
        }

        readonly List<Object> spawned = new List<Object>();
        Transform wren;

        [SetUp]
        public void SetUp()
        {
            var plain = Spawn("Plain");
            plain.AddComponent<BoxCollider>().size = new Vector3(900f, 1f, 900f);
            plain.transform.position = Vector3.down * 0.5f;
            wren = Spawn("Wren").transform;
            wren.position = new Vector3(0f, 0f, -300f);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var thing in spawned) if (thing != null) Object.DestroyImmediate(thing);
            spawned.Clear();
        }

        // ---- a life of their own ----

        [Test]
        public void ADeerThatNobodyDisturbsEatsAndWandersAndStaysWhereItLives()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            bool ate = false, walked = false;
            for (float t = 0f; t < 90f; t += Step)
            {
                deer.Tick(Step);
                ate |= deer.State == Animal.Mood.Feeding;
                walked |= deer.State == Animal.Mood.Strolling && deer.Speed > 0.5f;
                Assert.AreNotEqual(Animal.Mood.Fleeing, deer.State, "there is nobody to run from");
                Assert.Less(deer.transform.position.magnitude, 26f);
            }
            Assert.IsTrue(ate, "it never lowered its head");
            Assert.IsTrue(walked, "it never took a step");
        }

        [Test]
        public void ItsFeetDoNotSlide()
        {
            foreach (var kind in new[] { Animal.Kind.Deer, Animal.Kind.Fox })
            {
                var one = One(kind, Vector3.zero);
                Shoot(one.transform.position + Vector3.back * 40f);
                Run(one, 2f);
                Vector3 from = one.transform.position;
                float stride = one.Stride, went = 0f, rounds = 0f;
                for (int i = 0; i < 30; i++)
                {
                    one.Tick(Step);
                    rounds += Mathf.Repeat(one.Stride - stride, 1f);
                    stride = one.Stride;
                    went += Vector3.Distance(from, one.transform.position);
                    from = one.transform.position;
                }
                Assert.Greater(went, 5f, kind + " hardly moves");
                Assert.AreEqual(one.Is.RunStride, went / rounds, 0.05f, kind + ": one round of its legs has to be as long as the way it goes");
            }
        }

        // ---- they run ----

        [Test]
        public void AShotFarAwayDrivesADeerOffAwayFromIt()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            Shoot(new Vector3(0f, 1f, -90f));
            Assert.AreEqual(Animal.Mood.Fleeing, deer.State);
            Run(deer, 4f);
            Assert.Greater(deer.transform.position.z, 25f, "away from where it came from");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, deer.transform.eulerAngles.y), 50f);
        }

        [Test]
        public void ItCalmsDownAgainFarAway()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            Shoot(new Vector3(0f, 1f, -60f));
            Run(deer, 40f);
            Assert.AreNotEqual(Animal.Mood.Fleeing, deer.State);
            Vector3 home = deer.transform.position;
            Assert.Greater(home.magnitude, 40f);
            Run(deer, 60f);
            Assert.Less(Vector3.Distance(home, deer.transform.position), 30f, "it stays where it has run to");
        }

        [Test]
        public void AStepMakesItListenAndALouderOneMakesItRun()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            Make(new Vector3(0f, 0f, -12f), 14f);
            Assert.AreEqual(Animal.Mood.Listening, deer.State, "just about to be heard");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(180f, AfterTurning(deer, 2.6f))), 40f, "it looks to where the sound was"); // first with its head, then it turns
            Make(new Vector3(0f, 0f, -12f), 40f);
            Assert.AreEqual(Animal.Mood.Fleeing, deer.State);
        }

        [Test]
        public void NobodyRunsFromAnEcho()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            WorldSound.Make(new WorldSound(null, 0, new Vector3(0f, 0f, -5f), 90f, echo: true));
            Assert.AreNotEqual(Animal.Mood.Fleeing, deer.State);
        }

        [Test]
        public void WhoCreepsGetsMuchNearerThanWhoWalks()
        {
            float walking = ComesNear(Stance.Standing), creeping = ComesNear(Stance.Crouching);
            Assert.Greater(walking, 16f);
            Assert.Less(walking, 40f);
            Assert.Less(creeping, walking * 0.62f);
            Assert.Greater(creeping, 5f);
        }

        [Test]
        public void ItRunsFromWhateverHunts()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            var it = Spawn("Something").AddComponent<Something>();
            Hunters.Wakes(it);
            try
            {
                it.transform.position = new Vector3(60f, 0f, 0f);
                Run(deer, 1f);
                Assert.AreNotEqual(Animal.Mood.Fleeing, deer.State, "far away");
                it.transform.position = new Vector3(18f, 0f, 0f);
                Run(deer, 1f);
                Assert.AreEqual(Animal.Mood.Fleeing, deer.State);
                Run(deer, 3f);
                Assert.Less(deer.transform.position.x, -10f);
            }
            finally { Hunters.Rests(it); }
        }

        [Test]
        public void WhenOneRunsTheWholeHerdRuns()
        {
            var one = One(Animal.Kind.Deer, Vector3.zero);
            var other = One(Animal.Kind.Deer, new Vector3(7f, 0f, 3f));
            var fox = One(Animal.Kind.Fox, new Vector3(-6f, 0f, 3f));
            other.Follows = one;
            one.Struck(new Blow(Vector3.up, Vector3.forward, 0.1f));
            Run(other, 0.6f);
            Assert.AreEqual(Animal.Mood.Fleeing, other.State);
            Run(fox, 0.6f);
            Assert.AreNotEqual(Animal.Mood.Fleeing, fox.State, "that is none of its business");
        }

        [Test]
        public void ItGoesRoundAWall()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            var wall = Spawn("Wall");
            wall.AddComponent<BoxCollider>().size = new Vector3(14f, 4f, 1f);
            wall.transform.position = new Vector3(0f, 2f, 16f);
            Physics.SyncTransforms();
            Shoot(new Vector3(0f, 1f, -60f));
            for (float t = 0f; t < 6f; t += Step)
            {
                deer.Tick(Step);
                Vector3 at = deer.transform.position;
                Assert.IsFalse(Mathf.Abs(at.x) < 7f && Mathf.Abs(at.z - 16f) < 0.5f, "it runs through the wall at " + at);
            }
            Assert.Greater(deer.transform.position.z, 22f);
        }

        [Test]
        public void ItKeepsToWhereItMayGo()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            deer.MayGo = at => at.z < 20f; // the lake begins there
            Shoot(new Vector3(0f, 1f, -60f));
            for (float t = 0f; t < 8f; t += Step)
            {
                deer.Tick(Step);
                Assert.Less(deer.transform.position.z, 20.5f, "it runs into the lake");
            }
            Assert.Greater(Footpath.Flat(deer.transform.position).magnitude, 20f, "it does run");
        }

        // ---- the hunt ----

        [TestCase(Animal.Kind.Deer, Weapon.Kind.Rifle, 1)]
        [TestCase(Animal.Kind.Deer, Weapon.Kind.Pistol, 2)]
        [TestCase(Animal.Kind.Deer, Weapon.Kind.Knife, 2)]
        [TestCase(Animal.Kind.Fox, Weapon.Kind.Rifle, 1)]
        [TestCase(Animal.Kind.Fox, Weapon.Kind.Pistol, 1)]
        [TestCase(Animal.Kind.Fox, Weapon.Kind.Knife, 1)]
        public void ThisManyHitsEndIt(Animal.Kind kind, Weapon.Kind with, int hits)
        {
            var one = One(kind, Vector3.zero);
            for (int i = 1; i <= hits; i++)
            {
                Assert.IsFalse(one.Dead, "after " + (i - 1));
                Assert.IsFalse(one.Unmarked);
                one.Struck(new Blow(Vector3.up, Vector3.forward, Weapon.Of(with).Power, Weapon.Of(with).Swings ? Means.Edge : Means.Shot));
                if (i < hits) Assert.AreEqual(Animal.Mood.Fleeing, one.State, "it runs, hurt");
            }
            Assert.IsTrue(one.Dead);
            Assert.IsTrue(one.Unmarked, "nobody needs to shoot at it again");
            Vector3 at = one.transform.position;
            Run(one, 5f);
            Assert.AreEqual(at.x, one.transform.position.x, 1.5f, "it lies where it fell");
            Assert.AreEqual(0f, one.Speed);
        }

        /// <summary>Something with an engine.</summary>
        class Car : Vehicle
        {
            public float goes;
            public override float Speed => goes;
            public override float NoiseRadius => 0f;
            public override float SafeToLeave => 1f;
            public override bool Lit => false;
            public override void LightsOut(float seconds) { }
            public override void Drive(float steer, float pedal, bool hard) { }
        }

        [Test]
        public void ACarEndsItOnlyWhenItIsFast()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            var car = Spawn("Car").AddComponent<Car>();
            car.transform.position = Vector3.right * 1.2f;
            Run(deer, 0.3f);
            Assert.IsFalse(deer.Dead, "it only stands there");
            car.goes = 3f;
            Run(deer, 0.3f);
            Assert.IsFalse(deer.Dead, "it only rolls");
            deer.Lives(Vector3.zero, 0f);
            car.goes = 14f;
            Run(deer, 0.3f);
            Assert.IsTrue(deer.Dead);
        }

        [Test]
        public void ItSaysSoWhenItDies()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            Animal fell = null;
            Animal.Fell += Note;
            deer.Struck(new Blow(Vector3.up, Vector3.forward, 9f));
            Animal.Fell -= Note;
            Assert.AreSame(deer, fell);
            void Note(Animal one) => fell = one;
        }

        [Test]
        public void ItCanLiveAgainSomewhereElse()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            deer.Struck(new Blow(Vector3.up, Vector3.forward, 9f));
            deer.Lives(new Vector3(50f, 0f, 50f), 90f);
            Assert.IsFalse(deer.Dead);
            Assert.AreEqual(50f, deer.transform.position.x, 0.01f);
            deer.Struck(new Blow(Vector3.up, Vector3.forward, 1f));
            Assert.IsFalse(deer.Dead, "as healthy as before");
        }

        [Test]
        public void AnAnimalIsNobodyToBeAfraidOfAndNobodySheSpares()
        {
            var deer = One(Animal.Kind.Deer, Vector3.zero);
            Assert.IsNull(deer.GetComponent<IHunter>());
            Assert.IsNull(deer.GetComponent<ISpared>());
            Assert.IsNotNull(deer.GetComponent<ITakesAHit>());
        }

        // ---- crows ----

        [Test]
        public void CrowsPeckAndHopAndFlyUpAtAShot()
        {
            var crows = Flock(6, Vector3.zero);
            Run(crows, 20f);
            Assert.AreEqual(Crows.Mood.Feeding, crows.State);
            for (int i = 0; i < 6; i++) Assert.Less(Vector3.Distance(crows.Where(i), Vector3.zero), 9f);
            Shoot(new Vector3(0f, 1f, -50f));
            Run(crows, 3f);
            Assert.AreEqual(Crows.Mood.Flying, crows.State);
            for (int i = 0; i < 6; i++) Assert.Greater(crows.Where(i).y, 3f, "crow " + i + " is still on the ground");
        }

        [Test]
        public void ADoorNearThemDrivesThemUpAndOneFarAwayDoesNot()
        {
            var crows = Flock(6, Vector3.zero);
            Make(new Vector3(0f, 0f, -58f), 60f);
            Assert.AreEqual(Crows.Mood.Feeding, crows.State);
            Make(new Vector3(0f, 0f, -20f), 60f);
            Assert.AreEqual(Crows.Mood.Flying, crows.State);
        }

        [Test]
        public void TheyComeDownAgainSomewhereElse()
        {
            var crows = Flock(6, Vector3.zero);
            crows.NextPlace = from => new Vector3(70f, 0f, 20f);
            Shoot(new Vector3(0f, 1f, -50f));
            Run(crows, 45f);
            Assert.AreEqual(Crows.Mood.Feeding, crows.State);
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(0f, crows.Where(i).y, 0.1f);
                Assert.Less(Vector3.Distance(crows.Where(i), new Vector3(70f, 0f, 20f)), 9f);
            }
        }

        [Test]
        public void OneCrowFallsAndTheOthersFly()
        {
            var crows = Flock(6, Vector3.zero);
            crows.Struck(2, new Blow(crows.Where(2), Vector3.forward, 1f));
            Assert.AreEqual(5, crows.Alive);
            Assert.AreEqual(Crows.Mood.Flying, crows.State);
            Run(crows, 3f);
            Assert.AreEqual(0f, crows.Where(2).y, 0.12f, "it lies on the ground");
            Assert.Greater(crows.Where(1).y, 3f);
        }

        [Test]
        public void AStepNearThemIsEnough()
        {
            var crows = Flock(6, Vector3.zero);
            wren.position = new Vector3(0f, 0f, -30f);
            Run(crows, 1f);
            Assert.AreEqual(Crows.Mood.Feeding, crows.State);
            wren.position = new Vector3(0f, 0f, -11f);
            Run(crows, 1f);
            Assert.AreEqual(Crows.Mood.Flying, crows.State);
        }

        // ---- helpers ----

        float ComesNear(Stance how)
        {
            var motor = wren.GetComponent<PlayerMotor>();
            if (motor == null) (motor = wren.gameObject.AddComponent<PlayerMotor>()).enabled = false;
            for (int i = 0; i < 15; i++) motor.Tick(Vector2.zero, false, how == Stance.Crouching, 0f, Step);
            Assert.AreEqual(how, motor.Stance);
            var deer = One(Animal.Kind.Deer, new Vector3(200f, 0f, 0f));
            for (float away = 60f; away > 1f; away -= Step)
            {
                wren.position = deer.transform.position + Vector3.back * away;
                deer.Tick(Step);
                if (deer.State == Animal.Mood.Fleeing) return away;
            }
            return 0f;
        }

        static float AfterTurning(Animal one, float seconds)
        {
            Run(one, seconds);
            return one.transform.eulerAngles.y;
        }

        static void Run(Animal one, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) one.Tick(Step);
        }

        static void Run(Crows all, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) all.Tick(Step);
        }

        static void Shoot(Vector3 at) => Make(at, Weapon.Of(Weapon.Kind.Rifle).Carry);
        static void Make(Vector3 at, float carry) => WorldSound.Make(new WorldSound(null, 0, at, carry));

        Animal One(Animal.Kind kind, Vector3 at)
        {
            var one = Spawn(kind.ToString()).AddComponent<Animal>();
            one.enabled = false;
            one.Configure(kind, wren, null);
            one.Lives(at, 0f);
            return one;
        }

        Crows Flock(int many, Vector3 at)
        {
            var crows = Spawn("Crows").AddComponent<Crows>();
            crows.enabled = false;
            crows.Configure(many, wren, null);
            crows.Lands(at);
            return crows;
        }

        GameObject Spawn(string name)
        {
            var thing = new GameObject(name);
            spawned.Add(thing);
            return thing;
        }
    }
}
