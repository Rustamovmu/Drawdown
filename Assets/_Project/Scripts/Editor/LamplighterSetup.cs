using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using Unity.Animations.SpringBones;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Drawdown.EditorTools
{
    /// <summary>Sets the Lamplighter walking its rounds in Old Pell, with a map of where it can go.</summary>
    public static class LamplighterSetup
    {
        const string Model = "Lamplighter";
        const string ControllerPath = "Assets/_Project/Art/PellLake/Lamplighter.controller";
        const string MapPath = "Assets/_Project/Scenes/OldPell_NavMesh.asset";
        const float BesideTheLamp = 1.3f;
        static readonly Color Green = new Color(0.45f, 1f, 0.72f);
        static readonly Color Deep = new Color(0.17f, 1f, 0.48f);

        /// <summary>The rounds it walks in Old Pell, there and back.</summary>
        public static Vector3[] Rounds { get; private set; }

        public static NavMeshSurface Map { get; private set; }

        public static void Add(Transform parent, GameObject wren, float lakebed)
        {
            // Only the old village: it does not climb up to the houses where people still live.
            Map = DrawMap(parent, new Bounds(new Vector3(0f, lakebed + 1.5f, 172f), new Vector3(76f, 6f, 94f)), MapPath);

            Rounds = ThereAndBack(GreyboxStreetBuilder.OldPellLamps.Select((lamp, i) => new Vector3(lamp.x + (i % 2 == 0 ? -BesideTheLamp : BesideTheLamp), lakebed, lamp.z - 0.6f)));
            var step = RecorderSetup.MadeIn(Town.LowTown, RecorderSetup.Cue("LamplighterStep", "THE TALL ONE", 22f, "Lamplighter/Step1", "Lamplighter/Step2", "Lamplighter/Step3"));

            var it = new GameObject("Lamplighter");
            it.transform.SetParent(parent, false);
            it.transform.SetPositionAndRotation(Rounds[2], Quaternion.Euler(0f, 180f, 0f));
            var mind = it.AddComponent<Lamplighter>();
            it.AddComponent<InTheRoad>().Configure(160f, 0.5f, 50f);
            mind.Configure(wren.transform, step, Rounds);

            var model = PellLakeArt.PlaceAnimated(Model, it.transform, "Idle", "Walk", "Hunt", "Listen", "Search");
            var body = model.GetComponentInChildren<SkinnedMeshRenderer>();
            body.sharedMaterials = body.sharedMaterials.Select(LampMaterial).ToArray();
            body.updateWhenOffscreen = true;
            var animator = model.TryGetComponent(out Animator existing) ? existing : model.AddComponent<Animator>();
            animator.runtimeAnimatorController = Moves();
            animator.applyRootMotion = false; // its mind decides where it goes
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            LetThingsSwing(model);

            // On the last bone, not on the lantern's own: a spring takes the middle of all a bone's children for its end.
            Transform lantern = Bone(model, "LampEnd");
            var flame = new GameObject("Flame").AddComponent<Light>();
            flame.transform.SetParent(lantern, false);
            flame.transform.position = lantern.position + it.transform.forward * 0.42f; // held out a little, or it would light up nothing but its own ribs
            flame.type = LightType.Point;
            flame.color = Green;
            flame.shadows = LightShadows.Soft;

            var hum = RecorderSetup.Source("Hum", lantern, 2.5f, 30f, 0.1f);
            hum.clip = RecorderSetup.Sound("Lamplighter/LampHum");
            hum.loop = true;
            hum.playOnAwake = true;
            RecorderSetup.Wire(model.AddComponent<LamplighterBody>(), ("mind", mind), ("body", body), ("flame", flame), ("step", step), ("hum", hum),
                ("feet", RecorderSetup.Source("Feet", it.transform, 6f, 60f, 0.9f)), ("voice", RecorderSetup.Source("Voice", lantern, 7f, 75f, 0.9f)),
                ("notice", RecorderSetup.Sound("Lamplighter/Notice")), ("hunt", RecorderSetup.Sound("Lamplighter/Hunt")), ("take", RecorderSetup.Sound("Lamplighter/Take")), ("breaks", RecorderSetup.Sound("Fighting/LampBreaks")),
                ("embers", WeaponSetup.Particles(it, "Embers", WeaponSetup.Puff("Embers", 0, new Color(0.5f, 2.4f, 1.1f, 1f), true), 0.7f, 1f, 1.2f, 0f)),
                ("back", new[] { "Spine", "Spine1", "Spine2", "Neck" }.Select(b => Bone(model, "Bip01 " + b)).ToArray()),
                ("creaks", Enumerable.Range(1, 3).Select(i => RecorderSetup.Sound("Lamplighter/Creak" + i)).ToArray()));

            CanBeHit(it.transform, model);
            var glass = new GameObject("Glass") { layer = Townsperson.Layer }.AddComponent<SphereCollider>();
            glass.transform.SetParent(lantern, false);
            glass.transform.position = Vector3.Lerp(Bone(model, "Lamp").position, lantern.position, 0.6f) + it.transform.forward * 0.12f;
            glass.isTrigger = true;
            glass.radius = 0.36f / Mathf.Abs(lantern.lossyScale.y); // kinder than the real one: it swings, and her hands shake
            RecorderSetup.Wire(glass.gameObject.AddComponent<Lantern>(), ("mind", mind));
            AddWaking(parent, mind, wren, lakebed);
        }

        /// <summary>Its trunk and its legs, for bullets and bats. Nothing else bumps into them.</summary>
        static void CanBeHit(Transform it, GameObject model)
        {
            Transform waist = Bone(model, "Bip01 Spine"), head = Bone(model, "Bip01 Head");
            Between("Trunk", Bone(model, "Bip01 Spine1"), waist.position, head.position + it.up * 0.15f, 0.30f);
            Between("Legs", it, it.position + it.up * 0.1f, waist.position, 0.30f);
        }

        internal static void Between(string name, Transform parent, Vector3 from, Vector3 to, float radius)
        {
            var part = new GameObject(name) { layer = Townsperson.Layer }.AddComponent<CapsuleCollider>();
            part.transform.SetPositionAndRotation((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, to - from));
            part.transform.SetParent(parent, true);
            part.isTrigger = true;
            float size = Mathf.Abs(part.transform.lossyScale.y);
            part.height = (Vector3.Distance(from, to) + radius) / size;
            part.radius = radius / size;
        }

        // ---- where it can walk ----

        /// <summary>For somebody thin enough for a doorway. Shut doors and whole windows are left out: a door is a matter of time, not a wall.</summary>
        static NavMeshData ThroughDoors(NavMeshSurface surface, Bounds within, int number, int without)
        {
            var away = Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(d => d.transform)
                .Concat(Object.FindObjectsByType<Pane>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(p => p.transform));
            var marked = away.Select(t => new NavMeshBuildMarkup { root = t, ignoreFromBuild = true }).ToList();
            var walls = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(within, ~without, NavMeshCollectGeometry.PhysicsColliders, number, marked, walls);
            var body = NavMesh.GetSettingsByID(0);
            body.agentRadius = 0.3f;
            body.agentClimb = 0.4f;
            body.overrideVoxelSize = true;
            body.voxelSize = 0.06f; // any coarser, and one doorway in five is narrower than it is
            return NavMeshBuilder.BuildNavMeshData(body, walls, within, Vector3.zero, Quaternion.identity);
        }

        internal static NavMeshSurface DrawMap(Transform parent, Bounds within, string path, int number = 0, int without = 0, bool throughDoors = false)
        {
            var surface = new GameObject("Where it can walk").AddComponent<NavMeshSurface>();
            surface.transform.SetParent(parent, false);
            surface.collectObjects = CollectObjects.Volume;
            surface.center = within.center;
            surface.size = within.size;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.defaultArea = number;
            surface.layerMask = ~without;
            Physics.SyncTransforms();
            if (throughDoors) surface.navMeshData = ThroughDoors(surface, within, number, without);
            else surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
            return surface;
        }

        internal static Vector3[] ThereAndBack(System.Collections.Generic.IEnumerable<Vector3> spots)
        {
            var there = spots.Select(OnMap).ToArray();
            return there.Concat(there.Skip(1).Take(there.Length - 2).Reverse()).ToArray();
        }

        static Vector3 OnMap(Vector3 spot)
        {
            if (!NavMesh.SamplePosition(spot, out NavMeshHit hit, 3f, NavMesh.AllAreas)) throw new System.InvalidOperationException("The Lamplighter cannot get to the lamp at " + spot);
            return hit.position;
        }

        // ---- how it looks and moves ----

        internal static Transform Bone(GameObject model, string name) => model.GetComponentsInChildren<Transform>().First(t => t.name == name);

        static Material LampMaterial(Material from)
        {
            if (from.name.StartsWith("Fur"))
            {
                // Black timber: it stands next to its own lamp, and should still be a shape and not a face.
                var timber = PellLakeArt.MaterialAt("Assets/_Project/Art/PellLake/BlackTimber.mat", Shader.Find("Drawdown/Painted"));
                timber.SetColor("_Tint", new Color(0.42f, 0.42f, 0.42f));
                timber.SetFloat("_Brush", 0f);
                timber.SetFloat("_Rim", MonsterSetup.Rim);
                EditorUtility.SetDirty(timber);
                return timber;
            }
            if (from.name.StartsWith("OldGlow")) return PellLakeArt.Lit("LampFlame", Color.black, 0.1f, Deep * 2.2f);
            if (!from.name.StartsWith("Glass")) return from;
            var glass = PellLakeArt.Lit("LampGlass", new Color(0.10f, 0.22f, 0.17f, 0.38f), 0.85f, Deep * 0.30f);
            glass.SetFloat("_Surface", 1f);
            glass.SetFloat("_ZWrite", 0f);
            glass.SetFloat("_SrcBlend", (float)BlendMode.One);
            glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            glass.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            glass.renderQueue = (int)RenderQueue.Transparent;
            return glass;
        }

        static void LetThingsSwing(GameObject model)
        {
            Vector3 behind = -model.transform.parent.forward;
            WrenSetup.Spring(Bone(model, "Lamp"), 20f, 0.08f, -behind, outwards: 60f, inwards: 60f, sideways: 50f);
            foreach (string strip in new[] { "CoatA", "CoatB", "CoatC", "CoatD", "CoatE" })
                for (int i = 1; i <= 3; i++) WrenSetup.Spring(Bone(model, strip + i), 260f, 0.16f, behind, outwards: 40f, inwards: 12f, sideways: 18f);
            foreach (string line in new[] { "LineA", "LineB" })
                for (int i = 1; i <= 3; i++) WrenSetup.Spring(Bone(model, line + i), 200f, 0.08f, behind, outwards: 35f, inwards: 35f, sideways: 35f);
            foreach (var spring in model.GetComponentsInChildren<SpringBone>()) spring.springForce = new Vector3(0f, spring.name == "Lamp" ? -40f : -90f, 0f); // everything hangs

            var swing = model.AddComponent<SpringManager>();
            swing.simulationFrameRate = 0;
            swing.collideWithGround = false;
            swing.enableLengthLimits = false;
        }

        static AnimatorController Moves()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Gait", AnimatorControllerParameterType.Float);
            controller.AddParameter("Pace", AnimatorControllerParameterType.Float);
            controller.AddParameter("Mood", AnimatorControllerParameterType.Int);

            var walking = controller.CreateBlendTreeInController("Walking", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Gait";
            tree.useAutomaticThresholds = false;
            tree.children = new[] { ("Idle", 0f), ("Walk", 1f), ("Hunt", 2f) }
                .Select(m => new ChildMotion { motion = PellLakeArt.Clip(Model, m.Item1), threshold = m.Item2, timeScale = 1f }).ToArray();
            walking.speedParameterActive = true;
            walking.speedParameter = "Pace";
            controller.layers[0].stateMachine.defaultState = walking;

            foreach (var (clip, mood, pace) in new[] { ("Listen", Lamplighter.Mood.Listening, 1.4f), ("Search", Lamplighter.Mood.Searching, 1.1f), ("Take", Lamplighter.Mood.Taking, 1f) })
            {
                var state = controller.layers[0].stateMachine.AddState(clip);
                state.motion = PellLakeArt.Clip(Model, clip);
                state.speed = pace;
                WrenSetup.Go(walking, state, clip == "Take" ? 0.15f : 0.45f, (AnimatorConditionMode.Equals, "Mood", (float)mood));
                WrenSetup.Go(state, walking, 0.35f, (AnimatorConditionMode.NotEqual, "Mood", (float)mood));
            }
            // Whoever is dead does not get up again.
            var machine = controller.layers[0].stateMachine;
            var falling = machine.AddState("Fall");
            falling.motion = PellLakeArt.Clip(Model, "Fall");
            var dies = machine.AddAnyStateTransition(falling);
            dies.AddCondition(AnimatorConditionMode.Equals, (float)Lamplighter.Mood.Dead, "Mood");
            dies.duration = 0.2f;
            dies.hasExitTime = false;
            dies.canTransitionToSelf = false;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---- being caught ----

        static void AddWaking(Transform parent, Lamplighter mind, GameObject wren, float lakebed)
        {
            var shore = new GameObject("Where she wakes").transform;
            shore.SetParent(parent, false);
            shore.SetPositionAndRotation(new Vector3(2f, lakebed + 0.05f, 113f), Quaternion.identity);

            var screen = GameObject.Find("Screen").transform;
            var dark = RecorderSetup.Panel("Dark", screen, Vector2.zero, Vector2.zero);
            dark.anchorMin = Vector2.zero;
            dark.anchorMax = Vector2.one;
            var night = dark.gameObject.AddComponent<Image>();
            night.color = new Color(0.012f, 0.028f, 0.024f);
            night.raycastTarget = false;
            var words = RecorderSetup.Panel("Words", dark, Vector2.zero, new Vector2(900f, 90f));
            Color chalk = new Color32(0xE4, 0xDE, 0xCF, 0xFF);
            var first = RecorderSetup.Lettering("Line 1", words, new Vector2(0f, 26f), new Vector2(900f, 26f), chalk, 0.5f, 1.4f);
            var second = RecorderSetup.Lettering("Line 2", words, new Vector2(0f, -26f), new Vector2(900f, 26f), chalk, 0.5f, 1.4f);
            RecorderSetup.Wire(screen.gameObject.AddComponent<WakeOnTheShore>(), ("lamplighter", mind), ("wren", wren.GetComponent<PlayerMotor>()),
                ("dark", dark.gameObject.AddComponent<CanvasGroup>()), ("words", words.gameObject.AddComponent<CanvasGroup>()), ("shore", shore),
                ("lines", new[] { first, second }));
        }
    }
}
