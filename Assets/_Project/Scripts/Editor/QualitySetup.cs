using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Drawdown.EditorTools
{
    /// <summary>Low and Medium are copies of High with a few numbers changed, so that they can never become another game.</summary>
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
            Levels();
            AssetDatabase.SaveAssets();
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

        /// <summary>Mobile stays what Unity made it, until there is a game for phones. The other three are for computers.</summary>
        static void Levels()
        {
            var file = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = file.FindProperty("m_QualitySettings");
            var made = new[] { ("Low", "PC_Low_RPAsset", 1.3f), ("Medium", "PC_Medium_RPAsset", 2f), ("High", "PC_RPAsset", 2f) };
            while (levels.arraySize < 1 + made.Length) levels.InsertArrayElementAtIndex(1); // a copy of the one for computers
            for (int i = 0; i < made.Length; i++)
            {
                var level = levels.GetArrayElementAtIndex(1 + i);
                level.FindPropertyRelative("name").stringValue = made[i].Item1;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = AssetDatabase.LoadMainAssetAtPath(Folder + made[i].Item2 + ".asset");
                level.FindPropertyRelative("lodBias").floatValue = made[i].Item3;
                level.FindPropertyRelative("globalTextureMipmapLimit").intValue = i == 0 ? 1 : 0; // half as wide and half as high
                level.FindPropertyRelative("vSyncCount").intValue = 1; // more pictures than the screen can show only make the computer hot
            }
            file.FindProperty("m_CurrentQuality").intValue = made.Length;
            var first = file.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < first.arraySize; i++)
            {
                var platform = first.GetArrayElementAtIndex(i);
                if (platform.FindPropertyRelative("first").stringValue == "Standalone") platform.FindPropertyRelative("second").intValue = made.Length;
            }
            file.ApplyModifiedPropertiesWithoutUndo();
        }

        static System.Collections.Generic.IEnumerable<SerializedProperty> Items(this SerializedProperty list)
        {
            for (int i = 0; i < list.arraySize; i++) yield return list.GetArrayElementAtIndex(i);
        }
    }
}
