using System.Linq;
using System.Text;
using Drawdown.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Drawdown.Tests
{
    /// <summary>What a phone gets of every picture, model and shader: enough for its screen, and no more.</summary>
    public class PhoneFilesTests
    {
        const string Art = "Assets/_Project/Art/";

        [TestCase(1024, 1024, 2048, 512)]
        [TestCase(2048, 1024, 2048, 1024)]
        [TestCase(4096, 4096, 2048, 1024)] // already smaller on a computer
        [TestCase(48, 48, 2048, 32)]
        public void APictureIsHalfAsWideAndHalfAsHigh(int wide, int high, int onAComputer, int most) => Assert.AreEqual(most, PhoneImports.Widest(wide, high, onAComputer));

        /// <summary>Unity cuts a strip into its pictures first, and then asks how large each of them may be.</summary>
        [TestCase(1024, 15360, 15, 512)]
        [TestCase(1024, 13312, 13, 512)]
        [TestCase(2048, 16384, 8, 1024)]
        public void OnAStripItIsEachPictureThatCounts(int wide, int high, int pictures, int most) => Assert.AreEqual(most, PhoneImports.Widest(wide, high, 16384, pictures));

        /// <summary>What the files themselves say, for both kinds of phone.</summary>
        [TestCase("PellLake/Surfaces/GroundColour.jpg", 1024)]
        [TestCase("PellLake/Surfaces/SurfaceNormal.jpg", 512)]
        [TestCase("Forest/ForestColour.png", 512)]
        [TestCase("Story/GateBook.jpg", 2048)]
        [TestCase("People/Folk/Ada_head.jpg", 1024)]
        [TestCase("People/Folk/Ada_body.jpg", 512)]
        public void EveryPictureKnowsHowLargeItIsOnAPhone(string path, int most)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + path);
            foreach (string phone in new[] { "Android", "iPhone" })
            {
                var its = importer.GetPlatformTextureSettings(phone);
                Assert.IsTrue(its.overridden, phone);
                Assert.AreEqual(most, its.maxTextureSize, phone);
                StringAssert.StartsWith("ASTC", its.format.ToString());
            }
            Assert.IsFalse(importer.GetPlatformTextureSettings("Standalone").overridden, "a computer's picture changed too");
        }

        /// <summary>A picture that is not 256, 512, 1024... dots wide and high, and also has smaller copies of itself, cannot be packed for a phone. It would be eight times as large.</summary>
        [Test]
        public void NoPictureStaysUnpacked()
        {
            var unpacked = new System.Collections.Generic.List<string>();
            foreach (string path in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/_Project/Art" }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType == TextureImporterType.Sprite) continue; // those are small
                if (!importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None || importer.GetDefaultPlatformTextureSettings().textureCompression == TextureImporterCompression.Uncompressed) continue;
                importer.GetSourceTextureWidthAndHeight(out int wide, out int high);
                if (importer.textureShape != TextureImporterShape.Texture2DArray && !(Mathf.IsPowerOfTwo(wide) && Mathf.IsPowerOfTwo(high))) unpacked.Add(path);
            }
            CollectionAssert.IsEmpty(unpacked);
        }

        /// <summary>Phones have a way of packing bright pictures that would turn the heights in this map into colours. Worth trying with Android chosen, too.</summary>
        [TestCase(-120f, 270f)]
        [TestCase(-20f, 150f)]
        [TestCase(40f, -300f)]
        public void TheMapOfTheAirHoldsTheSameNumbersEverywhere(float x, float z)
        {
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "PellLake/AirMap.exr");
            var here = map.GetPixelBilinear((x + 600f) / 1200f, (z + 570f) / 1200f);
            Assert.AreEqual(Land.Drawn(x, z), here.r, 1f, "how high the ground is");
            float woods = 0f; // the map only knows them roughly
            for (int i = 0; i < 25; i++) woods += Forest.Thickness(x + (i % 5 - 2) * 3f, z + (i / 5 - 2) * 3f) / 25f;
            Assert.AreEqual(woods, here.b, 0.15f, "how thick the woods are");
            foreach (string phone in new[] { "Android", "iPhone" })
                Assert.AreEqual(TextureImporterFormat.RGBAHalf, ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map))).GetPlatformTextureSettings(phone).format, phone);
        }

        /// <summary>The sky is packed with its brightness apart. Whoever draws it has to put the two together again.</summary>
        [Test]
        public void TheSkyIsUnpackedWhereItIsDrawn()
        {
            string words = System.IO.File.ReadAllText(Art + "PellLake/Shaders/Sky.shader");
            StringAssert.Contains("_Evening_HDR", words);
            StringAssert.Contains("_Night_HDR", words);
        }

        /// <summary>Round the low sun the sky is many times brighter than a phone's usual way of packing it can say. The red stops first, and gold turns green in every pane and puddle.</summary>
        [TestCase("EveningReflections")]
        [TestCase("NightReflections")]
        public void WhatPanesAndPuddlesShowOfTheSkyIsAsBrightAsTheSky(string name)
        {
            string path = Art + "PellLake/Surfaces/" + name + ".hdr";
            foreach (string phone in new[] { "Android", "iPhone" })
            {
                var its = ((TextureImporter)AssetImporter.GetAtPath(path)).GetPlatformTextureSettings(phone);
                Assert.IsTrue(its.overridden && GraphicsFormatUtility.IsHDRFormat(GraphicsFormatUtility.GetGraphicsFormat((TextureFormat)its.format, false)), phone + " packs it as " + its.format);
            }
            var here = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            Assert.IsTrue(GraphicsFormatUtility.IsHDRFormat(here.graphicsFormat), "for the machine that is chosen now it is " + here.graphicsFormat);
        }

        /// <summary>What shines mirrors one of several copies of the sky. Only the first is sharp, and half way to the second each machine decides for itself: a pane that was clear on a Mac was misted over on a phone.</summary>
        [Test]
        public void NoGlassLeavesItToTheMachineHowSharpItMirrors()
        {
            var undecided = new StringBuilder();
            foreach (string id in AssetDatabase.FindAssets("t:Material", new[] { Art.TrimEnd('/') }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
                if (!material.HasFloat("_Smoothness")) continue;
                float rough = 1f - material.GetFloat("_Smoothness"), copy = rough * (1.7f - 0.7f * rough) * 6f; // the way the shaders choose it
                if (Mathf.Abs(copy - 0.5f) < 0.08f) undecided.AppendLine($"{material.name} asks for copy {copy:F3}");
            }
            Assert.IsEmpty(undecided.ToString());
        }

        [Test]
        public void WhatIsReadStaysReadable()
        {
            foreach (string page in new[] { "Assets/_Project/Art/Story/GateBook.jpg", "Assets/_Project/Art/Map/PellLake.jpg" })
            {
                Assert.IsNotNull(AssetImporter.GetAtPath(page), page + " is somewhere else now");
                Assert.IsTrue(PhoneImports.IsRead(page), page);
            }
            Assert.IsFalse(PhoneImports.IsRead("Assets/_Project/Art/PellLake/Surfaces/GroundColour.jpg"));
        }

        /// <summary>Houses and cars that are far away need not have every nail. The forest has simpler trees of its own.</summary>
        [Test]
        public void ModelsBecomeSimplerInTheDistanceButOnlyOnAPhone()
        {
            Assert.IsTrue(PhoneImports.GetsSimpler("Assets/_Project/Art/PellLake/Models/Church.fbx", BuildTarget.Android));
            Assert.IsTrue(PhoneImports.GetsSimpler("Assets/_Project/Art/PellLake/Models/Church.fbx", BuildTarget.iOS));
            Assert.IsFalse(PhoneImports.GetsSimpler("Assets/_Project/Art/PellLake/Models/Church.fbx", BuildTarget.StandaloneOSX));
            Assert.IsFalse(PhoneImports.GetsSimpler("Assets/_Project/Art/PellLake/Models/Church.fbx", BuildTarget.StandaloneWindows64));
            string tree = AssetDatabase.FindAssets("t:Model FirTall", new[] { "Assets/_Project/Art" }).Select(AssetDatabase.GUIDToAssetPath).First();
            Assert.IsFalse(PhoneImports.GetsSimpler(tree, BuildTarget.Android));
        }

        /// <summary>Packed tighter, a wall is off by less than half a millimetre, and its light by a few degrees. On a house nobody sees that, on a face or on polished metal everybody does.</summary>
        [TestCase("PellLake/Models/HouseA.fbx", true)]
        [TestCase("PellLake/Models/Lamplighter.fbx", false)]
        [TestCase("Vehicles/Saloon.fbx", false)]
        [TestCase("People/Wren.fbx", false)]
        public void HousesArePackedTighterButOnlyOnAPhone(string path, bool tighter)
        {
            bool phone = PhoneImports.IsForPhones(EditorUserBuildSettings.activeBuildTarget);
            var meshes = AssetDatabase.LoadAllAssetsAtPath(Art + path).OfType<Mesh>().ToArray();
            CollectionAssert.IsNotEmpty(meshes);
            foreach (var mesh in meshes) Assert.AreEqual(phone && tighter ? ModelImporterMeshCompression.Medium : ModelImporterMeshCompression.Off, MeshUtility.GetMeshCompression(mesh), mesh.name);
            Assert.AreEqual(phone, meshes.Any(m => m.lodCount > 1), "simpler versions for the distance");
        }

        /// <summary>Most of the town is further down the street. There, a house has fewer triangles on a phone than close by, where those are gone already that nobody can see. A computer draws all of them.</summary>
        [TestCase("HouseA", 0.67f)]
        [TestCase("Church", 0.64f)]
        [TestCase("Hardware", 0.27f)]
        public void AHouseDownTheStreetIsMuchLighterOnAPhone(string name, float most)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/PellLake/Models/{name}.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
            int Left(int level) => Enumerable.Range(0, mesh.subMeshCount).Sum(part => (int)mesh.GetLod(part, level).indexCount);
            bool phone = PhoneImports.IsForPhones(EditorUserBuildSettings.activeBuildTarget);
            Assert.AreEqual(phone ? LighterModels.Simpler + 1 : 1, mesh.lodCount);
            if (phone) Assert.LessOrEqual(Left(2), Left(0) * most);
        }

        /// <summary>A room is full of things and a street of cars. On a phone each of them has everything close by, and much less from as far away as nobody can tell. Unity alone would wait until a filing cabinet is two hundred metres away.</summary>
        [TestCase("Town/Files", 12f, 0.55f)]
        [TestCase("Town/Desk", 8f, 0.55f)]
        [TestCase("Town/TownLamp", 65f, 0.2f)]
        [TestCase("Vehicles/Cruiser", 45f, 0.15f)]
        public void WhatStandsAroundIsLighterFromAsFarAsNobodyCanTell(string path, float metres, float most)
        {
            var mesh = AssetDatabase.LoadAllAssetsAtPath($"Assets/_Project/Art/{path}.fbx").OfType<Mesh>().OrderByDescending(m => m.vertexCount).First();
            if (!PhoneImports.IsForPhones(EditorUserBuildSettings.activeBuildTarget)) { Assert.AreEqual(1, mesh.lodCount); return; }
            var curve = mesh.lodSelectionCurve;
            const float twoDots = 2f * 2f * 0.4663f / 720f; // on Medium, a metre away
            int Shown(float far) => Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(twoDots * far / mesh.bounds.size.magnitude, 2f) * curve.lodSlope + curve.lodBias), 0, mesh.lodCount - 1);
            int Left(int level) => Enumerable.Range(0, mesh.subMeshCount).Sum(part => (int)mesh.GetLod(part, level).indexCount);
            Assert.AreEqual(0, Shown(1.5f));
            Assert.LessOrEqual(Left(Shown(metres)), Left(0) * most);
        }

        [TestCase("Ground")]
        [TestCase("Painted")]
        [TestCase("Lifelike")]
        [TestCase("Forest")]
        [TestCase("ForestFar")]
        [TestCase("Lake")]
        [TestCase("Puff")]
        [TestCase("HangingRain")]
        public void EverythingThatFillsTheScreenHasALighterWayToBeDrawn(string shader) =>
            Assert.IsTrue(Shader.Find("Drawdown/" + shader).keywordSpace.FindKeyword(Phone.Keyword).isValid);

        [Test]
        public void EachMachineOnlyGetsItsOwnShaders()
        {
            foreach (var phone in new[] { BuildTarget.Android, BuildTarget.iOS })
                foreach (bool whole in new[] { false, true })
                {
                    Assert.IsTrue(PhoneShaders.Needed(true, whole, phone));
                    Assert.IsFalse(PhoneShaders.Needed(false, whole, phone));
                    Assert.IsTrue(PhoneShaders.Needed(null, whole, phone), "a shadow is drawn in the same way everywhere");
                }
            foreach (var computer in new[] { BuildTarget.StandaloneOSX, BuildTarget.StandaloneWindows64 })
            {
                Assert.IsTrue(PhoneShaders.Needed(false, false, computer) && PhoneShaders.Needed(null, false, computer));
                Assert.IsFalse(PhoneShaders.Needed(true, false, computer) || PhoneShaders.Needed(false, true, computer) || PhoneShaders.Needed(null, true, computer));
            }
        }

        /// <summary>A phone finds out early what is hidden behind a wall, but only if the wall never throws away a dot of its own.</summary>
        [Test]
        public void WhereNothingIsCutAWallThrowsNoDotAway()
        {
            var wall = ShaderUtil.GetShaderData(Shader.Find("Drawdown/Painted")).GetSubshader(0);
            Assert.AreEqual(4, wall.PassCount);
            for (int i = 0; i < wall.PassCount; i++)
            {
                var pass = wall.GetPass(i);
                bool Throws(params string[] words)
                {
                    var made = pass.CompileVariant(ShaderType.Fragment, words, ShaderCompilerPlatform.Metal, BuildTarget.StandaloneOSX, true);
                    Assert.IsTrue(made.Success, pass.Name + ": " + string.Join(", ", made.Messages.Select(m => m.message)));
                    return Encoding.UTF8.GetString(made.ShaderData).Contains("discard");
                }
                Assert.IsTrue(Throws(Phone.Keyword), pass.Name + " is never cut");
                Assert.IsFalse(Throws(Phone.Keyword, Crossing.Whole), pass.Name);
            }
        }

        /// <summary>The version of 25 December had 494 MB.</summary>
        [Test]
        public void AFileOfMoreThanHalfTheSizeIsAMistake() => Assert.AreEqual(494 / 2, Builds.MostForAPhone);
    }
}
