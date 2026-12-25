using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>Puts the forest together: the plants from ArtSource/Blender/forest.py, their material, and pictures of the trees for the distance.</summary>
    static class ForestArt
    {
        const string Folder = "Assets/_Project/Art/Forest";
        const int Pictures = 13;                       // see STACK in forest.py; the last one comes from make_maple_leaves.py
        const int Sides = 8, TileWide = 256, TileHigh = 512;

        class Plant
        {
            public string Name;
            public Forest.Grows Grows = Forest.Grows.Under;
            public float Share, Small = 0.8f, Large = 1.25f, Trunk, Sunk, Shade;
            public bool Far;
        }

        static readonly Plant[] Plants =
        {
            new Plant { Name = "FirTall", Grows = Forest.Grows.AsTree, Share = 1f, Small = 0.82f, Large = 1.38f, Trunk = 0.27f, Sunk = 0.22f, Shade = 0.7f, Far = true },
            new Plant { Name = "FirBroken", Grows = Forest.Grows.AsTree, Share = 0.55f, Small = 0.85f, Large = 1.3f, Trunk = 0.25f, Sunk = 0.22f, Shade = 0.4f, Far = true },
            new Plant { Name = "FirBare", Grows = Forest.Grows.AsTree, Share = 0.30f, Small = 0.8f, Large = 1.25f, Trunk = 0.25f, Sunk = 0.22f, Shade = 0.6f, Far = true },
            new Plant { Name = "FirYoung", Grows = Forest.Grows.AsTree, Share = 0.42f, Small = 0.7f, Large = 1.35f, Trunk = 0.10f, Sunk = 0.1f, Shade = -0.35f, Far = true },
            new Plant { Name = "FirSlim", Grows = Forest.Grows.AsTree, Share = 0.36f, Small = 0.6f, Large = 1.25f, Trunk = 0.09f, Sunk = 0.1f, Shade = -0.35f, Far = true },
            new Plant { Name = "FirSmall", Grows = Forest.Grows.AsTree, Share = 0.36f, Small = 0.45f, Large = 1.05f, Trunk = 0.08f, Sunk = 0.08f, Shade = -0.5f, Far = true },
            new Plant { Name = "Stump", Grows = Forest.Grows.AsTree, Share = 0.07f, Small = 0.6f, Large = 1f, Trunk = 0.5f, Sunk = 0.1f },
            new Plant { Name = "RockA", Grows = Forest.Grows.AsTree, Share = 0.035f, Small = 0.35f, Large = 0.9f, Trunk = 0.95f, Sunk = 0.3f },
            new Plant { Name = "RockB", Grows = Forest.Grows.AsTree, Share = 0.03f, Small = 0.3f, Large = 0.8f, Trunk = 0.85f, Sunk = 0.35f },
            new Plant { Name = "RockC", Grows = Forest.Grows.AsTree, Share = 0.035f, Small = 0.35f, Large = 0.9f, Trunk = 0.85f, Sunk = 0.35f },
            new Plant { Name = "Log", Share = 0.008f, Small = 0.8f, Large = 1.4f, Sunk = 0.06f, Shade = 0.8f },
            new Plant { Name = "Boulder", Share = 0.006f, Small = 0.15f, Large = 0.4f, Sunk = 0.3f },
            new Plant { Name = "Branches", Share = 0.030f, Small = 0.8f, Large = 1.5f, Sunk = 0.02f, Shade = 0.7f },
            new Plant { Name = "FernWide", Share = 0.13f, Small = 0.7f, Large = 1.35f, Sunk = 0.02f, Shade = 0.75f },
            new Plant { Name = "FernTall", Share = 0.11f, Small = 0.7f, Large = 1.4f, Sunk = 0.02f, Shade = 0.75f },
            new Plant { Name = "FernSmall", Share = 0.10f, Small = 0.8f, Large = 1.5f, Sunk = 0.02f, Shade = 0.4f },
            new Plant { Name = "GrassDry", Share = 0.62f, Small = 0.9f, Large = 1.7f, Sunk = 0.02f, Shade = -0.6f },
            new Plant { Name = "GrassReed", Share = 0.34f, Small = 0.9f, Large = 1.6f, Sunk = 0.02f, Shade = -0.75f },
            new Plant { Name = "Herb", Share = 0.05f, Small = 0.8f, Large = 1.3f },
            new Plant { Name = "Weed", Share = 0.07f, Small = 0.8f, Large = 1.4f, Shade = -0.3f },
            // These do not grow by the rules of the others: see Forest.
            new Plant { Name = "MapleOld", Grows = Forest.Grows.AsTree, Small = 0.8f, Large = 1.2f, Trunk = 0.24f, Sunk = 0.08f, Far = true },
            new Plant { Name = "MapleHalfBare", Grows = Forest.Grows.AsTree, Small = 0.75f, Large = 1.2f, Trunk = 0.20f, Sunk = 0.08f, Far = true },
            new Plant { Name = Forest.Fallen },
        };

        public static Forest Add(Transform parent)
        {
            var material = PellLakeArt.LoadOrCreate("Forest", Shader.Find("Drawdown/Forest"));
            material.SetTexture("_ForestColour", PellLakeArt.Stack(Folder + "/ForestColour.png", true, Pictures));
            material.SetTexture("_ForestBumps", PellLakeArt.Stack(Folder + "/ForestBumps.jpg", false, Pictures));
            material.SetFloat("_World", (float)Town.PellLake);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);

            var kinds = Plants.Select(p => new Forest.Kind
            {
                name = p.Name, grows = p.Grows, share = p.Share, size = new Vector2(p.Small, p.Large), trunk = p.Trunk, sunk = p.Sunk, shade = p.Shade,
                near = Shape(p.Name, "Near"), middle = Shape(p.Name, "Middle"), row = -1
            }).ToArray();
            var pictures = TakePictures(kinds.Where((k, i) => Plants[i].Far).ToArray(), material);

            var forest = parent.gameObject.AddComponent<Forest>();
            forest.Configure(kinds, material, pictures, Card(), null);
            Debug.Log($"[Drawdown] {forest.TreeCount} trees and stones planted");
            return forest;
        }

        // Water Street, the green and the church, houses, the school: what somebody planted there once. x, z.
        static readonly Vector2[] Gardens =
        {
            new Vector2(-12.5f, 19.5f), new Vector2(13f, 26f), new Vector2(-13f, 39f), new Vector2(13f, 46f), new Vector2(-14f, 1f), new Vector2(14f, 6f), new Vector2(-15f, 60f),
            new Vector2(-14f, -176f), new Vector2(-33f, -178f), new Vector2(-18f, -197f), new Vector2(-54f, -178f), new Vector2(-77f, -178f), new Vector2(-50f, -131f), new Vector2(62f, -131f),
            new Vector2(34f, -190f), new Vector2(82f, -28f), new Vector2(112f, -26f), new Vector2(96f, -64f), new Vector2(-94f, -28f), new Vector2(204f, -48f)
        };

        /// <summary>Maples where people live, each on the nearest free piece of ground, once everything else stands.</summary>
        public static void PlantMaples(Forest forest)
        {
            Physics.SyncTransforms();
            var spots = new System.Collections.Generic.List<Forest.Spot>();
            for (int i = 0; i < Gardens.Length; i++)
            {
                if (!Free(Gardens[i], out Vector3 at))
                {
                    Debug.Log("[Drawdown] No room for a maple near " + Gardens[i]);
                    continue;
                }
                float size = 0.82f + 0.36f * Mathf.Repeat(i * 0.618f, 1f);
                spots.Add(new Forest.Spot { kind = i % 3 == 2 ? "MapleHalfBare" : "MapleOld", at = at, yaw = i * 137.5f, size = size });
                foreach (Vector3 under in Forest.Under(at, size))
                    if (Physics.Raycast(under + Vector3.up * 1.6f, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y - at.y) < 0.5f && hit.normal.y > 0.96f)
                        spots.Add(new Forest.Spot { kind = Forest.Fallen, at = hit.point, yaw = under.x * 97f, size = 1f });
            }
            forest.PlantAlso(spots.ToArray());
            Debug.Log($"[Drawdown] {spots.Count(s => Forest.IsMaple(s.kind))} maples planted");
        }

        static bool Free(Vector2 wish, out Vector3 found)
        {
            for (int k = 0; k < 90; k++)
            {
                Vector2 q = wish + new Vector2(Mathf.Cos(k * 2.4f), Mathf.Sin(k * 2.4f)) * (0.62f * Mathf.Sqrt(k));
                found = new Vector3(q.x, 0f, q.y);
                float ground = Land.Drawn(q.x, q.y);
                if (Land.RoadEdge(q.x, q.y) < 1.4f || Land.Inshore(q.x, q.y) > -4f || Mathf.Abs(q.x) < 7f && q.y > -240f) continue;
                if (!Physics.Raycast(new Vector3(q.x, ground + 14f, q.y), Vector3.down, out RaycastHit hit, 16f, ~0, QueryTriggerInteraction.Ignore) || hit.point.y > ground + 1f || hit.normal.y < 0.97f) continue;
                found = hit.point;
                if (Physics.CheckCapsule(found + Vector3.up * 0.9f, found + Vector3.up * 3f, 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.CheckSphere(found + Vector3.up * 5f, 2.3f, ~0, QueryTriggerInteraction.Ignore)) continue; // room for its crown
                if (Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(d => (d.transform.position - hit.point).sqrMagnitude < 9f)) continue;
                return true;
            }
            found = default;
            return false;
        }

        public static void Connect(Forest forest) => RecorderSetup.Wire(forest, ("crossing", Object.FindFirstObjectByType<Crossing>()));

        internal static Mesh Shape(string name, string version)
        {
            string path = Folder + "/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new FileNotFoundException("Run ArtSource/Blender/forest.py first", path);
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importNormals != ModelImporterNormals.Import)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.SaveAndReimport();
            }
            var mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(m => m.name.EndsWith(version));
            return mesh != null ? mesh : throw new FileNotFoundException(name + " has no " + version + " version", path);
        }

        static Mesh Card()
        {
            const string path = Folder + "/Card.asset";
            var card = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (card != null) return card;
            card = new Mesh
            {
                name = "Card",
                vertices = new[] { new Vector3(-0.5f, 0f), new Vector3(0.5f, 0f), new Vector3(0.5f, 1f), new Vector3(-0.5f, 1f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            };
            AssetDatabase.CreateAsset(card, path);
            return card;
        }

        /// <summary>Every tree from eight sides on one sheet, a row for each: its colour, and which way its needles face.</summary>
        static Material TakePictures(Forest.Kind[] trees, Material material)
        {
            for (int row = 0; row < trees.Length; row++)
            {
                Bounds b = trees[row].near.bounds;
                float reach = Mathf.Max(Mathf.Max(Mathf.Abs(b.min.x), b.max.x), Mathf.Max(Mathf.Abs(b.min.z), b.max.z));
                trees[row].row = row;
                trees[row].picture = new Vector2(reach * 2.1f, b.max.y * 1.02f);
            }
            var far = PellLakeArt.LoadOrCreate("ForestFar", Shader.Find("Drawdown/ForestFar"));
            far.SetTexture("_Pictures", Sheet(trees, material, 1, "Pictures", true));
            far.SetTexture("_PictureBumps", Sheet(trees, material, 2, "PictureBumps", false));
            far.SetVector("_Sheet", new Vector4(Sides, trees.Length));
            far.SetFloat("_World", (float)Town.PellLake);
            far.SetFloat("_Maples", trees.First(t => Forest.IsMaple(t.name)).row);
            far.enableInstancing = true;
            EditorUtility.SetDirty(far);
            return far;
        }

        static Texture2D Sheet(Forest.Kind[] trees, Material material, int pictureOf, string name, bool colour)
        {
            string path = Folder + "/" + name + ".png";
            int wide = Sides * TileWide, high = trees.Length * TileHigh;
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, colour ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear) { antiAliasing = 8 };
            var work = new CommandBuffer { name = "Pictures of trees" };
            work.SetRenderTarget(target);
            work.ClearRenderTarget(true, true, Color.clear);
            work.SetGlobalFloat("_PictureOf", pictureOf);
            int pass = material.FindPass("Picture");
            for (int row = 0; row < trees.Length; row++)
                for (int side = 0; side < Sides; side++)
                {
                    // Seen from this side, where 0 is in front of the tree (+Z).
                    float angle = side * Mathf.PI * 2f / Sides;
                    Vector2 size = trees[row].picture;
                    Vector3 to = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                    var eye = Matrix4x4.TRS(to * 50f, Quaternion.LookRotation(-to), Vector3.one).inverse;
                    var flip = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));
                    work.SetViewport(new Rect(side * TileWide, high - (row + 1) * TileHigh, TileWide, TileHigh));
                    work.SetViewProjectionMatrices(flip * eye, Matrix4x4.Ortho(-size.x * 0.5f, size.x * 0.5f, 0f, size.y, 1f, 100f));
                    work.DrawMesh(trees[row].near, Matrix4x4.identity, material, 0, pass);
                }
            work.SetGlobalFloat("_PictureOf", 0f);
            Graphics.ExecuteCommandBuffer(work);
            work.Release();

            var before = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(wide, high, TextureFormat.RGBA32, false, !colour);
            image.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            RenderTexture.active = before;
            Object.DestroyImmediate(target);
            image.SetPixels32(Spread(image.GetPixels32(), wide, high, colour));
            byte[] png = image.EncodeToPNG();
            Object.DestroyImmediate(image);
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.sRGBTexture != colour || importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize != 4096)
            {
                importer.sRGBTexture = colour;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 4096;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 2;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Takes the black of the empty background out of the edges, then lets the needles' colour run on into the gaps, so no dark rim shows from afar.</summary>
        static Color32[] Spread(Color32[] pixels, int wide, int high, bool colour)
        {
            var filled = new bool[pixels.Length];
            float bend = colour ? 2.2f : 1f;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                if (c.a == 0) continue;
                filled[i] = true;
                float full = Mathf.Pow(255f / c.a, 1f / bend);
                pixels[i] = new Color32((byte)Mathf.Min(255f, c.r * full), (byte)Mathf.Min(255f, c.g * full), (byte)Mathf.Min(255f, c.b * full), c.a);
            }
            var fresh = new System.Collections.Generic.List<int>();
            for (int pass = 0; pass < 8; pass++)
            {
                fresh.Clear();
                for (int y = 1; y < high - 1; y++)
                    for (int x = 1; x < wide - 1; x++)
                    {
                        int i = y * wide + x;
                        if (filled[i]) continue;
                        int r = 0, g = 0, b = 0, n = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            int j = k == 0 ? i - 1 : k == 1 ? i + 1 : k == 2 ? i - wide : i + wide;
                            if (!filled[j]) continue;
                            r += pixels[j].r;
                            g += pixels[j].g;
                            b += pixels[j].b;
                            n++;
                        }
                        if (n == 0) continue;
                        pixels[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                        fresh.Add(i);
                    }
                foreach (int i in fresh) filled[i] = true;
            }
            return pixels;
        }
    }
}
