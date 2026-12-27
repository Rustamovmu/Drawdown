using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Fact = Drawdown.Story.Fact;
using Object = UnityEngine.Object;

namespace Drawdown.Tests
{
    /// <summary>One night with the watchman's clock, from ten until six, in the real town.</summary>
    public class NightShiftTests : PlayedStory
    {
        NightShift night;

        void Look() => night = Object.FindFirstObjectByType<NightShift>();

        IEnumerator Out(int number = 412)
        {
            Look();
            chapter.GoOut(number);
            yield return Wait(0.4f);
        }

        /// <summary>Nothing disturbs her while something else is looked at.</summary>
        IEnumerator OutAlone(int number = 412)
        {
            Director.Wanted = false;
            yield return Out(number);
            night.Nobody = true;
            foreach (IHunter one in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IHunter>().ToArray()) ((MonoBehaviour)one).gameObject.SetActive(false);
        }

        [TearDown]
        public void Again()
        {
            Director.Wanted = false; // as everybody else expects it, see WithoutTheStory
            NightShift.Next = 0;
        }

        new IEnumerator Choose(string row)
        {
            int at = Enumerable.Range(0, chapter.Menu.Count).First(i => chapter.Menu.WordsOf(i).StartsWith(row));
            while (chapter.Menu.Selected != at) yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
        }

        new IEnumerable<string> Rows => Enumerable.Range(0, chapter.Menu.Count).Select(i => chapter.Menu.WordsOf(i));

        IEnumerator StandBefore(KeyPost post)
        {
            Vector3 to = post.transform.position - post.Front;
            Put(post.Front + Vector3.up * 0.15f, Quaternion.LookRotation(Footpath.Flat(to)).eulerAngles.y);
            yield return Wait(0.4f);
        }

        // ---- getting there ----

        [UnityTest]
        public IEnumerator TheTitleLeadsToTheNightEverybodyHasToday()
        {
            Look();
            yield return Choose("NIGHT SHIFT");
            Assert.AreEqual(Chapter.Part.Title, chapter.Now);
            int tonight = NightPlan.Tonight(DateTime.Now);
            CollectionAssert.Contains(Rows, "TONIGHT, NUMBER " + tonight);
            yield return Choose("TONIGHT");
            yield return Wait(1.4f);
            Assert.IsTrue(chapter.OnShift);
            Assert.AreEqual(tonight, night.Plan.Number);
            Assert.AreEqual(Chapter.Part.Playing, chapter.Now);
            Assert.IsFalse(chapter.Menu.IsOpen);
        }

        [UnityTest]
        public IEnumerator TheNumberOfAFriendCanBeTyped()
        {
            Look();
            yield return Choose("NIGHT SHIFT");
            int row = Rows.ToList().FindIndex(r => r.StartsWith("A FRIEND'S NIGHT"));
            while (chapter.Menu.Selected != row) yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            Assert.IsFalse(chapter.OnShift, "there is no number yet");
            foreach (Key key in new[] { Key.Digit4, Key.Digit1, Key.Digit2 }) yield return Press(key);
            Assert.AreEqual("A FRIEND'S NIGHT, NUMBER 412", chapter.Menu.WordsOf(row));
            yield return Press(Key.Enter);
            yield return Wait(0.6f);
            Assert.AreEqual(412, night.Plan.Number);
        }

        [UnityTest]
        public IEnumerator SheHasThePistolAndTheKnifeAndTheTownIsEmpty()
        {
            yield return OutAlone();
            Armed armed = wren.GetComponent<Armed>();
            CollectionAssert.AreEquivalent(new[] { Weapon.Kind.Pistol, Weapon.Kind.Knife }, armed.Rack.Where(w => w.Hers).Select(w => w.Is));
            Assert.That(armed.Rack.Single(w => w.Is == Weapon.Kind.Pistol && w.Made == Weapon.Make.Plain).Spare, Is.InRange(4, 12));
            CollectionAssert.IsEmpty(Object.FindObjectsByType<Townsperson>(FindObjectsSortMode.None).Select(p => p.name), "somebody is still about");
            Assert.IsTrue(wren.GetComponent<CharacterController>().isGrounded);
        }

