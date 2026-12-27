using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>The Authority's men where they stand in the real country.</summary>
    public class GuardsInTheStreetTests
    {
        const float Step = 0.02f;

        PlayerMotor wren;
        Guard[] men;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = Step;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            wren.GetComponent<PlayerInputReader>().enabled = false;
            men = Object.FindObjectsByType<Guard>(FindObjectsSortMode.InstanceID);
            foreach (Guard man in men) man.GetComponentInChildren<Animator>(true).cullingMode = AnimatorCullingMode.AlwaysAnimate; // no camera looks at them here
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + System.Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) yield return null;
        }

        void Put(Vector3 at)
        {
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.position = at;
            body.enabled = true;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator EveryFireBurnsInItsDrum()
        {
            var pieces = Object.FindFirstObjectByType<Pieces>();
            pieces.enabled = false;
            var bare = new System.Collections.Generic.List<string>();
            var fires = Object.FindObjectsByType<WatchFire>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(fires.Length, 5);
            foreach (WatchFire fire in fires)
            {
                pieces.Look(fire.transform.position + new Vector3(14f, 0f, 9f), true);
                yield return null;
                Transform post = fire.transform.parent, drum = post.Find("Drum");
                Vector3 flames = fire.GetComponentInChildren<ParticleSystem>(true).transform.position;
                var drawn = drum == null ? new Renderer[0] : drum.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
                if (drawn.Length == 0) bare.Add($"{post.name}: nobody sees the drum, it is {(drum == null ? "not there" : drum.gameObject.activeSelf ? "awake" : "asleep")}");
                else
                {
                    Bounds box = drawn[0].bounds;
                    foreach (var part in drawn) box.Encapsulate(part.bounds);
                    if (Mathf.Abs(box.center.x - flames.x) > 0.15f || Mathf.Abs(box.center.z - flames.z) > 0.15f || flames.y > box.max.y + 0.05f) bare.Add($"{post.name}: the fire burns at {flames} and the drum is {box}");
                }
                pieces.Look(fire.transform.position + new Vector3(240f, 0f, 0f), true);
                if (fire.gameObject.activeInHierarchy) bare.Add($"{post.name}: it burns for nobody, and there is no drum round it");
            }
            Assert.IsEmpty(bare, string.Join("\n", bare));
        }

        static Vector3 Ground(Vector3 at) => Under(at).point;

        static RaycastHit Under(Vector3 at, float above = 12f)
        {
            Assert.IsTrue(Physics.Raycast(at + Vector3.up * above, Vector3.down, out RaycastHit hit, 40f, ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore));
            return hit;
        }

        [UnityTest]
        public IEnumerator TwelveOfThemStandAtTheirFiresFarFromWhereTheStoryIs()
        {
            Assert.AreEqual(12, men.Length);
            yield return Wait(0.5f);
            foreach (Guard man in men)
            {
                Vector3 at = man.transform.position;
                Assert.Greater(new Vector2(at.x, at.z - 40f).magnitude, 100f, man.name + " stands in the middle of the story");
                Assert.Less(Mathf.Abs(Ground(at).y - at.y), 0.25f, man.name + " floats or is sunk");
                Assert.Less(Object.FindObjectsByType<WatchFire>(FindObjectsInactive.Include, FindObjectsSortMode.None).Min(f => Vector3.Distance(f.transform.position, at)), 9f);
                foreach (Townsperson one in Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None))
                    Assert.Greater(Vector3.Distance(one.transform.position, at), 25f, man.name + " stands beside " + one.CalledBy);
                Debug.Log("[guard] " + man.name + " " + at.ToString("0.0"));
            }
        }

        [UnityTest]
        public IEnumerator TheyComeOverTheRealGroundAndCanBeShot([Values("County road", "North shore", "Dam road", "Logging track")] string where)
        {
            Guard first = men.First(m => m.name.ToLower().Contains(where.ToLower()));
            Guard[] here = men.Where(m => Vector3.Distance(m.transform.position, first.transform.position) < 40f).ToArray();
            Assert.Greater(here.Length, 1);
            int had = wren.GetComponent<Purse>().Coins;
            Vector3 stands = first.transform.position;
            Put(Ground(stands + first.transform.forward * -7f + Vector3.up) + Vector3.up * 0.05f);
            yield return Wait(0.4f);
            Assert.IsTrue(first.GetComponentInChildren<Animator>().gameObject.activeInHierarchy, "one cannot see him from close by");
            WorldSound.Make(new WorldSound(null, 0, wren.transform.position, 60f));
            float nearest = 99f;
            for (float t = 0f; t < 9f && wren.GetComponent<Wounds>().Level == 0; t += Step)
            {
                nearest = Mathf.Min(nearest, here.Min(m => Vector3.Distance(m.transform.position, wren.transform.position)));
                foreach (Guard man in here)
                {
                    RaycastHit under = Under(man.transform.position, 2.2f); // not from above the wires
                    Assert.Less(Mathf.Abs(under.point.y - man.transform.position.y), 0.6f, $"{man.name} at {man.transform.position} is in or under {under.collider.name}, or leaves the ground");
                }
                yield return null;
            }
            Assert.Greater(wren.GetComponent<Wounds>().Level, 0, "they come within " + nearest + " m and do nothing");
            foreach (Guard man in here)
            {
                man.Struck(new Blow(man.transform.position + Vector3.up, -man.transform.forward, 4.5f));
                Assert.IsTrue(man.Dead);
            }
            yield return Wait(3f);
            foreach (Guard man in here)
            {
                var body = man.GetComponentInChildren<Animator>();
                Transform head = body.GetBoneTransform(HumanBodyBones.Head);
                Assert.Less(head.position.y - man.transform.position.y, 0.6f, man.name + " still stands though he is dead");
                Assert.Greater(head.position.y - man.transform.position.y, -0.15f, man.name + " has sunk into the ground");
            }
            int got = wren.GetComponent<Purse>().Coins - had + Coins.Everywhere.Where(c => !c.Lost).Sum(c => c.Worth); // what lies close to her she has taken by now
            Assert.GreaterOrEqual(got, here.Length * Bounty.Of(Quarry.Man), "they had nothing in their pockets");
        }
    }
}
