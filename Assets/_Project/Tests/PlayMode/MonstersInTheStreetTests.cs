using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The three of them where they really are: on the lakebed, at the bend, behind Holt's cabin.</summary>
    public class MonstersInTheStreetTests
    {
        const float Step = 1f / 30f;

        PlayerMotor wren;
        Armed armed;
        SoundCue noise;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = Step;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            wren.GetComponent<PlayerInputReader>().enabled = false;
            armed = wren.GetComponent<Armed>();
            Object.FindFirstObjectByType<Dog>().enabled = false;
            noise = ScriptableObject.CreateInstance<SoundCue>();
            foreach (var one in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) one.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(noise);
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        // ---- the Drowned ----

        static Drowned[] Drowned() => Object.FindObjectsByType<Drowned>(FindObjectsSortMode.InstanceID);

        [UnityTest]
        public IEnumerator TheDrownedStandInTheMudAndNotInHerWay()
        {
            yield return Wait(0.3f);
            var all = Drowned();
            Assert.GreaterOrEqual(all.Length, 7);
            foreach (var one in all)
            {
                Vector3 at = one.transform.position;
                Assert.IsTrue(NavMesh.SamplePosition(at, out _, 0.6f, NavMesh.AllAreas), one.name + " stands where nobody can walk");
                Assert.Greater(Flat(at - new Vector3(2f, 0f, 113f)).magnitude, 10f, one.name + " is on top of her when she wakes");
                Assert.Greater(all.Where(o => o != one).Min(o => Vector3.Distance(o.transform.position, at)), 3f, "they stand in a crowd");
                float ground = Under(at), low = Lowest(one.transform);
                Assert.That(low - ground, Is.InRange(-0.16f, 0.10f), one.name + ": its feet hang in the air or sink");
                Assert.That(Bone(one, HumanBodyBones.Head).y - ground, Is.InRange(1.1f, 1.9f), one.name + " does not stand");
            }
            Assert.Greater(all.Select(o => Mathf.Round(o.Stride * 20f)).Distinct().Count(), 4, "they all stand the same way");
        }

        [UnityTest]
        public IEnumerator TheyStopInTheMiddleOfAStep()
        {
            var one = Drowned().First();
            Alone(one);
            Put(one.transform.position + Vector3.forward * 30f);
            Vector3 there = Walkable(one.transform.position, 9f);
            yield return Wait(0.3f);
            Vector3 before = one.transform.position;
            for (int i = 0; i < 40; i++) { if (i % 12 == 0) Sound(there, 40f); yield return null; }
            Assert.Greater(Flat(one.transform.position - before).magnitude, 1.5f, "the noise did not move it");
            yield return Wait(1.6f);
            Assert.IsFalse(one.Moving);
            Assert.Greater(Flat(one.transform.position - there).magnitude, 2f, "it went all the way although the noise had stopped");
            var pose = Bones(one.transform);
            yield return Wait(2f);
            var after = Bones(one.transform);
            Assert.Less(pose.Zip(after, Vector3.Distance).Max(), 0.004f, "it breathes, or shifts its weight: it should be as still as a post");
        }

        [UnityTest]
        public IEnumerator TheirFeetDoNotSkate([Values(1, 2, 3, 4)] int body)
        {
            var one = Drowned().Single(d => d.name == "The Drowned " + body);
            Alone(one);
            Put(one.transform.position + Vector3.forward * 40f);
            Vector3 there = Walkable(one.transform.position, 14f);
            yield return Wait(0.3f);
            foreach (float loud in new[] { 8.2f, 400f })
            {
                var feet = new Tracks(() => Bone(one, HumanBodyBones.LeftFoot), () => Bone(one, HumanBodyBones.RightFoot));
                int walked = 0;
                for (int i = 0; i < 130; i++)
                {
                    if (i % 10 == 0) Sound(there, loud);
                    yield return null;
                    bool goes = i > 30 && one.Speed > 0.5f;
                    feet.Follow(goes);
                    if (goes) walked++;
                }
                Assert.Greater(walked, 20, "it hardly walked");
                Debug.Log($"[wren] {one.name} at {one.Speed:F1} m/s: a planted foot slides {feet.Slide:F2} m/s");
                Assert.Less(feet.Slide, loud > 100f ? 1f : 0.45f, "its feet skate");
                there = Walkable(one.transform.position, 14f);
            }
        }

        [UnityTest]
        public IEnumerator SheComesRoundOnTheShoreAndKnowsWhatItWas()
        {
            var one = Drowned().First();
            Alone(one);
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            Vector3 home = one.transform.position;
            Put(Walkable(home, 4f));
            for (int i = 0; i < 150 && !wake.Happening; i++) { if (i % 8 == 0) Sound(wren.transform.position, 40f); yield return null; }
            Assert.IsTrue(wake.Happening, "it cannot catch anybody");
            Assert.IsTrue(one.Taking);
            Vector3 stagStood = TheStag().transform.position;
            yield return Wait(1f);
            Vector3 hand = Bone(one, HumanBodyBones.RightHand), shoulder = wren.transform.position + Vector3.up * 1.35f;
            Assert.Less(Vector3.Distance(hand, shoulder), 0.55f, "it does not take hold of her");
            yield return Wait(2.8f);
            var lines = Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None);
            Assert.AreEqual("THEY ONLY MOVE", lines.First(l => l.name == "Line 1").Words);
            Assert.AreEqual("WHEN I MAKE A SOUND.", lines.First(l => l.name == "Line 2").Words);
            yield return Wait(4f);
            Assert.IsFalse(wake.Happening);
            Assert.That(wren.transform.position.z, Is.InRange(110f, 117f), "she did not wake on the shore");
            Assert.Less(Flat(one.transform.position - home).magnitude, 0.3f, "it followed her");
            Assert.IsTrue(TheStag().State == Stag.Mood.Standing && TheStag().transform.position == stagStood, "the stag had nothing to do with it");
        }

        // ---- the stag ----

        Stag TheStag() => Object.FindFirstObjectByType<Stag>();

        [UnityTest]
        public IEnumerator TheStagStandsAtTheBendOnFourLegs()
        {
            var stag = TheStag();
            Put(stag.transform.position + new Vector3(0f, 0f, 60f));
            yield return Wait(0.5f);
            foreach (var place in Haunts.Bends)
            {
                Assert.That(Land.RoadEdge(place.x, place.y), Is.InRange(0.8f, 4.6f), "it should stand between the road and the trees at " + place);
            }
            Assert.That(Lowest(stag.transform) - Under(stag.transform.position), Is.InRange(-0.2f, 0.12f), "its hooves hang in the air or sink");
            var shape = stag.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.That(Highest(stag.transform) - Lowest(stag.transform), Is.InRange(2.1f, 2.8f), "it is not as tall as it should be");
            Vector3 head = stag.GetComponentsInChildren<Transform>().First(t => t.name == "Head").position;
            Assert.Greater(Vector3.Dot(head - stag.transform.position, stag.transform.forward), 0.4f, "it looks backwards");
            Assert.Less(shape.GetBlendShapeWeight(0), 15f, "its weed hangs as if its head were down");
        }

        [UnityTest]
        public IEnumerator WhoeverDrivesRoundTheBendWithLightsOnMeetsIt()
        {
            var stag = TheStag();
            var road = Land.Roads.First(r => r.Name == "County road");
            var car = (Car)Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.None).First(v => v.name == "Saloon");
            Vector3 from = On(road, stag.transform.position, 38f), to = On(road, stag.transform.position, 20f);
            var body = car.GetComponent<Rigidbody>();
            body.position = car.transform.position = from + Vector3.up * 0.4f;
            body.rotation = car.transform.rotation = Quaternion.LookRotation(Flat(stag.transform.position - from));
            Physics.SyncTransforms();
            yield return Wait(0.5f);
            Assert.AreNotEqual(Stag.Mood.Warning, stag.State, "it minds a car without lights");
            car.GetIn();
            yield return Wait(0.8f);
            Assert.AreEqual(Stag.Mood.Warning, stag.State, "it did not see the headlights");
            float lowest = 9f;
            for (int i = 0; i < 24; i++) { yield return null; lowest = Mathf.Min(lowest, HeadOver(stag)); }
            Assert.Less(lowest, 1.25f, "it does not put its head down");
            Assert.Greater(stag.GetComponentInChildren<SkinnedMeshRenderer>().GetBlendShapeWeight(0), 40f, "its weed stands out sideways");
            for (int i = 0; i < 200 && stag.Hits == 0; i++) yield return null;
            Assert.AreEqual(1, stag.Hits, "it did not reach the car");
            yield return Wait(0.3f);
            Assert.IsFalse(car.Lit);
            Assert.IsFalse(car.GetComponentsInChildren<Light>().Any(l => l.isActiveAndEnabled && l.name == "Beam"), "the headlights still burn");
            for (int i = 0; i < 400 && stag.State != Stag.Mood.Away; i++) yield return null;
            Assert.AreEqual(Stag.Mood.Away, stag.State);
            yield return null;
            Assert.IsTrue(stag.GetComponentsInChildren<SkinnedMeshRenderer>(true).All(r => !r.enabled || !r.gameObject.activeInHierarchy), "it can be seen while it is away");
            yield return Wait(9f);
            Assert.IsTrue(car.Lit, "the headlights never came back");
        }

        [UnityTest]
        public IEnumerator ItsHoovesPushTheGroundBack()
        {
            var stag = TheStag();
            Put(stag.transform.position + Vector3.forward * 70f);
            yield return Wait(0.3f);
            // The tip of each hoof: the lowest point of the skin on the last bone of the leg.
            var skin = stag.GetComponentInChildren<SkinnedMeshRenderer>();
            Vector3[] points = Skin(stag.transform);
            var weights = skin.sharedMesh.boneWeights;
            var hooves = new[] { "Frontleg_L.002", "Frontleg_R.002", "Backleg_L.002", "Backleg_R.002" }.Select(n =>
            {
                Transform bone = skin.bones.First(t => t.name == n);
                int own = Array.IndexOf(skin.bones, bone);
                Vector3 tip = bone.InverseTransformPoint(points.Where((p, i) => weights[i].boneIndex0 == own).OrderBy(p => p.y).First());
                return (Func<Vector3>)(() => bone.TransformPoint(tip));
            }).ToArray();
            stag.Struck(new Blow(stag.transform.position + Vector3.up, stag.transform.forward, 1f));
            yield return Wait(1.6f);
            var tracks = new Tracks(hooves);
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                tracks.Follow(true);
            }
            Debug.Log($"[wren] stag at {stag.Speed:F1} m/s: a planted hoof slides {tracks.Slide:F1} m/s");
            Assert.Less(tracks.Slide, stag.Speed * 0.35f, "it glides");
        }

        // ---- the hill ----

        MossGiant TheHill() => Object.FindFirstObjectByType<MossGiant>();

        [UnityTest]
        public IEnumerator BehindHoltsCabinThereIsAHill()
        {
            var hill = TheHill();
            yield return Wait(0.3f);
            Vector3 at = hill.transform.position;
            float ground = Land.Drawn(at.x, at.z);
            Assert.That(Highest(hill.transform) - ground, Is.InRange(2.6f, 3.8f), "not much of a hill");
            Assert.Less(Lowest(hill.transform), ground - 0.5f, "it lies on the ground and not in it");
            Assert.Greater(hill.GetComponentInChildren<SkinnedMeshRenderer>().GetBlendShapeWeight(0), 90f);
            Assert.GreaterOrEqual(hill.GetComponentsInChildren<MeshRenderer>().Count(r => r.sharedMaterial.shader.name == "Drawdown/Forest"), 8, "nothing grows on it");

            // She cannot walk through it.
            Vector3 from = at + hill.transform.right * 11f, across = -hill.transform.right;
            from.y = Under(from);
            Put(from);
            yield return null;
            var solid = hill.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray();
            Vector3 straight = across * (1.7f * 12f);
            for (int i = 0; i < 12 * 30; i++)
            {
                wren.Tick(new Vector2(across.x, across.z), false, false, 0f, Step);
                yield return null;
                Vector3 chest = wren.transform.position + Vector3.up;
                Assert.IsFalse(solid.Any(c => c.ClosestPoint(chest) == chest), "she is inside it");
            }
            Assert.Greater(Flat(from + straight - wren.transform.position).magnitude, 1.5f, "nothing was in her way");
            Assert.AreEqual(MossGiant.Mood.Sleeping, hill.State);
        }

        [UnityTest]
        public IEnumerator ItsWayToTheRoadIsWideEnough()
        {
            yield return null;
            var forest = Object.FindFirstObjectByType<Forest>();
            foreach (var tree in forest.AllTrees)
                if (forest.KindOf(tree).trunk > 0f) Assert.Greater(Haunts.FromTheWay(tree.At.x, tree.At.z), 2.8f, "a tree stands in its way at " + tree.At);
            for (int i = 1; i < Haunts.Way.Length; i++)
                for (float t = i == 1 ? 0.7f : 0f; t <= 1f; t += 0.04f)
                {
                    Vector2 at = Vector2.Lerp(Haunts.Way[i - 1], Haunts.Way[i], t);
                    Vector3 foot = new Vector3(at.x, Land.Drawn(at.x, at.y), at.y);
                    var solid = Physics.OverlapCapsule(foot + Vector3.up * 2.6f, foot + Vector3.up * 5f, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    Assert.IsEmpty(solid.Select(c => c.name + " at " + at), "something stands in its way");
                }
        }

        [UnityTest]
        public IEnumerator AShotMakesTheHillGetUp()
        {
            var hill = TheHill();
            var camera = Object.FindFirstObjectByType<Trembling>();
            Put(At(Haunts.Way[2] + new Vector2(3f, 14f)));
            yield return Wait(0.5f);
            float ground = Land.Drawn(hill.transform.position.x, hill.transform.position.z);
            var solid = hill.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray();
            Assert.Greater(solid.Length, 3);
            Sound(At(Haunts.Way[2]), 160f);
            float trembles = 0f;
            int steps = 0;
            hill.FootFell += _ => steps++;
            for (int i = 0; i < 9 * 30; i++) { yield return null; trembles = Mathf.Max(trembles, camera.Strength); }
            Assert.IsTrue(hill.State > MossGiant.Mood.Rising, hill.State + ", still in bed");
            Assert.That(Highest(hill.transform) - Under(hill.transform.position), Is.InRange(6.5f, 11f), "it did not stand up");
            Assert.That(Lowest(hill.transform) - Under(hill.transform.position), Is.InRange(-0.8f, 0.5f), "it does not stand on the ground");
            Assert.IsTrue(solid.All(c => !c.enabled || !c.gameObject.activeInHierarchy), "the hill is gone but one still bumps into it");
            Assert.Less(hill.GetComponentInChildren<SkinnedMeshRenderer>().GetBlendShapeWeight(0), 10f);
            Assert.Greater(trembles, 0.15f, "the ground does not shake");
            for (int i = 0; i < 15 * 30 && steps < 4; i++) yield return null;
            Assert.GreaterOrEqual(steps, 4, "it does not walk");

            // The planted foot stays where it is.
            var feet = new[] { "Foot_L", "Foot_R", "Hand_L", "Hand_R" }.Select(n => hill.GetComponentsInChildren<Transform>().First(t => t.name == n)).ToArray();
            Assert.Less(Flat(hill.transform.position - At(Haunts.Way[0])).magnitude, 45f);
            var tracks = new Tracks(feet.Select(f => (Func<Vector3>)(() => f.position)).ToArray());
            int walked = 0;
            Sound(At(Haunts.Way[Haunts.Way.Length - 1]), 200f);
            for (int i = 0; i < 6 * 30; i++)
            {
                yield return null;
                tracks.Follow(hill.Speed > 2f);
                if (hill.Speed > 2f) walked++;
            }
            Assert.Greater(walked, 30, "it hardly walks");
            Debug.Log($"[wren] giant: a planted hand or foot slides {tracks.Slide:F2} m/s at {hill.Speed:F1} m/s, camera trembled {trembles:F2}");
            Assert.Less(tracks.Slide, 0.7f, "its feet skate");
        }

        // ---- the end of them ----

        [UnityTest]
        public IEnumerator ADrownedOneFallsAndTheMudTakesIt()
        {
            var one = Drowned().First();
            Put(one.transform.position - one.transform.forward * 2f);
            yield return Wait(0.3f);
            float ground = Under(one.transform.position);
            one.Struck(new Blow(one.transform.position + Vector3.up, one.transform.forward, 1.1f, Means.Edge));
            Assert.IsTrue(one.Dead);
            yield return Wait(3f);
            Assert.Less(Bone(one, HumanBodyBones.Head).y - ground, 0.55f, "it is dead and still stands there");
            Assert.Greater(Bone(one, HumanBodyBones.Hips).y - ground, -0.45f, "it is gone at once");
            yield return Wait(16f);
            Assert.IsFalse(one.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy), "it lies there for ever");
        }

        [UnityTest]
        public IEnumerator TheStagSwaysWhenItHasRunIntoSomethingAndLiesDownForGood()
        {
            var stag = TheStag();
            Vector3 at = stag.transform.position;
            // It runs round every tree, but not round the one she stands in front of.
            Vector3 stands = at + stag.transform.forward * 14f;
            stands.y = Under(stands);
            Put(stands);
            var tree = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tree.transform.localScale = new Vector3(0.8f, 3f, 0.8f);
            tree.transform.position = stands + stag.transform.forward * 1.4f + Vector3.up * 2f;
            Physics.SyncTransforms();
            yield return Wait(0.3f);
            Armed.Flash(wren.transform.position + Vector3.up);
            for (int i = 0; i < 200 && stag.State != Stag.Mood.Dazed; i++)
            {
                if (stag.State == Stag.Mood.Charging && Vector3.Distance(stag.transform.position, stands) < 7f) Put(stands + stag.transform.right * 5f);
                yield return null;
            }
            Assert.AreEqual(Stag.Mood.Dazed, stag.State);
            yield return Wait(0.6f);
            var moves = stag.GetComponentInChildren<Animator>();
            Assert.IsTrue(moves.GetCurrentAnimatorStateInfo(0).IsName("Dazed"), "one cannot see that it is dazed");
            stag.Struck(new Blow(stag.transform.position + Vector3.up, stag.transform.right, 4.5f));
            Assert.IsTrue(stag.Dead);
            yield return Wait(2.5f);
            Assert.IsTrue(moves.GetCurrentAnimatorStateInfo(0).IsName("Die"));
            Transform back = stag.GetComponentsInChildren<Transform>().First(t => t.name == "Backbone");
            Assert.Less(back.position.y - Under(stag.transform.position), 0.9f, "it dies standing");
            Object.Destroy(tree);
        }

        [UnityTest]
        public IEnumerator TheHillsBackShinesWhileItStandsOpen()
        {
            var hill = TheHill();
            Put(At(Haunts.Way[2] + new Vector2(3f, 14f)));
            yield return Wait(0.3f);
            var light = hill.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.name == "What is inside it");
            Assert.IsNotNull(light, "one cannot see where to hit it");
            Assert.Less(light.intensity, 0.01f);
            Sound(At(Haunts.Way[1]), 200f);
            for (int i = 0; i < 40 * 30 && hill.State != MossGiant.Mood.Open; i++) yield return null;
            Assert.AreEqual(MossGiant.Mood.Open, hill.State, "it never strikes");
            yield return Wait(0.8f);
            Assert.Greater(light.intensity, 2f);
            foreach (string hand in new[] { "Hand_L", "Hand_R" })
                Assert.Less(hill.GetComponentsInChildren<Transform>().First(t => t.name == hand).position.y - Under(hill.transform.position), 1.5f, "its fists are not stuck in the ground");
            Vector3 there = light.transform.position - hill.transform.position;
            Assert.Less(Vector3.Dot(there.normalized, hill.transform.forward), 0.75f);
            while (!hill.Dead)
            {
                for (int i = 0; i < 40 * 30 && hill.State != MossGiant.Mood.Open; i++)
                {
                    if (i % 60 == 0) Sound(hill.transform.position + hill.transform.forward * 9f, 200f);
                    yield return null;
                }
                Assert.AreEqual(MossGiant.Mood.Open, hill.State);
                hill.Struck(new Blow(light.transform.position, hill.transform.forward, 4.5f));
                yield return Wait(0.2f);
            }
            yield return Wait(6.5f);
            Assert.AreEqual(MossGiant.Mood.Dead, hill.State);
            Assert.Less(light.intensity, 0.05f, "it is dead and still shines");
            Assert.That(Highest(hill.transform) - Under(hill.transform.position), Is.LessThan(4.2f), "it died standing");
        }

        // ---- all of them ----

        [UnityTest]
        public IEnumerator BulletsHitThemWhereTheyAre()
        {
            yield return Wait(0.3f);
            foreach (var it in new Component[] { Drowned().First(), TheStag(), TheHill() })
            {
                Vector3 aim = it.GetComponentsInChildren<SkinnedMeshRenderer>().First().bounds.center;
                Vector3 from = aim + (it is MossGiant ? Vector3.up * 14f + it.transform.right * 3f : it.transform.right * 6f + Vector3.up * 0.6f);
                var found = Physics.RaycastAll(from, (aim - from).normalized, 24f, ~0, QueryTriggerInteraction.Collide).Any(h => h.collider.isTrigger && h.collider.GetComponentInParent<ITakesAHit>() is Component c && c.gameObject == it.gameObject);
                Assert.IsTrue(found, "a bullet goes straight through " + it.name);
                Assert.IsTrue(it.GetComponentsInChildren<Collider>(true).Where(c => c.isTrigger).All(c => c.gameObject.layer == Townsperson.Layer), it.name + " would be bumped into");
            }
        }

        [UnityTest]
        public IEnumerator TheyRestWhileTheOtherTownIsHere()
        {
            yield return null;
            var crossing = Object.FindFirstObjectByType<Crossing>();
            crossing.SnapTo(Town.LowTown);
            yield return Wait(0.3f);
            foreach (var one in Drowned().Cast<Behaviour>().Append(TheStag()).Append(TheHill())) Assert.IsFalse(one.enabled, one.name + " is awake in the other town");
            Assert.AreEqual(0f, Hunters.Threat);
            crossing.SnapTo(Town.PellLake);
            yield return Wait(0.3f);
            foreach (var one in Drowned().Cast<Behaviour>().Append(TheStag()).Append(TheHill())) Assert.IsTrue(one.enabled, one.name + " did not wake again");
        }

        [UnityTest]
        public IEnumerator TheMusicKnowsBeforeSheDoes()
        {
            var score = Object.FindFirstObjectByType<Score>();
            var hill = TheHill();
            Put(At(Haunts.Way[2] + new Vector2(3f, 14f)));
            yield return Wait(0.3f);
            Assert.That(score.Now, Is.EqualTo(Score.Feeling.Opening).Or.EqualTo(Score.Feeling.Wandering));
            Sound(At(Haunts.Way[2]), 160f);
            yield return Wait(3f);
            Assert.AreEqual(MossGiant.Mood.Rising, hill.State);
            Assert.AreEqual(Score.Feeling.Hunted, score.Now);
        }

        // ---- helpers ----

        /// <summary>How fast feet slide while they are down: at their lowest, over the ground below them.</summary>
        class Tracks
        {
            readonly Func<Vector3>[] feet;
            readonly Vector3[] before;
            readonly List<(float high, float fast)>[] seen;

            public Tracks(params Func<Vector3>[] of)
            {
                feet = of;
                before = of.Select(f => f()).ToArray();
                seen = of.Select(_ => new List<(float, float)>()).ToArray();
            }

            public void Follow(bool counts)
            {
                for (int i = 0; i < feet.Length; i++)
                {
                    Vector3 now = feet[i]();
                    if (counts) seen[i].Add((now.y - Under(now), Flat(now - before[i]).magnitude / Step));
                    before[i] = now;
                }
            }

            public float Slide
            {
                get
                {
                    var planted = seen.SelectMany(s => s.OrderBy(x => x.high).Take(s.Count / 5)).Select(x => x.fast).OrderBy(x => x).ToArray();
                    return planted[planted.Length / 2];
                }
            }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) yield return null;
        }

        void Sound(Vector3 at, float carry) => WorldSound.Make(new WorldSound(noise, 0, at, carry));

        static Vector3 At(Vector2 at) => new Vector3(at.x, Land.Drawn(at.x, at.y), at.y);

        void Put(Vector3 at)
        {
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.position = at + Vector3.up * 0.05f;
            wren.Rest();
            body.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>Only this one is left, and nobody else who listens.</summary>
        static void Alone(Drowned one)
        {
            foreach (var other in Drowned())
                if (other != one) other.gameObject.SetActive(false);
            Object.FindFirstObjectByType<Lamplighter>().enabled = false;
        }

        static float Under(Vector3 at) =>
            Physics.RaycastAll(at + Vector3.up * 1.2f, Vector3.down, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.GetComponentInParent<IHunter>() == null && !h.collider.CompareTag("Player")).Select(h => h.point.y).DefaultIfEmpty(-99f).Max();

        static Vector3 Walkable(Vector3 from, float away)
        {
            for (int turn = 0; turn < 360; turn += 20)
            {
                Vector3 there = from + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * away;
                if (!NavMesh.SamplePosition(there, out NavMeshHit hit, 0.8f, NavMesh.AllAreas)) continue;
                if (!NavMesh.Raycast(from, hit.position, out _, NavMesh.AllAreas)) return hit.position;
            }
            Assert.Fail("no open ground round " + from);
            return from;
        }

        static Vector3 Bone(Drowned one, HumanBodyBones bone) => one.GetComponentInChildren<Animator>().GetBoneTransform(bone).position;

        static Vector3[] Bones(Transform of) => of.GetComponentInChildren<SkinnedMeshRenderer>().bones.Select(b => b.position).ToArray();

        static float HeadOver(Stag stag) => stag.GetComponentsInChildren<Transform>().First(t => t.name == "Head").position.y - stag.transform.position.y;

        static Vector3[] Skin(Transform of)
        {
            var skin = of.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            Vector3[] points = mesh.vertices.Select(skin.transform.TransformPoint).ToArray();
            Object.Destroy(mesh);
            return points;
        }

        static float Lowest(Transform of) => Skin(of).Min(p => p.y);
        static float Highest(Transform of) => Skin(of).Max(p => p.y);

        /// <summary>A place on the road this far from the stag, on the side from which its headlights would point at it.</summary>
        static Vector3 On(Land.Road road, Vector3 stag, float away) =>
            road.Points.Where(p => Mathf.Abs(Flat(p - stag).magnitude - away) < 3f).OrderBy(p => Mathf.Abs(p.x)).Select(p => new Vector3(p.x, Land.Drawn(p.x, p.z), p.z)).First();
    }
}
