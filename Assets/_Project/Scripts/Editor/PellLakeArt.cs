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
            EditorUtility.SetDirty(fur);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Painted"), fur);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Glass"), Lit("Glass", new Color(0.05f, 0.07f, 0.08f), 0.9f));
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
            var wanted = new Dictionary<string, Material>
            {
                { "Painted", Painted() }, { "Glow", Lit("Glow", Color.black, 0.1f, Amber * 1.15f) },
                { "OldGlow", Lit("OldGlow", Color.black, 0.1f, OldPellGreen) }, { "Glass", Lit("Glass", new Color(0.05f, 0.07f, 0.08f), 0.9f) }
            };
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

        static Material Painted()
        {
            var material = LoadOrCreate("Painted", Shader.Find("Drawdown/Painted"));
            material.SetColor("_Tint", new Color(1.12f, 1.12f, 1.12f));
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

        static Material LoadOrCreate(string name, Shader shader) => MaterialAt(Root + "/" + name + ".mat", shader);

        internal static Material MaterialAt(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>One mesh for every power line, sagging between the poles.</summary>
        public static void StringWires(Transform parent, IReadOnlyList<Vector3[]> anchors)
        {
            const int segments = 12, sides = 3;
            const float radius = 0.013f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int pole = 0; pole + 1 < anchors.Count; pole++)
            for (int wire = 0; wire < anchors[pole].Length; wire++)
            {
                Vector3 a = anchors[pole][wire], b = anchors[pole + 1][wire];
                float sag = 0.45f + 0.12f * ((pole * 3 + wire * 5) % 4);
                Vector3 side = Vector3.Cross(Vector3.up, b - a).normalized;
                int start = vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    Vector3 centre = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t));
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

            string path = Root + "/PowerLines.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = "PowerLines" };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);

            var lines = new GameObject("Power lines", typeof(MeshFilter), typeof(MeshRenderer));
            lines.transform.SetParent(parent);
            lines.GetComponent<MeshFilter>().sharedMesh = mesh;
            lines.GetComponent<MeshRenderer>().sharedMaterial = Lit("Wire", new Color(0.09f, 0.085f, 0.08f), 0.2f);
        }
    }
}
