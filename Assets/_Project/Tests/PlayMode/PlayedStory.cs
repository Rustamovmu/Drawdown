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
    /// <summary>The story in the real street, played with the real keys.</summary>
    public abstract class PlayedStory
    {
        protected const float Step = 1f / 30f;

        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        protected Keyboard keyboard;
        protected string folder;
        protected Chapter chapter;
        protected PlayerMotor wren;
        protected TapeRecorder recorder;
        protected Crossing crossing;
        protected Lamplighter it;
        protected readonly List<string> said = new List<string>();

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
            Choices.UseDrawer("test "); // not what the player has chosen on this computer
            Chapter.Wanted = true;
            yield return Load();
        }

        /// <param name="again">Not when the game itself has just done it.</param>
        protected IEnumerator Load(bool again = true)
        {
            if (again) SceneManager.LoadScene("PellLake_Street");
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
            Choices.UseDrawer("");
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

        // ---- helpers ----

        protected IEnumerator Begin()
        {
            chapter.Begin();
            yield return Wait(0.2f);
        }

        protected IEnumerator Continue(Fact happened)
        {
            chapter.Continue(new SavedGame { happened = happened });
            yield return Wait(0.2f);
        }

        /// <summary>Reads every line like somebody who reads fast, and gives this answer whenever she is asked.</summary>
        protected IEnumerator ThroughATalk(int answer)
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

        protected IEnumerator RecordUntil(string label)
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

        protected void GiveTape(int place, string cue)
        {
            var tape = new Tape();
            tape.Advance(0.2f);
            tape.Write(Resources.FindObjectsOfTypeAll<SoundCue>().First(c => c.name == cue), 0, 1f);
            tape.Advance(3f);
            recorder.Insert(place, tape);
        }

        protected static float Seen(string panel) => GameObject.Find(panel).GetComponent<CanvasGroup>().alpha;

        protected static Transform Head(Transform who) => who.GetComponentsInChildren<Animator>().First(a => a.isHuman).GetBoneTransform(HumanBodyBones.Head);

        protected static Vector3 Flattened(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up).normalized;

        protected static Townsperson Person(string name) => Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None).Single(p => p.name == name);

        protected static string Prompt() => Object.FindFirstObjectByType<WeaponHud>().Words;

        protected void Put(Vector3 at, float yaw)
        {
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            wren.Rest();
            body.enabled = true;
        }

        protected static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;

        protected static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) yield return null;
        }

        protected IEnumerator Until(Func<bool> done, float seconds, string otherwise)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                if (done()) yield break;
                yield return null;
            }
            Assert.IsTrue(done(), otherwise + ". Said so far: " + string.Join(" / ", said));
        }

        protected void Hold(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        protected void LetGo() => InputSystem.QueueStateEvent(keyboard, new KeyboardState());

        /// <summary>What there is to choose from.</summary>
        protected string[] Rows() => Enumerable.Range(0, chapter.Menu.Count).Select(chapter.Menu.WordsOf).ToArray();

        protected IEnumerator Choose(string words)
        {
            int row = Array.IndexOf(Rows(), words);
            Assert.GreaterOrEqual(row, 0, "there is no " + words + " in " + string.Join(", ", Rows()));
            for (int i = 0; i < 12 && chapter.Menu.Selected != row; i++) yield return Press(Key.S);
            yield return Press(Key.E);
        }

        protected IEnumerator Press(Key key)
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
