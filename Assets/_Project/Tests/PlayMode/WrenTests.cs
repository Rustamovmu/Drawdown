using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Watches the person the player sees: does she look and move like one?</summary>
    public class WrenTests
    {
        const float Step = 1f / 60f;
        static readonly Vector3 Handle = new Vector3(0f, 0.039f, 0.137f); // middle of the recorder's carrying handle

        readonly List<GameObject> spawned = new List<GameObject>();
        PlayerMotor motor;
        Animator body;
        TapeRecorder recorder;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = Step;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            motor = Object.FindFirstObjectByType<PlayerMotor>();
            motor.GetComponent<PlayerInputReader>().enabled = false;
            recorder = Object.FindFirstObjectByType<TapeRecorder>();
            Object.FindFirstObjectByType<Dog>().enabled = false;
            body = motor.GetComponentInChildren<Animator>();
            Assert.IsNotNull(body, "the player has no animated body");
            Assert.IsTrue(body.isHuman, "the player's body is not a person");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            foreach (var go in spawned) if (go != null) Object.Destroy(go);
            spawned.Clear();
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        [UnityTest]
        public IEnumerator SheIsAPersonAndNotAStackOfShapes()
        {
            yield return Move(0.5f, Vector2.zero);
            var stand = motor.GetComponentsInChildren<MeshRenderer>().Where(r => r.GetComponentInParent<TapeRecorder>() == null);
            Assert.IsEmpty(stand.Select(r => r.name).ToArray(), "placeholder shapes left on the player");
            Assert.Greater(motor.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(s => Enumerable.Range(0, s.sharedMesh.subMeshCount).Sum(i => s.sharedMesh.GetIndexCount(i) / 3f)), 5000f);
            Assert.That(Height(HumanBodyBones.Head), Is.InRange(1.25f, 1.5f), "her head is not where a fifteen-year-old's is");
            Assert.That(Lower(), Is.InRange(-0.02f, 0.06f), "her shoes are not on the ground");
            Assert.Greater(Vector3.Dot(Facing(), motor.transform.forward), 0.7f, "she faces the wrong way");
            yield return Picture("25_wren", 28f, 3f, 1.05f, 0.8f);
            yield return Picture("26_wren_back", 205f, 2.8f, 1.35f, 0.9f);
            yield return Picture("27_wren_face", 18f, 0.85f, 1.45f, 1.42f);
        }

        [UnityTest]
        public IEnumerator HerFeetStayPutWhenTheyAreOnTheGround([ValueSource(nameof(Gaits))] Gait gait)
        {
            yield return Move(1.2f, Vector2.up, gait.Run, gait.Crouch);
            var slides = new List<float>();
            float travelled = 0f, lowest = float.MaxValue;
            var heights = new List<float>();
            Vector3 left = Toe(true), right = Toe(false), from = motor.transform.position;
            const int frames = 150;
            for (int i = 0; i < frames; i++)
            {
                yield return Move(Step, Vector2.up, gait.Run, gait.Crouch);
                Vector3 newLeft = Toe(true), newRight = Toe(false);
                bool onLeft = AboveGround(newLeft) < AboveGround(newRight);
                float height = AboveGround(onLeft ? newLeft : newRight);
                slides.Add(Flat(onLeft ? newLeft - left : newRight - right).magnitude / Step);
                heights.Add(height);
                lowest = Mathf.Min(lowest, height);
                (left, right) = (newLeft, newRight);
            }
            travelled = Flat(motor.transform.position - from).magnitude / (frames * Step);
            var planted = slides.Where((s, i) => heights[i] < lowest + 0.015f).OrderBy(s => s).ToArray();
            float slide = planted[planted.Length / 2];
            Debug.Log($"[wren] {gait}: {travelled:F2} m/s, planted foot slides {slide:F2} m/s in {planted.Length} of {frames} frames, lower toe {lowest:F3} to {heights.Max():F3} m up");
            Assert.AreEqual(gait.Speed, travelled, 0.1f);
            Assert.Greater(planted.Length, 12, "her feet hardly touch the ground");
            Assert.Less(slide, travelled * 0.22f, "her feet skate over the road");
        }

        public class Gait
        {
            public string Name;
            public bool Run, Crouch;
            public float Speed;
            public override string ToString() => Name;
        }

        static readonly Gait[] Gaits =
        {
            new Gait { Name = "Walking", Speed = 1.7f },
            new Gait { Name = "Running", Run = true, Speed = 5f },
            new Gait { Name = "Sneaking", Crouch = true, Speed = 1f },
        };

        [UnityTest]
        public IEnumerator WalkingAndRunningMoveHerLegs()
        {
            yield return Move(1f, Vector2.up);
            yield return Picture("28_wren_walking", 80f, 2.8f, 1.1f, 0.8f);
            float walk = 0f, run = 0f;
            for (int i = 0; i < 70; i++) { yield return Move(Step, Vector2.up); walk = Mathf.Max(walk, Stride()); }
            yield return Move(0.8f, Vector2.up, run: true);
            for (int i = 0; i < 60; i++) { yield return Move(Step, Vector2.up, run: true); run = Mathf.Max(run, Stride()); }
            yield return Picture("29_wren_running", 70f, 3f, 1.1f, 0.8f);
            Assert.That(walk, Is.InRange(0.45f, 0.95f), "not a walking stride");
            Assert.Greater(run, walk * 1.15f, "running should open her stride");
        }

        [UnityTest]
        public IEnumerator StandingStillShePlantsHerFeetAndBreathes()
        {
            yield return Move(1f, Vector2.zero);
            Vector3 left = Toe(true), right = Toe(false);
            float feet = 0f;
            var chest = new List<float>();
            for (int i = 0; i < 150; i++)
            {
                yield return Move(Step, Vector2.zero);
                feet = Mathf.Max(feet, Vector3.Distance(left, Toe(true)), Vector3.Distance(right, Toe(false)));
                chest.Add(Vector3.Distance(Bone(HumanBodyBones.LeftHand).position, motor.transform.position));
            }
            Assert.Less(feet, 0.03f, "her feet wander while she stands still");
            Assert.Greater(chest.Max() - chest.Min(), 0.001f, "she is as still as a statue");
        }

        [UnityTest]
        public IEnumerator CrouchingBringsHerHeadBelowTheCrouchingHeight()
        {
            yield return Move(0.5f, Vector2.zero);
            float standing = Height(HumanBodyBones.Head);
            yield return Move(1f, Vector2.zero, crouch: true);
            Assert.Greater(Vector3.Dot(Facing(), motor.transform.forward), 0.6f, "she crouches facing the wrong way");
            yield return Picture("30_wren_crouching", 40f, 2.6f, 1f, 0.6f);
            float room = motor.GetComponent<CharacterController>().height;
            const float crown = 0.2f; // from the head bone to the top of her hair
            Assert.Less(Height(HumanBodyBones.Head), standing - 0.3f);
            float tallest = 0f;
            for (int i = 0; i < 90; i++) { yield return Move(Step, Vector2.up, crouch: true); tallest = Mathf.Max(tallest, Height(HumanBodyBones.Head) + crown); }
            Debug.Log($"[wren] crouched she is at most {tallest:F2} m tall, the game allows {room:F2} m");
            Assert.Less(tallest, room + 0.02f, "her head would go through a low ceiling");
            yield return Picture("35_wren_sneaking", 75f, 2.6f, 0.9f, 0.55f);
            yield return Move(1f, Vector2.zero);
            Assert.AreEqual(standing, Height(HumanBodyBones.Head), 0.05f, "she did not stand up again");
        }

        [UnityTest]
        public IEnumerator CrouchingStillSheKeepsHerFrontShoeFlat()
        {
            yield return Move(1f, Vector2.zero);
            float flat = Pitch(true), other = Pitch(false), level = AboveGround(Toe(true));
            yield return Move(1.2f, Vector2.zero, crouch: true);
            yield return Picture("36_wren_crouch_side", 270f, 1.5f, 0.35f, 0.3f);
            Debug.Log($"[wren] shoes standing {flat:F0} and {other:F0}, crouched {Pitch(true):F0} and {Pitch(false):F0} degrees");
            Debug.Log($"[wren] toes standing {level:F3} m up, crouched {AboveGround(Toe(true)):F3} and {AboveGround(Toe(false)):F3} m");
            Assert.AreEqual(flat, Pitch(true), 10f, "her front heel is off the ground");
            Assert.AreEqual(level, AboveGround(Toe(true)), 0.012f, "her front shoe is not standing on the road");
            Assert.AreEqual(level, AboveGround(Toe(false)), 0.03f, "her back toes are not on the road");
        }

        [UnityTest]
        public IEnumerator OnAStepOneFootStandsHigherThanTheOther()
        {
            Vector3 at = motor.transform.position;
            var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(step);
            step.transform.localScale = new Vector3(2f, 0.4f, 2f);
            step.transform.position = new Vector3(at.x + 0.985f, at.y, at.z); // its edge runs between her feet
            Physics.SyncTransforms();
            Teleport(at + Vector3.up * 0.25f);
            yield return Move(1.2f, Vector2.zero);
            yield return Picture("31_wren_step", 20f, 2.2f, 0.7f, 0.4f);
            Assert.That(AboveGround(Toe(true)), Is.InRange(-0.03f, 0.07f), "her left foot hangs in the air");
            Assert.That(AboveGround(Toe(false)), Is.InRange(-0.03f, 0.07f), "her right foot is not on the step");
            Assert.Greater(Toe(false).y - Toe(true).y, 0.12f);
        }

        [UnityTest]
        public IEnumerator TheRecorderStaysInHerHand()
        {
            yield return Move(0.5f, Vector2.zero);
            float worst = 0f;
            for (int i = 0; i < 60; i++) { yield return Move(Step, Vector2.up); worst = Mathf.Max(worst, FromPalm()); }
            for (int i = 0; i < 60; i++) { yield return Move(Step, Vector2.up, run: true); worst = Mathf.Max(worst, FromPalm()); }
            yield return Move(0.6f, Vector2.zero);
            Assert.Less(worst, 0.045f, "the handle leaves her hand while she moves");
            Assert.That(recorder.transform.position.y - motor.transform.position.y, Is.InRange(0.5f, 0.95f), "it should hang at her side");

            recorder.StartRecording();
            yield return Move(1f, Vector2.zero);
            yield return Picture("32_wren_recording", 35f, 2.2f, 1.3f, 1f);
            yield return Picture("33_wren_recording_back", 195f, 2.6f, 1.5f, 1f);
            Assert.Less(FromPalm(), 0.045f, "the handle leaves her hand while she records");
            Vector3 handle = recorder.transform.TransformPoint(Handle);
            Assert.Greater(handle.y - motor.transform.position.y, 0.95f, "she should hold it up to record");
            Assert.Greater(Vector3.Dot(handle - motor.transform.position, motor.transform.forward), 0.2f, "she should hold it out in front");
        }

        [UnityTest]
        public IEnumerator HerHandIsFreeOnceTheRecorderIsPutDown()
        {
            yield return Move(0.5f, Vector2.zero);
            motor.GetComponent<RecorderCarrier>().PutDownOrPickUp();
            Vector3 spot = recorder.transform.position;
            float swing = 0f;
            yield return Move(1f, new Vector2(0f, -1f));
            for (int i = 0; i < 70; i++)
            {
                yield return Move(Step, new Vector2(0f, -1f));
                Vector3 hand = motor.transform.InverseTransformPoint(Bone(HumanBodyBones.RightHand).position);
                swing = Mathf.Max(swing, hand.z);
            }
            Assert.AreEqual(spot, recorder.transform.position);
            Assert.Greater(swing, 0.12f, "her empty hand should swing as she walks");
        }

        [UnityTest]
        public IEnumerator HerPonytailSwingsWhenSheSetsOff()
        {
            yield return Move(1f, Vector2.zero);
            Transform tip = motor.GetComponentsInChildren<Transform>().First(t => t.name == "Ponytail4");
            Transform head = Bone(HumanBodyBones.Head);
            Vector3 rest = head.InverseTransformPoint(tip.position);
            float swing = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return Move(Step, Vector2.up, run: true);
                swing = Mathf.Max(swing, head.TransformVector(head.InverseTransformPoint(tip.position) - rest).magnitude);
            }
            Assert.That(swing, Is.InRange(0.015f, 0.15f), "her hair should swing, and stay on her head");
        }

        [UnityTest]
        public IEnumerator SheTurnsHerHeadTowardsASound()
        {
            yield return Move(1f, Vector2.zero);
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            WorldSound.Make(new WorldSound(cue, 0, motor.transform.position + motor.transform.right * 4f + motor.transform.forward * 2f, 30f));
            Assert.Less(Vector3.Dot(Facing(), motor.transform.right), 0.2f, "she was looking that way already");
            yield return Move(0.8f, Vector2.zero);
            Assert.Greater(Vector3.Dot(Facing(), motor.transform.right), 0.4f, "she ignored a sound on her right");
            yield return Picture("34_wren_listening", 20f, 1.7f, 1.4f, 1.2f);
            Object.Destroy(cue);
        }

        [UnityTest]
        public IEnumerator SheBlinks()
        {
            var face = motor.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.sharedMesh.blendShapeCount > 0);
            int lid = Enumerable.Range(0, face.sharedMesh.blendShapeCount).First(i => face.sharedMesh.GetBlendShapeName(i).EndsWith("BlinkLeft"));
            float most = 0f;
            for (int i = 0; i < 9 * 60; i++) { yield return Move(Step, Vector2.zero); most = Mathf.Max(most, face.GetBlendShapeWeight(lid)); }
            Assert.Greater(most, 80f);
            yield return Move(0.4f, Vector2.zero);
        }

        // ---- looking at her ----

        Transform Bone(HumanBodyBones bone) => body.GetBoneTransform(bone);
        float Height(HumanBodyBones bone) => Bone(bone).position.y - motor.transform.position.y;
        Vector3 Toe(bool left) => Bone(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position;
        float Lower() => Mathf.Min(AboveGround(Toe(true)), AboveGround(Toe(false)));
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        float Stride() => Mathf.Abs(Vector3.Dot(Toe(true) - Toe(false), motor.transform.forward));

        /// <summary>How steeply a shoe points down, in degrees, from ankle to toes.</summary>
        float Pitch(bool left)
        {
            Vector3 along = Toe(left) - Bone(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
            return Mathf.Atan2(-along.y, Flat(along).magnitude) * Mathf.Rad2Deg;
        }

        /// <summary>Where her face points: square to the line between her eyes.</summary>
        Vector3 Facing()
        {
            var parts = body.GetComponentsInChildren<Transform>();
            Vector3 across = parts.First(t => t.name.EndsWith(" REye")).position - parts.First(t => t.name.EndsWith(" LEye")).position;
            return Vector3.Cross(across, Vector3.up).normalized;
        }

        float AboveGround(Vector3 point)
        {
            var hits = Physics.RaycastAll(point + Vector3.up * 0.45f, Vector3.down, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float ground = hits.Where(h => !h.collider.transform.IsChildOf(motor.transform)).Select(h => h.point.y).DefaultIfEmpty(-99f).Max();
            return point.y - ground;
        }

        float FromPalm()
        {
            Vector3 wrist = Bone(HumanBodyBones.RightHand).position;
            Vector3 knuckles = (Bone(HumanBodyBones.RightIndexProximal).position + Bone(HumanBodyBones.RightLittleProximal).position) / 2f;
            Vector3 handle = recorder.transform.TransformPoint(Handle);
            // The handle lies under her knuckles, so it is one palm's depth away from them.
            return Mathf.Max(0f, Vector3.Distance(handle, Vector3.Lerp(wrist, knuckles, 0.85f)) - 0.03f);
        }

        IEnumerator Move(float seconds, Vector2 move, bool run = false, bool crouch = false)
        {
            for (int i = 0, n = Mathf.Max(1, Mathf.RoundToInt(seconds / Step)); i < n; i++)
            {
                motor.Tick(move, run, crouch, 0f, Step);
                yield return null;
            }
        }

        void Teleport(Vector3 position)
        {
            var controller = motor.GetComponent<CharacterController>();
            controller.enabled = false;
            motor.transform.position = position;
            motor.Rest();
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>Saves a photograph of her when DRAWDOWN_PREVIEW_DIR is set. The angle is measured round from her face.</summary>
        IEnumerator Picture(string name, float angle, float distance, float height, float lookAt)
        {
            string folder = Environment.GetEnvironmentVariable("DRAWDOWN_PREVIEW_DIR");
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var camera = new GameObject("Picture camera").AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            camera.fieldOfView = 40f;
            Vector3 at = motor.transform.position;
            camera.transform.position = at + Quaternion.Euler(0f, angle, 0f) * motor.transform.forward * distance + Vector3.up * height;
            camera.transform.LookAt(at + Vector3.up * lookAt);
            var target = new RenderTexture(1200, 900, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            Time.timeScale = 0f;
            for (int i = 0; i < 3; i++) { camera.Render(); yield return null; }
            Time.timeScale = 1f;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = null;
            Object.Destroy(camera.gameObject);
        }
    }
}
