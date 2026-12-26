using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Drawdown.Tests
{
    /// <summary>Low, Medium and High are the same game: less sharp, but the same mist and the same shadows of the sun.</summary>
    public class QualityTests
    {
        static UniversalRenderPipelineAsset Of(string name)
        {
            int level = System.Array.IndexOf(QualitySettings.names, name);
            Assert.GreaterOrEqual(level, 0, "there is no " + name);
            return (UniversalRenderPipelineAsset)QualitySettings.GetRenderPipelineAssetAt(level);
        }

        [TestCase("Low")]
        [TestCase("Medium")]
        [TestCase("High")]
        public void HasTheMistAndTheSun(string name)
        {
            var pipe = Of(name);
            Assert.IsTrue(pipe.rendererDataList[0].rendererFeatures.Any(f => f is VolumetricFogRendererFeature && f.isActive));
            Assert.IsTrue(pipe.supportsMainLightShadows && pipe.supportsCameraDepthTexture && pipe.supportsHDR);
            Assert.AreEqual(50f, pipe.shadowDistance, 0.01f, "the mist counts on it");
        }

        [TestCase("Low")]
        [TestCase("Medium")]
        [TestCase("High")]
        public void HasAPlainRendererForTheMirrorInTheLake(string name)
        {
            var pipe = Of(name);
            Assert.AreEqual(2, pipe.rendererDataList.Length);
            Assert.IsFalse(pipe.rendererDataList[1].rendererFeatures.Any(f => f != null && f.isActive), "mist or dark corners would be drawn twice");
        }

        /// <summary>A phone of the middle class is fifteen to twenty times slower than the computer this is made on. All that costs a whole screen of work is left out.</summary>
        [TestCase("Phone Low")]
        [TestCase("Phone Medium")]
        [TestCase("Phone High")]
        public void APhoneIsSparedWhatCostsAWholeScreenOfWork(string name)
        {
            var pipe = Of(name);
            Assert.AreEqual(1, pipe.rendererDataList.Length, "there is no second look at the lake");
            Assert.IsFalse(pipe.rendererDataList[0].rendererFeatures.Any(f => f != null && f.isActive), "mist or dark corners");
            Assert.IsFalse(pipe.supportsCameraDepthTexture, "a second drawing of everything, only for how far away it is");
            Assert.IsFalse(pipe.supportsCameraOpaqueTexture);
            Assert.IsFalse(pipe.supportsAdditionalLightShadows);
            Assert.IsTrue(pipe.supportsMainLightShadows, "without the shadows of the sun nothing stands on the ground");
            Assert.AreEqual(1, pipe.shadowCascadeCount);
            Assert.That(pipe.shadowDistance, Is.InRange(20f, 40f));
            Assert.LessOrEqual(pipe.mainLightShadowmapResolution, 1024);
        }

        [Test]
        public void OnAPhoneToEachIsLessWorkThanTheNext()
        {
            UniversalRenderPipelineAsset low = Of("Phone Low"), medium = Of("Phone Medium"), high = Of("Phone High");
            Assert.Less(low.renderScale, medium.renderScale);
            Assert.Less(medium.renderScale, high.renderScale);
            Assert.LessOrEqual(low.msaaSampleCount, medium.msaaSampleCount);
            Assert.LessOrEqual(medium.msaaSampleCount, high.msaaSampleCount);
            Assert.Less(low.mainLightShadowmapResolution, high.mainLightShadowmapResolution);
        }

        /// <summary>Further down the street a phone leaves out what is narrower than a few lines of its screen, and Low more than High. The models are made for three at most. A computer draws everything.</summary>
        [Test]
        public void OnlyAPhoneLeavesOutWhatIsNarrowerThanAFewLines()
        {
            var levels = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]).FindProperty("m_QualitySettings");
            var lines = Enumerable.Range(0, levels.arraySize).Select(i => levels.GetArrayElementAtIndex(i)).ToDictionary(l => l.FindPropertyRelative("name").stringValue, l => l.FindPropertyRelative("meshLodThreshold").floatValue);
            foreach (string name in new[] { "Low", "Medium", "High" }) Assert.AreEqual(1f, lines[name], name);
            Phone.Pretends = true;
            try
            {
                foreach (Choices.Quality picture in System.Enum.GetValues(typeof(Choices.Quality))) Assert.AreEqual(Choices.Rough(picture, 1080), lines["Phone " + picture], 0.01f, picture.ToString());
            }
            finally
            {
                Phone.Pretends = null;
            }
        }

        /// <summary>Unity counts the lines of the screen. What counts is how many are really drawn: on a fine screen a dot of the picture is several dots of the screen.</summary>
        [Test]
        public void APhoneCountsTheDotsThatAreReallyDrawn()
        {
            Phone.Pretends = true;
            try
            {
                foreach (int lines in new[] { 720, 1080, 1440 })
                {
                    float Dots(Choices.Quality picture) => Choices.Rough(picture, lines) * Choices.Share(picture, lines);
                    Assert.AreEqual(1.5f, Dots(Choices.Quality.High), 0.01f, $"High, {lines} lines");
                    Assert.AreEqual(2f, Dots(Choices.Quality.Medium), 0.01f, $"Medium, {lines} lines");
                    Assert.AreEqual(2f, Dots(Choices.Quality.Low), 0.01f, $"Low, {lines} lines");
                    foreach (Choices.Quality picture in System.Enum.GetValues(typeof(Choices.Quality)))
                        Assert.LessOrEqual(Choices.Rough(picture, lines) / lines, EditorTools.LighterModels.MostLines / 720f, "the houses aren't made for more");
                }
                Phone.Pretends = false;
                Assert.AreEqual(1f, Choices.Rough(Choices.Quality.Low, 1080), "a computer draws everything");
            }
            finally
            {
                Phone.Pretends = null;
            }
        }

        /// <summary>What a phone never shows would only make the file larger, and the other way round.</summary>
        [Test]
        public void APhoneCarriesOnlyItsOwnThreeAndEverybodyBeginsWithTheRightOne()
        {
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                string name = QualitySettings.names[i];
                bool phone = name.StartsWith("Phone ");
                Assert.AreEqual(phone, QualitySettings.IsPlatformIncluded("Android", i), name + " on Android");
                Assert.AreEqual(phone, QualitySettings.IsPlatformIncluded("iPhone", i), name + " on an iPhone");
                Assert.IsTrue(QualitySettings.IsPlatformIncluded("Standalone", i), name + ": on a computer one can try them all");
            }
            Assert.AreEqual(6, QualitySettings.names.Length);
            var file = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]).FindProperty("m_PerPlatformDefaultQuality");
            var first = Enumerable.Range(0, file.arraySize).Select(i => file.GetArrayElementAtIndex(i)).ToDictionary(p => p.FindPropertyRelative("first").stringValue, p => QualitySettings.names[p.FindPropertyRelative("second").intValue]);
            Assert.AreEqual("Phone Medium", first["Android"]);
            Assert.AreEqual("Phone Medium", first["iPhone"]);
            Assert.AreEqual("High", first["Standalone"]);
        }

        [Test]
        public void AFinerScreenIsNotMoreWorkForAPhone()
        {
            Phone.Pretends = true;
            try
            {
                foreach (int lines in new[] { 720, 1080, 1440, 1600 })
                {
                    float low = Choices.Share(Choices.Quality.Low, lines) * lines, medium = Choices.Share(Choices.Quality.Medium, lines) * lines, high = Choices.Share(Choices.Quality.High, lines) * lines;
                    Assert.Less(low, medium, lines + " lines");
                    Assert.Less(medium, high, lines + " lines");
                    Assert.LessOrEqual(high, 1081f, lines + " lines");
                }
                Assert.AreEqual(540f, Choices.Share(Choices.Quality.Low, 1080) * 1080f, 1f);
                Assert.AreEqual(720f, Choices.Share(Choices.Quality.Medium, 1080) * 1080f, 1f);
            }
            finally { Phone.Pretends = null; }
        }

        [Test]
        public void EachIsLessWorkThanTheNext()
        {
            UniversalRenderPipelineAsset low = Of("Low"), medium = Of("Medium"), high = Of("High");
            Assert.Less(low.renderScale, medium.renderScale);
            Assert.Less(medium.renderScale, high.renderScale);
            Assert.Less(medium.msaaSampleCount, high.msaaSampleCount);
            Assert.Less(low.msaaSampleCount, medium.msaaSampleCount);
            Assert.Less(low.mainLightShadowmapResolution, high.mainLightShadowmapResolution);
            bool Corners(UniversalRenderPipelineAsset pipe) => pipe.rendererDataList[0].rendererFeatures.Any(f => f.name == "ScreenSpaceAmbientOcclusion" && f.isActive);
            Assert.IsTrue(Corners(high) && Corners(medium));
            Assert.IsFalse(Corners(low));
        }

        /// <summary>Half as wide and half as high is a quarter of the memory.</summary>
        [Test]
        public void OnlyLowHasSmallerPicturesOnThings()
        {
            int was = QualitySettings.GetQualityLevel();
            foreach (var (name, smaller) in new[] { ("Low", 1), ("Medium", 0), ("High", 0) })
            {
                QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, name), false);
                Assert.AreEqual(smaller, QualitySettings.globalTextureMipmapLimit, name);
            }
            QualitySettings.SetQualityLevel(was, false);
        }

        /// <summary>A small computer with a very fine screen would otherwise have four times the work.</summary>
        [Test]
        public void AFinerScreenIsNotMoreWorkOnLowAndMedium()
        {
            foreach (int lines in new[] { 720, 768, 1080, 1440, 2160 })
            {
                float low = Choices.Share(Choices.Quality.Low, lines), medium = Choices.Share(Choices.Quality.Medium, lines);
                Assert.Less(low, medium, lines + " lines");
                Assert.Less(medium, 1f);
                Assert.AreEqual(1f, Choices.Share(Choices.Quality.High, lines), "on High, every dot of the screen is drawn");
                Assert.That(low * lines, Is.InRange(480f, 870f), "too coarse or too much on Low with " + lines);
            }
            Assert.AreEqual(540f, Choices.Share(Choices.Quality.Low, 1080) * 1080f, 1f);
            foreach (var picture in new[] { Choices.Quality.Low, Choices.Quality.Medium })
                Assert.AreEqual(Choices.Finest(picture), Of(picture.ToString()).renderScale, 0.001f);
        }

        [Test]
        public void ItBeginsWithTheBestAndNeverDrawsFasterThanTheScreen()
        {
            Assert.AreEqual("High", QualitySettings.names[QualitySettings.GetQualityLevel()]);
            int was = QualitySettings.GetQualityLevel();
            foreach (string name in new[] { "Low", "Medium", "High" })
            {
                QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, name), false);
                Assert.AreEqual(1, QualitySettings.vSyncCount, name);
            }
            QualitySettings.SetQualityLevel(was, false);
        }
    }
}
