using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Fact = Drawdown.Story.Fact;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>The map in the corner and the one in her hands, in the real street with the real keys.</summary>
    public class MapInTheStreetTests : PlayedStory
    {
        CornerMap corner;
        PaperMap map;

        IEnumerator Evening(Fact happened)
        {
            PlayerPrefs.DeleteKey("map");
            if (happened == 0) yield return Begin();
            else yield return Continue(happened);
            corner = Object.FindFirstObjectByType<CornerMap>();
            map = Object.FindFirstObjectByType<PaperMap>();
            yield return Wait(1f);
        }

        static IEnumerator Reading()
        {
            yield return new WaitForSecondsRealtime(0.5f); // the other time stands still
        }

        static HandLettering NameOn(MapPage page, string name) => page.Names[System.Array.FindIndex(PlaceNames.All, p => p.Name == name)];

        [UnityTest]
        public IEnumerator TheSmallOneShowsWhereSheIs()
        {
            yield return Evening(0);
            Assert.IsTrue(corner.Shown);
            Assert.AreEqual(1f, Seen("Screen"), 0.01f);
            Put(new Vector3(0f, 2.4f, -100f), 90f);
            yield return Wait(1f);
            Assert.AreEqual("MAIN STREET", corner.Where);
            Assert.Less(corner.Page.Arrow.anchoredPosition.magnitude, 1f, "she is always in the middle of it");
            foreach (string near in new[] { "CINEMA", "BANK", "DRUGSTORE", "HARDWARE" }) Assert.IsTrue(NameOn(corner.Page, near).isActiveAndEnabled, near + " is missing");
            Assert.IsFalse(NameOn(corner.Page, "SAWMILL").isActiveAndEnabled, "that is far away");
            Assert.Less(NameOn(corner.Page, "CINEMA").rectTransform.anchoredPosition.x, 0f, "the cinema is in the west");
            Assert.Greater(NameOn(corner.Page, "BANK").rectTransform.anchoredPosition.x, 0f, "the bank is in the east");
        }

        [UnityTest]
        public IEnumerator TheArrowPointsWhereSheLooks()
        {
            yield return Evening(0);
            foreach (float yaw in new[] { 0f, 90f, 200f })
            {
                wren.GetComponent<PlayerInputReader>().LookAlong(yaw);
                yield return Wait(1.2f);
                Vector3 points = corner.Page.Arrow.up, looks = Camera.main.transform.forward;
                Assert.Less(Vector2.Angle(new Vector2(points.x, points.y), new Vector2(looks.x, looks.z)), 6f, "at " + yaw);
            }
        }

        [UnityTest]
        public IEnumerator EveryNameStandsBesideTheThingItNames()
        {
            yield return Evening(0);
            var things = new Dictionary<string, string> { { "ADA'S HOUSE", "Ada's house" }, { "GARAGE", "The garage" }, { "ARCHIVE", "Town archive" }, { "HOME", "Wren's house" }, { "BAIT SHOP", "Bait shop" },
                { "THE FARROWS", "The Farrows' house" }, { "EMPTY HOUSE", "Empty house" }, { "RADIO STATION", "Radio station" }, { "FILLING STATION", "Filling station" }, { "DINER", "Diner" }, { "SHERIFF", "Sheriff" },
                { "SCHOOL", "School" }, { "HARDWARE", "Hardware" }, { "CINEMA", "Cinema" }, { "WATER AUTHORITY", "Water Authority" }, { "CHURCH", "Church" }, { "HOSPITAL", "Hospital" }, { "SAWMILL", "SawShed" },
                { "FERRIS WHEEL", "FerrisStand" }, { "GHOST TRAIN", "GhostTrain" }, { "CAROUSEL", "Carousel" }, { "CAMP LODGE", "Camp lodge" }, { "CHAPEL", "OldPellChapel" }, { "MERCANTILE", "OldPellMercantile" }, { "MOTEL", "Motel" } };
            foreach (var pair in things)
            {
                // Some signs and some people are called the same.
                var thing = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == pair.Value).OrderByDescending(t => t.GetComponentsInChildren<Renderer>(true).Length).FirstOrDefault();
                Assert.IsNotNull(thing, pair.Value);
                var walls = thing.GetComponentsInChildren<MeshRenderer>(true);
                Assert.IsNotEmpty(walls, pair.Value + " has no walls");
                Bounds all = walls[0].bounds;
                foreach (MeshRenderer wall in walls) all.Encapsulate(wall.bounds);
                Vector2 at = PlaceNames.All.Single(p => p.Name == pair.Key).At;
                Assert.Less(Vector2.Distance(at, new Vector2(all.center.x, all.center.z)), 12f, pair.Key + " is somewhere else");
            }
        }

        [UnityTest]
        public IEnumerator SheUnfoldsTheWholeOneAndEverythingWaits()
        {
            yield return Evening(Fact.MetOdell);
            yield return Press(Key.M);
            Assert.IsTrue(map.IsOpen, "M does nothing");
            yield return Reading();
            Assert.AreEqual(1f, Seen("The whole map"), 0.01f);
            Assert.AreEqual(0f, Time.timeScale, "something can catch her while she reads");
            Vector3 at = wren.transform.position;
            Hold(Key.W);
            yield return Reading();
            LetGo();
            Assert.Less(Vector3.Distance(at, wren.transform.position), 0.01f, "she walks while she reads");
            foreach (string far in new[] { "SAWMILL", "FAIRGROUND", "HOSPITAL", "FARMHOUSE", "SUMMER CAMP", "PELL LAKE" }) Assert.IsTrue(NameOn(map.Page, far).isActiveAndEnabled, far + " is missing");
            Assert.IsTrue(map.GetComponentsInChildren<HandLettering>().Any(l => l.Words == chapter.Goal.Words && l.Words != ""), "it does not say what she wants to do");
            Assert.IsTrue(map.Page.Goal.gameObject.activeInHierarchy);
            Assert.AreEqual("WEAPONS YOU KNOW OF", map.transform.Find("The whole map/Sign 3").GetComponent<HandLettering>().Words);
            foreach (string panel in new[] { "Screen", "What she wants to do", "Where that is" }) Assert.Less(Seen(panel), 0.05f, panel + " is still in front of the map");

            yield return Press(Key.Escape);
            Assert.IsFalse(map.IsOpen);
            Assert.IsFalse(chapter.Paused, "the same key has stopped the evening too");
            Assert.AreEqual(1f, Time.timeScale);
            Hold(Key.W);
            yield return Wait(1f);
            Assert.Greater(Flat(wren.transform.position - at), 0.5f, "she cannot walk any more");
        }

        [UnityTest]
        public IEnumerator SheLooksCloserAndMovesIt()
        {
            yield return Evening(Fact.MetOdell);
            yield return Press(Key.M);
            Assert.IsFalse(NameOn(map.Page, "CINEMA").isActiveAndEnabled, "there is no room for that yet");
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(1f);
            Assert.Less(map.Page.Across, 500f);
            Assert.IsTrue(map.GetComponentsInChildren<HandLettering>().Any(l => l.Words == "W A S D"), "nobody says how");
            float before = map.Page.Centre.y;
            Hold(Key.S);
            yield return new WaitForSecondsRealtime(0.5f);
            LetGo();
            yield return null;
            Assert.Less(map.Page.Centre.y, before - 40f, "it does not move");
            Assert.IsTrue(NameOn(map.Page, "CINEMA").isActiveAndEnabled);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(1f);
            Assert.Greater(map.Page.Across, 1150f);
            yield return Press(Key.M);
            Assert.IsFalse(map.IsOpen);
        }

        [UnityTest]
        public IEnumerator NoNameIsWrittenOverAnother()
        {
            yield return Evening(Fact.MetOdell);
            foreach (Vector3 at in new[] { new Vector3(0f, 2.4f, -100f), new Vector3(0f, 0.5f, 30f), new Vector3(434f, 3f, 10f) })
            {
                Put(at, 0f);
                yield return Wait(0.5f);
                AllClear(corner.Page, 3);
            }
            Put(new Vector3(0f, 2.4f, -100f), 0f);
            yield return Press(Key.M);
            yield return Reading();
            AllClear(map.Page, 25);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(1f);
            AllClear(map.Page, 25);
            var weapons = map.Page.GetComponentsInChildren<HandLettering>().Where(n => n.name == "Kind").Select(n => n.Words).ToArray();
            Assert.GreaterOrEqual(weapons.Length, 6, "it does not say what lies there");
            CollectionAssert.Contains(weapons, "PISTOL");
        }

        /// <summary>At least so many names can be read, none lies over another, and none is cut off at the edge.</summary>
        static void AllClear(MapPage page, int most)
        {
            var seen = page.GetComponentsInChildren<HandLettering>().Where(n => n.Words != "").ToArray();
            Assert.GreaterOrEqual(seen.Length, most);
            var wrong = new List<string>();
            Rect sheet = ((RectTransform)page.transform).rect;
            for (int i = 0; i < seen.Length; i++)
            {
                Vector2[] mine = Letters(page, seen[i]);
                if (mine.Any(l => !sheet.Contains(l))) wrong.Add(seen[i].Words + " is cut off");
                for (int k = i + 1; k < seen.Length; k++)
                {
                    float tall = (seen[i].rectTransform.rect.height + seen[k].rectTransform.rect.height) * 0.5f;
                    if (mine.Any(l => Letters(page, seen[k]).Any(o => Vector2.Distance(l, o) < tall * 0.8f))) wrong.Add(seen[i].Words + " and " + seen[k].Words);
                }
            }
            Assert.IsEmpty(wrong, string.Join(", ", wrong));
        }

        /// <summary>The middle of every letter, on the page.</summary>
        static Vector2[] Letters(MapPage page, HandLettering name)
        {
            float wide = name.Width, tall = name.rectTransform.rect.height;
            int all = Mathf.Max(2, Mathf.CeilToInt(wide / tall * 2f));
            return Enumerable.Range(0, all).Select(i => (Vector2)page.transform.InverseTransformPoint(name.rectTransform.TransformPoint(name.rectTransform.rect.center + new Vector2(((i + 0.5f) / all - 0.5f) * wide, 0f)))).ToArray();
        }

        [UnityTest]
        public IEnumerator BeforeSheMeetsOdellNoWeaponIsMarked()
        {
            yield return Evening(0);
            Assert.IsFalse(Found.Everywhere.Any(MapPage.Knows), "nobody has told her yet");
        }

        [UnityTest]
        public IEnumerator OnceSheHasMetHimTheyAreOnIt()
        {
            yield return Evening(Fact.MetOdell);
            Assert.IsFalse(Found.Everywhere.Where(f => f.OnlyRounds).Any(MapPage.Knows));
            yield return Press(Key.M);
            yield return Reading();
            // Also those in houses that sleep because she is far away.
            var near = Object.FindObjectsByType<Found>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(f => !f.OnlyRounds && Flat(f.transform.position) < 115f).ToArray();
            Assert.GreaterOrEqual(near.Length, 9);
            Assert.AreEqual(near.Length, map.Page.GetComponentsInChildren<RingDrawn>().Count(r => r.name.StartsWith("Weapon")), "some are not on the map");
        }

        /// <summary>She opens the map, looks for the nearest red ring, walks there, and comes back with what lies there.</summary>
        [UnityTest]
        public IEnumerator SheFindsAWeaponWithNothingButTheMap()
        {
            yield return Evening(Fact.MetOdell);
            Put(new Vector3(0f, 0.3f, 48f), 180f); // before her own house
            yield return Press(Key.M);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(1f);
            float metres = map.Page.Across / ((RectTransform)map.Page.transform).rect.width;
            var ring = map.Page.GetComponentsInChildren<RingDrawn>().Where(r => r.name.StartsWith("Weapon")).OrderBy(r => Vector2.Distance(r.rectTransform.anchoredPosition, map.Page.Arrow.anchoredPosition)).First();
            Vector2 there = map.Page.Centre + ring.rectTransform.anchoredPosition * metres;
            string what = "THE " + ring.GetComponentInChildren<HandLettering>().Words; // and not YOUR PISTOL
            yield return Press(Key.M);

            Hold(Key.W, Key.LeftShift);
            float past = 0f;
            for (int i = 0; i < 30 * 40 && !Prompt().Contains(what); i++)
            {
                Vector2 way = there - new Vector2(wren.transform.position.x, wren.transform.position.z);
                wren.GetComponent<PlayerInputReader>().LookAlong(Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg + past);
                past = i > 15 && wren.Speed < 1f ? Mathf.Min(past + 6f, 90f) : Mathf.Max(past - 2f, 0f); // she goes round what is in her way
                yield return null;
            }
            LetGo();
            StringAssert.Contains(what, Prompt(), "she stands at " + wren.transform.position + " and it should be at " + there);
            yield return Wait(0.5f); // she comes to a stop
            StringAssert.Contains(what, Prompt(), "she has run past it, to " + wren.transform.position);
            int before = Found.Everywhere.Count;
            yield return Press(Key.E);
            yield return Wait(0.3f);
            Assert.AreEqual(before - 1, Found.Everywhere.Count, "she does not take it");
            yield return Press(Key.M);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(map.Page.GetComponentsInChildren<RingDrawn>().Any(r => r.name.StartsWith("Weapon") && Vector2.Distance(map.Page.Centre + r.rectTransform.anchoredPosition * metres, there) < 0.5f), "it is still on the map");
        }

        [UnityTest]
        public IEnumerator WhoeverDoesNotWantTheSmallOneHidesIt()
        {
            yield return Evening(Fact.MetOdell);
            yield return Press(Key.M);
            yield return Press(Key.Digit1);
            yield return Press(Key.M);
            yield return Wait(0.3f);
            Assert.IsFalse(corner.Shown);
            yield return Press(Key.M);
            yield return Press(Key.Digit1);
            yield return Press(Key.M);
            yield return Wait(0.3f);
            Assert.IsTrue(corner.Shown);
        }

        [UnityTest]
        public IEnumerator WhileSomebodyTalksToHerThereIsNoMap()
        {
            yield return Evening(0);
            Transform odell = Person("Odell").transform;
            Put(odell.position + odell.forward * 1.4f + Vector3.up * 0.1f, 0f);
            yield return Until(() => Prompt() == "TALK TO ODELL", 6f, "she cannot talk to him");
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "they do not talk");
            yield return Wait(1f);
            Assert.Less(Seen("Screen"), 0.05f, "the small map is in the picture");
            yield return Press(Key.M);
            Assert.IsFalse(map.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator WhatSheHasTakenFromAHouseFarAwayDoesNotComeBack()
        {
            yield return Wait(1f); // the title: far away the houses have gone to sleep
            var bat = Object.FindObjectsByType<Found>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(f => f.Is == Weapon.Kind.Bat && !f.OnlyRounds && !f.isActiveAndEnabled);
            chapter.Continue(new SavedGame { happened = Fact.MetOdell, taken = new[] { Found.KeyOf(bat) } });
            yield return Wait(0.5f);
            Put(bat.transform.position + Vector3.up * 0.3f, 0f);
            yield return Wait(2f);
            Assert.IsFalse(bat.isActiveAndEnabled, "it lies there again, and she has it already");
        }
    }
}