        [UnityTest]
        public IEnumerator NothingOfItTouchesTheStory()
        {
            new SavedGame { happened = Fact.MetOdell }.Store();
            string before = File.ReadAllText(Directory.GetFiles(folder).Single());
            yield return OutAlone();
            yield return StandBefore(night.Posts[0]);
            yield return Press(Key.E);
            chapter.Pause(true);
            yield return Wait(0.2f);
            yield return Choose("HOME");
            yield return Wait(0.5f);
            Assert.AreEqual(before, File.ReadAllText(Path.Combine(folder, "first chapter.json")));
            Assert.AreEqual(0f, Shader.GetGlobalFloat("_NightShare"), "it is still night on the title");
        }

        // ---- the keys ----

        [UnityTest]
        public IEnumerator SixLampsBurnAndTheOthersAreNotThere()
        {
            yield return OutAlone();
            Assert.AreEqual(NightPlan.Keys, night.Posts.Count);
            Assert.IsTrue(night.Posts.All(p => p.gameObject.activeInHierarchy && p.Lit));
            Assert.AreEqual(NightPlan.Keys, Object.FindObjectsByType<KeyPost>(FindObjectsSortMode.None).Length);
            StringAssert.StartsWith("A KEY HANGS AT ", chapter.Goal.Words);
            Assert.AreSame(night.Nearest.transform, chapter.Goal.Place);
        }

        [UnityTest]
        public IEnumerator EveryPostCanBeWalkedToAndStandsFree()
        {
            yield return OutAlone();
            KeyPost[] all = Object.FindObjectsByType<KeyPost>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(all.Length, 22);
            Assert.AreEqual(all.Length, all.Select(p => p.Place).Distinct().Count());
            foreach (Pieces around in Object.FindObjectsByType<Pieces>(FindObjectsSortMode.None)) around.enabled = false;
            var path = new NavMeshPath();
            var wrong = new List<string>();
            foreach (KeyPost post in all)
            {
                foreach (Pieces around in Object.FindObjectsByType<Pieces>(FindObjectsSortMode.None)) around.Look(post.transform.position, true);
                Physics.SyncTransforms();
                if (!Footpath.Leads(wren.transform.position, post.Front, 1.2f, path, out _)) wrong.Add(post.Place + ": no way leads there");
                if (Flat(post.Front - post.transform.position) > 1.5f) wrong.Add(post.Place + ": she would stand too far away");
                if (!Physics.Raycast(post.Front + Vector3.up, Vector3.down, out RaycastHit floor, 1.6f, ~0, QueryTriggerInteraction.Ignore)) wrong.Add(post.Place + ": there is no ground");
                else if (Mathf.Abs(floor.point.y - post.transform.position.y) > 0.35f) wrong.Add(post.Place + ": it hangs in the air by " + (post.transform.position.y - floor.point.y).ToString("0.00"));
                Collider[] own = post.GetComponentsInChildren<Collider>(true);
                Collider[] into = Physics.OverlapBox(post.transform.position + Vector3.up * 1.3f, new Vector3(0.10f, 0.9f, 0.05f), post.transform.rotation, ~0, QueryTriggerInteraction.Ignore).Except(own).ToArray();
                if (into.Length > 0) wrong.Add(post.Place + ": it stands in " + into[0].name);
            }
            Assert.IsEmpty(wrong, string.Join("; ", wrong));
        }

        [UnityTest]
        public IEnumerator AKeyPutsOutItsLampAndCanBeHeard()
        {
            yield return OutAlone();
            KeyPost post = night.Nearest;
            var heard = new List<WorldSound>();
            void Hear(WorldSound sound) => heard.Add(sound);
            yield return StandBefore(post);
            Assert.AreEqual("TURN THE KEY", Prompt());
            Assert.IsTrue(post.Lamp.isActiveAndEnabled);
            WorldSound.Made += Hear;
            yield return Press(Key.E);
            yield return Wait(KeyPost.Takes + 0.5f);
            WorldSound.Made -= Hear;
            Assert.IsFalse(post.Lit);
            Assert.IsFalse(post.Lamp.isActiveAndEnabled);
            Assert.AreNotEqual("TURN THE KEY", Prompt(), "it can be turned twice");
            Assert.AreEqual(1, night.Stamps.Count);
            Assert.AreEqual(post.Number, night.Stamps[0].key);
            Assert.AreEqual(night.Minute, night.Stamps[0].minute, 4f);
            Assert.IsTrue(heard.Any(s => s.Carry >= 30f && Flat(s.Position - post.transform.position) < 1f), "nobody can have heard that");
            Assert.AreNotSame(post, night.Nearest);
        }

