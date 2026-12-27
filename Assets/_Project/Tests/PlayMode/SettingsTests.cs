using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>The page with the settings: everything on it has to change something, and has to be kept.</summary>
    public class SettingsTests : PlayedStory
    {
        [UnityTest]
        public IEnumerator TheTitleLeadsThereAndBack()
        {
            yield return Choose("SETTINGS");
            CollectionAssert.AreEqual(new[] { "PICTURE  HIGH", "BRIGHTNESS  5", "LOOK AROUND  5", "WRITING  NORMAL", "SOUND  10", "PLAY WITH  KEYS", "YOUR VOICE  OFF", "GO BACK" }, Rows());
            yield return Choose("GO BACK");
            Assert.AreEqual("START", chapter.Menu.WordsOf(0));
            Assert.AreEqual("SETTINGS", chapter.Menu.WordsOf(chapter.Menu.Selected), "one has to look for the place again");
        }

        /// <summary>A mouse needs no help with aiming, so nobody who plays with keys is asked.</summary>
        [UnityTest]
        public IEnumerator WhoeverPlaysWithFingersCanAimAlone()
        {
            yield return Choose("SETTINGS");
            Assert.IsFalse(Rows().Any(r => r.StartsWith("AIM")), "with keys there is no such thing");
            yield return Choose("GO BACK");
            Choices.WithFingers = true;
            yield return Choose("SETTINGS");
            Assert.IsTrue(AimHelp.Wanted, "it helps until somebody says no");
            Assert.IsTrue(Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).Any(l => l.Words == "GO BACK"), "the list is longer than the page");
            yield return Choose("AIM HELP  ON");
            yield return Press(Key.A);
            Assert.IsFalse(AimHelp.Wanted);
            Assert.IsTrue(Rows().Contains("AIM HELP  OFF"));
            Choices.Read();
            Assert.IsFalse(AimHelp.Wanted, "the next time it helps again");
            Choices.HelpWithAim = true;
            Assert.IsTrue(AimHelp.Wanted);
        }

        [UnityTest]
        public IEnumerator WhoeverPlaysWithFingersCanHaveTheViewForThemselves()
        {
            yield return Choose("SETTINGS");
            Assert.IsFalse(Rows().Any(r => r.StartsWith("VIEW")), "with a mouse it is always like that");
            yield return Choose("GO BACK");
            Choices.WithFingers = true;
            yield return Choose("SETTINGS");
            Assert.IsTrue(ViewFollows.Wanted);
            yield return Choose("VIEW FOLLOWS  ON");
            yield return Press(Key.A);
            Assert.IsFalse(ViewFollows.Wanted);
            Choices.Read();
            Assert.IsFalse(ViewFollows.Wanted, "the next time it follows again");
            Choices.ViewFollowsHer = true;
            Assert.IsTrue(ViewFollows.Wanted);
        }

        [UnityTest]
        public IEnumerator TheGunGoesOffByItselfOnlyForWhoeverAsksForIt()
        {
            Choices.WithFingers = true;
            yield return Choose("SETTINGS");
            Assert.IsFalse(Choices.ShootsAlone);
            yield return Choose("AUTO SHOOT  OFF");
            yield return Press(Key.D);
            Assert.IsTrue(Choices.ShootsAlone);
            Choices.Read();
            Assert.IsTrue(Choices.ShootsAlone, "the next time one has to ask again");
            CollectionAssert.Contains(Rows(), "GO BACK", "the list is longer than the page");
            Choices.ShootsAlone = false;
        }

        [UnityTest]
        public IEnumerator SoDoesThePauseAndTimeStandsStillAllTheWhile()
        {
            yield return Begin();
            yield return Press(Key.Escape);
            CollectionAssert.AreEqual(new[] { "GO ON", "RESTART", "HOME", "SETTINGS", "LEAVE THE GAME" }, Rows());
            yield return Choose("SETTINGS");
            Assert.AreEqual(0f, Time.timeScale);
            yield return Choose("YOUR VOICE  OFF");
            Assert.IsTrue(chapter.Microphone.IsOpen);
            yield return Press(Key.Escape);
            Assert.IsFalse(chapter.Microphone.IsOpen);
            Assert.AreEqual("BRIGHTNESS  5", chapter.Menu.WordsOf(1), "the page about her voice does not lead back to the settings");
            yield return Press(Key.Escape);
            CollectionAssert.Contains(Rows(), "HOME", "Escape does not lead back to the first list");
            Assert.IsTrue(chapter.Paused);
            yield return Press(Key.Escape);
            Assert.IsFalse(chapter.Paused);
        }

        [UnityTest]
        public IEnumerator ALowerPictureIsLessWork()
        {
            yield return Choose("SETTINGS");
            float scale = Pipe.renderScale;
            int air = Fog().maxSteps.value;
            yield return Press(Key.A);
            Assert.AreEqual("PICTURE  MEDIUM", chapter.Menu.WordsOf(0));
            Assert.AreEqual("Medium", QualitySettings.names[QualitySettings.GetQualityLevel()]);
            Assert.Less(Pipe.renderScale, scale);
            Assert.Less(Fog().maxSteps.value, air);
            scale = Pipe.renderScale;
            float near = Forest.Nearness;
            Assert.Less(near, 1f);
            yield return Press(Key.A);
            Assert.Less(Forest.Nearness, near, "every tree is as fine as before");
            Assert.AreEqual("PICTURE  LOW", chapter.Menu.WordsOf(0));
            Assert.Less(Pipe.renderScale, scale);
            Assert.IsTrue(Fog().IsActive(), "the mist is part of the place, also in the simplest picture");
            yield return Press(Key.A);
            Assert.AreEqual("PICTURE  LOW", chapter.Menu.WordsOf(0), "less than the least has become the most");
            yield return Press(Key.D);
            yield return Press(Key.D);
            Assert.AreEqual("PICTURE  HIGH", chapter.Menu.WordsOf(0));
            Assert.AreEqual(1f, Pipe.renderScale);
        }

        [UnityTest]
        public IEnumerator BrightnessLiftsWhatIsDark()
        {
            yield return Choose("SETTINGS");
            yield return Press(Key.S);
            float as_it_was = Lift();
            for (int i = 0; i < 3; i++) yield return Press(Key.D);
            Assert.AreEqual("BRIGHTNESS  8", chapter.Menu.WordsOf(1));
            Assert.Greater(Lift(), as_it_was + 0.1f);
            for (int i = 0; i < 6; i++) yield return Press(Key.A);
            Assert.AreEqual("BRIGHTNESS  2", chapter.Menu.WordsOf(1));
            Assert.Less(Lift(), as_it_was - 0.1f);
        }

        [UnityTest]
        public IEnumerator TheyAreStillThereTheNextEvening()
        {
            yield return Choose("SETTINGS");
            yield return Press(Key.A);
            for (int row = 1; row < 5; row++)
            {
                yield return Press(Key.S);
                yield return Press(row == 3 ? Key.D : Key.A); // all of them less, only the writing larger
            }
            Assert.IsTrue(Choices.Large);
            Assert.AreEqual(0.81f, AudioListener.volume, 0.001f);
            Assert.AreEqual(0.8f, PlayerInputReader.LookSpeed, 0.001f);
            string[] before = Rows();
            AudioListener.volume = PlayerInputReader.LookSpeed = 1f;
            QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, "High"));
            yield return Load();
            yield return Choose("SETTINGS");
            CollectionAssert.AreEqual(before, Rows());
            Assert.AreEqual(0.81f, AudioListener.volume, 0.001f);
            Assert.AreEqual(0.8f, PlayerInputReader.LookSpeed, 0.001f);
            Assert.AreEqual("Medium", QualitySettings.names[QualitySettings.GetQualityLevel()]);
            Assert.Less(Lift(), -0.03f);
            Assert.IsTrue(Choices.Large, "small letters again");
        }

        [UnityTest]
        public IEnumerator AComputerThatCannotKeepUpGetsASimplerPictureUnlessThePlayerHasChosen()
        {
            var page = chapter.Settings;
            for (int i = 0; i < 200; i++) page.Judge(1f / 60f);
            Assert.AreEqual(Choices.Quality.High, Choices.Picture);
            for (int i = 0; i < 100; i++) page.Judge(1f / 20f);
            Assert.AreEqual(Choices.Quality.Medium, Choices.Picture, "one step at a time");
            for (int i = 0; i < 400; i++) page.Judge(1f / 20f);
            Assert.AreEqual(Choices.Quality.Low, Choices.Picture);

            yield return Choose("SETTINGS");
            yield return Press(Key.D);
            yield return Press(Key.D);
            for (int i = 0; i < 400; i++) page.Judge(1f / 20f);
            Assert.AreEqual(Choices.Quality.High, Choices.Picture, "it knows better than the player");
        }

        [UnityTest]
        public IEnumerator LoadingAPlaceIsNotSlowness()
        {
            for (int i = 0; i < 40; i++)
            {
                chapter.Settings.Judge(3f);
                for (int k = 0; k < 10; k++) chapter.Settings.Judge(1f / 60f);
            }
            Assert.AreEqual(Choices.Quality.High, Choices.Picture);
            yield break;
        }

        static UniversalRenderPipelineAsset Pipe => (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        static VolumetricFogVolumeComponent Fog() => Part<VolumetricFogVolumeComponent>();
        static float Lift() => Part<LiftGammaGain>().gamma.value.w;

        static T Part<T>() where T : VolumeComponent
        {
            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (volume.profile.TryGet(out T part)) return part;
            Assert.Fail("no volume has a " + typeof(T).Name);
            return null;
        }
    }
}
