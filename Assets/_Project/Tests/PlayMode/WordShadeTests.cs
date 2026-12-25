using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Drawdown.Tests
{
    /// <summary>White letters on a white sky cannot be read. A soft dark patch lies behind them.</summary>
    public class WordShadeTests
    {
        GameObject screen;
        HandLettering words;
        WordShade shade;

        [SetUp]
        public void Build()
        {
            screen = new GameObject("Screen", typeof(Canvas));
            shade = new GameObject("Shade", typeof(RectTransform)).AddComponent<WordShade>();
            shade.transform.SetParent(screen.transform, false);
            words = new GameObject("Words", typeof(RectTransform)).AddComponent<HandLettering>();
            words.transform.SetParent(screen.transform, false);
            words.rectTransform.sizeDelta = new Vector2(840f, 21f);
            shade.Behind(words);
        }

        [TearDown]
        public void Clear() => Object.DestroyImmediate(screen);

        [Test]
        public void ItIsAsLongAsTheWords()
        {
            words.Words = "GO HOME";
            shade.Fit();
            float little = shade.rectTransform.rect.width;
            Assert.Greater(little, words.Width);
            words.Words = "FIRE FROM BEHIND THE CAR. WHEN IT CRASHES, FIRE AGAIN.";
            shade.Fit();
            Assert.Greater(shade.rectTransform.rect.width, words.Width);
            Assert.Greater(shade.rectTransform.rect.width, little * 2f);
        }

        [Test]
        public void ItIsDarkInTheMiddleAndEndsInNothing()
        {
            words.Words = "GO HOME";
            shade.Fit();
            var mesh = new Mesh();
            var made = new VertexHelper();
            shade.Draw(made);
            made.FillMesh(mesh);
            Rect box = shade.rectTransform.rect;
            int darkest = 0;
            for (int i = 0; i < mesh.vertexCount; i++)
            {
                Vector3 at = mesh.vertices[i];
                float edge = Mathf.Min(at.x - box.xMin, box.xMax - at.x, at.y - box.yMin, box.yMax - at.y);
                if (edge < 0.1f) Assert.AreEqual(0, mesh.colors32[i].a, "a hard edge at " + at);
                darkest = Mathf.Max(darkest, mesh.colors32[i].a);
            }
            Assert.Greater(darkest, 150, "too thin to help");
            for (int i = 0; i < mesh.triangles.Length; i += 3)
                for (int k = 0; k < 3; k++)
                    Assert.Less(Mathf.Abs(mesh.colors32[mesh.triangles[i + k]].a - mesh.colors32[mesh.triangles[i + (k + 1) % 3]].a), 64, "it ends too suddenly");
            Object.DestroyImmediate(mesh);
            made.Dispose();
        }

        [Test]
        public void NobodyClicksOnIt() => Assert.IsFalse(shade.raycastTarget);
    }
}
