using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// The second chapter in the street: the garage with everything Gus has collected, Mr. Crewe outside the Water Authority, the siren at the pump station, and the gate book in the back room.
    /// Places in a building are measured on the Blender model: x along the front, y negative towards the front, z up.
    /// </summary>
    static class EveningSetup
    {
        const string Art = "Assets/_Project/Art/Story";
        const float GarageX = -9.8f, GarageZ = 18.9f, Floor = 0.06f, Desk = 0.775f, OfficeFloor = 0.55f;
        const float BoardLeft = -1.55f, BoardFoot = 0.98f, BoardWide = 2.7f, BackWall = 2.993f;
        static readonly Vector2 Machine = new Vector2(0.92f, 2.44f), Book = new Vector2(6.47f, 6.62f), Doorway = new Vector2(8.06f, 0.42f);

        static float Level => GreyboxStreetBuilder.GroundY(GarageZ) + 0.16f;

        // ---- the garage ----

        /// <summary>On the lawn between Ada's house and the Tamuras', level with the pavement.</summary>
        public static void Garage(Transform plots, Material grass)
        {
            GreyboxStreetBuilder.Box("Garage plot", plots, new Vector3(GarageX - 0.1f, Level - 0.62f, GarageZ), new Vector3(6.7f, 1.2f, 6.4f), grass, Surface.Grass);
        }

        public static void Stand() => PlacesSetup.Stand("Garage", "The garage", new Vector3(GarageX, Level, GarageZ), 90f, Surface.Road);

        static Transform TheGarage => GameObject.Find("The garage").transform;
        static Transform Office => GameObject.Find("Places").transform.Find("Water Authority");

        static Vector3 In(Transform place, float x, float y, float z) => place.TransformPoint(new Vector3(-x, z, -y));

        /// <summary>Somewhere in the garage, looking so many degrees to the left of the street.</summary>
        internal static (Vector3 at, float yaw) InTheGarage(float x, float y, float yaw) => (In(TheGarage, x, y, Floor), TheGarage.eulerAngles.y + yaw);

        // ---- what can be heard ----

        public static void Cues()
        {
            RecorderSetup.MadeIn(Town.LowTown, RecorderSetup.Cue("Crewe", "MR. CREWE", 26f, "Story/Crewe1", "Story/Crewe2", "Story/Crewe3")); // wherever he comes from, it is not from here
            RecorderSetup.MadeIn(Town.PellLake, RecorderSetup.Cue("DamSiren", "DAM SIREN", 150f, "Story/DamSiren"));
        }

        static SoundCue Cue(string name) => AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/" + name + ".asset");

        // ---- everything else ----

        public static SecondEvening Add(Transform root, Transform screen, GameObject wren, Townsperson[] people, CanvasGroup nothing)
        {
            Transform garage = TheGarage, office = Office, parent = GreyboxStreetBuilder.Group("The second evening", root);
            Townsperson gus = people.Single(p => p.name == "Gus"), mina = people.Single(p => p.name == "Mina"), crewe = people.Single(p => p.name == "Crewe");
            Transform inTheGarage = garage.Find("Inside"), inTheOffice = office.Find("Inside");

            // The machine from Odell's cellar.
            var machine = Model("TapeMachine", inTheGarage, In(garage, Machine.x, Machine.y, Floor + Desk), garage.rotation);
            machine.name = "Odell's old machine";
            PellLakeArt.Repaint(machine, Town.PellLake); // the ones she carries are there in both towns, this one is not
            var plays = machine.AddComponent<Usable>();
            var spools = new[] { Spool("SpoolFull", machine.transform, -0.115f), Spool("SpoolEmpty", machine.transform, 0.115f) };
            var box = Box(inTheGarage, In(garage, Machine.x + 0.42f, Machine.y - 0.02f, Floor + Desk), garage.rotation * Quaternion.Euler(0f, 14f, 0f));

            // The board.
            var board = new GameObject("The board", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            board.SetParent(inTheGarage, false);
            board.SetPositionAndRotation(In(garage, BoardLeft + BoardWide * 0.5f, BackWall, Floor + BoardFoot), garage.rotation);
            board.GetComponent<MeshRenderer>().sharedMaterial = Paper("Board");
            var clues = board.gameObject.AddComponent<ClueBoard>();
            clues.Configure(JsonUtility.FromJson<ClueBoard.Cards>(AssetDatabase.LoadAssetAtPath<TextAsset>(Art + "/Board.json").text).cards, BoardWide);
            var looks = GreyboxStreetBuilder.Group("Looking at the board", inTheGarage).gameObject.AddComponent<Usable>();
            looks.transform.position = In(garage, BoardLeft + 0.62f, BackWall - 0.1f, Floor + 0.9f);
            looks.Reach = 1.9f;
            var close = ChapterSetup.View(parent, "Close to the board", 55, 47f);
            close.transform.position = In(garage, BoardLeft + BoardWide * 0.5f, BackWall - 1.8f, Floor + BoardFoot + 0.69f);
            close.transform.rotation = garage.rotation * Quaternion.Euler(0f, 180f, 0f);
            close.Lens.NearClipPlane = 1.05f; // whoever stands in front of it is not in the picture

            // Mr. Crewe's place, and what stays of him.
            Vector3 his = crewe.transform.position;
            Transform wet = GreyboxStreetBuilder.Today("Where he has stood");
            wet.SetParent(parent);
            var puddle = Puddle("The puddle he stands in", wet, his, 20f);
            var talks = crewe.gameObject.AddComponent<Usable>();
            var gusTalks = gus.gameObject.AddComponent<Usable>();

            // The back room.
            var book = Model("Ledger", inTheOffice, In(office, Book.x, Book.y, OfficeFloor + Desk), office.rotation * Quaternion.Euler(0f, 9f, 0f));
            book.name = "The gate book";
            Pages(book.transform);
            Box(book.transform, In(office, Book.x + 0.48f, Book.y - 0.04f, OfficeFloor + Desk), office.rotation * Quaternion.Euler(0f, -11f, 0f));
            var reads = book.AddComponent<Usable>();
            var doorway = Place(parent, "In the doorway", In(office, Doorway.x, Doorway.y, OfficeFloor + 0.02f), office.rotation * Quaternion.Euler(0f, 180f, 0f));
            var beside = Place(parent, "Beside the desk", In(office, 5.05f, 6.1f, OfficeFloor + 0.02f), Quaternion.LookRotation(Vector3.ProjectOnPlane(doorway.position - In(office, 5.05f, 6.1f, 0f), Vector3.up)));
            var left = GreyboxStreetBuilder.Group("What he left", wet).gameObject;
            Puddle("A puddle", left.transform, doorway.position, 70f);
            Shoes(left.transform, doorway.position + Vector3.up * 0.004f, doorway.rotation);

            var glow = PellLakeArt.Paint("Glow", Town.PellLake);
            var dead = PellLakeArt.Paint("Dark", Town.PellLake);
            var power = Cut(parent, "The office's fuse", office.Find("Lamps"), office.GetComponentsInChildren<Renderer>(true), dead, glow);
            var street = GameObject.Find("Streetlamps").transform;
            var streets = Cut(parent, "The street's fuse", street, street.GetComponentsInChildren<Renderer>(true), dead, glow, PellLakeArt.Paint("OldGlow", Town.PellLake));

            var doors = office.GetComponentsInChildren<Door>(true);
            Door[] front = doors.Where(d => office.InverseTransformPoint(d.transform.position).z > 7f).ToArray();
            Door back = doors.OrderBy(d => Vector3.Distance(d.transform.position, doorway.position)).First();
            if (front.Length != 2) throw new System.InvalidOperationException(front.Length + " doors lead into the Water Authority");

            var him = RecorderSetup.Source("Where he stands", parent, 2.5f, 30f, 1f);
            var horn = Siren(parent);

            var evening = parent.gameObject.AddComponent<SecondEvening>();
            RecorderSetup.Wire(evening, ("gus", gus), ("mina", mina), ("crewe", crewe), ("gusTalks", gusTalks), ("creweTalks", talks), ("looksAtTheBoard", looks), ("book", reads), ("machine", plays), ("box", box),
                ("wren", wren.GetComponent<PlayerMotor>()), ("recorder", Object.FindFirstObjectByType<TapeRecorder>()), ("water", Cue("Crewe")), ("puddle", puddle), ("shoes", left), ("doors", front), ("backDoor", back), ("office", power),
                ("inTheDoorway", doorway), ("besideTheDesk", beside), ("behindHim", Cold(parent, "Behind him", 7f)), ("onHim", Cold(parent, "On his face", 3.4f)), ("him", him),
                ("steps", RecorderSetup.Sound("Story/WetSteps")), ("stands", RecorderSetup.Sound("Story/HeStandsThere")), ("nothing", nothing), ("siren", Cue("DamSiren")), ("pump", horn), ("clues", clues), ("atTheBoard", close),
                ("reel", Reel(parent, garage, gus, mina, spools, streets)));
            ChapterSetup.Paper(evening, "pages", Picture("GateBook"), new Vector2(1240f, 851f), "TAKE IT WITH YOU");
            ChapterSetup.Paper(evening, "photograph", Picture("Photograph"), new Vector2(806f, 580f), "");
            var calm = new SerializedObject(crewe);
            calm.FindProperty("calm").boolValue = true;
            calm.ApplyModifiedPropertiesWithoutUndo();
            return evening;
        }

        // ---- Nell ----

        static NellsReel Reel(Transform parent, Transform garage, Townsperson gus, Townsperson mina, Transform[] spools, PowerCut streets)
        {
            var root = GreyboxStreetBuilder.Group("Nell's tape", parent);
            var view = ChapterSetup.View(root, "While she reads", 60, 40f);
            view.gameObject.AddComponent<Drift>();
            var speaker = RecorderSetup.Source("Its loudspeaker", root, 3f, 60f, 1f);
            speaker.transform.position = spools[0].position;
            speaker.spatialBlend = 0.25f;
            var keys = RecorderSetup.Source("Its keys", root, 2f, 20f, 0.8f);
            keys.transform.position = spools[0].position;
            keys.spatialBlend = 0.4f;
            var street = RecorderSetup.Source("The lamps outside", root, 8f, 120f, 0.9f);
            street.transform.position = garage.position + new Vector3(3.8f, 4f, 3.1f);
            street.spatialBlend = 0.6f;

            Transform Stands(string who, float x, float y, float yaw)
            {
                var (at, turned) = InTheGarage(x, y, yaw);
                return Place(root, who, at, Quaternion.Euler(0f, turned, 0f));
            }
            Vector3 Here(float x, float y, float z) => new Vector3(-x, Floor + z, -y);
            var shots = new[]
            {
                new NellsReel.Shot { at = 0f, seconds = 30f, from = Here(1.42f, 1.72f, 1.34f), to = Here(0.70f, 1.66f, 1.20f), lookFrom = Here(0.90f, 2.46f, 0.90f), lookTo = Here(0.94f, 2.50f, 0.94f) },
                new NellsReel.Shot { at = 22f, seconds = 24f, from = Here(1.22f, 2.72f, 1.40f), to = Here(0.86f, 2.80f, 1.44f), lookFrom = Here(0.42f, 0.70f, 1.26f), lookTo = Here(0.40f, 0.40f, 1.28f) },
                new NellsReel.Shot { at = 35.4f, seconds = 14f, from = Here(0.42f, -0.95f, 1.46f), to = Here(0.48f, -1.12f, 1.48f), lookFrom = Here(1.02f, -2.7f, 1.46f), lookTo = Here(1.02f, -2.7f, 1.48f) },
                new NellsReel.Shot { at = 42.2f, seconds = 30f, from = Here(-1.35f, -1.75f, 1.78f), to = Here(-0.55f, -0.75f, 1.66f), lookFrom = Here(0.72f, 2.30f, 1.12f), lookTo = Here(0.80f, 2.40f, 1.08f) },
                new NellsReel.Shot { at = 57.3f, seconds = 40f, from = Here(9.6f, -12.4f, 1.9f), to = Here(8.2f, -11.4f, 2.0f), lookFrom = Here(-2.2f, -2.4f, 2.1f), lookTo = Here(-2.4f, -2.4f, 2.3f) }
            };

            var reel = root.gameObject.AddComponent<NellsReel>();
            RecorderSetup.Wire(reel, ("garage", garage), ("wrenStands", Stands("Wren stands here", 0.86f, 1.22f, 180f)), ("gusStands", Stands("Gus stands here", -0.12f, 1.28f, 146f)), ("minaStands", Stands("Mina stands here", 1.66f, 1.10f, 206f)),
                ("adaStands", Stands("Ada comes in here", 1.02f, -2.7f, 172f)), ("gus", gus), ("mina", mina), ("spools", spools), ("view", view), ("speaker", speaker), ("keys", keys), ("street", street),
                ("on", RecorderSetup.Sound("Story/ReelOn")), ("off", RecorderSetup.Sound("Story/ReelOff")), ("reel", RecorderSetup.Sound("Story/NellReel")), ("dip", RecorderSetup.Sound("Story/LampsDip")), ("lamps", streets));
            var data = new SerializedObject(reel);
            var list = data.FindProperty("shots");
            list.arraySize = shots.Length;
            for (int i = 0; i < shots.Length; i++)
            {
                var one = list.GetArrayElementAtIndex(i);
                one.FindPropertyRelative("at").floatValue = shots[i].at;
                one.FindPropertyRelative("seconds").floatValue = shots[i].seconds;
                foreach (var (field, value) in new[] { ("from", shots[i].from), ("to", shots[i].to), ("lookFrom", shots[i].lookFrom), ("lookTo", shots[i].lookTo) }) one.FindPropertyRelative(field).vector3Value = value;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return reel;
        }

        // ---- things ----

        static Transform Place(Transform parent, string name, Vector3 at, Quaternion turned)
        {
            var place = new GameObject(name).transform;
            place.SetParent(parent, false);
            place.SetPositionAndRotation(at, turned);
            return place;
        }

        static GameObject Model(string name, Transform parent, Vector3 at, Quaternion turned)
        {
            var it = PellLakeArt.Place(name, parent, at, 0f);
            it.transform.rotation = turned;
            foreach (var solid in it.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(solid);
            return it;
        }

        /// <summary>On its pin, on the sloping face of the machine.</summary>
        static Transform Spool(string name, Transform machine, float a)
        {
            const float up = 0.27f, above = 0.008f;
            float slope = Mathf.Atan2(0.11f, 0.40f);
            var it = Model(name, machine, Vector3.zero, Quaternion.identity).transform;
            it.localPosition = new Vector3(-a, 0.10f + up * Mathf.Sin(slope) + above * Mathf.Cos(slope), 0.20f - up * Mathf.Cos(slope) + above * Mathf.Sin(slope));
            it.localRotation = Quaternion.Euler(slope * Mathf.Rad2Deg, 0f, 0f);
            return it;
        }

        /// <summary>The box the tape came in, with what somebody wrote on it.</summary>
        static GameObject Box(Transform parent, Vector3 at, Quaternion turned)
        {
            var box = Model("ReelBox", parent, at, turned);
            var label = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(label.GetComponent<Collider>());
            label.name = "What stands on it";
            label.transform.SetParent(box.transform, false);
            label.transform.localPosition = new Vector3(0f, 0.0245f, 0f);
            label.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
            label.transform.localScale = new Vector3(0.17f, 0.17f, 1f);
            label.GetComponent<MeshRenderer>().sharedMaterial = Paper("ReelLabel");
            return box;
        }

        /// <summary>The two open pages lie on the book the way its paper bends.</summary>
        static void Pages(Transform book)
        {
            const float half = 0.285f, deep = 0.195f, above = 0.0016f;
            const int parts = 12;
            var places = new List<Vector3>();
            var picture = new List<Vector2>();
            var corners = new List<int>();
            for (int i = -parts; i <= parts; i++)
            {
                float x = half * i / parts, away = Mathf.Abs(x);
                float z = 0.012f + 0.030f * Mathf.Sin(Mathf.Min(1f, away / 0.075f) * Mathf.PI * 0.5f) - 0.012f * Mathf.Pow(away / half, 2f) + above;
                foreach (float y in new[] { -deep, deep })
                {
                    places.Add(new Vector3(-x, z, -y));
                    picture.Add(new Vector2((x + half) / (2f * half), (y + deep) / (2f * deep)));
                }
                if (i == parts) break;
                int k = places.Count - 2;
                corners.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
            }
            var mesh = new Mesh { name = "Pages" };
            mesh.SetVertices(places);
            mesh.SetUVs(0, picture);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            string path = Art + "/Pages.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var it = new GameObject("What is written in it", typeof(MeshFilter), typeof(MeshRenderer));
            it.transform.SetParent(book, false);
            it.GetComponent<MeshFilter>().sharedMesh = mesh;
            it.GetComponent<MeshRenderer>().sharedMaterial = Paper("GateBook");
        }

        static Material Paper(string name)
        {
            var paper = PellLakeArt.MaterialAt(Art + "/" + name + ".mat", Shader.Find("Drawdown/Lifelike"));
            paper.SetTexture("_BaseMap", Picture(name));
            paper.SetFloat("_Smoothness", 0.18f);
            paper.SetFloat("_World", (float)Town.PellLake);
            EditorUtility.SetDirty(paper);
            return paper;
        }

        static Texture2D Picture(string name)
        {
            string path = Art + "/" + name + ".jpg";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter how)) throw new FileNotFoundException("Run ArtSource/Materials/make_papers.py first", path);
            if (how.npotScale != TextureImporterNPOTScale.None || how.wrapMode != TextureWrapMode.Clamp)
            {
                how.npotScale = TextureImporterNPOTScale.None;
                how.wrapMode = TextureWrapMode.Clamp;
                how.anisoLevel = 4;
                how.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal static GameObject Puddle(string name, Transform parent, Vector3 at, float yaw)
        {
            var it = Model("Puddle", parent, at + Vector3.up * 0.012f, Quaternion.Euler(0f, yaw, 0f));
            it.name = name;
            if (Physics.Raycast(at + Vector3.up * 0.4f, Vector3.down, out RaycastHit floor, 1.2f, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore))
                it.transform.SetPositionAndRotation(floor.point + floor.normal * 0.012f, Quaternion.FromToRotation(Vector3.up, floor.normal) * Quaternion.Euler(0f, yaw, 0f));
            var wet = PellLakeArt.LoadOrCreate("Puddle", Shader.Find("Drawdown/Lifelike"));
            wet.SetColor("_Tint", new Color(0.030f, 0.032f, 0.030f));
            wet.SetFloat("_Smoothness", 0.97f);
            wet.SetFloat("_See", 1f);
            wet.SetFloat("_To", (float)BlendMode.OneMinusSrcAlpha);
            wet.SetFloat("_Writes", 0f);
            wet.SetFloat("_Sides", (float)CullMode.Back);
            wet.SetFloat("_World", (float)Town.PellLake);
            wet.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(wet);
            foreach (var part in it.GetComponentsInChildren<MeshRenderer>())
            {
                part.sharedMaterials = part.sharedMaterials.Select(_ => wet).ToArray();
                part.shadowCastingMode = ShadowCastingMode.Off;
            }
            return it;
        }

        static void Shoes(Transform parent, Vector3 at, Quaternion turned)
        {
            const string path = Art + "/Shoes.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path) ?? throw new FileNotFoundException("Run ArtSource/Blender/crewe_shoes.py first", path);
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.SaveAndReimport();
            }
            var it = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            it.name = "Clean shoes";
            it.transform.SetPositionAndRotation(at, turned);
            var leather = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/People/Folk/Crewe_body.mat");
            foreach (var part in it.GetComponentsInChildren<MeshRenderer>()) part.sharedMaterials = part.sharedMaterials.Select(_ => leather).ToArray();
        }

        static Light Cold(Transform parent, string name, float range)
        {
            var lamp = GreyboxStreetBuilder.PointLight(parent, name, parent.position, new Color(0.62f, 0.86f, 1f), 0f, range);
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        static PowerCut Cut(Transform parent, string name, Transform lamps, Renderer[] all, Material dead, params Material[] burning)
        {
            var cut = new GameObject(name).AddComponent<PowerCut>();
            cut.transform.SetParent(parent, false);
            RecorderSetup.Wire(cut, ("lamps", lamps.GetComponentsInChildren<Light>(true)), ("bulbs", all.Where(r => r.sharedMaterials.Any(burning.Contains)).ToArray()), ("burning", burning), ("dead", dead));
            return cut;
        }

        /// <summary>On the roof of the pump station, so that the whole valley can hear it.</summary>
        static Toll Siren(Transform parent)
        {
            var plot = Land.Plot.Named("Pump station");
            var horn = RecorderSetup.Source("The siren at the pump station", parent, 26f, 420f, 1f);
            horn.transform.position = new Vector3(plot.Centre.x, plot.Height + 5.5f, plot.Centre.y);
            horn.gameObject.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Mountains;
            var toll = horn.gameObject.AddComponent<Toll>();
            RecorderSetup.Wire(toll, ("bell", Cue("DamSiren")), ("source", horn));
            var data = new SerializedObject(toll);
            data.FindProperty("every").floatValue = 16f;
            data.ApplyModifiedPropertiesWithoutUndo();
            return toll;
        }
    }
}
