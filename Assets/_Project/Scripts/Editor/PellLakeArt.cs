using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>Brings the Blender models into Unity with the town's shared materials.</summary>
    public static class PellLakeArt
    {
        const string Root = "Assets/_Project/Art/PellLake";
        static readonly Color Amber = new Color(1f, 0.38f, 0.10f);
        static readonly Color OldPellGreen = new Color(0.17f, 1f, 0.48f);
        static readonly Color RedNeon = new Color(1.5f, 0.10f, 0.05f), BlueNeon = new Color(0.10f, 0.32f, 1.7f); // only on signs in Main Street

        public static GameObject Place(string model, Transform parent, Vector3 position, float yaw, Surface surface = Surface.Road)
        {
            string path = Root + "/Models/" + model + ".fbx";
            PrepareImport(path);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new System.IO.FileNotFoundException("Export it from Blender first", path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * asset.transform.rotation);
            if (surface != Surface.Road)
                foreach (var collider in instance.GetComponentsInChildren<Collider>())
                    collider.gameObject.AddComponent<SurfaceTag>().surface = surface;
            return instance;
        }

        /// <summary>A model with bones. The moves come along as clips; nothing on it blocks the player.</summary>
        public static GameObject PlaceAnimated(string model, Transform parent, params string[] looping)
        {
            string path = Root + "/Models/" + model + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            // The usual brush marks would crawl over a moving animal, so its paint is plain.
            var fur = LoadOrCreate("Fur", Shader.Find("Drawdown/Painted"));
            fur.SetColor("_Tint", new Color(1.12f, 1.12f, 1.12f));
            fur.SetFloat("_Brush", 0f);
            fur.SetFloat("_World", (float)Town.PellLake); // Bosun; the Lamplighter gets its own
            EditorUtility.SetDirty(fur);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Painted"), fur);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Glass"), Paint("Glass", Town.PellLake));
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                clip.loopTime = looping.Contains(clip.name);
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            return instance;
        }

        public static AnimationClip Clip(string model, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(Root + "/Models/" + model + ".fbx").OfType<AnimationClip>().First(c => c.name == name);

        static void PrepareImport(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            // The recorder goes with her, so it is made of something that is there in both towns.
            string file = System.IO.Path.GetFileName(path);
            Town town = file.StartsWith("LowTown") ? Town.LowTown : file.StartsWith("Tape") ? Town.Both : Town.PellLake;
            var wanted = Paints.ToDictionary(p => p, p => Paint(p, town));
            if (file.StartsWith("LowTownCoat")) wanted["Coats"] = Coats();
            var notes = AssetDatabase.LoadAssetAtPath<TextAsset>(System.IO.Path.ChangeExtension(path, ".json"));
            if (notes != null)
                foreach (string cover in JsonUtility.FromJson<Covered>(notes.text).covers) wanted[cover] = Cover(cover);
            var current = importer.GetExternalObjectMap();
            bool upToDate = importer.addCollider && wanted.All(w =>
                current.TryGetValue(new AssetImporter.SourceAssetIdentifier(typeof(Material), w.Key), out var m) && m == w.Value);
            if (upToDate) return;

            foreach (var pair in wanted)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            importer.addCollider = true;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }

        [System.Serializable] class Covered { public string[] covers = new string[0]; }

        const string Inside = "Assets/_Project/Art/Inside/";

        /// <summary>Wallpaper, carpet, a rug or a poster: a picture of its own instead of a colour. Shadow and dirt are still in the corners of the model. kit.py calls them COVERS.</summary>
        static Material Cover(string name)
        {
            var material = MaterialAt(Inside + name + ".mat", Shader.Find("Drawdown/Lifelike"));
            bool shade = name == "LampShade", floor = name == "Lino" || name == "Carpet" || name.StartsWith("Rug");
            if (!shade) material.SetTexture("_BaseMap", Flat(Inside + name + ".jpg", false));
            if (name == "Lino" || name == "Carpet") material.SetTexture("_BumpMap", Flat(Inside + name + "_Normal.jpg", true));
            material.SetFloat("_Smoothness", name == "Lino" ? 0.62f : name == "Posters" ? 0.42f : name == "Mirrors" ? 0.88f : floor || shade ? 0.05f : 0.22f);
            material.SetFloat("_Kinds", 0.4f);
            material.SetColor("_Emission", shade ? new Color(1f, 0.60f, 0.27f) : Color.black);
            material.SetFloat("_Glow", shade ? 1.5f : 0f);
            material.SetFloat("_World", (float)Town.PellLake);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D Flat(string path, bool bumps)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new System.IO.FileNotFoundException("Run ArtSource/Materials/make_insides.py first", path);
            if (importer.anisoLevel != 8 || bumps && importer.textureType != TextureImporterType.NormalMap)
            {
                if (bumps) importer.textureType = TextureImporterType.NormalMap;
                importer.anisoLevel = 8; // one looks along walls and floors
                importer.filterMode = FilterMode.Trilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static readonly string[] Paints = { "Painted", "Glow", "OldGlow", "Glass", "NeonRed", "NeonBlue" };

        /// <summary>One of the materials the Blender models use, as it is in one town. It is only drawn there.</summary>
        public static Material Paint(string kind, Town town)
        {
            var material = LoadOrCreate((town == Town.LowTown ? "Low" : town == Town.Both ? "Any" : "") + kind, Shader.Find("Drawdown/Painted"));
            material.shader = Shader.Find("Drawdown/Painted");
            material.SetFloat("_World", (float)town);
            bool paint = kind == "Painted", glass = kind == "Glass";
            material.SetColor("_Tint", paint ? new Color(1.12f, 1.12f, 1.12f) : glass ? new Color(0.05f, 0.07f, 0.08f) : Color.black);
            material.SetColor("_Emission", kind == "Glow" ? Amber * 1.15f : kind == "OldGlow" ? OldPellGreen * (town == Town.LowTown ? 1.8f : 1f) : kind == "NeonRed" ? RedNeon : kind == "NeonBlue" ? BlueNeon : Color.black);
            material.SetFloat("_Smoothness", glass ? 0.9f : paint ? town == Town.LowTown ? 0.42f : 0.12f : 0.1f); // it was raining
            material.SetFloat("_Paint", paint ? 1f : 0f);
            material.SetFloat("_Brush", paint ? 0.10f : 0f);
            material.SetFloat("_Scan", paint ? 1f : 0f);
            if (paint)
                foreach (string part in new[] { "Colour", "Normal", "Mask" })
                    material.SetTexture("_Surface" + part, Scans("Surface", part, ScannedSurfaces));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>How many scanned surfaces are packed on top of each other: the list in ArtSource/Materials/make_surfaces.py.</summary>
        public const int ScannedSurfaces = 15;

        /// <summary>The scanned surfaces, one below the other in a tall picture, read as a stack of separate ones.</summary>
        public static Texture2DArray Scans(string set, string part, int layers) => Stack(Root + "/Surfaces/" + set + part + ".jpg", part == "Colour", layers);

        /// <summary>One tall picture, read as a stack of square ones.</summary>
        public static Texture2DArray Stack(string path, bool colour, int layers)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new System.IO.FileNotFoundException("Run the scripts in ArtSource/Materials first", path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (importer.textureShape != TextureImporterShape.Texture2DArray || settings.flipbookRows != layers || importer.maxTextureSize != 16384)
            {
                settings.textureShape = TextureImporterShape.Texture2DArray;
                settings.flipbookColumns = 1;
                settings.flipbookRows = layers;
                settings.sRGBTexture = colour;
                settings.mipmapEnabled = true;
                settings.wrapMode = TextureWrapMode.Repeat;
                settings.filterMode = FilterMode.Trilinear;
                settings.aniso = 8;
                importer.SetTextureSettings(settings);
                importer.maxTextureSize = 16384;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
        }

        /// <summary>Real cloth from photographs, drained of its warmth.</summary>
        static Material Coats()
        {
            const string picture = Root + "/LowTownCoats.png";
            var material = LoadOrCreate("LowCoats", Shader.Find("Drawdown/Painted"));
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
            if (texture == null) throw new System.IO.FileNotFoundException("Run ArtSource/Blender/coats.py first", picture);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_World", (float)Town.LowTown);
            material.SetFloat("_Smoothness", 0.35f);
            material.SetFloat("_Brush", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A photograph of the whole sky, laid out flat.</summary>
        internal static void AllTheWayRound(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.maxTextureSize != 4096 || importer.wrapModeV != TextureWrapMode.Clamp)
            {
                importer.maxTextureSize = 4096;
                importer.mipmapEnabled = false;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        /// <summary>The same as it shows in puddles and window panes.</summary>
        internal static void AsReflections(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureShape != TextureImporterShape.TextureCube)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.textureShape = TextureImporterShape.TextureCube;
                settings.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
                settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                settings.mipmapEnabled = true;
                settings.seamlessCubemap = true;
                importer.SetTextureSettings(settings);
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }
        }

        /// <summary>The photographed evening: what the sky shows, and what puddles and window panes show of it.</summary>
        public static (Material sky, Cubemap reflections) Evening()
        {
            string photo = Root + "/Surfaces/EveningSky.hdr", round = Root + "/Surfaces/EveningReflections.hdr";
            AllTheWayRound(photo);
            AsReflections(round);
            var sky = LoadOrCreate("Sky", Shader.Find("Drawdown/Sky"));
            sky.SetTexture("_Evening", AssetDatabase.LoadAssetAtPath<Texture2D>(photo));
            sky.SetFloat("_Turn", SunInPhoto - Mathf.DeltaAngle(0f, EveningSun.y + 180f) / 360f);
            sky.SetFloat("_Bright", 0.34f);
            sky.SetFloat("_Colourful", 0.72f);
            sky.SetFloat("_Mist", 0.07f);
            EditorUtility.SetDirty(sky);
            return (sky, AssetDatabase.LoadAssetAtPath<Cubemap>(round));
        }

        const float SunInPhoto = 0.605f; // how far along the picture the sun is
        /// <summary>The way the last light falls: up the street from over the empty lake.</summary>
        public static readonly Vector3 EveningSun = new Vector3(9f, 142f, 0f);

        /// <summary>The same thing, standing in the other town.</summary>
        public static void Repaint(GameObject thing, Town town)
        {
            foreach (var part in thing.GetComponentsInChildren<Renderer>())
                part.sharedMaterials = part.sharedMaterials.Select(m => KindOf(m) is string kind ? Paint(kind, town) : m).ToArray();
        }

        /// <summary>Which of the paints this is, in whichever town.</summary>
        static string KindOf(Material m) => Paints.FirstOrDefault(p => m.name == p || m.name == "Any" + p || m.name == "Low" + p);

        /// <summary>One colour all over, for something that is only there in Pell Lake and goes with it when the other town comes.</summary>
        public static Material LitToday(string name, Color colour, float smoothness, Color emission)
        {
            var material = LoadOrCreate(name, Shader.Find("Drawdown/Painted"));
            material.shader = Shader.Find("Drawdown/Painted");
            material.SetFloat("_World", (float)Town.PellLake);
            material.SetColor("_Tint", colour);
            material.SetColor("_Emission", emission);
            material.SetFloat("_Smoothness", smoothness);
            foreach (string part in new[] { "_Paint", "_Brush", "_Scan" }) material.SetFloat(part, 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material Lit(string name, Color colour, float smoothness, Color? emission = null)
        {
            var material = LoadOrCreate(name, Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material LoadOrCreate(string name, Shader shader) => MaterialAt(Root + "/" + name + ".mat", shader);

        internal static Material MaterialAt(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Every power line that hangs in the town, for whoever wants to sit on it.</summary>
        internal static readonly List<(string name, IReadOnlyList<Vector3[]> anchors)> Strung = new List<(string, IReadOnlyList<Vector3[]>)>();

        /// <summary>A place on a wire: which pole it begins at, which of the wires, and how far along it.</summary>
        internal static Vector3 OnTheWire(IReadOnlyList<Vector3[]> anchors, int pole, int wire, float t)
        {
            float sag = 0.45f + 0.12f * ((pole * 3 + wire * 5) % 4);
            return Vector3.Lerp(anchors[pole][wire], anchors[pole + 1][wire], t) + Vector3.down * (sag * 4f * t * (1f - t));
        }

        /// <summary>A shape made by a builder, as a file of its own. Made again, it stays the same file.</summary>
        public static Mesh Keep(Mesh made, string name)
        {
            string path = Root + "/" + name + ".asset";
            made.RecalculateBounds();
            var kept = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (kept == null) AssetDatabase.CreateAsset(kept = made, path);
            else EditorUtility.CopySerialized(made, kept);
            kept.name = name;
            return kept;
        }

        /// <summary>One mesh for every power line, sagging between the poles.</summary>
        public static void StringWires(Transform parent, IReadOnlyList<Vector3[]> anchors, string name = "PowerLines")
        {
            const int segments = 12, sides = 3;
            const float radius = 0.013f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Strung.Add((name, anchors));
            for (int pole = 0; pole + 1 < anchors.Count; pole++)
            for (int wire = 0; wire < anchors[pole].Length; wire++)
            {
                Vector3 a = anchors[pole][wire], b = anchors[pole + 1][wire];
                Vector3 side = Vector3.Cross(Vector3.up, b - a).normalized;
                int start = vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    Vector3 centre = OnTheWire(anchors, pole, wire, i / (float)segments);
                    for (int s = 0; s < sides; s++)
                    {
                        float angle = s * Mathf.PI * 2f / sides;
                        vertices.Add(centre + (side * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * radius);
                    }
                }
                for (int i = 0; i < segments; i++)
                for (int s = 0; s < sides; s++)
                {
                    int p = start + i * sides + s, q = start + i * sides + (s + 1) % sides;
                    triangles.AddRange(new[] { p, q, p + sides, q, q + sides, p + sides });
                }
            }

            string path = Root + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = name };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);

            var lines = new GameObject("Power lines", typeof(MeshFilter), typeof(MeshRenderer));
            lines.transform.SetParent(parent);
            lines.GetComponent<MeshFilter>().sharedMesh = mesh;
            var rubber = LoadOrCreate("Wire", Shader.Find("Drawdown/Painted"));
            rubber.shader = Shader.Find("Drawdown/Painted");
            rubber.SetColor("_Tint", new Color(0.09f, 0.085f, 0.08f));
            rubber.SetFloat("_World", (float)Town.PellLake);
            rubber.SetFloat("_Smoothness", 0.2f);
            rubber.SetFloat("_Paint", 0f);
            rubber.SetFloat("_Brush", 0f);
            EditorUtility.SetDirty(rubber);
            lines.GetComponent<MeshRenderer>().sharedMaterial = rubber;
        }
    }
}
