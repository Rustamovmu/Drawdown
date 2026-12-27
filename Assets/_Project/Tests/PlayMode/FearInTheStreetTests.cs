using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Fact = Drawdown.Story.Fact;
using Mood = Drawdown.Director.Mood;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Being afraid in the real town: who comes, what falls silent, whose voice it was, and the stone by the water.</summary>
    public class FearInTheStreetTests
    {
        const float Step = 1f / 30f;
        static readonly Vector3 OnTheMud = new Vector3(2f, 0f, 124f);

        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        Keyboard keyboard;
        string folder;
        Chapter chapter;
        PlayerMotor wren;
        TapeRecorder recorder;
        Director director;
        Roll roll;
        Memorial stone;
        readonly List<string> said = new List<string>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("Test keyboard");
            Time.captureDeltaTime = Step;
            SavedGame.Folder = folder = Path.Combine(Application.temporaryCachePath, "saved " + Guid.NewGuid());
            Directory.CreateDirectory(folder);
            Chapter.Wanted = Director.Wanted = true;
            yield return Load();
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            chapter = Object.FindFirstObjectByType<Chapter>();
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            recorder = Object.FindFirstObjectByType<TapeRecorder>();
            director = Object.FindFirstObjectByType<Director>();
            roll = Object.FindFirstObjectByType<Roll>();
            stone = Object.FindFirstObjectByType<Memorial>();
            said.Clear();
            chapter.Air.Speaks += (who, _) => said.Add(who + ": " + chapter.Air.Words);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Chapter.Wanted = Director.Wanted = false;
            Dread.Level = Dread.Mourning = 0f;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SavedGame.Folder = null;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        // ---- who they were ----

        [UnityTest]
        public IEnumerator EverythingThatCanBeEndedWasSomebody()
        {
            var neither = Mortal().Where(m => m is Hound || m is Home).ToArray(); // dogs, and whoever is only paper: nobody has cut a name for them
            foreach (var one in neither) Assert.IsNull(Lost.Of(one.name), one.name + " is on the stone");
            Assert.AreEqual(12, neither.Length, "six dogs and six houses");
            var mortals = Mortal().Except(neither).ToArray();
            CollectionAssert.AreEquivalent(Lost.All.Select(l => l.Key), mortals.Select(m => m.name));
            foreach (var one in mortals)
            {
                var last = Object.FindObjectsByType<LastWords>(FindObjectsSortMode.None).Single(l => l.Cue.name == Lost.Of(one.name).Cue);
                Assert.AreSame(one, last.Mortal);
                Assert.IsNotNull(last.GetComponent<AudioLowPassFilter>(), one.name + " can be understood without a tape");
            }
            var hidden = mortals.Where(m => !m.gameObject.activeInHierarchy).Select(m => m.name).ToArray();
            CollectionAssert.AreEquivalent(Enumerable.Range(9, 6).Select(i => "The Drowned " + i), hidden, "those who follow her are not there yet");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SheTapesItHearsWhoItWasAndWritesTheNameOnTheStone()
        {
            yield return Continue(Fact.MetOdell);
            var it = Mortal().Single(m => m.name == "The Drowned 1");
            Vector3 there = it.transform.position;
            Put(there - it.transform.forward * 1.6f + Vector3.up * 0.1f, it.transform.eulerAngles.y);
            yield return null;
            ((Drowned)it).Struck(new Blow(there + Vector3.up, it.transform.forward, 9f));
            Hold(Key.R);
            yield return Wait(0.3f);
            Assert.AreEqual(TapeRecorder.State.Recording, recorder.Mode, "she cannot record");
            yield return Wait(7.4f);
            LetGo();
            yield return null;
            yield return null;
            Assert.AreEqual("1 A VOICE", OnTheTape());
            yield return Until(() => said.Any(s => s.Contains("RED KEY")), 8f, "nobody tells her what a tape is good for");
            Assert.IsTrue(it.gameObject.activeInHierarchy, "it is gone before it has said everything");
            Assert.IsEmpty(roll.Known);

            var captions = new List<string>();
            void Note(string who, string words, float seconds) => captions.Add(who + ": " + words);
            Roll.Speaks += Note;
            recorder.TogglePlay();
            yield return Until(() => roll.Known.Count == 1, 9f, "the tape does not tell her");
            Roll.Speaks -= Note;
            CollectionAssert.Contains(captions, "SOMEBODY: " + Lost.Of("The Drowned 1").Words);
            yield return null;
            Assert.AreEqual("1 TOM HADLEY", OnTheTape(), "she knows who it is, and the tape does not");
            yield return Until(() => said.Any(s => s.Contains("TOM HADLEY")), 12f, "Odell does not know the voice");
            yield return Until(() => said.Any(s => s.Contains("CHALK")), 60f, "she does not think of the stone");

            Vector3 front = stone.transform.position + stone.transform.forward * 1.5f;
            Put(new Vector3(front.x, wren.transform.position.y + 20f, front.z), stone.transform.eulerAngles.y + 180f, onTheGround: true);
            yield return Until(() => Prompt() == "WRITE DOWN TOM HADLEY", 2f, "she cannot reach the stone, only: " + Prompt());
            yield return Press(Key.E);
            yield return Until(() => stone.Rows[0].Letters >= 10 && !stone.Writing, 8f, "she does not write");
            Assert.AreEqual("TOM HADLEY", stone.Rows[0].Words);
            Assert.AreEqual("", Prompt());

            yield return Load();
            yield return Press(Key.E); // GO ON
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 1f, "it does not go on");
            yield return null;
            Assert.AreEqual("TOM HADLEY", stone.Rows[0].Words, "the rain has washed it off");
            CollectionAssert.AreEqual(new[] { "The Drowned 1" }, roll.Known);
            Assert.IsFalse(Mortal().Single(m => m.name == "The Drowned 1").gameObject.activeInHierarchy, "it stands there again");
        }

        [UnityTest]
        public IEnumerator WhatTheySayFitsInTwoRowsThatCanBeRead()
        {
            var screen = Object.FindFirstObjectByType<SpeechHud>();
            var june = Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None).First();
            var rows = GameObject.Find("What people say").GetComponentsInChildren<HandLettering>().Where(l => l.name != "Who").ToArray();
            foreach (Lost one in Lost.All)
            {
                screen.Show(june, one.Words);
                yield return null;
                Assert.AreEqual(one.Words, string.Join(" ", rows.Select(r => r.Words).Where(w => w != "")));
                foreach (var row in rows) Assert.LessOrEqual(row.Words.Length, Lines.RowLength, row.Words);
            }
            screen.Show(june, "HELLO.");
            Assert.AreEqual("HELLO.", string.Concat(rows.Select(r => r.Words)), "the last one's words are still there");
        }

        static string OnTheTape() => Object.FindFirstObjectByType<TapeHud>().GetComponentsInChildren<HandLettering>().Single(l => l.name == "Label" && l.transform.parent.name == "Tape").Words;

        [UnityTest]
        public IEnumerator WhenAllSixteenAreWrittenOdellSaysSo()
        {
            yield return Continue(new SavedGame { happened = Fact.MetOdell, known = Lost.All.Select(l => l.Key).ToArray(), written = Lost.All.Skip(1).Select(l => l.Key).ToArray() });
            yield return null;
            Assert.AreEqual(15, stone.Rows.Count(r => r.Words != ""));
            roll.Write(Lost.All[0]);
            yield return Until(() => said.Any(s => s.Contains("SIXTEEN PEOPLE")), 9f, "nobody notices");
            Assert.AreEqual(16, stone.Rows.Count(r => r.Words != ""));
        }

        [UnityTest]
        public IEnumerator TheNamesFitOnTheStone()
        {
            yield return Continue(new SavedGame { happened = Fact.MetOdell, known = Lost.All.Select(l => l.Key).ToArray(), written = Lost.All.Select(l => l.Key).ToArray() });
            yield return null;
            var rows = stone.Rows;
            Assert.AreEqual(16, rows.Length);
            Mesh shape = stone.GetComponentsInChildren<MeshFilter>().First(f => f.GetComponent<ChalkWriting>() == null).sharedMesh;
            Assert.IsNotNull(shape);
            var solid = stone.GetComponentInChildren<MeshCollider>();
            for (int i = 0; i < rows.Length; i++)
            {
                Bounds chalk = rows[i].Bounds;
                Assert.Greater(chalk.size.x, 0.15f, rows[i].Words + " is too small to read");
                foreach (float side in new[] { chalk.min.x, chalk.max.x })
                {
                    Vector3 end = rows[i].transform.TransformPoint(new Vector3(side, chalk.center.y, 0f));
                    var ray = new Ray(end - rows[i].transform.forward * 0.3f, rows[i].transform.forward);
                    Assert.IsTrue(solid.Raycast(ray, out RaycastHit hit, 0.6f), rows[i].Words + " is written in the air");
                    Assert.AreEqual(0.3f, hit.distance, 0.03f, rows[i].Words + " floats");
                }
                for (int k = 0; k < i; k++) Assert.Greater(Vector3.Distance(rows[i].transform.position, rows[k].transform.position), 0.05f);
            }
        }

        // ---- the director ----

        [UnityTest]
        public IEnumerator SomebodyComesUpBehindHerInTheTown()
        {
            yield return Continue(Fact.MetOdell);
            // Nothing comes while people are near, and somebody walks along the shore every minute.
            foreach (var one in Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None)) one.gameObject.SetActive(false);
            // The far end of the lakebed is left out: the others are there already.
            foreach (Vector3 place in new[] { new Vector3(1f, 0f, -34f), new Vector3(0f, 0f, 86f) })
            {
                Put(place + Vector3.up * 20f, 0f, onTheGround: true);
                yield return Wait(0.5f);
                yield return UntilItComes(place.ToString());
                var it = director.With;
                Vector3 at = it.transform.position;
                bool onTheMap = NavMesh.SamplePosition(wren.transform.position, out NavMeshHit _, 3f, NavMesh.AllAreas);
                Assert.IsTrue(onTheMap, "the town has no map");
                if (onTheMap) Assert.IsTrue(NavMesh.SamplePosition(at, out NavMeshHit _, 0.6f, NavMesh.AllAreas), "it stands where nobody can walk: " + at);
                Assert.IsFalse(Physics.Raycast(at + Vector3.up * 2.3f, Vector3.up, out RaycastHit roof, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !roof.collider.name.StartsWith("Flock"), "it came through a roof: " + at);
                Assert.That(Flat(at - wren.transform.position), Is.InRange(5f, 16f));
                Vector3 seen = Camera.main.WorldToViewportPoint(at + Vector3.up);
                Assert.IsFalse(seen.z > 0f && seen.x > 0f && seen.x < 1f, "she sees it appear");
                float before = Flat(at - wren.transform.position);
                yield return Wait(3f);
                Assert.Less(Flat(it.transform.position - at), 0.3f, "it moves although she is still");
                Assert.IsTrue(it.GetComponentsInChildren<SkinnedMeshRenderer>().All(r => r.enabled));
                yield return Until(() => director.State == Mood.Rest, 25f, "it never goes");
                Assert.IsFalse(it.gameObject.activeInHierarchy);
                Assert.Greater(before, 4f);
            }
            Assert.AreEqual(2, director.Places.Count);
        }

        [UnityTest]
        public IEnumerator TheyWalkRoundAHouseAndNotThroughIt()
        {
            yield return Continue(Fact.MetOdell);
            director.enabled = false; // the test is the director
            var it = (Drowned)Mortal().Single(m => m.name == "The Drowned 9");
            var loud = ScriptableObject.CreateInstance<SoundCue>();
            int houses = 0;
            for (float z = 6f; z < 50f && houses < 2; z += 3f)
            {
                var from = new Vector3(-24f, GroundAt(-24f, z), z);
                var to = new Vector3(-3.5f, GroundAt(-3.5f, z), z);
                if (float.IsNaN(from.y) || float.IsNaN(to.y) || !WallBetween(from + Vector3.up * 1.2f, to + Vector3.up * 1.2f, out string house)) continue;
                houses++;
                Put(to + Vector3.up * 0.05f, -90f);
                it.gameObject.SetActive(true);
                it.ComesUp(from, Quaternion.identity);
                float nearest = 99f;
                Vector3 last = from + Vector3.up * 1.2f;
                for (int i = 0; i < 30 * 40 && nearest > 2.5f; i++)
                {
                    if (i % 10 == 0) WorldSound.Make(new WorldSound(loud, 0, wren.transform.position, 60f));
                    yield return null;
                    Vector3 chest = it.transform.position + Vector3.up * 1.2f;
                    Assert.IsFalse(WallBetween(last, chest, out string wall), $"it walks through {wall} at {chest}");
                    last = chest;
                    nearest = Flat(it.transform.position - wren.transform.position);
                }
                Assert.Less(nearest, 2.6f, $"it does not find the way round {house}, and stands at {it.transform.position}");
                it.gameObject.SetActive(false);
                z += 12f;
            }
            Object.Destroy(loud);
            Assert.AreEqual(2, houses, "there are no houses in this test");
        }

        [Test]
        public void OnlyThoseWhoFollowHerKnowTheStreets()
        {
            var here = new Vector3(-3.5f, GroundAt(-3.5f, 9f), 9f);
            var there = new Vector3(-24f, GroundAt(-24f, 9f), 9f);
            Assert.IsTrue(WallBetween(here + Vector3.up * 1.2f, there + Vector3.up * 1.2f, out _), "there is no house between them in this test");
            Assert.Greater(Vector3.Distance(there, new Footpath(true).Next(here, there)), 3f, "they do not go round it");
            Assert.AreEqual(there, new Footpath().Next(here, there), "the Lamplighter has a map of the town");
        }

        static float GroundAt(float x, float z)
        {
            foreach (var hit in Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.name == "Grass" || hit.collider.name == "Road" || hit.collider.name.Contains("alk")) return hit.point.y;
            return float.NaN;
        }

        static bool WallBetween(Vector3 a, Vector3 b, out string name)
        {
            var hit = Physics.RaycastAll(a, b - a, Vector3.Distance(a, b), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Concat(Physics.RaycastAll(b, a - b, Vector3.Distance(a, b), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                .FirstOrDefault(h => h.collider.GetComponentInParent<Drowned>() == null && h.collider.GetComponentInParent<PlayerMotor>() == null && h.collider.GetComponentInParent<Townsperson>() == null);
            name = hit.collider == null ? "" : hit.collider.name + " of " + hit.collider.transform.parent?.name;
            return hit.collider != null;
        }

        [UnityTest]
        public IEnumerator NothingComesWhileSomebodyTalksToHerOrInLowTown()
        {
            yield return Continue(Fact.MetOdell);
            Put(new Vector3(1f, 20f, -34f), 0f, onTheGround: true);
            yield return Wait(0.4f);
            Assert.IsTrue(director.Watching && director.Bold);
            chapter.Pause(true);
            yield return null;
            yield return null;
            Assert.IsFalse(director.Watching);
            chapter.Pause(false);
            yield return UntilItComes("the street");
            var it = director.With;
            chapter.Crossing.SnapTo(Town.LowTown);
            yield return Wait(0.3f);
            Assert.IsFalse(it.gameObject.activeInHierarchy, "it has come along into Low Town");
            for (int i = 0; i < 300; i++)
            {
                director.Tick(1f);
                Assert.AreNotEqual(Mood.Attack, director.State);
                Assert.AreNotEqual(Mood.Unease, director.State);
            }
        }

        // ---- what she hears ----

        [UnityTest]
        public IEnumerator TheNightFallsSilentAndTheRadioHisses()
        {
            yield return Continue(Fact.MetOdell);
            Put(new Vector3(-3f, 20f, 82f), 0f, onTheGround: true);
            director.enabled = false; // the test is the director
            foreach (var one in Mortal()) one.gameObject.SetActive(false);
            Object.FindFirstObjectByType<Lamplighter>().gameObject.SetActive(false);
            Dread.Level = 0f;
            yield return Wait(14f);
            var hiss = Object.FindFirstObjectByType<Static>();
            var score = Object.FindFirstObjectByType<Score>();
            Assert.Greater(Bed("Crickets").volume, 0.05f, "the loudspeaker frightens the crickets for ever");
            Assert.Greater(Bed("Frogs").volume, 0.05f, "there are no frogs by the water");
            Assert.AreEqual(0f, hiss.Level, 0.01f);
            Dread.Level = 0.7f;
            yield return Wait(3.5f);
            Assert.Less(Bed("Crickets").volume, 0.01f, "the crickets go on");
            Assert.Less(Bed("Frogs").volume, 0.01f, "the frogs go on");
            Assert.Greater(hiss.Level, 0.4f, "the radio notices nothing");
            Assert.AreEqual(Score.Feeling.Listening, score.Now);
            Dread.Level = 0f;
            Dread.Mourning = 1f;
            director.enabled = false;
            yield return Wait(1f);
            Assert.AreEqual(Score.Feeling.Mourning, score.Now);
        }

        // ---- helpers ----

        static AudioSource Bed(string name) => Object.FindFirstObjectByType<Nature>().GetComponentsInChildren<AudioSource>().Single(s => s.name == name);

        static IEnumerable<MonoBehaviour> Mortal() => Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m is IMortal && m.GetComponentInParent<Hunt>(true) == null && !(m is Guard)); // whom she hunts beside the story was never anybody

        /// <summary>The quiet and the rest pass quickly here, everything else as it is. When somebody stands far off, she looks away again.</summary>
        IEnumerator UntilItComes(string where)
        {
            Drowned far = null;
            float yaw = wren.transform.eulerAngles.y;
            for (int i = 0; i < 30 * 160; i++)
            {
                if (director.State == Mood.Attack) yield break;
                if (director.With != far && director.With != null) wren.GetComponent<PlayerInputReader>().LookAlong(yaw += 180f);
                far = director.With;
                if (director.State == Mood.Quiet || director.State == Mood.Rest) for (int k = 0; k < 30; k++) if (director.State != Mood.Unease) director.Tick(Step);
                yield return null;
            }
            Assert.Fail($"nothing comes in {where}: {director.State}, watching {director.Watching}, bold {director.Bold}, {director.Places.Count} places");
        }

        IEnumerator Continue(Fact happened) => Continue(new SavedGame { happened = happened });

        IEnumerator Continue(SavedGame saved)
        {
            chapter.Continue(saved);
            yield return Wait(0.2f);
        }

        static string Prompt() => Object.FindFirstObjectByType<WeaponHud>().Words;

        void Put(Vector3 at, float yaw, bool onTheGround = false)
        {
            if (onTheGround)
            {
                Assert.IsTrue(Physics.Raycast(at, Vector3.down, out RaycastHit floor, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
                at = floor.point + Vector3.up * 0.05f;
            }
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            wren.Rest();
            wren.GetComponent<PlayerInputReader>().LookAlong(yaw);
            body.enabled = true;
        }

        static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) yield return null;
        }

        IEnumerator Until(Func<bool> done, float seconds, string otherwise)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                if (done()) yield break;
                yield return null;
            }
            Assert.IsTrue(done(), otherwise + ". Said so far: " + string.Join(" / ", said));
        }

        void Hold(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        void LetGo() => InputSystem.QueueStateEvent(keyboard, new KeyboardState());

        IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            yield return null;
            LetGo();
            yield return null;
            yield return null;
        }
    }
}
