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
using Mood = Drawdown.Echo.Mood;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The Echo in the real town, and the player's own voice in it. The microphone is only a pretended one.</summary>
    public class EchoInTheStreetTests
    {
        const float Step = 1f / 30f;

        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        Keyboard keyboard;
        string folder;
        Chapter chapter;
        PlayerMotor wren;
        TapeRecorder recorder;
        Director director;
        Echo echo;
        EchoPresence presence;
        SpeechHud heard;
        Voice voice;
        PretendEar ear;
        readonly List<string> said = new List<string>();
        readonly List<string> called = new List<string>();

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
            Voice.Agreed = false;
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
            echo = Object.FindFirstObjectByType<Echo>();
            presence = Object.FindFirstObjectByType<EchoPresence>();
            heard = Object.FindFirstObjectByType<SpeechHud>();
            voice = Object.FindFirstObjectByType<Voice>();
            voice.Listen(ear = new PretendEar());
            said.Clear();
            called.Clear();
            chapter.Air.Speaks += (who, _) => said.Add(who + ": " + chapter.Air.Words);
            Echo.Speaks -= Called;
            Echo.Speaks += Called;
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None)) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        void Called(string who, string words, float seconds) => called.Add(who + " " + words);

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Echo.Speaks -= Called;
            Chapter.Wanted = Director.Wanted = false;
            Voice.Agreed = false;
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

        // ---- the Echo ----

        [UnityTest]
        public IEnumerator ItCallsHerFromSomewhereInTheTownAndShowsHerItsBack()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell | Fact.HeardTheEcho }); // nobody has to explain it to her
            foreach (float z in new[] { 44f, 24f, 2f, -20f, 74f })
            {
                Put(new Vector3(0.5f, 40f, z), 0f);
                yield return ItCalls();
                Vector3 at = echo.transform.position;
                Assert.IsTrue(NavMesh.SamplePosition(at, out _, 0.8f, NavMesh.AllAreas), "it stands where nobody can walk, at " + at);
                Assert.That(Flat(at - wren.transform.position).magnitude, Is.InRange(12f, 33f));
                Assert.AreEqual("ODELL? IS THERE ANYBODY THERE?", called.Last(), "she does not know anybody else yet");
                yield return Wait(0.3f);
                Assert.IsTrue(presence.Worn.gameObject.activeInHierarchy, "nobody is there");
                Assert.AreEqual(1, presence.GetComponentsInChildren<EchoBody>().Length, "both of them are there");
                Assert.Less(Vector3.Dot(echo.transform.forward, Flat(wren.transform.position - at).normalized), -0.9f, "it shows its face");
                float low = Lowest(presence.Worn.Skin) - Under(at);
                Assert.That(low, Is.InRange(-0.1f, 0.08f), "its feet hang in the air or sink");
                echo.LetGo();
                yield return Wait(0.2f);
                Assert.IsFalse(presence.Worn.gameObject.activeInHierarchy, "it is still there");
            }
        }

        [UnityTest]
        public IEnumerator ItWalksBackwardsAndItsFeetDoNotSkate([Values(0, 1)] int cast)
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell | Fact.HasTheBell | Fact.HeardTheEcho });
            Put(new Vector3(0.5f, 40f, 24f), 0f);
            for (int i = 0; i < 40 && (echo.Now == Mood.Away || echo.Wears != cast); i++)
            {
                if (echo.Now != Mood.Away) echo.LetGo();
                yield return ItCalls();
            }
            Assert.AreEqual(cast, echo.Wears);
            float floor = wren.transform.position.y;
            Vector3 there = new Vector3(0.5f, floor, echo.transform.position.z > 24f ? 46f : 2f);
            Put(new Vector3(6f, 40f, 24f), 0f); // beside the road that it walks along
            yield return Wait(4f);
            var one = presence.Worn.GetComponent<Animator>();
            foreach (bool loud in new[] { false, true })
            {
                Vector3 left = Vector3.zero, right = Vector3.zero;
                var feet = new[] { new List<(float high, float fast)>(), new List<(float high, float fast)>() };
                float fastest = 0f, before = echo.Stride;
                int backwards = 0;
                for (int i = 0; i < 110; i++)
                {
                    if (echo.Now != Mood.Coming || loud && i % 10 == 0) Sound(there, loud ? 900f : 1.2f * Vector3.Distance(there, echo.transform.position) / (1.5f * WorldSound.Air)); // only just
                    yield return null;
                    Vector3 newLeft = one.GetBoneTransform(HumanBodyBones.LeftFoot).position, newRight = one.GetBoneTransform(HumanBodyBones.RightFoot).position;
                    if (i > 25 && echo.Speed > 0.8f)
                    {
                        feet[0].Add((newLeft.y - echo.transform.position.y, Flat(newLeft - left).magnitude / Step));
                        feet[1].Add((newRight.y - echo.transform.position.y, Flat(newRight - right).magnitude / Step));
                        if (Mathf.Repeat(before - echo.Stride, 1f) < 0.5f) backwards++;
                    }
                    before = echo.Stride;
                    fastest = Mathf.Max(fastest, echo.Speed);
                    left = newLeft;
                    right = newRight;
                }
                Assert.Greater(feet[0].Count, 20, "it hardly walked");
                if (loud) Assert.Greater(fastest, 3f, "it does not hurry");
                float[] planted = feet.SelectMany(f => f.OrderBy(x => x.high).Take(f.Count / 5)).Select(x => x.fast).OrderBy(x => x).ToArray();
                float slides = planted[planted.Length / 2];
                Debug.Log($"[wren] {one.name} at {fastest:F1} m/s: a planted foot slides {slides:F2} m/s");
                Assert.AreEqual(feet[0].Count, backwards, "it walks like anybody else");
                Assert.Less(slides, loud ? 0.8f : 0.45f, "its feet skate");
                there.z = 48f - there.z;
            }
        }

        [UnityTest]
        public IEnumerator BesideTheGarageItStillFindsItsWay()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            Put(new Vector3(0.5f, 40f, 24f), 0f);
            yield return ItCalls();
            yield return Wait(4f);
            echo.transform.position = new Vector3(-13.35f, -1.53f, 21.87f); // two maps of where one can walk lie one above the other here
            Sound(wren.transform.position, 60f);
            yield return Until(() => echo.Now == Mood.Coming && Flat(echo.transform.position - wren.transform.position).magnitude < 3f, 30f, "it does not come");
        }

        [UnityTest]
        public IEnumerator RoundACornerItDoesNotStopAtTheEdgeOfTheMap([Values(0, 1, 2)] int which)
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            Put(new Vector3(0.5f, 40f, 24f), 0f);
            yield return ItCalls();
            yield return Wait(4f);
            echo.transform.position = new[] { new Vector3(-23.70f, -3.22f, 46.43f), new Vector3(-19.84f, -3.24f, 46.74f), new Vector3(-13.88f, -3f, 43.36f) }[which]; // from each of these it has stood still behind a corner for half a minute
            Sound(wren.transform.position, 40f);
            yield return Until(() => echo.Now == Mood.Coming && Flat(echo.transform.position - wren.transform.position).magnitude < 3f, 20f, "it does not come");
        }

        [UnityTest]
        public IEnumerator CloseToHerOnlyItsHeadTurnsRound([Values(24f, 2f, -20f)] float where)
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            Put(new Vector3(0.5f, 40f, where), 0f);
            yield return ItCalls();
            yield return Wait(4f);
            var one = presence.Worn;
            Transform head = one.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
            Quaternion rests = Quaternion.Inverse(one.transform.rotation) * head.rotation;
            Sound(wren.transform.position, 40f);
            yield return Until(() => echo.Now == Mood.Coming && Flat(echo.transform.position - wren.transform.position).magnitude < 3f, 30f, "it does not come");
            Vector3 to = Flat(wren.transform.position - echo.transform.position).normalized;
            Assert.Less(Vector3.Dot(echo.transform.forward, to), -0.8f, "all of it has turned round");
            Assert.Greater(one.Turned, 0.95f);
            Vector3 looks = Flat(head.rotation * Quaternion.Inverse(rests) * Vector3.forward).normalized;
            Assert.Greater(Vector3.Dot(looks, to), 0.75f, "its head still looks the other way");
        }

        [UnityTest]
        public IEnumerator WhoeverAnswersComesRoundByTheWaterAndKnowsWhy()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            Put(new Vector3(0.5f, 40f, 24f), 0f);
            yield return ItCalls();
            yield return Wait(4f);
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            Sound(wren.transform.position, 60f);
            yield return Until(() => echo.Now == Mood.Taking, 30f, "it does not find her");
            yield return Wait(1.1f);
            Transform hand = presence.Worn.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            Assert.Less(Vector3.Distance(hand.position, wren.transform.position + Vector3.up * 1.35f), 0.6f, "it does not take hold of her");
            Assert.Greater(presence.Worn.Skin.GetBlendShapeWeight(0), 70f, "its mouth stays shut");
            Assert.Greater(Vector3.Dot(echo.transform.forward, Flat(wren.transform.position - echo.transform.position).normalized), 0.8f, "now it should show her");
            for (int i = 0; i < 3; i++) // it takes more than one evening to be carried off
            {
                if (wake.Happening) break;
                wren.GetComponent<Wounds>().Restore(2, 0);
                yield return Until(() => wake.Happening, 6f, "it cannot catch anybody");
            }
            yield return Until(() => Letters().Any(l => l == "IT CALLS. IF I ANSWER,"), 8f, "she has learned nothing");
            yield return Until(() => !wake.Happening, 12f, "she never comes round");
            Assert.AreEqual(Mood.Away, echo.Now);
            Assert.Greater(wren.transform.position.z, 90f, "that is not the shore");
        }

        [UnityTest]
        public IEnumerator SheTapesItPlaysItBackAndBreaksIt()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            Put(new Vector3(0.5f, 40f, 24f), 0f);
            recorder.StartRecording();
            yield return ItCalls();
            yield return Wait(3f);
            recorder.StopRecording();
            Assert.AreEqual("ODELL, CALLING", recorder.Current.Loudest.label);
            yield return Wait(1f);
            Sound(wren.transform.position, 60f);
            yield return Until(() => echo.Now == Mood.Coming && Vector3.Distance(echo.transform.position, wren.transform.position) < 6f, 30f, "it does not come");
            recorder.TogglePlay();
            yield return Until(() => echo.Now == Mood.Still, 3f, "it does not care about its own voice");
            yield return Wait(0.6f);
            Assert.AreEqual(0f, echo.Speed, 0.001f);
            int before = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length;
            foreach (Collider part in presence.Worn.GetComponentsInChildren<Collider>()) Assert.IsTrue(part.enabled, "nobody could hit it");
            var hit = presence.Worn.GetComponentInChildren<Collider>().GetComponentInParent<ITakesAHit>();
            Assert.AreSame(echo, hit, "a blow would never reach it");
            float ground = echo.transform.position.y; // hers may lie a step lower
            hit.Struck(new Blow(echo.transform.position + Vector3.up, -echo.transform.forward, 2.4f, Means.Blunt));
            yield return null;
            yield return null;
            Assert.AreEqual(Mood.Away, echo.Now);
            Assert.IsFalse(presence.GetComponentsInChildren<EchoBody>().Any(), "it is still there");
            var pieces = Object.FindFirstObjectByType<Shards>().GetComponentsInChildren<MeshRenderer>();
            Assert.Greater(pieces.Length, 14, "it does not fall to pieces");
            Assert.AreEqual(before + pieces.Length, Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length);
            yield return Wait(3f);
            foreach (var piece in pieces)
            {
                bool lies = Physics.OverlapBox(piece.bounds.center, piece.bounds.extents + Vector3.one * 0.1f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<Shards>() == null);
                Assert.That(piece.bounds.center.y - ground, Is.InRange(-0.8f, lies ? 2f : 0.8f), "a piece has fallen through the road, or hangs in the air"); // some land on the car that stands there
            }
            Assert.IsFalse(Physics.Raycast(pieces[0].bounds.center + Vector3.up, Vector3.down, out RaycastHit floor, 3f) && floor.collider.GetComponentInParent<Shards>() != null, "the others would walk over the pieces");
            yield return Wait(46f);
            Assert.IsNull(Object.FindFirstObjectByType<Shards>(), "they lie there for ever");
        }

        [UnityTest]
        public IEnumerator AfterTheFirstTimeOdellSaysThatItWasNotHim()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            Put(new Vector3(0.5f, 40f, 24f), 0f);
            yield return ItCalls();
            Assert.IsFalse(chapter.Happened.HasFlag(Fact.HeardTheEcho));
            yield return Until(() => echo.Now == Mood.Away, 60f, "it does not go");
            Assert.IsTrue(called.Any(c => c.Contains("KEPT MY WORD")), string.Join(" / ", called));
            yield return Until(() => said.Any(s => s.Contains("LET IT CALL")), 30f, "nobody tells her what that was");
            Assert.IsTrue(chapter.Happened.HasFlag(Fact.HeardTheEcho));
            Assert.IsTrue(SavedGame.Load().happened.HasFlag(Fact.HeardTheEcho), "on the next evening he tells her again");
            Assert.IsTrue(echo.Before);
        }

        [UnityTest]
        public IEnumerator InLowTownItIsNot()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell | Fact.HasTheBell });
            Put(new Vector3(0.5f, 40f, 24f), 0f);
            yield return ItCalls();
            yield return Wait(0.2f);
            chapter.Crossing.SnapTo(Town.LowTown);
            yield return Wait(0.3f);
            Assert.AreEqual(Mood.Away, echo.Now);
            Assert.IsFalse(presence.GetComponentsInChildren<EchoBody>().Any());
            float nearest = Hunters.Nearest(echo.transform.position);
            Assert.Greater(nearest, 1f, "one can still be afraid of it");
        }

        // ---- the player's own voice ----

        [UnityTest]
        public IEnumerator InTheTitleOneIsAskedAndNoComesFirst()
        {
            Assert.IsFalse(voice.On);
            yield return Choose(RowOf("SETTINGS"));
            yield return Choose(RowOf("YOUR VOICE  OFF"));
            Assert.IsTrue(chapter.Microphone.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (string line in VoicePage.Lines.Where(l => l != "")) CollectionAssert.Contains(Letters(), line);
            Assert.AreEqual("NO, LEAVE IT OFF", chapter.Menu.WordsOf(chapter.Menu.Selected), "whoever only presses on has said yes");
            yield return Press(Key.E);
            Assert.IsFalse(chapter.Microphone.IsOpen);
            Assert.AreEqual(0, ear.Opens, "nobody has said yes");
            Assert.AreEqual("GO BACK", chapter.Menu.WordsOf(chapter.Menu.Count - 1), "one cannot get back");

            yield return Choose(RowOf("YOUR VOICE  OFF"));
            yield return Press(Key.Escape);
            Assert.IsFalse(chapter.Microphone.IsOpen);
            Assert.AreEqual(Chapter.Part.Title, chapter.Now);
            Assert.AreEqual(0, ear.Opens);
        }

        [UnityTest]
        public IEnumerator WithoutAMicrophoneThePageSaysThatNoneIsNeeded()
        {
            ear.Agrees = false;
            yield return Choose(RowOf("SETTINGS"));
            yield return Choose(RowOf("YOUR VOICE  OFF"));
            yield return Choose(RowOf("YES, LISTEN TO ME"));
            yield return new WaitForSecondsRealtime(0.5f);
            CollectionAssert.Contains(Letters(), VoicePage.NotAllowed);
            ear.There = false;
            yield return new WaitForSecondsRealtime(0.1f);
            CollectionAssert.Contains(Letters(), VoicePage.NoMicrophone);
            Assert.IsTrue((VoicePage.NotAllowed + VoicePage.NoMicrophone).All(HandAlphabet.CanWrite));
        }

        [UnityTest]
        public IEnumerator WhoeverSaysYesSeesThatItListensAndCanTakeItBack()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            Assert.Less(Sign().alpha, 0.01f);
            yield return Press(Key.Escape);
            yield return Choose(RowOf("SETTINGS"));
            yield return Choose(RowOf("YOUR VOICE  OFF"));
            yield return Choose(RowOf("YES, LISTEN TO ME"));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(voice.On && ear.IsOpen);
            Assert.Greater(Sign().alpha, 0.99f, "nothing shows that somebody listens");
            Assert.AreEqual("GO BACK", chapter.Menu.WordsOf(0));
            yield return Press(Key.E);
            yield return Choose(RowOf("YOUR VOICE  ON"));
            yield return Choose(RowOf("STOP LISTENING"));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(voice.On || ear.IsOpen, "it still listens");
            Assert.Less(Sign().alpha, 0.01f);
            yield return Press(Key.Escape);
            Assert.IsTrue(chapter.Paused, "back in the settings");
            yield return Press(Key.Escape);
            yield return Press(Key.Escape);
            Assert.IsFalse(chapter.Paused);
        }

        [UnityTest]
        public IEnumerator SheScreamsAndTheDrownedHearIt()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            Drowned one = Object.FindObjectsByType<Drowned>(FindObjectsSortMode.None).First(d => d.name == "The Drowned 3");
            Put(one.transform.position + new Vector3(0f, 30f, -14f), 0f);
            voice.TurnOn();
            yield return Speak(1.5f, -62f);
            Assert.IsFalse(one.Moving);
            yield return Speak(1.2f, -5f);
            Assert.IsTrue(one.Moving, "nobody hears her");
            Assert.Less(Vector3.Distance(one.Goal, voice.transform.position), 2f);
        }

        [UnityTest]
        public IEnumerator WhatIsSaidWhileTimeStandsStillIsNotSaidInPellLake()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            voice.TurnOn();
            yield return Speak(1.5f, -62f);
            int noises = 0;
            void Count(WorldSound s) { if (s.Cue.spoken) noises++; }
            WorldSound.Made += Count;
            yield return Press(Key.Escape);
            yield return Speak(1.2f, -8f);
            int paused = noises;
            yield return Press(Key.Escape);
            yield return Speak(1f, -62f);
            yield return Speak(1.2f, -8f);
            WorldSound.Made -= Count;
            Assert.AreEqual(0, paused);
            Assert.Greater(noises, 2);
        }

        [UnityTest]
        public IEnumerator BackAtTheTitleItStillListensButHasForgotten()
        {
            yield return Alone(new SavedGame { happened = Fact.MetOdell });
            voice.TurnOn();
            yield return Speak(1.5f, -62f);
            yield return Speak(1.2f, -15f);
            yield return Speak(0.8f, -62f);
            AudioClip clip = voice.Said.Single().clips[0];
            Assert.IsNotNull(clip);
            Assert.IsTrue(Voice.Agreed);
            yield return Load();
            Assert.IsTrue(clip == null, "what she said is still in memory");
            Assert.IsEmpty(voice.Said);
            foreach (string file in Directory.GetFiles(folder)) StringAssert.DoesNotContain("Said out loud", File.ReadAllText(file));
        }

        // ---- helpers ----

        /// <summary>The story goes on, but nobody is about, and nothing else has business with her.</summary>
        IEnumerator Alone(SavedGame saved)
        {
            foreach (var one in Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None)) if (one.name != "Odell") one.gameObject.SetActive(false);
            Object.FindFirstObjectByType<Lamplighter>().enabled = false;
            Object.FindFirstObjectByType<Dog>().enabled = false;
            chapter.Continue(saved);
            yield return Wait(0.3f);
        }

        /// <summary>Its time has come.</summary>
        IEnumerator ItCalls()
        {
            int before = called.Count;
            yield return Until(() =>
            {
                if (echo.Now == Mood.Away && director.LeavesHerAlone) echo.Tick(400f);
                return called.Count > before;
            }, 20f, "it never calls");
        }

        IEnumerator Speak(float seconds, float decibels)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                ear.Hears(decibels, Step);
                yield return null;
            }
        }

        int RowOf(string words)
        {
            for (int i = 0; i < chapter.Menu.Count; i++) if (chapter.Menu.WordsOf(i) == words) return i;
            Assert.Fail("there is no " + words + " in: " + string.Join(", ", Enumerable.Range(0, chapter.Menu.Count).Select(chapter.Menu.WordsOf)));
            return -1;
        }

        IEnumerator Choose(int row)
        {
            for (int i = 0; i < 12 && chapter.Menu.Selected != row; i++) yield return Press(Key.S);
            Assert.AreEqual(row, chapter.Menu.Selected);
            yield return Press(Key.E);
        }

        static CanvasGroup Sign() => Object.FindFirstObjectByType<VoiceDrawn>().GetComponent<CanvasGroup>();
        static string[] Letters() => Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).Select(l => l.Words).ToArray();
        static void Sound(Vector3 from, float carry) => WorldSound.Make(new WorldSound(noise != null ? noise : noise = ScriptableObject.CreateInstance<SoundCue>(), 0, from, carry));
        static SoundCue noise;

        static float Lowest(SkinnedMeshRenderer skin)
        {
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            float low = mesh.vertices.Min(v => skin.transform.TransformPoint(v).y);
            Object.Destroy(mesh);
            return low;
        }

        static float Under(Vector3 at)
        {
            Assert.IsTrue(Physics.Raycast(at + Vector3.up, Vector3.down, out RaycastHit floor, 6f, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore));
            return floor.point.y;
        }

        void Put(Vector3 at, float yaw)
        {
            Assert.IsTrue(Physics.Raycast(at, Vector3.down, out RaycastHit floor, 90f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(floor.point + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
            wren.Rest();
            wren.GetComponent<PlayerInputReader>().LookAlong(yaw);
            body.enabled = true;
        }

        static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z);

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
            Assert.IsTrue(done(), $"{otherwise}. It is {echo.Now} at {echo.transform.position}, she is at {wren.transform.position}. Called: {string.Join(" / ", called)}. Said: {string.Join(" / ", said)}");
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
