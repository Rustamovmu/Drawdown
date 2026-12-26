using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>What a phone gets of every picture and model: enough for its screen, and no more. A computer gets everything as it is.</summary>
    public class PhoneImports : AssetPostprocessor
    {
        const string Ours = "Assets/_Project/Art/", Houses = Ours + "PellLake/Models/";
        static readonly string[] Phones = { "Android", "iPhone" };
        /// <summary>What somebody reads: the pages of the story, the names on the stone, the map.</summary>
        static readonly string[] Pages = { "Story/GateBook", "Story/Board", "Story/Notice.", "Story/Photograph", "Story/ReelLabel", "Story/Memorial.", "Night/", "Map/" };
        /// <summary>What comes close enough to be looked in the eye.</summary>
        static readonly string[] Faces = { "_head.", "_Head." };

        /// <summary>Has to grow whenever something here is decided differently, or Unity keeps what it has made before.</summary>
        public override uint GetVersion() => 6;

        public static bool IsForPhones(BuildTarget target) => target is BuildTarget.Android or BuildTarget.iOS;

        /// <summary>How long the longer side of a picture may be: half of what a computer has. pictures: how many of them hang below each other on one strip.</summary>
        public static int Widest(int wide, int high, int onAComputer, int pictures = 1) => Mathf.Max(32, Mathf.Min(Mathf.Max(wide, high / pictures), onAComputer) / 2);

        public static bool IsRead(string path) => path.StartsWith(Ours) && Pages.Any(path.Substring(Ours.Length).StartsWith);

        /// <summary>Trees have simpler versions of their own, drawn by the forest itself. Nothing else that is far away has to have every nail.</summary>
        public static bool GetsSimpler(string path, BuildTarget target) => IsForPhones(target) && path.StartsWith(Ours) && !path.StartsWith(Ours + "Forest/");

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            var computer = importer.GetDefaultPlatformTextureSettings();
            if (!assetPath.StartsWith(Ours)) return;
            // A map of numbers: a phone's way of packing bright pictures would make colours of them.
            if (assetPath.EndsWith(".exr")) { ForPhones(importer, computer.maxTextureSize, TextureImporterFormat.RGBAHalf); return; }
            // The sky fills half of the screen. Its brightness is packed apart, and Sky.shader puts the two together again.
            // What panes and puddles show of it is small, and has to be as bright as it is: Unity would cut off everything round the sun, the red first, and gold would turn green.
            if (assetPath.EndsWith(".hdr"))
            {
                bool flat = importer.textureShape == TextureImporterShape.Texture2D;
                ForPhones(importer, computer.maxTextureSize, flat ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.RGB9E5);
                return;
            }
            // Buttons and tapes are small, and so is what is not packed on a computer either: every dot of it counts.
            if (importer.textureType == TextureImporterType.Sprite || computer.textureCompression == TextureImporterCompression.Uncompressed) return;
            if (IsRead(assetPath))
            {
                importer.npotScale = TextureImporterNPOTScale.ToLarger; // a phone can't pack it otherwise, and this way no letter becomes smaller
                ForPhones(importer, Mathf.Min(2048, computer.maxTextureSize), TextureImporterFormat.ASTC_6x6);
                return;
            }
            if (Faces.Any(assetPath.Contains)) { ForPhones(importer, 1024, TextureImporterFormat.ASTC_6x6); return; }
            importer.GetSourceTextureWidthAndHeight(out int wide, out int high);
            var more = new TextureImporterSettings();
            importer.ReadTextureSettings(more);
            int pictures = importer.textureShape == TextureImporterShape.Texture2DArray ? Mathf.Max(1, more.flipbookRows) : 1;
            // How rough something is, how much of it is metal and where it is dark: three soft pictures in one.
            bool soft = assetPath.Contains("_Made.");
            ForPhones(importer, Widest(wide, high, computer.maxTextureSize, pictures), soft ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6);
        }

        static void ForPhones(TextureImporter importer, int most, TextureImporterFormat format)
        {
            foreach (string phone in Phones)
            {
                var its = importer.GetPlatformTextureSettings(phone);
                its.overridden = true;
                its.maxTextureSize = most;
                its.format = format;
                importer.SetPlatformTextureSettings(its);
            }
        }

        /// <summary>The shader of houses and things works out for itself how a picture lies on a wall. What the model says about it is never read.</summary>
        void OnPreprocessModel()
        {
            if (assetPath.StartsWith(Houses)) ((ModelImporter)assetImporter).importTangents = ModelImporterTangents.None;
        }

        /// <summary>Simpler versions of everything for the distance. A house is built of pieces, and <see cref="LighterModels"/> knows which of them nobody misses. Of anything else Unity makes six, each with half the triangles of the one before, and <see cref="Likeness"/> finds out which are good enough from where.
        /// Houses are packed tighter as well: their walls are off by less than half a millimetre then. None of this is a setting of the model, or a computer's would change with it.</summary>
        void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith(Ours) || !GetsSimpler(assetPath, context.selectedBuildTarget)) return;
            bool house = assetPath.StartsWith(Houses);
            foreach (var part in model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).GroupBy(f => f.sharedMesh).Select(g => g.First()))
            {
                var glass = part.GetComponent<MeshRenderer>().sharedMaterials.Select(LighterModels.IsGlass).ToArray();
                if (!house || !LighterModels.Make(part.sharedMesh, glass)) MeshLodUtility.GenerateMeshLods(part.sharedMesh, 6);
                if (house) MeshUtility.SetMeshCompression(part.sharedMesh, ModelImporterMeshCompression.Medium);
                else Likeness.Fit(part.sharedMesh, glass);
            }
            foreach (var mesh in model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => s.sharedMesh).Where(m => m != null).Distinct()) MeshLodUtility.GenerateMeshLods(mesh, 6);
        }
    }

    /// <summary>Each machine only gets the shaders it can use: a phone the lighter way to draw, a computer the other one.</summary>
    public class PhoneShaders : IPreprocessShaders
    {
        public int callbackOrder => 10;

        /// <param name="lighter">Drawn the lighter way, or not. Nothing: here there is only one way.</param>
        /// <param name="whole">Never cut where the two towns meet.</param>
        public static bool Needed(bool? lighter, bool whole, BuildTarget target) => PhoneImports.IsForPhones(target) ? lighter != false : lighter != true && !whole;

        /// <summary>For measuring on a computer what a phone would show.</summary>
        static bool Both => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BOTH_SHADERS"));

        public void OnProcessShader(Shader shader, ShaderSnippetData pass, IList<ShaderCompilerData> variants)
        {
            if (Both || variants.Count == 0) return;
            LocalKeyword? Of(string name)
            {
                var word = shader.keywordSpace.FindKeyword(name);
                return word.isValid && ShaderUtil.PassHasKeyword(shader, pass.pass, word, pass.shaderType, variants[0].shaderCompilerPlatform) ? word : null;
            }
            LocalKeyword? phone = Of(Phone.Keyword), whole = Of(Crossing.Whole);
            for (int i = variants.Count - 1; i >= 0; i--)
            {
                var words = variants[i].shaderKeywordSet;
                if (!Needed(phone.HasValue ? words.IsEnabled(phone.Value) : null, whole.HasValue && words.IsEnabled(whole.Value), variants[i].buildTarget)) variants.RemoveAt(i);
            }
        }
    }
}
