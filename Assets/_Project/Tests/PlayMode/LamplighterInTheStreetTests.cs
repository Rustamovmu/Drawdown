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
    /// <summary>Goes down into Old Pell with the real keys and meets it.</summary>
    public class LamplighterInTheStreetTests
    {
        const float Step = 1f / 30f;
        const float Lakebed = -10.29f;

        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        Keyboard keyboard;
        PlayerMotor wren;
        TapeRecorder recorder;
        Lamplighter it;
        Dog dog;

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
            dog = Object.FindFirstObjectByType<Dog>();
            Assert.IsNotNull(it, "nobody walks in Old Pell");
        }

        [UnityTest]
        public IEnumerator AShotAtItsLampPutsItOut()
        {
            wren.GetComponent<PlayerInputReader>().enabled = false;
            var shell = wren.GetComponent<CharacterController>();
            shell.enabled = false;
            wren.transform.position = it.transform.position + Vector3.right * 28f;
            wren.Rest();
            yield return null;
            var flame = it.GetComponentsInChildren<Light>().First(l => l.name == "Flame");
            Assert.Greater(flame.intensity, 0.5f);
            var lantern = it.GetComponentInChildren<Lantern>();
            Assert.IsNotNull(lantern, "one cannot hit its lamp");
            Vector3 aim = lantern.GetComponent<Collider>().bounds.center, from = it.transform.position + it.transform.forward * 9f + Vector3.up * 1.4f;
            Assert.Less(Vector3.Distance(aim, flame.transform.position), 0.9f, "it is not where the light is");
            Assert.IsTrue(Physics.Raycast(from, aim - from, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Collide));
            Assert.AreSame(lantern, hit.collider.GetComponentInParent<ITakesAHit>(), "it is hidden behind " + hit.collider.name);
            lantern.Struck(new Blow(hit.point, (aim - from).normalized, 1.6f));
            Assert.AreEqual(Lamplighter.Mood.Dark, it.State);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.Less(flame.intensity, 0.05f, "it still burns");
            for (int i = 0; i < 22 * 30 && it.State == Lamplighter.Mood.Dark; i++) yield return null;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.Greater(flame.intensity, 0.5f, "it never burns again");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        [UnityTest]
        public IEnumerator ItIsTallAndStandsOnTheLakebed()
        {
            PutWren(new Vector3(0f, 0f, 118f));
            yield return Wait(1f);
            Bounds shape = Skin().bounds;
            Assert.That(Part("Bip01 Head").position.y - it.transform.position.y, Is.InRange(2.4f, 3.2f), "it should be much taller than a person");
            Assert.AreEqual(GroundUnder(it.transform.position), it.transform.position.y, 0.06f, "not standing on the ground");
            Assert.That(shape.min.y - it.transform.position.y, Is.InRange(-0.12f, 0.12f), "its feet hang in the air or sink");
            Vector3 lantern = Part("LampEnd").position - Part("Bip01 Pelvis").position;
            Assert.Greater(Vector3.Dot(lantern, it.transform.forward), 0.1f, "it walks backwards");
            Assert.Less(Vector3.Angle(Part("LampEnd").position - Part("Lamp").position, Vector3.down), 35f, "a lantern hangs down");
            it.enabled = false;
            yield return Wait(1f);
            yield return Picture("40_lamplighter", 32f, 5.4f, 1.5f, 1.65f);
            yield return Picture("41_lamplighter_back", 205f, 5.2f, 2.2f, 1.6f);
            yield return Picture("42_lamplighter_lamp", 24f, 1.7f, 2.45f, 2.45f);
        }

        [UnityTest]
        public IEnumerator ItWalksItsRoundsWithoutSlidingOrWalkingThroughWalls()
        {
            PutWren(new Vector3(0f, 0f, 118f));
            yield return Wait(2f);
            var slides = new List<float>();
            var swings = new List<float>();
            var where = new List<Vector3>();
            Vector3 left = Part("Bip01 L Foot").position, right = Part("Bip01 R Foot").position;
            int shot = 0;
            for (int i = 0; i < 45 * 30; i++)
            {
                yield return null;
                Vector3 newLeft = Part("Bip01 L Foot").position, newRight = Part("Bip01 R Foot").position;
                bool onLeft = newLeft.y < newRight.y;
                if (it.Speed > 0.85f) slides.Add(Flat(onLeft ? newLeft - left : newRight - right).magnitude / Step);
                (left, right) = (newLeft, newRight);
                where.Add(it.transform.position);
                swings.Add(Vector3.Angle(Part("LampEnd").position - Part("Lamp").position, Vector3.down));
                Assert.AreEqual(GroundUnder(it.transform.position), it.transform.position.y, 0.12f, "off the ground at " + it.transform.position);
                Assert.IsFalse(InsideAWall(it.transform.position), "inside a wall at " + it.transform.position);
                if (it.Speed > 0.9f && ++shot == 60) yield return Picture("43_lamplighter_walking", 78f, 5.6f, 1.5f, 1.6f);
            }
            slides.Sort();
            float slide = slides[slides.Count / 2];
            float reach = where.Max(p => p.z) - where.Min(p => p.z);
            Debug.Log($"[wren] lamplighter: planted foot slides {slide:F2} m/s, covered {reach:F0} m of street, lantern {swings.Average():F0} deg off straight down, {swings.Max():F0} at most");
            Assert.Less(slide, 0.35f, "its feet skate");
            Assert.Less(swings.Average(), 18f, "a lantern hangs down");
            Assert.Less(swings.Max(), 50f, "it flings its lantern about");
            Assert.Greater(swings.Max() - swings.Min(), 4f, "the lantern does not swing");
            Assert.Greater(reach, 15f, "it hardly walks its rounds");
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State);
        }

        [UnityTest]
        public IEnumerator ItsLampBurnsBrighterTheNearerItIs()
        {
            it.enabled = false;
            Light lamp = it.GetComponentInChildren<Light>();
            PutWren(it.transform.position + Vector3.back * 40f);
            yield return Wait(3f);
            float far = lamp.intensity;
            yield return Picture("44_lamp_far", 20f, 6f, 1.7f, 1.7f);
            PutWren(it.transform.position + Vector3.back * 12f);
            yield return Wait(2f);
            float nearer = lamp.intensity;
            PutWren(it.transform.position + Vector3.back * 3f);
            yield return Wait(2f);
            Assert.Greater(nearer, far * 1.5f, "no warning");
            Assert.Greater(lamp.intensity, nearer * 1.5f);
            yield return Picture("45_lamp_near", 20f, 6f, 1.7f, 1.7f);
        }

        [UnityTest]
        public IEnumerator RunningBringsItAndCreepingDoesNot()
        {
            it.enabled = false;
            Vector3 beside = OnFlatGround(it.transform.position + it.transform.right * 6.5f);
            PutWren(beside);
            wren.GetComponent<PlayerInputReader>().enabled = false;
            yield return Wait(0.5f);
            Vector2 away = new Vector2(it.transform.right.x, it.transform.right.z);
            for (int i = 0; i < 60; i++) { wren.Tick(i / 20 % 2 == 0 ? away : -away, false, true, 0f, Step); yield return null; }
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State, "it heard her creeping");
            for (int i = 0; i < 60; i++) { wren.Tick(i / 20 % 2 == 0 ? away : -away, true, false, 0f, Step); yield return null; }
            Assert.AreNotEqual(Lamplighter.Mood.Patrolling, it.State, "it did not hear her running");
        }

        [UnityTest]
        public IEnumerator AThrownRecordingFoolsIt()
        {
            // Record Bosun up in the street.
            PutWren(dog.transform.position + new Vector3(-2.2f, 0f, 0f), exact: true);
            Hold(Key.R);
            yield return Wait(7f);
            LetGo();
            yield return Wait(0.2f);
            Assert.AreEqual("DOG BARK", recorder.Current.Loudest.label);

            // Then, in Old Pell, start the tape and throw it past the Lamplighter.
            it.transform.position = OnFlatGround(new Vector3(1f, 0f, 160f));
            it.enabled = false;
            PutWren(new Vector3(1f, 0f, 146f));
            yield return Press(Key.C);
            yield return Wait(0.6f);
            Assert.AreEqual(Lamplighter.Mood.Patrolling, it.State);
            yield return Press(Key.F);
            yield return Press(Key.Q);
            yield return Wait(0.2f);
            yield return Picture("46_wren_throwing", 0f, 0f, 0f, 0f, OverHerShoulder);
            it.enabled = true;
            yield return Wait(1.6f);
            Assert.IsNull(recorder.transform.parent, "it is still in her hand");
            float thrown = Flat(recorder.transform.position - wren.transform.position).magnitude;
            Assert.Greater(thrown, 6f, "that was not much of a throw");

            float nearestToTape = float.MaxValue;
            for (int i = 0; i < 9 * 30; i++)
            {
                yield return null;
                nearestToTape = Mathf.Min(nearestToTape, Flat(it.transform.position - recorder.transform.position).magnitude);
                if (i == 14) yield return Picture("47_lamplighter_hunting", 0f, 0f, 0f, 0f, OverHerShoulder);
            }
            Assert.Less(nearestToTape, 1.6f, "it was not fooled");
            Assert.Greater(Flat(it.transform.position - wren.transform.position).magnitude, 4f, "it is on top of her");
            Assert.IsFalse(Object.FindFirstObjectByType<WakeOnTheShore>().Happening, "it caught her");
            yield return Picture("48_fooled", 0f, 0f, 0f, 0f, OverHerShoulder);
        }

        [UnityTest]
        public IEnumerator WhenItCatchesHerSheWakesOnTheShoreWithHerRecorder()
        {
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            PutWren(it.transform.position + it.transform.forward * 5f);
            yield return Wait(0.3f);
            Hold(Key.W, Key.LeftShift);
            for (int i = 0; i < 300 && !wake.Happening; i++)
            {
                if (i % 30 == 0) PutWren(OnFlatGround(it.transform.position + it.transform.forward * 3f)); // running round right in front of it
                yield return null;
            }
            LetGo();
            Assert.IsTrue(wake.Happening, "it cannot catch anybody");
            Vector3 caughtAt = wren.transform.position;
            yield return Wait(1f);
            float held = Flat(wren.transform.position - it.transform.position).magnitude;
            Assert.That(held, Is.InRange(1f, 1.6f), "it should hold her at arm's length");
            yield return Picture("49_caught", 62f, 5f, 1.7f, 1.7f);
            Assert.Less(Vector3.Distance(caughtAt, wren.transform.position), 1f, "she got away");
            yield return Wait(2.7f);
            yield return Picture("50_dark", 0f, 0f, 0f, 0f, OverHerShoulder);
            yield return Wait(4f);
            Assert.IsFalse(wake.Happening);
            Assert.That(wren.transform.position.z, Is.InRange(110f, 117f), "she did not wake on the shore");
            Assert.AreEqual(Lakebed, wren.transform.position.y, 0.2f);
            Assert.IsTrue(wren.GetComponent<RecorderCarrier>().Holding, "she lost the recorder");
            Vector3 from = wren.transform.position;
            Hold(Key.S);
            yield return Wait(1f);
            LetGo();
            Assert.Greater(Vector3.Distance(from, wren.transform.position), 0.5f, "she cannot move after waking");
            Assert.IsTrue(it.State == Lamplighter.Mood.Patrolling, "it is still after her");
        }

        [UnityTest]
        public IEnumerator ItStaysDownInOldPell()
        {
            PutWren(new Vector3(0f, 0f, 118f));
            it.transform.position = OnFlatGround(new Vector3(2f, 0f, 131f));
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            for (int i = 0; i < 20 * 30; i++)
            {
                if (i % 30 == 0) WorldSound.Make(new WorldSound(cue, 0, new Vector3(0f, -4f, 60f), 200f));
                PutWren(new Vector3(30f, 0f, 118f));
                yield return null;
                Assert.Greater(it.transform.position.z, 122f, "it is on its way up to the houses");
            }
            Object.Destroy(cue);
        }

        // ---- helpers ----

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        SkinnedMeshRenderer Skin() => it.GetComponentInChildren<SkinnedMeshRenderer>();
        readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>();

        Transform Part(string name)
        {
            if (!parts.TryGetValue(name, out Transform part) || part == null)
                parts[name] = part = it.GetComponentsInChildren<Transform>().First(t => t.name == name);
            return part;
        }

        float GroundUnder(Vector3 at) =>
            Physics.RaycastAll(at + Vector3.up * 1f, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(h => !h.collider.transform.IsChildOf(wren.transform)).Select(h => h.point.y).DefaultIfEmpty(-99f).Max();

        bool InsideAWall(Vector3 at) =>
            Physics.OverlapCapsule(at + Vector3.up * 1.1f, at + Vector3.up * 1.9f, 0.12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Any(c => !c.transform.IsChildOf(wren.transform));

        Vector3 OnFlatGround(Vector3 at)
        {
            at.y = Lakebed;
            at.y = GroundUnder(at + Vector3.up * 0.5f);
            return at;
        }

        void PutWren(Vector3 at, bool exact = false)
        {
            if (!exact) at = OnFlatGround(at);
            var controller = wren.GetComponent<CharacterController>();
            controller.enabled = false;
            wren.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.identity);
            wren.Rest(); // or she would come down on the lakebed with a thump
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

        void OverHerShoulder(Transform camera)
        {
            Vector3 way = Flat(it.transform.position - wren.transform.position).normalized;
            if (way == Vector3.zero) way = Vector3.forward;
            camera.position = wren.transform.position - way * 2.7f + Vector3.Cross(Vector3.up, way) * 0.9f + Vector3.up * 1.6f;
            camera.LookAt(Vector3.Lerp(wren.transform.position + Vector3.up * 1.2f, it.transform.position + Vector3.up * 1.7f, 0.6f));
        }

        /// <summary>A photograph when DRAWDOWN_PREVIEW_DIR is set. The angle is measured round from the way it faces.</summary>
        IEnumerator Picture(string name, float angle, float distance, float height, float lookAt, Action<Transform> place = null)
        {
            string folder = Environment.GetEnvironmentVariable("DRAWDOWN_PREVIEW_DIR");
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var camera = new GameObject("Picture camera").AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            camera.fieldOfView = 45f;
            Vector3 at = it.transform.position;
            camera.transform.position = at + Quaternion.Euler(0f, angle, 0f) * it.transform.forward * distance + Vector3.up * height;
            camera.transform.LookAt(at + Vector3.up * lookAt);
            place?.Invoke(camera.transform);
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            var canvas = Object.FindFirstObjectByType<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 0.3f;
            Time.timeScale = 0f;
            for (int i = 0; i < 3; i++) { Canvas.ForceUpdateCanvases(); camera.Render(); yield return null; }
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
