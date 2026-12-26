using System.Collections.Generic;
using System.Linq;
using Drawdown.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.Tests
{
    /// <summary>Unity makes simpler versions of cars and furniture. From where on does nobody see the difference?</summary>
    public class LikenessTests
    {
        /// <summary>A box, each of its sides divided into so many squares both ways.</summary>
        static IEnumerable<Vector3> Box(Vector3 middle, Vector3 size, int squares = 1)
        {
            foreach (var turn in new[] { Quaternion.identity, Quaternion.Euler(0f, 90f, 0f), Quaternion.Euler(0f, 180f, 0f), Quaternion.Euler(0f, 270f, 0f), Quaternion.Euler(90f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f) })
                for (int i = 0; i < squares * squares; i++)
                    foreach (var (x, y) in new[] { (0, 0), (0, 1), (1, 1), (0, 0), (1, 1), (1, 0) })
                        yield return middle + Vector3.Scale(turn * new Vector3((i % squares + x) / (float)squares - 0.5f, (i / squares + y) / (float)squares - 0.5f, -0.5f), size);
        }

        /// <summary>A model with these versions. In each of them: what is solid, and what is of glass.</summary>
        static Mesh Model(params (IEnumerable<Vector3> solid, IEnumerable<Vector3> glass)[] versions)
        {
            var points = new List<Vector3>();
            var known = new Dictionary<Vector3, int>();
            int At(Vector3 point)
            {
                if (!known.TryGetValue(point, out int its))
                {
                    known.Add(point, its = points.Count);
                    points.Add(point);
                }
                return its;
            }
            var parts = new[] { versions.Select(v => v.solid.Select(At).ToArray()).ToArray(), versions.Select(v => (v.glass ?? Enumerable.Empty<Vector3>()).Select(At).ToArray()).ToArray() };
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32, vertices = points.ToArray() };
            LighterModels.Give(mesh, parts);
            mesh.RecalculateBounds();
            return mesh;
        }

        static readonly bool[] Clear = { false, true };

        static int Left(Mesh mesh, int level) => Enumerable.Range(0, mesh.subMeshCount).Sum(part => (int)(mesh.lodCount > 1 ? mesh.GetLod(part, level).indexCount : mesh.GetIndexCount(part)) / 3);

        /// <summary>Which one Unity shows. dot: how large one is, in metres, at the middle of the thing.</summary>
        static int Shown(Mesh mesh, float dot) => mesh.lodCount == 1 ? 0 : Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(dot / mesh.bounds.size.magnitude, 2f) * mesh.lodSelectionCurve.lodSlope + mesh.lodSelectionCurve.lodBias), 0, mesh.lodCount - 1);

        /// <summary>Two of the dots that are really drawn, in metres at a distance of one metre: on Medium 720 lines are drawn, on Low 540.</summary>
        const float Medium = 2f * 2f * 0.4663f / 720f, Low = 2f * 2f * 0.4663f / 540f;

        [Test]
        public void TheSameShapeWithFewerTrianglesIsOffByNothing()
        {
            var mesh = Model((Box(Vector3.zero, Vector3.one, 12), null), (Box(Vector3.zero, Vector3.one, 3), null));
            var off = Likeness.Off(mesh, Clear);
            Assert.AreEqual(2, off.Length);
            Assert.AreEqual(0f, off[0]);
            Assert.AreEqual(0f, off[1], 0.0005f);
        }

        /// <summary>A drawer that stands open. Without it, whoever looks there sees something ten centimetres further back.</summary>
        [Test]
        public void WithoutADrawerItIsOffByTheLengthOfTheDrawer()
        {
            var cabinet = Box(Vector3.up * 0.7f, new Vector3(0.5f, 1.4f, 0.6f));
            var drawer = Box(new Vector3(0f, 0.9f, -0.35f), new Vector3(0.44f, 0.3f, 0.1f));
            Assert.AreEqual(0.1f, Likeness.Off(Model((cabinet.Concat(drawer), null), (cabinet, null)), Clear)[1], 0.02f);
            Assert.AreEqual(0.1f, Likeness.Off(Model((cabinet, null), (cabinet.Concat(drawer), null)), Clear)[1], 0.02f, "and the same if there is something that shouldn't be");
        }

        /// <summary>The mirror of a car is a thousandth of all one sees. It may go before anything else of its size, but not at once.</summary>
        [Test]
        public void SomethingVerySmallCountsHalf()
        {
            var car = Box(Vector3.up * 0.7f, new Vector3(1.8f, 1.4f, 4.6f));
            var mirror = Box(new Vector3(-0.98f, 1f, -0.8f), new Vector3(0.16f, 0.12f, 0.16f));
            Assert.AreEqual(0.08f, Likeness.Off(Model((car.Concat(mirror), null), (car, null)), Clear)[1], 0.025f);
        }

        /// <summary>The seats in a van without windows.</summary>
        [Test]
        public void WhatNobodySeesDoesNotCountUnlessThereIsAWindow()
        {
            var seat = Box(new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 0.6f, 0.6f));
            var closed = Box(Vector3.up, new Vector3(1.8f, 2f, 3f));
            Assert.AreEqual(0f, Likeness.Off(Model((closed.Concat(seat), null), (closed, null)), Clear)[1], 0.002f);
            var frame = Box(new Vector3(0f, 0.05f, 0f), new Vector3(1.8f, 0.1f, 3f)).Concat(Box(new Vector3(0f, 1.95f, 0f), new Vector3(1.8f, 0.1f, 3f)));
            var glass = Box(Vector3.up, new Vector3(1.8f, 1.8f, 3f));
            Assert.Greater(Likeness.Off(Model((frame.Concat(seat), glass), (frame, glass)), Clear)[1], 0.2f);
        }

        /// <summary>The front of something, made of flat pieces. Each has a colour, and may lie elsewhere on its picture than it should.</summary>
        static Mesh Front(int[] many, params (Rect where, float forward, Color colour, float slipped)[] pieces)
        {
            var corners = pieces.SelectMany(p => new[] { (0f, 0f), (0f, 1f), (1f, 1f), (0f, 0f), (1f, 1f), (1f, 0f) }.Select(c => (at: new Vector2(p.where.x + p.where.width * c.Item1, p.where.y + p.where.height * c.Item2), p))).ToArray();
            var mesh = new Mesh
            {
                vertices = corners.Select(c => new Vector3(c.at.x, c.at.y, -c.p.forward)).ToArray(), colors = corners.Select(c => c.p.colour).ToArray(),
                uv = corners.Select(c => c.at + Vector2.right * c.p.slipped).ToArray(), normals = corners.Select(_ => Vector3.back).ToArray()
            };
            LighterModels.Give(mesh, new[] { many.Select((m, level) => Enumerable.Range(many.Take(level).Sum() * 6, m * 6).ToArray()).ToArray() });
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>SHERIFF on a door is a millimetre thick. Without it nothing has another shape, and still everybody sees that it is gone.</summary>
        [Test]
        public void WritingThatIsGoneIsSeen()
        {
            var door = (new Rect(-0.5f, 0f, 1f, 1f), 0f, Color.white, 0f);
            var word = Enumerable.Range(0, 5).Select(i => (new Rect(-0.4f + i * 0.17f, 0.5f, 0.05f, 0.2f), 0.001f, Color.black, 0f));
            var mesh = Front(new[] { 6, 1 }, word.Prepend(door).Append(door).ToArray());
            Assert.Greater(Likeness.Off(mesh, Clear)[1], 0.05f);
        }

        /// <summary>The lid of a chest may be as flat as before: if the picture on it has slipped, it looks wrong.</summary>
        [Test]
        public void APictureThatHasSlippedIsSeen()
        {
            var place = new Rect(-0.5f, 0f, 1f, 1f);
            float Off(float slipped) => Likeness.Off(Front(new[] { 1, 1 }, (place, 0f, Color.white, 0f), (place, 0f, Color.white, slipped)), Clear)[1];
            Assert.That(Off(0.1f), Is.InRange(0.01f, 0.03f));
            Assert.That(Off(0.4f), Is.InRange(0.04f, 0.12f));
            Assert.AreEqual(0f, Off(0f), 0.001f);
        }

        /// <summary>A board that faces the light, and in its place one that faces away.</summary>
        [Test]
        public void WhatFacesAnotherWayIsSeen()
        {
            var place = new Rect(-0.5f, 0f, 1f, 1f);
            var mesh = Front(new[] { 1, 1 }, (place, 0f, Color.white, 0f), (place, 0f, Color.white, 0f));
            mesh.normals = Enumerable.Range(0, 12).Select(i => i < 6 ? Vector3.back : Vector3.right).ToArray();
            Assert.Greater(Likeness.Off(mesh, Clear)[1], 0.03f);
        }

        /// <summary>A filing cabinet has two thousand triangles, and a hundred would do. Somebody who opens a drawer sees all of them, and from across the street nobody misses them.</summary>
        [Test]
        public void WhatLooksTheSameIsShownFromAFewStepsAway()
        {
            var mesh = Model((Box(Vector3.up, new Vector3(0.6f, 1.4f, 0.6f), 14), null), (Box(Vector3.up, new Vector3(0.6f, 1.4f, 0.6f), 9), null), (Box(Vector3.up, new Vector3(0.6f, 1.4f, 0.6f), 2), null));
            Likeness.Fit(mesh, Clear);
            Assert.AreEqual(12 * 14 * 14, Left(mesh, Shown(mesh, Low * 1.8f)), "a step in front of it, on Low");
            Assert.AreEqual(12 * 2 * 2, Left(mesh, Shown(mesh, Medium * 8f)));
            Assert.AreEqual(12 * 2 * 2, Left(mesh, Shown(mesh, Medium * 100f)));
        }

        /// <summary>Each of them begins where what is wrong with it is no larger than two dots, for the part that is nearest. Never before.</summary>
        [Test]
        public void NobodySeesAVersionBeforeItIsGoodEnough()
        {
            var cabinet = Box(Vector3.up * 0.7f, new Vector3(0.5f, 1.4f, 0.6f), 8);
            var plain = Box(Vector3.up * 0.7f, new Vector3(0.5f, 1.4f, 0.6f), 2);
            var drawer = Box(new Vector3(0f, 0.9f, -0.35f), new Vector3(0.44f, 0.3f, 0.1f), 4);
            var mesh = Model((cabinet.Concat(drawer), null), (plain.Concat(drawer), null), (plain, null));
            var off = Likeness.Off(mesh, Clear);
            int whole = Left(mesh, 0), without = Left(mesh, 2);
            Likeness.Fit(mesh, Clear);
            float half = mesh.bounds.extents.magnitude;
            Assert.AreEqual(3, mesh.lodCount);
            Assert.Greater(Left(mesh, Shown(mesh, Medium * (half + 0.95f * off[2] / Medium))), without, "the drawer is still larger than a dot");
            Assert.AreEqual(without, Left(mesh, Shown(mesh, Medium * (half + 1.6f * off[2] / Medium))));
            Assert.Less(Left(mesh, Shown(mesh, Medium * 10f)), whole / 2);
        }

        /// <summary>The post of a street lamp is thin, and in the simplest version it isn't there any more. A lantern that floats in the air is seen from everywhere.</summary>
        [Test]
        public void AVersionThatFallsApartIsNotUsed()
        {
            var post = Box(Vector3.up * 2f, new Vector3(0.12f, 4f, 0.12f), 10);
            var lantern = Box(Vector3.up * 4.2f, Vector3.one * 0.4f, 10);
            var mesh = Model((post.Concat(lantern), null), (Box(Vector3.up * 2f, new Vector3(0.12f, 4f, 0.12f)).Concat(Box(Vector3.up * 4.2f, Vector3.one * 0.4f, 4)), null), (Box(Vector3.up * 4.2f, Vector3.one * 0.4f), null));
            Likeness.Fit(mesh, Clear);
            for (float far = 2f; far < 300f; far *= 1.1f) Assert.GreaterOrEqual(Left(mesh, Shown(mesh, Low * far)), 12 + 12 * 16, $"from {far:0} m");
            Assert.AreEqual(12 + 12 * 16, Left(mesh, Shown(mesh, Medium * 20f)));
        }

        /// <summary>Each bar that is missing stood right beside one that is still there. All the same, from afar a fence with half of its bars is only half as dark.</summary>
        [Test]
        public void AFenceWithHalfOfItsBarsIsNotTheSameFence()
        {
            IEnumerable<Vector3> Bars(int each) => Enumerable.Range(0, 24).Where(i => i % each == 0).SelectMany(i => Box(new Vector3((i - 11.5f) * 0.06f, 0.6f, 0f), new Vector3(0.03f, 1.2f, 0.03f)));
            var mesh = Model((Bars(1), null), (Bars(2), null));
            Assert.GreaterOrEqual(Likeness.Off(mesh, Clear)[1], mesh.bounds.size.magnitude);
            Likeness.Fit(mesh, Clear);
            for (float far = 2f; far < 250f; far *= 1.1f) Assert.AreEqual(24 * 12, Left(mesh, Shown(mesh, Low * far)), $"from {far:0} m");
        }

        /// <summary>With what Unity really makes of a model: everything still has its place in the file, and the parts stay apart.</summary>
        [Test]
        public void ItWorksWithWhatUnityMakes()
        {
            var ball = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var mesh = new Mesh { vertices = ball.vertices.Concat(ball.vertices.Select(v => v + Vector3.right * 3f)).ToArray(), normals = ball.normals.Concat(ball.normals).ToArray(), subMeshCount = 2 };
            mesh.SetTriangles(ball.triangles, 0);
            mesh.SetTriangles(ball.triangles.Select(i => i + ball.vertexCount).ToArray(), 1);
            MeshLodUtility.GenerateMeshLods(mesh, 6);
            Likeness.Fit(mesh, new[] { false, false });
            Assert.Greater(mesh.lodCount, 1);
            Assert.AreEqual(ball.triangles.Length, mesh.GetTriangles(0).Length);
            var points = mesh.vertices;
            for (int level = 0; level < mesh.lodCount; level++)
                for (int part = 0; part < 2; part++)
                {
                    var its = LighterModels.Corners(mesh, part, level);
                    Assert.AreEqual(mesh.GetLod(part, level).indexCount, its.Length);
                    CollectionAssert.IsNotEmpty(its);
                    foreach (int corner in its) Assert.AreEqual(part, points[corner].x < 1.5f ? 0 : 1, $"part {part} of version {level}");
                }
            Assert.Less(Left(mesh, Shown(mesh, Medium * 40f)), Left(mesh, 0) / 3);
        }
    }
}
