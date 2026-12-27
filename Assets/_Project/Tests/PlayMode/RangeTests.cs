using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Fact = Drawdown.Story.Fact;
using Guest = Drawdown.GunClub.Guest;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The gun club, where everything can be called and tried out, and nothing of it counts.</summary>
    public class RangeTests : PlayedStory
    {
        static readonly Guest[] Everybody = (Guest[])Enum.GetValues(typeof(Guest));
        static readonly Guest[] Mortal = { Guest.Drowned, Guest.Dogs, Guest.Stag, Guest.Giant, Guest.Tenant, Guest.Echo };

        GunClub range;
        Armed armed;

        [UnitySetUp]
        public IEnumerator Club()
        {
            range = Object.FindFirstObjectByType<GunClub>();
            armed = wren.GetComponent<Armed>();
            Wildlife.Wanted = true;
            yield return null;
        }

        [TearDown]
        public void Shut() => Wildlife.Wanted = false;

        IEnumerator Practise()
        {
            chapter.Practise();
            yield return Wait(0.5f);
        }

        // ---- getting there ----

        [UnityTest]
        public IEnumerator TheTitleHasARowForItAndItLeadsUnderTheRoof()
        {
            int row = Enumerable.Range(0, chapter.Menu.Count).First(i => chapter.Menu.WordsOf(i) == "SHOOTING RANGE");
            for (int i = 0; i < row; i++) yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            yield return Wait(1.6f);
            Assert.IsTrue(chapter.Practising);
            Assert.AreEqual(Chapter.Part.Playing, chapter.Now);
            Assert.IsFalse(chapter.Menu.IsOpen);
            Assert.Less(Flat(wren.transform.position - range.Stand.position), 0.6f);
            Assert.Greater(Vector3.Dot(wren.transform.forward, Vector3.forward), 0.9f, "she looks down the range");
            Assert.IsTrue(Physics.Raycast(wren.transform.position + Vector3.up, Vector3.up, 4f, ~0, QueryTriggerInteraction.Ignore), "there is no roof over her");
            Assert.IsTrue(wren.GetComponent<CharacterController>().isGrounded, "she does not stand on anything");
        }

        [UnityTest]
        public IEnumerator EveryWeaponIsHersAndTheRoundsNeverRunOut()
        {
            yield return Practise();
            foreach (Weapon.Kind kind in Enum.GetValues(typeof(Weapon.Kind))) Assert.IsTrue(armed.Rack.Where(w => w.Is == kind).All(w => w.Hers), kind.ToString());
            foreach (Weapon gun in armed.Rack.Where(w => !w.Can.Swings))
            {
                for (int i = 0; i < 90; i++)
                {
                    if (gun.Loaded == 0) gun.Load();
                    Assert.Greater(gun.Loaded, 0, gun.Is + " has run out after " + i);
                    gun.Spend();
                    if (i % 6 == 5) yield return null;
                }
            }
        }

        [UnityTest]
        public IEnumerator NobodyComesUncalledAndNobodyRings()
        {
            yield return Practise();
            yield return Wait(12f);
            CollectionAssert.IsEmpty(Hunting().Select(h => ((MonoBehaviour)h).name), "it is here though nobody has called it");
            CollectionAssert.IsEmpty(said);
            Assert.IsFalse(Object.FindObjectsByType<Animal>(FindObjectsSortMode.None).Any());
        }

        static IEnumerable<IHunter> Hunting() => Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IHunter>();

        // ---- the list ----

        [UnityTest]
        public IEnumerator TabOpensTheListAndEverythingWaitsUntilItIsClosed()
        {
            yield return Practise();
            yield return Wait(1.5f);
            yield return Press(Key.Tab);
            Assert.IsTrue(range.Choosing);
            Assert.AreEqual(0f, Time.timeScale);
            foreach (Guest who in Everybody) Assert.IsTrue(Enumerable.Range(0, range.List.Count).Any(i => range.List.WordsOf(i) == GunClub.NameOf(who)), who + " is not on it");
            Vector3 at = wren.transform.position;
            yield return Press(Key.S);
            Assert.AreEqual(1, range.List.Selected);
            Assert.AreEqual(GunClub.HowItDies(Everybody[1]), range.Tells, "the line beside the list says how that one dies");
            yield return Press(Key.Escape);
            Assert.IsFalse(range.Choosing);
            Assert.IsFalse(chapter.Paused, "the same press must not open the other list");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(at, wren.transform.position);
            yield return Press(Key.Escape);
            Assert.IsTrue(chapter.Paused);
        }

        [UnityTest]
        public IEnumerator WhoeverIsChosenFromTheListComes()
        {
            yield return Practise();
            yield return Wait(1.5f);
            yield return Press(Key.Tab);
            yield return Press(Key.Enter);
            Assert.IsFalse(range.Choosing);
            Assert.AreEqual(1f, Time.timeScale);
            yield return Wait(0.5f);
            Assert.AreEqual(1, Hunting().Count());
            Assert.AreEqual(GunClub.HowItDies(Everybody[0]), chapter.Goal.Words);
            Assert.IsTrue(chapter.Goal.Shown);
        }

        [Test]
        public void EveryLineIsOneSheCanWriteAndFitsOnTheScreen()
        {
            foreach (Guest who in Everybody)
            {
                string name = GunClub.NameOf(who), how = GunClub.HowItDies(who);
                Assert.That(name.Length, Is.InRange(3, 30), name);
                Assert.That(how.Length, Is.InRange(10, 54), how + " has " + how.Length + " letters");
                foreach (char letter in name + how) Assert.IsTrue(HandAlphabet.CanWrite(letter), "'" + letter + "' in " + how);
            }
        }

        // ---- they come ----

        [UnityTest]
        public IEnumerator EveryOneOfThemComesWhenItIsCalled([ValueSource(nameof(Everybody))] Guest who)
        {
            yield return Practise();
            range.Call(who);
            if (who == Guest.Tenant) Put(range.House.Somewhere(new System.Random(4)), 0f);
            yield return Until(() => range.Come(who), 25f, who + " does not come");
            Assert.Less(Flat(range.PlaceOf(who).position - wren.transform.position), 95f, who + " is too far away to be found");
            foreach (var skin in range.Here.SelectMany(o => o.GetComponentsInChildren<SkinnedMeshRenderer>())) Assert.IsTrue(skin.gameObject.activeInHierarchy, skin.name);
        }

        /// <summary>She may stand on a bed or a step. What is after her must still find the door, and not walk against the wall between them.</summary>
        [UnityTest]
        public IEnumerator TheWayLeadsToHerWhereverSheStandsInTheHouse()
        {
            yield return Practise();
            var way = new Footpath(true);
            Vector3 from = new Vector3(270.7f, 11.67f, -9.68f), her = new Vector3(271f, 12.18f, -14.25f);
            Assert.IsTrue(range.House.Contains(from) && range.House.Contains(her));
            Assert.Greater(Vector3.Distance(way.Next(from, her), her), 1f, "it goes straight for her, through the wall");
        }

        [UnityTest]
        public IEnumerator WhateverCanDieDiesAsItsLineSays([ValueSource(nameof(Mortal))] Guest who)
        {
            yield return Practise();
            range.Call(who);
            if (who == Guest.Tenant) Put(range.House.Somewhere(new System.Random(4)), 0f);
            yield return Until(() => range.Come(who), 25f, who + " does not come");
            yield return Kill(who);
            yield return Until(() => range.Dead(who), 3f, who + " does not die as its line says");
            yield return Wait(0.3f);
            Assert.AreEqual(GunClub.Another, chapter.Goal.Words);
        }

        IEnumerator Kill(Guest who)
        {
            float shot = Weapon.Of(Weapon.Kind.Pistol).Power, rifle = Weapon.Of(Weapon.Kind.Rifle).Power, knife = Weapon.Of(Weapon.Kind.Knife).Power;
            switch (who)
            {
                case Guest.Drowned:
                    var drowned = range.Here.Select(o => o.GetComponent<Drowned>()).Single();
                    drowned.Struck(new Blow(drowned.At, Vector3.forward, shot));
                    Assert.IsFalse(drowned.Dead, "one is not enough");
                    drowned.Struck(new Blow(drowned.At, Vector3.forward, shot));
                    break;
                case Guest.Dogs:
                    foreach (Hound dog in range.Here.Select(o => o.GetComponentInChildren<Pack>()).Single().Out)
                        for (int i = 0; i < 2; i++) dog.Struck(new Blow(dog.transform.position, Vector3.forward, 2f, Means.Edge));
                    break;
                case Guest.Stag:
                    var stag = range.Here.Select(o => o.GetComponent<Stag>()).Single();
                    Vector3 car = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t => t.name == "CoveredCar" && Flat(t.position - range.Stand.position) < 60f).position;
                    Vector3 between = Vector3.ProjectOnPlane(car - stag.transform.position, Vector3.up).normalized;
                    Put(car + between * 3.2f, 0f); // right behind it: from further away it sees the car and goes round
                    yield return Wait(0.5f);
                    Armed.Flash(wren.transform.position + Vector3.up);
                    yield return Until(() => stag.State == Stag.Mood.Dazed, 15f, "it does not run into the car");
                    stag.Struck(new Blow(stag.transform.position, Vector3.forward, rifle));
                    break;
                case Guest.Giant:
                    var giant = range.Here.Select(o => o.GetComponent<MossGiant>()).Single();
                    yield return Until(() => giant.State >= MossGiant.Mood.Walking, 12f, "it does not get up");
                    for (int i = 0; i < MossGiant.Bears; i++)
                    {
                        Vector3 beside = giant.transform.position + giant.transform.forward * 6f;
                        for (float t = 0f; t < 25f && giant.State != MossGiant.Mood.Open; t += Step)
                        {
                            if (giant.State == MossGiant.Mood.Listening || giant.State == MossGiant.Mood.Walking) giant.Struck(new Blow(beside, giant.transform.forward * -1f, 0.1f, Means.Edge));
                            yield return null;
                        }
                        Assert.AreEqual(MossGiant.Mood.Open, giant.State);
                        giant.Struck(new Blow(giant.transform.position, giant.transform.forward, rifle));
                        yield return null;
                    }
                    break;
                case Guest.Tenant:
                    var tenant = range.Here.Select(o => o.GetComponent<Tenant>()).Single();
                    foreach (Light lamp in range.House.Lamps) lamp.intensity = 6f;
                    if (!wren.GetComponentInChildren<Torch>(true).On) yield return Press(Key.T);
                    yield return Until(() =>
                    {
                        wren.GetComponent<PlayerInputReader>().LookAlong(Quaternion.LookRotation(Vector3.ProjectOnPlane(tenant.transform.position - wren.transform.position, Vector3.up)).eulerAngles.y);
                        return tenant.Lit;
                    }, 12f, "no light falls on it");
                    for (int i = 0; i < 3; i++) tenant.Struck(new Blow(tenant.At + Vector3.up, Vector3.forward, knife, Means.Edge));
                    break;
                case Guest.Echo:
                    var echo = range.Here.Select(o => o.GetComponent<Echo>()).Single();
                    for (int i = 0; i < 6; i++) echo.Struck(new Blow(echo.At + Vector3.up, Vector3.forward, rifle));
                    break;
            }
        }

        [UnityTest]
        public IEnumerator TheyCanAllBeSentAwayAgain()
        {
            yield return Practise();
            foreach (Guest who in Everybody) range.Call(who);
            yield return Wait(3f);
            Assert.Greater(Hunting().Count(), 4);
            range.SendAway();
            yield return Wait(1f);
            CollectionAssert.IsEmpty(Hunting().Select(h => ((MonoBehaviour)h).name));
            Assert.IsFalse(Object.FindObjectsByType<Animal>(FindObjectsSortMode.None).Any());
            Assert.AreEqual(0f, Hunters.Threat, 0.001f, "nothing is left to be afraid of");
            Assert.AreEqual("", chapter.Goal.Words);
        }

        [UnityTest]
        public IEnumerator TheLineCanBeReadAgainstTheSky()
        {
            yield return Practise();
            range.Call(Guest.Giant);
            yield return Wait(1f);
            var words = Object.FindFirstObjectByType<GoalHud>().GetComponentsInChildren<HandLettering>().Single(w => w.Words == GunClub.HowItDies(Guest.Giant));
            var shade = words.transform.parent.GetComponentInChildren<WordShade>();
            Assert.IsNotNull(shade, "nothing dark behind it");
            Assert.Less(shade.transform.GetSiblingIndex(), words.transform.GetSiblingIndex(), "it lies in front of the words");
            Assert.Greater(shade.rectTransform.rect.width, words.Width);
        }

        [UnityTest]
        public IEnumerator WhatIsHuntedHereRunsAwayFromHer([Values(Guest.Deer, Guest.Fox)] Guest who, [Values(1, 2, 3, 4, 5, 6)] int dice)
        {
            yield return Practise();
            UnityEngine.Random.InitState(dice);
            range.Call(who);
            yield return Until(() => range.Come(who), 5f, who + " does not come");
            var woods = Object.FindFirstObjectByType<Wildlife>();
            Animal[] all = who == Guest.Deer ? woods.Deer : woods.Foxes.Take(1).ToArray();
            Vector3 her = range.Stand.position;
            Vector3[] stood = all.Select(one => one.transform.position).ToArray();
            WorldSound.Make(new WorldSound(null, 0, her, Weapon.Of(Weapon.Kind.Rifle).Carry));
            for (float t = 0f; t < 5f; t += Step)
            {
                yield return null;
                for (int i = 0; i < all.Length; i++)
                    Assert.Greater(Flat(all[i].transform.position - her), Flat(stood[i] - her) - 4f, $"{who} {i} runs towards her, after {t:F1} s from {stood[i]} to {all[i].transform.position}");
            }
            for (int i = 0; i < all.Length; i++) Assert.Greater(Flat(all[i].transform.position - stood[i]), 20f, $"{who} {i} does not get away from {stood[i]}, it is at {all[i].transform.position}");
        }

        [UnityTest]
        public IEnumerator WhoeverHasDiedCanBeCalledAgain([Values(Guest.Tenant, Guest.Birds, Guest.Fox)] Guest who)
        {
            yield return Practise();
            for (int i = 0; i < 2; i++)
            {
                range.Call(who);
                if (who == Guest.Tenant) Put(range.House.Somewhere(new System.Random(4)), 0f);
                yield return Until(() => range.Come(who), 25f, who + " does not come, time " + (i + 1));
                Assert.IsFalse(range.Dead(who));
                if (who == Guest.Tenant) yield return Kill(who);
                else if (who == Guest.Fox) Object.FindFirstObjectByType<Wildlife>().Foxes[0].Struck(new Blow(Vector3.zero, Vector3.forward, 4.5f));
                else
                {
                    var flock = range.PlaceOf(who).parent.GetComponentInChildren<WireFlock>();
                    var birds = flock.GetComponentInParent<WireBirds>();
                    foreach (Vector3 perch in birds.Flocks[0].perches) flock.Struck(new Blow(perch, Vector3.forward, 1f));
                }
                yield return Until(() => range.Dead(who), 14f, who + " is not dead, time " + (i + 1));
            }
        }

        [UnityTest]
        public IEnumerator WhoeverIsCaughtComesRoundUnderTheRoof()
        {
            yield return Practise();
            range.Call(Guest.Drowned);
            yield return Wait(0.5f);
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            var it = range.Here.Single().GetComponent<Drowned>();
            Put(it.transform.position + Vector3.back * 2.5f, 180f);
            for (int i = 0; i < 40 && !wake.Happening; i++)
            {
                WorldSound.Make(new WorldSound(null, 0, wren.transform.position, 60f));
                yield return Wait(0.5f);
            }
            Assert.IsTrue(wake.Happening, "it does not take her");
            yield return Until(() => !wake.Happening, 20f, "she does not come round");
            Assert.Less(Flat(wren.transform.position - range.Stand.position), 0.6f);
        }

        [UnityTest]
        public IEnumerator TheTinsStandUpAgainByThemselves()
        {
            yield return Practise();
            Tin[] tins = Object.FindObjectsByType<Tin>(FindObjectsSortMode.None);
            Assert.Greater(tins.Length, 4);
            foreach (Tin one in tins) one.Struck(new Blow(one.transform.position, Vector3.forward, 1.6f));
            yield return Wait(1.5f);
            Assert.IsTrue(tins.All(t => t.Fell), "they are still standing");
            yield return Until(() => tins.All(t => !t.Fell), 12f, "they lie there for ever");
        }

        // ---- and nothing of it counts ----

        [UnityTest]
        public IEnumerator TheSavedEveningIsNotTouched()
        {
            chapter.Continue(new SavedGame { happened = Fact.MetOdell });
            yield return Wait(0.3f);
            typeof(Chapter).GetMethod("Save", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(chapter, null);
            string file = Directory.GetFiles(folder).Single(), before = File.ReadAllText(file);
            yield return Reload();
            Assert.AreEqual("GO ON", chapter.Menu.WordsOf(0));
            yield return Practise();
            range.Call(Guest.Drowned);
            yield return Wait(0.5f);
            yield return Kill(Guest.Drowned);
            foreach (Found one in Object.FindObjectsByType<Found>(FindObjectsSortMode.None).Take(2)) one.Take();
            yield return Wait(2f);
            chapter.SendMessage("OnApplicationQuit", SendMessageOptions.DontRequireReceiver);
            Assert.AreEqual(before, File.ReadAllText(file));
            yield return Reload();
            Assert.AreEqual("GO ON", chapter.Menu.WordsOf(0));
            Assert.IsFalse(chapter.Practising);
            Assert.Greater(Hunting().Count(), 4, "they are back in their places");
        }

        IEnumerator Reload()
        {
            yield return Load();
            yield return Club();
        }

        [UnityTest]
        public IEnumerator TheClubIsThereInTheStoryTooButNobodyCanBeCalled()
        {
            yield return Begin();
            Assert.IsFalse(chapter.Practising);
            Put(range.Stand.position, 0f);
            yield return Wait(1f);
            yield return Press(Key.Tab);
            Assert.IsFalse(range.Choosing);
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
