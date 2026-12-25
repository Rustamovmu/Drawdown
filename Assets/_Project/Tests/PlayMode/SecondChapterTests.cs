using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Aim = Drawdown.Story.Aim;
using Fact = Drawdown.Story.Fact;

namespace Drawdown.Tests
{
    /// <summary>Thursday: the lamps came on, and somebody has clean shoes.</summary>
    public class SecondChapterTests : PlayedStory
    {
        const Fact Wednesday = Fact.MetOdell | Fact.HasTheBell | Fact.WasInLowTown | Fact.HasTheNotice | Fact.CameHome | Fact.ToldAda;
        const Fact Water = Wednesday | Fact.MetGus | Fact.MetCrewe | Fact.HeardTheWater;

        static SecondEvening Thursday => Object.FindFirstObjectByType<SecondEvening>();
        static Usable Thing(string name) => Object.FindObjectsByType<Usable>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(u => u.name == name);
        static bool HeIsThere => Person2("Crewe").gameObject.activeInHierarchy;
        static Townsperson Person2(string name) => Object.FindObjectsByType<Townsperson>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(p => p.name == name);

        /// <summary>Beside somebody, looking at them.</summary>
        void Meet(string name, float away = 1.5f)
        {
            Transform them = Person2(name).transform;
            Vector3 at = them.position + them.forward * away + Vector3.up * 0.1f;
            Put(at, Quaternion.LookRotation(-them.forward).eulerAngles.y);
        }

        /// <summary>At the gate book, reading, with her back to the door.</summary>
        void GoToTheBook()
        {
            Transform book = Thing("The gate book").transform;
            Vector3 way = Vector3.ProjectOnPlane(Thursday.WhereHeWaits.position - book.position, Vector3.up).normalized;
            Put(book.position + way * 1.1f + Vector3.down * 0.7f, Quaternion.LookRotation(-way).eulerAngles.y);
        }

        IEnumerator StraightInto(Fact happened)
        {
            yield return Continue(happened);
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 9f, "the evening does not begin");
            yield return Wait(0.2f);
        }

