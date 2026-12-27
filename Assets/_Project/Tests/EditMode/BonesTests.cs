using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>
    /// Where bones may move apart, Unity leaves rubbish in single frames of a person's moves, now in this one and now in that:
    /// a shin of twice its length, a hop of ten centimetres while somebody only breathes. Bones that keep their length cannot twitch.
    /// </summary>
    public class BonesTests
    {
        const string Art = "Assets/_Project/Art/";

        [Test]
        public void NoBoneEverChangesItsLength([Values("People/Wren", "People/Climbing", "People/Fighting", "People/Sneaking", "People/Folk/MotionsF", "People/Folk/MotionsM", "Monsters/DrownedMoves")] string file)
        {
            var it = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Art + file + ".fbx"));
            var animator = it.GetComponent<Animator>();
            var bones = Enumerable.Range((int)HumanBodyBones.LeftUpperLeg, (int)HumanBodyBones.RightHand - (int)HumanBodyBones.LeftUpperLeg + 1)
                .Select(i => animator.GetBoneTransform((HumanBodyBones)i)).Where(b => b != null).ToArray();
            Assert.Greater(bones.Length, 14);
            var length = bones.ToDictionary(b => b, b => Vector3.Distance(b.position, b.parent.position));
            var wrong = new List<string>();
            var moves = AssetDatabase.LoadAllAssetsAtPath(Art + file + ".fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            Assert.IsNotEmpty(moves);
            foreach (AnimationClip move in moves)
            {
                float most = 0f;
                string which = "";
                for (float t = 0f; t < move.length; t += 1f / move.frameRate)
                {
                    move.SampleAnimation(it, t);
                    foreach (Transform bone in bones)
                    {
                        float off = Mathf.Abs(Vector3.Distance(bone.position, bone.parent.position) - length[bone]);
                        if (off <= most) continue;
                        most = off;
                        which = $"{bone.name} after {t:0.00} s";
                    }
                }
                if (most > 0.002f) wrong.Add($"{move.name}: {which} by {most * 100f:0.0} cm");
            }
            Object.DestroyImmediate(it);
            Assert.IsEmpty(string.Join("\n", wrong));
        }

        [Test]
        public void NobodysBonesMayMoveApart()
        {
            var people = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art" }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(path => (path, how: (ModelImporter)AssetImporter.GetAtPath(path))).Where(m => m.how.animationType == ModelImporterAnimationType.Human).ToArray();
            Assert.Greater(people.Length, 10);
            Assert.IsEmpty(string.Join("\n", people.Where(m => m.how.humanDescription.hasTranslationDoF).Select(m => m.path)));
        }
    }
}
