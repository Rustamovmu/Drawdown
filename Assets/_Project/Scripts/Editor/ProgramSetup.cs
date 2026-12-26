using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>What the computer sees of the game before it runs: its picture, its number, its window, and which graphics cards it is for.</summary>
    public static class ProgramSetup
    {
        const string Icon = "Assets/_Project/Art/UI/Icon.png"; // made by ArtSource/Icon/icon.py, like its two layers for phones
        const string Number = "0.15.1";                        // the second one is the step of the plan

        [MenuItem("Drawdown/Make the program settings")]
        public static void Make()
        {
            var icon = Picture(Icon);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Select(_ => icon).ToArray(), IconKind.Application);
            PlayerSettings.bundleVersion = Number;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1280; // as a window
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            ForPhones(icon);
            AssetDatabase.SaveAssets();
        }

        static Texture2D Picture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureCompression != TextureImporterCompression.Uncompressed || !importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Held on its side, 64 bits, made for Android 16 as Google Play asks for it, and for phones since Android 10: those know Vulkan well enough.
        /// It is not signed here. The key belongs to whoever publishes the game, and is made and kept by them.
        /// </summary>
        static void ForPhones(Texture2D icon)
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            int[] parts = Number.Split('.').Select(int.Parse).ToArray();
            PlayerSettings.Android.bundleVersionCode = parts[0] * 10000 + parts[1] * 100 + parts[2];
            PlayerSettings.Android.optimizedFramePacing = true; // thirty even pictures, and not one short and one long
            PlayerSettings.Android.blitType = AndroidBlitType.Auto;
            PlayerSettings.Android.useCustomKeystore = false;

            Texture2D ground = Picture(Icon.Replace(".png", "Ground.png")), front = Picture(Icon.Replace(".png", "Front.png"));
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (var one in icons)
                    if (one.minLayerCount > 1) one.SetTextures(ground, front);
                    else one.SetTextures(icon);
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }

            // Glued together, models cannot become simpler in the distance, and are stored twice.
            var file = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var glued = file.FindProperty("m_BuildTargetBatching");
            foreach (string phone in new[] { "Android", "iPhone" })
            {
                int at = Enumerable.Range(0, glued.arraySize).ToList().FindIndex(i => glued.GetArrayElementAtIndex(i).FindPropertyRelative("m_BuildTarget").stringValue == phone);
                if (at < 0) glued.InsertArrayElementAtIndex(at = glued.arraySize);
                var one = glued.GetArrayElementAtIndex(at);
                one.FindPropertyRelative("m_BuildTarget").stringValue = phone;
                one.FindPropertyRelative("m_StaticBatching").boolValue = one.FindPropertyRelative("m_DynamicBatching").boolValue = false;
            }
            file.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
