using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// The third chapter in the valley: the lake with water in it, the rowboat, the landing stage at the foot of the dam, the lanterns beside the stone, and Elias.
    /// Places on the stage are measured on the Blender model: x along the dam, y negative towards the water, z up.
    /// </summary>
    static class RefillSetup
    {
        const string Art = "Assets/_Project/Art/Lake", Story = "Assets/_Project/Art/Story";
        const float DamFace = 149.6f, StageZ = 192f, AboveTheWater = 0.42f, Deck = Lake.Full + AboveTheWater;
        const int EverybodyThere = 18;
        static readonly Vector2 Ashore = new Vector2(4.1f, 99.3f), Berth = new Vector2(5.3f, 102f), Mina = new Vector2(6.5f, 97.7f), Washed = new Vector2(1.4f, 96.4f);
        static readonly Vector3 Wheel = new Vector3(1.15f, -0.90f, 1.02f);
        static readonly Color Flame = new Color(1f, 0.62f, 0.27f);
        /// <summary>Metres along the way to the dam, and to the right of it, where the drowned stand on Friday.</summary>
        static readonly Vector2[] InTheWay = { new Vector2(16f, 3f), new Vector2(24f, -4f), new Vector2(31f, 1.5f), new Vector2(39f, -2.5f), new Vector2(46f, 5f), new Vector2(54f, -1f), new Vector2(61f, 3.5f), new Vector2(68f, -3f) };

        const float OutPastTheJetty = -4f; // the way the bow points when it lies at the shore

        static Vector3 OnTheGround(Vector2 at) => new Vector3(at.x, Land.Drawn(at.x, at.y), at.y);

        // ---- the lake ----

        public static void Water(Transform parent)
        {
            var water = PellLakeArt.MaterialAt(Art + "/Lake.mat", Shader.Find("Drawdown/Lake"));
            water.SetTexture("_WavesMap", Waves("Waves"));
            water.SetTexture("_RipplesMap", Waves("Ripples"));
            water.SetTexture("_NetsMap", PellLakeArt.Stack(Art + "/LightNets.png", false, 64));
            water.SetFloat("_Nets", 0.75f);
            water.SetFloat("_World", (float)Town.Both);
            water.renderQueue = -1;
            EditorUtility.SetDirty(water);
            var lake = GreyboxStreetBuilder.Group("The lake", parent).gameObject.AddComponent<Lake>();
            RecorderSetup.Wire(lake, ("water", water));
            lake.enabled = false; // so that it sees its water when it wakes up
            lake.enabled = true;
        }

        static Texture2D Waves(string name)
        {
            string path = Art + "/" + name + ".png";
            var how = (TextureImporter)AssetImporter.GetAtPath(path);
            if (how.textureType != TextureImporterType.NormalMap || how.anisoLevel != 8)
            {
                how.textureType = TextureImporterType.NormalMap;
                how.wrapMode = TextureWrapMode.Repeat;
                how.anisoLevel = 8;
                how.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---- what stands on the shore ----

        public static void Shore()
        {
            var built = GreyboxStreetBuilder.Today("At the foot of the dam");
            Quaternion turned = Quaternion.Euler(0f, 270f, 0f);
            var stage = Bare("LandingStage", built, new Vector3(DamFace, Deck, StageZ), 270f);
            stage.name = "The landing stage";
            Solid(stage, new Vector3(0f, -1.5f, -0.06f), new Vector3(5f, 3f, 0.12f));                                         // the grating, which is full of holes
            Solid(stage, new Vector3(-1.62f, -2.33f, 0.0f), new Vector3(1.2f, 1.1f, 0.028f));                                 // the hatch
            Solid(stage, new Vector3(-2.45f, -1.5f, 0.55f), new Vector3(0.06f, 3f, 1.1f));
            Solid(stage, new Vector3(2.45f, -1.5f, 0.55f), new Vector3(0.06f, 3f, 1.1f));
            Solid(stage, new Vector3(-1.65f, -2.94f, 0.55f), new Vector3(1.6f, 0.06f, 1.1f));
            Solid(stage, new Vector3(1.65f, -2.94f, 0.55f), new Vector3(1.6f, 0.06f, 1.1f));
            Solid(stage, new Vector3(1.15f, -0.62f, 0.6f), new Vector3(0.36f, 0.4f, 1.2f));
            var wheel = Bare("HandWheel", built, On(Wheel.x, Wheel.y, Wheel.z), 270f);
            wheel.name = "The hand wheel";
            GreyboxStreetBuilder.PointLight(built, "Gate lamp", On(0.15f, -0.95f, 2.45f), GreyboxStreetBuilder.Amber, 9f, 12f);

            var afloat = GreyboxStreetBuilder.Today("On the lake");
            var boat = Bare("RowboatAfloat", afloat, OnTheGround(Berth), OutPastTheJetty);
            boat.name = "Rowboat";
            var shell = boat.AddComponent<BoxCollider>();
            shell.center = new Vector3(0f, 0.27f, 0f);
            shell.size = new Vector3(1.25f, 0.5f, 3.4f);
            shell.gameObject.AddComponent<SurfaceTag>().surface = Surface.Wood;
            var lid = Bare("RowboatLid", boat.transform, boat.transform.position, 0f);
            lid.transform.localRotation = Quaternion.identity;
            lid.name = "What keeps the lake out";
            foreach (var part in lid.GetComponentsInChildren<MeshRenderer>())
            {
                part.sharedMaterials = part.sharedMaterials.Select(_ => PellLakeArt.MaterialAt(Art + "/Lid.mat", Shader.Find("Drawdown/Lid"))).ToArray();
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var rows = boat.AddComponent<Rowboat>();
            var oars = new[] { Oar(boat.transform, 1f), Oar(boat.transform, -1f) };
            var seat = Point(boat.transform, "Seat", new Vector3(0f, 0.325f, -0.35f), Quaternion.Euler(0f, 180f, 0f));
            // She looks astern: her left is to starboard.
            var holds = new[]
            {
                Point(boat.transform, "Left hand", new Vector3(0.22f, 0.6f, -0.7f), Quaternion.Euler(0f, 180f, 0f)), Point(boat.transform, "Right hand", new Vector3(-0.22f, 0.6f, -0.7f), Quaternion.Euler(0f, 180f, 0f)),
                Point(boat.transform, "Left foot", new Vector3(0.14f, 0.17f, -0.93f), Quaternion.Euler(-24f, 176f, 0f)), Point(boat.transform, "Right foot", new Vector3(-0.14f, 0.17f, -0.93f), Quaternion.Euler(-24f, 184f, 0f))
            };
            var doors = new[] { ("Right", new Vector3(1.2f, 0f, 0f)), ("Left", new Vector3(-1.2f, 0f, 0f)), ("Before the bow", new Vector3(0f, 0f, 2.25f)), ("Behind the stern", new Vector3(0f, 0f, -2.25f)) }
                .Select(d => Point(boat.transform, d.Item1, d.Item2, Quaternion.identity)).ToArray();
            var shelf = Point(boat.transform, "On the stern board", new Vector3(0f, 0.345f, -1.42f), Quaternion.Euler(0f, 0f, 0f));
            RecorderSetup.Wire(rows, ("lake", Object.FindFirstObjectByType<Lake>()), ("oars", oars), ("seat", seat), ("doors", doors), ("holds", holds), ("shelf", shelf),
                ("water", RecorderSetup.Source("Her oars", boat.transform, 2.5f, 45f, 0.9f)), ("wood", RecorderSetup.Source("Her planks", boat.transform, 1.5f, 28f, 0.7f)),
                ("knocks", Sounds("Boat/Knock", 3)), ("creaks", Sounds("Boat/Creak", 3)),
                ("sound", RecorderSetup.MadeIn(Town.PellLake, RecorderSetup.Cue("Oars", "OARS", 14f, "Boat/Oars1", "Boat/Oars2", "Boat/Oars3", "Boat/Oars4", "Boat/Oars5"))));
            var data = new SerializedObject(rows);
            data.FindProperty("cameraDistance").floatValue = 4.6f;
            data.ApplyModifiedPropertiesWithoutUndo();
            afloat.GetComponent<BelongsTo>().minds = new Behaviour[] { rows };

            // One lantern for Mina, and eighteen that nobody has lit yet.
            var hers = Lantern(built, "Mina's lantern", OnTheGround(Mina + new Vector2(0.62f, 0.25f)), 20f, Town.PellLake);
            GreyboxStreetBuilder.PointLight(hers, "Its light", hers.position + new Vector3(0f, 0.45f, 0f), Flame, 7f, 9f);
            Stone(built);
        }

        static AudioClip[] Sounds(string name, int count) => Enumerable.Range(1, count).Select(i => RecorderSetup.Sound(name + i)).ToArray();

        /// <summary>A place on the landing stage.</summary>
        static Vector3 On(float x, float y, float z) => new Vector3(DamFace + y, Deck + z, StageZ - x);

        static void Solid(GameObject stage, Vector3 at, Vector3 size)
        {
            var box = new GameObject("Something to stand on").AddComponent<BoxCollider>();
            box.transform.SetParent(stage.transform.parent, false);
            box.transform.position = On(at.x, at.y, at.z);
            box.size = new Vector3(size.y, size.z, size.x);
            box.gameObject.AddComponent<SurfaceTag>().surface = Surface.Wood;
        }

        static GameObject Bare(string model, Transform parent, Vector3 at, float yaw)
        {
            var it = PellLakeArt.Place(model, parent, at, yaw);
            foreach (var solid in it.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(solid);
            return it;
        }

        static Transform Oar(Transform boat, float side)
        {
            var it = Bare("Oar", boat, boat.position, 0f);
            it.name = side > 0f ? "The oar to starboard" : "The oar to port";
            it.transform.localPosition = new Vector3(side * 0.66f, 0.515f, -0.63f);
            return it.transform;
        }

        static Transform Point(Transform parent, string name, Vector3 at, Quaternion turn)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.SetLocalPositionAndRotation(at, turn);
            return point;
        }

        /// <summary>With a flame in it, but no light of its own.</summary>
        /// <summary>A flame is the brightest thing in the picture.</summary>
        static Material Burning(Town town)
        {
            var flame = PellLakeArt.MaterialAt(Art + "/Flame" + town + ".mat", Shader.Find("Drawdown/Painted"));
            flame.SetFloat("_World", (float)town);
            flame.SetColor("_Tint", Color.black);
            flame.SetColor("_Emission", new Color(2.1f, 0.72f, 0.13f));
            flame.SetFloat("_Paint", 0f);
            flame.SetFloat("_Brush", 0f);
            flame.SetFloat("_Scan", 0f);
            EditorUtility.SetDirty(flame);
            return flame;
        }

        static Transform Lantern(Transform parent, string name, Vector3 at, float yaw, Town town)
        {
            var it = ChapterSetup.Model("Lantern", parent, Town.Both);
            if (town != Town.Both)
            {
                string its = Art + "/Lantern" + town + ".mat";
                var any = it.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                var paint = PellLakeArt.MaterialAt(its, any.shader);
                paint.CopyPropertiesFromMaterial(any);
                paint.SetFloat("_World", (float)town);
                EditorUtility.SetDirty(paint);
                foreach (var part in it.GetComponentsInChildren<MeshRenderer>()) part.sharedMaterials = part.sharedMaterials.Select(_ => paint).ToArray();
            }
            Object.DestroyImmediate(it.GetComponent<BoxCollider>());
            it.name = name;
            it.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.name = "Its flame";
            flame.transform.SetParent(it.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.118f, 0f);
            flame.transform.localScale = new Vector3(0.036f, 0.066f, 0.036f);
            var burns = flame.GetComponent<MeshRenderer>();
            burns.sharedMaterial = Burning(town);
            burns.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var part in it.GetComponentsInChildren<MeshRenderer>()) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // its own light stands inside it
            return it.transform;
        }

        /// <summary>In two loose half circles in front of the stone, where they do not hide what is written on it.</summary>
        static void Stone(Transform parent)
        {
            Physics.SyncTransforms();
            var stone = GameObject.Find("Memorial")?.transform ?? Object.FindFirstObjectByType<Memorial>().transform;
            var place = GreyboxStreetBuilder.Group("Lanterns beside the stone", parent);
            var all = new List<GameObject>();
            for (int i = 0; i < EverybodyThere; i++)
            {
                bool near = i % 2 == 0;
                float share = (i / 2 + 0.5f) / (EverybodyThere / 2) * 2f - 1f;
                // From the middle outwards, so that three of them do not stand all on one side.
                int k = i / 2;
                share = ((k + 1) / 2) * (k % 2 == 0 ? 1f : -1f) / 4.4f;
                float angle = share * (near ? 82f : 70f) + Mathf.Sin(i * 5.3f) * 4f, away = (near ? 1.12f : 1.62f) + 0.13f * Mathf.Sin(i * 12.7f);
                Vector3 at = stone.position + stone.rotation * Quaternion.Euler(0f, angle, 0f) * Vector3.forward * away;
                if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) at = ground.point;
                all.Add(Lantern(place, "Lantern " + (i + 1), at, i * 67f, Town.PellLake).gameObject);
            }
            var glow = new[] { 0f, -52f, 52f }.Select((angle, i) =>
            {
                Vector3 at = stone.position + stone.rotation * Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 1.35f + Vector3.up * 0.5f;
                var light = GreyboxStreetBuilder.PointLight(place, "Their light " + (i + 1), at, Flame, 0f, 7f);
                light.shadows = LightShadows.None;
                return light;
            }).ToArray();
            var burning = place.gameObject.AddComponent<Lanterns>();
            RecorderSetup.Wire(burning, ("all", all.ToArray()), ("glow", glow));
            parent.GetComponent<BelongsTo>().minds = new Behaviour[] { burning };
        }

        // ---- what can be heard ----

        public static void Cues()
        {
            RecorderSetup.MadeIn(Town.LowTown, RecorderSetup.Cue("Nell", "NELL", 24f, "Story/NellVerse"));
            RecorderSetup.MadeIn(Town.PellLake, RecorderSetup.Cue("HandWheel", "HAND WHEEL", 42f, "Story/Wheel1", "Story/Wheel2", "Story/Wheel3"));
        }

        static SoundCue Cue(string name) => AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/" + name + ".asset");

        // ---- everything else ----

        public static ThirdEvening Add(Transform root, GameObject wren, Townsperson[] people, CanvasGroup nothing, Ending street)
        {
            var parent = GreyboxStreetBuilder.Group("The third evening", root);
            Townsperson gus = people.Single(p => p.name == "Gus"), mina = people.Single(p => p.name == "Mina"), crewe = people.Single(p => p.name == "Crewe");
            var lake = Object.FindFirstObjectByType<Lake>();
            var boat = Object.FindFirstObjectByType<Rowboat>();
            RecorderSetup.Wire(lake, ("wren", wren.GetComponent<PlayerMotor>()), ("splashes", RecorderSetup.Source("What falls into it", lake.transform, 3f, 50f, 0.8f)), ("small", Sounds("Boat/Splash", 3)));

            // The two ends of the way across.
            var shore = Place(parent, "At the water", OnTheGround(Ashore) + Vector3.up * 0.04f, 180f);
            var shoreBerth = Place(parent, "Where the boat lies", OnTheGround(Berth), OutPastTheJetty);
            var stage = Place(parent, "On the landing stage", On(0f, -2.35f, 0.04f), 90f);
            var stageBerth = Place(parent, "Alongside the stage", new Vector3(DamFace - 4.02f, Lake.Full, StageZ), 180f);
            var data = new SerializedObject(boat);
            var landings = data.FindProperty("landings");
            landings.arraySize = 2;
            foreach (var (i, stands, berth) in new[] { (0, shore, shoreBerth), (1, stage, stageBerth) })
            {
                landings.GetArrayElementAtIndex(i).FindPropertyRelative("stands").objectReferenceValue = stands;
                landings.GetArrayElementAtIndex(i).FindPropertyRelative("berth").objectReferenceValue = berth;
            }
            data.ApplyModifiedPropertiesWithoutUndo();

            // The wheel.
            var thing = GameObject.Find("The hand wheel");
            var turns = thing.AddComponent<Usable>();
            turns.Reach = 1.7f;
            var wheel = thing.AddComponent<HandWheel>();
            var rush = ChapterSetup.Everywhere(parent, "Behind the gate", "Story/Rush", 0f);
            rush.spatialBlend = 1f;
            rush.minDistance = 7f;
            rush.maxDistance = 120f;
            rush.rolloffMode = AudioRolloffMode.Logarithmic;
            rush.transform.position = On(1.15f, -0.6f, -1.2f);
            var squeals = RecorderSetup.Source("It squeals", thing.transform, 5f, 130f, 1f);
            RecorderSetup.Wire(wheel, ("wheel", thing.transform), ("squeals", squeals), ("rush", rush), ("scream", Cue("HandWheel")), ("opens", RecorderSetup.Sound("Story/GateOpens")));

            // Mr. Crewe, on the hatch, with the water behind him.
            Vector3 his = On(-1.55f, -2.3f, 0.02f);
            var creweStands = Place(parent, "Behind her", his, Quaternion.LookRotation(Vector3.ProjectOnPlane(On(Wheel.x, -1.6f, 0f) - his, Vector3.up)).eulerAngles.y);
            Transform wet = GreyboxStreetBuilder.Today("Where he has stood on Friday");
            wet.SetParent(parent);
            Physics.SyncTransforms();
            var puddle = EveningSetup.Puddle("The puddle on the landing stage", wet, his, 130f);

            var below = GreyboxStreetBuilder.PointLight(parent, "What passes underneath", new Vector3(90f, Lake.Full - 2f, 155f), GreyboxStreetBuilder.Green, 0f, 15f);
            below.shadows = LightShadows.None;
            var deep = RecorderSetup.Source("Its hum", parent, 6f, 60f, 1f);
            deep.clip = RecorderSetup.Sound("Story/Underneath");
            var reel = RecorderSetup.Source("Odell's machine, running", parent, 2f, 26f, 0.9f);
            var machine = Object.FindObjectsByType<Usable>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(u => u.name == "Odell's old machine");
            reel.transform.position = machine.transform.position;
            var set = GameObject.Find("The set on the doorstep").transform;
            var stolen = ChapterSetup.Everywhere(parent, "Somebody else, with her voice", "Story/Stolen", 1f);
            stolen.spatialBlend = 1f;
            stolen.minDistance = 5f;
            stolen.maxDistance = 90f;
            stolen.transform.position = set.position + Vector3.up * 0.2f;

            var evening = parent.gameObject.AddComponent<ThirdEvening>();
            var drowned = Object.FindObjectsByType<Drowned>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(d => d.name, System.StringComparer.Ordinal).Take(InTheWay.Length).ToArray();
            RecorderSetup.Wire(evening, ("mina", mina), ("crewe", crewe), ("minaTalks", mina.gameObject.AddComponent<Usable>()), ("creweTalks", crewe.GetComponent<Usable>()), ("turns", turns), ("machine", machine),
                ("wren", wren.GetComponent<PlayerMotor>()), ("recorder", Object.FindFirstObjectByType<TapeRecorder>()), ("crossing", Object.FindFirstObjectByType<Crossing>()), ("wake", Object.FindFirstObjectByType<WakeOnTheShore>()),
                ("it", Object.FindFirstObjectByType<Lamplighter>()), ("rounds", Object.FindFirstObjectByType<LamplighterRounds>()), ("drowned", drowned),
                ("lake", lake), ("boat", boat), ("stranded", GameObject.Find("Stranded rowboat")), ("shore", shore), ("shoreBerth", shoreBerth), ("stage", stage), ("stageBerth", stageBerth),
                ("minaStands", Place(parent, "Mina waits here", OnTheGround(Mina), 208f)), ("creweStands", creweStands), ("wakes", Place(parent, "Where the lake leaves her", OnTheGround(Washed) + Vector3.up * 0.05f, 20f)),
                ("herLantern", GameObject.Find("Mina's lantern")), ("wheel", wheel), ("below", below), ("deep", deep),
                ("puddle", puddle), ("him", RecorderSetup.Source("Where he stands on Friday", parent, 2.5f, 30f, 1f)), ("steps", RecorderSetup.Sound("Story/WetSteps")), ("stands", RecorderSetup.Sound("Story/HeStandsThere")), ("nothing", nothing),
                ("nell", Cue("Nell")), ("stolen", stolen), ("reel", reel), ("on", RecorderSetup.Sound("Story/ReelOn")), ("off", RecorderSetup.Sound("Story/ReelOff")), ("cottage", set),
                ("last", Last(parent, street, gus, mina, stolen, nothing)), ("lanterns", Object.FindFirstObjectByType<Lanterns>()));
            var places = new SerializedObject(evening);
            var list = places.FindProperty("theirPlaces");
            list.arraySize = InTheWay.Length;
            Vector2 way = (new Vector2(stageBerth.position.x, stageBerth.position.z) - Berth).normalized, right = new Vector2(way.y, -way.x);
            for (int i = 0; i < InTheWay.Length; i++)
            {
                Vector2 at = Berth + way * InTheWay[i].x + right * InTheWay[i].y;
                list.GetArrayElementAtIndex(i).vector3Value = new Vector3(at.x, 0f, at.y);
            }
            places.ApplyModifiedPropertiesWithoutUndo();
            return evening;
        }

        /// <summary>By the water, and at the foot of the dam: where she goes on when somebody comes back to the game.</summary>
        public static Transform[] Returns(Transform parent) => new[]
        {
            Place(parent, "By the water", OnTheGround(new Vector2(3.2f, 94.4f)) + Vector3.up * 0.05f, 40f),
            Place(parent, "At the foot of the dam", On(0.1f, -1.7f, 0.04f), 90f)
        };

        // ---- the last scene ----

        static LastRound Last(Transform parent, Ending street, Townsperson gus, Townsperson mina, AudioSource stolen, CanvasGroup nothing)
        {
            var root = GreyboxStreetBuilder.Group("The last round", parent);
            root.gameObject.AddComponent<BelongsTo>().town = Town.LowTown;
            float High(float z) => GreyboxStreetBuilder.GroundY(z) + 0.045f;
            Vector3 her = new Vector3(-2.5f, High(12.4f), 12.4f), his = new Vector3(-1.0f, High(17.2f), 17.2f), from = new Vector3(-0.2f, High(21.9f), 21.9f);
            Vector3 toHer = Vector3.ProjectOnPlane(her - his, Vector3.up).normalized, aside = Vector3.Cross(Vector3.up, toHer);

            var elias = FolkArt.Person("Elias", false, root, Town.LowTown);
            elias.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            GroundShade.Under(elias.transform, new Vector2(0.95f, 0.85f), 0.5f, Town.LowTown);
            var lamp = Lantern(elias.transform, "His lantern", elias.transform.position, 0f, Town.LowTown);
            RecorderSetup.Wire(lamp.gameObject.AddComponent<Hangs>(), ("hand", elias.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightMiddleProximal)), ("who", elias.transform));
            var light = GreyboxStreetBuilder.PointLight(lamp, "Its light", lamp.position + new Vector3(-0.12f, 0.62f, 0.62f), Flame, 0f, 11f);

            CinemachineCamera Look(string name, Vector3 at, Vector3 to, float wide)
            {
                var view = ChapterSetup.View(root, name, 62, wide);
                view.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                return view;
            }
            var views = new[]
            {
                Look("Over her shoulder", her - toHer * -1.9f + aside * -0.75f + Vector3.up * 1.72f, from + Vector3.up * 1.9f, 38f),
                Look("Up at him", his + toHer * 2.7f + aside * 0.7f + Vector3.up * 0.9f, his + Vector3.up * 2.0f, 44f),
                Look("At the man", his + toHer * 1.55f + aside * 0.42f + Vector3.up * 1.52f, his + Vector3.up * 1.60f, 32f),
                Look("After him", his - toHer * 2.7f + aside * 1.0f + Vector3.up * 1.75f, her + toHer * 1.5f + Vector3.up * 1.25f, 40f)
            };

            var hers = Lantern(parent, "One lantern", root.position, 0f, Town.Both);
            var glow = GreyboxStreetBuilder.PointLight(hers, "Its light", hers.position + Vector3.up * 0.12f, Flame, 0f, 9f);
            glow.shadows = LightShadows.None;
            var voice = RecorderSetup.Source("Nell, once more", root, 1f, 10f, 0.95f);
            voice.spatialBlend = 0f;
            float top = 15f;
            Vector3 Up(float x, float z) => new Vector3(x, GreyboxStreetBuilder.GroundY(z) + 0.03f, z);

            var last = root.gameObject.AddComponent<LastRound>();
            RecorderSetup.Wire(last, ("it", Object.FindFirstObjectByType<Lamplighter>()), ("itsBody", Object.FindFirstObjectByType<LamplighterBody>()), ("elias", elias), ("hisLamp", light),
                ("wrenStands", Place(root, "She stands here", her, Quaternion.LookRotation(-toHer).eulerAngles.y)), ("comesFrom", Place(root, "He comes from there", from, 0f)), ("stops", Place(root, "He stops here", his, 0f)),
                ("goesTo", Place(root, "He goes up there", new Vector3(-0.6f, High(-10f), -10f), 0f)), ("voice", voice), ("stolen", stolen), ("nell", Cue("Nell")),
                ("breaks", RecorderSetup.Sound("Story/GoesOut")), ("catches", RecorderSetup.Sound("Story/LampCatches")), ("views", views), ("nothing", nothing),
                ("street", street), ("lantern", hers.gameObject), ("gus", gus), ("mina", mina), ("gusStands", Place(root, "Gus stands here at the end", Up(3.05f, top + 1.4f), -6f)), ("minaStands", Place(root, "Mina stands here at the end", Up(2.35f, top + 0.75f), -4f)),
                ("passing", RecorderSetup.Source("Somebody goes past", root, 3f, 40f, 0.7f)));
            return last;
        }

        static Transform Place(Transform parent, string name, Vector3 at, float yaw)
        {
            var place = new GameObject(name).transform;
            place.SetParent(parent, false);
            place.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return place;
        }
    }
}
