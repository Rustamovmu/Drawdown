using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Crosses over into Low Town from the real street, with the real keys, and comes home again.</summary>
    public class CrossingInTheStreetTests
    {
        const float Step = 1f / 30f;

        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        Keyboard keyboard;
        PlayerMotor wren;
        TapeRecorder recorder;
        Lamplighter it;
        Crossing crossing;
        int scenesLoaded;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>("Test keyboard");
            Time.captureDeltaTime = Step;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            recorder = Object.FindFirstObjectByType<TapeRecorder>();
            it = Object.FindFirstObjectByType<Lamplighter>();
            crossing = Object.FindFirstObjectByType<Crossing>();
            Assert.IsNotNull(crossing, "there is nowhere to cross over");
            scenesLoaded = 0;
            SceneManager.sceneLoaded += Count;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SceneManager.sceneLoaded -= Count;
            Time.captureDeltaTime = 0f;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        void Count(Scene scene, LoadSceneMode mode) => scenesLoaded++;

        /// <summary>A computer has only one way to draw a wall, and that one asks everywhere.</summary>
        [UnityTest]
        public IEnumerator OnAComputerEverythingIsCutWhereItShould()
        {
            yield return null;
            Assert.IsFalse(Shader.IsKeywordEnabled(Crossing.Whole));
        }

        [UnityTest]
        public IEnumerator SheRecordsTheBellAndCrossesOverAndComesHomeAgain()
        {
            Scene street = SceneManager.GetActiveScene();
            Color dayFog = RenderSettings.fogColor;
            float dayFogThickness = RenderSettings.fogDensity;
            Vector3 thin = crossing.transform.position;
            Assert.Less(Mathf.Abs(thin.x), 3f, "it should be in the road");

            PutWren(thin + new Vector3(0.5f, 0f, -2.6f));
            yield return Wait(0.5f);
            yield return Picture("59_the_thin_place", thin + new Vector3(1.5f, 1.7f, -4.6f), thin + Vector3.up * 0.4f);
            yield return RecordUntil("CHAPEL BELL");
            yield return Press(Key.F);
            for (int i = 0; i < 90 && !crossing.Underway; i++) yield return null;
            Assert.IsTrue(crossing.Underway, "her tape of the bell does nothing");

            var worst = 0f;
            var seen = new HashSet<string>();
            for (int i = 0; i < 30 * 12 && crossing.Underway; i++)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                yield return null;
                worst = Mathf.Max(worst, (float)watch.Elapsed.TotalMilliseconds);
                foreach (var (name, from) in new[] { ("60_opening", 2.2f), ("61_across_the_road", 9f), ("62_the_houses", 24f), ("63_up_the_street", 60f) })
                    if (crossing.Front > from && seen.Add(name)) yield return Picture(name, thin + new Vector3(1.9f, 2.1f, -8.5f), thin + new Vector3(-0.6f, 1.6f, 6f));
            }
            Debug.Log($"[wren] crossing: slowest frame {worst:F0} ms");
            Assert.AreEqual(4, seen.Count, "it was over at once");
            Assert.AreEqual(Town.LowTown, crossing.Here);
            Assert.AreEqual(0, scenesLoaded, "there was a loading screen");
            Assert.AreEqual(street, SceneManager.GetActiveScene());
            Assert.Greater(RenderSettings.fogDensity, dayFogThickness * 1.5f, "the air is the same");
            Assert.Greater(RenderSettings.fogColor.g, RenderSettings.fogColor.r * 1.3f, "the air should be deep teal");
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_LowTownShare"), "the evening sky of 1987 still hangs over 1954");
            yield return Picture("64_low_town", thin + new Vector3(1.9f, 2.1f, -8.5f), thin + new Vector3(-0.6f, 1.6f, 6f));
            Transform view = Camera.main.transform;
            yield return Picture("67_what_she_sees", view.position, view.position + view.forward, withScreen: true);

            Vector3 from_ = wren.transform.position;
            Hold(Key.W);
            yield return Wait(1f);
            LetGo();
            Assert.Greater(Vector3.Distance(from_, wren.transform.position), 0.8f, "she cannot walk there");
            PutWren(thin + new Vector3(0.5f, 0f, -2.6f));
            it.enabled = false; // this one is about getting home
            yield return Wait(0.5f); // until she has come down: the tape would hear her shoes

            yield return RecordUntil("DOG BARK");
            yield return Press(Key.F);
            for (int i = 0; i < 30 * 15 && (crossing.Underway || crossing.Here == Town.LowTown); i++) yield return null;
            Assert.AreEqual(Town.PellLake, crossing.Here, "she cannot get home");
            Assert.AreEqual(dayFogThickness, RenderSettings.fogDensity, 0.0002f);
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_LowTownShare"), "the evening sky did not come back");
            Assert.Less(Mathf.Abs(dayFog.g - RenderSettings.fogColor.g), 0.01f, "home does not look like home");
            Assert.AreEqual(0, scenesLoaded);
            yield return Picture("65_home_again", thin + new Vector3(1.9f, 2.1f, -8.5f), thin + new Vector3(-0.6f, 1.6f, 6f));
        }

        [UnityTest]
        public IEnumerator EverythingChangesPlacesAndNothingIsLeftBehind()
        {
            var things = Object.FindObjectsByType<BelongsTo>(FindObjectsSortMode.None);
            var ofPellLake = things.Where(t => t.town == Town.PellLake).ToArray();
            var ofLowTown = things.Where(t => t.town == Town.LowTown).ToArray();
            Assert.Greater(Count<Renderer>(ofPellLake), 20);
            Assert.Greater(Count<Renderer>(ofLowTown), 20, "there is no Low Town");
            Assert.Greater(Count<Light>(ofLowTown), 5, "nothing is lit in Low Town");
            AssertOnly(ofPellLake, ofLowTown);

            crossing.SnapTo(Town.LowTown);
            yield return Wait(0.2f);
            AssertOnly(ofLowTown, ofPellLake);
            foreach (string clue in new[] { "Bosun", "Streetlamp 1", "Radio station", "Wren's house" })
                Assert.IsTrue(ofPellLake.Any(t => t.GetComponentsInChildren<Transform>(true).Any(p => p.name == clue)), clue + " should stay at home");
            Assert.IsFalse(Object.FindFirstObjectByType<Dog>().isActiveAndEnabled, "Bosun goes on barking in 1954");
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.type == LightType.Point && l.intensity > 4f))
                Assert.Greater(light.color.g, light.color.r, light.name + " is not green");

            crossing.SnapTo(Town.PellLake);
            yield return Wait(0.2f);
            AssertOnly(ofPellLake, ofLowTown);
            Assert.IsTrue(Object.FindFirstObjectByType<Dog>().isActiveAndEnabled);
        }

        [Test]
        public void TheEdgeCutsThroughEverythingThatChanges()
        {
            foreach (Renderer part in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var owner = part.GetComponentInParent<BelongsTo>(true);
                Town town = owner == null ? Town.Both : owner.town;
                if (owner != null && part.GetComponentInParent<Lamplighter>(true) != null) continue; // he is at home in both. The one she hunts stands at the fair, where the towns never meet
                foreach (Material material in part.sharedMaterials)
                {
                    if (material.shader.name == "Drawdown/HangingRain") continue; // hangs in Low Town only, whatever happens
                    if (material.shader.name == "Drawdown/Lid") continue; // nobody sees it: it only keeps the lake out of the boat
                    bool knows = material.HasFloat("_World");
                    Assert.IsTrue(knows || town == Town.Both, part.name + " would vanish all at once: " + material.name);
                    if (knows) Assert.AreEqual((float)town, material.GetFloat("_World"), part.name + " is painted for the wrong town: " + material.name);
                }
            }
        }

        [UnityTest]
        public IEnumerator SheCanWalkAllOverLowTownButNotIntoTheWave()
        {
            it.gameObject.SetActive(false);
            crossing.SnapTo(Town.LowTown);
            yield return null;
            wren.GetComponent<PlayerInputReader>().enabled = false;
            foreach (float x in new[] { 1.2f, -4.4f, 4.4f })
            {
                PutWren(new Vector3(x, 0f, 4f));
                float stuck = 0f;
                for (int i = 0; i < 40 * 30 && stuck < 1.5f; i++)
                {
                    float side = wren.transform.position.x < x - 0.3f ? 0.5f : wren.transform.position.x > x + 0.3f ? -0.5f : 0f;
                    wren.Tick(new Vector2(side, 1f), true, false, 0f, Step);
                    stuck = wren.Speed < 0.3f ? stuck + Step : 0f;
                    Assert.Greater(wren.transform.position.y, Slope(wren.transform.position.z) - 0.3f, "she fell through at " + wren.transform.position);
                }
                Assert.That(wren.transform.position.z, Is.InRange(64f, 80f), "walking down x = " + x + " she got to " + wren.transform.position);
            }
            foreach (var (name, side, gate) in new[] { ("the cottage", -1f, 8.95f), ("the tall house", 1f, 17.9f), ("the mercantile", -1f, 29f), ("the teacher's", 1f, 35.6f), ("the doctor's", -1f, 47.4f), ("the barn", 1f, 53.6f) })
            {
                PutWren(new Vector3(4.6f * side, 0f, gate));
                for (int i = 0; i < 6 * 30; i++) wren.Tick(Vector2.up, false, false, 90f * side, Step);
                Assert.Greater(Mathf.Abs(wren.transform.position.x), 6.5f, "she cannot get onto " + name + ", stopped at " + wren.transform.position);
                Assert.Greater(wren.transform.position.y, Slope(gate) - 0.2f, "she fell through on " + name);
            }
        }

        [UnityTest]
        public IEnumerator TheLamplighterWalksThatStreetTooAndHuntsHerThere()
        {
            Vector3 thin = crossing.transform.position;
            crossing.SnapTo(Town.LowTown);
            PutWren(thin + new Vector3(0.5f, 0f, -2f));
            yield return Wait(0.5f);
            Assert.That(it.transform.position.z, Is.InRange(0f, 72f), "it did not come");
            Assert.Greater(Flat(it.transform.position - wren.transform.position).magnitude, 25f, "it is on top of her");
            Vector3 start = it.transform.position;
            for (int i = 0; i < 25 * 30; i++)
            {
                yield return null;
                Assert.AreEqual(Slope(it.transform.position.z), it.transform.position.y, 0.5f, "off the ground at " + it.transform.position);
            }
            Assert.Greater(Flat(it.transform.position - start).magnitude, 8f, "it does not walk its rounds");
            yield return Picture("66_it_walks_here", it.transform.position + it.transform.forward * 6f + Vector3.up * 1.6f + Vector3.right * 1.4f, it.transform.position + Vector3.up * 1.7f);

            var cue = ScriptableObject.CreateInstance<SoundCue>();
            Vector3 noise = new Vector3(2f, Slope(30f), 30f);
            for (int i = 0; i < 25 * 30 && Flat(it.transform.position - noise).magnitude > 1.7f; i++)
            {
                if (i % 30 == 0) WorldSound.Make(new WorldSound(cue, 0, noise, 60f, fromTape: true));
                yield return null;
            }
            Assert.Less(Flat(it.transform.position - noise).magnitude, 1.7f, "it cannot get about in Low Town, it is at " + it.transform.position);
            Object.Destroy(cue);

            crossing.SnapTo(Town.PellLake);
            yield return Wait(0.3f);
            Assert.Greater(it.transform.position.z, 122f, "it followed her home");
        }

        [UnityTest]
        public IEnumerator CaughtInLowTownSheWakesAtHome()
        {
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            crossing.SnapTo(Town.LowTown);
            yield return Wait(0.3f);
            for (int i = 0; i < 300 && !wake.Happening; i++)
            {
                if (i % 30 == 0) PutWren(it.transform.position + it.transform.forward * 0.7f);
                yield return null;
            }
            Assert.IsTrue(wake.Happening, "it cannot catch anybody there");
            yield return Wait(1.2f);
            Assert.AreEqual(Town.LowTown, crossing.Here, "she was sent home before the dark");
            yield return Wait(7f);
            Assert.IsFalse(wake.Happening);
            Assert.AreEqual(Town.PellLake, crossing.Here);
            Assert.That(wren.transform.position.z, Is.InRange(110f, 117f));
            Assert.AreEqual(-10.29f, wren.transform.position.y, 0.2f);
            Assert.Greater(it.transform.position.z, 122f);
        }

        // ---- helpers ----

        static int Count<T>(BelongsTo[] things) where T : Component => things.Sum(t => t.GetComponentsInChildren<T>(true).Length);

        static void AssertOnly(BelongsTo[] here, BelongsTo[] gone)
        {
            foreach (var (things, there) in new[] { (here, true), (gone, false) })
                foreach (BelongsTo thing in things)
                {
                    foreach (var part in thing.GetComponentsInChildren<Renderer>(true)) Assert.AreEqual(there, part.enabled, part.name + " to be seen");
                    foreach (var part in thing.GetComponentsInChildren<Light>(true))
                        if (!there || part.name != "What is inside it") Assert.AreEqual(there, part.enabled, part.name + " to be lit"); // that one only shines when the hill has struck
                    foreach (var part in thing.GetComponentsInChildren<Collider>(true)) Assert.AreEqual(there, part.enabled, part.name + " to be solid");
                }
        }

        static float Slope(float z) => -z * Mathf.Tan(4f * Mathf.Deg2Rad);
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        IEnumerator RecordUntil(string label)
        {
            Hold(Key.R);
            for (int i = 0; i < 12 * 30 && recorder.Mode != TapeRecorder.State.Recording; i++) yield return null;
            bool heard = false;
            void Listen(WorldSound sound) => heard |= sound.Echo;
            WorldSound.Made += Listen;
            for (int i = 0; i < 12 * 30 && !heard; i++) yield return null;
            WorldSound.Made -= Listen;
            Assert.IsTrue(heard, "nothing comes through");
            yield return Wait(1f);
            LetGo();
            yield return Wait(0.3f);
            Assert.AreEqual(label, recorder.Current.Loudest.label);
        }

        void PutWren(Vector3 at)
        {
            at.y = Slope(at.z) + 0.6f;
            var controller = wren.GetComponent<CharacterController>();
            controller.enabled = false;
            wren.transform.SetPositionAndRotation(at, Quaternion.identity);
            wren.Rest();
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        void Hold(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        void LetGo() => InputSystem.QueueStateEvent(keyboard, new KeyboardState());

        IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            LetGo();
            yield return null;
            yield return null;
        }

        static IEnumerator Wait(float seconds)
        {
            for (int i = 0, n = Mathf.RoundToInt(seconds / Step); i < n; i++) yield return null;
        }

        /// <summary>A photograph when DRAWDOWN_PREVIEW_DIR is set.</summary>
        static IEnumerator Picture(string name, Vector3 from, Vector3 to, bool withScreen = false)
        {
            string folder = Environment.GetEnvironmentVariable("DRAWDOWN_PREVIEW_DIR");
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var camera = new GameObject("Picture camera").AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.transform.position = from;
            camera.transform.LookAt(to);
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            var canvas = Object.FindFirstObjectByType<Canvas>();
            if (withScreen)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.3f;
            }
            Time.timeScale = 0f;
            for (int i = 0; i < 3; i++) { camera.Render(); yield return null; }
            Time.timeScale = 1f;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            camera.targetTexture = null;
            Object.Destroy(camera.gameObject);
        }
    }
}
