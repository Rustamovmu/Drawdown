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
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Plays the finished street with real key presses: record Bosun, carry the tape away, play it back.</summary>
    public class RecorderInTheStreetTests
    {
        static readonly Vector3 ChapelDoor = new Vector3(-13.5f, -10.2f, 188.5f);

        readonly List<WorldSound> heard = new List<WorldSound>();
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        Keyboard keyboard;
        PlayerMotor player;
        TapeRecorder recorder;
        Dog dog;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Tests run in a window nobody has clicked on, so key presses must count anyway.
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("Test keyboard");

            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            player = Object.FindFirstObjectByType<PlayerMotor>();
            recorder = Object.FindFirstObjectByType<TapeRecorder>();
            dog = Object.FindFirstObjectByType<Dog>();
            Assert.IsNotNull(recorder, "no recorder in the street scene");
            Assert.IsNotNull(dog, "no dog in the street scene");
            Object.FindFirstObjectByType<Lamplighter>().gameObject.SetActive(false);
            heard.Clear();
            WorldSound.Made += heard.Add;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WorldSound.Made -= heard.Add;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        [UnityTest]
        public IEnumerator ADogBarkCanBeRecordedAndPlayedBackAtTheChapel()
        {
            MoveTo(dog.transform.position + new Vector3(-2.2f, 0.2f, 0f));
            yield return RecordTheDog();
            Assert.AreSame(DogBark, recorder.Current.Loudest);
            yield return Picture("20_recorded", dog.transform.position + Vector3.up * 0.5f);

            MoveTo(ChapelDoor);
            yield return null;
            heard.Clear();
            yield return Press(Key.F);
            yield return WaitFor(() => heard.Any(s => s.FromTape), 9f, "nothing came off the tape");

            Assert.IsTrue(Part("Speaker").GetComponent<AudioSource>().isPlaying, "the speaker is silent");
            WorldSound bark = heard.First(s => s.FromTape);
            Assert.AreSame(DogBark, bark.Cue);
            Assert.Less(Vector3.Distance(bark.Position, player.transform.position), 2f);
            Assert.Greater(Vector3.Distance(bark.Position, dog.transform.position), 150f);
            yield return Picture("21_played_at_chapel", ChapelDoor + new Vector3(0f, 6f, 6f));

            yield return Press(Key.F);
            yield return null;
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode);
            Assert.IsFalse(Part("Speaker").GetComponent<AudioSource>().isPlaying, "still barking after stop");
        }

        [UnityTest]
        public IEnumerator BosunListensToTheRecorderLeftInFrontOfHim()
        {
            MoveTo(dog.transform.position + new Vector3(-2.2f, 0.2f, 0f));
            yield return RecordTheDog();
            yield return Press(Key.G);
            Assert.IsNull(recorder.transform.parent, "still in her hand");
            Assert.Less(Vector3.Distance(recorder.transform.position, player.transform.position), 1f);

            yield return Press(Key.F);
            yield return WaitFor(() => dog.IsListening, 9f, "the dog took no notice of himself");
            for (int i = 0; i < 20; i++) yield return null;
            yield return Picture("22_bosun_listens", dog.transform.position + Vector3.up * 0.5f);

            MoveTo(new Vector3(0f, 0.2f, 3f));
            yield return Press(Key.G);
            Assert.IsNull(recorder.transform.parent, "picked up from across the street");
        }

        [UnityTest]
        public IEnumerator NumberKeysChangeTheTape()
        {
            Assert.Greater(recorder.transform.position.y, player.transform.position.y + 0.5f, "the recorder starts at her feet");
            Assert.AreEqual(0, recorder.Selected);
            yield return Press(Key.Digit2);
            Assert.AreEqual(1, recorder.Selected);
            yield return Picture("25_carried", dog.transform.position + Vector3.up * 0.5f);
            yield return Press(Key.Digit1);
            Assert.AreEqual(0, recorder.Selected);
        }

        // ---- helpers ----

        SoundCue DogBark { get; set; }

        static bool Barks(WorldSound s) => !s.FromTape && !s.Echo && s.Cue.label == "DOG BARK";

        IEnumerator RecordTheDog()
        {
            Hold(Key.R);
            yield return null;
            yield return null;
            Assert.AreEqual(TapeRecorder.State.Recording, recorder.Mode, "holding R did nothing");
            yield return WaitFor(() => heard.Any(Barks), 7f, "the dog never barked");
            DogBark = heard.First(Barks).Cue;
            Assert.IsTrue(dog.GetComponent<AudioSource>().isPlaying, "the dog made no sound");
            Assert.IsTrue(Part("Record lamp").activeInHierarchy, "the lamp is off while recording");
            yield return Picture("23_recording", dog.transform.position + Vector3.up * 0.5f);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;
            LetGo();
            yield return null;
            yield return null;
            Assert.AreEqual(TapeRecorder.State.Stopped, recorder.Mode, "letting go of R did not stop it");
            Assert.IsFalse(Part("Record lamp").activeInHierarchy, "the lamp stayed on");
        }

        GameObject Part(string name) => recorder.transform.Find(name).gameObject;

        IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            LetGo();
            yield return null;
        }

        void Hold(Key key) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        void LetGo() => InputSystem.QueueStateEvent(keyboard, new KeyboardState());

        void MoveTo(Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position;
            Vector3 toDog = dog.transform.position - position;
            player.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(toDog.x, toDog.z) * Mathf.Rad2Deg, 0f);
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        static IEnumerator WaitFor(Func<bool> done, float seconds, string complaint)
        {
            for (float waited = 0f; !done(); waited += Time.deltaTime)
            {
                Assert.Less(waited, seconds, complaint);
                yield return null;
            }
        }

        /// <summary>Saves what the player would see, screen tape included, when a folder for pictures is given.</summary>
        IEnumerator Picture(string name, Vector3 lookAt)
        {
            string folder = Environment.GetEnvironmentVariable("DRAWDOWN_PREVIEW_DIR");
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);

            var camera = new GameObject("Picture camera").AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            Vector3 ahead = Vector3.ProjectOnPlane(lookAt - player.transform.position, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            camera.transform.position = player.transform.position - ahead * 2.6f + side * 0.9f + Vector3.up * 1.75f;
            camera.transform.LookAt(Vector3.Lerp(player.transform.position + Vector3.up, lookAt, 0.75f));
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            camera.targetTexture = target;

            var canvas = Object.FindFirstObjectByType<Canvas>();
            RenderMode before = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 0.3f;
            for (int i = 0; i < 3; i++)
            {
                Canvas.ForceUpdateCanvases();
                camera.Render();
                yield return null;
            }
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            canvas.renderMode = before;
            camera.targetTexture = null;
            Object.Destroy(camera.gameObject);
        }
    }
}
