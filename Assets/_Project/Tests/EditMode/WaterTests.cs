using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>The nets of light on the bottom of the lake.</summary>
    public class WaterTests
    {
        const string Path = "Assets/_Project/Art/Lake/LightNets.png";

        static Color32[][] Pictures()
        {
            var tall = new Texture2D(2, 2);
            Assert.IsTrue(tall.LoadImage(System.IO.File.ReadAllBytes(Path)));
            Assert.AreEqual(256, tall.width);
            Assert.AreEqual(256 * 64, tall.height);
            var all = new Color32[64][];
            var dots = tall.GetPixels32();
            for (int i = 0; i < 64; i++) all[i] = new System.ArraySegment<Color32>(dots, i * 256 * 256, 256 * 256).ToArray();
            Object.DestroyImmediate(tall);
            return all;
        }

        static float Apart(Color32[] a, Color32[] b)
        {
            long all = 0;
            for (int i = 0; i < a.Length; i++) all += Mathf.Abs(a[i].r - b[i].r);
            return all / (float)a.Length;
        }

        [Test]
        public void TheNetsNeverEndAndAreAsBrightAsPlainLight()
        {
            var all = Pictures();
            float usual = 0f;
            for (int i = 1; i < 64; i++) usual = Mathf.Max(usual, Apart(all[i - 1], all[i]));
            Assert.Less(Apart(all[63], all[0]), usual * 1.1f, "it jumps when it starts again");
            float across = 0f, inside = 0f;
            foreach (var one in all)
            {
                float light = 0f;
                foreach (var dot in one) light += dot.r;
                Assert.AreEqual(64f, light / one.Length, 6f, "the lakebed would blink");
                for (int i = 0; i < 256; i++)
                {
                    across += Mathf.Abs(one[i * 256].r - one[i * 256 + 255].r);
                    inside += Mathf.Abs(one[i * 256 + 128].r - one[i * 256 + 127].r);
                }
            }
            Assert.Less(across, inside * 1.35f, "a seam shows");
        }

        [Test]
        public void TheLakeHasThem()
        {
            var water = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Lake/Lake.mat");
            Assert.IsTrue(water.HasProperty("_NetsMap"), "the lake knows nothing of them");
            var nets = water.GetTexture("_NetsMap") as Texture2DArray;
            Assert.IsNotNull(nets);
            Assert.AreEqual(64, nets.depth);
            Assert.Greater(nets.mipmapCount, 4, "it would sparkle from far away");
            Assert.AreEqual(TextureWrapMode.Repeat, nets.wrapMode);
        }
    }
}
