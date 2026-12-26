using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown.EditorTools
{
    /// <summary>Puts what only a phone needs into the town. On a computer it lies there and does nothing.</summary>
    static class PhoneSetup
    {
        const string Folder = "Assets/_Project/Art/PellLake", PatchesPath = Folder + "/PhonePatches.png", GlowPath = Folder + "/PhoneGlow.asset";
        const int Side = 256, Broad = 32;

        public static void Add(Transform parent)
        {
            var holder = new GameObject("On a phone");
            holder.transform.SetParent(parent, false);
            holder.SetActive(false);
            var glow = holder.AddComponent<Volume>();
            glow.isGlobal = true;
            glow.priority = 50f;
            glow.enabled = false;
            glow.sharedProfile = Glow();
            RecorderSetup.Wire(holder.AddComponent<PhoneLook>(), ("patches", Patches()), ("eye", Camera.main), ("glow", glow));
            holder.AddComponent<Lamps>();
            RecorderSetup.Wire(holder.AddComponent<Halos>(), ("paint", WeaponSetup.Puff("Halo", 6, Color.white, true)), ("air", Object.FindFirstObjectByType<Air>()));
            holder.SetActive(true);
        }

        /// <summary>As bright as everywhere else, only made in fewer and smaller steps.</summary>
        static VolumeProfile Glow()
        {
            AssetDatabase.DeleteAsset(GlowPath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, GlowPath);
            var bloom = profile.Add<Bloom>(false);
            bloom.downscale.Override(BloomDownscaleMode.Quarter);
            bloom.maxIterations.Override(4);
            bloom.filter.Override(BloomFilterMode.Dual);
            bloom.clamp.Override(1000f); // it adds up eight dots, and a phone cannot count further than 65504
            AssetDatabase.AddObjectToAsset(bloom, profile);
            return profile;
        }

        // ---- patches ----

        /// <summary>Red and green are two different pictures of soft patches, blue and alpha two more with finer ones in them. It fits on to itself on every side.</summary>
        static Texture2D Patches()
        {
            var one = new[] { Lattice(Broad, 1), Lattice(Broad, 2), Lattice(Broad, 3), Lattice(Broad, 4) };
            var fine = new[] { Lattice(Broad * 4, 5), Lattice(Broad * 4, 6) };
            var pixels = new Color32[Side * Side];
            for (int y = 0; y < Side; y++)
                for (int x = 0; x < Side; x++)
                {
                    float u = (x + 0.5f) / Side, v = (y + 0.5f) / Side;
                    pixels[y * Side + x] = new Color(At(one[0], u, v), At(one[1], u, v), At(one[2], u, v) * 0.6f + At(fine[0], u, v) * 0.4f, At(one[3], u, v) * 0.6f + At(fine[1], u, v) * 0.4f);
                }
            var picture = new Texture2D(Side, Side, TextureFormat.RGBA32, false, true);
            picture.SetPixels32(pixels);
            byte[] file = picture.EncodeToPNG();
            Object.DestroyImmediate(picture);
            if (!File.Exists(PatchesPath) || !File.ReadAllBytes(PatchesPath).SequenceEqual(file))
            {
                File.WriteAllBytes(PatchesPath, file);
                AssetDatabase.ImportAsset(PatchesPath);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(PatchesPath);
            if (importer.sRGBTexture || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.sRGBTexture = false;
                importer.alphaIsTransparency = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(PatchesPath);
        }

        static float[] Lattice(int cells, int seed)
        {
            var dice = new System.Random(seed * 7919);
            return Enumerable.Range(0, cells * cells).Select(_ => (float)dice.NextDouble()).ToArray();
        }

        static float At(float[] lattice, float u, float v)
        {
            int cells = Mathf.RoundToInt(Mathf.Sqrt(lattice.Length));
            float x = u * cells, y = v * cells;
            int i = (int)x, k = (int)y;
            float a = x - i, b = y - k;
            a = a * a * (3f - 2f * a);
            b = b * b * (3f - 2f * b);
            float Of(int p, int q) => lattice[q % cells * cells + p % cells];
            return Mathf.Lerp(Mathf.Lerp(Of(i, k), Of(i + 1, k), a), Mathf.Lerp(Of(i, k + 1), Of(i + 1, k + 1), a), b);
        }
    }
}
