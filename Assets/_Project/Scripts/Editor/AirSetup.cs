using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown.EditorTools
{
    /// <summary>Makes the map of where mist lies, puts the air into the town, and lets every lamp outside be seen in it.</summary>
    public static class AirSetup
    {
        const string MapPath = "Assets/_Project/Art/PellLake/AirMap.exr";
        const int Side = 256;
        static readonly string[] Pipelines = { "Assets/Settings/PC_Renderer.asset" };
        static readonly string[] Outside = { "Lamp light", "Gas light", "Old Pell light", "Clock light", "Phone box light", "Gate lamp", "Warning lamp", "Watch light", "Chapel door light", "Its light", "Flame", "Muzzle flash" };

        public static void Add(Transform parent)
        {
            foreach (string path in Pipelines) Teach(path);

            var holder = new GameObject("Air");
            holder.transform.SetParent(parent, false);
            holder.SetActive(false);
            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = Profile();
            var air = holder.AddComponent<Air>();
            RecorderSetup.Wire(air, ("map", Map()), ("volume", volume), ("crossing", Object.FindFirstObjectByType<Crossing>()), ("lake", Object.FindFirstObjectByType<Lake>()));
            air.Configure(
                new Air.Weather { haze = 0.006f, thins = 0.05f, mist = 0.055f, deep = 1.6f, drift = 0.05f, glow = 0.8f, woods = 2.2f },
                new Air.Weather { haze = 0.013f, thins = 0.03f, mist = 0.06f, deep = 2.4f, drift = 0.12f, glow = 0.8f, woods = 0.8f });
            holder.SetActive(true);

            var lake = Object.FindFirstObjectByType<Lake>();
            RecorderSetup.Wire(lake.gameObject.AddComponent<Mirror>(), ("lake", lake), ("crossing", Object.FindFirstObjectByType<Crossing>()));

            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool beam = light.type == LightType.Spot;
                if (light.type == LightType.Directional || !beam && !Outside.Contains(light.name) || light.TryGetComponent(out VolumetricAdditionalLight _)) continue;
                var seen = light.gameObject.AddComponent<VolumetricAdditionalLight>();
                seen.Anisotropy = beam ? 0.5f : 0.1f; // a beam is brightest for whoever looks into it
                seen.Scattering = light.name == "Torch" ? 5f : light.name == "Lamp light" || light.name == "Phone box light" ? 3f : 1f; // small lights, against the evening sky
                seen.Radius = 0.3f;
            }
        }

        static VolumeProfile Profile()
        {
            const string path = "Assets/_Project/Art/PellLake/Air.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var fog = profile.Add<VolumetricFogVolumeComponent>(true);
            fog.enabled.value = true;
            fog.enableMainLightContribution.value = true;
            fog.enableAdditionalLightsContribution.value = true;
            fog.distance.value = 90f;
            fog.maxSteps.value = Air.Steps;
            fog.blurIterations.value = 1;
            fog.anisotropy.value = 0.55f;
            fog.scattering.value = 0.9f;
            fog.density.value = 1f;
            AssetDatabase.AddObjectToAsset(fog, profile);
            return profile;
        }

        /// <summary>A renderer has to be told once that there is air to draw.</summary>
        static void Teach(string path)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
            if (renderer.rendererFeatures.Any(f => f is VolumetricFogRendererFeature)) return;
            var feature = ScriptableObject.CreateInstance<VolumetricFogRendererFeature>();
            feature.name = "Air";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            var file = new SerializedObject(renderer);
            var list = file.FindProperty("m_RendererFeatures");
            var ids = file.FindProperty("m_RendererFeatureMap");
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
            ids.arraySize++;
            ids.GetArrayElementAtIndex(ids.arraySize - 1).longValue = id;
            file.ApplyModifiedPropertiesWithoutUndo();
            feature.Create();
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
        }

        // ---- the map ----

        static Texture2D Map()
        {
            var pixels = new Color[Side * Side];
            float step = Air.Covers.width / Side;
            for (int j = 0; j < Side; j++)
                for (int i = 0; i < Side; i++)
                    pixels[j * Side + i] = Told(Air.Covers.x + (i + 0.5f) * step, Air.Covers.y + (j + 0.5f) * step);
            pixels = Softer(pixels);

            var picture = new Texture2D(Side, Side, TextureFormat.RGBAHalf, false, true);
            picture.SetPixels(pixels);
            byte[] file = picture.EncodeToEXR(Texture2D.EXRFlags.CompressZIP);
            Object.DestroyImmediate(picture);
            if (!File.Exists(MapPath) || !File.ReadAllBytes(MapPath).SequenceEqual(file))
            {
                File.WriteAllBytes(MapPath, file);
                AssetDatabase.ImportAsset(MapPath);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(MapPath);
            if (importer.mipmapEnabled || !importer.isReadable)
            {
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.isReadable = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "DefaultTexturePlatform", format = TextureImporterFormat.RGBAHalf, maxTextureSize = Side });
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
        }

        static Color Told(float x, float z)
        {
            float ground = Land.Drawn(x, z), woods = Forest.Thickness(x, z), around = 0f;
            const int Ways = 8;
            for (int k = 0; k < Ways; k++)
            {
                float angle = k * Mathf.PI * 2f / Ways;
                around += Land.Drawn(x + Mathf.Sin(angle) * 45f, z + Mathf.Cos(angle) * 45f) / Ways;
            }
            float inshore = Land.Inshore(x, z);
            float lake = Land.Smooth(-6f, 14f, inshore);
            float hollow = Land.Smooth(0.8f, 6f, around - ground);
            float patches = Land.Smooth(0.35f, 0.75f, Mathf.PerlinNoise(x / 38f + 41.3f, z / 38f + 9.7f));
            float mist = Mathf.Max(lake * 0.9f, hollow * 0.8f, woods * Mathf.Lerp(0.25f, 0.8f, patches));
            // Where people live it is swept away: warm houses, and streets the wind goes through.
            float lived = z < -240f || z > Land.StreetLength ? 0f : 1f - Land.Smooth(30f, 48f, Mathf.Abs(x)); // Main Street and Water Street
            foreach (var plot in Land.PlotsNear(x, z)) lived = Mathf.Max(lived, 1f - Land.Smooth(2f, 14f, plot.Outside(x, z)));
            lived = Mathf.Max(lived, 0.7f * (1f - Land.Smooth(1f, 12f, Land.RoadEdge(x, z))));
            return new Color(ground, mist * (1f - lived * (1f - lake)), woods, lake);
        }

        static Color[] Softer(Color[] from)
        {
            var to = new Color[from.Length];
            for (int j = 0; j < Side; j++)
                for (int i = 0; i < Side; i++)
                {
                    Color sum = Color.clear;
                    for (int b = -1; b <= 1; b++)
                        for (int a = -1; a <= 1; a++) sum += from[Mathf.Clamp(j + b, 0, Side - 1) * Side + Mathf.Clamp(i + a, 0, Side - 1)] / 9f;
                    sum.r = from[j * Side + i].r; // the ground stays where it is
                    to[j * Side + i] = sum;
                }
            return to;
        }
    }
}
