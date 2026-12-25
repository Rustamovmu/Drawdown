using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>The town is made of photographed wood, brick and earth. These fail when something goes back to flat paint.</summary>
    public class RealSurfacesTests
    {
        const int Plain = 15;
        const float Cloth = 8f, LitFromBehind = 0.35f;

        [TestCase("AdaHouse")]
        [TestCase("FarrowHouse")]
        [TestCase("TamuraHouse")]
        [TestCase("EmptyHouse")]
        [TestCase("WrenHouse")]
        [TestCase("RadioStation")]
        [TestCase("BaitShop")]
        [TestCase("Jetty")]
        [TestCase("OldPellChapel")]
        [TestCase("LowTownDoctor")]
        public void EveryBuildingSaysWhatItsPiecesAreMadeOf(string model)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/PellLake/Models/" + model + ".fbx").OfType<Mesh>().ToArray();
            Assert.IsNotEmpty(meshes, model + " has no mesh");
            int all = 0, made = 0;
            foreach (var mesh in meshes)
            {
                Assert.AreEqual(mesh.vertexCount, mesh.uv.Length, model + " has no grain to lay the photos along");
                foreach (float alpha in mesh.colors.Select(c => c.a * Plain))
                {
                    bool curtain = Mathf.Abs(Mathf.Abs(alpha - Cloth) - LitFromBehind) < 0.05f; // one that hangs before a lamp says so
                    if (!curtain) Assert.AreEqual(Mathf.Round(alpha), alpha, 0.05f, model + " has a piece made of nothing we know");
                    all++;
                    if (Mathf.RoundToInt(alpha) != Plain) made++;
                }
            }
            Assert.Greater(made, all * 0.5f, model + " is mostly flat paint");
        }

        [TestCase("Assets/_Project/Art/Greybox/Road.mat", "_Ground", 8)]
        [TestCase("Assets/_Project/Art/Greybox/Pavement.mat", "_Ground", 8)]
        [TestCase("Assets/_Project/Art/Greybox/Grass.mat", "_Ground", 8)]
        [TestCase("Assets/_Project/Art/Greybox/Gravel.mat", "_Ground", 8)]
        [TestCase("Assets/_Project/Art/Greybox/Mud.mat", "_Ground", 8)]
        [TestCase("Assets/_Project/Art/PellLake/Painted.mat", "_Surface", 15)]
        public void EveryMaterialHasItsPhotos(string path, string set, int layers)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.IsNotNull(material, path);
            Assert.AreEqual(1f, material.GetFloat("_Scan"), path);
            foreach (string part in new[] { "Colour", "Normal", "Mask" })
            {
                var photos = material.GetTexture(set + part) as Texture2DArray;
                Assert.IsNotNull(photos, path + " " + part);
                Assert.AreEqual(layers, photos.depth, path + " " + part);
            }
        }
    }
}
