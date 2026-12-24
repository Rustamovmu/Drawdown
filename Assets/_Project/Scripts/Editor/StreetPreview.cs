using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>Renders still views of the street to PNG so the layout can be checked without pressing Play.</summary>
    public static class StreetPreview
    {
        const int WarmUpFrames = 4;

        public static void Render()
        {
            string folder = Environment.GetEnvironmentVariable("DRAWDOWN_PREVIEW_DIR");
            if (string.IsNullOrEmpty(folder)) throw new InvalidOperationException("Set DRAWDOWN_PREVIEW_DIR first.");
            Directory.CreateDirectory(folder);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.OpenScene(GreyboxStreetBuilder.ScenePath);

            Shot(folder, "1_player_view", new Vector3(0.6f, 1.9f, -0.6f), new Vector3(0f, 0.6f, 12f));
            Shot(folder, "2_overview", new Vector3(-34f, 26f, -14f), new Vector3(4f, -6f, 62f));
            float h = GreyboxStreetBuilder.GroundY(42f), b = GreyboxStreetBuilder.GroundY(72f);
            Shot(folder, "4_wren_house", new Vector3(-0.5f, h + 1.8f, 41.5f), new Vector3(-12f, h + 1.7f, 49.5f));
            Shot(folder, "5_bait_shop", new Vector3(-1.5f, b + 1.8f, 71f), new Vector3(-11.5f, b + 1.6f, 78.5f));
            Shot(folder, "3_shore", new Vector3(5.5f, -3.4f, 84f), new Vector3(2f, -7f, 150f));
            Street(folder, "6_ada", new Vector2(-1f, 3.5f), new Vector2(-11f, 10.5f), 1.7f);
            Street(folder, "7_farrow", new Vector2(1f, 7f), new Vector2(12.5f, 16.5f), 3.3f);
            Street(folder, "8_archive", new Vector2(1f, 21f), new Vector2(-12.5f, 30f), 2.3f);
            Street(folder, "9_empty", new Vector2(0f, 27.5f), new Vector2(12.5f, 36f), 1.6f);
            Street(folder, "10_radio", new Vector2(-2f, 47f), new Vector2(12f, 58.5f), 2.9f);
            float lake = GreyboxStreetBuilder.LakebedY;
            Shot(folder, "11_jetty", new Vector3(-3f, lake + 1.8f, 119f), new Vector3(8.5f, lake + 2.9f, 105f));
            Shot(folder, "12_old_pell", new Vector3(1f, lake + 1.8f, 133f), new Vector3(-4f, lake + 4.5f, 185f));
            Shot(folder, "13_mercantile", new Vector3(5f, lake + 1.8f, 155f), new Vector3(14f, lake + 2.2f, 170f));
            Shot(folder, "14_chapel", new Vector3(-21f, lake + 1.8f, 174f), new Vector3(-13f, lake + 8.2f, 196f));
            Shot(folder, "15_barn", new Vector3(-20f, lake + 1.8f, 187f), new Vector3(-31f, lake + 1.8f, 202f));
            Shot(folder, "16_cottage", new Vector3(-4.5f, lake + 1.8f, 197f), new Vector3(5f, lake + 1.4f, 205.5f));
            Shot(folder, "17_houses", new Vector3(18f, lake + 1.8f, 176f), new Vector3(31f, lake + 2.6f, 188f));
            Shot(folder, "18_deck", new Vector3(9.3f, lake + 6f, 97f), new Vector3(8.9f, lake + 4.6f, 113f));
            Shot(folder, "19_weathervane", new Vector3(-15.6f, lake + 19.2f, 192f), new Vector3(-13.4f, lake + 20f, 196.5f));
            float yard = GreyboxStreetBuilder.GroundY(16f) + 0.32f;
            Shot(folder, "24_bosun", new Vector3(4.6f, yard + 1.25f, 11.4f), new Vector3(8f, yard + 0.55f, 13f));
            LowTown(folder);
        }

        /// <summary>What one frame costs at 1920 x 1080 from the places where most can be seen. Writes one line for each.</summary>
        [UnityEditor.MenuItem("Drawdown/Measure frame cost")]
        public static void Measure()
        {
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.OpenScene(GreyboxStreetBuilder.ScenePath);
            foreach (var (name, from, to) in MeasuredFrom)
            {
                var camera = new GameObject("Measuring camera").AddComponent<Camera>();
                GreyboxStreetBuilder.ConfigureCamera(camera);
                camera.transform.position = from;
                camera.transform.LookAt(to);
                var target = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
                camera.targetTexture = target;
                var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
                var times = new System.Collections.Generic.List<double>();
                var clock = new System.Diagnostics.Stopwatch();
                for (int i = 0; i < 70; i++)
                {
                    clock.Restart();
                    camera.Render();
                    RenderTexture.active = target;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // waits until the frame is really finished
                    if (i >= 10) times.Add(clock.Elapsed.TotalMilliseconds);
                }
                RenderTexture.active = null;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                times.Sort();
                Debug.Log(string.Format("[Drawdown] Frame cost {0}: middle {1:0.0} ms, slow {2:0.0} ms", name, times[times.Count / 2], times[times.Count * 95 / 100]));
            }
        }

        static readonly (string, Vector3, Vector3)[] MeasuredFrom =
        {
            ("top of the street", new Vector3(0.6f, 1.9f, -0.6f), new Vector3(0f, 0.6f, 12f)),
            ("the shore", new Vector3(5.5f, -3.4f, 84f), new Vector3(2f, -7f, 150f)),
        };

        static void LowTown(string folder)
        {
            LowTownSetup.LookAt(Town.LowTown);
            Street(folder, "51_low_town_street", new Vector2(0.8f, 26f), new Vector2(-0.5f, 80f), 6f);
            Street(folder, "52_low_town_wave", new Vector2(-2.4f, 52f), new Vector2(3f, 88f), 8f);
            Street(folder, "53_low_town_chapel", new Vector2(2.8f, 64f), new Vector2(-1f, 80f), 8.5f);
            Street(folder, "54_low_town_runners", new Vector2(-1.8f, 50.5f), new Vector2(1.5f, 60f), 1.2f);
            Street(folder, "55_low_town_left", new Vector2(2.6f, 20f), new Vector2(-12f, 31f), 2.2f);
            Street(folder, "56_low_town_right", new Vector2(-2.6f, 27f), new Vector2(12f, 38f), 2.6f);
            Street(folder, "57_low_town_uphill", new Vector2(1.5f, 66f), new Vector2(-1f, 30f), 2.4f);
            Shot(folder, "58_low_town_above", new Vector3(-30f, 20f, 8f), new Vector3(4f, -4f, 62f));
            LowTownSetup.LookAt(Town.PellLake);
        }

        /// <summary>A view from eye height on the road, given as x and z.</summary>
        static void Street(string folder, string name, Vector2 from, Vector2 to, float targetHeight) =>
            Shot(folder, name, new Vector3(from.x, GreyboxStreetBuilder.GroundY(from.y) + 1.8f, from.y),
                new Vector3(to.x, GreyboxStreetBuilder.GroundY(to.y) + targetHeight, to.y));

        static void Shot(string folder, string name, Vector3 position, Vector3 lookAt)
        {
            string only = Environment.GetEnvironmentVariable("DRAWDOWN_PREVIEW_ONLY");
            if (!string.IsNullOrEmpty(only) && !System.Text.RegularExpressions.Regex.IsMatch(name + ".png", only)) return;
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            GreyboxStreetBuilder.ConfigureCamera(camera);
            camera.backgroundColor = RenderSettings.fogColor;
            camera.transform.position = position;
            camera.transform.LookAt(lookAt);
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            for (int i = 0; i < WarmUpFrames; i++) camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());

            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            Debug.Log("[Drawdown] Preview saved: " + name);
        }
    }
}
