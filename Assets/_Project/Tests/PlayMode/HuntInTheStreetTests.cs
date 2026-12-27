using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Drawdown.Tests
{
    /// <summary>The ten she can hunt, each in its own place in the town.</summary>
    public class HuntInTheStreetTests
    {
        const float Step = 0.02f;

        Hunt hunt;
        HuntHud hud;
        PlayerMotor wren;
        Armed armed;
        Purse purse;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureDeltaTime = Step;
            Hunt.Wanted = true;
            SceneManager.LoadScene("PellLake_Street");
            yield return null;
            yield return null;
            hunt = Object.FindFirstObjectByType<Hunt>();
            hud = Object.FindFirstObjectByType<HuntHud>();
            wren = Object.FindFirstObjectByType<PlayerMotor>();
            armed = wren.GetComponent<Armed>();
            purse = wren.GetComponent<Purse>();
            wren.GetComponent<PlayerInputReader>().enabled = false;
            hunt.Open = true;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Hunt.Wanted = false;
            Time.captureDeltaTime = 0f;
            Scene street = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + System.Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(street);
        }

        // ---- helpers ----

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) yield return null;
        }

        void Put(Vector3 at, Quaternion turn)
        {
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(at, turn);
            body.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>So many metres from where the next one waits, on open ground.</summary>
        void StandFrom(float metres)
        {
            Vector3 den = hunt.Den.position;
            for (int i = 0; i < 48; i++)
            {
                Vector3 at = den + Quaternion.Euler(0f, i * 7.5f, 0f) * Vector3.forward * metres;
                if (!Physics.Raycast(at + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 80f, ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.9f || Mathf.Abs(hit.point.y - den.y) > 9f || Physics.CheckSphere(hit.point + Vector3.up * 1.1f, 0.7f)) continue;
                Put(hit.point + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.ProjectOnPlane(den - hit.point, Vector3.up)));
                return;
            }
            Assert.Fail("nowhere to stand " + metres + " m from " + hunt.Next.Name);
        }

        IEnumerable<IHunted> Alive => hunt.Here.SelectMany(h => h.GetComponentsInChildren<IHunted>()).Where(h => !h.Fallen);

        /// <summary>One shot, wherever it stands.</summary>
        static void Shoot(IHunted one, float strength, Means with)
        {
            if (one is Pack pack)
            {
                foreach (Hound dog in ((Component)pack).transform.parent.GetComponentsInChildren<Hound>().Where(d => !d.Dead).Take(1)) Hit(dog, strength, with);
                return;
            }
            Hit((Component)one, strength, with);
        }

        static void Hit(Component it, float strength, Means with)
        {
            Vector3 at = it.transform.position + Vector3.up * 1.2f;
            foreach (ITakesAHit target in it.GetComponents<ITakesAHit>()) target.Struck(new Blow(at, it.transform.forward, strength, with));
        }

        IEnumerator BringDown(Means with, float strength)
        {
            for (int shot = 0; shot < 400 && hunt.Here.Count > 0; shot++)
            {
                foreach (IHunted one in Alive.ToArray()) Shoot(one, strength, with);
                yield return Wait(0.15f);
            }
        }

        // ---- the tests ----

        [UnityTest]
        public IEnumerator EachWaitsInTheOpenAndFarFromTheStreetWhereTheStoryBegins()
        {
            for (int i = 0; i < 10; i++)
            {
                hunt.Restore(i);
                Vector3 den = hunt.Den.position;
                Assert.Greater(new Vector2(den.x - 0f, den.z - 40f).magnitude, 78f, hunt.Next.Name + " would come while she is still learning to walk");
                Vector2 place = PlaceNames.All.First(p => p.Name == hunt.Next.Where).At;
                var there = new Vector2(den.x, den.z);
                if (hunt.Next.Where == "DAM") place = new Vector2(Land.DamX, Mathf.Clamp(there.y, Land.DamSouth, Land.DamNorth)); // it is a hundred and forty metres long, and the map names its middle
                Assert.Less(Vector2.Distance(place, there), 75f, hunt.Next.Name + " is not where the map says");
                Assert.IsFalse(Physics.Raycast(den + Vector3.up * 0.5f, Vector3.up, 20f, ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore), hunt.Next.Name + " has a roof over it");
                Debug.Log("[den] " + (i + 1) + " " + hunt.Next.Name + " " + den.ToString("0.0") + " " + Vector2.Distance(place, new Vector2(den.x, den.z)).ToString("0") + " m from " + hunt.Next.Where);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryOneOfTheTenComesFightsFallsAndGivesWhatItKept([NUnit.Framework.Range(0, 9)] int level)
        {
            hunt.Restore(level);
            HuntLadder.Rung rung = hunt.Next;
            var wounds = wren.GetComponent<Wounds>();
            StandFrom(80f);
            yield return Wait(0.5f);
            Assert.IsFalse(hunt.Out, rung.Name + " comes from too far away");
            Assert.That(hud.Words, Does.Contain(rung.Name));
            Assert.That(hud.Words, Does.Contain(rung.Where));

            StandFrom(34f);
            yield return Wait(1f);
            Assert.IsTrue(hunt.Out, rung.Name + " does not come");
            Assert.AreEqual(rung.Count, hunt.Here.Count);
            Assert.IsTrue(hunt.Here.All(h => h.activeInHierarchy));
            Assert.That(hud.Called, Is.EqualTo(rung.Name));
            yield return Wait(4f);
            Assert.Greater(hunt.Left, 0.95f, rung.Name + " is hurt before anybody has shot");
            Assert.IsTrue(hunt.Out, rung.Name + " went away again");

            int coins = purse.Coins;
            bool bell = level == 9;
            yield return BringDown(bell ? Means.Bell : Means.Shot, bell ? 12f : 1.6f);
            Assert.AreEqual(level + 1, hunt.Level, rung.Name + " cannot be killed: " + hunt.Left);
            Assert.IsFalse(hunt.Out);
            if (rung.Reward != Weapon.Make.Plain)
            {
                Assert.IsTrue(armed.Rack.Single(w => w.Made == rung.Reward).Hers, "nothing for it");
                Assert.That(hud.Says, Does.Contain("LEVEL " + (level + 1)).And.Contain(Weapon.Of(rung.Reward).Label));
            }
            else Assert.That(hud.Says, Does.Contain("DEAD"));
            Assert.LessOrEqual(hud.Says.Length, 100);
            yield return Wait(1.5f);
            Assert.Greater(hud.OverShown, 0.5f);
            Debug.Log("[hunt] " + rung.Name + ": coins " + (purse.Coins - coins) + ", heaps " + Coins.Everywhere.Count(c => !c.Lost) + ", wounds " + wounds.Level);
        }

        [UnityTest]
        public IEnumerator OnlyTheBellGunHurtsTheLamplighterAndThenHeLiesThere()
        {
            hunt.Restore(9);
            StandFrom(40f);
            yield return Wait(1f);
            var tall = hunt.Here[0].GetComponentInChildren<Lamplighter>();
            for (int i = 0; i < 40; i++)
            {
                tall.Struck(new Blow(tall.transform.position + Vector3.up * 2f, Vector3.forward, 10f, Means.Shot));
                yield return Wait(0.05f);
            }
            Assert.AreEqual(1f, tall.Life, 0.001f, "a plain shot hurts him");
            yield return BringDown(Means.Bell, 12f);
            Assert.IsTrue(hunt.Done);
            Assert.AreEqual(Lamplighter.Mood.Dead, tall.State);
            yield return Wait(4f);
            var animator = tall.GetComponentInChildren<Animator>();
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Fall"));
            Transform head = animator.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("Head"));
            Assert.Less(head.position.y - tall.transform.position.y, 0.9f, "he still stands");
            Vector3 there = tall.transform.position;
            yield return Wait(2f);
            Assert.Less(Vector3.Distance(there, tall.transform.position), 0.05f, "he walks on");
        }

        [UnityTest]
        public IEnumerator WhoRunsAwayFindsItWholeAgain()
        {
            StandFrom(34f);
            yield return Wait(1f);
            foreach (IHunted one in Alive.ToArray()) Shoot(one, 1f, Means.Shot);
            yield return Wait(0.3f);
            Assert.Less(hunt.Left, 0.95f);
            StandFrom(190f);
            yield return Wait(1f);
            Assert.IsFalse(hunt.Out, "it follows her through the whole county");
            Assert.AreEqual(0, hunt.Level);
            StandFrom(34f);
            yield return Wait(1f);
            Assert.IsTrue(hunt.Out);
            Assert.AreEqual(1f, hunt.Left, 0.001f);
        }

        [UnityTest]
        public IEnumerator WhileSomethingElseGoesOnTheyWait()
        {
            hunt.Open = false;
            StandFrom(34f);
            yield return Wait(1f);
            Assert.IsFalse(hunt.Out);
            Assert.IsFalse(MapPage.Hunted.HasValue);
            Assert.Less(hud.CornerShown, 0.01f);
            hunt.Open = true;
            yield return Wait(1f);
            Assert.IsTrue(hunt.Out);
            hunt.Open = false;
            yield return Wait(0.1f);
            Assert.IsFalse(hunt.Out);
        }

        [UnityTest]
        public IEnumerator TheMapShowsWhereItIs()
        {
            StandFrom(80f);
            yield return Wait(0.5f);
            Assert.IsTrue(MapPage.Hunted.HasValue);
            Assert.Less(Vector3.Distance(MapPage.Hunted.Value, hunt.Den.position), 0.1f);
            MapPage page = Object.FindFirstObjectByType<CornerMap>().Page;
            Assert.IsTrue(page.Prey.gameObject.activeSelf);
            Vector2 half = ((RectTransform)page.transform).rect.size * 0.5f;
            Put(new Vector3(0f, 0.3f, 20f), Quaternion.identity);
            yield return Wait(0.3f);
            Vector2 at = page.Prey.anchoredPosition;
            Assert.Less(Mathf.Abs(at.x), half.x);
            Assert.Less(Mathf.Abs(at.y), half.y);
        }
    }
}
