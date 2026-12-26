using System.Collections.Generic;
using System.Linq;
using Drawdown.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What a phone leaves out of a house further down the street: only what is narrower than a dot of its screen, or hidden behind something else.</summary>
    public class LighterModelsTests
    {
        const string Models = "Assets/_Project/Art/PellLake/Models/";
        const int Front = 0, Back = 1, Left = 2, Right = 3, Top = 4, Bottom = 5;
        static readonly (Vector3 middle, Vector3 size) Wall = (new Vector3(0f, 1.5f, 0.1f), new Vector3(4f, 3f, 0.2f)); // its front is at zero

        /// <summary>Boxes with six sides each, in the order above. The front is the side one sees looking along z.</summary>
        static (Vector3[] points, int[] corners) Boxes(params (Vector3 middle, Vector3 size)[] boxes)
        {
            var points = new List<Vector3>();
            var corners = new List<int>();
            foreach (var (middle, size) in boxes)
                foreach (var (way, up) in new[] { (Vector3.back, Vector3.up), (Vector3.forward, Vector3.up), (Vector3.left, Vector3.up), (Vector3.right, Vector3.up), (Vector3.up, Vector3.forward), (Vector3.down, Vector3.forward) })
                {
                    Vector3 side = Vector3.Cross(up, way);
                    int first = points.Count;
                    foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) points.Add(middle + Vector3.Scale((way + side * x + up * y) * 0.5f, size));
                    corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
            for (int i = 0; i < corners.Count; i += 3) // looking at it from outside, it has to turn the right way round
            {
                Vector3 a = points[corners[i]], n = Vector3.Cross(points[corners[i + 1]] - a, points[corners[i + 2]] - a);
                if (Vector3.Dot(n, a - boxes[i / 36].middle) < 0f) (corners[i + 1], corners[i + 2]) = (corners[i + 2], corners[i + 1]);
            }
            return (points.ToArray(), corners.ToArray());
        }

        /// <summary>From which size of a dot on each side of each box may be left out. glass: which of the boxes one can look through.</summary>
        static float[][] GoneAt(int glass, params (Vector3 middle, Vector3 size)[] boxes) => GoneAt(glass, p => p, boxes);

        static float[][] GoneAt(int glass, System.Func<Vector3, Vector3> bent, params (Vector3 middle, Vector3 size)[] boxes)
        {
            var (points, corners) = Boxes(boxes);
            points = points.Select(bent).ToArray();
            var clear = Enumerable.Range(0, corners.Length / 3).Select(i => i / 12 == glass).ToArray();
            var gone = LighterModels.GoneAt(points, corners, clear);
            return Enumerable.Range(0, boxes.Length).Select(b => Enumerable.Range(0, 6).Select(s => Mathf.Max(gone[b * 12 + s * 2], gone[b * 12 + s * 2 + 1])).ToArray()).ToArray();
        }

        [Test]
        public void OfABoardOnAWallNobodyMissesTheBackAndFromAfarNobodyMissesItsEdges()
        {
            var board = GoneAt(-1, Wall, (new Vector3(0f, 1.5f, -0.02f), new Vector3(3f, 0.16f, 0.04f)))[1];
            Assert.AreEqual(0f, board[Back], "it lies on the wall");
            foreach (int edge in new[] { Left, Right }) Assert.AreEqual(0.04f, board[edge], 0.008f, $"edge {edge}");
            foreach (int edge in new[] { Top, Bottom }) Assert.That(board[edge], Is.InRange(0.001f, 0.048f), $"edge {edge}: only seen from a hill, and by somebody who lies on the ground");
            Assert.Greater(board[Front], 1f);
        }

        /// <summary>No board here is quite straight, and most of them are far from the middle of their house.</summary>
        [TestCase(0.0002f)]
        [TestCase(0.004f)]
        public void ACrookedBoardFarFromTheMiddleIsSeenJustAsWell(float crooked)
        {
            var turned = Quaternion.Euler(2f, 41f, 1f);
            var board = GoneAt(-1, p => turned * (p + new Vector3(15f, 2f, -9f) + Vector3.back * (p.z < 0f ? crooked * Mathf.Sin(p.x * 7f + p.y * 40f) : 0f)), Wall, (new Vector3(0f, 1.5f, -0.02f), new Vector3(3f, 0.16f, 0.04f)))[1];
            Assert.Greater(board[Front], 1f);
            Assert.AreEqual(0f, board[Back]);
            foreach (int edge in new[] { Left, Right, Top, Bottom }) Assert.That(board[edge], Is.InRange(0.001f, 0.055f), $"edge {edge}");
        }

        [Test]
        public void OfAStoneInAWallOnlyCountsWhatStandsOut()
        {
            var stone = GoneAt(-1, Wall, (new Vector3(0f, 1f, 0.06f), new Vector3(0.35f, 0.28f, 0.18f)))[1]; // three centimetres of eighteen
            Assert.AreEqual(0f, stone[Back]);
            foreach (int edge in new[] { Left, Right, Top, Bottom }) Assert.That(stone[edge], Is.InRange(0.001f, 0.05f), $"edge {edge}");
            Assert.Greater(stone[Left], 0.02f);
            Assert.Greater(stone[Front], 0.3f);
        }

        [Test]
        public void ASmallThingInARoomGoesAllAtOnceButInTheOpenSomethingOfItStays()
        {
            var tin = (new Vector3(1.2f, 0.05f, 2.7f), new Vector3(0.07f, 0.1f, 0.07f));
            foreach (float side in GoneAt(-1, Room(0.9f).Take(7).Append(tin).ToArray())[7]) Assert.LessOrEqual(side, 0.13f);
            Assert.Greater(GoneAt(-1, tin)[0].Max(), 1f);
        }

        /// <summary>Every brick of it is narrower than a dot from far away. The chimney isn't.</summary>
        [Test]
        public void AChimneyOfSmallBricksStaysAChimney()
        {
            var bricks = new List<(Vector3 middle, Vector3 size)>();
            for (float y = 0.03f; y < 1.2f; y += 0.06f)
                foreach (float side in new[] { -0.25f, 0.25f })
                {
                    foreach (float x in new[] { -0.2f, 0f, 0.2f }) bricks.Add((new Vector3(x, y, side), new Vector3(0.19f, 0.05f, 0.1f)));
                    foreach (float z in new[] { -0.1f, 0.1f }) bricks.Add((new Vector3(side, y, z), new Vector3(0.1f, 0.05f, 0.19f)));
                }
            var gone = GoneAt(-1, bricks.Append((new Vector3(0f, 0.6f, 0f), new Vector3(0.58f, 1.2f, 0.58f))).ToArray()); // with mortar between them
            for (int i = 0; i < bricks.Count; i++)
            {
                int outside = bricks[i].size.x > 0.15f ? bricks[i].middle.z < 0f ? Front : Back : bricks[i].middle.x < 0f ? Left : Right;
                Assert.Greater(gone[i][outside], 1f, $"the brick at {bricks[i].middle}");
            }
        }

        [Test]
        public void AThinPoleStaysUntilItIsOnlyHalfADotWide()
        {
            var pole = GoneAt(-1, (Vector3.up * 1.5f, new Vector3(0.05f, 3f, 0.05f)))[0];
            foreach (int side in new[] { Front, Back, Left, Right }) Assert.GreaterOrEqual(pole[side], 0.095f);
            Assert.Greater(pole.Max(), 2.5f, "something of it is always there");
        }

        static readonly (Vector3, Vector3) Floor = (Vector3.down * 0.05f, new Vector3(4f, 0.1f, 4f)), Ceiling = (Vector3.up * 3.05f, new Vector3(4f, 0.1f, 4f));

        /// <summary>In the sheriff's cell two grids meet, and each brings the bar in the corner.</summary>
        [Test]
        public void TwoBarsAtTheSamePlaceAreNotBothForgotten()
        {
            var bar = (Vector3.up * 1.5f, new Vector3(0.03f, 3.1f, 0.03f));
            var both = GoneAt(-1, bar, bar, Floor, Ceiling);
            foreach (int side in new[] { Front, Back, Left, Right }) Assert.Greater(Mathf.Max(both[0][side], both[1][side]), 0.05f, $"side {side}");
        }

        /// <summary>Light would shine through between two boards if their edges were missing, even where they nearly touch.</summary>
        [TestCase(0.01f)]
        [TestCase(0.0015f)]
        public void TheEdgesBetweenTwoBoardsAreThereForWhoeverStandsInFrontOfThem(float gap)
        {
            var boards = GoneAt(-1, (new Vector3(-0.1f - gap * 0.5f, 1.5f, 0f), new Vector3(0.2f, 3f, 0.02f)), (new Vector3(0.1f + gap * 0.5f, 1.5f, 0f), new Vector3(0.2f, 3f, 0.02f)), Floor, Ceiling);
            Assert.Greater(boards[0][Right], 0f);
            Assert.Greater(boards[1][Left], 0f);
        }

        /// <summary>The wall of a cabin has two layers. Of the second one there is only a strip to be seen, as narrow as a knife. But where it is missing, the day shines in.</summary>
        [Test]
        public void AStripBehindAGapCanBeSeen()
        {
            const float Gap = 0.004f;
            var behind = GoneAt(-1, Floor, Ceiling, (new Vector3(-0.6f - Gap * 0.5f, 1.5f, 0f), new Vector3(1.2f, 3f, 0.02f)), (new Vector3(0.6f + Gap * 0.5f, 1.5f, 0f), new Vector3(1.2f, 3f, 0.02f)), (new Vector3(0.03f, 1.5f, 0.03f), new Vector3(2.2f, 3f, 0.03f)))[4];
            Assert.Greater(behind[Front], 0f);
        }

        /// <summary>A window in a wall. The frame reaches all the way through it, and is deeper than it is wide.</summary>
        [Test]
        public void OfAWindowFrameTheSideTowardsTheStreetStays()
        {
            var frame = GoneAt(-1, (new Vector3(-1.5f, 1.5f, 0.1f), new Vector3(2f, 3f, 0.2f)), (new Vector3(1.5f, 1.5f, 0.1f), new Vector3(2f, 3f, 0.2f)), (new Vector3(0f, 0.5f, 0.1f), new Vector3(1f, 1f, 0.2f)), (new Vector3(0f, 2.6f, 0.1f), new Vector3(1f, 0.8f, 0.2f)),
                (new Vector3(-0.46f, 1.6f, 0.1f), new Vector3(0.08f, 1.2f, 0.26f)), (new Vector3(0f, 1.5f, 2.1f), new Vector3(5f, 3f, 0.1f)), (new Vector3(-2.45f, 1.5f, 1.1f), new Vector3(0.1f, 3f, 2f)), (new Vector3(2.45f, 1.5f, 1.1f), new Vector3(0.1f, 3f, 2f)))[4];
            Assert.Greater(frame[Front], 1f);
            Assert.Less(frame[Right], 0.6f);
        }

        /// <summary>From the street nobody sees the top of a wall, only how high its edge is.</summary>
        [Test]
        public void OfTheStoneOnTopOfAWallTheSideTowardsTheStreetStays()
        {
            var stone = GoneAt(-1, (new Vector3(0f, 3f, 0.15f), new Vector3(6f, 6f, 0.3f)), (new Vector3(0f, 6.05f, 0.15f), new Vector3(6.1f, 0.1f, 0.4f)))[1];
            Assert.Greater(stone[Front], 1f);
            Assert.Greater(stone[Back], 1f);
        }

        /// <summary>Behind the edge of a board on a wall there is the wall. Behind the edge of a roof there is the sky, and that is bright.</summary>
        [Test]
        public void WhereTheSkyWouldShineThroughAnEdgeStaysFourTimesAsLong()
        {
            var turned = Quaternion.Euler(-40f, 0f, 0f);
            var roof = GoneAt(-1, p => turned * p + Vector3.up * 4f, (Vector3.zero, new Vector3(3f, 0.04f, 1f)))[0];
            Assert.AreEqual(0.16f, roof[Front], 0.03f);
            Assert.Greater(roof[Top], 1f);
        }

        /// <summary>A house stands on posts, and the wind blows through under it. But nobody ever lies there and looks up.</summary>
        [Test]
        public void WhatCanOnlyBeSeenFromUnderTheHouseGoesFirst()
        {
            var floor = (new Vector3(0f, 0.6f, 0f), new Vector3(5f, 0.1f, 5f));
            var beam = GoneAt(-1, floor, (new Vector3(0f, 0.45f, 0f), new Vector3(4f, 0.2f, 0.2f)))[1];
            Assert.That(beam[Bottom], Is.InRange(0.0001f, LighterModels.First), "it is there, but only for somebody close by");
            Assert.AreEqual(0f, beam[Top]);
        }

        /// <summary>A small room of thick boards. open: how wide the gap in its front is.</summary>
        static (Vector3 middle, Vector3 size)[] Room(float open) => new[]
        {
            (new Vector3(0f, -0.05f, 1.5f), new Vector3(3.2f, 0.1f, 3.2f)), (new Vector3(0f, 2.55f, 1.5f), new Vector3(3.2f, 0.1f, 3.2f)), // floor and ceiling
            (new Vector3(-1.55f, 1.25f, 1.5f), new Vector3(0.1f, 2.5f, 3.2f)), (new Vector3(1.55f, 1.25f, 1.5f), new Vector3(0.1f, 2.5f, 3.2f)), (new Vector3(0f, 1.25f, 3.05f), new Vector3(3f, 2.5f, 0.1f)),
            (new Vector3(-0.75f - open * 0.25f, 1.25f, -0.05f), new Vector3(1.5f - open * 0.5f, 2.5f, 0.1f)), (new Vector3(0.75f + open * 0.25f, 1.25f, -0.05f), new Vector3(1.5f - open * 0.5f, 2.5f, 0.1f)),
            (new Vector3(1.2f, 0.2f, 2.7f), new Vector3(0.4f, 0.4f, 0.4f)), // a box in the far corner
        };

        [Test]
        public void WhatIsInAClosedRoomIsNeverSeen() => Assert.AreEqual(0f, GoneAt(-1, Room(0f))[7].Max());

        [Test]
        public void WhatIsInARoomWithAnOpenDoorIsSeen() => Assert.Greater(GoneAt(-1, Room(0.9f))[7][Front], 0f);

        [Test]
        public void WhatIsBehindAWindowIsSeen()
        {
            var pane = (new Vector3(0f, 1.25f, -0.05f), new Vector3(0.9f, 2.5f, 0.02f));
            Assert.Greater(GoneAt(8, Room(0.9f).Append(pane).ToArray())[7][Front], 0f, "glass");
            Assert.AreEqual(0f, GoneAt(-1, Room(0.9f).Append(pane).ToArray())[7][Front], "a board");
        }

        static Mesh Built(params (Vector3 middle, Vector3 size)[] boxes)
        {
            var (points, corners) = Boxes(boxes);
            var mesh = new Mesh { vertices = points, triangles = corners };
            mesh.RecalculateNormals();
            return mesh;
        }

        static int[] LeftOver(Mesh mesh) => Enumerable.Range(0, mesh.lodCount).Select(level => Enumerable.Range(0, mesh.subMeshCount).Sum(part => (int)mesh.GetLod(part, level).indexCount / 3)).ToArray();

        /// <summary>What nobody can ever see is never drawn, not even close by. From further away each version leaves out more.</summary>
        [Test]
        public void EachSimplerOneIsWithoutMore()
        {
            var mesh = Built((new Vector3(0f, 1.5f, 0.08f), new Vector3(4f, 3f, 0.16f)), (new Vector3(0f, 1.5f, -0.02f), new Vector3(3f, 0.16f, 0.04f)), (new Vector3(1f, 0.5f, -0.04f), Vector3.one * 0.08f));
            Assert.IsTrue(LighterModels.Make(mesh, new[] { false }));
            Assert.AreEqual(LighterModels.Simpler + 1, mesh.lodCount);
            var left = LeftOver(mesh);
            Assert.AreEqual(36 - 2 - 2, left[0], "without the two backs that touch the wall");
            Assert.AreEqual(left[0], mesh.triangles.Length / 3);
            for (int level = 1; level < left.Length; level++) Assert.LessOrEqual(left[level], left[level - 1]);
            Assert.AreEqual(12, left[4], "a dot is nineteen centimetres now: four sides of the wall, and the fronts of the two others");
        }

        /// <summary>How large one dot is at a distance of one metre, for the camera of the game.</summary>
        static float Dot(float lines, float threshold = 2f) => threshold * 2f * Mathf.Tan(25f * Mathf.Deg2Rad) / lines;

        /// <summary>Unity's own way to choose, as measured with a camera. dot: how large one is at the middle of the thing.</summary>
        static int Shown(Mesh mesh, float dot) => Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(dot / mesh.bounds.size.magnitude, 2f) * mesh.lodSelectionCurve.lodSlope + mesh.lodSelectionCurve.lodBias), 0, mesh.lodCount - 1);

        /// <summary>Unity measures to the middle of a thing. Somebody who stands in front of one end of something long is far away from there, and still sees every nail.</summary>
        [TestCase(1f)]
        [TestCase(12f)]
        [TestCase(150f)]
        public void WhichOneIsShownDependsOnHowFarTheNearestPartOfItIs(float wide)
        {
            var mesh = Built((new Vector3(0f, 1.5f, 0.1f), new Vector3(wide, 3f, 0.2f)), (new Vector3(0f, 1.5f, -0.02f), new Vector3(wide * 0.8f, 0.16f, 0.04f)));
            Assert.IsTrue(LighterModels.Make(mesh, new[] { false }));
            float half = mesh.bounds.extents.magnitude;
            Assert.AreEqual(0, Shown(mesh, Dot(720f, 3f) * (half + 0.5f)), "right in front of it, on the simplest phone");
            for (int level = 1; level <= LighterModels.Simpler; level++)
            {
                float far = LighterModels.First * Mathf.Pow(2f, level - 1) / Dot(1080f);
                Assert.Less(Shown(mesh, Dot(1080f) * (half + far * 0.97f)), level, $"nobody may see level {level} too early");
            }
            Assert.AreEqual(LighterModels.Simpler, Shown(mesh, Dot(1080f) * Mathf.Max(half + 120f, half * 5f)), "far away");
        }

        [Test]
        public void ARoundThingIsLeftToUnity()
        {
            var ball = Object.Instantiate(Resources.GetBuiltinResource<Mesh>("Sphere.fbx"));
            int before = ball.lodCount;
            Assert.IsFalse(LighterModels.Make(ball, new[] { false }));
            Assert.AreEqual(before, ball.lodCount);
        }

        /// <summary>The mud of a whole lake: nobody has to look at each of its hundred thousand sides to know that it isn't built of pieces.</summary>
        [Test]
        public void SomethingLargeAndCarvedIsLeftToUnityAtOnce()
        {
            const int Wide = 220;
            var points = Enumerable.Range(0, (Wide + 1) * (Wide + 1)).Select(i => new Vector3(i % (Wide + 1), Mathf.Sin(i * 0.7f) * 0.3f, i / (Wide + 1))).ToArray();
            var corners = Enumerable.Range(0, Wide * Wide).Select(i => i / Wide * (Wide + 1) + i % Wide).SelectMany(a => new[] { a, a + Wide + 1, a + 1, a + 1, a + Wide + 1, a + Wide + 2 }).ToArray();
            var mud = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = points, triangles = corners };
            LighterModels.Make(Built(Wall), new[] { false }); // the first time everything is made ready for it
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Assert.IsFalse(LighterModels.Make(mud, new[] { false }));
            Assert.Less(clock.Elapsed.TotalSeconds, 1.5);
        }

        /// <summary>Once with everything and once without what is said to be hidden, from all round and from inside the rooms: it has to be the same picture.</summary>
        [TestCase("HouseA", 16)]
        [TestCase("Church", 16)]
        [TestCase("Hardware", 16)]
        [TestCase("DamTunnels", 24)] // there is nothing but rock around it
        public void NobodyCanFindWhatIsHidden(string name, int indoors)
        {
            var (drawn, mesh, eye) = OnStage(name);
            var whole = drawn.GetComponent<MeshFilter>().sharedMesh;
            Random.InitState(7);
            var spots = WhereOneCanBe(drawn).OrderBy(_ => Random.value).ToArray();
            spots = spots.Where(s => s.indoors).Take(indoors).Concat(spots.Where(s => !s.indoors).Take(24 - indoors)).ToArray();
            Assert.AreEqual(24, spots.Length);
            int off = 0, all = 0;
            foreach (var (place, covered) in spots)
            {
                eye.transform.position = place;
                if (covered) eye.transform.rotation = Quaternion.Euler(Random.Range(-15f, 25f), Random.value * 360f, 0f);
                else eye.transform.LookAt(drawn.bounds.center);
                drawn.GetComponent<MeshFilter>().sharedMesh = whole;
                var before = Picture(eye);
                drawn.GetComponent<MeshFilter>().sharedMesh = mesh;
                drawn.forceMeshLod = 0;
                var after = Picture(eye);
                off += before.Where((dot, i) => Off(dot, after[i]) > 24).Count();
                all += before.Length;
            }
            TestContext.WriteLine($"{name}: {off} of {all} dots, {whole.triangles.Length / 3} triangles, {mesh.triangles.Length / 3} of them can be seen");
            Assert.LessOrEqual(off, all * 0.0001f, "one in ten thousand");
        }

        /// <summary>All the places in and around a building that something as large as a hand can get to from outside, through doors, windows and gaps.</summary>
        static List<(Vector3 place, bool indoors)> WhereOneCanBe(MeshRenderer building)
        {
            var whole = building.GetComponent<MeshFilter>().sharedMesh;
            var solid = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = whole.vertices };
            solid.triangles = Enumerable.Range(0, whole.subMeshCount).Where(p => !LighterModels.IsGlass(building.sharedMaterials[p])).SelectMany(p => whole.GetTriangles(p)).ToArray();
            var body = new GameObject("solid", typeof(MeshCollider)).GetComponent<MeshCollider>();
            body.transform.SetPositionAndRotation(building.transform.position, building.transform.rotation);
            body.transform.localScale = building.transform.lossyScale;
            body.sharedMesh = solid;
            Physics.SyncTransforms();
            var box = building.bounds;
            box.Expand(2f);
            float step = Mathf.Max(0.4f, Mathf.Pow(box.size.x * box.size.y * box.size.z / 60000f, 1f / 3f));
            var cells = Vector3Int.CeilToInt(box.size / step);
            Vector3 At(Vector3Int cell) => box.min + (Vector3)cell * step;
            var known = new HashSet<Vector3Int> { Vector3Int.zero };
            var waiting = new Queue<Vector3Int>(known);
            var places = new List<(Vector3, bool)>();
            while (waiting.Count > 0)
            {
                var cell = waiting.Dequeue();
                bool covered = Physics.Raycast(At(cell), Vector3.up, 30f) && Physics.Raycast(At(cell), Vector3.down, 30f);
                if (covered || At(cell).y > building.bounds.min.y + 1f && At(cell).y < building.bounds.min.y + 3f) places.Add((At(cell), covered));
                foreach (var way in new[] { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, Vector3Int.forward, Vector3Int.back })
                {
                    var next = cell + way;
                    if (next.x < 0 || next.y < 0 || next.z < 0 || next.x > cells.x || next.y > cells.y || next.z > cells.z || known.Contains(next)) continue;
                    if (Physics.SphereCast(At(cell), 0.12f, way, out _, step) || Physics.CheckSphere(At(next), 0.12f)) continue;
                    known.Add(next);
                    waiting.Enqueue(next);
                }
            }
            Object.DestroyImmediate(body.gameObject);
            return places;
        }

        static RenderTexture paper;
        static Texture2D read;

        [OneTimeSetUp]
        public void GetPaper()
        {
            paper = new RenderTexture(1920, 1080, 24) { antiAliasing = 4, hideFlags = HideFlags.HideAndDontSave }; // or it goes with the scene
            read = new Texture2D(1920, 1080, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
        }

        [OneTimeTearDown]
        public void PutPaperAway()
        {
            paper.Release();
            Object.DestroyImmediate(read);
        }

        static Color32[] Picture(Camera eye)
        {
            eye.targetTexture = paper;
            eye.Render();
            RenderTexture.active = paper;
            read.ReadPixels(new Rect(0f, 0f, 1920f, 1080f), 0, 0);
            RenderTexture.active = null;
            eye.targetTexture = null;
            return read.GetPixels32();
        }

        static int Off(Color32 a, Color32 b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)));

        /// <summary>A building alone under the sun, a lighter copy of its model, and somebody to look at it.</summary>
        static (MeshRenderer drawn, Mesh lighter, Camera eye) OnStage(string name)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var it = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + ".fbx"));
            var drawn = it.GetComponentInChildren<MeshRenderer>();
            var mesh = Object.Instantiate(drawn.GetComponent<MeshFilter>().sharedMesh);
            Assert.IsTrue(LighterModels.Make(mesh, drawn.sharedMaterials.Select(LighterModels.IsGlass).ToArray()), "it is one of those that are built of pieces");
            var sun = new GameObject("sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(28f, 35f, 0f);
            var eye = new GameObject("eye", typeof(Camera)).GetComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.magenta;
            eye.fieldOfView = 50f;
            eye.nearClipPlane = 0.05f;
            return (drawn, mesh, eye);
        }

        /// <summary>Real buildings, seen with a phone's own rule for how large a dot may be: once as they are, once as the phone shows them.</summary>
        [TestCase("HouseA", 0.42f)]
        [TestCase("Church", 0.38f)]
        [TestCase("Hardware", 0.12f)]
        [TestCase("BoatKennel", 0.55f)]
        public void FromAfarABuildingLooksTheSameWithFarFewerTriangles(string name, float most)
        {
            var (drawn, mesh, eye) = OnStage(name);
            var whole = drawn.GetComponent<MeshFilter>().sharedMesh;
            var left = LeftOver(mesh);
            float before = QualitySettings.meshLodThreshold, size = mesh.bounds.size.magnitude;
            var said = new List<string>();
            try
            {
                QualitySettings.meshLodThreshold = 2f; // two of the 1080 lines of the screen
                for (int level = 1; level <= LighterModels.Simpler; level++)
                {
                    // Right where it begins, there it is the hardest.
                    float far = size / Dot(1080f) * Mathf.Pow(2f, (level - mesh.lodSelectionCurve.lodBias) / mesh.lodSelectionCurve.lodSlope) * 1.02f;
                    Assert.AreEqual(level, Shown(mesh, Dot(1080f) * far));
                    Vector3 middle = drawn.bounds.center;
                    eye.transform.position = new Vector3(middle.x, 1.7f, middle.z) + Quaternion.Euler(0f, 215f, 0f) * Vector3.forward * Mathf.Sqrt(far * far - (middle.y - 1.7f) * (middle.y - 1.7f));
                    eye.transform.LookAt(drawn.bounds.center);
                    drawn.GetComponent<MeshFilter>().sharedMesh = whole;
                    var asItIs = Picture(eye);
                    drawn.GetComponent<MeshFilter>().sharedMesh = mesh;
                    drawn.forceMeshLod = -1;
                    var lighter = Picture(eye);
                    int its = 0, off = 0;
                    double light = 0, lightLater = 0;
                    for (int i = 0; i < asItIs.Length; i++)
                    {
                        Color32 a = asItIs[i], b = lighter[i];
                        if (Off(a, Color.magenta) < 15 && Off(b, Color.magenta) < 15) continue; // the empty air around it
                        its++;
                        light += a.r + a.g + a.b;
                        lightLater += b.r + b.g + b.b;
                        if (Off(a, b) > 24) off++;
                    }
                    said.Add($"{name} {level} from {far:0} m: {100f * off / its:0.0} % of its {its} dots look different, light {100 * (lightLater / light - 1):+0.0;-0.0} %");
                    Assert.Less(off, its * 0.025f, said[^1]);
                    Assert.AreEqual(1.0, lightLater / light, 0.015, said[^1]);
                }
                Assert.LessOrEqual(left[^1], whole.triangles.Length / 3 * most, "far away there isn't much of it left");
            }
            finally
            {
                QualitySettings.meshLodThreshold = before;
                TestContext.WriteLine(string.Join("\n", said) + $"\n{name}: {whole.triangles.Length / 3} triangles, " + string.Join(" ", left));
            }
        }
    }
}