        IEnumerator TakeTheBook()
        {
            GoToTheBook();
            yield return Until(() => Prompt() == "READ THE GATE BOOK", 2f, "she cannot read it");
            yield return Press(Key.E);
            yield return Until(() => chapter.Reading, 1f, "she does not read it");
            Assert.AreEqual(0f, Time.timeScale, "something could take her while she reads");
            yield return Press(Key.E);
            yield return Until(() => chapter.Happened.HasFlag(Fact.HasTheGateBook), 1f, "she cannot take it");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Thing("The gate book").gameObject.activeInHierarchy, "it still lies there");
        }

        /// <summary>She turns round, as anybody would.</summary>
        IEnumerator TurnToTheDoor()
        {
            Vector3 way = Thursday.WhereHeWaits.position - wren.transform.position;
            wren.GetComponent<PlayerInputReader>().LookAlong(Quaternion.LookRotation(Vector3.ProjectOnPlane(way, Vector3.up)).eulerAngles.y);
            yield return Until(() => HeIsThere, 9f, "nobody stands behind her");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SheCanPlayItFromOdellsCallToNellsLastLine()
        {
            chapter.Continue(new SavedGame { happened = Wednesday });
            Assert.AreEqual(Chapter.Part.Between, chapter.Now);
            yield return Until(() => Seen("Which evening it is") > 0.9f, 3f, "nobody says which evening it is");
            Assert.IsTrue(GameObject.Find("Which evening it is").GetComponentsInChildren<HandLettering>().Any(l => l.Words == "THE LIGHTS COME ON"));
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 9f, "it does not begin");
            it.enabled = false; // the one who lights the lamps is kept out of this test
            yield return Until(() => said.Any(s => s.Contains("NEVER WENT OUT")), 9f, "nobody calls her");
            Assert.AreEqual(Aim.ShowGusTheNotice, chapter.Next);

            // Gus and Mina, in the garage.
            Assert.AreSame(Person2("Gus").transform, chapter.Goal.Place);
            Meet("Gus");
            yield return Until(() => Prompt() == "SHOW GUS THE NOTICE", 2f, "she cannot show it to Gus");
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "Gus does not talk");
            yield return ThroughATalk(1);
            Assert.IsTrue(said.Any(s => s.StartsWith("MINA: ") && s.Contains("WOODEN LEG")), "Mina has nothing to say");
            Assert.IsTrue(chapter.Happened.HasFlag(Fact.MetGus));
            yield return null;
            Assert.AreEqual(Aim.TalkToCrewe, chapter.Next);

            // Mr. Crewe, outside the Water Authority. Her machine runs.
            GiveTape(0, "ChapelBell");
            GiveTape(1, "OdellsTune");
            Meet("Crewe");
            yield return Until(() => Prompt() == "TALK TO MR. CREWE", 2f, "she cannot talk to him");
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "he does not talk");
            yield return ThroughATalk(2);
            Assert.IsTrue(said.Any(s => s.StartsWith("MR. CREWE: ") && s.Contains("CARELESS")));
            Assert.AreEqual("MR. CREWE", recorder.Current.Loudest.label, "his tape is not in the machine");
            Assert.AreEqual("CHAPEL BELL", recorder.TapeAt(0).Loudest.label, "he was recorded over the bell although there was an empty tape");
            yield return null;
            Assert.AreEqual(Aim.PlayCrewe, chapter.Next);
            yield return Press(Key.F);
            yield return Until(() => chapter.Happened.HasFlag(Fact.HeardTheWater), 3f, "nothing comes of playing it");
            yield return Until(() => said.Any(s => s.Contains("RUNNING A BATH")), 14f, "Gus does not hear it");
            Assert.AreEqual(Aim.RecordTheSiren, chapter.Next);

            // The siren.
            Vector3 horn = chapter.Goal.Place.position;
            Put(new Vector3(horn.x + 3f, Land.Drawn(horn.x + 3f, horn.z + 14f) + 0.2f, horn.z + 14f), 180f);
            recorder.ChangeTape(1);
            yield return RecordUntil("DAM SIREN");
            yield return null;
            Assert.AreEqual(Aim.PlayTheSiren, chapter.Next);

            // He hears it.
            Meet("Crewe", 3f);
            Assert.IsTrue(Thursday.Doors.All(d => d.Locked), "the door is open while he stands there");
            yield return Press(Key.F);
            yield return Until(() => chapter.Happened.HasFlag(Fact.CreweLeft), 11f, "the siren does not trouble him"); // it can lie anywhere on the tape
            yield return Wait(2f);
            Assert.IsFalse(HeIsThere, "he is still there");
            Assert.IsTrue(Thursday.Doors.All(d => !d.Locked), "the door is still locked");
            Assert.AreEqual(Aim.FindTheGateBook, chapter.Next);

            // The gate book, and what stands behind her.
            yield return TakeTheBook();
            yield return TurnToTheDoor();
            Vector3 seen = Camera.main.WorldToViewportPoint(Person2("Crewe").transform.position + Vector3.up * 1.6f);
            Assert.IsTrue(seen.z > 0f && seen.x > 0.05f && seen.x < 0.95f && seen.y > 0.05f && seen.y < 0.95f, "he is not in the picture: " + seen);
            yield return Until(() => !HeIsThere, 4f, "he stays");
            yield return Until(() => Thursday.Shoes.activeInHierarchy, 3f, "he leaves nothing behind");
            yield return Until(() => said.Any(s => s.Contains("SHOES ARE STILL HERE")), 14f, "she tells nobody");
            Assert.AreEqual(Aim.ShowGusTheBook, chapter.Next);

            // Fifty-seven, and forty-one.
            Meet("Gus");
            yield return Until(() => Prompt() == "SHOW GUS THE GATE BOOK", 2f, "she cannot show it to Gus");
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "Gus does not talk");
            bool photograph = false;
            for (int i = 0; i < 30 * 150 && chapter.Talking; i++)
            {
                photograph |= chapter.Showing;
                if (i % 9 == 0) chapter.Face.Next();
                yield return null;
            }
            Assert.IsFalse(chapter.Talking, "the talk never ends");
            Assert.IsTrue(photograph, "nobody shows her the photograph");
            Assert.IsFalse(chapter.Showing, "she still holds the photograph");
            yield return null;
            Assert.AreEqual(Aim.PlayNell, chapter.Next);

            // Nell.
            Vector3 machine = Thing("Odell's old machine").transform.position;
            Put(machine + new Vector3(1.1f, -0.7f, 0f), -90f);
            yield return Until(() => Prompt() == "PLAY NELL'S TAPE", 2f, "she cannot play it");
            yield return Press(Key.E);
            yield return Until(() => chapter.Now == Chapter.Part.Ending, 2f, "nothing comes of it");
            yield return Until(() => said.Any(s => s.StartsWith("NELL: MY TEA IS NEARLY READY")), 6f, "she does not read");
            yield return Until(() => said.Contains("ADA: THAT IS MY GIRL."), 60f, "Ada does not come");
            Vector3 her = Camera.main.WorldToViewportPoint(Person2("Ada").transform.position + Vector3.up * 1.5f);
            Assert.IsTrue(her.z > 0f && her.x > 0.05f && her.x < 0.95f && her.y > 0.1f && her.y < 0.95f, "Ada is not in the picture: " + her);
            yield return Until(() => said.Any(s => s.Contains("NOD TO HIM TONIGHT")), 40f, "she does not finish it");
            var lamp = GameObject.Find("Streetlamps").GetComponentsInChildren<Light>().First();
            yield return Until(() => lamp.intensity < 0.5f, 14f, "nobody has heard her");
            yield return Until(() => lamp.intensity > 5f, 6f, "the lamps stay dark");
            yield return Until(() => chapter.Now == Chapter.Part.Card, 20f, "it does not end");
            Assert.IsTrue(GameObject.Find("End card").GetComponentsInChildren<HandLettering>().Any(l => l.Words == "END OF CHAPTER TWO"));
            Assert.IsTrue(chapter.Happened.HasFlag(Fact.HeardNell));
            Assert.IsFalse(said.Any(s => s.Trim().EndsWith(":")), "somebody opens their mouth and says nothing");

            // It goes on, and it is Friday.
            yield return Press(Key.E);
            yield return Until(() => chapter.Now == Chapter.Part.Between, 2f, "it does not go on");
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 12f, "Friday never comes");
            yield return Wait(1.5f);
            Assert.Less(Vector3.Distance(Camera.main.transform.position, wren.transform.position), 5f, "the camera has not come back to her");
            Assert.AreEqual(Aim.MeetMina, chapter.Next);
        }

        [UnityTest]
        public IEnumerator SheLooksAtTheMachineAndNotAtTheCeiling()
        {
            yield return Continue(Water | Fact.CreweLeft | Fact.HasTheGateBook | Fact.ShowedGus);
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 9f, "the evening does not begin");
            wren.GetComponentInChildren<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform machine = Thing("Odell's old machine").transform;
            Put(machine.position + new Vector3(1.1f, -0.7f, 0f), -90f);
            yield return Until(() => Prompt() == "PLAY NELL'S TAPE", 2f, "she cannot play it");
            Transform nose = wren.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("Nose"));
            float Raised() => 90f - Vector3.Angle(nose.position - Head(wren.transform).position, Vector3.up);
            float before = Raised();
            yield return Press(Key.E);
            yield return Until(() => chapter.Now == Chapter.Part.Ending, 2f, "nothing comes of it");
            yield return Wait(4f);
            Assert.Less(Raised(), before + 3f, "she throws her head back");
        }

        // ---- Mr. Crewe ----

        [UnityTest]
        public IEnumerator OnWednesdayNobodyStandsOutsideTheWaterAuthority()
        {
            yield return Begin();
            Assert.IsFalse(HeIsThere, "he is a day early");
            Assert.IsTrue(Thursday.Doors.All(d => !d.Locked), "the office was open on Wednesday");
            Assert.AreEqual("", Thing("The gate book").Words, "she does not know yet that there is such a book");
        }

        [UnityTest]
        public IEnumerator SheCanAskHimAgainAfterRecordingOverHim()
        {
            yield return StraightInto(Wednesday | Fact.MetGus | Fact.MetCrewe);
            Assert.AreEqual(Aim.TalkToCrewe, chapter.Next);
            for (int i = 0; i < 4; i++) GiveTape(i, "OdellsTune");
            Meet("Crewe");
            yield return Until(() => Prompt() == "TALK TO MR. CREWE", 2f, "he does not talk to her a second time");
            yield return Press(Key.E);
            yield return Until(() => chapter.Talking, 1f, "he does not talk");
            for (int i = 0; i < 30 * 40 && chapter.Talking; i++)
            {
                if (i % 9 == 0) chapter.Face.Next();
                yield return null;
            }
            yield return null;
            Assert.AreEqual("MR. CREWE", recorder.Current.Loudest.label);
            Assert.AreEqual(3, Enumerable.Range(0, 4).Count(i => recorder.TapeAt(i).Loudest.label == "ODELL'S TUNE"), "more than one of her tapes is gone");
            Assert.AreEqual(Aim.PlayCrewe, chapter.Next);
        }

        [UnityTest]
        public IEnumerator TheSirenFrightensMainStreetButNotHim()
        {
            yield return StraightInto(Water);
            GiveTape(0, "DamSiren");
            recorder.ChangeTape(-recorder.Selected);
            Townsperson vera = Person2("Vera"), him = Person2("Crewe");
            Vector3 at = him.transform.position;
            WorldSound.Make(new WorldSound(recorder.TapeAt(0).Loudest, 0, at + Vector3.forward * 60f, 90f));
            yield return Wait(1f);
            Assert.IsFalse(him.Afraid);
            Assert.Less(Flat(him.transform.position - at), 0.1f);
            Assert.IsTrue(HeIsThere, "a siren far away is not meant for him");
            WorldSound.Make(new WorldSound(recorder.TapeAt(0).Loudest, 0, vera.transform.position + Vector3.right * 6f, 90f));
            yield return null;
            Assert.IsTrue(vera.Afraid, "nobody minds a siren in the middle of the town");
        }

        [UnityTest]
        public IEnumerator WhoeverGetsInAnotherWayNeedsNoSiren()
        {
            yield return StraightInto(Wednesday | Fact.MetGus);
            Assert.IsTrue(HeIsThere);
            yield return TakeTheBook();
            yield return TurnToTheDoor();
            yield return Until(() => !HeIsThere, 4f, "he stays");
            yield return Wait(1f);
            Assert.AreEqual(Aim.ShowGusTheBook, chapter.Next);
            Assert.IsFalse(HeIsThere, "he stands outside again");
        }

        [UnityTest]
        public IEnumerator HeComesEvenIfSheNeverTurnsRound()
        {
            yield return StraightInto(Wednesday | Fact.MetGus | Fact.CreweLeft);
            var torch = Torch.Hers;
            if (!torch.On) torch.Toggle();
            yield return TakeTheBook();
            yield return Until(() => !torch.Shines, 3f, "her flashlight goes on shining");
            yield return Until(() => HeIsThere, 14f, "he waits for ever");
            yield return Until(() => !HeIsThere, 4f, "he stays");
            yield return Until(() => torch.Shines, 4f, "her flashlight stays dark");
            Assert.IsTrue(Thursday.Shoes.activeInHierarchy);
        }

        // ---- the garage ----

        [UnityTest]
        public IEnumerator SheCanWalkFromTheStreetToGus()
        {
            yield return StraightInto(Wednesday);
            Townsperson gus = Person2("Gus");
            Transform door = GameObject.Find("The garage").transform;
            Vector3 start = door.position + door.forward * 6.6f;
            Put(new Vector3(start.x, GameObject.Find("The garage").transform.position.y + 0.3f, start.z), door.eulerAngles.y + 180f);
            wren.GetComponent<PlayerInputReader>().LookAlong(door.eulerAngles.y + 180f);
            yield return null;
            Hold(Key.W);
            yield return Until(() => Flat(wren.transform.position - door.position) < 1.4f, 7f, "something is in her way at " + wren.transform.position);
            LetGo();
            Assert.Less(Mathf.Abs(wren.transform.position.y - gus.transform.position.y), 0.25f, "they do not stand on the same floor");
        }

        [UnityTest]
        public IEnumerator TheBoardShowsWhatSheHasFound()
        {
            chapter.Continue(new SavedGame { happened = Water | Fact.HeardThePack, known = new[] { Lost.All.Single(l => l.Cue == "TomHadley").Key } });
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 9f, "the evening does not begin");
            yield return null;
            var board = Object.FindFirstObjectByType<ClueBoard>();
            foreach (string there in new[] { "map", "notice", "crewe", "water", "pack", "TomHadley" }) Assert.IsTrue(board.Shows(there), there + " is not pinned up");
            foreach (string notYet in new[] { "siren", "page", "photograph", "nell", "echo", "RuthVance" }) Assert.IsFalse(board.Shows(notYet), notYet + " is pinned up too early");

            Put(board.transform.position + board.transform.forward * 1.3f + Vector3.down * 1.4f, board.transform.eulerAngles.y + 180f);
            yield return Until(() => Prompt() == "LOOK AT THE BOARD", 2f, "she cannot look at it");
            yield return Press(Key.E);
            yield return Wait(1.6f);
            Assert.IsTrue(chapter.Looking);
            foreach (string there in new[] { "map", "TomHadley", "crewe" })
            {
                Vector3 seen = Camera.main.WorldToViewportPoint(board.Where(there));
                Assert.IsTrue(seen.z > 0f && seen.x > 0f && seen.x < 1f && seen.y > 0f && seen.y < 1f, there + " is not in the picture: " + seen);
            }
            Vector3 at = wren.transform.position;
            yield return Press(Key.E);
            yield return Wait(0.3f);
            Assert.IsFalse(chapter.Looking, "she cannot stop looking");
            Assert.Less(Flat(wren.transform.position - at), 0.05f);
        }

        [UnityTest]
        public IEnumerator TheRingKeepsOffTheCassette()
        {
            yield return Continue(Wednesday);
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 9f, "the evening does not begin");
            Rect On(string thing)
            {
                var corners = new Vector3[4];
                GameObject.Find(thing).GetComponent<RectTransform>().GetWorldCorners(corners);
                return Rect.MinMaxRect(corners.Min(c => c.x), corners.Min(c => c.y), corners.Max(c => c.x), corners.Max(c => c.y));
            }
            Vector3 goal = chapter.Goal.Place.position;
            for (int turned = 100; turned < 260; turned += 20) // it is behind her, a little further round every time
            {
                float yaw = Quaternion.LookRotation(Flattened(goal - wren.transform.position)).eulerAngles.y + turned;
                Put(wren.transform.position, yaw);
                yield return Wait(0.2f);
                Assert.IsFalse(On("Cassette").Overlaps(On("Ring")) || On("Cassette").Overlaps(On("Far")), "it covers what she has recorded, " + turned + " degrees round");
            }
        }

        // ---- coming back ----

        [UnityTest]
        public IEnumerator SheCanGoOnInTheMiddleOfThursday()
        {
            yield return StraightInto(Water | Fact.CreweLeft | Fact.HasTheGateBook);
            Assert.AreEqual(Aim.ShowGusTheBook, chapter.Next);
            Assert.IsFalse(HeIsThere);
            Assert.IsFalse(Thing("The gate book").gameObject.activeInHierarchy, "the book lies there again");
            Assert.IsTrue(Thursday.Shoes.activeInHierarchy, "somebody has tidied up");
            Assert.IsTrue(Thursday.Doors.All(d => !d.Locked));
            Assert.Less(Flat(wren.transform.position - GameObject.Find("The garage").transform.position), 9f, "she should be back at the garage");
        }
    }
}
