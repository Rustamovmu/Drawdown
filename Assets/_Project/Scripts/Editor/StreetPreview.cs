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
            Shot(folder, "3_shore", new Vector3(5.5f, -3.4f, 84f), new Vector3(2f, -7f, 150f));
        }

        static void Shot(string folder, string name, Vector3 position, Vector3 lookAt)
        {
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            GreyboxStreetBuilder.ConfigureCamera(camera);
            camera.transform.position = position;
            camera.transform.LookAt(lookAt);
            var target = new RenderTexture(1600, 900, 24);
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
