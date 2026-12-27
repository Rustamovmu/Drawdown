using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>Puts the Echo into today's streets, and Wren's own voice beside it. Its casts are made by ArtSource/Blender/echo.py, its voices by ArtSource/Sound/echo_sounds.py.</summary>
    static class EchoSetup
    {
        const string Folder = "Assets/_Project/Art/Monsters", Recordings = "Assets/_Project/Audio/Recordings/";

        public static void Add(Transform parent, GameObject wren)
        {
            var it = new GameObject("The Echo");
            it.transform.SetParent(parent, false);
            it.transform.position = wren.transform.position + Vector3.forward * 20f; // it is never there before it has called
            var mind = it.AddComponent<Echo>();
            it.AddComponent<InTheRoad>().Configure(70f, 0.4f, 60f);

            AudioSource At(string name, float up, float nearest, float furthest, float volume, string loops = null)
            {
                var source = RecorderSetup.Source(name, it.transform, nearest, furthest, volume);
                source.transform.localPosition = Vector3.up * up;
                if (loops == null) return source;
                source.clip = RecorderSetup.Sound("Echo/" + loops);
                source.loop = true;
                return source;
            }
            var voice = At("Voice", 1.55f, 7f, 80f, 1f);
            var breaking = At("Breaking", 1.2f, 7f, 90f, 1f);
            var murmur = At("Murmur", 1.55f, 2f, 24f, 0f, "Backwards");
            var grind = At("Plaster", 0.7f, 1.6f, 22f, 0f, "Grinds");

            var hollow = PellLakeArt.MaterialAt(Folder + "/Echo_Hollow.mat", Shader.Find("Drawdown/Lifelike"));
            hollow.SetColor("_Tint", new Color(0.012f, 0.011f, 0.010f));
            hollow.SetFloat("_Smoothness", 0.02f);
            MonsterSetup.Finish(hollow, false);
            var casts = new[] { Cast("EchoMan", "M", mind, voice, hollow, it.transform), Cast("EchoWoman", "F", mind, voice, hollow, it.transform) };

            var powder = WeaponSetup.Puff("Plaster", 0, new Color(0.62f, 0.60f, 0.56f, 0.42f), false);
            powder.SetFloat("_World", (float)Town.PellLake);
            RecorderSetup.Wire(it.AddComponent<EchoPresence>(), ("mind", mind), ("casts", casts), ("voice", voice), ("murmur", murmur), ("grind", grind), ("breaking", breaking),
                ("takes", RecorderSetup.Sound("Echo/Takes")), ("everybody", RecorderSetup.Sound("Echo/All")), ("breaks", new[] { RecorderSetup.Sound("Echo/Breaks1"), RecorderSetup.Sound("Echo/Breaks2") }),
                ("dust", WeaponSetup.Particles(it, "Dust", powder, 0.03f, 2.4f, 3.4f, 0.8f)));

            var guises = new[]
            {
                Voice("ODELL?", RecorderSetup.Cue("OdellCalls", "ODELL, CALLING", 48f, "Echo/Man1", "Echo/Man2"), RecorderSetup.Cue("OdellGoes", "ODELL, GOING", 40f, "Echo/ManGoes")),
                Voice("ADA?", RecorderSetup.Cue("AdaCalls", "ADA, CALLING", 48f, "Echo/Woman1", "Echo/Woman2"), RecorderSetup.Cue("AdaGoes", "ADA, GOING", 40f, "Echo/WomanGoes"))
            };
            var deaf = new[] { "DogBark", "DrownedStep", "GiantStep", "LamplighterStep" }.Select(n => AssetDatabase.LoadAssetAtPath<SoundCue>(Recordings + n + ".asset")).ToArray();
            mind.Configure(wren.transform, Camera.main.transform, guises, RecorderSetup.Cue("EchoBreaks", "PLASTER, BREAKING", 45f, "Echo/Breaks1", "Echo/Breaks2"), deaf, null, null);
            RecorderSetup.Wire(mind, ("voice", wren.AddComponent<Voice>()));
            EditorUtility.SetDirty(mind);
            parent.GetComponent<BelongsTo>().minds = new Behaviour[] { mind };

            var wake = new SerializedObject(Object.FindFirstObjectByType<WakeOnTheShore>());
            var others = wake.FindProperty("others");
            others.InsertArrayElementAtIndex(others.arraySize);
            others.GetArrayElementAtIndex(others.arraySize - 1).objectReferenceValue = mind;
            wake.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Once there is another town, and somebody who decides when it may come.</summary>
        public static void Connect() => RecorderSetup.Wire(Object.FindFirstObjectByType<Echo>(), ("director", Object.FindFirstObjectByType<Director>()), ("crossing", Object.FindFirstObjectByType<Crossing>()));

        static Echo.Guise Voice(string who, SoundCue call, SoundCue goes) => new Echo.Guise { who = who, call = call, goes = goes };

        static EchoBody Cast(string name, string set, Echo mind, AudioSource voice, Material hollow, Transform parent)
        {
            var plaster = new Color(0.92f, 0.90f, 0.86f);
            var wears = new Dictionary<string, Material> { [name + "_Body"] = MonsterSetup.Painted(name + "_Body", 0.16f, plaster), [name + "_Head"] = MonsterSetup.Painted(name + "_Head", 0.18f, plaster), ["Echo_Hollow"] = hollow };
            string path = Folder + "/" + name + ".fbx";
            var importer = FolkArt.Skeleton(path);
            importer.importAnimation = false;
            importer.importBlendShapes = true;
            importer.isReadable = true; // it breaks into pieces
            MonsterSetup.Dress(importer, wears);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = Backwards(name, set);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            Transform Bone(string bone) => LamplighterSetup.Bone(model, "Bip01 " + bone);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var body = model.AddComponent<EchoBody>();
            RecorderSetup.Wire(body, ("mind", mind), ("voice", voice), ("skin", skin), ("turning", new[] { Bone("Spine2"), Bone("Neck"), Bone("Head") }), ("back", new[] { Bone("Spine"), Bone("Spine1"), Bone("Spine2"), Bone("Neck") }));
            var shape = new SerializedObject(body);
            shape.FindProperty("mouth").intValue = skin.sharedMesh.GetBlendShapeIndex("Mouth");
            shape.ApplyModifiedPropertiesWithoutUndo();
            LamplighterSetup.Between("Trunk", Bone("Spine1"), Bone("Spine").position, Bone("Head").position + Vector3.up * 0.12f, 0.22f);
            LamplighterSetup.Between("Legs", model.transform, model.transform.position + Vector3.up * 0.1f, Bone("Spine").position, 0.21f);
            model.SetActive(false);
            return body;
        }

        /// <summary>The moves of the townspeople. Its mind says where in the step it is, and runs that backwards.</summary>
        static AnimatorController Backwards(string name, string set)
        {
            var controller = MonsterSetup.Controller(name, ("Stride", AnimatorControllerParameterType.Float), ("Gait", AnimatorControllerParameterType.Float));
            var going = controller.CreateBlendTreeInController("Going", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Gait";
            tree.useAutomaticThresholds = false;
            tree.children = new[] { ("Idle", -1f), ("Walk", 0f), ("Run", 1f) }.Select(m => new ChildMotion { motion = FolkArt.Move(set, m.Item1), threshold = m.Item2, timeScale = 1f }).ToArray();
            MonsterSetup.AtTheTimeOf(going, "Stride");
            controller.layers[0].stateMachine.defaultState = going;
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---- the player's own voice ----

        /// <summary>The page that asks, over everything but the list to choose from, and the sign that is there as long as somebody listens.</summary>
        public static VoicePage Ask(Transform screen, Menu menu)
        {
            var voice = Object.FindFirstObjectByType<Voice>();
            var page = ChapterSetup.Dark(screen, "Your voice", 0.992f);
            page.transform.SetSiblingIndex(menu.transform.GetSiblingIndex());
            HandLettering Line(string words, float y, float tall, Color colour)
            {
                var line = RecorderSetup.Lettering("Line", page.transform, new Vector2(720f, y), new Vector2(1300f, tall), colour, 0f, 1f);
                line.Words = words;
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                return line;
            }
            Line("YOUR VOICE", 318f, 44f, RecorderSetup.Bone);
            for (int i = 0; i < VoicePage.Lines.Length; i++) Line(VoicePage.Lines[i], 232f - i * 38f, 19f, i < 3 ? RecorderSetup.Bone : RecorderSetup.Mustard);
            var state = Line("", -112f, 17f, RecorderSetup.Bone);

            var corner = ChapterSetup.Corner(screen, "Somebody listens", Vector2.one, new Vector2(-124f, -196f), new Vector2(156f, 48f));
            var drawn = corner.gameObject.AddComponent<VoiceDrawn>();
            drawn.color = RecorderSetup.Bone;
            drawn.raycastTarget = false;
            RecorderSetup.Wire(drawn, ("voice", voice));
            RecorderSetup.Lettering("You", corner, new Vector2(0f, -40f), new Vector2(156f, 17f), RecorderSetup.Mustard, 0.5f, 1.5f).Words = "YOU";

            var it = menu.gameObject.AddComponent<VoicePage>();
            RecorderSetup.Wire(it, ("voice", voice), ("menu", menu), ("page", page), ("sign", ChapterSetup.Faded(corner)), ("state", state));
            return it;
        }
    }
}
