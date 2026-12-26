using System.Linq;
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

        HandLettering Row(float up, float align)
        {
            var row = new GameObject("Row", typeof(RectTransform)).AddComponent<HandLettering>();
            row.transform.SetParent(screen.transform, false);
            row.rectTransform.sizeDelta = new Vector2(1080f, 20f);
            row.rectTransform.anchoredPosition = new Vector2(0f, up);
            row.Style(align, 1f);
            return row;
        }

        Rect Lies()
        {
            Rect box = shade.rectTransform.rect;
            box.position += (Vector2)shade.rectTransform.localPosition;
            return box;
        }

        void ReachesRound(HandLettering row, float align)
        {
            Rect dark = Lies(), box = row.rectTransform.rect;
            float begins = box.xMin + (box.width - row.Width) * align, up = row.rectTransform.anchoredPosition.y;
            Assert.Less(dark.xMin, begins - 20f, row.Words);
            Assert.Greater(dark.xMax, begins + row.Width + 20f, row.Words);
            Assert.Less(dark.yMin, up - 20f, row.Words);
            Assert.Greater(dark.yMax, up + 20f, row.Words);
        }

        [Test]
        public void BehindSeveralRowsItReachesRoundAllThatSaySomething([Values(0f, 0.5f)] float align)
        {
            var rows = new[] { 46f, 12f, -20f, -52f }.Select(up => Row(up, align)).ToArray();
            shade.Behind(rows);
            rows[0].Words = "ODELL";
            rows[1].Words = "WREN, PICK UP.";
            shade.Fit();
            Rect little = Lies();
            foreach (var row in rows.Take(2)) ReachesRound(row, align);
            Assert.Less(little.width, rows[1].Width + 160f, "wider than anything it says");
            rows[2].Words = "THERE'S A STATION ON MY FREQUENCY.";
            rows[3].Words = "IT WENT OFF THE AIR IN 1954.";
            shade.Fit();
            foreach (var row in rows) ReachesRound(row, align);
            Assert.AreEqual(little.height + 64f, Lies().height, 1f, "as tall as what it says");
            foreach (var row in rows) row.Words = "";
            shade.Fit();
            Assert.AreEqual(Vector2.zero, Lies().size, "dark where nothing is written");
        }

        [Test]
        public void ARowThatIsPutOutNeedsNothingDark()
        {
            var rows = new[] { 12f, -20f }.Select(up => Row(up, 0f)).ToArray();
            shade.Behind(rows);
            foreach (var row in rows) row.Words = "LOOK IT UP AGAIN";
            shade.Fit();
            float both = Lies().height;
            rows[1].enabled = false;
            shade.Fit();
            Assert.AreEqual(both - 32f, Lies().height, 1f);
        }

        [Test]
        public void NobodyClicksOnIt() => Assert.IsFalse(shade.raycastTarget);
    }
}
