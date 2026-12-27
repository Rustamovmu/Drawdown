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
    /// <summary>Lays out Pell Lake: plain shapes for the ground, Blender models for everything built. Re-run it after a change.</summary>
    public static class GreyboxStreetBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/PellLake_Street.unity";
        const string ArtFolder = "Assets/_Project/Art/Greybox";
        const string InputPath = "Assets/InputSystem_Actions.inputactions";

        // The road starts at z = 0 and runs downhill to the old shoreline at z = 90.
        const float StreetLength = Land.StreetLength;
        const float SlopeDegrees = Land.SlopeDegrees;
        const float BankLength = Land.BankLength;
        const float BankDrop = Land.BankDrop;
        const float MeetsTheCountyRoad = -30.6f;

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        internal static Transform plots;

        // Amber means people, green means Old Pell. Nothing else gives off light.
        internal static readonly Color Amber = new Color(1f, 0.62f, 0.28f);
        internal static readonly Color Green = new Color(0.45f, 1f, 0.72f);

        public static readonly Vector3[] OldPellLamps =
        {
            new Vector3(4f, 0f, 142f), new Vector3(-3f, -0.5f, 153f), new Vector3(5f, -0.15f, 165f),
            new Vector3(-1f, -0.7f, 177f), new Vector3(0f, -0.3f, 190f), new Vector3(-9f, -0.55f, 191f)
        };

        public static float GroundY(float z) => -z * Mathf.Tan(SlopeDegrees * Mathf.Deg2Rad);
        public static float LakebedY => GroundY(StreetLength) - BankDrop;

        [MenuItem("Drawdown/Rebuild Pell Lake Street")]
        public static void Build()
        {
            Directory.CreateDirectory(ArtFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Materials.Clear();

            plots = Group("Plots");
            BuildGround(Group("Ground"));
            BuildBuildings(Today("Buildings"));
            PellLakeArt.Strung.Clear();
            BuildStreetlamps(Today("Streetlamps"));
            var country = Today("Out of town");
            CountrySetup.Add(country);
            PlacesSetup.Add(Today("Places"));
            PlacesSetup.AlsoSleeps(country);
            BuildShore(Group("Shore"));
            var forest = ForestArt.Add(Group("Forest"));
            BuildOldPell(Today("Old Pell"));
            BuildBounds(Group("Bounds"));
            BuildLighting(Group("Lighting"));
            var corner = Today("Bosun's corner");
            RecorderSetup.AddBosun(corner, GroundY(16f) + 0.32f);
            corner.GetComponent<BelongsTo>().minds = corner.GetComponentsInChildren<Dog>();
            ChapterSetup.Loudspeaker(Today("Odell's corner"));
            VehicleSetup.Add(Today("Cars and bicycles"));
            var folk = Today("Townspeople");
            FolkSetup.Add(folk);
            var wren = BuildPlayer();
            RecorderSetup.AddRecorder(wren);
            VehicleSetup.Connect(wren);
            FolkSetup.Connect(folk, wren);
            WrenSetup.AddBody(wren);
            WeaponSetup.Give(wren);
            var left = Today("Things people left");
            WeaponSetup.Leave(left);
            WeaponSetup.LeaveBandages(left, wren.GetComponent<Wounds>());
            PlacesSetup.Leave(wren.GetComponent<Wounds>());
            MoneySetup.Add(Today("Coins and rounds"), wren);
            VehicleSetup.Workshops(Today("Workshops"));
            LamplighterSetup.Add(Group("The Lamplighter"), wren, LakebedY);
            MonsterSetup.Add(Today("What lives here"), wren);
            FearSetup.Streets(Today("The streets"), wren);
            FearSetup.Voices(Today("What they say"), wren);
            EchoSetup.Add(Today("What calls her"), wren);
            NeighbourSetup.AddTorch(wren);
            NeighbourSetup.Add(Today("Who lives in the houses"), Today("The dogs of Old Pell"), Today("On the wires"), wren);
            AnimalSetup.Add(Today("The animals"), wren);
            LowTownSetup.Add(wren);
            VehicleSetup.Cross(wren);
            WeaponSetup.Cross(wren);
            SoundtrackSetup.Add(Group("Soundtrack"), wren);
            FearSetup.Add(wren);
            EchoSetup.Connect();
            NeighbourSetup.Connect();
            AnimalSetup.Connect();
            RangeSetup.Connect(wren);
            HuntSetup.Add(Today("The hunt"), wren);
            WatchSetup.Add(Today("The Authority's men"), wren);
            NightSetup.Add(Today("Night shift"), wren);
            ChapterSetup.Add(wren);
            FingerSetup.Add(wren);
            ForestArt.Connect(forest);
            ForestArt.PlantMaples(forest);
            AutumnSetup.Add(Today("In the air"), forest);
            var weather = Group("Weather");
            AirSetup.Add(weather);
            PhoneSetup.Add(weather);
            NightSetup.PutAway();
            QualitySetup.Make();
            ProgramSetup.Make();
            PlacesSetup.Finish();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Drawdown] Street built: " + ScenePath);
        }

        static void BuildGround(Transform parent)
        {
            // Both towns stand on this ground. Each material knows what it was like in the other one.
            Slab("Grass", parent, 0f, 90f, 0f, Mat("Grass", 0.36f, 0.33f, 0.19f), Surface.Grass, -20f);
            Slab("Road", parent, 0f, 7f, 0.04f, Mat("Road", 0.16f, 0.16f, 0.17f), Surface.Road, MeetsTheCountyRoad);
            Slab("Pavement L", parent, -4.5f, 2f, 0.14f, Mat("Pavement", 0.42f, 0.41f, 0.39f), Surface.Road, MeetsTheCountyRoad + 1.5f);
            Slab("Pavement R", parent, 4.5f, 2f, 0.14f, Mat("Pavement", 0.42f, 0.41f, 0.39f), Surface.Road, MeetsTheCountyRoad + 1.5f);

            var country = Group("Country", parent).gameObject.AddComponent<LandGround>();
            country.Configure(Mat("Country", 0.36f, 0.33f, 0.19f, 1f), Mat("County road", 0.16f, 0.16f, 0.17f, 2f), Mat("Back lane", 0.35f, 0.32f, 0.28f, 2f));
            RefillSetup.Water(parent);
        }

        static void BuildBuildings(Transform parent)
        {
            // Plots are measured on the Blender model: x along its front, y negative towards the street.
            Home(parent, "AdaHouse", "Ada's house", -13f, 10f, Rect.MinMaxRect(-4.65f, -6.2f, 4.65f, 4f));
            Home(parent, "FarrowHouse", "The Farrows' house", 13f, 16f, Rect.MinMaxRect(-4.2f, -6.2f, 4.9f, 3.9f));
            Home(parent, "TamuraHouse", "Town archive", -14f, 29f, Rect.MinMaxRect(-4.3f, -7.4f, 4.3f, 4f));
            Home(parent, "EmptyHouse", "Empty house", 13f, 36f, Rect.MinMaxRect(-4.9f, -6.2f, 4.45f, 3.8f));
            Home(parent, "WrenHouse", "Wren's house", -13.6f, 49f, Rect.MinMaxRect(-4.6f, -7f, 4.6f, 5f), Surface.Wood);

            float yard = Home(parent, "RadioStation", "Radio station", 13.2f, 58f, Rect.MinMaxRect(-6.6f, -6.4f, 6.6f, 4.3f), Surface.Road, Surface.Gravel, 0.48f);
            PointLight(parent, "Studio light", new Vector3(8.4f, yard + 2.2f, 57.6f), Amber, 5f, 7f);
            PellLakeArt.Place("RadioMast", parent, new Vector3(22.5f, GroundY(60f), 60f), -90f).name = "Radio mast";

            EveningSetup.Garage(plots, Mat("Grass", 0.36f, 0.33f, 0.19f));

            PellLakeArt.Place("BaitShop", parent, new Vector3(-12f, GroundY(78f), 78f), 90f, Surface.Wood).name = "Bait shop";
        }

        /// <summary>A building facing the road on its own levelled plot. Returns the height of the plot.</summary>
        static float Home(Transform parent, string model, string name, float x, float z, Rect plot,
            Surface floor = Surface.Road, Surface ground = Surface.Grass, float raise = 0.32f)
        {
            float side = -Mathf.Sign(x);
            float top = GroundY(z) + raise;
            var centre = new Vector3(x - side * plot.center.y, top - 0.6f, z + side * plot.center.x);
            var material = ground == Surface.Gravel ? Mat("Gravel", 0.35f, 0.32f, 0.28f) : Mat("Grass", 0.36f, 0.33f, 0.19f);
            Box(name + " plot", plots, centre, new Vector3(plot.height - 0.16f, 1.2f, plot.width - 0.16f), material, ground);
            PellLakeArt.Place(model, parent, new Vector3(x, top, z), 90f * side, floor).name = name;
            return top;
        }

        static void BuildStreetlamps(Transform parent)
        {
            // Where the insulators and bulb sit on the Blender model.
            var insulators = new[] { -0.86f, -0.45f, 0.45f, 0.86f };
            var bulb = new Vector3(-0.05f, 4.5f, 1.82f);
            var anchors = new List<Vector3[]>();

            for (int i = 0; i < 6; i++)
            {
                float z = 7f + i * 15f;
                var pole = PellLakeArt.Place("Streetlamp", parent, new Vector3(-6f, GroundY(z), z), 90f);
                pole.name = "Streetlamp " + (i + 1);
                var turn = Quaternion.Euler(0f, 90f, 0f);

                PointLight(parent, "Lamp light", pole.transform.position + turn * bulb, Amber, 22f, 13f);

                var tops = new Vector3[insulators.Length];
                for (int k = 0; k < tops.Length; k++)
                    tops[k] = pole.transform.position + turn * new Vector3(-0.225f, 7.27f, insulators[k]);
                if (i == 0) anchors.Add(System.Array.ConvertAll(tops, t => t + new Vector3(0f, 1.05f, -15f)));
                anchors.Add(tops);
            }
            PellLakeArt.StringWires(parent, anchors);
        }

        static void BuildShore(Transform parent)
        {
            var mud = Mat("Mud", 0.25f, 0.21f, 0.17f);
            float top = GroundY(StreetLength);
            float length = Mathf.Sqrt(BankLength * BankLength + BankDrop * BankDrop);
            var bank = Box("Bank", parent, Vector3.zero, new Vector3(90f, 1f, length + 0.6f), mud, Surface.Gravel);
            bank.transform.rotation = Quaternion.Euler(Mathf.Atan2(BankDrop, BankLength) * Mathf.Rad2Deg, 0f, 0f);
            bank.transform.position = new Vector3(0f, top - BankDrop * 0.5f, StreetLength + BankLength * 0.5f) - bank.transform.up * 0.5f;
            var bed = Box("Lakebed", parent, new Vector3(0f, LakebedY - 0.5f, 164f), new Vector3(90f, 1f, 124f), mud, Surface.Mud); // the rest of the lake is Land's
            foreach (var slab in new[] { bank, bed }) slab.GetComponent<MeshFilter>().sharedMesh = OnlyTheTop(); // the lake mirrors what stands over it, not the underside of the mud

            // The jetty still sits at the old waterline, so it now ends in mid-air.
            var built = Today("Built on the shore");
            built.SetParent(parent);
            PellLakeArt.Place("Jetty", built, new Vector3(9f, LakebedY, 85f), 0f, Surface.Wood);
            PellLakeArt.Place("Rowboat", built, new Vector3(4.2f, LakebedY, 112.5f), 40f, Surface.Wood).name = "Stranded rowboat";
            FearSetup.Stone(built, -7.7f, 85.6f);
            RefillSetup.Shore();
        }

        static void BuildOldPell(Transform parent)
        {
            Ruin(parent, "OldPellHouseA", -26f, 168f, 65f);
            Ruin(parent, "OldPellHouseB", -8f, 182f, 170f);
            Ruin(parent, "OldPellMercantile", 14f, 170f, 195f);
            Ruin(parent, "OldPellHouseC", 31f, 188f, 115f);
            Ruin(parent, "OldPellBarn", -31f, 202f, 60f);
            Ruin(parent, "OldPellCottage", 6f, 206f, 150f);
            PointLight(parent, "Loft light", new Vector3(-31f, LakebedY + 1.9f, 202f) + Quaternion.Euler(0f, 60f, 0f) * new Vector3(6.6f, 0f, 0f), Green, 9f, 8f);
            Ruin(parent, "OldPellChapel", -14f, 196f, 180f);
            PointLight(parent, "Clock light", new Vector3(-14f, LakebedY + 8.4f, 192.4f), Green, 9f, 8f);
            PointLight(parent, "Nave light", new Vector3(-14f, LakebedY + 1f, 203.4f), Green, 10f, 9f);

            // Lamps along what used to be the main street, leading from the shore to the chapel door.
            var lamps = OldPellLamps;
            for (int i = 0; i < lamps.Length; i++)
            {
                float yaw = i * 137f;
                var foot = lamps[i] + Vector3.up * LakebedY;
                PellLakeArt.Place("OldPellLamp", parent, foot, yaw).name = "Old Pell lamp " + (i + 1);
                PointLight(parent, "Old Pell light", foot + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-0.29f, 3.18f, 0.16f), Green, 30f, 18f);
            }
        }

        static void Ruin(Transform parent, string model, float x, float z, float yaw) =>
            PellLakeArt.Place(model, parent, new Vector3(x, LakebedY, z), yaw);

        static void BuildBounds(Transform parent)
        {
            const float margin = 5f, wide = Land.East - Land.West, deep = Land.North - Land.South, middle = (Land.North + Land.South) * 0.5f;
            Wall(parent, new Vector3(0f, 0f, Land.South + margin), new Vector3(wide, 160f, 1f));
            Wall(parent, new Vector3(0f, 0f, Land.North - margin), new Vector3(wide, 160f, 1f));
            Wall(parent, new Vector3(Land.West + margin, 0f, middle), new Vector3(1f, 160f, deep));
            Wall(parent, new Vector3(Land.East - margin, 0f, middle), new Vector3(1f, 160f, deep));
            // Nobody falls into the gorge behind the dam. It closes towards the edge of the map.
            const float ends = 532f, begins = Land.DamX + 5f;
            foreach (float z in new[] { Land.DamSouth - 6f, Land.DamNorth + 6f }) Wall(parent, new Vector3((begins + ends) * 0.5f, 0f, z), new Vector3(ends - begins, 90f, 1f));
            Wall(parent, new Vector3(ends, 0f, (Land.DamSouth + Land.DamNorth) * 0.5f), new Vector3(1f, 90f, Land.DamNorth - Land.DamSouth + 12f));
            // Over the galleries in the dam it begins at the top: they are wider than the dam is there, and nobody falls out of them.
            const float edge = Land.DamX + 4.2f, half = (Land.DamNorth - Land.DamSouth) * 0.5f + 6f, galleries = 42f, foot = Land.DamCrest - 1f, top = 30f;
            const float centre = (Land.DamSouth + Land.DamNorth) * 0.5f;
            Wall(parent, new Vector3(edge, (foot + top) * 0.5f, centre), new Vector3(0.6f, top - foot, galleries * 2f));
            foreach (float side in new[] { -1f, 1f }) Wall(parent, new Vector3(edge, 0f, centre + side * (half + galleries) * 0.5f), new Vector3(0.6f, top * 2f, half - galleries));
        }

        static void BuildLighting(Transform parent)
        {
            var sun = new GameObject("Low sun").AddComponent<Light>();
            sun.transform.SetParent(parent);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.62f, 0.36f);
            sun.intensity = 2.4f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(PellLakeArt.EveningSun);

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var (sky, reflections) = PellLakeArt.Evening();
            RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = reflections;
            RenderSettings.reflectionIntensity = 0.42f;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.64f, 0.78f); // measured from the photo, a little calmer
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.52f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColour;
            RenderSettings.fogDensity = 0.0068f;

            const string profilePath = ArtFolder + "/PellLakeEvening.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.ACES;
            var grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.value = 0.55f;
            grade.contrast.value = 6f;
            grade.saturation.value = -6f;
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

        public static Color FogColour => new Color(0.40f, 0.385f, 0.415f);

        static GameObject BuildPlayer()
        {
            var player = new GameObject("Player (Wren)") { tag = "Player" };
            player.transform.position = new Vector3(0f, GroundY(3f) + 0.2f, 3f);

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
            rig.AddComponent<Trembling>();
            var sees = rig.AddComponent<CinemachineDeoccluder>();
            sees.IgnoreTag = "Player";
            sees.CollideAgainst &= ~(1 << Townsperson.Layer); // people walk through the picture without pushing the camera about

            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            player.AddComponent<PlayerInputReader>().Configure(input, orbit);
            return player;
        }

        public static void ConfigureCamera(Camera camera)
        {
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = FogColour;
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            var more = camera.GetUniversalAdditionalCameraData();
            more.renderPostProcessing = true;
            more.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; // mist behind a trunk is bright, and shows every step of its edge
            more.antialiasingQuality = AntialiasingQuality.High;
        }

        // ---- shapes ----

        /// <summary>A group of things that are only there in Pell Lake.</summary>
        internal static Transform Today(string name)
        {
            var group = Group(name);
            group.gameObject.AddComponent<BelongsTo>().town = Town.PellLake;
            return group;
        }

        internal static Transform Group(string name, Transform parent = null)
        {
            var group = new GameObject(name).transform;
            if (parent != null) group.SetParent(parent);
            return group;
        }

        internal static GameObject Box(string name, Transform parent, Vector3 centre, Vector3 size, Material material, Surface surface = Surface.Road)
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

        /// <summary>The upper side of a box, and nothing else of it.</summary>
        static Mesh OnlyTheTop()
        {
            const string path = ArtFolder + "/Top.asset";
            var top = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (top == null) AssetDatabase.CreateAsset(top = new Mesh(), path);
            top.Clear();
            top.vertices = new[] { new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, -0.5f) };
            top.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            top.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            top.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            top.RecalculateBounds();
            EditorUtility.SetDirty(top);
            return top;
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

        internal static Light PointLight(Transform parent, string name, Vector3 position, Color colour, float intensity, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = colour;
            light.intensity = intensity;
            light.range = range;
            return light;
        }

        internal static void Wall(Transform parent, Vector3 centre, Vector3 size)
        {
            var wall = new GameObject("Invisible wall");
            wall.transform.SetParent(parent);
            wall.transform.position = centre;
            wall.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Which scans a kind of ground is made of (the list in ArtSource/Materials/make_ground.py), and how the rain left it.</summary>
        static (Vector4 earth, Vector4 damp) Earth(string name)
        {
            const float asphalt = 0f, slabs = 1f, moss = 2f, leaves = 3f, mud = 5f, gravel = 6f, path = 7f;
            switch (name)
            {
                case "Road": return (new Vector4(asphalt, leaves, 0.30f, 2.8f), new Vector4(0.55f, 0.35f, 1f, 1f));
                case "Forecourt": return (new Vector4(slabs, leaves, 0.22f, 3.4f), new Vector4(0.5f, 0.32f, 0.7f, 0f));
                case "Pavement": return (new Vector4(slabs, leaves, 0.36f, 2.6f), new Vector4(0.30f, 0.30f, 0.6f, 0f));
                case "Gravel": return (new Vector4(gravel, leaves, 0.32f, 2f), new Vector4(0.3f, 0.25f, 0.5f, 0f));
                case "County road": return (new Vector4(asphalt, leaves, 0.30f, 2.8f), new Vector4(0.55f, 0.35f, 1f, 1f));
                case "Back lane": return (new Vector4(gravel, leaves, 0.30f, 2f), new Vector4(0.52f, 0.35f, 0.9f, 0f));
                case "Mud": return (new Vector4(mud, path, 0.42f, 3f), new Vector4(0.6f, 0.45f, 0f, 0f));
                default: return (new Vector4(moss, leaves, 0.40f, 2.4f), new Vector4(0f, 0.12f, 0f, 0f));
            }
        }

        /// <summary>land: 0 for a slab, 1 for open country, 2 for a road that winds, 3 for water.</summary>
        internal static Material Mat(string name, float r, float g, float b, float land = 0f)
        {
            if (Materials.TryGetValue(name, out var cached)) return cached;
            string path = ArtFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Drawdown/Ground");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_Tint", new Color(r, g, b));
            material.SetFloat("_Smoothness", 0.12f);
            foreach (string part in new[] { "Colour", "Normal", "Mask" }) material.SetTexture("_Ground" + part, PellLakeArt.Scans("Ground", part, 8));
            var (earth, damp) = Earth(name);
            material.SetFloat("_Scan", 1f);
            material.SetFloat("_Land", land);
            material.SetVector("_Earth", earth);
            material.SetVector("_Damp", damp);
            var (colour, wet, stones) = LowTownSetup.Underfoot(name);
            material.SetColor("_LowTint", colour);
            material.SetFloat("_LowSmoothness", wet);
            material.SetVector("_Stones", stones);
            EditorUtility.SetDirty(material);
            Materials[name] = material;
            return material;
        }
    }
}
