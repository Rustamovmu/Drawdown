using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>Somebody with another computer can let the game look how quick it is there, and send what it wrote down.</summary>
    public class CheckupTests
    {
        string folder;

        [SetUp]
        public void Before() => folder = Path.Combine(Application.temporaryCachePath, "checkup " + Guid.NewGuid());

        [UnityTearDown]
        public IEnumerator After()
        {
            foreach (var checkup in Object.FindObjectsByType<Checkup>(FindObjectsSortMode.None)) Object.DestroyImmediate(checkup.gameObject);
            Choices.UseDrawer("");
            Chapter.Wanted = Director.Wanted = false; // as everybody else expects it, see WithoutTheStory
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Scene town = SceneManager.GetActiveScene();
            if (town.name != "PellLake_Street") yield break;
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(town);
        }

        [Test]
        public void OnlyWhoAsksForItGetsIt()
        {
            Assert.IsNull(Checkup.FolderFrom(new[] { "Drawdown.exe" }));
            Assert.IsNull(Checkup.FolderFrom(new[] { "Drawdown.exe", "-screen-width", "1280" }));
            Assert.AreEqual("some where", Checkup.FolderFrom(new[] { "Drawdown.exe", "-checkup", "some where" }));
            string usual = Checkup.FolderFrom(new[] { "Drawdown.exe", "-checkup" });
            StringAssert.StartsWith(Application.persistentDataPath, usual);
            Assert.AreEqual(usual, Checkup.FolderFrom(new[] { "Drawdown.exe", "-checkup", "-logFile", "x" }), "another wish is not a folder");
        }

        [Test]
        public void ItAdvisesTheBestThatIsQuickEnoughEverywhere()
        {
            Assert.AreEqual(Choices.Quality.High, Checkup.Advice(9f, 12f, 20f));
            Assert.AreEqual(Choices.Quality.Medium, Checkup.Advice(9f, 24f, 45f));
            Assert.AreEqual(Choices.Quality.Low, Checkup.Advice(24f, 40f, 70f));
            Assert.AreEqual(Choices.Quality.Low, Checkup.Advice(90f, 140f, 170f), "less than that there is not");
        }

        /// <summary>From the first real phone came pictures with steps and sparkling lines that were not on its screen.</summary>
        [UnityTest]
        public IEnumerator ItsPicturesHaveTheSmoothEdgesOfTheScreen()
        {
            var pipe = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            int before = pipe.msaaSampleCount;
            float fine = pipe.renderScale;
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.farClipPlane = 10f;
            eye.transform.position = Vector3.up * 5000f; // nothing else is there
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.transform.SetPositionAndRotation(eye.transform.position + Vector3.forward * 3f, Quaternion.Euler(0f, 0f, 10f));
            var white = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            sheet.GetComponent<Renderer>().sharedMaterial = white;
            yield return null;
            int BetweenBlackAndWhite(int smooth)
            {
                pipe.msaaSampleCount = smooth;
                Texture2D seen = Checkup.See(eye);
                Color32[] dots = seen.GetPixels32();
                Object.DestroyImmediate(seen);
                Assert.Greater(dots.Count(d => d.r > 215), 1000, "the white sheet is not there");
                return dots.Count(d => d.r > 40 && d.r < 215);
            }
            try
            {
                pipe.renderScale = 1f;
                int hard = BetweenBlackAndWhite(1), smooth = BetweenBlackAndWhite(4);
                Assert.Less(hard, 20, "a hard edge has nothing between black and white");
                Assert.Greater(smooth, hard + 200, "the screen would show a smooth edge");
            }
            finally
            {
                pipe.msaaSampleCount = before;
                pipe.renderScale = fine;
                Object.DestroyImmediate(eye.gameObject);
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(white);
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ItGoesRoundTheTownAndWritesDownHowQuickItIs()
        {
            Chapter.Wanted = Director.Wanted = false;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), written = Path.Combine(folder, Checkup.Report);
            var checkup = Checkup.Begin(folder, 0.05f, Checkup.Places.Take(2).ToArray());
            LogAssert.Expect(LogType.Error, new Regex("^a shader is missing"));
            Debug.LogError("a shader is missing in " + home + "/some where\nand a second line");
            bool halfWay = false;
            // Pictures, not seconds: beside other work the editor can take half a minute to prepare a single one. The round took 410 on a quick computer, and a slow one needs fewer.
            for (int pictures = 0; !checkup.Finished && pictures < 2000; pictures++)
            {
                yield return null;
                if (halfWay || !File.Exists(written)) continue;
                string half = File.ReadAllText(written);
                halfWay = half.Contains(Checkup.Places[0].Name) && !half.Contains(Checkup.Places[1].Name);
            }
            Assert.IsTrue(checkup.Finished, "it never gets to the end");
            Assert.IsTrue(halfWay, "if the computer gives up on the way, nobody learns where");

            string report = File.ReadAllText(written);
            StringAssert.Contains("Problems   1", report);
            StringAssert.Contains("a shader is missing in", report);
            StringAssert.DoesNotContain("a second line", report);
            StringAssert.Contains(SystemInfo.graphicsDeviceName, report);
            StringAssert.Contains(SystemInfo.graphicsDeviceType.ToString(), report);
            foreach (var place in Checkup.Places.Take(2)) StringAssert.Contains(place.Name, report);
            StringAssert.IsMatch(@"(\d+\.\d\s+){3}", report);
            foreach (string who in new[] { Environment.UserName, Environment.MachineName, SystemInfo.deviceName, SystemInfo.deviceUniqueIdentifier })
                StringAssert.DoesNotContain(who, report, "nobody needs to know whose computer it is");
            Assert.AreEqual(6, Directory.GetFiles(folder, "*.jpg").Length, "one picture of each place on Low, Medium and High");
            Assert.AreEqual(1, QualitySettings.vSyncCount, "afterwards it draws faster than the screen");
            foreach (string what in new[] { "look", "sound", "brightness", "picture" })
                Assert.IsFalse(PlayerPrefs.HasKey("checkup " + what), "it leaves its own settings behind on somebody else's computer");
        }
    }
}
