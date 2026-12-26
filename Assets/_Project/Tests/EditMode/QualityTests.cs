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
