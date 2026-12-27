using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The same evening on a phone. The computer pretends to be one, as it also does when the game is started with "-phone".</summary>
    public class PhoneInTheStreetTests : PlayedStory
    {
        [OneTimeSetUp]
        public void Pretend()
        {
            Phone.Pretends = true;
            Fingers.Forget();
        }

        [OneTimeTearDown]
        public void StopPretending()
        {
            Phone.Pretends = null;
            Fingers.Forget();
            Application.targetFrameRate = -1;
            Choices.Read(); // a computer again
        }

        static UniversalRenderPipelineAsset Pipe => (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        static string Level => QualitySettings.names[QualitySettings.GetQualityLevel()];

        [Test]
        public void ItCanBeAskedForWithAWord()
        {
            Assert.IsTrue(Phone.Said(new[] { "Drawdown", "-phone" }));
            Assert.IsFalse(Phone.Said(new[] { "Drawdown", "phone", "-checkup" }));
        }

        /// <summary>On a Galaxy S22 Ultra thirty a second keep the phone at 36 degrees. With sixty it has 43 after six minutes, and Android calls that severe.</summary>
        [UnityTest]
        public IEnumerator ItBeginsWithThePictureInTheMiddleAndThirtyASecond()
        {
            Assert.AreEqual("Phone Medium", Level);
            Assert.AreEqual(30, Application.targetFrameRate);
            yield return Choose("SETTINGS");
            Assert.AreEqual("PICTURE  MEDIUM", chapter.Menu.WordsOf(0));
            Assert.AreEqual("FRAME RATE  30", chapter.Menu.WordsOf(1));
            yield return Press(Key.D);
            Assert.AreEqual("Phone High", Level);
            Assert.AreEqual(30, Application.targetFrameRate, "a finer picture is already more work");
            yield return Press(Key.A);
            yield return Press(Key.A);
            Assert.AreEqual("Phone Low", Level);
            Assert.AreEqual(30, Application.targetFrameRate);
        }

        /// <summary>The small picture is made larger for the glass. Simply pulled larger it is soft. Doing it with care costs a phone a millisecond or two, and with thirty a second there is time for that.</summary>
        [UnityTest]
        public IEnumerator WithThirtyASecondThePictureIsMadeLargerWithCare()
        {
            Assert.AreEqual(UpscalingFilterSelection.FSR, Pipe.upscalingFilter);
            yield return Choose("SETTINGS");
            yield return Choose("FRAME RATE  30");
            yield return Press(Key.D);
            Assert.AreEqual(UpscalingFilterSelection.Linear, Pipe.upscalingFilter, "with sixty there is no time for it");
            yield return Press(Key.A);
            Assert.AreEqual(UpscalingFilterSelection.FSR, Pipe.upscalingFilter);
            Choices.Picture = Choices.Quality.Low;
            Assert.AreEqual(UpscalingFilterSelection.Linear, Pipe.upscalingFilter, "whoever needs Low has no time for it either");
        }

        /// <summary>A thumb feels every picture that comes sooner. Whoever wants that, and does not mind a warm phone, may have it.</summary>
        [UnityTest]
        public IEnumerator SixtyASecondAreThereForWhoeverAsksForThem()
        {
            yield return Choose("SETTINGS");
            yield return Choose("FRAME RATE  30");
            yield return Press(Key.D);
            CollectionAssert.Contains(Rows(), "FRAME RATE  60");
            Assert.AreEqual(60, Application.targetFrameRate);
            yield return Press(Key.D);
            Assert.AreEqual(60, Application.targetFrameRate, "more than the most");
            yield return Load();
            Assert.AreEqual(60, Application.targetFrameRate, "it has forgotten what the player wants");
            yield return Choose("SETTINGS");
            yield return Choose("FRAME RATE  60");
            yield return Press(Key.A);
            CollectionAssert.Contains(Rows(), "FRAME RATE  30");
            Assert.AreEqual(30, Application.targetFrameRate);
        }

        /// <summary>Whoever asks for sixty wants it smooth, so the picture gives way and not the pace.</summary>
        [UnityTest]
        public IEnumerator WhereSixtyAreTooManyThePictureGetsSimpler()
        {
            yield return Choose("SETTINGS");
            yield return Choose("FRAME RATE  30");
            yield return Press(Key.D);
            for (int i = 0; i < 1200; i++) chapter.Settings.Judge(i % 20 == 0 ? 1f / 30f : 1f / 60f);
            Assert.AreEqual(Choices.Quality.Medium, Choices.Picture, "one in twenty comes late, and nobody sees that");
            for (int i = 0; i < 300; i++) chapter.Settings.Judge(1f / 42f);
            Assert.AreEqual(Choices.Quality.Low, Choices.Picture);
            Assert.AreEqual(60, Application.targetFrameRate, "it knows better than the player");
        }

        /// <summary>Thirty pictures a second is what it aims at, so that is not slow.</summary>
        [UnityTest]
        public IEnumerator ThirtyASecondIsGoodEnoughTwentyIsNot()
        {
            for (int i = 0; i < 600; i++) chapter.Settings.Judge(1f / 30f);
            Assert.AreEqual(Choices.Quality.Medium, Choices.Picture);
            for (int i = 0; i < 400; i++) chapter.Settings.Judge(1f / 20f);
            Assert.AreEqual(Choices.Quality.Low, Choices.Picture);
            yield break;
        }

        [UnityTest]
        public IEnumerator NothingIsDrawnThatOnlyAComputerCanAfford()
        {
            yield return Begin();
            Assert.IsTrue(Shader.IsKeywordEnabled(Phone.Keyword));
            Assert.AreEqual(AntialiasingMode.None, Camera.main.GetUniversalAdditionalCameraData().antialiasing, "edges are smoothed twice");
            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (volume.profile.TryGet(out VolumetricFogVolumeComponent mist)) Assert.IsFalse(mist.IsActive());
            Object.FindFirstObjectByType<Lake>().Stand(Lake.Full);
            Put(new Vector3(5f, Land.Drawn(5f, 84f) + 0.1f, 84f), 0f);
            yield return Wait(1f);
            foreach (var camera in Camera.allCameras) Assert.IsFalse(Mirror.Is(camera), "the lake is looked at twice");
        }

        /// <summary>
        /// Where the two towns meet, a wall has to ask at every dot which of them it belongs to. A phone draws faster where nobody asks,
        /// so it is only done near that place, and everywhere while the other town is coming.
        /// </summary>
        [UnityTest]
        public IEnumerator OnlyWhereTheTownsMeetDoesAWallAskWhereItIs()
        {
            yield return Begin();
            Assert.IsTrue(Shader.IsKeywordEnabled(Crossing.Whole), "nothing shows yet, and still every wall asks");
            Vector3 thin = crossing.transform.position, far = thin + new Vector3(0f, 0.1f, -40f), near = thin + new Vector3(1f, 0.1f, -4f);
            crossing.Sleeping = false;
            Put(near, 0f);
            yield return Wait(3f);
            Assert.AreEqual(Crossing.RestingRadius, crossing.Front, 0.01f);
            Assert.IsFalse(Shader.IsKeywordEnabled(Crossing.Whole), "she stands before it, and nothing is cut");
            Put(far, 0f);
            yield return Wait(2f); // the camera comes after her
            Assert.IsTrue(Shader.IsKeywordEnabled(Crossing.Whole));

            Put(near, 0f);
            yield return Wait(2f); // the camera comes after her
            Assert.IsFalse(Shader.IsKeywordEnabled(Crossing.Whole));
            // On the title page the picture is not taken from where she is.
            foreach (var moves in Camera.main.GetComponents<Behaviour>().Where(b => b.GetType().Name == "CinemachineBrain")) moves.enabled = false;
            Camera.main.transform.position = far + Vector3.up;
            yield return null;
            Assert.IsTrue(Shader.IsKeywordEnabled(Crossing.Whole), "nobody looks at it from nearby");
            Camera.main.transform.position = near + Vector3.up;
            yield return null;
            Assert.IsFalse(Shader.IsKeywordEnabled(Crossing.Whole));
            var bell = Resources.FindObjectsOfTypeAll<SoundCue>().First(c => c.town == Town.LowTown);
            WorldSound.Make(new WorldSound(bell, 0, thin, 20f, fromTape: true));
            Camera.main.transform.position = far + Vector3.up;
            yield return Wait(0.2f);
            Assert.IsTrue(crossing.Underway);
            Assert.IsFalse(Shader.IsKeywordEnabled(Crossing.Whole), "both towns are drawn on top of each other");
            crossing.SnapTo(Town.LowTown);
            yield return Wait(0.2f);
            Assert.IsFalse(Shader.IsKeywordEnabled(Crossing.Whole));
            crossing.SnapTo(Town.PellLake);
            yield return Wait(0.2f);
            Assert.IsTrue(Shader.IsKeywordEnabled(Crossing.Whole));
        }

        /// <summary>Whatever a phone draws in a new way makes it stop for a moment. Better while the game opens than when she steps up to the thin place.</summary>
        [UnityTest]
        public IEnumerator BothWaysToDrawAWallAreUsedOnceWhileTheGameOpens()
        {
            yield return Load();
            Assert.IsFalse(Shader.IsKeywordEnabled(Crossing.Whole), "the way with the cut is new to the phone later on");
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsTrue(Shader.IsKeywordEnabled(Crossing.Whole));
        }

        /// <summary>What has not been put away would then stand in the middle of the other town.</summary>
        [UnityTest]
        public IEnumerator WhatBelongsToLowTownIsPutAwayAndNotOnlyCutAway([Values(false, true)] bool friday)
        {
            if (friday) yield return Continue((Story.Fact)(2 * (int)Story.Fact.HeardNell - 1)); // everything of the first two evenings
            else yield return Begin();
            yield return Wait(1f);
            int town = Shader.PropertyToID("_World");
            var there = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.sharedMaterials.Any(m => m != null && m.HasFloat(town) && m.GetFloat(town) == (float)Town.LowTown));
            CollectionAssert.IsEmpty(there.Select(r => r.transform.parent + "/" + r.name));
        }

        /// <summary>Leaves lie behind leaves behind leaves, and each of them has to be looked at. In the forest a picture on High took three times as long as in town.</summary>
        [UnityTest]
        public IEnumerator EvenOnHighFineTreesStandOnlyNearby()
        {
            Choices.Picture = Choices.Quality.High;
            yield return null;
            Assert.LessOrEqual(Forest.Nearness, 0.5f, "further than on a small computer");
            Assert.LessOrEqual(Forest.Thinnest, 0.6f);
            Assert.LessOrEqual(Pipe.msaaSampleCount, 2, "the edge of each leaf is looked at so many times");
        }

        /// <summary>More lamps than a phone can draw at once would go on and off as they please.</summary>
        [UnityTest]
        public IEnumerator OnlyAsManyLampsBurnAsAPhoneCanDraw()
        {
            yield return Begin();
            var lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.type != LightType.Directional).ToArray();
            int most = 0, all = 0;
            void Count(ScriptableRenderContext _, Camera camera)
            {
                if (camera != Camera.main) return;
                most = Mathf.Max(most, lamps.Count(l => l != null && l.isActiveAndEnabled && l.intensity > 0f));
            }
            RenderPipelineManager.beginCameraRendering += Count;
            try
            {
                foreach (float z in new[] { 2f, -60f, -120f })
                {
                    Put(new Vector3(0f, Land.Drawn(0f, z) + 0.1f, z), 180f);
                    yield return Wait(1f);
                    Camera eye = Camera.main;
                    eye.targetTexture = RenderTexture.GetTemporary(320, 144, 24);
                    eye.Render();
                    RenderTexture.ReleaseTemporary(eye.targetTexture);
                    eye.targetTexture = null;
                    all = Mathf.Max(all, lamps.Count(l => l.isActiveAndEnabled && l.intensity > 0f));
                }
            }
            finally { RenderPipelineManager.beginCameraRendering -= Count; }
            Assert.Greater(all, 40, "the story itself has put lamps out");
            Assert.That(most, Is.InRange(8, 30));
        }

        /// <summary>In the mist a lamp has a soft ring round it. A phone cannot work that out, so it is painted.</summary>
        [UnityTest]
        public IEnumerator LampsStillGlowInTheMist()
        {
            yield return Begin();
            var halos = Object.FindFirstObjectByType<Halos>();
            Assert.IsNotNull(halos);
            Put(new Vector3(0f, Land.Drawn(0f, 2f) + 0.1f, 2f), 0f);
            yield return Wait(0.5f);
            Assert.Greater(halos.Count, 5);
        }

        [UnityTest]
        public IEnumerator TheWaterKnowsHowDeepItIs()
        {
            yield return Begin();
            var lake = Object.FindFirstObjectByType<Lake>();
            var water = lake.GetComponentsInChildren<MeshFilter>().First(m => m.sharedMesh != null && m.sharedMesh.name == "The water").sharedMesh;
            var ground = new List<Vector2>();
            water.GetUVs(0, ground);
            Assert.AreEqual(water.vertexCount, ground.Count, "nothing says how high the ground is");
            Vector3[] points = water.vertices;
            for (int i = 0; i < points.Length; i += 97) Assert.AreEqual(Land.Drawn(points[i].x, points[i].z), ground[i].x, 0.01f);
            // Between two points it is guessed. Along the shore that must not be seen.
            float worst = 0f;
            for (int i = 0; i < points.Length - 1; i++)
            {
                if (points[i + 1].z != points[i].z || Mathf.Abs(ground[i].x - Land.WaterY) > 0.6f) continue;
                Vector3 between = (points[i] + points[i + 1]) / 2f;
                worst = Mathf.Max(worst, Mathf.Abs(Land.Drawn(between.x, between.z) - (ground[i].x + ground[i + 1].x) / 2f));
            }
            Assert.Less(worst, 0.35f);
        }

        /// <summary>A phone's game has no computer, and what the game promises about her voice has to be true there as well.</summary>
        [UnityTest]
        public IEnumerator ItSpeaksOfAPhone()
        {
            yield return Choose("SETTINGS");
            Assert.IsFalse(Rows().Any(r => r.StartsWith("PLAY WITH")), "a phone has nothing else to play with");
            yield return Choose("YOUR VOICE  OFF");
            string[] words = Object.FindObjectsByType<HandLettering>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(l => l.Words).ToArray();
            CollectionAssert.Contains(words, "IT STAYS ON THIS PHONE. IT IS NEVER SENT, AND NEVER WRITTEN DOWN.");
            Assert.IsEmpty(words.Where(w => w != null && w.Contains("COMPUTER")));
            StringAssert.DoesNotContain("COMPUTER", VoicePage.NotAllowed);
            StringAssert.Contains("PHONE", VoicePage.NotAllowed);
        }

        /// <summary>Android lays its own question over the game, and for so long the game stands still.</summary>
        [UnityTest]
        public IEnumerator WhileThePhoneItselfAsksThePageStaysWhereItIs()
        {
            var ear = new PretendEar { AnswersLater = true };
            chapter.Microphone.Voice.Listen(ear);
            yield return Choose("SETTINGS");
            yield return Choose("YOUR VOICE  OFF");
            yield return Choose("YES, LISTEN TO ME");
            Tell("OnApplicationFocus", false);
            Tell("OnApplicationPause", true);
            yield return null;
            CollectionAssert.AreEqual(new[] { "NO, LEAVE IT OFF", "YES, LISTEN TO ME" }, Rows(), "another list has come over the question");
            Assert.AreEqual(0, ear.Opens, "it listens before anybody has allowed it");
            ear.Answer(true);
            Tell("OnApplicationPause", false);
            Tell("OnApplicationFocus", true);
            yield return Wait(0.2f);
            Assert.IsTrue(chapter.Microphone.IsOpen && chapter.Microphone.Voice.On && ear.IsOpen);
            Assert.AreEqual("STOP LISTENING", Rows().Last());
            chapter.Microphone.Voice.TurnOff();
        }

        static void Tell(string what, bool how)
        {
            foreach (var part in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (part.GetType().Assembly == typeof(Chapter).Assembly) part.GetType().GetMethod(what, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(part, new object[] { how });
        }

        /// <summary>Far away they need not all be there. But what she can walk into, she has to see.</summary>
        [UnityTest]
        public IEnumerator NoTreeIsSolidButInvisible()
        {
            yield return Begin();
            var forest = Object.FindFirstObjectByType<Forest>();
            var at = new Vector2(-190f, -150f);
            Put(new Vector3(at.x, Land.Drawn(at.x, at.y) + 0.1f, at.y), 210f);
            yield return Wait(1f);
            var eye = Camera.main.transform.position;
            int near = 0;
            foreach (var tree in forest.AllTrees)
            {
                float away = Vector2.Distance(new Vector2(tree.At.x, tree.At.z), new Vector2(eye.x, eye.z));
                if (away > Forest.AllAsFarAs) continue;
                near++;
                Assert.IsTrue(forest.Stands(tree, away), "a tree " + away + " m away is not there");
            }
            Assert.Greater(near, 40);
            Assert.GreaterOrEqual(Forest.AllAsFarAs, 40f);
        }

        [UnityTest]
        public IEnumerator TheScreenStaysOnWhileShePlaysAndMaySleepWhileItIsPaused()
        {
            yield return Begin();
            yield return Wait(0.2f);
            Assert.IsTrue(Phone.StaysAwake);
            yield return Press(Key.Escape);
            Assert.IsTrue(chapter.Paused);
            yield return null;
            Assert.IsFalse(Phone.StaysAwake);
        }
    }
}
