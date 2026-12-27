using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown.EditorTools
{
    /// <summary>Brings the townspeople and their recorded moves into Unity. Both are made by ArtSource/Blender/townspeople.py.</summary>
    static class FolkArt
    {
        const string Folder = "Assets/_Project/Art/People/Folk";

        /// <summary>Their moves: "M" recorded on a man, "F" on a woman.</summary>
        public static void Moves(string set)
        {
            var importer = Skeleton(Folder + "/Motions" + set + ".fbx");
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = importer.defaultClipAnimations.Where(clip => !clip.name.EndsWith("AtRest")).ToArray();
            foreach (var clip in clips)
            {
                clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                clip.loopTime = clip.name != "Wave" && clip.name != "LookAround" && clip.name != "TouchFace";
                bool travels = clip.name == "Walk" || clip.name == "Run";
                clip.lockRootRotation = clip.keepOriginalOrientation = true;
                clip.lockRootHeightY = clip.keepOriginalPositionY = true;
                clip.lockRootPositionXZ = clip.keepOriginalPositionXZ = !travels;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        public static AnimationClip Move(string set, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(Folder + "/Motions" + set + ".fbx").OfType<AnimationClip>().FirstOrDefault(c => c.name == name)
            ?? throw new InvalidOperationException("Motions" + set + " has no " + name);

        internal static ModelImporter Skeleton(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path) ?? throw new System.IO.FileNotFoundException("Run ArtSource/Blender/townspeople.py first", path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            Measure(importer);
            importer.importBlendShapeNormals = ModelImporterNormals.None;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.animationRotationError = 0.2f;
            importer.animationPositionError = 0.2f;
            return importer;
        }

        /// <summary>
        /// Which bone is which, and how long. Unity finds that out by itself, but keeps the first skeleton it ever measured, so it has to do it again when there is another one in the file.
        /// On a skeleton like these it also lets the bones move apart, and then every other import leaves rubbish in single frames of the moves: a shin of twice its length, a hop of ten centimetres.
        /// </summary>
        internal static void Measure(ModelImporter importer)
        {
            string file = Hash128.Compute(System.IO.File.ReadAllBytes(importer.assetPath)).ToString();
            HumanDescription person = importer.humanDescription;
            if (importer.userData != file || person.human.Length == 0)
            {
                person.human = Array.Empty<HumanBone>();
                person.skeleton = Array.Empty<SkeletonBone>();
                importer.humanDescription = person;
                importer.userData = file;
                importer.SaveAndReimport();
                person = importer.humanDescription;
            }
            person.hasTranslationDoF = false;
            importer.humanDescription = person;
        }

        /// <summary>One of them, standing where they were put, with their own clothes, face and way of moving.</summary>
        public static GameObject Person(string name, bool woman, Transform parent, Town town = Town.PellLake)
        {
            string path = Folder + "/" + name + ".fbx";
            string file = path + Hash128.Compute(System.IO.File.ReadAllBytes(path)) + town;
            // A model that is brought in again takes from those who already stand there what they were told. So it happens once, however many of them there are.
            if (brought.Add(file)) BringIn(name, path, town);
            var it = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            it.name = name;
            var animator = it.GetComponent<Animator>();
            animator.runtimeAnimatorController = Manners(woman ? "F" : "M");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            return it;
        }

        static readonly System.Collections.Generic.HashSet<string> brought = new System.Collections.Generic.HashSet<string>();

        static void BringIn(string name, string path, Town town)
        {
            // The pictures first: importing them would make the model's importer forget what it has just been told.
            var clothes = new[] { "body", "head", "opacity", "glasses", "helmet", "equipment" }.ToDictionary(part => name + "_" + part, part => Clothes(name, part, town));
            var importer = Skeleton(path);
            importer.importAnimation = false;
            foreach (var pair in clothes)
                if (pair.Value != null) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            importer.SaveAndReimport();
        }

        static Material Clothes(string name, string part, Town town)
        {
            string file = Folder + "/" + name + "_" + part;
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(file + ".jpg");
            bool thin = picture == null;
            if (thin) picture = AssetDatabase.LoadAssetAtPath<Texture2D>(file + ".png");
            if (picture == null) return null;
            var bumps = AssetImporter.GetAtPath(file + "_Normal.jpg") as TextureImporter;
            if (bumps != null && bumps.textureType != TextureImporterType.NormalMap)
            {
                bumps.textureType = TextureImporterType.NormalMap;
                bumps.SaveAndReimport();
            }
            if (thin)
            {
                var how = (TextureImporter)AssetImporter.GetAtPath(file + ".png");
                if (!how.alphaIsTransparency || how.mipMapsPreserveCoverage)
                {
                    how.alphaIsTransparency = true;
                    how.mipMapsPreserveCoverage = false; // the shader covers each pixel as far as the strands do; keeping them solid makes patches
                    how.SaveAndReimport();
                }
            }
            var material = PellLakeArt.MaterialAt(file + ".mat", Shader.Find("Drawdown/Lifelike"));
            material.SetTexture("_BaseMap", picture);
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file + "_Normal.jpg"));
            material.SetFloat("_Bumps", part == "head" ? 0.8f : 1f);
            material.SetFloat("_Smoothness", part == "head" ? 0.38f : part == "helmet" || part == "glasses" ? 0.62f : part == "equipment" ? 0.4f : 0.16f);
            material.SetFloat("_Skin", part == "head" ? 0.7f : 0f);
            material.SetFloat("_Frays", thin ? 1f : 0f);
            material.SetFloat("_Cutoff", thin ? 0.4f : 0f);
            material.SetFloat("_Sides", thin ? (float)CullMode.Off : (float)CullMode.Back);
            material.SetFloat("_World", (float)town);
            material.renderQueue = thin ? (int)RenderQueue.AlphaTest : -1;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Standing, walking and running by speed; everything else by what they are doing.</summary>
        static AnimatorController Manners(string set)
        {
            string path = Folder + "/Folk" + set + ".controller";
            if (made.TryGetValue(set, out var known) && known != null) return known;
            Moves(set);
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Doing", AnimatorControllerParameterType.Int);
            controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
            var machine = controller.layers[0].stateMachine;

            var going = controller.CreateBlendTreeInController("Going", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            bool woman = set == "F";
            float walks = woman ? 1.30f : 1.36f, runs = woman ? 5.40f : 5.68f;
            tree.children = new[]
            {
                new ChildMotion { motion = Move(set, "Idle"), threshold = 0f, timeScale = 1f },
                new ChildMotion { motion = Move(set, "Walk"), threshold = 1.36f, timeScale = 1.36f / walks },
                new ChildMotion { motion = Move(set, "Run"), threshold = 5.5f, timeScale = 5.5f / runs }
            };
            machine.defaultState = going;
            foreach (Townsperson.Doing doing in Enum.GetValues(typeof(Townsperson.Doing)))
            {
                if (doing == Townsperson.Doing.Idle || doing >= Townsperson.Doing.Down) continue;
                var state = machine.AddState(doing.ToString());
                state.motion = Move(set, doing.ToString());
                bool sits = doing >= Townsperson.Doing.Sit;
                var begin = machine.AddAnyStateTransition(state);
                begin.hasExitTime = begin.canTransitionToSelf = false;
                begin.hasFixedDuration = true;
                begin.duration = 0.45f;
                begin.AddCondition(AnimatorConditionMode.Equals, (int)doing, "Doing");
                if (!sits) begin.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");
                if (sits) continue;
                WrenSetup.Go(state, going, 0.3f, (AnimatorConditionMode.Greater, "Speed", 0.2f));
                WrenSetup.Go(state, going, 0.45f, (AnimatorConditionMode.Equals, "Doing", 0f));
            }
            foreach (var (doing, clip, into) in new[] { (Townsperson.Doing.Down, "KnockedDown", 0.05f), (Townsperson.Doing.GetUp, "GetUp", 0f) }) // Wren's own: people fall alike
            {
                var state = machine.AddState(doing.ToString());
                state.motion = WrenSetup.Clip("Climbing", clip);
                var begin = machine.AddAnyStateTransition(state);
                begin.hasExitTime = begin.canTransitionToSelf = false;
                begin.hasFixedDuration = true;
                begin.duration = into;
                begin.AddCondition(AnimatorConditionMode.Equals, (int)doing, "Doing");
                WrenSetup.Go(state, going, 0.3f, (AnimatorConditionMode.Less, "Doing", (int)Townsperson.Doing.Down));
            }
            var wave = machine.AddState("Waving");
            wave.motion = Move(set, "Wave");
            WrenSetup.Go(going, wave, 0.35f, (AnimatorConditionMode.If, "Wave", 0f));
            foreach (var other in machine.states)
                if (other.state != going && other.state != wave && other.state.name != "Down" && other.state.name != "GetUp" && !other.state.name.StartsWith("Sit") && !other.state.name.StartsWith("Talk")) WrenSetup.Go(other.state, wave, 0.35f, (AnimatorConditionMode.If, "Wave", 0f));
            var done = wave.AddTransition(going);
            done.hasExitTime = true;
            done.exitTime = 0.92f;
            done.hasFixedDuration = true;
            done.duration = 0.4f;
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
            return made[set] = controller;
        }

        static readonly System.Collections.Generic.Dictionary<string, AnimatorController> made = new System.Collections.Generic.Dictionary<string, AnimatorController>();
    }
}
