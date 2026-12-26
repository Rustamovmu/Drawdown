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
        const string Icon = "Assets/_Project/Art/UI/Icon.png"; // made by ArtSource/Icon/icon.py
        const string Number = "0.13.0";                        // the second one is the step of the plan

        [MenuItem("Drawdown/Make the program settings")]
        public static void Make()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Icon);
            if (importer.textureCompression != TextureImporterCompression.Uncompressed || !importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Select(_ => icon).ToArray(), IconKind.Application);
            PlayerSettings.bundleVersion = Number;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1280; // as a window
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            AssetDatabase.SaveAssets();
        }
    }
}
