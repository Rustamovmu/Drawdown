using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Drawdown.EditorTools
{
    /// <summary>Lays Low Town over the same street: Old Pell at eight minutes to midnight on the night it flooded, and the place where you can cross into it.</summary>
    public static class LowTownSetup
    {
        const string Art = "Assets/_Project/Art/PellLake";
        const string MapPath = "Assets/_Project/Scenes/LowTown_NavMesh.asset";
        const float ThinZ = 42f;
        const float EndOfTheStreet = 75.5f;
        const float LampHeight = 3.2f;
        static readonly Color Green = GreyboxStreetBuilder.Green;

        static float Ground(float z) => GreyboxStreetBuilder.GroundY(z);

        /// <summary>What the ground was like in 1954: its colour, how wet it is, and its stones (across, along, depth, squareness).</summary>
        public static (Color colour, float wet, Vector4 stones) Underfoot(string material)
        {
            switch (material)
            {
                case "Road":
                case "County road": return (new Color(0.21f, 0.25f, 0.25f), 0.66f, new Vector4(0.23f, 0.15f, 1f, 0.1f));
                case "Pavement": return (new Color(0.27f, 0.30f, 0.29f), 0.70f, new Vector4(0.98f, 0.62f, 0.45f, 1.6f));
                case "Back lane":
                case "Gravel": return (new Color(0.19f, 0.21f, 0.19f), 0.62f, new Vector4(0.27f, 0.17f, 0.7f, 0.3f));
                case "Lake":
                case "Mud": return (new Color(0.10f, 0.12f, 0.11f), 0.70f, Vector4.zero);
                default: return (new Color(0.13f, 0.19f, 0.14f), 0.42f, Vector4.zero);
            }
        }

        public static void Add(GameObject wren)
        {
            var town = GreyboxStreetBuilder.Group("Low Town");
            town.gameObject.AddComponent<BelongsTo>().town = Town.LowTown;
            Houses(GreyboxStreetBuilder.Group("Houses", town));
            Vector3[] rounds = Lamps(GreyboxStreetBuilder.Group("Lamps", town));
            TheEnd(GreyboxStreetBuilder.Group("Where it stopped", town));
            People(GreyboxStreetBuilder.Group("The people", town));
            Belongings(GreyboxStreetBuilder.Group("What they dropped", town));
            ChapterSetup.LeftBehind(town);
            Rain("Rain", town, Vector3.zero, 4200, new Vector3(22f, 8f, 22f));

            Crossing crossing = ThinPlaceInTheRoad(wren);
            Rain("Rain that comes through", crossing.transform, crossing.transform.position, 170, Vector3.zero);
            Skies(crossing);
            LetItWalkHere(town, crossing, wren, rounds);
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            RecorderSetup.Wire(wake, ("crossing", crossing));

            var both = crossing.gameObject.AddComponent<TwoTowns>();
            both.Configure(crossing, Object.FindObjectsByType<BelongsTo>(FindObjectsSortMode.InstanceID));
            both.LooksAfter(wren.GetComponent<PlayerMotor>());
            LookAt(Town.PellLake);
        }

        // ---- looking at it without pressing Play ----

        [MenuItem("Drawdown/Look at/Pell Lake")] static void LookAtPellLake() => LookAt(Town.PellLake);
        [MenuItem("Drawdown/Look at/Low Town")] static void LookAtLowTown() => LookAt(Town.LowTown);

        public static void LookAt(Town town)
        {
            foreach (var thing in Object.FindObjectsByType<BelongsTo>(FindObjectsSortMode.None))
            {
                bool there = thing.town == town;
                foreach (var part in thing.GetComponentsInChildren<Renderer>(true)) part.enabled = there;
                foreach (var part in thing.GetComponentsInChildren<Light>(true)) part.enabled = there && part.intensity > 0f; // the others are no lamps: something else makes them shine
                foreach (var part in thing.GetComponentsInChildren<Collider>(true)) part.enabled = there;
            }
            Object.FindFirstObjectByType<TwoSkies>().Show(town == Town.LowTown ? 1f : 0f);
            DynamicGI.UpdateEnvironment();
            Object.FindFirstObjectByType<Crossing>().ShowIn(town);
        }

        // ---- the street ----

        static void Houses(Transform parent)
        {
            // On the same plots as today's houses.
            House(parent, "LowTownCottage", "The ferryman's cottage", -13f, 10f);
            House(parent, "LowTownTallHouse", "The tall house", 13f, 16f);
            House(parent, "LowTownMercantile", "The mercantile", -14f, 29f);
            House(parent, "LowTownTeacher", "The teacher's house", 13f, 36f);
            House(parent, "LowTownDoctor", "The doctor's house", -13.6f, 49f);
            House(parent, "LowTownBarn", "The barn", 13.2f, 58f, 0.48f);

            // This one has been lifted off its stones.
            var loose = PellLakeArt.Place("LowTownCottage", parent, new Vector3(-17.5f, Ground(79f) + 1.5f, 80f), 74f);
            loose.name = "A house, on its way";
            Tilt(loose, new Vector3(-9f, 0f, 13f));
        }

        static void House(Transform parent, string model, string name, float x, float z, float raise = 0.32f)
        {
            float side = -Mathf.Sign(x);
            var house = PellLakeArt.Place(model, parent, new Vector3(x, Ground(z) + raise, z), 90f * side, Surface.Wood);
            house.name = name;
            // Somebody left a light on inside, and it spills out over the steps.
            GreyboxStreetBuilder.PointLight(parent, name + " light", new Vector3(x + side * 7.2f, Ground(z) + raise + 2.1f, z + side * 0.6f), Green, 11f, 9f);
        }

        static Vector3[] Lamps(Transform parent)
        {
            var beside = new List<Vector3>();
            for (int i = 0; i < 5; i++)
            {
                float z = 7f + i * 15f;
                var foot = new Vector3(-6f, Ground(z), z);
                PellLakeArt.Place("LowTownLamp", parent, foot, 90f + i * 7f).name = "Gas lamp " + (i + 1);
                GreyboxStreetBuilder.PointLight(parent, "Gas light", foot + Vector3.up * LampHeight, Green, 26f, 17f);
                beside.Add(foot + new Vector3(1.35f, 0.14f, -0.5f));
            }
            // The last one is under water, and still burning.
            var drowned = PellLakeArt.Place("LowTownLamp", parent, new Vector3(-6.6f, Ground(79f), 79.5f), 30f);
            drowned.name = "The last lamp";
            Tilt(drowned, new Vector3(-24f, 0f, 9f));
            GreyboxStreetBuilder.PointLight(parent, "Gas light", drowned.transform.position + drowned.transform.rotation * Quaternion.Inverse(Quaternion.Euler(0f, 30f, 0f)) * Vector3.up * LampHeight, Green, 40f, 17f);
            return beside.ToArray();
        }

        static void TheEnd(Transform parent)
        {
            const float chapel = 82f;
            float foot = Ground(chapel - 3f);
            PellLakeArt.Place("LowTownChapel", parent, new Vector3(0f, foot, chapel), 180f).name = "The chapel";
            GreyboxStreetBuilder.PointLight(parent, "Clock light", new Vector3(0f, foot + 8.4f, chapel - 4.4f), Green, 16f, 11f);
            GreyboxStreetBuilder.PointLight(parent, "Chapel door light", new Vector3(0f, foot + 1.9f, chapel - 5f), Green, 12f, 10f);

            var wave = PellLakeArt.Place("LowTownFlood", parent, new Vector3(0f, Ground(81f), 91f), 180f);
            wave.name = "The flood";
            foreach (var collider in wave.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            var water = PellLakeArt.MaterialAt(Art + "/LowWater.mat", Shader.Find("Drawdown/Painted"));
            water.SetColor("_Tint", new Color(1.25f, 1.25f, 1.25f));
            water.SetFloat("_World", (float)Town.LowTown);
            water.SetFloat("_Smoothness", 0.84f);
            water.SetFloat("_Brush", 0.05f);
            EditorUtility.SetDirty(water);
            foreach (var part in wave.GetComponentsInChildren<Renderer>())
            {
                part.sharedMaterials = part.sharedMaterials.Select(_ => water).ToArray();
                part.shadowCastingMode = ShadowCastingMode.Off; // the moon is behind it
            }
            // Lights deep in the water, where windows went under.
            foreach (var at in new[] { new Vector3(-19f, 4f, 86f), new Vector3(13f, 5.5f, 85f), new Vector3(25f, 3f, 82f) })
                GreyboxStreetBuilder.PointLight(parent, "Light in the water", at + Vector3.up * Ground(81f), new Color(0.2f, 0.8f, 0.72f), 38f, 24f);

            var boat = PellLakeArt.Place("Rowboat", parent, new Vector3(8.6f, Ground(81f) + 8.3f, 85.5f), 200f);
            boat.name = "The Patience";
            PellLakeArt.Repaint(boat, Town.LowTown);
            Tilt(boat, new Vector3(-52f, 0f, 24f));

            GreyboxStreetBuilder.Wall(parent, new Vector3(0f, 0f, EndOfTheStreet + 0.5f), new Vector3(90f, 40f, 1f));
            // Low Town is one street. The country around it is only there in 1987.
            GreyboxStreetBuilder.Wall(parent, new Vector3(0f, 0f, -3f), new Vector3(90f, 40f, 1f));
            GreyboxStreetBuilder.Wall(parent, new Vector3(-40f, 0f, 40f), new Vector3(1f, 60f, 90f));
            GreyboxStreetBuilder.Wall(parent, new Vector3(40f, 0f, 40f), new Vector3(1f, 60f, 90f));
        }

        // ---- who was here ----

        static void People(Transform parent)
        {
            // Clothes still running up the hill, with nobody in them.
            Coat(parent, 1, 0.9f, 59.5f, 176f);
            Coat(parent, 2, -1.1f, 56.6f, 188f);
            Coat(parent, 3, 2.5f, 64.4f, 170f);
            Coat(parent, 2, -2.7f, 65.5f, 166f);
            Coat(parent, 1, -4.5f, 60.8f, 197f);
            Coat(parent, 3, 4.6f, 53.2f, 184f);
            Coat(parent, 4, 4.5f, 34.5f, 12f);
            Coat(parent, 5, -4.3f, 39.4f, 28f);
            Coat(parent, 4, -8.4f, 27.2f, 70f);
            Coat(parent, 5, 1.6f, 71.5f, 350f);
        }

        static void Coat(Transform parent, int which, float x, float z, float yaw)
        {
            float raise = Mathf.Abs(x) > 6f ? 0.32f : Mathf.Abs(x) > 3.5f ? 0.14f : 0.04f;
            var coat = PellLakeArt.Place("LowTownCoat" + which, parent, new Vector3(x, Ground(z) + raise, z), yaw);
            coat.name = "Somebody";
            foreach (var collider in coat.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            var body = coat.AddComponent<CapsuleCollider>();
            // The model may come in lying down, so stand the capsule up along the world.
            Vector3 up = coat.transform.InverseTransformDirection(Vector3.up);
            body.direction = Mathf.Abs(up.y) > 0.5f ? 1 : Mathf.Abs(up.z) > 0.5f ? 2 : 0;
            body.center = coat.transform.InverseTransformPoint(coat.transform.position + Vector3.up * 0.88f);
            body.radius = 0.26f / coat.transform.lossyScale.x;
            body.height = 1.76f / coat.transform.lossyScale.x;
        }

        static void Belongings(Transform parent)
        {
            // Dropped, thrown or washed away, and none of it has landed yet.
            Hanging(parent, "LowTownSuitcase", new Vector3(1.55f, 0.55f, 65.2f), new Vector3(38f, 60f, 22f));
            Hanging(parent, "LowTownSuitcase", new Vector3(-0.4f, 1.15f, 68.4f), new Vector3(-62f, 200f, 12f));
            Hanging(parent, "LowTownChair", new Vector3(-2.2f, 1.9f, 70.6f), new Vector3(70f, 30f, 40f));
            Hanging(parent, "LowTownChair", new Vector3(4.3f, 2.8f, 72.2f), new Vector3(-35f, 140f, 100f));
            Hanging(parent, "LowTownClock", new Vector3(-3.3f, 1.7f, 68.9f), new Vector3(24f, 160f, -32f));
            Hanging(parent, "LowTownBasket", new Vector3(-0.35f, 0.7f, 57.5f), new Vector3(35f, 10f, 48f));
            Hanging(parent, "LowTownPortrait", new Vector3(2.1f, 1.35f, 60.4f), new Vector3(-15f, 205f, 28f));
            Hanging(parent, "LowTownPortrait", new Vector3(-1.9f, 0.5f, 62.6f), new Vector3(55f, 150f, -40f));
            Hanging(parent, "LowTownRocker", new Vector3(5.2f, 1.5f, 66.6f), new Vector3(20f, 215f, 26f));
            Hanging(parent, "LowTownBasket", new Vector3(3.4f, 1.9f, 70.2f), new Vector3(120f, 40f, 10f));
        }

        static void Hanging(Transform parent, string model, Vector3 overTheRoad, Vector3 angles)
        {
            var thing = PellLakeArt.Place(model, parent, overTheRoad + Vector3.up * Ground(overTheRoad.z), 0f);
            Tilt(thing, angles);
            foreach (var collider in thing.GetComponentsInChildren<MeshCollider>()) collider.convex = true; // simple to bump into
        }

        static void Tilt(GameObject thing, Vector3 angles) => thing.transform.rotation = Quaternion.Euler(angles) * thing.transform.rotation;

        // ---- rain ----

        /// <summary>One mesh of drops. With room to fill they follow the camera round and stay still in the street; without, they hang here.</summary>
        static void Rain(string name, Transform parent, Vector3 at, int count, Vector3 room)
        {
            const int sides = 3;
            bool follows = room.x > 0f;
            var dice = new System.Random(1954);
            float Roll(float from, float to) => Mathf.Lerp(from, to, (float)dice.NextDouble());
            var corners = new List<Vector3>();
            var normals = new List<Vector3>();
            var drops = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < count; i++)
            {
                Vector3 drop;
                if (follows) drop = new Vector3(Roll(0f, 1f), Roll(0f, 1f), Roll(0f, 1f));
                else
                {
                    float round = Roll(0f, 2f * Mathf.PI), out_ = Mathf.Sqrt(Roll(0f, 1f)) * (Crossing.RestingRadius - 0.12f);
                    drop = new Vector3(Mathf.Cos(round) * out_, 0.05f + 2.9f * Mathf.Pow(Roll(0f, 1f), 1.4f), Mathf.Sin(round) * out_);
                }
                float length = Roll(0.022f, 0.055f), thick = Roll(0.0028f, 0.0052f);
                Vector3 down = new Vector3(Roll(-0.06f, 0.06f), -1f, -0.16f + Roll(-0.05f, 0.05f)).normalized; // it was falling at a slant
                Vector3 across = Vector3.Cross(down, Vector3.right).normalized, along = Vector3.Cross(down, across);
                int first = corners.Count;
                Add(-down * length, -down);
                Add(down * length * 0.55f, down);
                for (int s = 0; s < sides; s++)
                {
                    float turn = s * 2f * Mathf.PI / sides;
                    Vector3 side = across * Mathf.Cos(turn) + along * Mathf.Sin(turn);
                    Add(side * thick + down * length * 0.2f, side);
                    int a = first + 2 + s, b = first + 2 + (s + 1) % sides;
                    triangles.AddRange(new[] { first, b, a, first + 1, a, b });
                }
                void Add(Vector3 corner, Vector3 normal) { corners.Add(corner); normals.Add(normal); drops.Add(drop); }
            }

            string file = Art + "/" + (follows ? "HangingRain" : "HangingRainStill");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(file + ".asset");
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = System.IO.Path.GetFileName(file) };
            mesh.Clear();
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, drops);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = follows ? new Bounds(Vector3.zero, Vector3.one * 2000f) : new Bounds(Vector3.up * 1.5f, new Vector3(3f, 4f, 3f));
            if (isNew) AssetDatabase.CreateAsset(mesh, file + ".asset");
            EditorUtility.SetDirty(mesh);

            var water = PellLakeArt.MaterialAt(file + ".mat", Shader.Find("Drawdown/HangingRain"));
            water.SetVector("_Box", room);
            EditorUtility.SetDirty(water);
            var rain = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            rain.transform.SetParent(parent);
            rain.transform.position = at;
            rain.GetComponent<MeshFilter>().sharedMesh = mesh;
            var shown = rain.GetComponent<MeshRenderer>();
            shown.sharedMaterial = water;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
        }

        // ---- crossing over ----

        static Crossing ThinPlaceInTheRoad(GameObject wren)
        {
            var thin = new GameObject("Where the street is thin");
            thin.transform.position = new Vector3(0f, Ground(ThinZ) + 0.04f, ThinZ);
            var crossing = thin.AddComponent<Crossing>();
            crossing.Configure(wren.GetComponent<PlayerMotor>());

            var bark = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/DogBark.asset");
            var bell = RecorderSetup.MadeIn(Town.LowTown, RecorderSetup.Cue("ChapelBell", "CHAPEL BELL", 40f, "LowTown/Bell"));
            var place = thin.AddComponent<ThinPlace>();
            place.Configure(crossing, bark, bell);
            // Heard through water: dull, and further away than it is.
            var echo = RecorderSetup.Source("What comes through", thin.transform, 2.5f, 26f, 0.6f);
            echo.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1500f;
            echo.gameObject.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Hangar;
            var rush = RecorderSetup.Source("The change", thin.transform, 25f, 200f, 0.9f);
            rush.spatialBlend = 0.35f;
            rush.clip = RecorderSetup.Sound("LowTown/Crossing");
            var glow = GreyboxStreetBuilder.PointLight(thin.transform, "What shows through", thin.transform.position + Vector3.up * 0.9f, Green, 2.2f, 5f);
            RecorderSetup.Wire(place, ("echo", echo), ("rush", rush), ("glow", glow));
            return crossing;
        }

        static void Skies(Crossing crossing)
        {
            var parent = crossing.transform;
            var night = Volume("Low Town volume", parent, 1f, "LowTownNight", profile =>
            {
                var colour = profile.Add<ColorAdjustments>(true);
                colour.postExposure.value = 0.75f;
                colour.contrast.value = 4f;
                colour.saturation.value = -8f;
                colour.colorFilter.value = Color.white;
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.value = 1.1f;
                bloom.threshold.value = 0.8f;
                bloom.scatter.value = 0.78f;
                profile.Add<Vignette>(true).intensity.value = 0.38f;
            });
            var shock = Volume("Shock volume", parent, 2f, "Shock", profile =>
            {
                profile.Add<LensDistortion>(true).intensity.value = -0.42f;
                profile.Add<ChromaticAberration>(true).intensity.value = 0.7f;
            });

            var air = RecorderSetup.Source("The air in Low Town", parent, 1f, 500f, 0f);
            air.spatialBlend = 0f;
            air.loop = true;
            air.clip = RecorderSetup.Sound("LowTown/Air");

            var skies = parent.gameObject.AddComponent<TwoSkies>();
            Light sun = RenderSettings.sun;
            RecorderSetup.Wire(skies, ("crossing", crossing), ("sun", sun), ("lowTownVolume", night), ("shockVolume", shock), ("air", air));
            skies.Configure(new TwoSkies.Sky
            {
                sun = sun.color, sunStrength = sun.intensity, sunAngles = sun.transform.eulerAngles,
                above = RenderSettings.ambientSkyColor, around = RenderSettings.ambientEquatorColor, below = RenderSettings.ambientGroundColor,
                fog = RenderSettings.fogColor, fogThickness = RenderSettings.fogDensity, reflections = RenderSettings.reflectionIntensity
            }, new TwoSkies.Sky
            {
                sun = new Color(0.44f, 0.72f, 0.86f), sunStrength = 1.0f, sunAngles = new Vector3(27f, 204f, 0f), // a moon behind the wave
                above = new Color(0.21f, 0.36f, 0.44f), around = new Color(0.15f, 0.26f, 0.32f), below = new Color(0.07f, 0.12f, 0.15f),
                fog = new Color(0.085f, 0.195f, 0.225f), fogThickness = 0.0165f, reflections = 0.015f
            });
        }

        internal static Volume Volume(string name, Transform parent, float priority, string file, System.Action<VolumeProfile> fill, float weight = 0f)
        {
            string path = "Assets/_Project/Art/Greybox/" + file + ".asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            fill(profile);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            var volume = new GameObject(name).AddComponent<Volume>();
            volume.transform.SetParent(parent, false);
            volume.isGlobal = true;
            volume.priority = priority;
            volume.weight = weight;
            volume.sharedProfile = profile;
            return volume;
        }

        static void LetItWalkHere(Transform town, Crossing crossing, GameObject wren, Vector3[] besideTheLamps)
        {
            // Its map of this street is drawn with today's houses out of the way.
            var away = Object.FindObjectsByType<BelongsTo>(FindObjectsSortMode.None).Where(t => t.town == Town.PellLake).Select(t => t.gameObject).Append(wren).ToArray();
            foreach (var thing in away) thing.SetActive(false);
            var map = LamplighterSetup.DrawMap(LamplighterSetup.Map.transform.parent, new Bounds(new Vector3(0f, Ground(36f), 36f), new Vector3(56f, 14f, 78f)), MapPath);
            map.name = "Where it can walk in Low Town";
            Vector3[] rounds = LamplighterSetup.ThereAndBack(besideTheLamps);
            foreach (var thing in away) thing.SetActive(true);

            var both = LamplighterSetup.Map.transform.parent.gameObject.AddComponent<LamplighterRounds>();
            RecorderSetup.Wire(both, ("crossing", crossing), ("lamplighter", Object.FindFirstObjectByType<Lamplighter>()), ("wren", wren.transform),
                ("oldPellMap", LamplighterSetup.Map), ("lowTownMap", map));
            both.Configure(LamplighterSetup.Rounds, rounds);
        }
    }
}
