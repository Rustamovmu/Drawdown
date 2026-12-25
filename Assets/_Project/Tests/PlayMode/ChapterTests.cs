using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Aim = Drawdown.Story.Aim;
using Fact = Drawdown.Story.Fact;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The first chapter in the real street, played with the real keys.</summary>
    public class ChapterTests
    {
        const float Step = 1f / 30f;

        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        Keyboard keyboard;
        string folder;
        Chapter chapter;
        PlayerMotor wren;
        TapeRecorder recorder;
        Crossing crossing;
        Lamplighter it;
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
            Chapter.Wanted = true;
            yield return Load();
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            Find();
        }

        void Find()
        {
            chapter = Object.FindFirstObjectByType<Chapter>();
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            recorder = Object.FindFirstObjectByType<TapeRecorder>();
            crossing = Object.FindFirstObjectByType<Crossing>();
            it = Object.FindFirstObjectByType<Lamplighter>();
            said.Clear();
            chapter.Air.Speaks += (who, _) => said.Add(who + ": " + chapter.Air.Words);
            chapter.Face.Speaks += (who, _) => said.Add(who + ": " + chapter.Face.Words);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Chapter.Wanted = false;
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

        // ---- how it begins ----

        [UnityTest]
        public IEnumerator ItOpensWithItsTitleOverTheLakeAndOdellCallsOnceSheHasStarted()
        {
            Assert.AreEqual(Chapter.Part.Title, chapter.Now);
            Assert.AreEqual("START", chapter.Menu.WordsOf(0), "there is nothing to go on with yet");
            Vector3 at = wren.transform.position;
            Hold(Key.W);
            yield return Wait(0.5f);
            LetGo();
            Assert.Less(Flat(wren.transform.position - at), 0.05f, "she walks about behind the title");
            Assert.Greater(Camera.main.transform.position.z, 110f, "the title should look out over the drained lake");
            Assert.AreEqual(Aim.None, chapter.Next);

            Assert.AreEqual(2, chapter.Menu.Selected, "the same key goes through the list instead");
            yield return Press(Key.S);
            Assert.AreEqual(0, chapter.Menu.Selected, "and down from the last is the first again");
            yield return Press(Key.E);
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 1f, "it does not start");
            yield return Until(() => said.Count > 0, 8f, "nobody calls her");
            StringAssert.StartsWith("ODELL: WREN? WREN, PICK UP", said[0]);
            Assert.AreEqual(Aim.MeetOdell, chapter.Next);
            Assert.AreEqual("MEET ODELL AT THE RADIO STATION", chapter.Goal.Words);
            Assert.Less(Vector3.Distance(Camera.main.transform.position, wren.transform.position), 5f, "the camera is not with her");

            at = wren.transform.position;
            Hold(Key.W);
            yield return Wait(1f);
            LetGo();
            Assert.Greater(Flat(wren.transform.position - at), 0.8f, "she has to stand still while he talks");
            yield return Until(() => said.Count == 5, 40f, "he does not finish");
        }

        [UnityTest]
        public IEnumerator NothingShowsInTheRoadBeforeSheHasTheBell()
        {
            yield return Begin();
            Assert.IsTrue(crossing.Sleeping);
            Assert.AreEqual(0f, crossing.Front, 0.01f, "the hole in the road can already be seen");
            Put(crossing.transform.position + new Vector3(0.5f, 0.1f, -2f), 0f);
            GiveTape(0, "ChapelBell");
            yield return Press(Key.F);
            yield return Wait(1f);
            Assert.IsFalse(crossing.Underway, "she can cross before anybody has told her anything");
        }

        // ---- the whole of it ----

        [UnityTest, Timeout(600000)]
        public IEnumerator SheCanPlayItFromTheFirstCallToTheLastLamp()
        {
            yield return Begin();

            // Odell, at the radio station. The voice can be heard there.
            var odell = Person("Odell");
            Put(odell.transform.position + new Vector3(-1.6f, 0.1f, 0.2f), 90f);
            yield return Until(() => Object.FindFirstObjectByType<SpeechHud>().Words == "" ? false : Broadcast.Poem.Contains(Object.FindFirstObjectByType<SpeechHud>().Words), 25f, "nobody can be heard reading at the station");
            Assert.AreEqual("TALK TO ODELL", Prompt());
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "he does not talk");
            Assert.AreEqual(1, said.Count(s => s.Contains("YOU CAME")), "one press of the key should open the talk and nothing more");
            yield return ThroughATalk(1);
            Assert.IsTrue(said.Any(s => s.EndsWith("AFTER THAT THE DARK")), "he never lets her listen");
            Assert.IsTrue(said.Any(s => s.Contains("PULLED MY AERIAL")), "the second answer leads to something else");
            Assert.IsTrue(chapter.Happened.HasFlag(Fact.MetOdell));
            Assert.AreEqual("ODELL'S TUNE", recorder.TapeAt(1).Loudest.label);
            yield return null;
            Assert.AreEqual(Aim.RecordTheBell, chapter.Next);

            // Out on the mud, to the bell. The one who lights the lamps is kept out of this test.
            it.enabled = false;
            Put(new Vector3(1f, chapter.Goal.Place.position.y + 0.1f, 113f), 0f);
            yield return Until(() => said.Any(s => s.Contains("ON THE MUD")), 12f, "he says nothing when she reaches the lakebed");
            Put(chapter.Goal.Place.position + new Vector3(1.2f, 0.1f, -1.5f), 0f);
            yield return RecordUntil("CHAPEL BELL");
            yield return Until(() => chapter.Happened.HasFlag(Fact.HasTheBell), 1f, "it does not notice what she has");
            yield return null;
            Assert.AreEqual(Aim.PlayTheBell, chapter.Next);
            yield return Until(() => said.Any(s => s.Contains("LIT UP GREEN")), 14f, "nobody tells her about the road");
            Assert.AreSame(crossing.transform, chapter.Goal.Place);
            yield return Until(() => crossing.Front > 1f, 4f, "nothing has opened in the road");

            // Over.
            Put(crossing.transform.position + new Vector3(0.5f, 0.1f, -2.4f), 0f);
            yield return Press(Key.F);
            yield return Until(() => crossing.Here == Town.LowTown, 14f, "the bell does not take her over");
            yield return Until(() => !crossing.Underway, 12f, "it never settles");
            Assert.AreEqual(Aim.FollowTheVoice, chapter.Next);
            Assert.AreEqual("FOLLOW THE VOICE", chapter.Goal.Words);
            Assert.IsNull(chapter.Goal.Place, "she has to follow her ears, not a mark");

            // The notice beside the door.
            var notice = Object.FindObjectsByType<Usable>(FindObjectsSortMode.None).Single(u => u.name == "The notice");
            Put(new Vector3(notice.transform.position.x + 1.3f, notice.transform.position.y - 1.2f, notice.transform.position.z), -90f);
            yield return Until(() => Broadcast.Poem.Contains(Object.FindFirstObjectByType<SpeechHud>().Words), 25f, "he cannot be heard in Low Town");
            Assert.AreEqual("READ THE NOTICE", Prompt());
            yield return Press(Key.E);
            yield return Until(() => chapter.Reading, 1f, "she does not read it");
            Assert.AreEqual(0f, Time.timeScale, "something could take her while she reads");
            var heard = new List<WorldSound>();
            void Hear(WorldSound sound) => heard.Add(sound);
            WorldSound.Made += Hear;
            yield return Press(Key.E);
            yield return Until(() => chapter.Happened.HasFlag(Fact.HasTheNotice), 1f, "she cannot take it");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(heard.Any(s => s.Cue.name == "Paper" && !s.Echo), "nobody could have heard her take it");
            WorldSound.Made -= Hear;
            Assert.IsTrue(Object.FindObjectsByType<Broadcast>(FindObjectsSortMode.None).All(b => !b.OnAir), "he goes on reading");
            yield return Until(() => said.Any(s => s.Contains("THEY CLOSED THEM EARLY")), 24f, "she does not see what is wrong with it");
            yield return null;
            Assert.AreEqual(Aim.PlaySomethingFromHome, chapter.Next);

            // Home, with Odell's tune.
            Put(crossing.transform.position + new Vector3(0.5f, 0.1f, -2.4f), 0f);
            yield return Press(Key.Digit2);
            yield return Press(Key.F);
            yield return Until(() => crossing.Here == Town.PellLake, 14f, "his tune does not bring her home");
            yield return Until(() => !crossing.Underway, 12f, "it never settles");
            yield return Until(() => said.Any(s => s.Contains("ADA'S NAME")), 30f, "Odell has nothing to say about it");
            Assert.AreEqual(Aim.ShowAda, chapter.Next);

            // Ada.
            var ada = Person("Ada");
            Put(ada.transform.position + new Vector3(1.5f, 0.1f, 0.3f), -90f);
            yield return Until(() => Prompt() == "SHOW ADA THE NOTICE", 2f, "she cannot show it to Ada");
            // She came by car, and left it just where the two of them will stand.
            var car = Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None).First(v => v.name == "Pickup");
            Transform stage = GameObject.Find("Wren stands here").transform;
            car.GetComponent<Rigidbody>().position = car.transform.position = stage.position + Vector3.up * 0.4f;
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "Ada does not talk");
            yield return ThroughATalk(0);
            yield return Until(() => chapter.Now == Chapter.Part.Ending, 2f, "nothing comes of it");

            // The lamps.
            var ending = Object.FindFirstObjectByType<Ending>();
            yield return Until(() => ending.Lit > 0, 12f, "not one lamp turns");
            foreach (var who in new[] { wren.transform, ada.transform })
            {
                Assert.IsTrue(Physics.Raycast(who.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit ground, 3f, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore));
                Assert.IsNull(ground.collider.GetComponentInParent<Vehicle>(), who.name + " stands on a car");
                Assert.Less(Mathf.Abs(ground.point.y - who.position.y), 0.15f, who.name + " does not stand on the ground");
                Vector3 seen = Camera.main.WorldToViewportPoint(who.position + Vector3.up * 1.5f);
                Assert.IsTrue(seen.z > 0f && seen.x > 0.05f && seen.x < 0.95f && seen.y > 0.1f && seen.y < 0.95f, who.name + " is not in the picture: " + seen);
                Assert.IsFalse(Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None).Any(v => Flat(v.transform.position - who.position) < 2.6f), "there is a car where " + who.name + " stands");
            }
            yield return Until(() => ending.Lit == 6, 20f, "only " + ending.Lit + " lamps turned");
            yield return Until(() => said.Any(s => s.Contains("CROSSED THE BAR")), 20f, "he never finishes it");
            yield return Until(() => chapter.Now == Chapter.Part.Card, 20f, "it does not end");
            CollectionAssert.Contains(said, "ADA: OH. ELIAS.");
            foreach (var lamp in GameObject.Find("Streetlamps").GetComponentsInChildren<Light>()) Assert.Greater(lamp.color.g, lamp.color.r, lamp.name + " is still amber");
            Assert.IsFalse(said.Any(s => s.Trim().EndsWith(":")), "somebody opens their mouth and says nothing");

            // And the town is still there.
            yield return Press(Key.E);
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 1f, "she cannot walk on");
            yield return Wait(1.5f);
            Assert.Less(Vector3.Distance(Camera.main.transform.position, wren.transform.position), 5f, "the camera has not come back to her");
            Vector3 at = wren.transform.position;
            Hold(Key.W);
            yield return Wait(1f);
            LetGo();
            Assert.Greater(Flat(wren.transform.position - at), 0.6f, "she cannot walk after the end");
            Assert.AreEqual("", chapter.Goal.Words);
        }

        // ---- on the screen ----

        [UnityTest]
        public IEnumerator OnlyOneOfThemIsWrittenAtATime()
        {
            yield return Begin();
            yield return Until(() => said.Count > 0, 8f, "nobody calls her");
            Object.FindFirstObjectByType<SpeechHud>().Show(Person("June"), "GOOD EVENING, WREN. IS IT NOT LATE FOR YOU.");
            yield return Wait(1f);
            Assert.Greater(Seen("Over the air"), 0.9f);
            Assert.Less(Seen("What people say"), 0.05f, "two people are written on top of each other");
        }

        [UnityTest]
        public IEnumerator WhileTheyTalkNothingElseIsOnTheScreen()
        {
            yield return Begin();
            Put(Person("Odell").transform.position + new Vector3(-1.6f, 0.1f, 0.2f), 90f);
            yield return Until(() => Prompt() == "TALK TO ODELL", 3f, "she cannot talk to him");
            yield return Until(() => Seen("What she wants to do") > 0.9f, 2f, "her goal is not written anywhere");
            yield return Press(Key.E);
            yield return Wait(1.2f);
            Assert.IsTrue(chapter.Talking);
            yield return Until(() => Seen("What she wants to do") < 0.05f && Seen("Where that is") < 0.05f, 1f, "her goal is still written there, or a ring is round his face");
            Vector3 head = Head(wren.transform).position, eyes = wren.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01 MNose").position - head;
            Assert.Less(Vector3.Angle(Flattened(eyes), Flattened(Head(Person("Odell").transform).position - head)), 25f, "she looks past him");
        }

        [UnityTest]
        public IEnumerator OdellLooksAtTheLoudspeakerAndNotAtTheSky()
        {
            var odell = Person("Odell").transform;
            odell.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform nose = odell.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01 MNose");
            float Raised() => 90f - Vector3.Angle(nose.position - Head(odell).position, Vector3.up);
            float before = -90f, listening = -90f;
            for (int i = 0; i < 60; i++)
            {
                before = Mathf.Max(before, Raised());
                yield return null;
            }
            yield return Begin();
            for (int i = 0; i < 30 * 14; i++)
            {
                listening = Mathf.Max(listening, Raised());
                yield return null;
            }
            Assert.Less(listening - before, 14f, "he throws his head back");
        }

        [UnityTest]
        public IEnumerator OdellIsCutOffWhenSheCrosses()
        {
            yield return Continue(Fact.MetOdell);
            GiveTape(0, "ChapelBell");
            yield return Until(() => said.Any(s => s.Contains("THAT'S THE BELL")), 8f, "nobody tells her about the road");
            crossing.SnapTo(Town.LowTown);
            yield return Until(() => said.Any(s => s.Contains("ALL OF IT")), 14f, "she does not tell him where she is");
            Assert.IsFalse(said.Any(s => s.Contains("LIT UP GREEN")), "he goes on about the road when she is long gone");
        }

        // ---- coming back another evening ----

        [UnityTest]
        public IEnumerator SheCanStopAndGoOnAnotherEvening()
        {
            yield return Begin();
            var rifle = Found.All.First(f => !f.OnlyRounds && f.Is == Weapon.Kind.Rifle);
            string taken = Found.KeyOf(rifle);
            Put(rifle.transform.position + new Vector3(0.4f, 0f, 0.4f), 0f);
            var armed = wren.GetComponent<Armed>();
            wren.GetComponent<Rider>().enabled = false;
            for (int i = 0; i < 40 && armed.Near == null; i++)
            {
                armed.transform.position = rifle.transform.position + new Vector3(Mathf.Cos(i), -1.1f, Mathf.Sin(i)) * 0.9f;
                yield return null;
            }
            Assert.IsNotNull(armed.Near, "the rifle cannot be reached in this test");
            armed.Take();
            int rounds = armed.Rack.First(w => w.Is == Weapon.Kind.Rifle).Loaded;
            armed.PutAway();

            Put(Person("Odell").transform.position + new Vector3(-1.6f, 0.1f, 0.2f), 90f);
            yield return Until(() => Prompt() == "TALK TO ODELL", 3f, "she cannot talk to him");
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "he does not talk");
            yield return ThroughATalk(0);

            yield return Load();
            Assert.AreEqual("GO ON", chapter.Menu.WordsOf(0), "the evening was not kept");
            yield return Press(Key.E);
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 1f, "it does not go on");
            yield return Wait(0.2f);
            Assert.IsTrue(chapter.Happened.HasFlag(Fact.MetOdell));
            Assert.AreEqual(Aim.RecordTheBell, chapter.Next);
            Assert.AreEqual("ODELL'S TUNE", recorder.TapeAt(1).Loudest.label);
            Assert.Less(Flat(wren.transform.position - Person("Odell").Round[0].at), 8f, "she should be back at the radio station");
            var again = wren.GetComponent<Armed>().Rack.First(w => w.Is == Weapon.Kind.Rifle);
            Assert.IsTrue(again.Hers, "her rifle is gone");
            Assert.AreEqual(rounds, again.Loaded);
            Assert.IsFalse(Found.All.Any(f => Found.KeyOf(f) == taken), "the same rifle lies there again");
        }

        [UnityTest]
        public IEnumerator SheCanAlwaysTryAgainAfterBeingCaughtInLowTown()
        {
            yield return Continue(Fact.MetOdell | Fact.HasTheBell);
            GiveTape(0, "ChapelBell");
            yield return null;
            Assert.AreEqual(Aim.PlayTheBell, chapter.Next);
            crossing.SnapTo(Town.LowTown);
            yield return Wait(0.3f);
            Assert.AreEqual(Aim.FollowTheVoice, chapter.Next);
            it.transform.position = wren.transform.position + Vector3.forward * 0.6f;
            WorldSound.Make(new WorldSound(Resources.FindObjectsOfTypeAll<SoundCue>().First(c => c.name == "Footsteps"), 0, wren.transform.position, 20f));
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            yield return Until(() => wake.Happening, 10f, "it does not take her");
            yield return Until(() => !wake.Happening, 15f, "she does not wake");
            yield return Wait(0.2f);
            Assert.AreEqual(Town.PellLake, crossing.Here);
            Assert.AreEqual(Aim.PlayTheBell, chapter.Next, "there is no way back to him");
            Assert.IsTrue(wren.GetComponent<PlayerInputReader>().enabled, "she cannot move any more");
        }

        [UnityTest]
        public IEnumerator SheComesBackLookingWhereSheWalks()
        {
            yield return Continue(Fact.MetOdell | Fact.HasTheBell | Fact.WasInLowTown | Fact.HasTheNotice | Fact.CameHome);
            yield return Wait(1f);
            Assert.Less(Vector3.Angle(Flattened(Camera.main.transform.forward), wren.transform.forward), 30f, "she walks towards the camera");
        }

        // ---- stopping ----

        [UnityTest]
        public IEnumerator EscapeStopsTheEveningAndEscapeGoesOn()
        {
            yield return Begin();
            yield return Press(Key.Escape);
            Assert.IsTrue(chapter.Paused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(AudioListener.pause);
            Assert.AreEqual("GO ON", chapter.Menu.WordsOf(0));
            Assert.IsFalse(wren.GetComponent<PlayerInputReader>().enabled);
            string before = chapter.Menu.WordsOf(1);
            yield return Press(Key.S);
            yield return Press(Key.D);
            Assert.AreNotEqual(before, chapter.Menu.WordsOf(1), "the look speed cannot be changed");
            yield return Press(Key.A);
            Assert.AreEqual(before, chapter.Menu.WordsOf(1));
            yield return Press(Key.Escape);
            Assert.IsFalse(chapter.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(wren.GetComponent<PlayerInputReader>().enabled);
        }

        [UnityTest]
        public IEnumerator TheWholeListIsOnTheScreen()
        {
            yield return Begin();
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.4f);
            var corners = new Vector3[4];
            var words = chapter.Menu.GetComponentsInChildren<HandLettering>().Concat(Object.FindFirstObjectByType<KeyList>().GetComponentsInChildren<HandLettering>()).Where(l => l.Words != "").ToArray();
            Assert.Greater(words.Length, 20);
            foreach (HandLettering one in words)
            {
                // Measured on a wide screen, whatever this window is like: 1600 to 900.
                RectTransform screen = (RectTransform)one.canvas.rootCanvas.transform;
                one.rectTransform.GetWorldCorners(corners);
                float low = corners.Min(c => screen.InverseTransformPoint(c).y), high = corners.Max(c => screen.InverseTransformPoint(c).y);
                Assert.Greater(low, -442f, one.Words + " is cut off below");
                Assert.Less(high, 442f, one.Words + " is cut off above");
            }
        }

        [UnityTest]
        public IEnumerator WhileTheEveningIsStoppedOneCanReadWhichKeyDoesWhat()
        {
            yield return Begin();
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.6f); // the other time stands still
            var list = Object.FindFirstObjectByType<KeyList>(FindObjectsInactive.Include);
            Assert.IsNotNull(list, "there is no list of keys");
            Assert.Greater(list.GetComponentInParent<CanvasGroup>().alpha, 0.99f);
            string[] onThePage = list.GetComponentsInChildren<HandLettering>().Select(l => l.Words).ToArray();
            foreach (string action in new[] { "Sprint", "Crouch", "Jump", "Dodge", "Attack", "Kick", "Aim", "Draw", "Interact", "Bind", "Torch", "Record", "Play" })
            {
                var line = KeyList.Lines.FirstOrDefault(l => l.Action == action);
                Assert.IsNotNull(line, "nobody says how to " + action);
                var bound = InputSystem.actions.FindActionMap("Player").FindAction(action).bindings;
                Assert.IsTrue(bound.Any(b => InputControlPath.ToHumanReadableString(b.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice).ToUpper().Contains(line.Key)), line.Key + " does not " + action);
                CollectionAssert.Contains(onThePage, line.Key);
                CollectionAssert.Contains(onThePage, line.Does);
            }
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(0.6f); // the other time stands still
            Assert.Less(list.GetComponentInParent<CanvasGroup>().alpha, 0.01f, "it stays on the screen");
        }

        [UnityTest]
        public IEnumerator EverythingItWritesCanBeWritten()
        {
            yield return Begin();
            foreach (var words in Object.FindObjectsByType<HandLettering>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.IsTrue(words.Words.All(HandAlphabet.CanWrite), words.name + ": " + words.Words);
            foreach (var use in Object.FindObjectsByType<Usable>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Assert.IsTrue(use.Words.All(HandAlphabet.CanWrite), use.Words);
        }

        // ---- helpers ----

        IEnumerator Begin()
        {
            chapter.Begin();
            yield return Wait(0.2f);
        }

        IEnumerator Continue(Fact happened)
        {
            chapter.Continue(new SavedGame { happened = happened });
            yield return Wait(0.2f);
        }

        /// <summary>Reads every line like somebody who reads fast, and gives this answer whenever she is asked.</summary>
        IEnumerator ThroughATalk(int answer)
        {
            var folk = said.Count;
            for (int i = 0; i < 30 * 150 && chapter.Talking; i++)
            {
                if (chapter.Face.Choosing) chapter.Face.Pick(answer);
                else if (i % 9 == 0) chapter.Face.Next();
                yield return null;
            }
            Assert.IsFalse(chapter.Talking, "the talk never ends. Last: " + said.LastOrDefault());
            Assert.Greater(said.Count - folk, 8, "that was a short talk");
        }

        IEnumerator RecordUntil(string label)
        {
            for (int tries = 0; tries < 4; tries++)
            {
                Hold(Key.R);
                yield return Wait(7.6f);
                LetGo();
                yield return Wait(0.2f);
                if (recorder.Current.Loudest != null && recorder.Current.Loudest.label == label) yield break;
            }
            Assert.Fail("she cannot record " + label + ", only " + (recorder.Current.Loudest != null ? recorder.Current.Loudest.label : "silence"));
        }

        void GiveTape(int place, string cue)
        {
            var tape = new Tape();
            tape.Advance(0.2f);
            tape.Write(Resources.FindObjectsOfTypeAll<SoundCue>().First(c => c.name == cue), 0, 1f);
            tape.Advance(3f);
            recorder.Insert(place, tape);
        }

        static float Seen(string panel) => GameObject.Find(panel).GetComponent<CanvasGroup>().alpha;

        static Transform Head(Transform who) => who.GetComponentsInChildren<Animator>().First(a => a.isHuman).GetBoneTransform(HumanBodyBones.Head);

        static Vector3 Flattened(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up).normalized;

        static Townsperson Person(string name) => Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None).Single(p => p.name == name);

        static string Prompt() => Object.FindFirstObjectByType<WeaponHud>().Words;

        void Put(Vector3 at, float yaw)
        {
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            wren.Rest();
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

        void Hold(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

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
