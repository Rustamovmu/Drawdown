using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// Puts the new places on their plots. Every model has written a list of what belongs to it (doors, panes, lamps, furniture, things to find) into a file beside it,
    /// measured on the Blender model: x along the front, y negative towards the front, z up.
    /// </summary>
    static class PlacesSetup
    {
        internal const string Models = "Assets/_Project/Art/PellLake/Models/", Town_ = "Assets/_Project/Art/Town";
        const float Sill = 0.1f;                                                         // the shops are level with the pavement, not with the road
        const float LeafWide = 1.04f, LeafHigh = 2.12f;                                  // as main_street.py builds them
        const float SeesHouses = 300f, SeesLamps = 170f, SeesInside = 95f, SeesSmall = 150f, SeesRooms = 40f;
        static readonly Color Lamp = new Color(1f, 0.70f, 0.40f), Tube = new Color(1f, 0.86f, 0.64f), Red = new Color(1f, 0.22f, 0.12f), Blue = new Color(0.30f, 0.52f, 1f), Screen = new Color(0.55f, 0.72f, 1f);

        [Serializable] class Note { public float x, y, z, ax, ay, nx, ny, w, h, turn, size = 1f, strength, range, speed; public string name, kind; public bool locked, ajar, strong, bad; }
        [Serializable] class Notes { public Note[] doors = new Note[0], panes = new Note[0], lamps = new Note[0], things = new Note[0], loot = new Note[0], blinks = new Note[0], turns = new Note[0], cars = new Note[0], fits = new Note[0], smalls = new Note[0], hangs = new Note[0], above = new Note[0]; }

        static readonly List<Pieces.Piece> pieces = new List<Pieces.Piece>();
        static readonly List<(Transform place, Transform inside, Note note)> found = new List<(Transform, Transform, Note)>();
        static readonly List<string> loose = new List<string>();
        static Transform all;

        public static void Add(Transform parent)
        {
            all = parent;
            pieces.Clear();
            found.Clear();
            loose.Clear();
            Sounds();

            // ---- Main Street ----
            foreach (var (model, plot) in new[] { ("Hardware", "Hardware"), ("Records", "Records"), ("Cinema", "Cinema"), ("Arcade", "Arcade"), ("Launderette", "Launderette"), ("Authority", "Water Authority"), ("Drugstore", "Drugstore"), ("Bank", "Bank"), ("HotelPell", "Hotel") })
                On(model, plot, Vector2.zero, 0f, plot == "Arcade" || plot == "Launderette" || plot == "Drugstore" ? Surface.Road : Surface.Wood, Sill);
            On("Bandstand", "Green", Vector2.zero, 0f, Surface.Wood);
            On("Church", "Church");
            foreach (string house in new[] { "A", "B", "C", "D" }) Home(On("House" + house, "House " + house));
            On("Hospital", "Hospital", floor: Surface.Road);
            StreetSetup.Add(parent);

            // ---- out along the roads ----
            On("Motel", "Motel", floor: Surface.Road);
            Fair();
            Home(On("FarmHouse", "Farmhouse"));
            On("FarmBarn", "Barn");
            Corn();
            On("Silo", "Barn", new Vector2(11.5f, -9.5f), 0f, Surface.Road);
            On("SawShed", "Sawmill", new Vector2(0f, -8f));
            On("Burner", "Sawmill", new Vector2(-18.5f, 13f), 0f, Surface.Road);
            foreach (var (x, y, yaw) in new[] { (15f, 11f, 6f), (7.5f, 15.5f, -4f), (20.5f, -18f, 88f) }) On("LogPile", "Sawmill", new Vector2(x, y), yaw);
            On("Graves", "Cemetery", floor: Surface.Grass);
            On("CampLodge", "Camp lodge");
            for (int i = 1; i <= 4; i++) On("Cabin" + i, "Cabin " + i);
            Camp();

            // The galleries inside the dam. Their floor is level with the mud in front of the wall.
            Stand("DamTunnels", "Under the dam", new Vector3(Land.DamX, Land.DamCrest - 12.2f, (Land.DamSouth + Land.DamNorth) * 0.5f), 90f, Surface.Road);
            Closed();
            RangeSetup.Stand();
            EveningSetup.Stand();
        }

        /// <summary>What was already there sleeps too when nobody can see it.</summary>
        public static void AlsoSleeps(Transform group)
        {
            foreach (Transform one in group)
                if (one.GetComponentInChildren<Renderer>() != null && one.name != "Dam" && one.name != "Power lines") Asleep(one.gameObject, SeesHouses);
        }

        /// <summary>Once everything stands, somebody looks after what is awake.</summary>
        public static void Finish()
        {
            if (loose.Count > 0) throw new InvalidOperationException(string.Join("\n", loose));
            all.gameObject.AddComponent<Pieces>().Configure(pieces.ToArray());
            Debug.Log($"[Drawdown] {pieces.Count} pieces, {all.GetComponentsInChildren<Door>().Length} doors, {all.GetComponentsInChildren<Pane>().Length} panes, {all.GetComponentsInChildren<Light>().Length} lamps, {found.Count} things to find");
        }

        /// <summary>Four rooms under one roof, without the porch, as family_house in places.py builds them. Somebody lives there who does not like the light.</summary>
        internal static void Home(Transform place) => place.gameObject.AddComponent<Home>().Configure(new Vector3(0f, 0.46f + 1.35f, -1.6f), new Vector3(9.8f, 2.7f, 8.2f),
            place.GetComponentsInChildren<Door>(true), place.GetComponentsInChildren<Light>(true));

        // ---- a building and what belongs to it ----

        internal static Transform On(string model, string plotName, Vector2 aside = default, float turn = 0f, Surface floor = Surface.Wood, float raise = 0f)
        {
            var plot = Land.Plot.Named(plotName);
            Vector2 at = plot.Centre + plot.Turned(aside);
            return Stand(model, model.StartsWith(plotName) || aside != Vector2.zero ? model : plotName, new Vector3(at.x, plot.Height + raise, at.y), plot.Yaw + turn, floor);
        }

        /// <summary>The model, and in groups of their own its lamps and everything one only sees from close by.</summary>
        internal static Transform Stand(string model, string name, Vector3 at, float yaw, Surface floor = Surface.Road, float reach = SeesHouses)
        {
            var place = GreyboxStreetBuilder.Group(name, all);
            place.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var shell = PellLakeArt.Place(model, place, at, yaw, floor);
            Asleep(shell, reach);

            var file = AssetDatabase.LoadAssetAtPath<TextAsset>(Models + model + ".json");
            if (file == null) return place;
            var notes = JsonUtility.FromJson<Notes>(file.text);
            Transform inside = GreyboxStreetBuilder.Group("Inside", place), lamps = GreyboxStreetBuilder.Group("Lamps", place);
            inside.SetPositionAndRotation(at, place.rotation);
            lamps.SetPositionAndRotation(at, place.rotation);
            foreach (Note door in notes.doors) Hang(place, inside, door);
            foreach (Note pane in notes.panes) Glaze(place, inside, pane);
            foreach (Note lamp in notes.lamps) Light(place, lamps, lamp);
            foreach (Note thing in notes.things) Thing(thing.name, inside, In(place, thing), yaw - thing.turn, thing.size);
            foreach (Note thing in notes.loot) found.Add((place, inside, thing));
            foreach (Note lamp in notes.blinks) Blinking(lamps, In(place, lamp), found.Count * 0.37f % 1f, lamp.z > 3f ? 0.376f : 0.16f);
            if (notes.fits.Length + notes.smalls.Length + notes.hangs.Length > 0) Furnish(place, notes, yaw);
            if (inside.childCount > 0) Asleep(inside.gameObject, SeesInside);
            if (lamps.childCount > 0) Asleep(lamps.gameObject, SeesLamps);
            foreach (Note wheel in notes.turns) Wheel(place, wheel);
            return place;
        }

        /// <summary>What makes it somebody's room: furniture, what lies on it and what hangs on the walls. All of it is only there for somebody who stands before the window or comes in.</summary>
        static void Furnish(Transform place, Notes notes, float yaw)
        {
            Transform Room(string name, Transform parent)
            {
                var room = GreyboxStreetBuilder.Group(name, parent);
                room.SetPositionAndRotation(place.position, place.rotation);
                return room;
            }
            Transform rooms = Room("Rooms", place), stands = Room("Stands", rooms), hangs = Room("Hangs", rooms), above = Room("Above", rooms);
            var exact = new List<Component>();
            foreach (var part in place.Find("Inside").GetComponentsInChildren<MeshFilter>())
                if (part.GetComponentInParent<Door>() == null && part.GetComponentInParent<Pane>() == null) exact.Add(AsDrawn(part));

            foreach (var (some, group, small) in new[] { (notes.fits, stands, false), (notes.hangs, hangs, true), (notes.above, above, true), (notes.smalls, stands, true) })
                foreach (Note n in some)
                {
                    Transform it = Thing(n.name, group, In(place, n), yaw - n.turn, n.size);
                    if (small)
                    {
                        foreach (var part in it.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part); // nobody stumbles over a cup
                        foreach (var part in it.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    if (group == above) it.position += Vector3.up * (In(place, n).y - it.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y)); // the note says where the ceiling is
                    Physics.SyncTransforms();
                    if (!LetGo(it, place, group == hangs ? -it.forward : group == above ? Vector3.up : Vector3.down))
                        loose.Add($"{place.name}: nothing holds the {n.name} at ({n.x}, {n.y}, {n.z})");
                    exact.AddRange(it.GetComponentsInChildren<MeshFilter>().Select(AsDrawn));
                }
            foreach (var part in exact) Object.DestroyImmediate(part);
            Asleep(rooms.gameObject, SeesRooms);
        }

        static Component AsDrawn(MeshFilter part)
        {
            var solid = part.gameObject.AddComponent<MeshCollider>();
            solid.sharedMesh = part.sharedMesh;
            return solid;
        }

        /// <summary>Moves it along `way` until it touches something, up to fourteen centimetres back or half a metre on. Boxes do not count: they are bigger than what is in them.</summary>
        static bool LetGo(Transform it, Transform place, Vector3 way)
        {
            const float back = 0.14f, on = 0.5f;
            var points = it.GetComponentsInChildren<MeshFilter>().SelectMany(m => m.sharedMesh.vertices.Select(m.transform.TransformPoint)).ToArray();
            float low = points.Max(p => Vector3.Dot(p, way)), best = float.MaxValue;
            var touching = points.Where(p => Vector3.Dot(p, way) > low - 0.012f).ToArray();
            for (int i = 0; i < touching.Length; i += Mathf.Max(1, touching.Length / 40))
            {
                Vector3 from = touching[i] + way * (low - Vector3.Dot(touching[i], way) - back);
                foreach (var hit in Physics.RaycastAll(from, way, back + on, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    if (hit.collider is MeshCollider && hit.transform.IsChildOf(place) && !hit.transform.IsChildOf(it)) best = Mathf.Min(best, hit.distance - back);
            }
            if (best > 9f) return false;
            it.position += way * best;
            Physics.SyncTransforms();
            return true;
        }

        internal static void Asleep(GameObject thing, float reach)
        {
            var parts = thing.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray(); // smoke that has not risen yet is nowhere
            var around = parts.Length > 0 ? parts[0].bounds : new Bounds(thing.transform.childCount > 0 ? thing.transform.GetChild(0).position : thing.transform.position, Vector3.one);
            foreach (var part in parts) around.Encapsulate(part.bounds);
            foreach (var lamp in thing.GetComponentsInChildren<Light>()) around.Encapsulate(lamp.transform.position);
            pieces.Add(new Pieces.Piece(thing, around.center, new Vector2(around.extents.x, around.extents.z).magnitude, reach));
        }

        static Vector3 In(Transform place, Note n) => place.TransformPoint(new Vector3(-n.x, n.z, -n.y));
        static Vector3 Way(Transform place, float x, float y) => place.TransformDirection(new Vector3(-x, 0f, -y)).normalized;

        static void Hang(Transform place, Transform inside, Note n)
        {
            var hinge = GreyboxStreetBuilder.Group("Door", inside);
            Vector3 along = Way(place, n.ax, n.ay), outwards = Way(place, n.nx, n.ny);
            hinge.SetPositionAndRotation(In(place, n), Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up));
            var leaf = GreyboxStreetBuilder.Group("Leaf", hinge);
            leaf.localPosition = Vector3.zero;
            leaf.localRotation = Quaternion.identity;
            var shape = GreyboxStreetBuilder.Group("Shape", leaf);
            shape.localPosition = Vector3.zero;
            shape.localRotation = Quaternion.identity;
            shape.localScale = new Vector3(n.w / LeafWide, n.h / LeafHigh, 1f);
            var model = PellLakeArt.Place(n.kind, shape, hinge.position, hinge.eulerAngles.y + 180f);
            foreach (var part in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part);
            var wood = leaf.gameObject.AddComponent<BoxCollider>();
            wood.center = new Vector3(n.w * 0.5f, n.h * 0.5f, 0f);
            wood.size = new Vector3(n.w, n.h, 0.06f);
            leaf.gameObject.AddComponent<SurfaceTag>().surface = n.kind == "DoorSteel" ? Surface.Road : Surface.Wood;
            var handle = GreyboxStreetBuilder.Group("Handle", hinge).gameObject.AddComponent<Usable>();
            handle.transform.localPosition = new Vector3(n.w * 0.5f, 0f, 0f);
            handle.Reach = 1.45f;
            float lasts = n.kind == "DoorSteel" ? 14f : n.kind == "DoorPlanks" ? 2.2f : n.kind == "DoorGlass" ? 2.6f : 3.4f;
            hinge.gameObject.AddComponent<Door>().Configure(leaf, wood, handle, Vector3.Dot(hinge.forward, outwards) > 0f ? 100f : -100f, n.locked, n.ajar, lasts);
        }

        static void Glaze(Transform place, Transform inside, Note n)
        {
            var frame = GreyboxStreetBuilder.Group("Pane", inside);
            Vector3 along = Way(place, n.ax, n.ay);
            frame.SetPositionAndRotation(In(place, n), Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up));
            var glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glass.name = "Glass";
            glass.transform.SetParent(frame, false);
            glass.transform.localScale = new Vector3(n.w, n.h, 0.012f);
            var look = glass.GetComponent<MeshRenderer>();
            look.sharedMaterial = WindowGlass();
            look.shadowCastingMode = ShadowCastingMode.Off;
            frame.gameObject.AddComponent<Pane>().Configure(glass, n.w, n.h, n.strong);
        }

        static Material WindowGlass()
        {
            var glass = PellLakeArt.LoadOrCreate("WindowGlass", Shader.Find("Drawdown/Lifelike"));
            glass.SetColor("_Tint", new Color(0.025f, 0.032f, 0.035f));
            glass.SetFloat("_Smoothness", 0.97f); // at 0.95 it is left to the machine whether the sky in it is sharp
            glass.SetFloat("_See", 1f);
            glass.SetFloat("_To", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_Writes", 0f);
            glass.SetFloat("_Sides", (float)CullMode.Back);
            glass.SetFloat("_World", (float)Town.PellLake);
            glass.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(glass);
            return glass;
        }

        static void Light(Transform place, Transform lamps, Note n)
        {
            Color colour = n.kind == "tube" ? Tube : n.kind == "red" ? Red : n.kind == "blue" ? Blue : n.kind == "screen" ? Screen : n.kind == "old" ? GreyboxStreetBuilder.Green : Lamp;
            var lamp = GreyboxStreetBuilder.PointLight(lamps, "Lamp", In(place, n), colour, n.strength, n.range);
            if (n.bad) lamp.gameObject.AddComponent<BadContact>();
        }

        internal static void Blinking(Transform parent, Vector3 at, float startsAt, float thick)
        {
            var lamp = GreyboxStreetBuilder.PointLight(parent, "Warning lamp", at, Lamp, 7f, 11f);
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // right through the box, so that it shows on both sides
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.name = "Bulb";
            bulb.transform.SetParent(lamp.transform, false);
            bulb.transform.rotation = parent.rotation * Quaternion.Euler(90f, 0f, 0f);
            bulb.transform.localScale = new Vector3(0.21f, thick * 0.5f, 0.21f);
            bulb.GetComponent<MeshRenderer>().sharedMaterial = PellLakeArt.Paint("Glow", Town.PellLake);
            lamp.gameObject.AddComponent<Blinks>().Configure(bulb, 1.5f, startsAt);
        }

        /// <summary>Things lie in these, or one can look through under them. A box would fill them up.</summary>
        static readonly string[] Open = { "SteelShelves", "DisplayShelves", "RoundTable", "PicnicTable", "Desk", "Bench", "IronGate" };

        /// <summary>Furniture and tools from Poly Haven, prepared in ArtSource/Blender/town_props.py.</summary>
        internal static Transform Thing(string name, Transform parent, Vector3 at, float yaw, float size = 1f)
        {
            var it = ChapterSetup.Model(name, parent, Town.PellLake, Town_).transform;
            it.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            it.localScale = Vector3.one * size;
            if (Open.Contains(name))
            {
                Object.DestroyImmediate(it.GetComponent<Collider>());
                foreach (var part in it.GetComponentsInChildren<MeshFilter>()) part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
            }
            if (name == "Sconce" || name == "Crutches" || name == "Lifebuoy") Object.DestroyImmediate(it.GetComponent<Collider>()); // nobody stumbles over these
            if (name == "TrashCan") GivesWay(it.gameObject);
            return it;
        }

        /// <summary>Too thin to stop a car. What burns on it goes out when it falls.</summary>
        internal static void GivesWay(GameObject thing, params GameObject[] burning)
        {
            foreach (var part in thing.GetComponentsInChildren<MeshCollider>())
            {
                Mesh drawn = part.sharedMesh, thick = Bodywork.Thick(drawn, 0.16f); // or it would slip through the ground when it lands flat
                if (thick != drawn) part.sharedMesh = PellLakeArt.Keep(thick, drawn.name + "Thick");
                part.convex = true; // or it could not fall
            }
            thing.AddComponent<GivesWay>().Burns(burning);
        }

        static Vector3 Beside(string plotName, float x, float y, float up = 0f)
        {
            var plot = Land.Plot.Named(plotName);
            Vector2 at = plot.Centre + plot.Turned(new Vector2(x, y));
            return new Vector3(at.x, Land.Drawn(at.x, at.y) + up, at.y);
        }

        // ---- the fair, closed since September ----

        static void Fair()
        {
            const string here = "Fairground";
            float yaw = Land.Plot.Named(here).Yaw;
            On("TicketBooth", here, new Vector2(5.5f, 26f));
            On("FerrisStand", here, new Vector2(-21f, -13f));
            On("GhostTrain", here, new Vector2(23f, -19f));
            On("StallRings", here, new Vector2(-31f, 9f), 90f);
            On("StallCorn", here, new Vector2(-31f, 16f), 90f);
            On("StallDucks", here, new Vector2(1f, -25f));
            var round = On("Carousel", here, new Vector2(15f, 5f), 0f, Surface.Wood);
            var body = round.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            round.gameObject.AddComponent<Turning>().Configure(Vector3.up, 3.4f, new Transform[0]);
            Fence(Beside(here, -43f, 33f), Beside(here, -7f, 33f), 5);
            Fence(Beside(here, 9f, 33f), Beside(here, 43f, 33f), 3);
            Fence(Beside(here, -43f, -33f), Beside(here, -43f, 33f), 8);
            Fence(Beside(here, 43f, 33f), Beside(here, 43f, -33f), 11);
            var small = GreyboxStreetBuilder.Group("Left at the fair", all);
            foreach (var (name, x, y, turn) in new[] { ("TrashCan", 2.2f, 24.6f, 20f), ("Bench", -8f, 6f, 90f), ("Bench", 4f, -8f, 200f), ("Crate", -28.4f, 5.2f, 34f), ("Drum", 33f, -11f, 0f), ("TrashCan", -26.6f, 20.4f, 70f) })
                Thing(name, small, Beside(here, x, y), yaw + turn);
            Asleep(small.gameObject, SeesSmall);
        }

        static void Wheel(Transform place, Note n)
        {
            var hub = Stand(n.name, "The big wheel", In(place, n), place.eulerAngles.y, Surface.Road, SeesHouses + 40f);
            var cars = JsonUtility.FromJson<Notes>(AssetDatabase.LoadAssetAtPath<TextAsset>(Models + n.name + ".json").text).cars;
            var hung = new List<Transform>();
            foreach (Note car in cars)
            {
                var it = Stand("FerrisCar", "A car of the big wheel", In(hub, car), place.eulerAngles.y, Surface.Road, SeesHouses + 40f);
                it.SetParent(hub, true);
                hung.Add(it);
            }
            foreach (var part in hub.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part); // nobody gets up there
            hub.gameObject.AddComponent<Turning>().Configure(Vector3.forward, n.speed, hung.ToArray());
            var iron = RecorderSetup.Source("Iron on iron", place, 9f, 120f, 0.7f);
            iron.transform.position = hub.position;
            iron.clip = RecorderSetup.Sound("Doors/Wheel");
            iron.loop = iron.playOnAwake = true;
        }

        /// <summary>From here to there, with a gap where somebody has been through before.</summary>
        internal static void Fence(Vector3 from, Vector3 to, int gap)
        {
            const float piece = 4f;
            Vector3 way = to - from;
            way.y = 0f;
            int count = Mathf.Max(1, Mathf.FloorToInt(way.magnitude / piece));
            var fence = GreyboxStreetBuilder.Group("Fence", all);
            for (int i = 0; i < count; i++)
            {
                if (i == gap) continue;
                Vector3 at = from + way.normalized * ((i + 0.5f) * piece);
                at.y = Land.Drawn(at.x, at.z);
                PellLakeArt.Place("WireFence", fence, at, Mathf.Atan2(-way.z, way.x) * Mathf.Rad2Deg);
            }
            Asleep(fence.gameObject, SeesSmall);
        }

        // ---- the corn nobody has cut ----

        /// <summary>Rows of corn over the whole field, but for a path from the lane and an open place in the middle of it.</summary>
        static void Corn()
        {
            const float patch = 4f, detailedTo = 32f;
            const int across = 4, deep = 4; // patches in one piece
            int columns = Mathf.FloorToInt(Land.Corn.width / patch), rows = Mathf.FloorToInt(Land.Corn.height / patch);
            var heart = new Vector2Int(columns / 2, rows / 2);
            var pieces = new Dictionary<Vector2Int, Transform>();
            for (int i = 0; i < columns; i++)
                for (int k = 0; k < rows; k++)
                {
                    bool open = (new Vector2Int(i, k) - heart).sqrMagnitude <= 2;
                    bool path = i > heart.x && k == heart.y + Mathf.RoundToInt(Mathf.Sin((i - heart.x) * 1.1f) * 1.3f) || i > heart.x && k == heart.y + Mathf.RoundToInt(Mathf.Sin((i - heart.x - 1) * 1.1f) * 1.3f);
                    if (open || path) continue;
                    var key = new Vector2Int(i / across, k / deep);
                    if (!pieces.TryGetValue(key, out Transform piece)) pieces[key] = piece = GreyboxStreetBuilder.Group("Corn", all);
                    Vector3 at = Ground(Land.Corn.xMin + (i + 0.5f) * patch, Land.Corn.yMin + (k + 0.5f) * patch);
                    var stand = GreyboxStreetBuilder.Group("Stand of corn", piece);
                    stand.position = at;
                    int mixed = i * 73 + k * 151;
                    float yaw = mixed % 2 == 0 ? 0f : 180f;
                    var near = PellLakeArt.Place("Corn" + (1 + mixed % 3), stand, at, yaw);
                    var far = PellLakeArt.Place("CornFar", stand, at, yaw);
                    foreach (var solid in stand.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(solid);
                    foreach (var part in far.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
                    var levels = stand.gameObject.AddComponent<LODGroup>();
                    levels.SetLODs(new[] { new LOD(0.2f, near.GetComponentsInChildren<Renderer>()), new LOD(0.001f, far.GetComponentsInChildren<Renderer>()) });
                    levels.RecalculateBounds();
                    // The change comes at the same distance whatever the settings and the lens say: height / (2 d tan(fov / 2)) * bias.
                    float seen = levels.size / (2f * detailedTo * Mathf.Tan(25f * Mathf.Deg2Rad)) * Mathf.Max(1f, QualitySettings.lodBias);
                    levels.SetLODs(new[] { new LOD(Mathf.Min(0.95f, seen), near.GetComponentsInChildren<Renderer>()), new LOD(0.001f, far.GetComponentsInChildren<Renderer>()) });
                }
            foreach (Transform piece in pieces.Values) Asleep(piece.gameObject, 240f);
            Vector3 middle = Ground(Land.Corn.xMin + (heart.x + 0.5f) * patch, Land.Corn.yMin + (heart.y + 0.5f) * patch);
            Stand("Scarecrow", "The one in the corn", middle, 100f, Surface.Wood, SeesSmall); // it looks at whoever comes up the path
        }

        // ---- the camp ----

        static void Camp()
        {
            var yard = GreyboxStreetBuilder.Group("Round the fire", all);
            Vector3 fire = Ground(27f, 407f);
            Thing("FireRing", yard, fire, 0f, 1.6f);
            for (int i = 0; i < 4; i++)
            {
                float angle = 40f + i * 84f;
                Vector3 at = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 2.6f;
                Thing("Bench", yard, Ground(fire.x + at.x, fire.z + at.z), angle + 180f);
            }
            Thing("PicnicTable", yard, Ground(36f, 416f), 64f);
            Thing("PicnicTable", yard, Ground(1.5f, 413f), 96f);
            Thing("Lifebuoy", yard, Ground(20.6f, 403.2f) + Vector3.up * 0.1f, 120f);
            Asleep(yard.gameObject, SeesSmall);
        }

        internal static Vector3 Ground(float x, float z) => new Vector3(x, Land.Drawn(x, z), z);

        // ---- where the map ends ----

        /// <summary>The Water Authority has closed the county road at both ends, and there is a fence along the gorge.</summary>
        static void Closed()
        {
            foreach (float side in new[] { -1f, 1f })
                foreach (float across in new[] { -2.05f, 2.05f })
                {
                    var county = Land.Roads.First(r => r.Name == "County road");
                    var (at, along) = CountrySetup.On(county, side < 0f ? 13f : county.Length - 13f);
                    Vector3 beside = new Vector3(along.z, 0f, -along.x);
                    Stand("Barrier", "Closed road", at + beside * across + Vector3.up * 0.05f, Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg + (side < 0f ? 0f : 180f), Surface.Road, SeesSmall);
                }
            Fence(Ground(Land.DamX + 7f, Land.DamSouth - 7f), Ground(Land.DamX + 71f, Land.DamSouth - 7f), 99);
            Fence(Ground(Land.DamX + 71f, Land.DamNorth + 7f), Ground(Land.DamX + 7f, Land.DamNorth + 7f), 99);
        }

        // ---- things to find ----

        /// <summary>Weapons, rounds and bandages, where the notes of the buildings say so.</summary>
        public static void Leave(Wounds hers)
        {
            Physics.SyncTransforms();
            foreach (var (place, inside, note) in found)
            {
                Vector3 above = In(place, note) + Vector3.up * 0.28f;
                float yaw = place.eulerAngles.y - note.turn;
                switch (note.name)
                {
                    case "Bandage": WeaponSetup.Tape(inside, hers, above); break;
                    case "Shells": WeaponSetup.Box(inside, Weapon.Kind.Shotgun, 6, above, yaw); break;
                    case "Cartridges": WeaponSetup.Box(inside, Weapon.Kind.Pistol, 10, above, yaw); break;
                    case "Hammer": WeaponSetup.Lying(inside, Weapon.Kind.Hatchet, 0, above, yaw); break;
                    default:
                        var kind = (Weapon.Kind)Enum.Parse(typeof(Weapon.Kind), note.name);
                        WeaponSetup.Lying(inside, kind, kind == Weapon.Kind.Pistol ? 5 : kind == Weapon.Kind.Shotgun ? 2 : 0, above, yaw);
                        break;
                }
                float lies = inside.GetChild(inside.childCount - 1).position.y;
                if (Mathf.Abs(lies - above.y + 0.28f) > 0.25f) Debug.LogWarning($"[Drawdown] {note.name} in {place.name} was meant to lie at {above.y - 0.28f:F2} and lies at {lies:F2}");
            }
            foreach (Transform inside in found.Select(f => f.inside).Distinct()) // where there was nothing else inside
                if (!pieces.Any(p => p.thing == inside.gameObject)) Asleep(inside.gameObject, SeesInside);
        }

        static void Sounds()
        {
            var racket = GreyboxStreetBuilder.Group("Doors and glass", all).gameObject.AddComponent<Racket>();
            string[] Takes(string name, int count) => Enumerable.Range(1, count).Select(i => "Doors/" + name + i).ToArray();
            RecorderSetup.Wire(racket, ("cues", new Object[]
            {
                RecorderSetup.Cue("DoorCreak", "A DOOR", 9f, Takes("Creak", 3)), RecorderSetup.Cue("DoorShut", "A DOOR", 9f, Takes("Shut", 3)), RecorderSetup.Cue("DoorSlam", "A DOOR SLAMS", 24f, Takes("Slam", 3)),
                RecorderSetup.Cue("DoorRattle", "A LOCKED DOOR", 6f, Takes("Rattle", 2)), RecorderSetup.Cue("DoorThump", "SOMETHING AT THE DOOR", 22f, Takes("Thump", 3)), RecorderSetup.Cue("DoorGives", "A DOOR BREAKS", 44f, Takes("Gives", 2)),
                RecorderSetup.Cue("GlassTap", "GLASS", 8f, Takes("Tap", 2)), RecorderSetup.Cue("GlassBreaks", "BREAKING GLASS", 34f, Takes("Glass", 3))
            }), ("speakers", Enumerable.Range(1, 5).Select(i => (Object)RecorderSetup.Source("Speaker " + i, racket.transform, 3f, 60f, 1f)).ToArray()));
        }
    }
}
