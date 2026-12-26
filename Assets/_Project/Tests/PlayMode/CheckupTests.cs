using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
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

        [TearDown]
        public void After()
        {
            foreach (var checkup in Object.FindObjectsByType<Checkup>(FindObjectsSortMode.None)) Object.DestroyImmediate(checkup.gameObject);
            Choices.UseDrawer("");
            Chapter.Wanted = Director.Wanted = true;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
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