        [UnityTest]
        public IEnumerator WhenAllSixAreDoneTheyBurnAgain()
        {
            yield return OutAlone();
            for (int i = 0; i < NightPlan.Keys; i++)
            {
                yield return StandBefore(night.Nearest);
                yield return Press(Key.E);
                yield return Wait(KeyPost.Takes + 0.3f);
                Assert.AreEqual(i + 1, night.Stamps.Count);
            }
            yield return Wait(2f);
            Assert.AreEqual(2, night.Round);
            Assert.IsTrue(night.Posts.All(p => p.Lit));
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5, 6 }, night.Stamps.Select(s => s.key));
        }

        [UnityTest]
        public IEnumerator TheRingRoundAPostLiesOverNeitherTheMapNorTheTape()
        {
            yield return OutAlone();
            var over = new List<string>();
            var look = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
            RectTransform ring = GameObject.Find("Where that is").transform.Find("Ring") as RectTransform;
            for (int turn = 0; turn < 360; turn += 20)
            {
                look.HorizontalAxis.Value = turn;
                chapter.Goal.Remind();
                yield return Wait(0.4f);
                Assert.Greater(Seen("Where that is"), 0.9f);
                foreach (string name in new[] { "Map in the corner", "Tape" })
                    if (Screenful(ring).Overlaps(Screenful((RectTransform)GameObject.Find(name).transform)) || Screenful((RectTransform)ring.Find("Far")).Overlaps(Screenful((RectTransform)GameObject.Find(name).transform)))
                        over.Add(name + " at " + turn);
            }
            Assert.IsEmpty(over, string.Join(", ", over));
        }

        static Rect Screenful(RectTransform panel)
        {
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners.Min(c => c.x), corners.Min(c => c.y), corners.Max(c => c.x), corners.Max(c => c.y));
        }

        [UnityTest]
        public IEnumerator TheMapSaysThatItsRingsAreKeysAndTheClockMakesRoomForIt()
        {
            yield return OutAlone();
            PaperMap map = Object.FindFirstObjectByType<PaperMap>();
            for (float t = 0f; t < 10f && Seen("Over the air") < 0.95f; t += Time.deltaTime) yield return null;
            Assert.AreEqual("GUS", chapter.Air.Speaker);
            Assert.Greater(Seen("Her clock"), 0.95f);
            yield return Press(Key.M);
            Assert.IsTrue(map.IsOpen);
            yield return Reading();
            Assert.Less(Seen("Over the air"), 0.05f, "what Gus says lies over the map");
            Assert.Less(Seen("Her clock"), 0.05f, "the clock lies over the name of the lake");
            Assert.AreEqual("KEYS THAT STILL HANG", map.transform.Find("The whole map/Sign 3").GetComponent<HandLettering>().Words);
            yield return Press(Key.M);
            yield return Reading();
            Assert.Greater(Seen("Her clock"), 0.95f, "it does not come back");
        }

        static IEnumerator Reading()
        {
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) yield return null; // while she reads, time stands still
        }

        // ---- somewhere else each time ----

        [UnityTest]
        public IEnumerator WeaponsKeysAndMonstersAreSomewhereElseEachNight()
        {
            yield return OutAlone(412);
            string keys = string.Join(",", night.Posts.Select(p => p.Place)), hill = Where<MossGiant>(), stag = Where<Stag>();
            var lay = Lies();
            var others = new List<(string keys, string hill, string stag)>();
            int moved = 0;
            foreach (int number in new[] { 413, 414, 415 })
            {
                yield return Load();
                yield return OutAlone(number);
                others.Add((string.Join(",", night.Posts.Select(p => p.Place)), Where<MossGiant>(), Where<Stag>()));
                var now = Lies();
                CollectionAssert.AreEquivalent(lay.Select(l => l.what), now.Select(l => l.what), "something has got lost");
                moved += now.Count(n => !lay.Any(l => l.what == n.what && (l.at - n.at).magnitude < 0.3f));
            }
            Assert.IsTrue(others.All(o => o.keys != keys));
            Assert.IsTrue(others.Any(o => o.hill != hill), "the hill always sleeps there");
            Assert.IsTrue(others.Any(o => o.stag != stag), "the stag always stands there");
            Assert.Greater(moved, 3 * 18, "nearly everything lies where it lay");
        }

        static string Where<T>() where T : Component => Vector3Int.RoundToInt(Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(it => it.GetComponentInParent<Hunt>(true) == null).transform.position).ToString();

        static List<(string what, Vector3 at)> Lies() => Found.Everywhere.Select(f => (f.Label, f.transform.position)).Concat(Bandage.Everywhere.Select(b => ("BANDAGE", b.transform.position))).ToList();

        [UnityTest]
        public IEnumerator WhateverLiesAboutLiesOnSomething()
        {
            yield return OutAlone(77);
            foreach (Pieces around in Object.FindObjectsByType<Pieces>(FindObjectsSortMode.None)) around.enabled = false;
            var wrong = new List<string>();
            foreach (Component one in Found.Everywhere.Cast<Component>().Concat(Bandage.Everywhere).ToArray())
            {
                foreach (Pieces around in Object.FindObjectsByType<Pieces>(FindObjectsSortMode.None)) around.Look(one.transform.position, true);
                Physics.SyncTransforms();
                Vector3 at = one.transform.position;
                string name = one.name + " at " + at;
                if (!one.gameObject.activeInHierarchy) wrong.Add(name + " sleeps though she stands beside it");
                if (one is Found found && found.Hangs) continue;
                float below = one.GetComponentInChildren<Renderer>().bounds.min.y;
                // On a shelf made of boards its middle may be over the gap between two of them.
                float[] under = new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }
                    .Where(o => Physics.Raycast(at + o * 0.03f + Vector3.up * 0.06f, Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore))
                    .Select(o => { Physics.Raycast(at + o * 0.03f + Vector3.up * 0.06f, Vector3.down, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore); return hit.point.y; }).ToArray();
                if (under.Length == 0) wrong.Add(name + " lies on nothing");
                else if (Mathf.Abs(below - under.Max()) > 0.05f) wrong.Add(name + " is " + (below - under.Max()).ToString("0.000") + " off what it lies on");
            }
            Assert.IsEmpty(wrong, string.Join("; ", wrong));
        }

        [UnityTest]
        public IEnumerator WhereTheHillSleepsItHasRoom()
        {
            yield return OutAlone();
            foreach (Pieces around in Object.FindObjectsByType<Pieces>(FindObjectsSortMode.None)) around.enabled = false;
            var wrong = new List<string>();
            foreach (Vector3[] way in night.Beds)
                for (int i = 1; i < way.Length; i++)
                {
                    foreach (Pieces around in Object.FindObjectsByType<Pieces>(FindObjectsSortMode.None)) around.Look(way[i], true);
                    Physics.SyncTransforms();
                    Vector3 from = way[i - 1] + Vector3.up * 3f, to = way[i] + Vector3.up * 3f;
                    Assert.Less(Vector3.Angle(to - from, Footpath.Flat(to - from)), 22f, "it is too steep from " + way[i - 1] + " to " + way[i]);
                    if (Physics.SphereCast(from, 1.7f, to - from, out RaycastHit hit, (to - from).magnitude, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<IHunter>() == null)
                        wrong.Add("from " + way[i - 1] + " it would walk through " + hit.collider.name + " at " + hit.point);
                }
            Assert.IsEmpty(wrong, string.Join("; ", wrong));
            Assert.GreaterOrEqual(night.Beds.Count, 4);
            Assert.GreaterOrEqual(night.Bends.Count, 6);
        }

        // ---- the hours ----

        [UnityTest]
        public IEnumerator TheNightLastsTwelveMinutesAndTheBellStrikesEveryHour()
        {
            yield return OutAlone();
            float before = night.Minute;
            yield return Wait(9f);
            Assert.AreEqual(before + 9f * NightPlan.Dawn / (12f * 60f), night.Minute, 0.6f);
            var strokes = new List<WorldSound>();
            void Hear(WorldSound sound)
            {
                if (sound.Cue.name == "ChapelBell") strokes.Add(sound);
            }
            WorldSound.Made += Hear;
            night.Pass(178.5f - night.Minute); // one o'clock is close
            yield return Wait(8f);
            Assert.AreEqual(1, strokes.Count);
            Assert.AreEqual("ONE O'CLOCK", night.Tells);
            night.Pass(238.5f - night.Minute);
            yield return Wait(8f);
            WorldSound.Made -= Hear;
            Assert.AreEqual(1 + 2, strokes.Count);
        }

        [UnityTest]
        public IEnumerator ItIsDarkAndTheMoonIsWhereItsLightComesFrom()
        {
            yield return Begin();
            float evening = RenderSettings.sun.intensity;
            Color above = RenderSettings.ambientSkyColor;
            yield return Load();
            yield return OutAlone();
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_NightShare"), 0.01f);
            Assert.Less(RenderSettings.sun.intensity, evening * 0.6f);
            Assert.Less(RenderSettings.ambientSkyColor.grayscale, above.grayscale * 0.5f);
            Assert.Greater(RenderSettings.sun.color.b, RenderSettings.sun.color.r, "the moon is not yellow");
            night.Pass(NightPlan.Dawn - 3f - night.Minute);
            yield return Wait(0.5f);
            Assert.Less(Shader.GetGlobalFloat("_NightShare"), 0.35f, "the sun does not come up");
            Assert.Greater(RenderSettings.ambientSkyColor.grayscale, above.grayscale * 0.45f);
        }

        // ---- who comes ----

        [UnityTest]
        public IEnumerator WhatComesStandsNearAPostAndSheHasNotSeenItCome()
        {
            Director.Wanted = false;
            yield return Out();
            foreach (var one in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IHunter>().Where(h => !(h is Drowned)).ToArray()) ((MonoBehaviour)one).gameObject.SetActive(false);
            var came = new List<Drowned>();
            foreach (Visit visit in night.Plan.Visits.Where(v => v.Who == Visit.Kind.Drowned).Take(4))
            {
                night.Pass(visit.Minute - 0.5f - night.Minute);
                var before = Drowned.All.ToDictionary(d => d, d => d.transform.position);
                yield return Wait(2f);
                Drowned[] now = Drowned.All.Where(d => d.isActiveAndEnabled && (!before.ContainsKey(d) || Flat(before[d] - d.transform.position) > 6f)).ToArray();
                Assert.AreEqual(visit.Several, now.Length, "at " + visit.Minute);
                foreach (Drowned one in now)
                {
                    Assert.Less(Flat(one.transform.position - night.Posts[visit.Post].transform.position), NightShift.Around + 6f);
                    Assert.Greater(Flat(one.transform.position - wren.transform.position), NightShift.FromHer - 1f);
                    came.Add(one);
                }
                if (night.Over) Assert.Fail("she has been caught: " + night.Result.by);
            }
            Assert.GreaterOrEqual(came.Count, 4);
        }

        [UnityTest]
        public IEnumerator HeWalksFromLampToLampThroughTheTown()
        {
            Director.Wanted = false;
            yield return Out();
            Visit his = night.Plan.Visits.First(v => v.Who == Visit.Kind.Lamplighter);
            foreach (var one in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IHunter>().Where(h => !(h is Lamplighter)).ToArray()) ((MonoBehaviour)one).gameObject.SetActive(false);
            night.Pass(his.Minute - 0.5f - night.Minute);
            night.Alone = true;
            yield return Wait(1.5f);
            Vector3 from = it.transform.position;
            Assert.Less(night.Posts.Min(p => Flat(p.Front - from)), 4f, "he does not begin at a lamp");
            float walked = 0f;
            for (int i = 0; i < 40; i++)
            {
                Vector3 was = it.transform.position;
                yield return Wait(1f);
                walked += Flat(it.transform.position - was);
                Assert.IsFalse(Physics.CheckSphere(it.transform.position + Vector3.up * 1.3f, 0.12f, ~(1 << Townsperson.Layer) & ~(1 << it.gameObject.layer), QueryTriggerInteraction.Ignore)
                    && Physics.OverlapSphere(it.transform.position + Vector3.up * 1.3f, 0.12f, ~0, QueryTriggerInteraction.Ignore).Any(c => !c.transform.IsChildOf(it.transform)), "he walks through a wall at " + it.transform.position);
            }
            Assert.Greater(walked, 22f, "he stands about");
        }

        [UnityTest]
        public IEnumerator EveryHourLeavesHerLessTime()
        {
            yield return Out();
            var director = Object.FindFirstObjectByType<Director>();
            float early = director.Haste;
            Assert.IsTrue(director.Bold, "nobody dares to come");
            night.Pass(300f - night.Minute);
            yield return Wait(0.2f);
            Assert.Greater(director.Haste, early * 1.4f);
        }

        // ---- the end of it ----

        IEnumerator BeCaught()
        {
            Drowned one = Drowned.All.First(d => d.isActiveAndEnabled);
            night.Alone = false;
            one.ComesUp(wren.transform.position + wren.transform.forward * 0.9f, Quaternion.LookRotation(-wren.transform.forward));
            yield return Until(() => night.Over, 25f, "it does not catch her");
        }

        [UnityTest]
        public IEnumerator BeingCaughtIsTheEndOfTheNight()
        {
            Director.Wanted = false;
            yield return Out();
            night.Pass(100f - night.Minute);
            yield return BeCaught();
            yield return Until(() => chapter.Menu.IsOpen, 8f, "nothing happens afterwards");
            Assert.IsFalse(night.Result.lived);
            Assert.AreEqual("THE DROWNED", night.Result.by);
            Assert.That(night.Result.minute, Is.InRange(100f, 125f));
            Assert.AreEqual(Chapter.Part.Card, chapter.Now);
            Assert.Greater(Seen("What is left of the night"), 0.9f);
            CollectionAssert.IsSubsetOf(new[] { "KEEP THE PICTURE", "ANOTHER NIGHT", "THE SAME NIGHT AGAIN", "HOME" }, Rows);
            float minute = night.Minute;
            yield return Wait(1f);
            Assert.AreEqual(minute, night.Minute, "the clock runs on");
        }

        [UnityTest]
        public IEnumerator AtSixSheHasLivedAndTheBestNightIsRemembered()
        {
            yield return OutAlone(88);
            yield return StandBefore(night.Nearest);
            yield return Press(Key.E);
            yield return Wait(KeyPost.Takes + 0.3f);
            night.Pass(NightPlan.Dawn - 1f - night.Minute);
            yield return Until(() => night.Over, 5f, "it does not get light");
            Assert.IsTrue(night.Result.lived);
            Assert.AreEqual(1, night.Result.keys);
            yield return Until(() => chapter.Menu.IsOpen, 20f, "nothing happens at dawn");
            NightResult best = NightBook.Load().Best;
            Assert.AreEqual(88, best.number);
            Assert.IsTrue(best.lived);
            yield return Choose("HOME");
            yield return Wait(0.3f);
            chapter = Object.FindFirstObjectByType<Chapter>();
            yield return Choose("NIGHT SHIFT");
            CollectionAssert.Contains(Rows, "BEST, NIGHT 88. DAWN, 1 KEY");
        }

        [UnityTest]
        public IEnumerator ThePictureCanBeKeptAndIsNotTheSameForEveryNight()
        {
            yield return OutAlone(88);
            var pictures = new List<Color32[]>();
            foreach (var result in new[]
            {
                new NightResult { number = 88, lived = true, minute = 480f, keys = 3, stamps = new[] { Stamp(1, 40f), Stamp(4, 170f), Stamp(2, 300f) } },
                new NightResult { number = 4127, lived = false, minute = 250f, keys = 1, by = "THE DOGS", stamps = new[] { Stamp(6, 90f) } }
            })
            {
                string path = night.Keep(result, folder);
                StringAssert.EndsWith(".png", path);
                var picture = new Texture2D(2, 2);
                Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(path)));
                Assert.AreEqual(1080, picture.width);
                Assert.AreEqual(1350, picture.height);
                pictures.Add(picture.GetPixels32());
                Object.Destroy(picture);
            }
            int different = Enumerable.Range(0, pictures[0].Length).Count(i => Mathf.Abs(pictures[0][i].g - pictures[1][i].g) > 25);
            Assert.That(different, Is.InRange(1500, 200000));
        }

        static NightResult.Stamp Stamp(int key, float minute) => new NightResult.Stamp { key = key, minute = minute };

        [UnityTest]
        public IEnumerator AnotherNightBeginsAtOnceWithoutTheTitle()
        {
            yield return OutAlone(88);
            night.Pass(NightPlan.Dawn - 1f - night.Minute);
            yield return Until(() => chapter.Menu.IsOpen, 20f, "nothing happens at dawn");
            yield return Choose("THE SAME NIGHT AGAIN");
            yield return Wait(0.8f);
            chapter = Object.FindFirstObjectByType<Chapter>();
            Look();
            Assert.IsTrue(chapter.OnShift);
            Assert.AreEqual(88, night.Plan.Number);
            Assert.Less(night.Minute, 5f);
            Assert.AreEqual(0, night.Stamps.Count);
        }
    }
}
