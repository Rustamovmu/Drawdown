using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>The rules for changing one town into the other, on an empty floor.</summary>
    public class CrossingTests
    {
        const float Step = 1f / 30f;
        const float LongEnough = 12f;

        readonly List<Object> made = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        Crossing crossing;
        PlayerMotor wren;
        SoundCue bell, bark, clatter;

        [SetUp]
        public void SetUp()
        {
            var floor = Make(GameObject.CreatePrimitive(PrimitiveType.Cube));
            floor.transform.position = Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(400f, 1f, 400f);
            wren = Make(new GameObject("Wren")).AddComponent<PlayerMotor>();
            wren.transform.position = new Vector3(0f, 0.05f, -2f);
            crossing = Make(new GameObject("Crossing")).AddComponent<Crossing>();
            crossing.enabled = false; // the tests move time along themselves
            crossing.Configure(wren);
            bell = Cue("CHAPEL BELL", Town.LowTown);
            bark = Cue("DOG BARK", Town.PellLake);
            clatter = Cue("CLATTER", Town.Both);
            heard.Clear();
            WorldSound.Made += heard.Add;
            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WorldSound.Made -= heard.Add;
            foreach (Object thing in made) Object.Destroy(thing);
            made.Clear();
            yield return null;
        }

        // ---- what opens the way ----

        [Test]
        public void ItStartsInPellLakeWithASmallHoleInTheStreet()
        {
            Assert.AreEqual(Town.PellLake, crossing.Here);
            Assert.IsFalse(crossing.Underway);
            Assert.AreEqual(Town.LowTown, crossing.TownAt(Vector3.zero), "nothing shows where the street is thin");
            Assert.AreEqual(Town.PellLake, crossing.TownAt(new Vector3(0f, 0f, 2.5f)), "the hole is as wide as the road");
        }

        [Test]
        public void ATapeOfTheOtherTownOpensTheWay()
        {
            Play(bell, Vector3.right);
            Assert.IsTrue(crossing.Underway, "nothing happened");
            Pass(LongEnough);
            Assert.IsFalse(crossing.Underway, "it never ends");
            Assert.AreEqual(Town.LowTown, crossing.Here);
        }

        [Test]
        public void NothingElseDoes([Values("own town", "neither town", "live", "echo", "tape too far", "Wren too far")] string what)
        {
            switch (what)
            {
                case "own town": Play(bark, Vector3.right); break;
                case "neither town": Play(clatter, Vector3.right); break;
                case "live": WorldSound.Make(new WorldSound(bell, 0, Vector3.right, 30f)); break;
                case "echo": WorldSound.Make(new WorldSound(bell, 0, Vector3.zero, 30f, echo: true)); break;
                case "tape too far": Play(bell, Vector3.right * 9f); break;
                case "Wren too far": Put(new Vector3(0f, 0f, -12f)); Play(bell, Vector3.right); break;
            }
            Pass(1f);
            Assert.IsFalse(crossing.Underway, what + " should not open it");
            Assert.AreEqual(Town.PellLake, crossing.Here);
        }

        [Test]
        public void TheWayBackIsOpenedByTheTownSheCameFrom()
        {
            Play(bell, Vector3.right);
            Pass(LongEnough);
            Play(bell, Vector3.right);
            Assert.IsFalse(crossing.Underway, "the bell belongs here now");
            Play(bark, Vector3.right);
            Pass(LongEnough);
            Assert.AreEqual(Town.PellLake, crossing.Here);
            Assert.AreEqual(Town.LowTown, crossing.TownAt(Vector3.zero), "the hole should be there again");
        }

        // ---- how it goes ----

        [Test]
        public void ItSpreadsOutwardsFromTheThinPlace()
        {
            var order = new List<string>();
            var places = new Dictionary<string, Vector3> { { "her feet", wren.transform.position }, { "the houses", new Vector3(13f, 0f, 0f) }, { "the lake", new Vector3(0f, 0f, 150f) } };
            Town told = Town.Both;
            crossing.Crossed += town => { told = town; order.Add("told"); };
            Play(bell, Vector3.right);
            for (float t = 0f; t < LongEnough; t += Step)
            {
                crossing.Tick(Step);
                foreach (var place in places)
                    if (!order.Contains(place.Key) && crossing.TownAt(place.Value) == Town.LowTown) order.Add(place.Key);
            }
            Assert.AreEqual(Town.LowTown, told);
            CollectionAssert.AreEqual(new[] { "told", "her feet", "the houses", "the lake" }, order.OrderBy(o => o == "told" ? -1 : 0).ToArray());
            Assert.Less(order.IndexOf("told"), order.IndexOf("the houses"), "she was told long after it passed her");
        }

        [Test]
        public void ThingsOfEachTownTakeTurns()
        {
            var old = Thing("today", Town.PellLake, new Vector3(20f, 1f, 0f));
            var new_ = Thing("1954", Town.LowTown, new Vector3(20f, 1f, 0f));
            var far = Thing("today, far away", Town.PellLake, new Vector3(0f, 1f, 120f));
            var both = TwoTownsFor(old, new_, far);
            both.Tick(Step);
            AssertThere(old, true);
            AssertThere(new_, false);

            Play(bell, Vector3.right);
            bool sawThemTogether = false;
            for (float t = 0f; t < LongEnough; t += Step)
            {
                crossing.Tick(Step);
                both.Tick(Step);
                bool oldShows = old.GetComponent<Renderer>().enabled, newShows = new_.GetComponent<Renderer>().enabled;
                Assert.IsTrue(oldShows || newShows, "there was nothing there at all for a moment");
                Assert.IsTrue(old.GetComponent<Collider>().enabled != new_.GetComponent<Collider>().enabled, "she could walk through it, or bump into both");
                sawThemTogether |= oldShows && newShows && far.GetComponent<Collider>().enabled;
            }
            Assert.IsTrue(sawThemTogether, "it changed all at once");
            AssertThere(old, false);
            AssertThere(new_, true);
            AssertThere(far, false);

            crossing.SnapTo(Town.PellLake);
            both.Tick(Step);
            AssertThere(old, true);
            AssertThere(new_, false);
        }

        [Test]
        public void SheIsNeverLeftInsideAWall()
        {
            var house = Thing("1954", Town.LowTown, new Vector3(10f, 2f, 0f), new Vector3(6f, 4f, 6f));
            var both = TwoTownsFor(house);
            both.Tick(Step);
            Play(bell, Vector3.right);
            Put(new Vector3(9f, 0f, 0.5f));
            for (float t = 0f; t < LongEnough; t += Step) { crossing.Tick(Step); both.Tick(Step); }
            Vector3 at = wren.transform.position;
            Assert.Less(at.x, 7f, "she is inside the house, at " + at);
            Assert.Greater(at.x, 4f, "she was thrown right across the street");
            Assert.AreEqual(0f, at.y, 0.3f);
        }

        [Test]
        public void SheIsNotPulledBackBySomethingThatAppearsBehindHer()
        {
            var coat = Thing("somebody's coat", Town.LowTown, new Vector3(0f, 1f, -5f), new Vector3(0.5f, 2f, 0.5f));
            var both = TwoTownsFor(coat);
            both.Tick(Step);
            Play(bell, Vector3.right);
            Put(new Vector3(0f, 0f, -8f));
            for (float t = 0f; t < LongEnough; t += Step) { crossing.Tick(Step); both.Tick(Step); }
            Assert.AreEqual(-8f, wren.transform.position.z, 0.1f, "she was moved for no reason");
        }

        [Test]
        public void SheCanBeSentHomeAtOnce()
        {
            Play(bell, Vector3.right);
            Pass(2.5f);
            crossing.SnapTo(Town.PellLake);
            Assert.IsFalse(crossing.Underway);
            Assert.AreEqual(Town.PellLake, crossing.Here);
            Assert.AreEqual(Town.PellLake, crossing.TownAt(new Vector3(3f, 0f, 0f)));
        }

        [Test]
        public void SoundTravelsFurtherInLowTown()
        {
            var sound = new WorldSound(clatter, 0, Vector3.zero, 10f);
            Assert.AreEqual(0f, sound.LoudnessAt(Vector3.right * 12f));
            crossing.SnapTo(Town.LowTown);
            Assert.Greater(sound.LoudnessAt(Vector3.right * 12f), 0f);
            crossing.SnapTo(Town.PellLake);
            Assert.AreEqual(0f, sound.LoudnessAt(Vector3.right * 12f));
        }

        // ---- what comes through ----

        [Test]
        public void TheOtherTownCanBeHeardAndRecordedWhereTheStreetIsThin()
        {
            var thin = Make(new GameObject("Thin place")).AddComponent<ThinPlace>();
            thin.enabled = false;
            thin.Configure(crossing, bark, bell);
            var recorder = Make(new GameObject("Recorder")).AddComponent<TapeRecorder>();
            recorder.enabled = false;
            recorder.transform.position = new Vector3(2f, 1f, 0f);
            recorder.StartRecording();
            for (float t = 0f; t < 16f; t += Step) { thin.Tick(Step); if (t < 7.9f || !heard.Any()) recorder.Tick(Step); }
            var echoes = heard.Where(s => s.Echo).ToArray();
            Assert.That(echoes.Length, Is.InRange(2, 5), "in sixteen seconds");
            Assert.IsTrue(echoes.All(s => s.Cue == bell && !s.FromTape));
            Assert.Greater(echoes[0].LoudnessAt(new Vector3(6f, 0f, 0f)), 0f, "cannot be heard from the pavement");
            Assert.AreEqual(0f, echoes[0].LoudnessAt(new Vector3(0f, 0f, 30f)), "can be heard all over town");

            heard.Clear();
            crossing.SnapTo(Town.LowTown);
            for (float t = 0f; t < 10f; t += Step) thin.Tick(Step);
            Assert.IsTrue(heard.Any() && heard.All(s => s.Echo && s.Cue == bark), "no way back");
        }

        [Test]
        public void TheLamplighterDoesNotHearEchoes()
        {
            var it = Make(new GameObject("Lamplighter")).AddComponent<Lamplighter>();
            it.enabled = false;
            it.transform.position = new Vector3(5f, 0f, 5f);
            it.Configure(wren.transform, null, new Vector3[0]);
            WorldSound.Make(new WorldSound(bell, 0, Vector3.zero, 30f, echo: true));
            it.Tick(Step);
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State, "it would be drawn there for ever");
            WorldSound.Make(new WorldSound(bell, 0, Vector3.zero, 30f, fromTape: true));
            it.Tick(Step);
            Assert.AreNotEqual(Lamplighter.Mood.Patrolling, it.State, "it should hear the tape");
        }

        // ---- helpers ----

        T Make<T>(T thing) where T : Object
        {
            made.Add(thing);
            return thing;
        }

        SoundCue Cue(string label, Town town)
        {
            var cue = Make(ScriptableObject.CreateInstance<SoundCue>());
            cue.label = label;
            cue.town = town;
            return cue;
        }

        BelongsTo Thing(string name, Town town, Vector3 at, Vector3? size = null)
        {
            var thing = Make(GameObject.CreatePrimitive(PrimitiveType.Cube));
            thing.name = name;
            thing.transform.position = at;
            thing.transform.localScale = size ?? Vector3.one * 2f;
            thing.AddComponent<Light>().type = LightType.Point;
            var owner = thing.AddComponent<BelongsTo>();
            owner.town = town;
            return owner;
        }

        TwoTowns TwoTownsFor(params BelongsTo[] things)
        {
            var both = Make(new GameObject("Two towns")).AddComponent<TwoTowns>();
            both.enabled = false;
            both.Configure(crossing, things);
            return both;
        }

        static void AssertThere(BelongsTo thing, bool there)
        {
            Assert.AreEqual(there, thing.GetComponent<Renderer>().enabled, thing.name + " to be seen");
            Assert.AreEqual(there, thing.GetComponent<Collider>().enabled, thing.name + " to be bumped into");
            Assert.AreEqual(there, thing.GetComponent<Light>().enabled, thing.name + " to give light");
        }

        static void Play(SoundCue cue, Vector3 at) => WorldSound.Make(new WorldSound(cue, 0, at, 18f, fromTape: true));

        void Pass(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) crossing.Tick(Step);
        }

        void Put(Vector3 at)
        {
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.position = at + Vector3.up * 0.05f;
            body.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
