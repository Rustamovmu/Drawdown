using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace Drawdown.EditorTools
{
    /// <summary>Puts Bosun, Wren's recorder and the on-screen cassette into the street.</summary>
    public static class RecorderSetup
    {
        const string Audio = "Assets/_Project/Audio";
        const string Pictures = "Assets/_Project/Art/UI";
        const string ControllerPath = "Assets/_Project/Art/PellLake/Dog.controller";

        internal static readonly Color Bone = new Color32(0xE4, 0xDE, 0xCF, 0xFF);
        static readonly Color Ink = new Color32(0x2B, 0x33, 0x44, 0xFF);
        internal static readonly Color Mustard = new Color32(0xE0, 0xAE, 0x4C, 0xFF);
        static readonly Color Amber = new Color32(0xFF, 0xB4, 0x5C, 0xFF);

        // ---- the dog ----

        public static void AddBosun(Transform parent, float ground)
        {
            PellLakeArt.Place("BoatKennel", parent, new Vector3(8.52f, ground, 12.34f), -100f).name = "Bosun's boat";

            var bosun = new GameObject("Bosun");
            bosun.transform.SetParent(parent);
            bosun.transform.SetPositionAndRotation(new Vector3(7.45f, ground, 13.4f), Quaternion.Euler(0f, -115f, 0f));
            var body = PellLakeArt.PlaceAnimated("Dog", bosun.transform, "Idle", "Listen");
            var animator = body.TryGetComponent(out Animator existing) ? existing : body.AddComponent<Animator>();
            animator.runtimeAnimatorController = Moves();
            animator.applyRootMotion = false;

            var shape = bosun.AddComponent<CapsuleCollider>();
            shape.direction = 2;
            shape.center = new Vector3(0f, 0.45f, 0.08f);
            shape.radius = 0.2f;
            shape.height = 1.05f;

            Place3D(bosun.AddComponent<AudioSource>(), nearest: 5f, furthest: 70f);
            bosun.AddComponent<Dog>().Configure(MadeIn(Town.PellLake, Cue("DogBark", "DOG BARK", 30f, "Recordings/DogBark1", "Recordings/DogBark2", "Recordings/DogBark3")));
        }

        /// <summary>A sound that can be recorded: what Wren writes on the tape, how far it carries, and its takes.</summary>
        internal static SoundCue Cue(string name, string label, float carry, params string[] takes)
        {
            string path = Audio + "/Recordings/" + name + ".asset";
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(path);
            if (cue == null)
            {
                cue = ScriptableObject.CreateInstance<SoundCue>();
                AssetDatabase.CreateAsset(cue, path);
            }
            cue.label = label;
            cue.carry = carry;
            cue.clips = takes.Select(Sound).ToArray();
            EditorUtility.SetDirty(cue);
            return cue;
        }

        /// <summary>Played in the other town, where the street is thin, this sound opens the way to its own.</summary>
        internal static SoundCue MadeIn(Town town, SoundCue cue)
        {
            cue.town = town;
            EditorUtility.SetDirty(cue);
            return cue;
        }

        static AnimatorController Moves()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller != null) return controller;
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Bark", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Listening", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState("Idle");
            var bark = machine.AddState("Bark");
            var listen = machine.AddState("Listen");
            idle.motion = PellLakeArt.Clip("Dog", "Idle");
            bark.motion = PellLakeArt.Clip("Dog", "Bark");
            listen.motion = PellLakeArt.Clip("Dog", "Listen");
            machine.defaultState = idle;

            var toBark = machine.AddAnyStateTransition(bark);
            toBark.AddCondition(AnimatorConditionMode.If, 0f, "Bark");
            Blend(toBark, 0.03f);
            var done = bark.AddTransition(idle);
            done.hasExitTime = true;
            done.exitTime = 0.9f;
            done.hasFixedDuration = true;
            done.duration = 0.1f;
            foreach (var state in new[] { idle, bark })
            {
                var perk = state.AddTransition(listen);
                perk.AddCondition(AnimatorConditionMode.If, 0f, "Listening");
                Blend(perk, 0.2f);
            }
            var relax = listen.AddTransition(idle);
            relax.AddCondition(AnimatorConditionMode.IfNot, 0f, "Listening");
            Blend(relax, 0.2f);
            return controller;
        }

        static void Blend(AnimatorStateTransition transition, float seconds)
        {
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = seconds;
        }

        // ---- the recorder ----

        public static void AddRecorder(GameObject player)
        {
            var hand = new GameObject("Hand").transform;
            hand.SetParent(player.transform, false);

            var root = new GameObject("Cassette recorder");
            var recorder = root.AddComponent<TapeRecorder>();
            Model("TapeRecorder", root.transform, Vector3.zero);
            var reels = new[] { Model("TapeReel", root.transform, new Vector3(0.038f, 0.063f, -0.012f)), Model("TapeReel", root.transform, new Vector3(0.084f, 0.063f, -0.012f)) };

            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            lamp.name = "Record lamp";
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(0.004f, 0.058f, -0.018f);
            lamp.transform.localScale = Vector3.one * 0.016f;
            lamp.GetComponent<MeshRenderer>().sharedMaterial = PellLakeArt.Paint("Glow", Town.Both);
            lamp.SetActive(false);

            var speaker = Source("Speaker", root.transform, 3.5f, 45f, 1f);
            speaker.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 420f;
            speaker.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3300f;
            speaker.gameObject.AddComponent<AudioDistortionFilter>().distortionLevel = 0.18f;
            var hiss = Source("Hiss", root.transform, 3f, 14f, 0f);
            hiss.clip = Sound("SFX/TapeHiss");
            hiss.loop = true;
            var keys = Source("Keys", root.transform, 3.5f, 16f, 0.55f);

            Wire(root.AddComponent<RecorderView>(), ("speaker", speaker), ("hiss", hiss), ("keys", keys), ("lamp", lamp),
                ("keyDown", Sound("SFX/TapeKeyDown")), ("keyUp", Sound("SFX/TapeKeyUp")), ("reels", reels));

            var carrier = player.AddComponent<RecorderCarrier>();
            carrier.Configure(recorder, hand);
            carrier.Clatters(Cue("RecorderLanding", "CLATTER", 14f, "SFX/RecorderLand1", "SFX/RecorderLand2"), Source("Landing", root.transform, 4f, 40f, 0.8f));
            AddFootsteps(player);
            AddScreenTape(carrier);
        }

        static void AddFootsteps(GameObject player)
        {
            var takes = System.Enum.GetNames(typeof(Surface)).SelectMany(s => Enumerable.Range(1, Footsteps.TakesPerSurface).Select(i => "Steps/" + s + i));
            var shoes = Source("Shoes", player.transform, 5f, 30f, 0.85f);
            player.AddComponent<Footsteps>().Configure(Cue("Footsteps", "FOOTSTEPS", 11f, takes.ToArray()), shoes);
        }

        static Transform Model(string model, Transform parent, Vector3 position)
        {
            // Modelled with the keys towards -Y in Blender; here they face the person holding it.
            var part = PellLakeArt.Place(model, parent, Vector3.zero, 180f);
            foreach (var collider in part.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            part.transform.localPosition = position;
            return part.transform;
        }

        internal static AudioSource Source(string name, Transform parent, float nearest, float furthest, float volume)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            Place3D(source, nearest, furthest);
            source.volume = volume;
            return source;
        }

        static void Place3D(AudioSource source, float nearest, float furthest)
        {
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = nearest;
            source.maxDistance = furthest;
        }

        internal static AudioClip Sound(string name)
        {
            string path = Audio + "/" + name + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "/" + name + ".ogg");
            if (clip == null) throw new FileNotFoundException("Run the scripts in ArtSource/Sound first", path);
            return clip;
        }

        // ---- the cassette on the screen ----

        static void AddScreenTape(RecorderCarrier carrier)
        {
            var screen = new GameObject("Screen", typeof(Canvas), typeof(CanvasScaler));
            screen.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            const float unit = 80f; // one unit of the Blender drawing, in screen pixels
            var tape = Panel("Tape", screen.transform, new Vector2(-172f, 124f), new Vector2(3.264f, 2.081f) * unit);
            tape.anchorMin = tape.anchorMax = new Vector2(1f, 0f);
            tape.localRotation = Quaternion.Euler(0f, 0f, 3f);
            var tapeGroup = tape.gameObject.AddComponent<CanvasGroup>();

            Vector2 left = new Vector2(-0.44f, -0.07f) * unit, right = new Vector2(0.44f, -0.07f) * unit;
            var back = Panel("Window", tape, new Vector2(0f, -0.07f) * unit, new Vector2(1.6f, 0.56f) * unit);
            back.gameObject.AddComponent<Image>().color = new Color(0.62f, 0.55f, 0.43f);
            var packs = new[] { Picture("Pack L", back, "Pack", left - back.anchoredPosition, 1.46f * unit), Picture("Pack R", back, "Pack", right - back.anchoredPosition, 1.46f * unit) };
            back.gameObject.AddComponent<RectMask2D>();
            var reels = new[] { Picture("Reel L", tape, "Reel", left, 0.42f * unit), Picture("Reel R", tape, "Reel", right, 0.42f * unit) };
            Picture("Cassette", tape, "Cassette", Vector2.zero, 3.264f * unit);
            var label = Lettering("Label", tape, new Vector2(0.03f, 0.54f) * unit, new Vector2(2.35f, 0.33f) * unit, Ink, 0f, 1.0f);

            var meter = Panel("Meter", screen.transform, new Vector2(-118f, 262f), new Vector2(118f, 71f));
            meter.anchorMin = meter.anchorMax = new Vector2(1f, 0f);
            meter.localRotation = Quaternion.Euler(0f, 0f, -2f);
            var meterGroup = meter.gameObject.AddComponent<CanvasGroup>();
            meterGroup.alpha = 0f;
            Picture("Dial", meter, "Meter", Vector2.zero, 118f);
            var needle = Panel("Needle", meter, new Vector2(0f, -28f), new Vector2(2.4f, 50f));
            needle.pivot = new Vector2(0.5f, 0f);
            needle.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.14f, 0.13f);
            var lamp = Picture("Lamp", meter, "Lamp", new Vector2(-84f, 0f), 30f);

            var keys = new HandLettering[4];
            var hints = new HandLettering[4];
            for (int row = 0; row < 4; row++)
            {
                float y = 82f - row * 30f;
                keys[row] = Lettering("Key " + (row + 1), tape, new Vector2(-160f, y - 40f), new Vector2(20f, 17f), Mustard, 0.5f, 1.15f);
                hints[row] = Lettering("Hint " + (row + 1), tape, new Vector2(-292f, y - 40f), new Vector2(230f, 14f), Bone, 1f, 0.95f);
            }

            Wire(screen.AddComponent<TapeHud>(), ("carrier", carrier), ("tape", tapeGroup), ("meter", meterGroup), ("label", label),
                ("reels", reels), ("packs", packs), ("needle", needle), ("lamp", lamp.GetComponent<Image>()), ("keys", keys), ("hints", hints));
            var hud = new SerializedObject(screen.GetComponent<TapeHud>());
            hud.FindProperty("lampOn").colorValue = Amber;
            hud.FindProperty("lampOff").colorValue = new Color(0.36f, 0.30f, 0.26f);
            hud.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var panel = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            panel.sizeDelta = size;
            panel.anchoredPosition = position;
            return panel;
        }

        static RectTransform Picture(string name, Transform parent, string file, Vector2 position, float width)
        {
            var sprite = Sprite(file);
            var panel = Panel(name, parent, position, new Vector2(width, width * sprite.rect.height / sprite.rect.width));
            var image = panel.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return panel;
        }

        internal static HandLettering Lettering(string name, Transform parent, Vector2 position, Vector2 size, Color colour, float align, float pen)
        {
            var words = Panel(name, parent, position, size).gameObject.AddComponent<HandLettering>();
            words.Style(align, pen);
            words.color = colour;
            words.raycastTarget = false;
            if (colour != Ink)
            {
                var shadow = words.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.08f, 0.06f, 0.05f, 0.75f);
                shadow.effectDistance = new Vector2(1.6f, -1.6f);
            }
            return words;
        }

        static Sprite Sprite(string file)
        {
            string path = Pictures + "/" + file + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Fills in the private fields of a component, the way dragging things in the Inspector would.</summary>
        internal static void Wire(Component component, params (string field, object value)[] links)
        {
            var target = new SerializedObject(component);
            foreach (var (field, value) in links)
            {
                var property = target.FindProperty(field);
                if (property == null) throw new MissingFieldException(component.GetType().Name + "." + field);
                if (value is Object[] many)
                {
                    property.arraySize = many.Length;
                    for (int i = 0; i < many.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = many[i];
                }
                else property.objectReferenceValue = (Object)value;
                bool empty = property.isArray ? property.arraySize == 0 || ((Object[])value).Any(one => one == null) : property.objectReferenceValue == null;
                if (empty) throw new System.InvalidOperationException(component.GetType().Name + "." + field + " was not filled in");
            }
            target.ApplyModifiedPropertiesWithoutUndo();
        }

        class MissingFieldException : System.Exception
        {
            public MissingFieldException(string field) : base("No such field: " + field) { }
        }
    }
}
