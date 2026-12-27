using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>A puddle, a window and a car show the sky. It has to be the one that stands there, about half as bright: the rest would be houses and trees.</summary>
    public class SkyTests : PlayedStory
    {
        [UnityTest]
        public IEnumerator WhatShinesMirrorsTheSkyThatStandsThere([Values(false, true)] bool byNight)
        {
            yield return Begin();
            if (byNight) Object.FindFirstObjectByType<NightSky>().Begin();
            yield return Wait(0.5f);

            var eye = new GameObject("It looks at nothing but the sky").AddComponent<Camera>();
            eye.transform.position = Vector3.up * 400f;
            eye.cullingMask = 0;
            eye.fieldOfView = 24f;
            eye.clearFlags = CameraClearFlags.Skybox;
            eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var seen = new RenderTexture(32, 32, 24, RenderTextureFormat.ARGBFloat);
            eye.targetTexture = seen;
            Material sky = RenderSettings.skybox, mirrored = new Material(Shader.Find("Skybox/Cubemap"));
            mirrored.SetTexture("_Tex", RenderSettings.customReflectionTexture);

            float Bright(Material which, float yaw, float up)
            {
                RenderSettings.skybox = which;
                eye.transform.rotation = Quaternion.Euler(-up, yaw, 0f);
                eye.Render();
                RenderTexture.active = seen;
                var picture = new Texture2D(32, 32, TextureFormat.RGBAFloat, false, true);
                picture.ReadPixels(new Rect(0f, 0f, 32f, 32f), 0, 0);
                RenderTexture.active = null;
                float sum = 0f;
                foreach (Color dot in picture.GetPixels()) sum += dot.grayscale;
                Object.Destroy(picture);
                return sum / 1024f;
            }

            var wrong = new StringBuilder();
            foreach (float up in new[] { 13f, 35f })
                for (float yaw = 0f; yaw < 360f; yaw += 30f)
                {
                    float stands = Bright(sky, yaw, up), shows = Bright(mirrored, yaw, up) * Shader.GetGlobalVector("_GlossyEnvironmentCubeMap_HDR").x; // so much of it the pipeline takes
                    if (shows > stands * 0.75f || shows < stands * 0.33f) wrong.AppendLine($"{up} degrees up at {yaw} the sky is {stands:F3} bright and shows as {shows:F3}");
                }
            RenderSettings.skybox = sky;
            Object.Destroy(eye.gameObject);
            Assert.AreEqual("", wrong.ToString());
        }
    }
}
