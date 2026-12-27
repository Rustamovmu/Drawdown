using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// Whoever lives in the empty houses, the dogs of Old Pell, the birds on the wires, and the torch that helps against one of them.
    /// Their bodies are made by tenant.py, pack.py and bird.py in ArtSource/Blender, their sounds by ArtSource/Sound/street_sounds.py.
    /// </summary>
    static class NeighbourSetup
    {
        const string Folder = "Assets/_Project/Art/Monsters", Recordings = "Assets/_Project/Audio/Recordings/";
        const int Dogs = 6;

        public static void Add(Transform houses, Transform streets, Transform wires, GameObject wren)
        {
            var bark = RecorderSetup.Cue("PackBark", "DOGS, BARKING", 42f, Takes("Pack/Bark", 4));
            var scream = RecorderSetup.Cue("BirdScream", "BIRDS, SCREAMING", 90f, Takes("Birds/Scream", 3));
            houses.GetComponent<BelongsTo>().minds = new Behaviour[] { TheTenant(houses, wren) };
            streets.GetComponent<BelongsTo>().minds = new Behaviour[] { ThePack(streets, wren, bark) };
            TheBirds(wires, wren, scream);
            // They have heard each other for years. What the birds say is news to everybody but the one that calls: that listens for people.
            Deaf<Echo>("deafTo", scream, bark);
            Deaf<Lamplighter>("deafTo", bark);
            Deaf<Drowned>("deafTo", bark);
            foreach (IHunter one in new IHunter[] { houses.GetComponentInChildren<Tenant>(), streets.GetComponentInChildren<Pack>() }) CanTakeHer((MonoBehaviour)one);
        }

        /// <summary>Once there is another town, and somebody who decides when they may come.</summary>
        public static void Connect()
        {
            var director = Object.FindFirstObjectByType<Director>();
            var crossing = Object.FindFirstObjectByType<Crossing>();
            RecorderSetup.Wire(Object.FindFirstObjectByType<Tenant>(), ("director", director), ("crossing", crossing));
            RecorderSetup.Wire(Object.FindFirstObjectByType<Pack>(), ("director", director), ("crossing", crossing));
            RecorderSetup.Wire(Object.FindFirstObjectByType<WireBirds>(), ("crossing", crossing));
        }

        static string[] Takes(string name, int count) => Enumerable.Range(1, count).Select(i => name + i).ToArray();
        static AudioClip[] Sounds(string name, int count) => Takes(name, count).Select(RecorderSetup.Sound).ToArray();
        static SoundCue Known(string name) => AssetDatabase.LoadAssetAtPath<SoundCue>(Recordings + name + ".asset") ?? throw new InvalidOperationException("Nobody has recorded " + name);

        static void Deaf<T>(string field, params SoundCue[] to) where T : Component
        {
            foreach (T one in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Append(one, field, to);
        }

        static void Append(Component to, string field, params Object[] what)
        {
            var it = new SerializedObject(to);
            var list = it.FindProperty(field) ?? throw new InvalidOperationException(to.GetType().Name + " has no " + field);
            foreach (Object one in what)
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = one;
            }
            it.ApplyModifiedPropertiesWithoutUndo();
        }

        static void CanTakeHer(MonoBehaviour one) => Append(Object.FindFirstObjectByType<WakeOnTheShore>(), "others", one);

        static AudioSource Loop(string name, Transform parent, float up, float nearest, float furthest, string clip)
        {
            var source = RecorderSetup.Source(name, parent, nearest, furthest, 0f);
            source.transform.localPosition = Vector3.up * up;
            source.clip = RecorderSetup.Sound(clip);
            source.loop = true;
            return source;
        }

        // ---- her torch ----

        public static void AddTorch(GameObject wren)
        {
            var beam = new GameObject("Torch").AddComponent<Light>();
            beam.transform.SetParent(wren.transform, false);
            beam.type = LightType.Spot;
            beam.color = new Color(1f, 0.85f, 0.64f);
            beam.intensity = 30f;
            beam.range = 24f;
            beam.spotAngle = 58f;
            beam.innerSpotAngle = 16f;
            beam.shadows = LightShadows.Soft;
            beam.shadowStrength = 0.92f;
            beam.shadowNearPlane = 0.25f;
            beam.cullingMask = ~0;
            var hand = RecorderSetup.Source("Switch", wren.transform, 1f, 8f, 0.7f);
            hand.transform.localPosition = Vector3.up * 1.2f;
            var torch = wren.AddComponent<Torch>();
            RecorderSetup.Wire(torch, ("beam", beam), ("view", Camera.main.transform), ("hand", hand), ("click", RecorderSetup.Sound("SFX/TapeKeyUp")));
        }

        // ---- the Tenant ----

        static Tenant TheTenant(Transform parent, GameObject wren)
        {
            var it = new GameObject("The Tenant");
            it.transform.SetParent(parent, false);
            it.transform.position = Object.FindFirstObjectByType<Home>().transform.position; // it is never there before somebody has come in
            var mind = it.AddComponent<Tenant>();
            it.AddComponent<InTheRoad>().Configure(30f, 0.5f);
            var boards = RecorderSetup.Cue("Boards", "A BOARD, CREAKING", 6f, Takes("Tenant/Boards", 4));
            mind.Configure(wren.transform, Camera.main.transform, boards, null, null);

            var paper = new Color(1f, 0.98f, 0.92f);
            var strips = MonsterSetup.Painted("Tenant_Strip", 0.12f, paper);
            strips.SetFloat("_Sides", (float)UnityEngine.Rendering.CullMode.Off);
            var wears = new Dictionary<string, Material> { ["Tenant_Paper"] = MonsterSetup.Painted("Tenant_Paper", 0.14f, paper), ["Tenant_Strip"] = strips }; // the pictures first, or the model's importer forgets what it has been told
            string path = Folder + "/Tenant.fbx";
            var importer = FolkArt.Skeleton(path);
            importer.importAnimation = false;
            importer.isReadable = true; // it is torn to pieces
            MonsterSetup.Dress(importer, wears);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), it.transform);
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = Walking();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform Bone(string bone) => LamplighterSetup.Bone(model, "Bip01 " + bone);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.updateWhenOffscreen = true;
            var body = model.AddComponent<TenantBody>();
            RecorderSetup.Wire(body, ("mind", mind), ("skin", skin), ("neck", Bone("Neck")), ("head", Bone("Head")), ("back", new[] { Bone("Spine"), Bone("Spine1"), Bone("Spine2"), Bone("Neck") }));
            LamplighterSetup.Between("Trunk", Bone("Spine1"), Bone("Spine").position, Bone("Head").position + Vector3.up * 0.12f, 0.24f);
            LamplighterSetup.Between("Legs", model.transform, model.transform.position + Vector3.up * 0.1f, Bone("Spine").position, 0.22f);

            var voice = RecorderSetup.Source("Voice", it.transform, 2f, 26f, 1f);
            voice.transform.localPosition = Vector3.up * 1.6f;
            var tearing = RecorderSetup.Source("Tearing", it.transform, 4f, 50f, 1f);
            var dust = WeaponSetup.Puff("Old paper", 0, new Color(0.60f, 0.56f, 0.46f, 0.30f), false);
            dust.SetFloat("_World", (float)Town.PellLake);
            RecorderSetup.Wire(it.AddComponent<TenantPresence>(), ("mind", mind), ("body", body), ("boards", RecorderSetup.Source("Boards", it.transform, 2.2f, 24f, 1f)), ("rustle", Loop("Paper", it.transform, 1.2f, 1.4f, 14f, "Tenant/Rustles")),
                ("voice", voice), ("tearing", tearing), ("creaks", boards), ("takes", RecorderSetup.Sound("Tenant/Takes")), ("tears", Sounds("Tenant/Tears", 2)), ("holes", Sounds("Tenant/Holes", 2)),
                ("dust", WeaponSetup.Particles(it, "Dust", dust, 0.02f, 2.2f, 3f, 0.6f)));
            model.SetActive(false);
            EditorUtility.SetDirty(mind);
            return mind;
        }

        /// <summary>It stands and it walks. Where in the step it is, its body says, and only now and then.</summary>
        static AnimatorController Walking()
        {
            var controller = MonsterSetup.Controller("Tenant", ("Stride", AnimatorControllerParameterType.Float), ("Gait", AnimatorControllerParameterType.Float));
            var going = controller.CreateBlendTreeInController("Going", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Gait";
            tree.useAutomaticThresholds = false;
            tree.children = new[] { ("Idle", -1f), ("Walk", 0f) }.Select(m => new ChildMotion { motion = FolkArt.Move("M", m.Item1), threshold = m.Item2, timeScale = 1f }).ToArray();
            MonsterSetup.AtTheTimeOf(going, "Stride");
            controller.layers[0].stateMachine.defaultState = going;
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---- the Pack ----

        static Pack ThePack(Transform parent, GameObject wren, SoundCue bark)
        {
            var it = new GameObject("The Pack"); // it is always where the nearest of them is, so nothing hangs on it
            var together = new GameObject("The pack and its dogs").transform; // the gun club wants another one of all of them
            together.SetParent(parent, false);
            parent = together;
            it.transform.SetParent(parent, false);
            var mind = it.AddComponent<Pack>();
            var moves = Running();
            var dogs = Enumerable.Range(1, Dogs).Select(i => Dog(parent, mind, i, moves)).ToArray();
            mind.Configure(wren.transform, Camera.main.transform, dogs, RecorderSetup.Cue("Howl", "DOGS, HOWLING", 120f, Takes("Pack/Howl", 4)), bark, RecorderSetup.Cue("Whistle", "SOMEBODY WHISTLING", 20f, Takes("Pack/Whistle", 2)), null, null);
            var voices = Enumerable.Range(1, 4).Select(i => RecorderSetup.Source("Voice " + i, parent, 9f, 220f, 1f)).ToArray(); // a howl carries across the valley
            RecorderSetup.Wire(it.AddComponent<PackVoices>(), ("pack", mind), ("voices", voices));
            EditorUtility.SetDirty(mind);
            return mind;
        }

        static AnimatorController Running()
        {
            string path = Folder + "/Hound.fbx";
            Import(path);
            var controller = MonsterSetup.Controller("Hound", ("Mood", AnimatorControllerParameterType.Int), ("Stride", AnimatorControllerParameterType.Float), ("Share", AnimatorControllerParameterType.Float));
            MonsterSetup.Mooded(controller, path, "Idle", 0.25f, null, HoundBody.Move.Stands);
            MonsterSetup.Mooded(controller, path, "Howl", 0.4f, null, HoundBody.Move.Howls);
            MonsterSetup.Mooded(controller, path, "Walk", 0.2f, "Stride", HoundBody.Move.Walks);
            MonsterSetup.Mooded(controller, path, "Run", 0.14f, "Stride", HoundBody.Move.Runs);
            MonsterSetup.Mooded(controller, path, "Crouch", 0.12f, "Share", HoundBody.Move.Crouches);
            MonsterSetup.Mooded(controller, path, "Leap", 0.05f, "Share", HoundBody.Move.Leaps);
            MonsterSetup.Mooded(controller, path, "Hold", 0.08f, null, HoundBody.Move.Holds);
            MonsterSetup.Mooded(controller, path, "Sprawl", 0.08f, "Share", HoundBody.Move.Sprawls);
            MonsterSetup.Mooded(controller, path, "Die", 0.1f, null, HoundBody.Move.Dies);
            return controller;
        }

        /// <summary>The clips have to be there before anything can be made of them.</summary>
        static void Import(string path)
        {
            var once = new GameObject("Only to import it");
            MonsterSetup.Animal(path, once.transform, Coat(), "Idle", "Howl", "Walk", "Run", "Hold");
            Object.DestroyImmediate(once);
        }

        static Dictionary<string, Material> Coat() => new Dictionary<string, Material>
        {
            ["Hound_Skin"] = MonsterSetup.Painted("Hound_Skin", 0.44f, new Color(1.25f, 1.2f, 1.1f)), ["Hound_Bone"] = MonsterSetup.Painted("Hound_Bone", 0.38f),
            ["Hound_Eyes"] = MonsterSetup.Eyes("Hound_Eyes", 2.2f), ["Weed"] = MonsterSetup.Weed()
        };

        static Hound Dog(Transform parent, Pack pack, int number, AnimatorController moves)
        {
            var it = new GameObject("Drowned dog " + number);
            it.transform.SetParent(parent, false);
            var mind = it.AddComponent<Hound>();
            it.AddComponent<InTheRoad>().Configure(45f, 0.45f);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Hound.fbx"), it.transform);
            model.transform.localScale *= 0.92f + 0.05f * (number % 4);
            var animator = model.TryGetComponent(out Animator there) ? there : model.AddComponent<Animator>();
            animator.runtimeAnimatorController = moves;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.updateWhenOffscreen = true;

            var voice = RecorderSetup.Source("Voice", it.transform, 3f, 60f, 0.95f);
            voice.transform.localPosition = new Vector3(0f, 0.6f, 0.5f);
            RecorderSetup.Wire(model.AddComponent<HoundBody>(), ("mind", mind), ("pack", pack), ("skin", skin), ("voice", voice), ("throat", Loop("Throat", it.transform, 0.6f, 1.6f, 18f, "Pack/Growl")), ("paws", Loop("Paws", it.transform, 0.05f, 2f, 30f, "Pack/Paws")),
                ("leaps", Sounds("Pack/Leaps", 2)), ("worries", RecorderSetup.Sound("Pack/Worries")), ("yelps", RecorderSetup.Sound("Pack/Yelps")), ("dies", RecorderSetup.Sound("Pack/Dies")), ("falls", RecorderSetup.Sound("Fighting/BodyFall" + (1 + number % 3))));

            Transform Bone(string bone) => LamplighterSetup.Bone(model, bone);
            LamplighterSetup.Between("Trunk", Bone("Torso"), Bone("Back").position, Bone("Torso3").position, 0.19f);
            LamplighterSetup.Between("Head", Bone("Head"), Bone("Neck1").position, Bone("Head").position + it.transform.forward * 0.2f, 0.13f);
            LamplighterSetup.Between("Legs", it.transform, it.transform.position + new Vector3(0f, 0.2f, -0.35f), it.transform.position + new Vector3(0f, 0.2f, 0.35f), 0.16f);
            it.SetActive(false);
            return mind;
        }

        // ---- the birds ----

        /// <summary>Where they sit: which line, and which stretch of it. Never where nobody would see them for trees.</summary>
        static readonly (string line, int pole)[] Stretches = { ("PowerLines", 3), ("PowerLines", 5) };
        static readonly (string line, int from, int every, int most)[] AlongTheRoads = { ("CountyLines", 1, 4, 4), ("RidgeLines", 1, 5, 3), ("ShoreLines", 1, 4, 2) };
        const float Thin = 0.2f, LeastApart = 0.095f, Ends = 1.1f;

        static WireBirds TheBirds(Transform parent, GameObject wren, SoundCue scream)
        {
            var dice = new Random(1987);
            var spans = new List<(IReadOnlyList<Vector3[]> anchors, int pole)>();
            IReadOnlyList<Vector3[]> Line(string name) => PellLakeArt.Strung.First(l => l.name == name).anchors;
            foreach (var (line, pole) in Stretches) spans.Add((Line(line), pole));
            foreach (var (line, from, every, most) in AlongTheRoads)
            {
                var anchors = Line(line);
                for (int pole = from, found = 0; pole + 1 < anchors.Count && found < most; pole++)
                {
                    Vector3 middle = PellLakeArt.OnTheWire(anchors, pole, 1, 0.5f);
                    if (Forest.Thickness(middle.x, middle.z) > Thin) continue;
                    spans.Add((anchors, pole));
                    found++;
                    pole += every - 1;
                }
            }
            return Birds(parent, "The birds", spans.Select(s => new WireBirds.Flock { perches = Perches(s.anchors, s.pole, dice) }).ToArray(), wren, scream);
        }

        /// <summary>One flock on a line of its own. It only sits there when it is called.</summary>
        internal static WireBirds AtTheClub(Transform parent, GameObject wren, string line, Crossing crossing)
        {
            var birds = Birds(parent, "The birds at the gun club", new[] { new WireBirds.Flock { perches = Perches(PellLakeArt.Strung.First(l => l.name == line).anchors, 0, new Random(22)) } }, wren, Known("BirdScream"));
            RecorderSetup.Wire(birds, ("crossing", crossing));
            birds.gameObject.SetActive(false);
            return birds;
        }

        static WireBirds Birds(Transform parent, string name, WireBirds.Flock[] flocks, GameObject wren, SoundCue scream)
        {
            var it = new GameObject(name);
            it.transform.SetParent(parent, false);
            var mind = it.AddComponent<WireBirds>();

            var meshes = AssetDatabase.LoadAllAssetsAtPath(Folder + "/Birds.fbx").OfType<Mesh>().ToDictionary(m => m.name);
            var feathers = PellLakeArt.MaterialAt(Folder + "/Feathers.mat", Shader.Find("Drawdown/WireBirds"));
            feathers.enableInstancing = true;
            feathers.SetFloat("_World", (float)Town.PellLake);
            EditorUtility.SetDirty(feathers);
            mind.Configure(flocks, scream, new[] { "Engine", "Freewheel", "DogBark", "PackBark", "DrownedStep", "GiantStep", "LamplighterStep" }.Select(Known).ToArray());
            RecorderSetup.Wire(mind, ("near", meshes["BirdNear"]), ("far", meshes["BirdFar"]), ("flying", meshes["BirdFlying"]), ("feathers", feathers), ("wren", wren.transform),
                ("voices", Enumerable.Range(1, 4).Select(i => RecorderSetup.Source("Voices " + i, it.transform, 9f, 160f, 1f)).ToArray()), ("wings", RecorderSetup.Sound("Birds/Wings")), ("murmurs", Sounds("Birds/Murmur", 4)));
            for (int i = 0; i < flocks.Length; i++) Box(it.transform, mind, i, flocks[i].perches);
            EditorUtility.SetDirty(mind);
            Debug.Log($"[Drawdown] {flocks.Sum(f => f.perches.Length)} birds in {flocks.Length} flocks; one that sits is {meshes["BirdNear"].bounds}, one that flies {meshes["BirdFlying"].bounds}");
            return mind;
        }

        /// <summary>Side by side in groups, with gaps between them, on all four wires.</summary>
        static Vector3[] Perches(IReadOnlyList<Vector3[]> anchors, int pole, Random dice)
        {
            var all = new List<(float t, Vector3 at)>();
            float Roll(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());
            float longest = Vector3.Distance(anchors[pole][0], anchors[pole + 1][0]);
            for (int wire = 0; wire < anchors[pole].Length; wire++)
            {
                float d = Roll(Ends, Ends + 2.5f);
                int left = dice.Next(3, 8);
                for (int most = dice.Next(9, 23); most > 0 && d < longest - Ends; most--)
                {
                    float t = d / longest;
                    all.Add((t, PellLakeArt.OnTheWire(anchors, pole, wire, t) + Vector3.up * 0.013f));
                    d += LeastApart + Mathf.Pow((float)dice.NextDouble(), 2f) * 0.22f;
                    if (--left > 0) continue;
                    left = dice.Next(2, 9);
                    d += Roll(0.6f, longest * 0.17f);
                }
            }
            return all.OrderBy(p => p.t).Select(p => p.at).ToArray();
        }

        static void Box(Transform parent, WireBirds birds, int flock, Vector3[] perches)
        {
            var box = new GameObject("Flock " + (flock + 1)) { layer = Townsperson.Layer }.AddComponent<BoxCollider>();
            Vector3 from = perches[0], to = perches[perches.Length - 1], along = Footpath.Flat(to - from);
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(along));
            var around = new Bounds(box.transform.InverseTransformPoint(from), Vector3.zero);
            foreach (Vector3 one in perches) around.Encapsulate(box.transform.InverseTransformPoint(one));
            box.center = around.center + Vector3.up * 0.1f;
            box.size = around.size + new Vector3(0.3f, 0.4f, 0.3f);
            box.isTrigger = true;
            box.gameObject.AddComponent<WireFlock>().Configure(birds, flock);
        }
    }
}
