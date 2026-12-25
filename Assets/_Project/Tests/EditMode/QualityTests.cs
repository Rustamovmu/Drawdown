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
            Assert.Less(low.mainLightShadowmapResolution, high.mainLightShadowmapResolution);
            bool Corners(UniversalRenderPipelineAsset pipe) => pipe.rendererDataList[0].rendererFeatures.Any(f => f.name == "ScreenSpaceAmbientOcclusion" && f.isActive);
            Assert.IsTrue(Corners(high) && Corners(medium));
            Assert.IsFalse(Corners(low));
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
