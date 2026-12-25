using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The people of Pell Lake, where they live.</summary>
    public class FolkInTheTownTests
    {
        const int Folk = 1 << Townsperson.Layer;
        Townsperson[] everyone;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = 1f / 50f;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<PlayerInputReader>().enabled = false;
            Object.FindFirstObjectByType<Dog>().enabled = false;
            everyone = Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.InstanceID);
            foreach (var one in everyone) one.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate; // nobody is looking in a test
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        [UnityTest]
        public IEnumerator TwentyPeopleAreHereAndStandOnTheGround()
        {
            CollectionAssert.AreEquivalent(new[] { "Ada", "Bram", "Connie", "Crewe", "Dell", "Emmett", "Gus", "Hale", "Hollis", "Holt", "Joe", "June", "Lyle", "Mina", "Odell", "Pete", "Rick", "Rosa", "Sheriff", "Vera" }, everyone.Select(e => e.name));
            yield return Wait(1.5f);
            foreach (var one in everyone)
            {
                var body = one.GetComponent<Animator>();
                Assert.IsTrue(body.isHuman, one.name);
                float height = body.GetBoneTransform(HumanBodyBones.Head).position.y - one.transform.position.y;
                if (one.Seated) Assert.That(height, Is.InRange(0.95f, 1.35f), one.name + " does not sit");
                else
                {
                    float tall = one.GetComponent<CapsuleCollider>().height; // Gus and Mina are not grown up yet
                    Assert.That(height, Is.InRange(Mathf.Min(1.4f, tall * 0.8f), Mathf.Min(1.8f, tall * 0.95f)), one.name + " does not stand upright");
                    float toe = Mathf.Min(body.GetBoneTransform(HumanBodyBones.LeftToes).position.y, body.GetBoneTransform(HumanBodyBones.RightToes).position.y);
                    Assert.IsTrue(Physics.Raycast(one.transform.position + Vector3.up * 0.6f, Vector3.down, out RaycastHit ground, 2f, ~Folk, QueryTriggerInteraction.Ignore), one.name + " stands on nothing");
                    Assert.That(toe - ground.point.y, Is.InRange(-0.03f, 0.09f), one.name + "'s shoes are not on the ground");
                }
                Assert.AreEqual(Town.PellLake, one.GetComponentInParent<BelongsTo>().town);
                CollectionAssert.Contains(one.GetComponentInParent<BelongsTo>().minds, one);
                foreach (var skin in one.GetComponentsInChildren<SkinnedMeshRenderer>())
                    foreach (var material in skin.sharedMaterials)
                    {
                        Assert.AreEqual("Drawdown/Lifelike", material.shader.name, one.name);
                        Assert.IsNotNull(material.GetTexture("_BaseMap"), one.name + ": " + material.name + " has no picture");
                        Assert.AreEqual((float)Town.PellLake, material.GetFloat("_World"));
                    }
            }
        }

        [UnityTest]
        public IEnumerator NothingStandsInTheWayOfTheirRounds()
        {
            yield return Wait(2f);
            string blocked = "";
            foreach (var one in everyone)
            {
                if (one.Seated) continue;
                var stops = one.Round.Select(s => s.at).ToList();
                if (stops.Count > 1) stops.Add(stops[0]);
                else stops.Add(stops[0] + Vector3.forward * 0.02f);
                stops.Add(one.Refuge);
                for (int i = 1; i < stops.Count; i++)
                {
                    Vector3 from = i == stops.Count - 1 ? stops[0] : stops[i - 1], way = stops[i] - from;
                    foreach (var hit in Physics.OverlapCapsule(from + Vector3.up * 0.65f, from + Vector3.up * 1.4f, 0.22f, ~Folk, QueryTriggerInteraction.Ignore)) blocked += $"{one.name} stands in {hit.name}. ";
                    if (Physics.CapsuleCast(from + Vector3.up * 0.65f, from + Vector3.up * 1.4f, 0.2f, way.normalized, out RaycastHit wall, way.magnitude, ~Folk, QueryTriggerInteraction.Ignore))
                        blocked += $"{one.name}: {wall.collider.name} at {wall.point} between {from} and {stops[i]}. ";
                }
            }
            Assert.AreEqual("", blocked);
        }

        [UnityTest]
        public IEnumerator TheirShoesDoNotSlideWhenTheyWalk()
        {
            var lyle = everyone.First(e => e.name == "Lyle");
            var body = lyle.GetComponent<Animator>();
            var toes = new[] { body.GetBoneTransform(HumanBodyBones.LeftToes), body.GetBoneTransform(HumanBodyBones.RightToes) };
            for (int i = 0; i < 1500 && lyle.Speed < 1f; i++) yield return null;
            yield return Wait(1.5f);
            Assert.Greater(lyle.Speed, 1f, "he never sets out");
            Vector3[] last = toes.Select(t => t.position).ToArray();
            float slid = 0f, walked = 0f;
            Vector3 at = lyle.transform.position;
            for (int i = 0; i < 150; i++)
            {
                yield return null;
                float planted = float.MaxValue;
                for (int f = 0; f < 2; f++)
                {
                    Vector3 step = toes[f].position - last[f];
                    step.y = 0f;
                    planted = Mathf.Min(planted, step.magnitude);
                    last[f] = toes[f].position;
                }
                slid += planted;
            }
            walked = Vector3.Distance(at, lyle.transform.position);
            Assert.Greater(walked, 3f);
            Assert.Less(slid / walked, 0.16f, "skates along");
        }

        [UnityTest]
        public IEnumerator NobodyBendsOverSideways()
        {
            var worst = everyone.ToDictionary(e => e, e => (lean: 0f, when: ""));
            float bark = 2f;
            for (float t = 0f; t < 24f; t += Time.captureDeltaTime)
            {
                yield return null;
                bark -= Time.captureDeltaTime;
                if (bark < 0f) // somebody's dog, first behind one shoulder and then behind the other
                {
                    bark = 3.5f;
                    foreach (var one in everyone) WorldSound.Make(new WorldSound(null, 0, one.transform.position + one.transform.rotation * new Vector3((int)(t / 3.5f) % 2 == 0 ? 1.5f : -1.5f, 0f, -3f), 9f));
                }
                foreach (var one in everyone)
                {
                    var body = one.GetComponent<Animator>();
                    Vector3 spine = body.GetBoneTransform(HumanBodyBones.Neck).position - body.GetBoneTransform(HumanBodyBones.Hips).position;
                    float lean = Mathf.Abs(Mathf.Asin(Vector3.Dot(spine.normalized, one.transform.right)) * Mathf.Rad2Deg);
                    if (lean > worst[one].lean) worst[one] = (lean, $"{one.name}: {lean:F0} degrees after {t:F1} s, {one.Round[0].doing}/{one.Round[one.Round.Length - 1].doing}, notices {one.Notices}, turned {one.transform.eulerAngles.y:F0}");
                }
            }
            foreach (var one in worst.Values) Debug.Log("[folk] " + one.when);
            Assert.IsEmpty(worst.Values.Where(w => w.lean > 16f).Select(w => w.when).ToArray());
        }

        [UnityTest]
        public IEnumerator EmmettSitsInTheBooth()
        {
            yield return Wait(1f);
            var emmett = everyone.First(e => e.name == "Emmett");
            Vector3 hips = emmett.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).position;
            Assert.IsTrue(Physics.Raycast(hips, Vector3.down, out RaycastHit seat, 1f, ~Folk, QueryTriggerInteraction.Ignore));
            Assert.That(seat.distance, Is.InRange(0.02f, 0.24f), "hovers over the seat or sinks into it");
        }

        [UnityTest]
        public IEnumerator TheyTurnTheirHeadsTowardsWren()
        {
            var june = everyone.First(e => e.name == "June");
            var head = june.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var wren = Object.FindFirstObjectByType<PlayerMotor>();
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            Vector3 beside = june.transform.position + june.transform.right * 1.8f + june.transform.forward * 1.2f;
            Vector3 before = Quaternion.Inverse(june.transform.rotation) * head.rotation * Vector3.forward;
            wren.transform.position = beside + Vector3.up * 0.1f;
            wren.Rest();
            body.enabled = true;
            yield return Wait(1.5f);
            Assert.IsTrue(june.Notices);
            Quaternion after = Quaternion.Inverse(june.transform.rotation) * head.rotation;
            Assert.Greater(Vector3.Angle(before, after * Vector3.forward), 15f, "only pretends to look");
        }

        [UnityTest]
        public IEnumerator WhatTheySayIsWrittenOnTheScreen()
        {
            var screen = Object.FindFirstObjectByType<SpeechHud>();
            Assert.IsNotNull(screen);
            foreach (var one in everyone)
            {
                Assert.GreaterOrEqual(one.Lines.Length, 2, one.name + " has nothing to say");
                foreach (var line in one.Lines) foreach (char letter in line) Assert.IsTrue(HandAlphabet.CanWrite(letter), $"{one.name}: '{letter}' in {line}");
            }
            var june = everyone.First(e => e.name == "June");
            var wren = Object.FindFirstObjectByType<PlayerMotor>();
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.position = june.transform.position + june.transform.forward * 0.4f + june.transform.right * 1.6f + Vector3.up * 0.1f;
            wren.Rest();
            body.enabled = true;
            yield return Wait(2f);
            StringAssert.Contains(screen.Words, string.Join("|", june.Lines) + "|" + string.Join("|", everyone.First(e => e.name == "Dell").Lines));
            Assert.AreNotEqual("", screen.Words);
        }

        [UnityTest]
        public IEnumerator NobodyIsLeftInTheOtherTown()
        {
            Object.FindFirstObjectByType<Crossing>().SnapTo(Town.LowTown);
            yield return Wait(0.2f);
            foreach (var one in everyone)
            {
                Assert.IsFalse(one.enabled, one.name);
                Assert.IsTrue(one.GetComponentsInChildren<Renderer>().All(r => !r.enabled), one.name + " can still be seen");
                Assert.IsTrue(one.GetComponentsInChildren<Collider>().All(c => !c.enabled), one.name + " is still in the way");
            }
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.captureDeltaTime) yield return null;
        }
    }
}
