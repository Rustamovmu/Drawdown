using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>Parks the cars and leans the bicycles where people left them. Made in ArtSource/Blender/vehicles.py; x is to the driver's right, z ahead.</summary>
    static class VehicleSetup
    {
        const string Folder = "Assets/_Project/Art/Vehicles";
        static readonly Color Warm = new Color(1f, 0.80f, 0.52f);
        static readonly string[] Parts = { "Vehicle", "Glass", "Headlights", "Taillights", "BeaconRed", "BeaconBlue" };

        public static void Add(Transform parent)
        {
            Physics.SyncTransforms();
            Car("Saloon", "Saloon", parent, new Vector2(2.25f, 22f), 1f);
            Car("Estate", "Estate", parent, new Vector2(-2.3f, 13f), 181f);
            Car("Cruiser", "Cruiser", parent, Yard("Sheriff", 6.5f, 11.5f), Land.Plot.Named("Sheriff").Yaw + 28f);
            Car("Pickup", "Pickup", parent, Yard("Filling station", 4.6f, 10.5f), Land.Plot.Named("Filling station").Yaw + 90f);
            Car("Saloon", "Rosa's car", parent, Yard("Diner", -7.5f, 11f), Land.Plot.Named("Diner").Yaw + 176f);
            Car("Pickup", "Holt's pickup", parent, Yard("Holt cabin", -7f, 8f), Land.Plot.Named("Holt cabin").Yaw - 12f);
            Car("Saloon", "Vera's car", parent, new Vector2(-3.75f, -91f), 0f);
            Car("Estate", "Bank car", parent, new Vector2(3.8f, -112f), 180f);
            Car("Pickup", "Hollis's pickup", parent, new Vector2(3.8f, -87.4f), 181f);
            Car("Estate", "Hospital car", parent, Yard("Hospital", -12.5f, 19f), Land.Plot.Named("Hospital").Yaw + 184f);
            Car("Saloon", "Room five", parent, Yard("Motel", 10f, 6.5f), Land.Plot.Named("Motel").Yaw + 172f);
            Car("Pickup", "Farm pickup", parent, Yard("Barn", -9f, 14f), Land.Plot.Named("Barn").Yaw + 64f);
            Bicycle("Arcade bicycle", parent, new Vector2(-8.05f, -121.4f), 4f);
            Bicycle("Wren's bicycle", parent, new Vector2(-6.4f, 45f), 12f);
            Bicycle("School bicycle", parent, Yard("School", -3f, 11f), Land.Plot.Named("School").Yaw + 80f);

            var everything = parent.GetComponentsInChildren<Vehicle>();
            parent.GetComponent<BelongsTo>().minds = everything.Cast<Behaviour>().ToArray();
        }

        public static void Connect(GameObject wren)
        {
            var rider = wren.AddComponent<Rider>();
            RecorderSetup.Wire(rider, ("carrier", wren.GetComponent<RecorderCarrier>()));
            var orbit = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
            RecorderSetup.Wire(orbit.gameObject.AddComponent<RideCamera>(), ("rider", rider));

            var screen = Object.FindFirstObjectByType<TapeHud>().transform;
            var panel = RecorderSetup.Panel("How to drive", screen, new Vector2(0f, 74f), new Vector2(600f, 40f));
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var keys = new HandLettering[3];
            var hints = new HandLettering[3];
            for (int i = 0; i < 3; i++)
            {
                float y = 44f - i * 30f;
                keys[i] = RecorderSetup.Lettering("Key " + (i + 1), panel, new Vector2(-88f, y), new Vector2(90f, 17f), RecorderSetup.Mustard, 1f, 1.15f);
                hints[i] = RecorderSetup.Lettering("Hint " + (i + 1), panel, new Vector2(74f, y), new Vector2(210f, 14f), RecorderSetup.Bone, 0f, 0.95f);
            }
            RecorderSetup.Wire(screen.gameObject.AddComponent<RideHud>(), ("rider", rider), ("all", group), ("keys", keys), ("hints", hints));
        }

        public static void Cross(GameObject wren) =>
            RecorderSetup.Wire(wren.GetComponent<Rider>(), ("crossing", Object.FindFirstObjectByType<Crossing>()));

        /// <summary>In front of a building: x to the right of whoever comes out of the door, z metres in front of the middle of the plot.</summary>
        static Vector2 Yard(string plotName, float x, float z)
        {
            var plot = Land.Plot.Named(plotName);
            return plot.Centre + plot.Turned(new Vector2(x, z));
        }

        internal static float Ground(Vector2 at)
        {
            float ground = Mathf.Abs(at.x) < 9f && at.y > -20f ? GreyboxStreetBuilder.GroundY(at.y) + 0.04f : Land.Drawn(at.x, at.y);
            foreach (var hit in Physics.RaycastAll(new Vector3(at.x, ground + 1.2f, at.y), Vector3.down, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                ground = Mathf.Max(ground, hit.point.y);
            return ground;
        }

        // ---- cars ----

        static void Car(string model, string name, Transform parent, Vector2 at, float yaw)
        {
            bool pickup = model == "Pickup", cruiser = model == "Cruiser";
            float axle = pickup ? 1.51f : 1.48f, wide = pickup ? 2f : 1.98f, length = pickup ? 5.35f : model == "Estate" ? 5.62f : 5.46f;
            float sill = pickup ? 0.46f : 0.27f, roof = pickup ? 1.80f : 1.41f, up = pickup ? 0.21f : 0f;
            var it = Model(model, name, parent);
            Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var flat = new Vector2(ahead.x, ahead.z);
            float front = Ground(at + flat * axle), back = Ground(at - flat * axle);
            it.transform.SetPositionAndRotation(new Vector3(at.x, (front + back) * 0.5f + 0.04f, at.y), Quaternion.LookRotation(new Vector3(ahead.x, (front - back) / (2f * axle), ahead.z)));

            var body = it.AddComponent<Rigidbody>();
            body.mass = pickup ? 1750f : 1680f;
            Bounds shell = Shell(it, model, sill + 0.12f, 0.90f + up);
            Shell(it, pickup ? new Vector3(0f, 1.42f, 0.28f) : new Vector3(0f, 1.14f, model == "Estate" ? -0.75f : -0.42f), pickup ? new Vector3(1.6f, 0.72f, 1.3f) : new Vector3(1.45f, 0.5f, model == "Estate" ? 3.1f : 2.1f));

            var car = it.AddComponent<Car>();
            car.Configure(new[] { "WheelFL", "WheelFR", "WheelRL", "WheelRR" }.Select(w => Part(it, w)).ToArray(), pickup ? 0.385f : 0.345f, body.mass);

            var wheel = Part(it, "SteeringWheel");
            var hands = Point(it.transform, "Hands", it.transform.InverseTransformPoint(wheel.position), Quaternion.Euler(pickup ? 28f : 24f, 0f, 0f));
            const float rim = 0.195f;
            Transform left = OnTheRim(hands, "Left hand", 163f, rim), right = OnTheRim(hands, "Right hand", 17f, rim);
            float floor = sill + 0.09f, driver = pickup ? -0.40f : -0.38f;
            var feet = new[] { Point(it.transform, "Left foot", new Vector3(driver - 0.13f, floor + 0.115f, 0.70f), Quaternion.Euler(-14f, -6f, 0f)), Point(it.transform, "Right foot", new Vector3(driver + 0.13f, floor + 0.13f, 0.73f), Quaternion.Euler(-24f, 5f, 0f)) };
            var seat = Point(it.transform, "Seat", new Vector3(driver, 0.545f + up * 0.9f, 0.17f), Quaternion.identity);
            float beside = wide * 0.5f + 0.62f;
            var doors = new[] { Point(it.transform, "Driver's door", new Vector3(-beside, 0f, 0.15f), Quaternion.identity), Point(it.transform, "Other door", new Vector3(beside, 0f, 0.15f), Quaternion.identity), Point(it.transform, "Behind it", new Vector3(0f, 0f, shell.min.z - 0.5f), Quaternion.identity) };
            var shelf = Point(it.transform, "Beside her", new Vector3(0.12f, 0.57f + up * 0.9f, 0.08f), Quaternion.Euler(-6f, 24f, 0f));

            GroundShade.Under(it.transform, new Vector2(wide + 0.5f, length + 0.4f), 0.86f, Town.PellLake);
            var beams = new GameObject("Beams");
            beams.transform.SetParent(it.transform, false);
            foreach (float side in new[] { -1f, 1f })
            {
                var lamp = new GameObject("Beam").AddComponent<Light>();
                lamp.transform.SetParent(beams.transform, false);
                lamp.transform.localPosition = new Vector3(side * 0.68f, 0.68f + up, length * 0.5f + 0.02f);
                lamp.transform.localRotation = Quaternion.Euler(5f, side * 3f, 0f);
                lamp.type = LightType.Spot;
                lamp.spotAngle = 66f;
                lamp.innerSpotAngle = 22f;
                lamp.range = 44f;
                lamp.intensity = 260f;
                lamp.color = Warm;
                lamp.shadows = side < 0f ? LightShadows.Soft : LightShadows.None;
            }

            RecorderSetup.Wire(car, ("seat", seat), ("shelf", shelf), ("steeringWheel", wheel), ("hands", hands), ("beams", beams), ("headlights", Part(it, "Headlights").GetComponent<Renderer>()), ("taillights", Part(it, "Taillights").GetComponent<Renderer>()),
                ("doors", doors), ("holds", new[] { left, right, feet[0], feet[1] }),
                ("sound", RecorderSetup.Cue("Engine", "ENGINE", 40f, "Vehicles/EngineTake1", "Vehicles/EngineTake2", "Vehicles/EngineTake3")), ("warning", RecorderSetup.Cue("Horn", "CAR HORN", 55f, "Vehicles/Horn")),
                ("crash", RecorderSetup.Cue("Crash", "CRASH", 55f, "Vehicles/CrashTake1", "Vehicles/CrashTake2", "Vehicles/CrashTake3")), ("knock", RecorderSetup.Cue("Knock", "CLANG", 30f, "Vehicles/KnockTake1", "Vehicles/KnockTake2")));
            RecorderSetup.Wire(car, ("splinter", RecorderSetup.Cue("Splinter", "WOOD, BREAKING", 45f, "Vehicles/Splinter1", "Vehicles/Splinter2")));
            it.AddComponent<Dents>().Configure(it.GetComponentsInChildren<MeshFilter>().Where(m => m.name == "Body" || m.name.StartsWith("Glass") || m.name == "Headlights" || m.name == "Taillights").ToArray());
            Steam(it, car, new Vector3(0f, 0.88f + up * 1.2f, length * 0.5f - 0.75f));
            Number(car, "cameraDistance", 8.8f); // so far back that its tail lights are in the picture too

            var sounds = it.AddComponent<VehicleSounds>();
            RecorderSetup.Wire(sounds, ("engine", Loop("Engine", it.transform, 5f, 70f)), ("road", Loop("Road", it.transform, 4f, 40f)), ("skid", Loop("Skid", it.transform, 5f, 50f)), ("scrape", Loop("Scrape", it.transform, 5f, 45f)), ("once", RecorderSetup.Source("Doors and horn", it.transform, 5f, 80f, 1f)),
                ("start", RecorderSetup.Sound("Vehicles/Start")), ("open", RecorderSetup.Sound("Vehicles/DoorOpen")), ("close", RecorderSetup.Sound("Vehicles/DoorClose")), ("warning", RecorderSetup.Sound("Vehicles/Horn")));
        }

        /// <summary>Fingers reach over the rim, away from the driver; the back of the hand looks outwards.</summary>
        static Transform OnTheRim(Transform hub, string name, float degrees, float radius)
        {
            var outwards = new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0f);
            return Point(hub, name, outwards * (radius + 0.012f) + Vector3.back * 0.012f, Quaternion.LookRotation(Vector3.forward + outwards * 0.12f, outwards + Vector3.back * 0.55f));
        }

        // ---- bicycles ----

        static void Bicycle(string name, Transform parent, Vector2 at, float yaw)
        {
            var it = Model("Bicycle", name, parent);
            it.transform.SetPositionAndRotation(new Vector3(at.x, Ground(at) + 0.02f, at.y), Quaternion.Euler(0f, yaw, 0f));
            var bike = it.AddComponent<Bicycle>();
            Transform bars = Part(it, "Handlebars"), crank = Part(it, "Crank");
            Part(it, "Headlights").SetParent(bars, true);
            var pedals = new[] { Part(it, "PedalLeft"), Part(it, "PedalRight") };
            foreach (var pedal in pedals) pedal.SetParent(crank, true);

            // Palms on the grips from above, the balls of her feet on the pedals.
            Transform Grip(float side) => Point(bars, side < 0f ? "Left hand" : "Right hand", new Vector3(side * 0.275f, 0.315f, -0.17f), Quaternion.LookRotation(new Vector3(-side * 0.1f, -0.35f, 1f), Vector3.up));
            Transform Foot(int side) => Point(pedals[side], side == 0 ? "Left foot" : "Right foot", new Vector3(0f, 0.115f, -0.10f), Quaternion.Euler(9f, 0f, 0f));
            var holds = new[] { Grip(-1f), Grip(1f), Foot(0), Foot(1) };
            var seat = Point(it.transform, "Seat", new Vector3(0f, 0.86f, -0.33f), Quaternion.identity);
            var doors = new[] { Point(it.transform, "Left", new Vector3(-0.62f, 0f, 0f), Quaternion.identity), Point(it.transform, "Right", new Vector3(0.62f, 0f, 0f), Quaternion.identity), Point(it.transform, "Behind it", new Vector3(0f, 0f, -1.3f), Quaternion.identity) };
            var shelf = Point(bars, "On the bars", new Vector3(0f, 0.20f, 0.10f), Quaternion.Euler(-78f, 0f, 0f));

            GroundShade.Under(it.transform, new Vector2(0.42f, 1.8f), 0.55f, Town.PellLake);
            var beam = new GameObject("Beam").AddComponent<Light>();
            beam.transform.SetParent(bars, false);
            beam.transform.localPosition = new Vector3(0f, 0.12f, 0.14f);
            beam.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
            beam.type = LightType.Spot;
            beam.spotAngle = 48f;
            beam.innerSpotAngle = 14f;
            beam.range = 18f;
            beam.intensity = 45f;
            beam.color = Warm;
            beam.shadows = LightShadows.None;

            RecorderSetup.Wire(bike, ("seat", seat), ("shelf", shelf), ("front", Part(it, "WheelFront")), ("rear", Part(it, "WheelRear")), ("handlebars", bars), ("crank", crank), ("pedals", pedals), ("beam", beam.gameObject), ("doors", doors), ("holds", holds),
                ("sound", RecorderSetup.Cue("Freewheel", "BICYCLE", 9f, "Vehicles/FreewheelTake1", "Vehicles/FreewheelTake2")), ("warning", RecorderSetup.Cue("Bell", "BICYCLE BELL", 32f, "Vehicles/Bell")));
            Number(bike, "cameraDistance", 4.3f);
            var data = new SerializedObject(bike);
            data.FindProperty("astride").boolValue = true;
            data.ApplyModifiedPropertiesWithoutUndo();
            var sounds = it.AddComponent<VehicleSounds>();
            RecorderSetup.Wire(sounds, ("engine", Loop("Freewheel", it.transform, 1.5f, 14f)), ("road", Loop("BicycleRoad", it.transform, 1.5f, 14f)), ("once", RecorderSetup.Source("Bell", it.transform, 3f, 40f, 1f)), ("warning", RecorderSetup.Sound("Vehicles/Bell")));
        }

        // ---- small things ----

        static AudioSource Loop(string clip, Transform parent, float nearest, float furthest)
        {
            var source = RecorderSetup.Source(clip, parent, nearest, furthest, 0f);
            source.clip = RecorderSetup.Sound("Vehicles/" + clip);
            source.loop = true;
            return source;
        }

        /// <summary>As large and as round as one sees it; every car of the same kind shares it.</summary>
        static Bounds Shell(GameObject it, string model, float low, float high)
        {
            string path = Folder + "/" + model + "Shell.asset";
            var body = Part(it, "Body").GetComponent<MeshFilter>();
            Matrix4x4 intoCar = it.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
            Mesh drawn = Bodywork.Around(body.sharedMesh.vertices.Select(intoCar.MultiplyPoint3x4), low, high), kept = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (kept == null) AssetDatabase.CreateAsset(kept = drawn, path);
            else EditorUtility.CopySerialized(drawn, kept);
            kept.name = model + "Shell";
            var part = it.AddComponent<MeshCollider>();
            part.convex = true;
            part.sharedMesh = kept;
            return kept.bounds;
        }

        static void Shell(GameObject it, Vector3 centre, Vector3 size)
        {
            var box = it.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        /// <summary>The filling station, where Pete has a word to say about it, and the ramp of the garage in Water Street.</summary>
        public static void Workshops(Transform parent)
        {
            var pete = Object.FindObjectsByType<Townsperson>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(p => p.CalledBy == "PETE");
            Shop("Filling station", new Vector2(pete.Round[0].at.x, pete.Round[0].at.z), pete);
            Shop("Garage", EveningSetup.InTheGarage(0f, 6f, 0f).Item1 is var at ? new Vector2(at.x, at.z) : default, null);

            void Shop(string name, Vector2 where, Townsperson owner)
            {
                var it = new GameObject("Workshop, " + name).AddComponent<Workshop>();
                it.transform.SetParent(parent, false);
                it.transform.position = new Vector3(where.x, Ground(where), where.y);
                RecorderSetup.Wire(it, ("tools", RecorderSetup.Source("Tools", it.transform, 3f, 40f, 0.8f)));
                if (owner != null) RecorderSetup.Wire(it, ("owner", owner));
                it.GetComponentInChildren<AudioSource>().clip = RecorderSetup.Sound("Vehicles/KnockTake2");
            }
        }

        static void Steam(GameObject it, Car car, Vector3 hood)
        {
            var paint = WeaponSetup.Puff("CarSmoke", 0, new Color(1f, 1f, 1f, 1f), false);
            paint.SetFloat("_World", (float)Town.PellLake);
            var smoke = AutumnSetup.Drifting(it.transform, "Steam", paint, 110, 3.6f, 0f);
            smoke.transform.localPosition = hood;
            var main = smoke.main;
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = smoke.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.28f;
            AutumnSetup.Go(smoke, new Vector3(Breeze.Way.x * 0.5f, 0f, Breeze.Way.z * 0.5f), new Vector3(0f, 1.3f, 0f), 0.4f);
            AutumnSetup.Grows(smoke, 5f);
            AutumnSetup.Shows(smoke, 1f, 0.06f, 0.35f);
            RecorderSetup.Wire(smoke.gameObject.AddComponent<CarSmoke>(), ("car", car), ("smoke", smoke));
        }

        static Transform Part(GameObject it, string name) => it.GetComponentsInChildren<Transform>().First(t => t.name == name);

        static Transform Point(Transform parent, string name, Vector3 at, Quaternion turn)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.SetLocalPositionAndRotation(at, turn);
            return point;
        }

        static void Number(Component on, string field, float value)
        {
            var data = new SerializedObject(on);
            data.FindProperty(field).floatValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Model(string model, string name, Transform parent)
        {
            string path = Folder + "/" + model + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path) ?? throw new System.IO.FileNotFoundException("Run ArtSource/Blender/vehicles.py first", path);
            var known = importer.GetExternalObjectMap();
            var wanted = Parts.ToDictionary(p => p, Paint);
            if (importer.addCollider || importer.importAnimation || !importer.isReadable || wanted.Any(w => !known.TryGetValue(new AssetImporter.SourceAssetIdentifier(typeof(Material), w.Key), out var m) || m != w.Value))
            {
                foreach (var pair in wanted) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
                importer.addCollider = false;
                importer.isReadable = true; // it can be dented
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.SaveAndReimport();
            }
            var it = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            PrefabUtility.UnpackPrefabInstance(it, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); // its parts are hung on each other here
            it.name = name;
            foreach (var part in it.GetComponentsInChildren<MeshRenderer>())
                if (part.name == "Glass") part.shadowCastingMode = ShadowCastingMode.Off;
            return it;
        }

        static Material Paint(string kind)
        {
            var material = PellLakeArt.MaterialAt(Folder + "/" + kind + ".mat", Shader.Find("Drawdown/Lifelike"));
            bool glass = kind == "Glass", lamp = !glass && kind != "Vehicle";
            Color colour = kind == "Headlights" ? new Color(0.72f, 0.72f, 0.68f) : kind == "Taillights" || kind == "BeaconRed" ? new Color(0.42f, 0.02f, 0.015f) : kind == "BeaconBlue" ? new Color(0.02f, 0.05f, 0.40f) : glass ? new Color(0.02f, 0.026f, 0.028f) : Color.white;
            material.SetColor("_Tint", colour);
            material.SetColor("_Emission", kind == "Headlights" ? Warm : lamp ? colour : Color.black);
            material.SetFloat("_Glow", 0f);
            material.SetFloat("_Kinds", kind == "Vehicle" ? 1f : kind == "Headlights" ? 0.4f : 0f); // the dials share the lamps' material
            material.SetFloat("_Smoothness", glass ? 0.97f : 0.88f);
            material.SetFloat("_World", (float)Town.PellLake);
            material.SetFloat("_See", glass ? 1f : 0f);
            material.SetFloat("_To", glass ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            material.SetFloat("_Writes", glass ? 0f : 1f);
            material.SetFloat("_Sides", glass ? (float)CullMode.Off : (float)CullMode.Back);
            material.renderQueue = glass ? (int)RenderQueue.Transparent : -1;
            if (kind == "Vehicle") material.EnableKeyword("_LACQUERED");
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
