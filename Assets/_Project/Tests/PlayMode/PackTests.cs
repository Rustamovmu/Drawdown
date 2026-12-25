using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Mood = Drawdown.Pack.Mood;
using Dogs = Drawdown.Hound.Mood;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Drowned dogs. They are faster than she is, and they cannot climb.</summary>
    public class PackTests
    {
        const float Step = 1f / 30f;

        readonly List<Object> spawned = new List<Object>();
        readonly List<WorldSound> heard = new List<WorldSound>();
        Transform wren, eyes;
        SoundCue howl, bark, whistle;
        Pack pack;
        Hound[] dogs;
        int caught;

        [SetUp]
        public void SetUp()
        {
            var plain = Spawn("Plain");
            plain.AddComponent<BoxCollider>().size = new Vector3(4000f, 1f, 4000f);
            plain.transform.position = Vector3.down * 0.5f;
            wren = Spawn("Wren").transform;
            eyes = Spawn("Eyes").transform;
            howl = Cue("HOWL", 120f);
            bark = Cue("BARK", 40f);
            whistle = Cue("WHISTLE", 20f);
            pack = Spawn("Pack").AddComponent<Pack>();
            dogs = Enumerable.Range(0, 6).Select(i =>
            {
                var dog = Spawn("Dog " + i).AddComponent<Hound>();
                dog.gameObject.SetActive(false);
                return dog;
            }).ToArray();
            pack.Configure(wren, eyes, dogs, howl, bark, whistle, null, null, 4);
            pack.enabled = false;
            caught = 0;
            pack.Caught += () => caught++;
            WorldSound.Made += heard.Add;
            heard.Clear();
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
        public void SheHearsThemLongBeforeTheyAreThere()
        {
            Go(600f, () => pack.Now == Mood.Howling);
            Assert.AreEqual(Mood.Howling, pack.Now, "they never come");
            Assert.IsTrue(heard.Any(s => s.Cue == howl));
            Assert.That(pack.Out.Count, Is.InRange(3, 4));
            foreach (var dog in pack.Out) Assert.Greater(Away(dog), 30f);
            float after = 0f;
            Go(60f, () =>
            {
                after += Step;
                return pack.Out.Any(d => Away(d) < 6f);
            });
            Assert.That(after, Is.InRange(5f, 30f), "she has no time to get up on anything");
        }

        [Test]
        public void AWordOverTheRadioDoesNotSendThemAwayButAnotherMatterDoes()
        {
            Director director = Decides();
            pack.Configure(wren, eyes, dogs, howl, bark, whistle, director, null, 4);
            Go(600f, () => pack.Now == Mood.Howling);
            director.Watching = false; // Odell has something to say about it
            Go(8f, () => pack.Now == Mood.Hunting);
            Go(1f);
            Assert.AreEqual(Mood.Hunting, pack.Now);
            director.Busy = true;
            Go(1f, () => pack.Now == Mood.Leaving);
            Assert.AreEqual(Mood.Leaving, pack.Now);
        }

        Director Decides()
        {
            var stalker = Spawn("Stalker").AddComponent<Stalker>();
            stalker.enabled = false;
            var director = Spawn("Director").AddComponent<Director>();
            director.enabled = false;
            director.Configure(wren, eyes, new Drowned[0], stalker, null, 3);
            director.Watching = director.Bold = true;
            return director;
        }

        [Test]
        public void TheyAreFasterThanSheCanRun()
        {
            Comes();
            float closest = 99f;
            Go(30f, () =>
            {
                wren.position += Vector3.back * (5f * Step); // down the street: beside it there is forest
                closest = Mathf.Min(closest, pack.Out.Min(Away));
                return closest < 6f;
            });
            Assert.Less(closest, 6f, "she simply runs away from them");
        }

        [Test]
        public void OneAtATimeLeapsAndWhoeverStandsThereIsBitten()
        {
            Comes();
            int most = 0;
            Go(40f, () =>
            {
                most = Mathf.Max(most, pack.Out.Count(d => d.Now == Dogs.Crouching || d.Now == Dogs.Leaping || d.Now == Dogs.Holding));
                return caught > 0;
            });
            Assert.AreEqual(1, most);
            Assert.AreEqual(1, caught);
            Assert.IsTrue(pack.Lesson.Length == 2 && pack.Lesson.All(l => l.All(HandAlphabet.CanWrite)));
        }

        [Test]
        public void WhoStepsAsideAtTheLastMomentSeesItLandOnItsSide()
        {
            Comes();
            Hound leaper = null;
            Go(40f, () => (leaper = pack.Out.FirstOrDefault(d => d.Now == Dogs.Leaping)) != null);
            Assert.IsNotNull(leaper);
            wren.position += Vector3.Cross(Vector3.up, leaper.transform.forward) * 2.4f;
            Go(1f, () => leaper.Now == Dogs.Sprawled);
            Assert.AreEqual(Dogs.Sprawled, leaper.Now);
            Assert.AreEqual(0, caught);
            leaper.Struck(new Blow(leaper.transform.position, Vector3.forward, 1.1f, Means.Edge));
            Assert.IsTrue(leaper.Dead, "now it should be easy");
        }

        [Test]
        public void OnItsFeetItTakesMoreThanAKnife()
        {
            Comes();
            Hound one = pack.Out[0];
            one.Struck(new Blow(one.transform.position, Vector3.forward, 1.1f, Means.Edge));
            Assert.IsFalse(one.Dead);
            Hound other = pack.Out[1];
            other.Struck(new Blow(other.transform.position, Vector3.forward, 1.6f));
            Assert.IsTrue(other.Dead, "a pistol does nothing");
        }

        [Test]
        public void TheyCannotClimb()
        {
            Comes();
            Box(new Vector3(0f, 0.7f, 0f), new Vector3(2f, 1.4f, 4.5f));
            wren.position = Vector3.up * 1.4f;
            Go(12f, () =>
            {
                Assert.IsFalse(pack.Out.Any(d => d.Now == Dogs.Leaping || d.Now == Dogs.Holding), "it leaps up to her");
                return false;
            });
            Assert.IsTrue(pack.CannotReachHer);
            Assert.IsTrue(heard.Any(s => s.Cue == bark && !s.Echo), "they do not even bark");
            Assert.AreEqual(0, caught);
            Go(60f, () => pack.Now == Mood.Away);
            Assert.AreEqual(Mood.Away, pack.Now, "they stay there for ever");
            Assert.IsTrue(dogs.All(d => !d.gameObject.activeSelf));
        }

        [Test]
        public void HalfOfThemDeadAndTheOthersRun()
        {
            Comes();
            int came = pack.Out.Count;
            foreach (var dog in pack.Out.Take((came + 1) / 2).ToArray()) dog.Struck(new Blow(dog.transform.position, Vector3.forward, 4.5f));
            Assert.AreEqual(Mood.Leaving, pack.Now);
            Go(30f, () => pack.Now == Mood.Away);
            Assert.AreEqual(0, caught);
            Assert.AreEqual(Mood.Away, pack.Now);
            Go(1.5f);
            Assert.IsTrue(heard.Any(s => s.Cue == whistle && s.Echo), "nobody whistles for them");
        }

        [Test]
        public void TheEndOfTheMapDoesNotHoldThem()
        {
            spawned.Add(FootpathTests.Map(50f)); // the edge of town, and she stands out on the road
            wren.position = new Vector3(0f, 0f, -45f);
            Physics.SyncTransforms();
            Go(600f, () => pack.Now == Mood.Howling);
            Assert.AreEqual(Mood.Howling, pack.Now, "they never come");
            for (int i = 0; i < pack.Out.Count; i++) pack.Out[i].transform.position = new Vector3(4f * i - 6f, 0f, 3f * i - 5f);
            Physics.SyncTransforms();
            float nearest = 999f;
            Go(20f, () =>
            {
                if (pack.Out.Count > 0) nearest = Mathf.Min(nearest, pack.Out.Min(Away));
                return nearest < 6f;
            });
            Assert.Less(nearest, 6f, "the end of the map holds them at " + string.Join(" ", pack.Out.Select(d => d.transform.position.ToString())));
        }

        [Test]
        public void ADeadOneDoesNotVanishWhileSheLooksAtIt()
        {
            Go(600f, () => pack.Now == Mood.Howling);
            Hound one = pack.Out[0];
            one.Struck(new Blow(one.transform.position, Vector3.forward, 4.5f, Means.Shot));
            Assert.IsTrue(one.Dead);
            pack.LetGo();
            wren.position = one.transform.position + new Vector3(0f, 0f, -62f); // it has been a good shot
            eyes.SetPositionAndRotation(wren.position + Vector3.up * 1.6f, Quaternion.LookRotation(Vector3.forward));
            Go(2f);
            Assert.IsTrue(one.gameObject.activeSelf, "it is gone before her eyes");
            eyes.rotation = Quaternion.LookRotation(Vector3.back);
            Go(0.2f);
            Assert.IsFalse(one.gameObject.activeSelf, "it lies there for ever");
        }

        [Test]
        public void SheCanGetFreeOfOne()
        {
            Comes();
            Hound holds = null;
            var hers = wren.gameObject.AddComponent<PlayerMotor>().gameObject.AddComponent<Struggle>();
            hers.enabled = wren.GetComponent<PlayerMotor>().enabled = false;
            Go(40f, () => (holds = pack.Out.FirstOrDefault(d => d.Now == Dogs.Holding)) != null);
            Assert.IsNotNull(holds);
            for (int i = 0; i < 6; i++) hers.Pull();
            Assert.AreEqual(Dogs.Sprawled, holds.Now);
            Assert.AreEqual(0, caught);
        }

        [Test]
        public void ShotsAndScreamsBringThemSooner()
        {
            float Waits(int shots)
            {
                pack.Configure(wren, eyes, dogs, howl, bark, whistle, null, null, 4);
                for (int i = 0; i < shots; i++) WorldSound.Make(new WorldSound(null, 0, wren.position, 130f));
                float t = 0f;
                Go(900f, () => { t += Step; return pack.Now != Mood.Away; });
                pack.LetGo();
                return t;
            }
            float quiet = Waits(0), loud = Waits(2);
            Assert.Less(loud, quiet * 0.7f);
        }

        [Test]
        public void WhileTheyAreAwayThereIsNothingToBeAfraidOf()
        {
            Assert.AreEqual(float.MaxValue, Hunters.Nearest(wren.position));
            Comes();
            Assert.Less(Hunters.Nearest(wren.position), 80f);
            pack.LetGo();
            Assert.AreEqual(float.MaxValue, Hunters.Nearest(wren.position));
            Assert.AreEqual(0f, Hunters.Threat);
            Assert.IsTrue(dogs.All(d => !d.gameObject.activeSelf));
        }

        // ---- helpers ----

        void Comes()
        {
            Go(900f, () => pack.Now == Mood.Hunting);
            Assert.AreEqual(Mood.Hunting, pack.Now);
        }

        float Away(Hound dog) => Footpath.Flat(dog.transform.position - wren.position).magnitude;

        void Go(float seconds, System.Func<bool> until = null)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                pack.Tick(Step);
                Physics.SyncTransforms();
                if (until != null && until()) return;
            }
        }

        SoundCue Cue(string label, float carry)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.label = label;
            cue.clips = new AudioClip[1];
            cue.carry = carry;
            spawned.Add(cue);
            return cue;
        }

        void Box(Vector3 at, Vector3 size)
        {
            var box = Spawn("Box");
            box.transform.position = at;
            box.AddComponent<BoxCollider>().size = size;
            Physics.SyncTransforms();
        }

        GameObject Spawn(string name)
        {
            var thing = new GameObject(name);
            spawned.Add(thing);
            return thing;
        }
    }
}
