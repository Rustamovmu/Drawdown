using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown.Tests
{
    /// <summary>
    /// A phone counts light with short numbers. The largest of them is 65504. What comes after that is "infinite", and one infinite dot is enough:
    /// the glow adds up dots and spreads it over half the picture. A computer counts with long numbers and never shows it, so here the numbers themselves are looked at.
    /// </summary>
    public class PhoneNumbersTests
    {
        const float Largest = 65504f, AddedUp = 8f; // so many dots the glow adds up before it divides
        const float Headlamp = 260f;                // the strongest lamp in the valley
        const float Chrome = 1f / 15f;
        static readonly Vector3 Far = new Vector3(3000f, 500f, 3000f);
        static readonly string[] Numbers = { "_ThinPlace", "_ThinEdge", "_WrenAt" };

        GameObject stage;
        Light lamp;
        Camera eye;
        RenderTexture seen;
        Material paint;
        (AmbientMode mode, Color light, bool fog, SphericalHarmonicsL2 probe) before;
        Vector4[] numbers;
        Light[] others;

        [SetUp]
        public void Build()
        {
            before = (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.fog, RenderSettings.ambientProbe);
            numbers = Numbers.Select(Shader.GetGlobalVector).ToArray();
            others = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled).ToArray();
            foreach (Light other in others) other.enabled = false;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientProbe = new SphericalHarmonicsL2();
            Shader.EnableKeyword("DRAWDOWN_PHONE");
            stage = new GameObject("Stage");
            stage.transform.SetPositionAndRotation(Far, Quaternion.Euler(90f, 0f, 0f)); // it lies on its back, and one looks down on it
            eye = new GameObject("Eye").AddComponent<Camera>();
            eye.transform.SetParent(stage.transform, false);
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.fieldOfView = 40f;
            eye.nearClipPlane = 0.01f;
            eye.enabled = false;
            eye.GetUniversalAdditionalCameraData().SetRenderer(1); // the plain one, without the mist
            seen = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGBFloat);
            eye.targetTexture = seen;
            lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 44f;
            lamp.transform.SetParent(stage.transform, false);
        }

        [TearDown]
        public void Clear()
        {
            Shader.DisableKeyword("DRAWDOWN_PHONE");
            (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.fog, RenderSettings.ambientProbe) = before;
            for (int i = 0; i < Numbers.Length; i++) Shader.SetGlobalVector(Numbers[i], numbers[i]);
            foreach (Light other in others) if (other != null) other.enabled = true;
            Object.DestroyImmediate(stage);
            Object.DestroyImmediate(seen);
            Object.DestroyImmediate(paint);
        }

        /// <summary>A piece of something, with a lamp so many metres above it: how bright its brightest dot is.</summary>
        float Brightest(string shader, float strength, float metres)
        {
            bool drop = shader == "HangingRain", lake = shader == "Lake";
            float half = drop ? 0.01f : 2f;
            Quaternion turned = drop ? stage.transform.rotation : Quaternion.identity; // a drop does not turn with the thing it belongs to
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-half, -half), new Vector3(-half, half), new Vector3(half, half), new Vector3(half, -half) }.Select(v => turned * v).ToArray(),
                normals = Enumerable.Repeat(turned * Vector3.back, 4).ToArray(),
                tangents = Enumerable.Repeat(new Vector4(1f, 0f, 0f, -1f), 4).ToArray(),
                colors = Enumerable.Repeat(new Color(0.9f, 0.9f, 0.9f, shader == "Lifelike" ? Chrome : 0f), 4).ToArray(),
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            // The lake is told how high the ground is, a drop where it hangs, and everything else where it is in its picture.
            mesh.SetUVs(0, drop ? new Vector3[4] : lake ? Enumerable.Repeat(new Vector3(Far.y - 1f, 0f), 4).ToArray() : new[] { Vector3.zero, Vector3.up, new Vector3(1f, 1f), Vector3.right });
            var piece = new GameObject("Piece", typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(stage.transform, false);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;
            paint = shader == "Painted" ? new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/PellLake/Painted.mat")) : new Material(Shader.Find("Drawdown/" + shader));
            if (shader == "Lifelike") paint.SetFloat("_Kinds", 1f);
            if (drop)
            {
                paint.SetVector("_Box", Vector4.zero);
                Shader.SetGlobalVector("_ThinPlace", new Vector4(Far.x, Far.y, Far.z, 100f)); // rain hangs only in the old town
                Shader.SetGlobalVector("_ThinEdge", new Vector4(1f, 0f, 0f, 0f));
                Shader.SetGlobalVector("_WrenAt", Vector4.zero);
            }
            else paint.SetFloat("_World", 0f);
            piece.GetComponent<MeshRenderer>().sharedMaterial = paint;
            eye.transform.localPosition = Vector3.back * (drop ? 0.1f : 3f);
            lamp.intensity = strength;
            lamp.transform.localPosition = Vector3.back * metres;

            for (int i = 0; i < 3; i++) eye.Render();
            RenderTexture.active = seen;
            var copy = new Texture2D(seen.width, seen.height, TextureFormat.RGBAFloat, false);
            copy.ReadPixels(new Rect(0f, 0f, seen.width, seen.height), 0, 0);
            RenderTexture.active = null;
            float most = copy.GetPixels().Max(c => float.IsNaN(c.r + c.g + c.b) ? float.PositiveInfinity : c.maxColorComponent);
            Object.DestroyImmediate(copy);
            Object.DestroyImmediate(mesh);
            return most;
        }

        [TestCase("a bumper", "Lifelike", 0.1f)]
        [TestCase("a wall", "Painted", 0.03f)]
        [TestCase("the lake", "Lake", 0.03f)]
        [TestCase("a drop", "HangingRain", 0.02f)]
        public void RightBesideAHeadlampNothingIsBrighterThanAPhoneCanCount(string what, string shader, float metres)
        {
            float most = Brightest(shader, Headlamp, metres);
            Assert.Greater(most, 20f, what + " is not lit at all");
            Assert.Less(most * AddedUp, Largest, what + " " + metres + " m away from it");
        }

        [Test]
        public void AGlintIsStillAGlint() => Assert.Greater(Brightest("Lifelike", 20f, 2f), 50f, "chrome two metres away from a street lamp");

        [Test]
        public void TheGlowOfAPhoneCutsOffWhatIsTooBright()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Art/PellLake/PhoneGlow.asset");
            Assert.IsTrue(profile.TryGet(out Bloom glow));
            Assert.IsTrue(glow.clamp.overrideState, "it takes any brightness there is");
            Assert.Less(glow.clamp.value * AddedUp, Largest);
        }
    }
}
