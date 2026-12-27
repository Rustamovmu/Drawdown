using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>Puts the Drowned on the lakebed, the stag at the bend and the hill behind Holt's cabin. All of them are made by ArtSource/Blender/monsters.py.</summary>
    static class MonsterSetup
    {
        const string Folder = "Assets/_Project/Art/Monsters";
        /// <summary>What those look like who come after her: a man, a woman, a man, and three women.</summary>
        static readonly int[] Followers = { 0, 1, 2, 3, 3, 1 };
        internal static readonly Color EyeShine = new Color(0.62f, 0.86f, 0.66f);

        public static void Add(Transform parent, GameObject wren)
        {
            var soil = WeaponSetup.Puff("Soil", 0, new Color(0.17f, 0.15f, 0.12f, 0.5f), false);
            var fog = WeaponSetup.Puff("Breath", 0, new Color(0.62f, 0.66f, 0.68f, 0.30f), false);
            foreach (var paint in new[] { soil, fog }) paint.SetFloat("_World", (float)Town.PellLake);
            var step = RecorderSetup.Cue("DrownedStep", "SOMEBODY WADING", 7f, Takes("DrownedStep", 3));
            var lamplighter = UnityEngine.Object.FindFirstObjectByType<Lamplighter>();
            var tall = (SoundCue)new SerializedObject(lamplighter).FindProperty("ownStep").objectReferenceValue;
            RecorderSetup.Wire(lamplighter, ("deafTo", new[] { step }));

            var dog = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/DogBark.asset");
            var all = new List<Behaviour>();
            for (int i = 0; i < Haunts.Mud.Length; i++) all.Add(TheDrowned(parent, wren, i, i % 4, step, tall));
            for (int i = 0; i < Followers.Length; i++)
            {
                Drowned one = TheDrowned(parent, wren, Haunts.Mud.Length + i, Followers[i], step, tall);
                one.Configure(wren.transform, new[] { step, tall, dog }, Mathf.Repeat(0.07f + i * 0.381f, 1f)); // they have heard him bark for years; a tape of him is something else
                one.Sharpen(Director.Ears, Director.Legs);
                one.gameObject.SetActive(false); // the director decides when, and where
                all.Add(one);
            }
            all.Add(TheStag(parent, wren, fog));
            all.Add(TheHill(parent, wren, soil));
            parent.GetComponent<BelongsTo>().minds = all.ToArray();
            RecorderSetup.Wire(UnityEngine.Object.FindFirstObjectByType<WakeOnTheShore>(), ("others", all.ToArray()));
        }

        static string[] Takes(string name, int count) => Enumerable.Range(1, count).Select(i => "Monsters/" + name + i).ToArray();
        static AudioClip[] Sounds(string name, int count) => Takes(name, count).Select(RecorderSetup.Sound).ToArray();
        static AudioClip[] Fight(string name, int count) => Enumerable.Range(1, count).Select(i => RecorderSetup.Sound("Fighting/" + name + i)).ToArray();
        static AudioClip Sound(string name) => RecorderSetup.Sound("Monsters/" + name);

        // ---- the Drowned ----

        static Drowned TheDrowned(Transform parent, GameObject wren, int i, int looks, SoundCue step, SoundCue tall)
        {
            Vector2 spot = Haunts.Mud[i % Haunts.Mud.Length];
            var there = new Vector3(spot.x, GreyboxStreetBuilder.LakebedY, spot.y);
            if (!NavMesh.SamplePosition(there, out NavMeshHit ground, 2f, NavMesh.AllAreas)) throw new InvalidOperationException("Nobody can stand at " + there);
            if (Physics.Raycast(ground.position + Vector3.up, Vector3.down, out RaycastHit floor, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) ground.position = floor.point;

            var it = new GameObject("The Drowned " + (i + 1));
            it.transform.SetParent(parent, false);
            it.transform.SetPositionAndRotation(ground.position, Quaternion.Euler(0f, 180f + (i * 67f) % 140f - 70f, 0f)); // more or less towards the shore
            var mind = it.AddComponent<Drowned>();
            it.AddComponent<InTheRoad>().Configure(85f, 0.4f, 72f);
            mind.Configure(wren.transform, new[] { step, tall }, Mathf.Repeat(0.07f + i * 0.381f, 1f));

            var silt = new Color(1.35f, 1.3f, 1.2f);
            string name = "Drowned" + (looks + 1), path = Folder + "/" + name + ".fbx";
            var wears = new Dictionary<string, Material> { [name + "_Body"] = Painted(name + "_Body", 0.42f, silt), ["Drowned_Head"] = Painted("Drowned_Head", 0.5f, silt), ["Weed"] = Weed() };
            var importer = FolkArt.Skeleton(path);
            importer.importAnimation = false;
            Dress(importer, wears);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), it.transform);
            model.transform.localScale *= 0.96f + 0.03f * (i % 3);
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = Wading();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var water = RecorderSetup.Source("Water", it.transform, 1.5f, 16f, 0.55f);
            water.transform.localPosition = Vector3.up * 0.8f;
            var voice = RecorderSetup.Source("Voice", it.transform, 3f, 40f, 0.8f);
            voice.transform.localPosition = Vector3.up * 1.5f;
            RecorderSetup.Wire(model.AddComponent<DrownedBody>(), ("mind", mind), ("step", step), ("feet", RecorderSetup.Source("Feet", it.transform, 2f, 26f, 0.7f)), ("voice", voice), ("water", water),
                ("take", Sound("DrownedTake")), ("voices", Sounds("Drowned", 4)), ("drips", Sounds("Drip", 3)), ("ends", Fight("DrownedDie", 2)),
                ("back", new[] { "Spine", "Spine1", "Spine2", "Neck" }.Select(b => LamplighterSetup.Bone(model, "Bip01 " + b)).ToArray()));

            Transform waist = LamplighterSetup.Bone(model, "Bip01 Spine"), head = LamplighterSetup.Bone(model, "Bip01 Head");
            LamplighterSetup.Between("Trunk", LamplighterSetup.Bone(model, "Bip01 Spine1"), waist.position, head.position + Vector3.up * 0.12f, 0.24f);
            LamplighterSetup.Between("Legs", it.transform, it.transform.position + Vector3.up * 0.1f, waist.position, 0.22f);
            return mind;
        }

        static AnimatorController wading;

        static AnimatorController Wading()
        {
            if (wading != null) return wading;
            string moves = Folder + "/DrownedMoves.fbx";
            var importer = FolkArt.Skeleton(moves);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                clip.loopTime = true;
                clip.lockRootRotation = clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = false; // its mind decides where it goes
                clip.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            var controller = Controller("Drowned", ("Stride", AnimatorControllerParameterType.Float), ("Haste", AnimatorControllerParameterType.Float), ("Dead", AnimatorControllerParameterType.Bool));
            var going = controller.CreateBlendTreeInController("Going", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Haste";
            tree.useAutomaticThresholds = false;
            tree.children = new[] { ("Walk", 0f), ("Hurry", 1f) }.Select(m => new ChildMotion { motion = Clip(moves, m.Item1), threshold = m.Item2, timeScale = 1f }).ToArray();
            AtTheTimeOf(going, "Stride");
            controller.layers[0].stateMachine.defaultState = going;
            var falling = controller.layers[0].stateMachine.AddState("Falling");
            falling.motion = Clip("Assets/_Project/Art/People/Fighting.fbx", "Fall");
            WrenSetup.Go(going, falling, 0.12f, (AnimatorConditionMode.If, "Dead", 0f));
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return wading = controller;
        }

        // ---- the stag ----

        static Stag TheStag(Transform parent, GameObject wren, Material fog)
        {
            var it = new GameObject("The stag");
            it.transform.SetParent(parent, false);
            var mind = it.AddComponent<Stag>();
            it.AddComponent<InTheRoad>().Configure(420f, 0.8f);
            mind.Configure(wren.transform, Haunts.Bends.Select((b, i) => new Pose(new Vector3(b.x, Land.Drawn(b.x, b.y), b.y), Quaternion.Euler(0f, Haunts.BendYaws[i], 0f))).ToArray());

            var eyes = Eyes("Stag_Eyes", 1f);
            string path = Folder + "/Stag.fbx";
            var hide = new Color(1.9f, 1.75f, 1.55f);
            var model = Animal(path, it.transform, new Dictionary<string, Material>
            {
                ["Stag_Body"] = Painted("Stag_Body", 0.36f, hide), ["Stag_Head"] = Painted("Stag_Head", 0.38f, hide), ["Stag_Antlers"] = Painted("Stag_Antlers", 0.4f, hide), ["Stag_Eyes"] = eyes, ["Weed"] = Weed()
            }, "Idle", "Look", "Run", "Charge", "Walk", "Dazed");
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            Transform head = LamplighterSetup.Bone(model, "Head");

            var controller = Controller("Stag", ("Mood", AnimatorControllerParameterType.Int), ("Stride", AnimatorControllerParameterType.Float));
            Mooded(controller, path, "Idle", 0.7f, null, Stag.Mood.Standing, Stag.Mood.Away);
            Mooded(controller, path, "Look", 0.8f, null, Stag.Mood.Watching);
            Mooded(controller, path, "Warn", 0.18f, null, Stag.Mood.Warning);
            Mooded(controller, path, "Charge", 0.16f, "Stride", Stag.Mood.Charging);
            Mooded(controller, path, "Run", 0.25f, "Stride", Stag.Mood.Leaving);
            Mooded(controller, path, "Dazed", 0.14f, null, Stag.Mood.Dazed);
            Mooded(controller, path, "Die", 0.2f, null, Stag.Mood.Dead);
            model.GetComponent<Animator>().runtimeAnimatorController = controller;

            float low = HeadAt(model, it.transform, head, Clip(path, "Warn"), 0.42f), high = HeadAt(model, it.transform, head, Clip(path, "Idle"), 0f);
            var hooves = RecorderSetup.Source("Hooves", it.transform, 6f, 80f, 0f);
            hooves.clip = Sound("Gallop");
            hooves.loop = hooves.playOnAwake = true;
            var voice = RecorderSetup.Source("Voice", head, 9f, 190f, 1f);
            var body = model.AddComponent<StagBody>();
            RecorderSetup.Wire(body, ("mind", mind), ("body", skin), ("voice", voice), ("hooves", hooves), ("call", Sound("StagCall")), ("hit", Sound("StagHit")), ("dazed", RecorderSetup.Sound("Fighting/StagDazed")), ("dies", RecorderSetup.Sound("Fighting/StagDie")), ("snorts", Sounds("Snort", 2)),
                ("breath", WeaponSetup.Particles(it, "Breath", fog, -0.02f, 3f, 3f, 0.6f)), ("head", head), ("neck", new[] { LamplighterSetup.Bone(model, "Backbone.002"), head }));
            body.Measure(high, low, Array.FindIndex(skin.sharedMaterials, m => m == eyes));

            var shape = new Shape(skin);
            shape.Part("Trunk", LamplighterSetup.Bone(model, "Backbone"), LamplighterSetup.Bone(model, "Hip"), LamplighterSetup.Bone(model, "Backbone.002"), "Backbone", "Hip", "Backbone.001");
            shape.Part("Neck", LamplighterSetup.Bone(model, "Backbone.002"), LamplighterSetup.Bone(model, "Backbone.002"), head, "Backbone.002");
            shape.Part("Head", head, head, null, "Head");
            foreach (string leg in new[] { "Frontleg_L", "Frontleg_R", "Backleg_L", "Backleg_R" })
                shape.Part(leg, LamplighterSetup.Bone(model, leg), LamplighterSetup.Bone(model, leg), LamplighterSetup.Bone(model, leg + ".002"), leg, leg + ".001");
            return mind;
        }

        static float HeadAt(GameObject model, Transform it, Transform head, AnimationClip clip, float share)
        {
            clip.SampleAnimation(model, clip.length * share);
            return it.InverseTransformPoint(head.position).y;
        }

        // ---- the hill ----

        static MossGiant TheHill(Transform parent, GameObject wren, Material soil)
        {
            const float sunk = 1.7f;
            var it = new GameObject("The hill behind Holt's");
            it.transform.SetParent(parent, false);
            Vector3[] way = Haunts.Way.Select(p => new Vector3(p.x, Land.Drawn(p.x, p.y), p.y)).ToArray();
            it.transform.SetPositionAndRotation(way[0], Quaternion.Euler(0f, Haunts.BedYaw, 0f));
            var mind = it.AddComponent<MossGiant>();
            it.AddComponent<InTheRoad>().Configure(9000f, 1.6f);

            string path = Folder + "/Giant.fbx";
            var model = Animal(path, it.transform, new Dictionary<string, Material> { ["Giant"] = Stone(), ["Weed"] = Weed() }, "Sleep", "Idle", "Walk");
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            Transform Bone(string name) => LamplighterSetup.Bone(model, name);

            var controller = Controller("Giant", ("Mood", AnimatorControllerParameterType.Int), ("Stride", AnimatorControllerParameterType.Float), ("Progress", AnimatorControllerParameterType.Float), ("Pace", AnimatorControllerParameterType.Float));
            Mooded(controller, path, "Sleep", 0.6f, null, MossGiant.Mood.Sleeping, MossGiant.Mood.Stirring, MossGiant.Mood.Dead);
            Mooded(controller, path, "Rise", 0.5f, "Progress", MossGiant.Mood.Rising);
            Mooded(controller, path, "Smash", 0.3f, "Progress", MossGiant.Mood.Smashing, MossGiant.Mood.Open);
            Mooded(controller, path, "Idle", 0.8f, null, MossGiant.Mood.Listening);
            Mooded(controller, path, "LieDown", 0.6f, "Progress", MossGiant.Mood.LyingDown, MossGiant.Mood.Dying);
            var walking = controller.CreateBlendTreeInController("Walking", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Pace";
            tree.useAutomaticThresholds = false;
            tree.children = new[] { ("Idle", 0f), ("Walk", 1f) }.Select(m => new ChildMotion { motion = Clip(path, m.Item1), threshold = m.Item2, timeScale = 1f }).ToArray();
            AtTheTimeOf(walking, "Stride");
            Whenever(controller, walking, 0.6f, MossGiant.Mood.Walking, MossGiant.Mood.GoingHome);
            model.GetComponent<Animator>().runtimeAnimatorController = controller;

            // For bullets: parts that go with its bones.
            var shape = new Shape(skin);
            shape.Part("Trunk", Bone("Spine2"), Bone("Hips"), Bone("Spine3"), "Hips", "Spine1", "Spine2", "Spine3");
            shape.Part("Skull", Bone("Head"), Bone("Neck"), Bone("Head"), "Head", "Neck");
            foreach (string side in new[] { "_L", "_R" })
                foreach (var (from, to) in Limbs) shape.Part(from + side, Bone(from + side), Bone(from + side), Bone(to + side), from + side);

            var inside = Inside(skin, model, it.transform, Bone("Spine2"), Clip(path, "Idle"));

            // As it sleeps: a hill one can walk up to and not through, with things growing on it.
            Clip(path, "Sleep").SampleAnimation(model, 0f);
            model.transform.localPosition = Vector3.down * sunk;
            skin.SetBlendShapeWeight(0, 100f);
            var hill = new GameObject("Hill").transform;
            hill.SetParent(it.transform, false);
            var asleep = new Shape(skin);
            void Solid(string name, Transform from, Transform to, params string[] owners) => asleep.Part(name, hill, from, to, owners).gameObject.AddComponent<SurfaceTag>().surface = Surface.Grass;
            Solid("Back", Bone("Hips"), Bone("Spine2"), "Hips", "Spine1", "Spine2");
            Solid("Shoulders", Bone("Shoulder_L"), Bone("Shoulder_R"), "Spine3", "Shoulder_L", "Shoulder_R");
            Solid("Skull", Bone("Neck"), Bone("Head"), "Neck", "Head", "Mouth");
            foreach (string side in new[] { "_L", "_R" })
                foreach (var (from, to) in Limbs) Solid(from + side, Bone(from + side), Bone(to + side), from + side);
            foreach (var part in hill.GetComponentsInChildren<CapsuleCollider>())
            {
                part.isTrigger = false;
                part.gameObject.layer = 0;
            }
            var plants = Overgrow(skin, model, it.transform);
            var spores = WeaponSetup.Puff("Spores", 0, new Color(0.35f, 1.6f, 0.7f, 0.9f), true);
            spores.SetFloat("_World", (float)Town.PellLake);

            var breath = RecorderSetup.Source("Breath", Bone("Head"), 5f, 34f, 0.8f);
            breath.clip = Sound("GiantBreath");
            breath.loop = breath.playOnAwake = true;
            RecorderSetup.Wire(model.AddComponent<GiantBody>(), ("mind", mind), ("body", skin), ("breath", breath), ("voice", RecorderSetup.Source("Voice", Bone("Spine3"), 14f, 220f, 1f)),
                ("feet", RecorderSetup.Source("Feet", it.transform, 14f, 200f, 1f)), ("rise", Sound("GiantRise")), ("call", Sound("GiantCall")), ("smash", Sound("GiantSmash")),
                ("steps", Sounds("GiantStep", 3)), ("stirs", Sounds("GiantStir", 3)), ("dust", WeaponSetup.Particles(it, "Dust", soil, 0.05f, 2.6f, 4f, 1.2f)), ("plants", plants), ("chest", Bone("Spine2")),
                ("inside", inside), ("spores", WeaponSetup.Particles(it, "Spores", spores, -0.03f, 1f, 1.6f, 0.9f)), ("hurt", RecorderSetup.Sound("Fighting/GiantHurt")), ("dies", RecorderSetup.Sound("Fighting/GiantDie")));
            mind.Configure(wren.transform, RecorderSetup.Cue("GiantStep", "SOMETHING HUGE", 70f, Takes("GiantStep", 3)), way, hill.gameObject);
            return mind;
        }

        /// <summary>The green light between its shoulder blades, just outside its skin.</summary>
        static Light Inside(SkinnedMeshRenderer skin, GameObject model, Transform it, Transform spine, AnimationClip stands)
        {
            stands.SampleAnimation(model, 0f);
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            Vector3 back = -it.forward;
            float out_ = mesh.vertices.Select(skin.transform.TransformPoint).Where(p => Vector3.ProjectOnPlane(p - spine.position, back).magnitude < 0.6f).Max(p => Vector3.Dot(p - spine.position, back));
            UnityEngine.Object.DestroyImmediate(mesh);
            var light = new GameObject("What is inside it").AddComponent<Light>();
            light.transform.position = spine.position + back * (out_ + 0.35f);
            light.transform.SetParent(spine, true);
            light.type = LightType.Point;
            light.color = new Color(0.45f, 1f, 0.62f);
            light.range = 7f;
            light.intensity = 0f;
            light.enabled = false;
            light.shadows = LightShadows.None;
            return light;
        }

        static readonly (string, string)[] Limbs = { ("Arm", "Forearm"), ("Forearm", "Hand"), ("Thigh", "Leg"), ("Leg", "Foot") };

        /// <summary>Firs, ferns and stones on whatever of it is uppermost. They hold on to the bone below them.</summary>
        static MeshRenderer[] Overgrow(SkinnedMeshRenderer skin, GameObject model, Transform it)
        {
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            var surface = new GameObject("Baked").AddComponent<MeshCollider>();
            surface.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            surface.transform.localScale = skin.transform.lossyScale;
            surface.sharedMesh = mesh;
            Physics.SyncTransforms();
            var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/PellLake/Forest.mat") ?? throw new FileNotFoundException("The forest comes first");
            var dice = new System.Random(11);
            float Roll(float from, float to) => Mathf.Lerp(from, to, (float)dice.NextDouble());
            var grown = new List<MeshRenderer>();
            var kinds = new[] { ("FernWide", 0.8f, 1.2f), ("GrassDry", 0.5f, 0.8f), ("FernTall", 0.7f, 1.1f), ("GrassReed", 0.9f, 1.4f), ("FernSmall", 0.9f, 1.4f), ("GrassDry", 0.5f, 0.8f), ("Weed", 0.8f, 1.3f), ("FernWide", 0.8f, 1.2f), ("FirSmall", 0.22f, 0.34f), ("GrassDry", 0.5f, 0.8f), ("FernTall", 0.7f, 1.1f), ("FernSmall", 0.9f, 1.4f) };
            for (int tries = 0; tries < 1200 && grown.Count < 60; tries++)
            {
                Vector3 above = it.TransformPoint(new Vector3(Roll(-3.6f, 4.8f), 9f, Roll(-4.5f, 6.5f)));
                if (!surface.Raycast(new Ray(above, Vector3.down), out RaycastHit hit, 14f) || hit.normal.y < 0.62f || hit.point.y < it.position.y + 0.6f) continue;
                if (grown.Any(g => Vector3.Distance(g.transform.position, hit.point) < 0.5f)) continue;
                var (name, small, large) = kinds[grown.Count % kinds.Length];
                if (name.StartsWith("Fir") && hit.point.y < it.position.y + 2f) continue;
                var one = new GameObject(name + " on its back", typeof(MeshFilter), typeof(MeshRenderer));
                one.GetComponent<MeshFilter>().sharedMesh = ForestArt.Shape(name, "Near");
                var look = one.GetComponent<MeshRenderer>();
                look.sharedMaterial = paint;
                one.transform.localScale = Vector3.one * Roll(small, large);
                one.transform.SetPositionAndRotation(hit.point - hit.normal * 0.06f, Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, hit.normal, 0.35f)) * Quaternion.Euler(0f, Roll(0f, 360f), 0f));
                Transform holds = skin.bones.Where(b => b.name.StartsWith("Spine") || b.name.StartsWith("Shoulder") || b.name == "Hips" || b.name.StartsWith("Arm") || b.name.StartsWith("Thigh")).OrderBy(b => Vector3.Distance(b.position, hit.point)).First();
                one.transform.SetParent(holds, true);
                grown.Add(look);
            }
            UnityEngine.Object.DestroyImmediate(surface.gameObject);
            UnityEngine.Object.DestroyImmediate(mesh);
            return grown.ToArray();
        }

        // ---- bodies ----

        /// <summary>How thick each part of an animal is, measured on its own skin.</summary>
        internal class Shape
        {
            readonly SkinnedMeshRenderer skin;
            readonly Vector3[] points;
            readonly string[] owner;

            public Shape(SkinnedMeshRenderer of)
            {
                skin = of;
                var mesh = new Mesh();
                of.BakeMesh(mesh, true);
                points = mesh.vertices.Select(of.transform.TransformPoint).ToArray();
                UnityEngine.Object.DestroyImmediate(mesh);
                var names = of.bones.Select(b => b.name).ToArray();
                owner = of.sharedMesh.boneWeights.Select(w => names[w.boneIndex0]).ToArray();
            }

            public CapsuleCollider Part(string name, Transform parent, Transform from, Transform to, params string[] owners)
            {
                var mine = points.Where((p, i) => owners.Contains(owner[i])).ToArray();
                if (mine.Length == 0) throw new InvalidOperationException(skin.name + " has nothing on " + string.Join(", ", owners));
                Vector3 a = from.position, b = to != null && to != from ? to.position : mine.Aggregate(Vector3.zero, (sum, p) => sum + p) / mine.Length;
                Vector3 along = b - a;
                float Away(Vector3 p) => Vector3.Distance(p, a + along * Mathf.Clamp01(Vector3.Dot(p - a, along) / along.sqrMagnitude));
                var thick = mine.Select(Away).OrderBy(d => d).ToArray();
                float radius = thick[(int)(thick.Length * 0.6f)];
                LamplighterSetup.Between(name, parent, a, b, radius);
                return parent.Find(name).GetComponent<CapsuleCollider>();
            }
        }

        internal static GameObject Animal(string path, Transform parent, Dictionary<string, Material> wears, params string[] looping)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path) ?? throw new FileNotFoundException("Run ArtSource/Blender/monsters.py first", path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.importBlendShapeNormals = ModelImporterNormals.None;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                clip.loopTime = looping.Contains(clip.name);
            }
            importer.clipAnimations = clips;
            Dress(importer, wears);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            var animator = model.TryGetComponent(out Animator existing) ? existing : model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.updateWhenOffscreen = true;
            return model;
        }

        internal static void Dress(ModelImporter importer, Dictionary<string, Material> wears)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var pair in wears) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            importer.SaveAndReimport();
        }

        internal static AnimationClip Clip(string path, string name) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == name)
            ?? throw new InvalidOperationException(path + " has no " + name);

        // ---- what they wear ----

        /// <summary>They give the light back that falls into them.</summary>
        internal static Material Eyes(string name, float glow, string folder = Folder)
        {
            var eyes = PellLakeArt.MaterialAt(folder + "/" + name + ".mat", Shader.Find("Drawdown/Lifelike"));
            eyes.SetColor("_Tint", new Color(0.05f, 0.06f, 0.05f));
            eyes.SetFloat("_Smoothness", 0.85f);
            eyes.SetColor("_Emission", EyeShine);
            eyes.SetFloat("_Glow", glow);
            Finish(eyes, false);
            return eyes;
        }

        /// <summary>How strong the thin line of light is that stands round what hunts, against the dark.</summary>
        internal const float Rim = 1.2f;

        internal static Material Painted(string name, float smoothness, Color? tint = null, string folder = Folder)
        {
            string file = folder + "/" + name;
            if (AssetImporter.GetAtPath(file + "_Normal.jpg") is TextureImporter bumps && bumps.textureType != TextureImporterType.NormalMap)
            {
                bumps.textureType = TextureImporterType.NormalMap;
                bumps.SaveAndReimport();
            }
            var material = PellLakeArt.MaterialAt(file + ".mat", Shader.Find("Drawdown/Lifelike"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file + ".jpg") ?? throw new FileNotFoundException("Run ArtSource/Blender/monsters.py first", file + ".jpg"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file + "_Normal.jpg"));
            material.SetColor("_Tint", tint ?? Color.white);
            material.SetFloat("_Rim", Rim);
            material.SetFloat("_Smoothness", smoothness); // everything that comes out of that lake is wet
            Finish(material, false);
            return material;
        }

        /// <summary>The same grey-green as the ground it lies in.</summary>
        static Material Stone()
        {
            var stone = Painted("Giant", 0.2f, new Color(1.35f, 1.45f, 1.1f));
            stone.SetFloat("_Rim", 0f); // it is not there, until it gets up
            return stone;
        }

        internal static Material Weed()
        {
            string file = Folder + "/Weed";
            var how = (TextureImporter)AssetImporter.GetAtPath(file + ".png");
            if (!how.alphaIsTransparency)
            {
                how.alphaIsTransparency = true;
                how.mipMapsPreserveCoverage = false;
                how.SaveAndReimport();
            }
            var material = PellLakeArt.MaterialAt(file + ".mat", Shader.Find("Drawdown/Lifelike"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file + ".png"));
            material.SetFloat("_Smoothness", 0.5f);
            Finish(material, true);
            return material;
        }

        internal static void Finish(Material material, bool thin)
        {
            material.SetFloat("_Frays", thin ? 1f : 0f);
            material.SetFloat("_Cutoff", thin ? 0.4f : 0f);
            material.SetFloat("_Sides", thin ? (float)CullMode.Off : (float)CullMode.Back);
            material.SetFloat("_World", (float)Town.PellLake);
            material.renderQueue = thin ? (int)RenderQueue.AlphaTest : -1;
            EditorUtility.SetDirty(material);
        }

        // ---- moods ----

        internal static AnimatorController Controller(string name, params (string, AnimatorControllerParameterType)[] values) => ControllerAt(Folder + "/" + name + ".controller", values);

        internal static AnimatorController ControllerAt(string path, params (string, AnimatorControllerParameterType)[] values)
        {
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var (value, type) in values) controller.AddParameter(value, type);
            return controller;
        }

        internal static void AtTheTimeOf(AnimatorState state, string value)
        {
            state.timeParameterActive = true;
            state.timeParameter = value;
        }

        internal static void Mooded(AnimatorController controller, string path, string clip, float seconds, string timedBy, params Enum[] moods)
        {
            var state = controller.layers[0].stateMachine.AddState(clip);
            state.motion = Clip(path, clip);
            if (timedBy != null) AtTheTimeOf(state, timedBy);
            Whenever(controller, state, seconds, moods);
        }

        static void Whenever(AnimatorController controller, AnimatorState state, float seconds, params Enum[] moods)
        {
            foreach (Enum mood in moods)
            {
                var begin = controller.layers[0].stateMachine.AddAnyStateTransition(state);
                begin.hasExitTime = begin.canTransitionToSelf = false;
                begin.hasFixedDuration = true;
                begin.duration = seconds;
                begin.AddCondition(AnimatorConditionMode.Equals, Convert.ToInt32(mood), "Mood");
            }
            EditorUtility.SetDirty(controller);
        }
    }
}
