using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// A buck and two does, two foxes, and crows. Their bodies are made by animals.py in ArtSource/Blender from free models,
    /// their voices by animal_sounds.py in ArtSource/Sound.
    /// </summary>
    static class AnimalSetup
    {
        const string Folder = "Assets/_Project/Art/Animals";
        const int CrowsInAFlock = 7;
        const float Edge = 0.5f;
        const float BuckSize = 0.76f, DoeSize = 0.69f;

        static readonly string[] Known = { "DogBark", "Boards", "CrowCall", "FoxCall", "DeerSnort" };

        public static void Add(Transform parent, GameObject wren)
        {
            var snort = RecorderSetup.Cue("DeerSnort", "A DEER, STARTLED", 40f, "Monsters/Snort1", "Monsters/Snort2");
            var scream = RecorderSetup.Cue("FoxCall", "A FOX, CALLING", 70f, "Animals/FoxScream");
            var yelp = RecorderSetup.Cue("FoxYelp", "A FOX, STARTLED", 25f, "Animals/FoxYelp");
            var caw = RecorderSetup.Cue("CrowCall", "CROWS", 45f, Enumerable.Range(1, 6).Select(i => "Animals/Crow" + i).ToArray());
            SoundCue[] knows = Known.Select(n => AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/" + n + ".asset")).ToArray();

            var it = new GameObject("Wildlife");
            it.transform.SetParent(parent, false);
            var keeper = it.AddComponent<Wildlife>();

            var coat = new Color(1.12f, 1.05f, 0.96f);
            var deerWears = new Dictionary<string, Material>
            {
                ["Deer_Body"] = Painted("Deer_Body", 0.12f, coat), ["Deer_Head"] = Painted("Deer_Head", 0.16f, coat), ["Deer_Antlers"] = Painted("Deer_Antlers", 0.3f, Color.white),
                ["Deer_Eyes"] = MonsterSetup.Eyes("Deer_Eyes", 0.05f, Folder)
            };
            // The doe came without her moves: she has the same bones as the buck.
            var deerMoves = Moves("Deer", Folder + "/Buck.fbx", "Graze");
            var deer = new[] { ("Buck", BuckSize), ("Doe", DoeSize), ("Doe", DoeSize * 0.94f) }.Select((d, i) =>
                Deer(it.transform, d.Item1, i == 0 ? "A buck" : "A doe " + i, d.Item2, deerWears, deerMoves, wren, knows, snort)).ToArray();

            var foxWears = new Dictionary<string, Material> { ["Fox"] = Painted("Fox", 0.14f, new Color(0.96f, 0.97f, 1f)), ["Fox_Eyes"] = MonsterSetup.Eyes("Fox_Eyes", 0.05f, Folder) };
            var foxMoves = Moves("Fox", Folder + "/Fox.fbx", "Sniff");
            var foxes = new[] { 1f, 0.93f }.Select((size, i) => Fox(it.transform, "A fox " + (i + 1), size, foxWears, foxMoves, wren, knows, yelp, scream)).ToArray();

            var flock = Flock(it.transform, wren, knows, caw);
            RecorderSetup.Wire(keeper, ("deer", deer), ("foxes", foxes), ("crows", new[] { flock }), ("wren", wren.transform), ("eyes", Camera.main.transform));
        }

        public static void Connect() => RecorderSetup.Wire(Object.FindFirstObjectByType<Wildlife>(), ("crossing", Object.FindFirstObjectByType<Crossing>()));

        static Material Painted(string name, float smoothness, Color tint)
        {
            var coat = MonsterSetup.Painted(name, smoothness, tint, Folder);
            coat.SetFloat("_Rim", Edge); // against dark trees a brown animal would be nothing but another shadow
            return coat;
        }

        /// <summary>Its animator, once its model is there to take the moves from.</summary>
        static Func<AnimatorController> Moves(string name, string path, string eats)
        {
            AnimatorController made = null;
            return () =>
            {
                if (made != null) return made;
                made = MonsterSetup.ControllerAt(Folder + "/" + name + ".controller", ("Mood", AnimatorControllerParameterType.Int), ("Stride", AnimatorControllerParameterType.Float));
                MonsterSetup.Mooded(made, path, eats, 0.6f, null, Animal.Mood.Feeding);
                MonsterSetup.Mooded(made, path, "Walk", 0.4f, "Stride", Animal.Mood.Strolling);
                MonsterSetup.Mooded(made, path, name == "Fox" ? "Idle" : "Look", 0.3f, null, Animal.Mood.Listening);
                MonsterSetup.Mooded(made, path, "Run", 0.14f, "Stride", Animal.Mood.Fleeing);
                MonsterSetup.Mooded(made, path, "Die", 0.1f, null, Animal.Mood.Dead);
                return made;
            };
        }

        static Animal Mind(Transform parent, string name, Animal.Kind kind, float size, GameObject wren, SoundCue[] knows)
        {
            var it = new GameObject(name);
            it.transform.SetParent(parent, false);
            var mind = it.AddComponent<Animal>();
            mind.Configure(kind, wren.transform, knows, size);
            return mind;
        }

        static GameObject Body(Animal mind, string model, float size, Dictionary<string, Material> wears, params string[] looping)
        {
            var body = MonsterSetup.Animal(Folder + "/" + model + ".fbx", mind.transform, wears, looping);
            body.transform.localScale *= size;
            body.GetComponentInChildren<SkinnedMeshRenderer>().updateWhenOffscreen = false;
            return body;
        }

        static Animal Deer(Transform parent, string model, string name, float size, Dictionary<string, Material> wears, Func<AnimatorController> moves, GameObject wren, SoundCue[] knows, SoundCue snort)
        {
            var mind = Mind(parent, name, Drawdown.Animal.Kind.Deer, size, wren, knows);
            var body = Body(mind, model, size, wears, "Idle", "Look", "Graze", "Walk", "Run");
            body.GetComponent<Animator>().runtimeAnimatorController = moves();
            Transform Bone(string bone) => LamplighterSetup.Bone(body, bone);
            var voice = RecorderSetup.Source("Voice", Bone("Head"), 4f, 60f, 0.8f);
            var hooves = RecorderSetup.Source("Hooves", mind.transform, 4f, 55f, 0f);
            hooves.clip = RecorderSetup.Sound("Monsters/Gallop");
            hooves.loop = hooves.playOnAwake = true;
            Dress(mind, body, voice, hooves, "Deer_Eyes", 1.35f, ("alarm", snort), ("falls", RecorderSetup.Sound("Fighting/BodyFall1")), ("head", Bone("Head")),
                ("neck", new[] { Bone("Backbone.002") }), ("ears", new[] { Bone("Head_L.001"), Bone("Head_R.001") }));
            Measure(mind, body, Bone("Frontleg_L"), Bone("Backleg_R"));

            var shape = new MonsterSetup.Shape(body.GetComponentInChildren<SkinnedMeshRenderer>());
            shape.Part("Trunk", Bone("Backbone"), Bone("Hip"), Bone("Backbone.002"), "Backbone", "Hip", "Backbone.001");
            shape.Part("Neck", Bone("Backbone.002"), Bone("Backbone.002"), Bone("Head"), "Backbone.002");
            shape.Part("Head", Bone("Head"), Bone("Head"), null, "Head");
            foreach (string leg in new[] { "Frontleg_L", "Frontleg_R", "Backleg_L", "Backleg_R" })
                shape.Part(leg, Bone(leg), Bone(leg), Bone(leg + ".002"), leg, leg + ".001");
            OnlyForShots(mind);
            return mind;
        }

        static Animal Fox(Transform parent, string name, float size, Dictionary<string, Material> wears, Func<AnimatorController> moves, GameObject wren, SoundCue[] knows, SoundCue yelp, SoundCue scream)
        {
            var mind = Mind(parent, name, Drawdown.Animal.Kind.Fox, size, wren, knows);
            var body = Body(mind, "Fox", size, wears, "Idle", "Sniff", "Walk", "Run");
            body.GetComponent<Animator>().runtimeAnimatorController = moves();
            Transform Bone(string bone) => LamplighterSetup.Bone(body, bone);
            Dress(mind, body, RecorderSetup.Source("Voice", Bone("Head"), 5f, 120f, 0.9f), null, "Fox_Eyes", 1f, ("alarm", yelp), ("call", scream), ("falls", RecorderSetup.Sound("Fighting/BodyFall2")), ("head", Bone("Head")),
                ("neck", new[] { Bone("Neck1"), Bone("Neck2"), Bone("Neck3") }));
            Measure(mind, body, Bone("FrontUpperLeg.L"), Bone("BackUpperLeg.R"));
            // Small as it is, it is one thing to aim at, and one for its head.
            LamplighterSetup.Between("Trunk", Bone("Torso2"), Bone("Back").position, Bone("Neck2").position, 0.13f);
            LamplighterSetup.Between("Legs", mind.transform, mind.transform.position + new Vector3(0f, 0.12f, -0.18f), mind.transform.position + new Vector3(0f, 0.12f, 0.2f), 0.1f);
            OnlyForShots(mind);
            return mind;
        }

        /// <summary>How far apart its feet are, so that it can stand on a hill.</summary>
        static void Measure(Animal mind, GameObject body, Transform front, Transform hind)
        {
            Vector3 a = mind.transform.InverseTransformPoint(front.position), b = mind.transform.InverseTransformPoint(hind.position);
            var values = new SerializedObject(body.GetComponent<AnimalBody>());
            values.FindProperty("half").floatValue = Mathf.Abs(a.z - b.z) * 0.5f;
            values.FindProperty("side").floatValue = Mathf.Abs(a.x - b.x) * 0.5f;
            values.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Dress(Animal mind, GameObject body, AudioSource voice, AudioSource hooves, string eyes, float pitch, params (string, object)[] more)
        {
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            var it = body.AddComponent<AnimalBody>();
            RecorderSetup.Wire(it, ("mind", mind), ("skin", skin), ("voice", voice));
            if (hooves != null) RecorderSetup.Wire(it, ("hooves", hooves));
            foreach (var one in more) RecorderSetup.Wire(it, one);
            var values = new SerializedObject(it);
            values.FindProperty("eyes").intValue = Array.FindIndex(skin.sharedMaterials, m => m != null && m.name == eyes);
            values.FindProperty("pitch").floatValue = pitch;
            values.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Nobody stumbles over a fox, and a deer goes where it wants to.</summary>
        static void OnlyForShots(Animal mind)
        {
            foreach (var part in mind.GetComponentsInChildren<Collider>(true)) part.isTrigger = true;
        }

        static Crows Flock(Transform parent, GameObject wren, SoundCue[] knows, SoundCue caw)
        {
            string path = Folder + "/Crow.fbx";
            if (AssetImporter.GetAtPath(path) is ModelImporter importer && importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.SaveAndReimport();
            }
            var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name);
            if (meshes.Count == 0) throw new FileNotFoundException("Run ArtSource/Blender/animals.py first", path);
            var feathers = PellLakeArt.MaterialAt(Folder + "/Crow.mat", Shader.Find("Drawdown/WireBirds"));
            feathers.enableInstancing = true;
            feathers.SetFloat("_World", (float)Town.PellLake);
            feathers.SetFloat("_Brush", 0.45f);
            feathers.SetFloat("_BrushScale", 0.42f);
            EditorUtility.SetDirty(feathers);

            var it = new GameObject("Crows");
            it.transform.SetParent(parent, false);
            var flock = it.AddComponent<Crows>();
            flock.Configure(CrowsInAFlock, wren.transform, knows);
            foreach (var bird in it.GetComponentsInChildren<MeshRenderer>()) bird.sharedMaterial = feathers;
            foreach (var bird in it.GetComponentsInChildren<MeshFilter>()) bird.sharedMesh = meshes["CrowStands"];
            RecorderSetup.Wire(flock, ("stands", meshes["CrowStands"]), ("flies", meshes["CrowFlies"]), ("caw", caw), ("voice", RecorderSetup.Source("Voices", it.transform, 5f, 90f, 0.9f)),
                ("alarm", RecorderSetup.Sound("Animals/CrowsAlarm")), ("wings", RecorderSetup.Sound("Animals/CrowsRise")));
            return flock;
        }
    }
}
