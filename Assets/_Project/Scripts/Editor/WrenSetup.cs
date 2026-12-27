using System;
using System.Linq;
using OpenIK;
using Unity.Animations.SpringBones;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>Gives the player a body: the Microsoft Rocketbox girl prepared by ArtSource/Blender/people.py, and her recorded moves.</summary>
    public static class WrenSetup
    {
        const string People = "Assets/_Project/Art/People";
        const string ControllerPath = People + "/Wren.controller";
        const string RightFingers = People + "/RightFingers.mask", LeftFingers = People + "/LeftFingers.mask";

        static readonly string[] Borrowed = { "Sneaking", "Fighting", "Climbing", "Stepping" }; // recorded on other bodies

        public static void AddBody(GameObject player)
        {
            PrepareTextures();
            Import("Wren");
            foreach (string moves in Borrowed) Import(moves);
            FolkArt.Moves("F");

            var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(People + "/Wren.fbx"), player.transform);
            body.name = "Wren";
            var animator = body.GetComponent<Animator>();
            animator.runtimeAnimatorController = Moves();
            animator.applyRootMotion = false; // PlayerMotor decides where she goes
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var wren = body.AddComponent<WrenBody>();
            RecorderSetup.Wire(wren, ("hips", animator.GetBoneTransform(HumanBodyBones.Hips)), ("neck", animator.GetBoneTransform(HumanBodyBones.Neck)), ("head", animator.GetBoneTransform(HumanBodyBones.Head)),
                ("back", new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }.Select(animator.GetBoneTransform).Where(b => b != null).ToArray()), ("palm", Palm(animator, true)), ("leftPalm", Palm(animator, false)),
                ("carrier", player.GetComponent<RecorderCarrier>()),
                ("leftToe", animator.GetBoneTransform(HumanBodyBones.LeftToes)), ("rightToe", animator.GetBoneTransform(HumanBodyBones.RightToes)),
                ("face", body.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.sharedMesh.blendShapeCount > 0)));
            Limb(wren, "leftLeg", animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            Limb(wren, "rightLeg", animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            Limb(wren, "rightArm", animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            Limb(wren, "leftArm", animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            LetThingsSwing(animator);
            AddJay(body, wren);
        }

        /// <summary>He is a skin on her bones. Blender has fitted him to them (people.py), so every grip and every seat that was measured for her is right for him.</summary>
        static void AddJay(GameObject body, WrenBody wren)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(People + "/Jay.fbx") ?? throw new System.IO.FileNotFoundException("Run ArtSource/Blender/people.py first", "Jay");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.importBlendShapeNormals = ModelImporterNormals.None;
            foreach (string part in new[] { "Jay_Body", "Jay_Head" }) Remap(importer, part, Cloth(part, part.EndsWith("Head") ? 0.26f : 0.12f));
            Remap(importer, "Satchel", Canvas());
            importer.SaveAndReimport();

            var hers = body.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.blendShapeCount).ToArray();
            var bones = new System.Collections.Generic.Dictionary<string, Transform>();
            var rests = new System.Collections.Generic.Dictionary<string, Matrix4x4>();
            foreach (SkinnedMeshRenderer one in hers)
                for (int i = 0; i < one.bones.Length; i++)
                {
                    bones[one.bones[i].name] = one.bones[i];
                    rests[one.bones[i].name] = one.sharedMesh.bindposes[i];
                }
            var his = AssetDatabase.LoadAssetAtPath<GameObject>(People + "/Jay.fbx").GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.blendShapeCount).Select(skin =>
            {
                var it = new GameObject(skin.name + " (Jay)").AddComponent<SkinnedMeshRenderer>();
                it.transform.SetParent(body.transform, false);
                it.sharedMesh = skin.sharedMesh;
                it.sharedMaterials = skin.sharedMaterials;
                Matrix4x4[] rest = skin.sharedMesh.bindposes;
                it.bones = skin.bones.Select((bone, i) =>
                {
                    if (!bones.TryGetValue(bone.name, out Transform same)) throw new System.InvalidOperationException("She has no " + bone.name);
                    Vector3 apart = rest[i].inverse.GetColumn(3) - rests[bone.name].inverse.GetColumn(3);
                    float turned = Quaternion.Angle(rest[i].rotation, rests[bone.name].rotation);
                    if (apart.magnitude > 0.005f || turned > 1f) throw new System.InvalidOperationException($"His {bone.name} is {apart.magnitude:0.000} m and {turned:0.0} degrees away from hers");
                    return same;
                }).ToArray();
                SkinnedMeshRenderer like = hers.FirstOrDefault(h => h.sharedMesh.blendShapeCount > 0 == skin.sharedMesh.blendShapeCount > 0) ?? hers[0];
                it.rootBone = like.rootBone;
                it.localBounds = like.localBounds;
                it.updateWhenOffscreen = like.updateWhenOffscreen;
                return it;
            }).ToArray();
            RecorderSetup.Wire(body.AddComponent<Skins>(), ("body", wren), ("hers", hers), ("his", his));
        }

        /// <summary>A point in one of her palms: right runs along her knuckles, forward to her fingertips.</summary>
        static Transform Palm(Animator animator, bool rightHand)
        {
            Transform hand = animator.GetBoneTransform(rightHand ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Vector3 index = animator.GetBoneTransform(rightHand ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal).position;
            Vector3 little = animator.GetBoneTransform(rightHand ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal).position;
            Vector3 knuckles = (index + little) / 2f;
            Vector3 fingers = (knuckles - hand.position).normalized;
            Vector3 across = Vector3.ProjectOnPlane(little - index, fingers).normalized;
            Vector3 inside = Vector3.Cross(across, fingers) * (rightHand ? 1f : -1f);

            var palm = new GameObject(rightHand ? "Palm" : "Left palm").transform;
            palm.SetParent(hand, false);
            palm.SetPositionAndRotation(Vector3.Lerp(hand.position, knuckles, 0.85f) + inside * 0.028f, Quaternion.LookRotation(fingers, -inside));
            return palm;
        }

        static void Limb(WrenBody wren, string field, Animator animator, params HumanBodyBones[] bones)
        {
            var joints = bones.Select(animator.GetBoneTransform).ToArray();
            var holder = new GameObject(ObjectNames.NicifyVariableName(field)).transform;
            holder.SetParent(wren.transform, false);
            var goal = new GameObject("Goal").transform;
            var pole = new GameObject("Bend towards").transform;
            goal.SetParent(holder, false);
            pole.SetParent(holder, false);

            var solver = holder.gameObject.AddComponent<TwoBoneIKSolver>();
            solver.UpdateMode = UpdateMode.Manual;
            solver.Target = goal;
            RecorderSetup.Wire(solver, ("chainJoints", joints));
            solver.AddPole(joints[1], pole);

            var target = new SerializedObject(wren);
            var limb = target.FindProperty(field);
            limb.FindPropertyRelative("solver").objectReferenceValue = solver;
            limb.FindPropertyRelative("start").objectReferenceValue = joints[0];
            limb.FindPropertyRelative("bend").objectReferenceValue = joints[1];
            limb.FindPropertyRelative("end").objectReferenceValue = joints[2];
            limb.FindPropertyRelative("goal").objectReferenceValue = goal;
            limb.FindPropertyRelative("pole").objectReferenceValue = pole;
            target.ApplyModifiedPropertiesWithoutUndo();
        }

        static void LetThingsSwing(Animator animator)
        {
            var parts = animator.GetBoneTransform(HumanBodyBones.Hips).GetComponentsInChildren<Transform>().ToDictionary(t => t.name);
            var back = new GameObject("Back (her hair rests on it)").AddComponent<SpringSphereCollider>();
            back.transform.SetParent(animator.GetBoneTransform(HumanBodyBones.UpperChest), false);
            back.transform.position = animator.GetBoneTransform(HumanBodyBones.Neck).position + new Vector3(0f, -0.09f, 0.015f);
            back.radius = 0.115f;

            // Her head bobs about as fast as loose hair swings, so without limits it would whip about when she runs.
            Vector3 behind = -animator.transform.forward;
            foreach (string name in new[] { "Ponytail1", "Ponytail2", "Ponytail3" })
                Spring(parts[name], 1200f, 0.2f, behind, outwards: 22f, inwards: 5f, sideways: 15f, back);
            Spring(parts["Satchel"], 900f, 0.16f, behind - animator.transform.right, outwards: 11f, inwards: 1f, sideways: 7f);

            var swing = animator.gameObject.AddComponent<SpringManager>();
            swing.simulationFrameRate = 0; // follow the real frame rate
            swing.collideWithGround = false;
            swing.enableLengthLimits = false;
            animator.gameObject.AddComponent<Slipstream>();
        }

        internal static void Spring(Transform bone, float stiffness, float drag, Vector3 outside, float outwards, float inwards, float sideways, params SpringSphereCollider[] restsOn)
        {
            Transform next = bone.Cast<Transform>().First(t => t.GetComponent<SpringBonePivot>() == null);
            Vector3 along = (next.position - bone.position).normalized;
            Vector3 inside = -Vector3.ProjectOnPlane(outside, along).normalized;
            var pivot = new GameObject(bone.name + "_Pivot", typeof(SpringBonePivot)).transform;
            pivot.SetParent(bone.parent, false);
            pivot.SetPositionAndRotation(bone.position, Quaternion.LookRotation(inside, Vector3.Cross(inside, -along)));

            var spring = bone.gameObject.AddComponent<SpringBone>();
            spring.stiffnessForce = stiffness;
            spring.dragForce = drag;
            spring.springForce = Vector3.zero;
            spring.radius = 0.02f;
            spring.pivotNode = pivot;
            spring.yAngleLimits = new AngleLimits { active = true, min = -sideways, max = sideways };
            spring.zAngleLimits = new AngleLimits { active = true, min = -inwards, max = outwards };
            spring.sphereColliders = restsOn;
            spring.capsuleColliders = Array.Empty<SpringCapsuleCollider>();
            spring.panelColliders = Array.Empty<SpringPanelCollider>();
        }

        // ---- her moves ----

        static AnimatorController Moves()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Crouching", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Fidget", AnimatorControllerParameterType.Int);
            controller.AddParameter(new AnimatorControllerParameter { name = "Way", type = AnimatorControllerParameterType.Float, defaultFloat = 1f }); // -1 while she walks backwards
            controller.AddParameter("LookAround", AnimatorControllerParameterType.Trigger);

            // Each step was recorded at its own speed. Played a little faster or slower, it matches how fast she really travels.
            var standing = Blend(controller, "Standing", ("Wren", "Idle", 0f, 1f), ("Wren", "WalkSlow", 0.86f, 1f), ("Wren", "Walk", 1.25f, 1f),
                ("Wren", "WalkFast", 1.7f, 1.7f / 1.48f), ("Wren", "Jog", 3f, 1f), ("Wren", "Run", 5f, 5f / 4.97f));
            var crouching = Blend(controller, "Crouching", ("Sneaking", "CrouchIdle", 0f, 1f), ("Sneaking", "CrouchWalk", 1f, 1.5f));
            standing.speedParameterActive = crouching.speedParameterActive = true;
            standing.speedParameter = crouching.speedParameter = "Way";
            crouching.iKOnFeet = true; // recorded on another body, so her feet need to be told where they were
            controller.layers[0].stateMachine.defaultState = standing;
            // Backwards, with her eyes on something. Somebody really did this, so it is not her walk played the wrong way round.
            controller.AddParameter("Backing", AnimatorControllerParameterType.Bool);
            var backing = Blend(controller, "Backing", ("Wren", "Idle", 0f, 1f), ("Stepping", "BackWalk", 0.66f, 1f), ("Stepping", "BackRun", 1.7f, 0.97f), ("Stepping", "BackRun", 2.7f, 1.54f));
            backing.iKOnFeet = true;
            Go(standing, backing, 0.16f, (AnimatorConditionMode.If, "Backing", 0f), (AnimatorConditionMode.IfNot, "Limping", 0f));
            Go(backing, standing, 0.16f, (AnimatorConditionMode.IfNot, "Backing", 0f));
            Go(backing, crouching, 0.28f, (AnimatorConditionMode.If, "Crouching", 0f));
            Go(standing, crouching, 0.28f, (AnimatorConditionMode.If, "Crouching", 0f));
            Go(crouching, standing, 0.28f, (AnimatorConditionMode.IfNot, "Crouching", 0f));

            // The same way of sitting as everybody else in town has, recorded on somebody of her height.
            controller.AddParameter("Riding", AnimatorControllerParameterType.Bool);
            var riding = controller.layers[0].stateMachine.AddState("Riding");
            riding.motion = FolkArt.Move("F", "Sit");
            var sitsDown = controller.layers[0].stateMachine.AddAnyStateTransition(riding);
            sitsDown.AddCondition(AnimatorConditionMode.If, 0f, "Riding");
            sitsDown.hasExitTime = sitsDown.canTransitionToSelf = false;
            sitsDown.hasFixedDuration = true;
            sitsDown.duration = 0.2f;
            Go(riding, standing, 0.25f, (AnimatorConditionMode.IfNot, "Riding", 0f));

            // With a hurt leg she walks as somebody did who had one, and out of breath she stands with her hands on her knees.
            controller.AddParameter("Limping", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Winded", AnimatorControllerParameterType.Bool);
            var limping = Blend(controller, "Limping", ("Wren", "Idle", 0f, 1f), ("Wren", "Limp", 1.06f, 1f), ("Wren", "LimpRun", 2.45f, 1f), ("Wren", "LimpRun", 3.4f, 3.4f / 2.45f));
            limping.speedParameterActive = true;
            limping.speedParameter = "Way";
            Go(standing, limping, 0.3f, (AnimatorConditionMode.If, "Limping", 0f));
            Go(backing, limping, 0.3f, (AnimatorConditionMode.If, "Limping", 0f));
            Go(limping, crouching, 0.28f, (AnimatorConditionMode.If, "Crouching", 0f));
            Go(limping, standing, 0.4f, (AnimatorConditionMode.IfNot, "Limping", 0f));
            var winded = controller.layers[0].stateMachine.AddState("Winded");
            winded.motion = Clip("Wren", "OutOfBreath");
            foreach (var upright in new[] { standing, limping }) Go(upright, winded, 0.5f, (AnimatorConditionMode.If, "Winded", 0f));
            Go(winded, crouching, 0.28f, (AnimatorConditionMode.If, "Crouching", 0f));
            Go(winded, standing, 0.3f, (AnimatorConditionMode.IfNot, "Winded", 0f));
            Fight(controller, standing, limping);

            for (int i = 0; i < 2; i++)
            {
                var look = controller.layers[0].stateMachine.AddState("Look around " + (i + 1));
                look.motion = Clip("Wren", "LookAround" + (i + 1));
                Go(standing, look, 0.4f, (AnimatorConditionMode.If, "LookAround", 0f), (AnimatorConditionMode.Equals, "Fidget", i));
                Go(look, standing, 0.2f, (AnimatorConditionMode.Greater, "Speed", 0.12f));
                Go(look, crouching, 0.28f, (AnimatorConditionMode.If, "Crouching", 0f));
                var done = look.AddTransition(standing);
                done.hasExitTime = true;
                done.exitTime = 0.9f;
                done.hasFixedDuration = true;
                done.duration = 0.4f;
            }

            controller.AddLayer("Right hand");
            controller.AddLayer("Left hand");
            var layers = controller.layers;
            layers[0].iKPass = true;
            for (int hand = 1; hand <= 2; hand++)
            {
                layers[hand].avatarMask = hand == 1 ? Fingers(RightFingers, AvatarMaskBodyPart.RightFingers) : Fingers(LeftFingers, AvatarMaskBodyPart.LeftFingers);
                layers[hand].defaultWeight = 0f;
                var closed = layers[hand].stateMachine.AddState("Grip");
                closed.motion = Clip("Wren", "Grip");
                closed.mirror = hand == 2;
            }
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>What takes the whole of her. Her motor says how far through it she is, so that her body is where the game thinks it is.</summary>
        static void Fight(AnimatorController controller, AnimatorState standing, AnimatorState limping)
        {
            controller.AddParameter("Take", AnimatorControllerParameterType.Int);
            controller.AddParameter("Share", AnimatorControllerParameterType.Float);
            var machine = controller.layers[0].stateMachine;
            void Whole(WrenBody.Take take, string file, string clip, float begins, float ends, bool timed = true)
            {
                var state = machine.AddState(take.ToString());
                state.motion = Clip(file, clip);
                state.iKOnFeet = true;
                state.timeParameterActive = timed;
                state.timeParameter = timed ? "Share" : "";
                var begin = machine.AddAnyStateTransition(state);
                begin.AddCondition(AnimatorConditionMode.Equals, (int)take, "Take");
                begin.hasExitTime = begin.canTransitionToSelf = false;
                begin.hasFixedDuration = true;
                begin.duration = begins;
                Go(state, limping, ends, (AnimatorConditionMode.Equals, "Take", 0f), (AnimatorConditionMode.If, "Limping", 0f));
                Go(state, standing, ends, (AnimatorConditionMode.Equals, "Take", 0f), (AnimatorConditionMode.IfNot, "Limping", 0f));
            }
            Whole(WrenBody.Take.Climb, "Climbing", "ClimbUp", 0.09f, 0.16f);
            Whole(WrenBody.Take.Roll, "Fighting", "Roll", 0.05f, 0.18f);
            Whole(WrenBody.Take.Down, "Climbing", "KnockedDown", 0.05f, 0.2f);
            Whole(WrenBody.Take.GetUp, "Climbing", "GetUp", 0f, 0.25f); // it begins where the other one ends
            Whole(WrenBody.Take.Held, "Climbing", "Held", 0.16f, 0.25f, false);
            Whole(WrenBody.Take.Jab, "Fighting", "Jab", 0.06f, 0.28f);
            Whole(WrenBody.Take.Cross, "Fighting", "Cross", 0.06f, 0.25f);
            Whole(WrenBody.Take.Hook, "Climbing", "Hook", 0.07f, 0.25f);
            Whole(WrenBody.Take.Kick, "Fighting", "Kick", 0.07f, 0.22f);
            Whole(WrenBody.Take.JumpUp, "Fighting", "JumpUp", 0.05f, 0.14f);
            Whole(WrenBody.Take.InTheAir, "Fighting", "InTheAir", 0.18f, 0.14f, false);
            Whole(WrenBody.Take.Land, "Fighting", "Land", 0.06f, 0.2f);
        }

        static AnimatorState Blend(AnimatorController controller, string name, params (string file, string clip, float speed, float pace)[] steps)
        {
            var state = controller.CreateBlendTreeInController(name, out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.children = steps.Select(s => new ChildMotion { motion = Clip(s.file, s.clip), threshold = s.speed, timeScale = s.pace }).ToArray();
            return state;
        }

        internal static void Go(AnimatorState from, AnimatorState to, float seconds, params (AnimatorConditionMode mode, string name, float value)[] when)
        {
            var way = from.AddTransition(to);
            way.hasExitTime = false;
            way.hasFixedDuration = true;
            way.duration = seconds;
            foreach (var (mode, name, value) in when) way.AddCondition(mode, value, name);
        }

        static AvatarMask Fingers(string path, AvatarMaskBodyPart these)
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, path);
            }
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, part == these);
            EditorUtility.SetDirty(mask);
            return mask;
        }

        internal static AnimationClip Clip(string file, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(People + "/" + file + ".fbx").OfType<AnimationClip>().First(c => c.name == name);

        // ---- files from Blender ----

        static void Import(string model)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(People + "/" + model + ".fbx");
            if (importer == null) throw new System.IO.FileNotFoundException("Run ArtSource/Blender/people.py first", model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            FolkArt.Measure(importer);
            importer.importBlendShapeNormals = ModelImporterNormals.None;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.animationRotationError = 0.1f;
            importer.animationPositionError = 0.1f;
            Remap(importer, "Wren_Body", Cloth("Wren_Body", 0.12f));
            Remap(importer, "Wren_Head", Cloth("Wren_Head", 0.26f));
            Remap(importer, "Satchel", Canvas());

            var clips = importer.defaultClipAnimations.Where(clip => !clip.name.EndsWith("AtRest")).ToArray();
            foreach (var clip in clips)
            {
                clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                clip.loopTime = model == "Fighting" || model == "Climbing" ? clip.name == "InTheAir" || clip.name == "Held" : !clip.name.StartsWith("LookAround");
                // Turning and bobbing stay in the pose; only the distance travelled is taken out, because the motor adds it.
                bool travels = clip.name.StartsWith("Walk") || clip.name.StartsWith("Limp") || clip.name == "Jog" || clip.name == "Run";
                clip.lockRootRotation = clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = clip.keepOriginalPositionXZ = !travels;
            }
            if (Borrowed.Contains(model) && model != "Stepping")
                foreach (var clip in clips)
                {
                    clip.rotationOffset = 180f;   // that library faces the other way
                    clip.heightOffset = 0.041f;   // and its ankles are higher off the ground than hers, so bring her down
                }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        static void Remap(ModelImporter importer, string name, Material material) =>
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);

        static Material Cloth(string name, float smoothness)
        {
            var material = PellLakeArt.MaterialAt(People + "/" + name + ".mat", Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(People + "/" + name + ".png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(People + "/" + name + "_Normal.png"));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale", 0.8f);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Canvas()
        {
            // As for Bosun, brush marks would crawl over something that bends, so its paint is plain.
            var material = PellLakeArt.MaterialAt(People + "/Satchel.mat", Shader.Find("Drawdown/Painted"));
            material.SetColor("_Tint", new Color(1.12f, 1.12f, 1.12f));
            material.SetFloat("_Brush", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PrepareTextures()
        {
            foreach (string part in new[] { "Wren_Body", "Wren_Head", "Jay_Body", "Jay_Head" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(People + "/" + part + "_Normal.png");
                if (importer.textureType == TextureImporterType.NormalMap) continue;
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
        }
    }
}
