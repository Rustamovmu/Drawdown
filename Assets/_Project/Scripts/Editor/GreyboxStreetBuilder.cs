using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown.EditorTools
{
    /// <summary>Generates the Pell Lake street from plain shapes. Re-run it after changing the layout.</summary>
    public static class GreyboxStreetBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/PellLake_Street.unity";
        const string ArtFolder = "Assets/_Project/Art/Greybox";
        const string InputPath = "Assets/InputSystem_Actions.inputactions";

        // The road starts at z = 0 and runs downhill to the old shoreline at z = 90.
        const float StreetLength = 90f;
        const float SlopeDegrees = 4f;
        const float BankLength = 14f;
        const float BankDrop = 4f;

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static Mesh gable;

        public static float GroundY(float z) => -z * Mathf.Tan(SlopeDegrees * Mathf.Deg2Rad);
        static float LakebedY => GroundY(StreetLength) - BankDrop;

        [MenuItem("Drawdown/Build Grey-box Street")]
        public static void Build()
        {
            Directory.CreateDirectory(ArtFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Materials.Clear();
            gable = SaveGableMesh();

            BuildGround(Group("Ground"));
            BuildBuildings(Group("Buildings"));
            BuildStreetlamps(Group("Streetlamps"));
            BuildShore(Group("Shore"));
            BuildOldPell(Group("Old Pell"));
            BuildBounds(Group("Bounds"));
            BuildLighting(Group("Lighting"));
            BuildPlayer();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Drawdown] Street built: " + ScenePath);
        }

        static void BuildGround(Transform parent)
        {
            Slab("Grass", parent, 0f, 90f, 0f, Mat("Grass", 0.36f, 0.33f, 0.19f), Surface.Grass, -20f);
            Slab("Road", parent, 0f, 7f, 0.04f, Mat("Road", 0.16f, 0.16f, 0.17f), Surface.Road);
            Slab("Pavement L", parent, -4.5f, 2f, 0.14f, Mat("Pavement", 0.42f, 0.41f, 0.39f), Surface.Road);
            Slab("Pavement R", parent, 4.5f, 2f, 0.14f, Mat("Pavement", 0.42f, 0.41f, 0.39f), Surface.Road);
        }

        static void BuildBuildings(Transform parent)
        {
            House(parent, "House 1", -13f, 10f, 8f, 3.2f);
            House(parent, "House 2", 13f, 16f, 9f, 5.6f);
            House(parent, "House 3", -13.5f, 29f, 9f, 5.6f);
            House(parent, "House 4", 13f, 36f, 8f, 3.2f);
            float yard = Yard(parent, "Wren's yard", -12.6f, 49f, 12f, 9.2f);
            PellLakeArt.Place("WrenHouse", parent, new Vector3(-13.6f, yard, 49f), 90f).name = "Wren's house";
            Box("Front step", parent, new Vector3(-6.35f, yard - 0.3f, 47.4f), new Vector3(0.7f, 0.34f, 1.7f), Mat("Pavement", 0.42f, 0.41f, 0.39f));

            // Radio station: long and low, with a mast you can see from anywhere on the street.
            float y = GroundY(58f);
            var walls = Mat("Station", 0.50f, 0.44f, 0.33f);
            Box("Radio station", parent, new Vector3(14f, y + 1.2f, 58f), new Vector3(10f, 5.4f, 13f), walls);
            Box("Station door", parent, new Vector3(8.95f, y + 1.05f, 56f), new Vector3(0.15f, 2.1f, 1.1f), Mat("Door", 0.24f, 0.13f, 0.09f));
            Box("Station mast", parent, new Vector3(16f, y + 14f, 61f), new Vector3(0.35f, 22f, 0.35f), Mat("Metal", 0.30f, 0.30f, 0.32f));
            for (int i = 0; i < 4; i++)
                Box("Mast arm", parent, new Vector3(16f, y + 9f + i * 4f, 61f), new Vector3(2.4f - i * 0.5f, 0.12f, 0.12f), Mat("Metal", 0.30f, 0.30f, 0.32f));
            Glow("Mast beacon", parent, new Vector3(16f, y + 25.2f, 61f), 0.4f, new Color(1f, 0.25f, 0.15f), 6f, 12f);

            PellLakeArt.Place("BaitShop", parent, new Vector3(-12f, GroundY(78f), 78f), 90f).name = "Bait shop";
        }

        static void House(Transform parent, string name, float x, float z, float width, float wallHeight)
        {
            const float depth = 8f;
            const float foundation = 1.5f;
            float y = GroundY(z);
            var house = Group(name, parent);
            Box("Walls", house, new Vector3(x, y + (wallHeight - foundation) * 0.5f, z),
                new Vector3(width, wallHeight + foundation, depth), Mat("Walls", 0.55f, 0.53f, 0.49f));

            var roof = new GameObject("Roof", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            roof.transform.SetParent(house);
            roof.transform.position = new Vector3(x, y + wallHeight, z);
            roof.transform.localScale = new Vector3(width + 0.8f, 2.4f, depth + 0.8f);
            roof.GetComponent<MeshFilter>().sharedMesh = gable;
            roof.GetComponent<MeshCollider>().sharedMesh = gable;
            roof.GetComponent<MeshRenderer>().sharedMaterial = Mat("Roof", 0.34f, 0.17f, 0.11f);

            float face = x - Mathf.Sign(x) * (width * 0.5f + 0.05f);
            Box("Door", house, new Vector3(face, y + 1.05f, z), new Vector3(0.15f, 2.1f, 1f), Mat("Door", 0.24f, 0.13f, 0.09f));
            foreach (float offset in new[] { -2.4f, 2.4f })
                Box("Window", house, new Vector3(face, y + 1.7f, z + offset), new Vector3(0.15f, 1.1f, 1.2f), Mat("Window", 0.95f, 0.66f, 0.30f, 0.9f));
        }

        static void BuildStreetlamps(Transform parent)
        {
            // Where the insulators and bulb sit on the Blender model.
            var insulators = new[] { -0.86f, -0.45f, 0.45f, 0.86f };
            var bulb = new Vector3(-0.05f, 4.5f, 1.82f);
            var amber = new Color(1f, 0.62f, 0.28f);
            var anchors = new List<Vector3[]>();

            for (int i = 0; i < 6; i++)
            {
                float z = 7f + i * 15f;
                var pole = PellLakeArt.Place("Streetlamp", parent, new Vector3(-6f, GroundY(z), z), 90f);
                pole.name = "Streetlamp " + (i + 1);
                var turn = Quaternion.Euler(0f, 90f, 0f);

                var lamp = new GameObject("Lamp light").AddComponent<Light>();
                lamp.transform.SetParent(parent);
                lamp.transform.position = pole.transform.position + turn * bulb;
                lamp.type = LightType.Point;
                lamp.color = amber;
                lamp.intensity = 22f;
                lamp.range = 13f;

                var tops = new Vector3[insulators.Length];
                for (int k = 0; k < tops.Length; k++)
                    tops[k] = pole.transform.position + turn * new Vector3(-0.225f, 7.27f, insulators[k]);
                if (i == 0) anchors.Add(System.Array.ConvertAll(tops, t => t + new Vector3(0f, 1.05f, -15f)));
                anchors.Add(tops);
            }
            PellLakeArt.StringWires(parent, anchors);
        }

        /// <summary>A levelled plot, so a building can stand straight on the slope.</summary>
        static float Yard(Transform parent, string name, float x, float z, float width, float depth)
        {
            float top = GroundY(z) + 0.32f;
            Box(name, parent, new Vector3(x, top - 0.6f, z), new Vector3(width, 1.2f, depth), Mat("Grass", 0.36f, 0.33f, 0.19f), Surface.Grass);
            return top;
        }

        static void BuildShore(Transform parent)
        {
            var mud = Mat("Mud", 0.25f, 0.21f, 0.17f);
            float top = GroundY(StreetLength);
            float length = Mathf.Sqrt(BankLength * BankLength + BankDrop * BankDrop);
            var bank = Box("Bank", parent, Vector3.zero, new Vector3(90f, 1f, length + 0.6f), mud, Surface.Gravel);
            bank.transform.rotation = Quaternion.Euler(Mathf.Atan2(BankDrop, BankLength) * Mathf.Rad2Deg, 0f, 0f);
            bank.transform.position = new Vector3(0f, top - BankDrop * 0.5f, StreetLength + BankLength * 0.5f) - bank.transform.up * 0.5f;
            Box("Lakebed", parent, new Vector3(0f, LakebedY - 0.5f, 234f), new Vector3(260f, 1f, 264f), mud, Surface.Mud);

            // The jetty still sits at the old waterline, so it now ends in mid-air.
            var wood = Mat("Wood", 0.32f, 0.24f, 0.17f);
            float deck = GroundY(86f) + 0.1f;
            Box("Jetty", parent, new Vector3(9f, deck, 99f), new Vector3(2.6f, 0.2f, 28f), wood, Surface.Wood);
            for (float z = 92f; z <= 112f; z += 5f)
                foreach (float x in new[] { 7.9f, 10.1f })
                    Box("Jetty post", parent, new Vector3(x, (deck + LakebedY) * 0.5f, z), new Vector3(0.22f, deck - LakebedY + 0.6f, 0.22f), wood);

            var boat = Box("Stranded rowboat", parent, new Vector3(4f, LakebedY + 0.35f, 113f), new Vector3(1.3f, 0.6f, 3.4f), Mat("Boat", 0.45f, 0.20f, 0.14f));
            boat.transform.rotation = Quaternion.Euler(4f, 35f, 14f);
        }

        static void BuildOldPell(Transform parent)
        {
            // Only roofs and the bell tower clear the mud. Each still has a light on.
            var stone = Mat("Drowned", 0.17f, 0.20f, 0.19f);
            var green = new Color(0.45f, 1f, 0.72f);
            var spots = new[]
            {
                new Vector3(-26f, 0f, 168f), new Vector3(-8f, 0f, 182f), new Vector3(14f, 0f, 170f),
                new Vector3(31f, 0f, 188f), new Vector3(-36f, 0f, 200f), new Vector3(5f, 0f, 208f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var roof = new GameObject("Drowned roof", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                roof.transform.SetParent(parent);
                roof.transform.position = new Vector3(spots[i].x, LakebedY - 0.2f, spots[i].z);
                roof.transform.rotation = Quaternion.Euler(0f, i * 37f, i % 2 == 0 ? 4f : -3f);
                roof.transform.localScale = new Vector3(9f, 4.2f, 10f);
                roof.GetComponent<MeshFilter>().sharedMesh = gable;
                roof.GetComponent<MeshCollider>().sharedMesh = gable;
                roof.GetComponent<MeshRenderer>().sharedMaterial = stone;
                Glow("Drowned lamp", parent, new Vector3(spots[i].x + 6f, LakebedY + 2.6f, spots[i].z - 5f), 0.45f, green, 30f, 18f);
            }
            Box("Bell tower", parent, new Vector3(-14f, LakebedY + 7f, 196f), new Vector3(4.5f, 16f, 4.5f), stone);
            var spire = new GameObject("Bell tower roof", typeof(MeshFilter), typeof(MeshRenderer));
            spire.transform.SetParent(parent);
            spire.transform.position = new Vector3(-14f, LakebedY + 15f, 196f);
            spire.transform.localScale = new Vector3(5.2f, 5f, 5.2f);
            spire.GetComponent<MeshFilter>().sharedMesh = gable;
            spire.GetComponent<MeshRenderer>().sharedMaterial = stone;
        }

        static void BuildBounds(Transform parent)
        {
            Wall(parent, new Vector3(0f, 0f, -3f), new Vector3(90f, 40f, 1f));
            Wall(parent, new Vector3(-40f, 0f, 110f), new Vector3(1f, 60f, 230f));
            Wall(parent, new Vector3(40f, 0f, 110f), new Vector3(1f, 60f, 230f));
            Wall(parent, new Vector3(0f, 0f, 222f), new Vector3(90f, 60f, 1f));
        }

        static void BuildLighting(Transform parent)
        {
            var sun = new GameObject("Low sun").AddComponent<Light>();
            sun.transform.SetParent(parent);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.74f, 0.52f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(13f, 118f, 0f);

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.56f, 0.53f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.33f, 0.30f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColour;
            RenderSettings.fogDensity = 0.0075f;

            const string profilePath = ArtFolder + "/PellLakeEvening.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.ACES;
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.6f;
            bloom.threshold.value = 1f;
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.28f;
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);

            var volume = new GameObject("Evening volume").AddComponent<Volume>();
            volume.transform.SetParent(parent);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        public static Color FogColour => new Color(0.62f, 0.59f, 0.57f);

        static void BuildPlayer()
        {
            var player = new GameObject("Player (Wren)") { tag = "Player" };
            player.transform.position = new Vector3(0f, GroundY(3f) + 0.2f, 3f);

            var body = Shape(PrimitiveType.Capsule, "Body", player.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.46f, 0.72f, 0.36f), Mat("Coat", 0.62f, 0.42f, 0.10f));
            Shape(PrimitiveType.Sphere, "Head", player.transform, new Vector3(0f, 1.48f, 0f), Vector3.one * 0.32f, Mat("Skin", 0.62f, 0.45f, 0.34f));
            Shape(PrimitiveType.Cube, "Satchel", player.transform, new Vector3(0.05f, 0.95f, -0.24f), new Vector3(0.34f, 0.36f, 0.16f), Mat("Wood", 0.32f, 0.24f, 0.17f));
            var target = new GameObject("Camera target").transform;
            target.SetParent(player.transform, false);
            target.localPosition = new Vector3(0f, 1.35f, 0f);

            player.AddComponent<PlayerMotor>();

            var main = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain)) { tag = "MainCamera" };
            ConfigureCamera(main.GetComponent<Camera>());
            main.transform.position = player.transform.position + new Vector3(0f, 2f, -3.4f);

            var rig = new GameObject("Follow camera");
            var follow = rig.AddComponent<CinemachineCamera>();
            follow.Follow = target;
            follow.LookAt = target;
            follow.Lens.FieldOfView = 50f;
            follow.Lens.FarClipPlane = 400f;
            var orbit = rig.AddComponent<CinemachineOrbitalFollow>();
            orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbit.Radius = 3.4f;
            orbit.HorizontalAxis.Value = 0f;
            orbit.VerticalAxis.Range = new Vector2(-20f, 60f);
            orbit.VerticalAxis.Value = 12f;
            rig.AddComponent<CinemachineRotationComposer>();
            rig.AddComponent<CinemachineDeoccluder>().IgnoreTag = "Player";

            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            player.AddComponent<PlayerInputReader>().Configure(input, orbit);
        }

        public static void ConfigureCamera(Camera camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = FogColour;
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        // ---- shapes ----

        static Transform Group(string name, Transform parent = null)
        {
            var group = new GameObject(name).transform;
            if (parent != null) group.SetParent(parent);
            return group;
        }

        static GameObject Box(string name, Transform parent, Vector3 centre, Vector3 size, Material material, Surface surface = Surface.Road)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.position = centre;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (surface != Surface.Road) box.AddComponent<SurfaceTag>().surface = surface;
            return box;
        }

        /// <summary>A strip that follows the slope, with its top face raised above the ground line.</summary>
        static void Slab(string name, Transform parent, float x, float width, float raise, Material material, Surface surface, float startZ = -3f)
        {
            const float thickness = 1f;
            float midZ = (startZ + StreetLength) * 0.5f;
            float length = (StreetLength - startZ) / Mathf.Cos(SlopeDegrees * Mathf.Deg2Rad);
            var slab = Box(name, parent, Vector3.zero, new Vector3(width, thickness, length), material, surface);
            slab.transform.rotation = Quaternion.Euler(SlopeDegrees, 0f, 0f);
            slab.transform.position = new Vector3(x, GroundY(midZ) + raise, midZ) - slab.transform.up * (thickness * 0.5f);
        }

        static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            var shape = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = localPosition;
            shape.transform.localScale = scale;
            shape.GetComponent<MeshRenderer>().sharedMaterial = material;
            return shape;
        }

        static void Glow(string name, Transform parent, Vector3 position, float size, Color colour, float intensity, float range)
        {
            var bulb = Shape(PrimitiveType.Sphere, name, parent, Vector3.zero, Vector3.one * size, Mat(name + " glow", colour.r, colour.g, colour.b, 1.1f));
            bulb.transform.position = position;
            var light = bulb.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = colour;
            light.intensity = intensity;
            light.range = range;
        }

        static void Wall(Transform parent, Vector3 centre, Vector3 size)
        {
            var wall = new GameObject("Invisible wall");
            wall.transform.SetParent(parent);
            wall.transform.position = centre;
            wall.AddComponent<BoxCollider>().size = size;
        }

        static Material Mat(string name, float r, float g, float b, float emission = 0f)
        {
            if (Materials.TryGetValue(name, out var cached)) return cached;
            string path = ArtFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            var colour = new Color(r, g, b);
            // Glowing things get a black base, or their own light washes the colour out.
            material.SetColor("_BaseColor", emission > 0f ? Color.black : colour);
            material.SetFloat("_Smoothness", 0.12f);
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", colour * emission);
            }
            EditorUtility.SetDirty(material);
            Materials[name] = material;
            return material;
        }

        /// <summary>A unit gable roof: base centred on the origin, ridge along z, one unit high.</summary>
        static Mesh SaveGableMesh()
        {
            const string path = ArtFolder + "/GableRoof.asset";
            Vector3 a = new Vector3(-0.5f, 0f, -0.5f), b = new Vector3(0.5f, 0f, -0.5f), c = new Vector3(0f, 1f, -0.5f);
            Vector3 d = new Vector3(-0.5f, 0f, 0.5f), e = new Vector3(0.5f, 0f, 0.5f), f = new Vector3(0f, 1f, 0.5f);
            var vertices = new[]
            {
                a, c, b,  d, e, f,                  // front and back
                a, d, f,  a, f, c,                  // left slope
                b, c, f,  b, f, e,                  // right slope
                a, b, e,  a, e, d                   // underside
            };
            var triangles = new int[vertices.Length];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = "GableRoof" };
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
