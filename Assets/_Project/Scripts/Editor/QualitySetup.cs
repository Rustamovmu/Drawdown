using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Drawdown.EditorTools
{
    /// <summary>All the others are copies of High with a few numbers changed, so that they can never become another game.</summary>
    public static class QualitySetup
    {
        const string Folder = "Assets/Settings/", High = Folder + "PC_RPAsset.asset", HighRenderer = Folder + "PC_Renderer.asset", PlainRenderer = Folder + "PC_Mirror_Renderer.asset";

        [MenuItem("Drawdown/Make the picture settings")]
        public static void Make()
        {
            var bare = Copy(HighRenderer, PlainRenderer, renderer =>
            {
                foreach (var feature in renderer.FindProperty("m_RendererFeatures").Items().Select(p => p.objectReferenceValue).OfType<ScriptableRendererFeature>()) feature.SetActive(false);
            });
            var high = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(High));
            var list = high.FindProperty("m_RendererDataList");
            list.arraySize = 2; // the second one draws what the lake shows
            list.GetArrayElementAtIndex(1).objectReferenceValue = bare;
            high.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets(); // the others are copies of this file
            var plain = Copy(HighRenderer, Folder + "PC_Low_Renderer.asset", renderer =>
            {
                foreach (var feature in renderer.FindProperty("m_RendererFeatures").Items().Select(p => p.objectReferenceValue).OfType<ScriptableRendererFeature>())
                    if (feature.name == "ScreenSpaceAmbientOcclusion") feature.SetActive(false);
            });
            Copy(High, Folder + "PC_Medium_RPAsset.asset", pipe =>
            {
                pipe.FindProperty("m_RenderScale").floatValue = Choices.Finest(Choices.Quality.Medium);
                pipe.FindProperty("m_UpscalingFilter").intValue = (int)UpscalingFilterSelection.FSR;
                pipe.FindProperty("m_MSAA").intValue = 2;
            });
            Copy(High, Folder + "PC_Low_RPAsset.asset", pipe =>
            {
                pipe.FindProperty("m_RenderScale").floatValue = Choices.Finest(Choices.Quality.Low);
                pipe.FindProperty("m_UpscalingFilter").intValue = (int)UpscalingFilterSelection.FSR;
                pipe.FindProperty("m_MSAA").intValue = 1;
                pipe.FindProperty("m_MainLightShadowmapResolution").intValue = 1024;
                pipe.FindProperty("m_ShadowCascadeCount").intValue = 2;
                pipe.FindProperty("m_Cascade2Split").floatValue = 0.3f;
                pipe.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 1024;
                pipe.FindProperty("m_SoftShadowQuality").intValue = 1;
                pipe.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = plain;
            });
            ForPhones();
            Levels();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// A phone has no picture of how far away everything is, no second look at the lake, no shadows of lamps, and shadows of the sun only nearby.
        /// Because it draws in small tiles, smooth edges cost it little, except in the forest: there everything is an edge. So it never gets more than two dots for one.
        /// </summary>
        static void ForPhones()
        {
            var renderer = Copy(HighRenderer, Folder + "Phone_Renderer.asset", bare =>
            {
                // Taken out, not only switched off: what is not there needs no shaders.
                foreach (var feature in bare.FindProperty("m_RendererFeatures").Items().Select(p => p.objectReferenceValue).ToArray())
                    if (feature != null) Object.DestroyImmediate(feature, true);
                bare.FindProperty("m_RendererFeatures").arraySize = 0;
                bare.FindProperty("m_RendererFeatureMap").arraySize = 0;
                bare.FindProperty("m_ShadowTransparentReceive").boolValue = false;
            });
            foreach (var (name, lines, smooth, shadows, far) in new[] { ("Low", 540f, 2, 512, 26f), ("Medium", 720f, 2, 1024, 32f), ("High", 1080f, 2, 1024, 38f) })
                Copy(High, Folder + "Phone_" + name + "_RPAsset.asset", pipe =>
                {
                    pipe.FindProperty("m_RendererDataList").arraySize = 1;
                    pipe.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                    pipe.FindProperty("m_RenderScale").floatValue = lines / 1080f; // Choices fits it to the screen
                    pipe.FindProperty("m_UpscalingFilter").intValue = (int)UpscalingFilterSelection.FSR; // Choices takes the simple way when there is no time for it
                    pipe.FindProperty("m_MSAA").intValue = smooth;
                    pipe.FindProperty("m_MainLightShadowmapResolution").intValue = shadows;
                    pipe.FindProperty("m_ShadowDistance").floatValue = far;
                    pipe.FindProperty("m_ShadowCascadeCount").intValue = 1;
                    pipe.FindProperty("m_SoftShadowQuality").intValue = (int)SoftShadowQuality.Low;
                    foreach (string no in new[]
                    {
                        "m_RequireDepthTexture", "m_RequireOpaqueTexture", "m_AdditionalLightShadowsSupported", "m_SupportsTerrainHoles", "m_EnableLODCrossFade", "m_ReflectionProbeBlending",
                        "m_ReflectionProbeBoxProjection", "m_ReflectionProbeAtlas", "m_MixedLightingSupported", "m_SupportsLightCookies", "m_SupportsLightLayers", "m_UseAdaptivePerformance",
                        "m_SupportDataDrivenLensFlare", "m_SupportScreenSpaceLensFlare"
                    }) pipe.FindProperty(no).boolValue = false;
                });
        }

        static Object Copy(string from, string to, System.Action<SerializedObject> change)
        {
            // Written into the old file, so that whoever points at it still does.
            if (AssetDatabase.LoadMainAssetAtPath(to) == null) AssetDatabase.CopyAsset(from, to);
            else
            {
                System.IO.File.Copy(from, to, true);
                AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);
            }
            var copy = AssetDatabase.LoadMainAssetAtPath(to);
            copy.name = System.IO.Path.GetFileNameWithoutExtension(to);
            var data = new SerializedObject(copy);
            change(data);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(copy);
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(to)) EditorUtility.SetDirty(part);
            return copy;
        }

        static readonly string[] Phones = { "Android", "iPhone" };

        /// <summary>Three for phones and three for computers. A phone does not get the others. A computer does: there one can try what a phone shows.</summary>
        static void Levels()
        {
            var file = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = file.FindProperty("m_QualitySettings");
            // How far away small things are still drawn, and how many of 1080 lines a model may be wrong by before it has to be a finer one.
            var made = new[]
            {
                ("Phone Low", "Phone_Low_RPAsset", 0.8f, 4f), ("Phone Medium", "Phone_Medium_RPAsset", 1.1f, 3f), ("Phone High", "Phone_High_RPAsset", 1.6f, 1.5f), // Choices fits these to the screen
                ("Low", "PC_Low_RPAsset", 1.3f, 1f), ("Medium", "PC_Medium_RPAsset", 2f, 1f), ("High", "PC_RPAsset", 2f, 1f)
            };
            while (levels.arraySize < made.Length) levels.InsertArrayElementAtIndex(levels.arraySize - 1); // a copy of the one for computers
            for (int i = 0; i < made.Length; i++)
            {
                bool phone = made[i].Item1.StartsWith("Phone ");
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = made[i].Item1;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = AssetDatabase.LoadMainAssetAtPath(Folder + made[i].Item2 + ".asset");
                level.FindPropertyRelative("lodBias").floatValue = made[i].Item3;
                level.FindPropertyRelative("meshLodThreshold").floatValue = made[i].Item4;
                level.FindPropertyRelative("globalTextureMipmapLimit").intValue = made[i].Item1 == "Low" ? 1 : 0; // half as wide and half as high. A phone's are already
                level.FindPropertyRelative("vSyncCount").intValue = phone ? 0 : 1; // more pictures than the screen can show only make the computer hot. A phone is told how many
                level.FindPropertyRelative("skinWeights").intValue = 4;
                level.FindPropertyRelative("anisotropicTextures").intValue = phone ? 1 : 2;
                var not = level.FindPropertyRelative("excludedTargetPlatforms");
                not.arraySize = phone ? 0 : Phones.Length;
                for (int k = 0; k < not.arraySize; k++) not.GetArrayElementAtIndex(k).stringValue = Phones[k];
            }
            int Of(string name) => System.Array.FindIndex(made, m => m.Item1 == name);
            file.FindProperty("m_CurrentQuality").intValue = Of("High");
            var first = file.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < first.arraySize; i++)
            {
                var platform = first.GetArrayElementAtIndex(i);
                platform.FindPropertyRelative("second").intValue = Of(Phones.Contains(platform.FindPropertyRelative("first").stringValue) ? "Phone Medium" : "High");
            }
            file.ApplyModifiedPropertiesWithoutUndo();
        }

        static System.Collections.Generic.IEnumerable<SerializedProperty> Items(this SerializedProperty list)
        {
            for (int i = 0; i < list.arraySize; i++) yield return list.GetArrayElementAtIndex(i);
        }
    }
}
