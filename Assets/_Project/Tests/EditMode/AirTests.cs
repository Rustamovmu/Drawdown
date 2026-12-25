using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown.Tests
{
    /// <summary>Mist has to lie where mist would lie, and a lamp has to be seen through it.</summary>
    public class AirTests
    {
        Air air;
        Light[] lights;

        [OneTimeSetUp]
        public void Open()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/PellLake_Street.unity");
            air = Object.FindFirstObjectByType<Air>();
            lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        [Test]
        public void ItsMapKnowsHowHighTheGroundIs()
        {
            for (float x = -540f; x <= 540f; x += 135f)
                for (float z = -510f; z <= 570f; z += 135f)
                    Assert.AreEqual(Land.Drawn(x, z), air.At(x, z).r, 1.2f, $"at {x} {z}");
        }

        [TestCase(-20f, 160f, 0.6f, 1f, TestName = "OverTheLake")]
        [TestCase(-190f, -150f, 0.15f, 0.9f, TestName = "InTheForest")]
        [TestCase(0f, -110f, 0f, 0.12f, TestName = "NotOnMainStreet")]
        [TestCase(0f, 12f, 0f, 0.12f, TestName = "NotOnHerStreet")]
        public void MistLies(float x, float z, float least, float most)
        {
            Assert.That(air.At(x, z).g, Is.InRange(least, most));
        }

        [Test]
        public void TreesKeepTheSunOutOfTheForestOnly()
        {
            Assert.Greater(air.At(-190f, -150f).b, 0.4f);
            Assert.Less(air.At(0f, -110f).b, 0.1f);
            Assert.Less(air.At(-20f, 160f).b, 0.1f);
        }

        [Test]
        public void EveryBeamAndEveryLampOutsideIsSeenInTheAir()
        {
            var dark = lights.Where(l => l.type == LightType.Spot || l.name == "Lamp light" || l.name == "Gas light" || l.name == "Flame" || l.name == "Muzzle flash")
                .Where(l => !l.TryGetComponent(out VolumetricAdditionalLight beam) || beam.Scattering <= 0f).Select(l => l.name + " of " + l.transform.root.name).ToArray();
            Assert.IsEmpty(dark, string.Join(", ", dark));
            Assert.Greater(lights.Count(l => l.name == "Lamp light"), 10);
        }

        [Test]
        public void ThePictureHasItInIt()
        {
            var pipe = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            Assert.IsTrue(pipe.rendererDataList[0].rendererFeatures.Any(f => f is VolumetricFogRendererFeature && f.isActive));
            // The old bell tower, seen from the shore: with the mist the lakebed in front of it is brighter.
            Color with = Seen(new Vector3(5.5f, -3.4f, 84f), new Vector3(2f, -7f, 150f));
            air.gameObject.SetActive(false);
            Color without = Seen(new Vector3(5.5f, -3.4f, 84f), new Vector3(2f, -7f, 150f));
            air.gameObject.SetActive(true);
            Assert.Greater(with.grayscale, without.grayscale * 1.15f, "the lake looks the same without it");
        }

        static Color Seen(Vector3 from, Vector3 to)
        {
            var camera = new GameObject("Eye").AddComponent<Camera>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.transform.position = from;
            camera.transform.LookAt(to);
            camera.fieldOfView = 50f;
            var target = new RenderTexture(320, 180, 24);
            camera.targetTexture = target;
            for (int i = 0; i < 3; i++) camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(320, 180, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
            RenderTexture.active = null;
            Color sum = Color.clear;
            foreach (var pixel in picture.GetPixels(0, 20, 320, 60)) sum += pixel;
            camera.targetTexture = null;
            Object.DestroyImmediate(camera.gameObject);
            target.Release();
            return sum / (320f * 60f);
        }
    }
}
