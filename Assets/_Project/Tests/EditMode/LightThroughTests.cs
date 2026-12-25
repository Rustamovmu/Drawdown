using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown.Tests
{
    /// <summary>Light goes through cloth, and draws a thin edge round what hunts in the dark.</summary>
    public class LightThroughTests
    {
        const float Cloth = 8f / 15f, Wood = 0f, InFrontOfALamp = 8.35f / 15f;
        static readonly Vector3 Far = new Vector3(3000f, 500f, 3000f);

        GameObject stage;
        Light lamp;
        Camera eye;
        RenderTexture seen;
        Material paint;
        (AmbientMode mode, Color light, float shine, bool fog, SphericalHarmonicsL2 probe) before;
        Light[] others;

        [SetUp]
        public void Build()
        {
            // Whatever scene is open: here it is dark, and nothing stands in the air.
            before = (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.reflectionIntensity, RenderSettings.fog, RenderSettings.ambientProbe);
            others = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled).ToArray();
            foreach (Light other in others) other.enabled = false;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.ambientProbe = new SphericalHarmonicsL2();
            stage = new GameObject("Stage");
            stage.transform.position = Far;
            eye = new GameObject("Eye").AddComponent<Camera>();
            eye.transform.SetParent(stage.transform, false);
            eye.transform.localPosition = Vector3.back * 3f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.fieldOfView = 40f;
            eye.enabled = false;
            eye.GetUniversalAdditionalCameraData().SetRenderer(1); // the plain one, without the mist
            seen = new RenderTexture(64, 64, 24, RenderTextureFormat.ARGBFloat);
            eye.targetTexture = seen;
            lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 12f;
            lamp.intensity = 12f;
            lamp.transform.SetParent(stage.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 0f, 1.5f); // behind whatever hangs there
        }

        [TearDown]
        public void Clear()
        {
            (RenderSettings.ambientMode, RenderSettings.ambientLight, RenderSettings.reflectionIntensity, RenderSettings.fog, RenderSettings.ambientProbe) = before;
            foreach (Light other in others) if (other != null) other.enabled = true;
            Object.DestroyImmediate(stage);
            Object.DestroyImmediate(seen);
            if (paint != null) Object.DestroyImmediate(paint);
        }

        /// <summary>A sheet that faces the eye, made of this.</summary>
        void Hang(float made)
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-2f, -2f), new Vector3(-2f, 2f), new Vector3(2f, 2f), new Vector3(2f, -2f) },
                normals = Enumerable.Repeat(Vector3.back, 4).ToArray(),
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                colors = Enumerable.Repeat(new Color(0.8f, 0.7f, 0.5f, made), 4).ToArray(),
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            var sheet = new GameObject("Sheet", typeof(MeshFilter), typeof(MeshRenderer));
            sheet.transform.SetParent(stage.transform, false);
            sheet.GetComponent<MeshFilter>().sharedMesh = mesh;
            paint = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/PellLake/Painted.mat"));
            paint.SetFloat("_World", 0f);
            sheet.GetComponent<MeshRenderer>().sharedMaterial = paint;
        }

        Color See(Rect part)
        {
            for (int i = 0; i < 3; i++) eye.Render();
            RenderTexture.active = seen;
            var copy = new Texture2D((int)part.width, (int)part.height, TextureFormat.RGBAFloat, false);
            copy.ReadPixels(part, 0, 0);
            RenderTexture.active = null;
            Color all = Color.clear;
            foreach (Color c in copy.GetPixels()) all += c;
            all /= part.width * part.height;
            Object.DestroyImmediate(copy);
            return all;
        }

        static readonly Rect Middle = new Rect(24, 24, 16, 16);

        [Test]
        public void ALampShinesThroughCloth()
        {
            Hang(Cloth);
            Color light = See(Middle);
            Assert.Greater(light.g, 0.02f, "the cloth is as dark as a board");
            Assert.Greater(light.r, light.b * 1.2f, "it does not take the colour of the cloth");
        }

        [Test]
        public void ButNotThroughAWall()
        {
            Hang(Wood);
            Assert.Less(See(Middle).g, 0.002f);
        }

        [Test]
        public void ACurtainBeforeALitWindowGlowsByItself()
        {
            lamp.enabled = false;
            Hang(InFrontOfALamp);
            Color light = See(Middle);
            Assert.Greater(light.r, 0.05f, "somebody is at home, and the curtain is black");
            Assert.Greater(light.r, light.b * 1.5f, "the lamp behind it is warm");
        }

        [Test]
        public void OtherCurtainsStayDark()
        {
            lamp.enabled = false;
            Hang(Cloth);
            Assert.Less(See(Middle).r, 0.002f);
        }

        [TestCase("FarrowHouse", true)]
        [TestCase("WrenHouse", true)]
        [TestCase("LowTownCottage", true)]
        public void TheHousesKnowWhichCurtainsHangBeforeALamp(string house, bool some)
        {
            string path = AssetDatabase.FindAssets(house + " t:Model").Select(AssetDatabase.GUIDToAssetPath).First(p => p.EndsWith("/" + house + ".fbx"));
            int lit = 0, cloth = 0;
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                foreach (Color c in mesh.colors)
                {
                    float made = c.a * 15f;
                    if (Mathf.RoundToInt(made) != 8) continue;
                    cloth++;
                    if (Mathf.Abs(made - 8f) > 0.2f) lit++;
                }
            Assert.Greater(cloth, 0, "no curtains at all");
            Assert.AreEqual(some, lit > 0, lit + " of " + cloth);
        }

        // ---- the edge ----

        void Stand(float rim)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.transform.SetParent(stage.transform, false);
            body.transform.localScale = Vector3.one * 1.6f;
            paint = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Monsters/Drowned1_Body.mat"));
            paint.SetFloat("_World", 0f);
            paint.SetTexture("_BaseMap", Texture2D.whiteTexture);
            paint.SetTexture("_BumpMap", null);
            paint.SetFloat("_Rim", rim);
            body.GetComponent<MeshRenderer>().sharedMaterial = paint;
            lamp.transform.localPosition = new Vector3(0f, 1.2f, 3f);
        }

        /// <summary>The ball is about 47 dots wide: this is just inside its upper edge.</summary>
        static readonly Rect Edge = new Rect(28, 50, 8, 4);

        [Test]
        public void ALampBehindItDrawsItsEdge()
        {
            Stand(0f);
            float without = See(Edge).g;
            Object.DestroyImmediate(paint);
            Object.DestroyImmediate(stage.transform.Find("Sphere").gameObject);
            Stand(1f);
            Assert.Greater(See(Edge).g, without + 0.03f, "nothing round it");
            Assert.Less(See(Middle).g, 0.01f, "its face is lit as well");
        }

        [Test]
        public void InTheDarkThereIsNoEdge()
        {
            lamp.enabled = false;
            Stand(1f);
            Assert.Less(See(Edge).g, 0.002f, "it shines by itself");
        }

        [Test]
        public void WhatHuntsHasOneAndPeopleHaveNot()
        {
            float Of(string path)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/" + path + ".mat");
                Assert.IsNotNull(material, path);
                return material.GetFloat("_Rim");
            }
            foreach (string one in new[] { "Monsters/Drowned1_Body", "Monsters/Stag_Body", "Monsters/Tenant_Paper", "Monsters/Hound_Skin", "PellLake/BlackTimber" }) Assert.Greater(Of(one), 0.2f, one);
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Art/People" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material.HasProperty("_Rim")) Assert.AreEqual(0f, material.GetFloat("_Rim"), material.name);
            }
            Assert.AreEqual(0f, Of("Monsters/Giant"), "it lies there like the ground, until it gets up");
        }
    }
}
