using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>The Authority's men: where they stand, and the fires they stand round.</summary>
    public static class WatchSetup
    {
        const string ControllerPath = "Assets/_Project/Art/People/Folk/Guard.controller";
        const float Round = 3.1f, Seen = 190f;

        public static void Add(Transform parent, GameObject wren)
        {
            Physics.SyncTransforms();
            var moves = Moves();
            var county = Land.Roads.First(r => r.Name == "County road");
            Vector2 Along(string road, float share)
            {
                var it = Land.Roads.First(r => r.Name == road);
                Vector3 at = CountrySetup.On(it, it.Length * share).Item1;
                return new Vector2(at.x, at.z);
            }
            Vector2 End(float from)
            {
                Vector3 at = CountrySetup.On(county, from).Item1;
                return new Vector2(at.x, at.z);
            }
            // Where the roads are closed, and on the two that lead round the lake.
            Post(parent, wren, moves, "West end of the county road", End(24f), 2);
            Post(parent, wren, moves, "East end of the county road", End(county.Length - 24f), 2);
            Post(parent, wren, moves, "North shore road", Along("North shore road", 0.5f), 3);
            Post(parent, wren, moves, "Dam road", Along("Dam road", 0.55f), 2);
            Post(parent, wren, moves, "Logging track", Along("Logging track", 0.5f), 3);
        }

        static void Post(Transform parent, GameObject wren, RuntimeAnimatorController moves, string name, Vector2 near, int men)
        {
            var root = GreyboxStreetBuilder.Group("Watch, " + name, parent);
            Vector3 fire = HuntSetup.Room(near, 4f, 3.6f);
            Transform burning = GreyboxStreetBuilder.Group("What burns", root);
            Transform drum = PlacesSetup.Thing("Drum", burning, fire, 40f);
            var lit = new GameObject("Fire").transform;
            lit.SetParent(burning, false);
            lit.position = fire + Vector3.up * 0.86f;
            var glow = lit.gameObject.AddComponent<Light>();
            glow.color = new Color(1f, 0.52f, 0.20f);
            glow.intensity = 11f;
            glow.range = 13f;
            glow.shadows = LightShadows.None;
            glow.transform.position += Vector3.up * 0.5f;
            var flames = WeaponSetup.Flames(lit.gameObject, 0.13f, 7f, 0.75f, 1.25f, Town.PellLake);
            flames.transform.localPosition = Vector3.down * 0.56f; // in the drum, not over it
            flames.gameObject.SetActive(true);
            var crackle = RecorderSetup.Source("Crackle", lit, 2f, 26f, 0.5f);
            RecorderSetup.Wire(lit.gameObject.AddComponent<WatchFire>(), ("glow", glow), ("crackle", crackle), ("burns", RecorderSetup.Sound("Nature/Fire")));
            PlacesSetup.Asleep(burning.gameObject, Seen); // both at once: from far away one would see a fire without its drum

            for (int i = 0; i < men; i++)
            {
                // Two or three stations each: by the fire, and a little way off along the road, looking out.
                float turn = (i * 360f / men + 20f) * Mathf.Deg2Rad;
                Vector3 By(float angle, float far) => On(fire + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * far);
                Vector3 warm = By(turn, 1.35f), out_ = By(turn + 0.35f, Round + i * 1.2f), back = By(turn + 1.1f, Round + 1.4f);
                var stands = new[]
                {
                    new Pose(warm, Quaternion.LookRotation(Level(fire - warm))),
                    new Pose(out_, Quaternion.LookRotation(Level(out_ - fire))),
                    new Pose(back, Quaternion.LookRotation(Level(back - fire)))
                };
                Man(root, wren, moves, "Guard " + (i + 1) + ", " + name, stands, drum, i);
            }
        }

        static void Man(Transform parent, GameObject wren, RuntimeAnimatorController moves, string name, Pose[] stands, Transform fire, int number)
        {
            var it = new GameObject(name) { layer = Townsperson.Layer };
            it.transform.SetParent(parent, false);
            var seen = FolkArt.Person("Guard", false, it.transform);
            seen.layer = Townsperson.Layer;
            seen.GetComponent<Animator>().runtimeAnimatorController = moves;
            seen.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullUpdateTransforms; // whoever falls behind her back lies there when she turns round
            seen.transform.localScale = Vector3.one * (1f + 0.025f * ((number * 7) % 3 - 1));
            var solid = it.AddComponent<CapsuleCollider>();
            solid.radius = 0.25f;
            solid.height = 1.82f;
            solid.center = Vector3.up * 0.93f;
            it.AddComponent<InTheRoad>().Configure(90f, 0.35f);
            GroundShade.Under(seen.transform, new Vector2(0.95f, 0.85f), 0.5f, Town.PellLake);

            var lamp = new GameObject("Lamp on his chest").AddComponent<Light>();
            lamp.transform.SetParent(seen.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.UpperChest) ?? seen.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Chest), false);
            lamp.transform.SetPositionAndRotation(seen.transform.position + new Vector3(0.12f, 1.38f, 0.24f), Quaternion.Euler(12f, 0f, 0f));
            lamp.type = LightType.Spot;
            lamp.color = new Color(0.86f, 0.93f, 1f);
            lamp.intensity = 9f;
            lamp.range = 19f;
            lamp.spotAngle = 46f;
            lamp.innerSpotAngle = 14f;
            lamp.shadows = LightShadows.None;

            var voice = RecorderSetup.Source("Boots and voice", it.transform, 2f, 38f, 0.9f);
            voice.transform.localPosition = Vector3.up;
            Object[] Some(string sound, int from, int count) => Enumerable.Range(from, count).Select(i => (Object)RecorderSetup.Sound(sound + i)).ToArray();
            var guard = it.AddComponent<Guard>();
            guard.Configure(wren.GetComponent<PlayerMotor>(), stands, fire);
            RecorderSetup.Wire(guard, ("shown", seen), ("lamp", lamp), ("voice", voice), ("steps", Some("Steps/Road", 1, 6)), ("hits", Some("Fighting/Punch", 1, 4)), ("falls", Some("Fighting/BodyFall", 1, 3)),
                ("calls", RecorderSetup.Sound("Story/WalkieOn")));
        }

        static Vector3 Level(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up).normalized;

        static Vector3 On(Vector3 at) => Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore) ? hit.point : at;

        /// <summary>He stands, walks and runs like the other men; the blow, the wince and the fall are Wren's own moves laid over him.</summary>
        static AnimatorController Moves()
        {
            FolkArt.Moves("M");
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Does", AnimatorControllerParameterType.Int);
            var going = controller.CreateBlendTreeInController("Going", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.children = new[]
            {
                new ChildMotion { motion = FolkArt.Move("M", "Idle"), threshold = 0f, timeScale = 1f },
                new ChildMotion { motion = FolkArt.Move("M", "Walk"), threshold = 1.36f, timeScale = 1f },
                new ChildMotion { motion = FolkArt.Move("M", "Run"), threshold = 4.7f, timeScale = 4.7f / 5.68f }
            };
            var machine = controller.layers[0].stateMachine;
            machine.defaultState = going;
            foreach (var (does, name, motion, into, comesBack) in new[]
            {
                (1, "Looks round", FolkArt.Move("M", "LookAround"), 0.45f, true), (2, "Strikes", WrenSetup.Clip("Climbing", "Hook"), 0.08f, true), (3, "Winces", WrenSetup.Clip("Fighting", "Hurt"), 0.06f, true),
                (4, "Falls", WrenSetup.Clip("Fighting", "Fall"), 0.08f, false), (5, "Is thrown", WrenSetup.Clip("Climbing", "KnockedDown"), 0.05f, false)
            })
            {
                var state = machine.AddState(name);
                state.motion = motion;
                state.iKOnFeet = does == 2;
                var begin = machine.AddAnyStateTransition(state);
                begin.hasExitTime = begin.canTransitionToSelf = false;
                begin.hasFixedDuration = true;
                begin.duration = into;
                begin.AddCondition(AnimatorConditionMode.Equals, does, "Does");
                if (comesBack) WrenSetup.Go(state, going, does == 1 ? 0.4f : 0.2f, (AnimatorConditionMode.Equals, "Does", 0f));
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }
    }
}
