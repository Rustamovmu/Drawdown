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
    /// <summary>Friday: the lake comes back, and somebody has to be let out of it.</summary>
    public class ThirdChapterTests : PlayedStory
    {
        const Fact Thursday = Fact.MetOdell | Fact.HasTheBell | Fact.WasInLowTown | Fact.HasTheNotice | Fact.CameHome | Fact.ToldAda
            | Fact.MetGus | Fact.MetCrewe | Fact.HeardTheWater | Fact.CreweLeft | Fact.HasTheGateBook | Fact.ShowedGus | Fact.HeardNell;
        const Fact Afloat = Thursday | Fact.MetMina, Under = Afloat | Fact.AtTheDam, Falling = Under | Fact.GateOpen, Told = Falling | Fact.ToldCrewe, Back = Told | Fact.Ashore;

        static ThirdEvening Friday => Object.FindFirstObjectByType<ThirdEvening>();
        static Lake Water => Object.FindFirstObjectByType<Lake>();
        static Rowboat Boat => Object.FindFirstObjectByType<Rowboat>(FindObjectsInactive.Include);
        static Usable Thing(string name) => Object.FindObjectsByType<Usable>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(u => u.name == name);
        static Townsperson Anybody(string name) => Object.FindObjectsByType<Townsperson>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(p => p.name == name);
        static string Card => string.Join(" / ", GameObject.Find("End card").GetComponentsInChildren<HandLettering>().Select(l => l.Words));
        Vehicle Riding => wren.GetComponent<Rider>().Riding;

        void Beside(Transform them, float away = 1.4f)
        {
            Vector3 at = them.position + Flattened(them.forward) * away + Vector3.up * 0.1f;
            Put(at, Quaternion.LookRotation(-Flattened(them.forward)).eulerAngles.y);
        }

        IEnumerator StraightInto(Fact happened, params string[] known)
        {
            chapter.Continue(new SavedGame { happened = happened, known = known });
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 12f, "the evening does not begin");
            yield return Wait(0.3f);
        }

        IEnumerator GetIn()
        {
            Transform door = Boat.Doors.OrderBy(d => Vector3.Distance(d.position, wren.transform.position)).First();
            float floor = Mathf.Max(Land.Drawn(door.position.x, door.position.z), Water.Level - 0.45f);
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(door.position.x, Water.Level + 2f, door.position.z), Vector3.down, 3f))
                if (!hit.transform.IsChildOf(Boat.transform) && !hit.transform.IsChildOf(wren.transform)) floor = Mathf.Max(floor, hit.point.y);
            Put(new Vector3(door.position.x, floor + 0.05f, door.position.z), 0f);
            yield return Until(() => wren.GetComponent<Rider>().Near == Boat, 2f, "she cannot reach the boat");
            yield return Press(Key.E);
            Assert.AreSame(Boat, Riding, "she does not get in");
        }

        [UnityTest]
        public IEnumerator FromBehindAllOfTheBoatIsInThePicture()
        {
            yield return StraightInto(Afloat);
            yield return GetIn();
            yield return Wait(3f);
            Camera view = Camera.main;
            Assert.AreEqual(0f, Mathf.DeltaAngle(view.transform.eulerAngles.y, Boat.transform.eulerAngles.y), 12f, "it is not seen from behind");
            var shell = Boat.GetComponent<BoxCollider>();
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f);
                Vector3 at = view.WorldToViewportPoint(Boat.transform.TransformPoint(shell.center + Vector3.Scale(shell.size, corner)));
                Assert.That(at.y, Is.InRange(0.03f, 0.97f), "it is cut off at the edge of the screen");
            }
        }

        /// <summary>To this place, the way somebody rows who is careful, and gets free if she is held.</summary>
        IEnumerator RowTo(Vector3 there, float near, float seconds)
        {
            var struggle = wren.GetComponent<Struggle>();
            for (float t = 0f; t < seconds && Flat(there - Boat.transform.position) > near; t += Step)
            {
                if (struggle.Held)
                {
                    if (Time.frameCount % 4 < 2) Hold(Key.Space);
                    else LetGo();
                }
                else
                {
                    float off = Vector3.SignedAngle(Boat.transform.forward, Flattened(there - Boat.transform.position), Vector3.up);
                    if (off > 4f) Hold(Key.W, Key.D);
                    else if (off < -4f) Hold(Key.W, Key.A);
                    else Hold(Key.W);
                }
                yield return null;
            }
            LetGo();
            yield return null;
            Assert.LessOrEqual(Flat(there - Boat.transform.position), near + 0.1f, "she does not get there: the boat is at " + Boat.transform.position);
        }

        void SetTheBoat(Vector3 at, Vector3 towards) => Boat.Lie(new Pose(at, Quaternion.LookRotation(Flattened(towards))));

        IEnumerator GetOut(string otherwise)
        {
            yield return Until(() => Mathf.Abs(Boat.Speed) < Boat.SafeToLeave, 6f, "it does not stop");
            yield return Press(Key.E);
            Assert.IsNull(Riding, otherwise);
        }

        IEnumerator TurnTheWheel()
        {
            Beside(Thing("The hand wheel").transform, 0.95f);
            for (int i = 0; i < 20 && !chapter.Happened.HasFlag(Fact.GateOpen); i++)
            {
                yield return Until(() => Prompt() == "TURN THE WHEEL" || chapter.Happened.HasFlag(Fact.GateOpen), 4f, "she cannot turn it");
                yield return Press(Key.E);
            }
            Assert.IsTrue(chapter.Happened.HasFlag(Fact.GateOpen), "it does not open");
        }

        IEnumerator PlayNell()
        {
            int place = Enumerable.Range(0, TapeRecorder.TapeCount).First(i => recorder.TapeAt(i).Holds(Friday.Nell));
            recorder.ChangeTape(place - recorder.Selected);
            yield return Press(Key.F);
            Assert.AreEqual(TapeRecorder.State.Playing, recorder.Mode, "the tape does not run");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SheCanPlayItFromOdellsCallToTheLanternsAtTheStone()
        {
            chapter.Continue(new SavedGame { happened = Thursday, known = new[] { Lost.All[0].Key, Lost.All[1].Key, Lost.All[2].Key } });
            yield return Wait(2f);
            Assert.AreEqual(Chapter.Part.Between, chapter.Now, "nobody says that it is Friday");
            Assert.IsTrue(GameObject.Find("Which evening it is").GetComponentsInChildren<HandLettering>().Any(l => l.Words == "FRIDAY, OCTOBER 23, 1987"), "it does not say which evening it is");
            yield return Until(() => chapter.Now == Chapter.Part.Playing, 9f, "Friday does not begin");
            Assert.AreEqual(Lake.Full, Water.Level, 0.01f, "the lake is not back");
            yield return Until(() => said.Any(s => s.StartsWith("ODELL")), 12f, "Odell does not call");
            Assert.AreEqual(Aim.MeetMina, chapter.Next);

            // By the water.
            Beside(Anybody("Mina").transform);
            yield return Until(() => Prompt() == "TALK TO MINA", 2f, "she cannot talk to Mina");
            yield return Press(Key.E);
            yield return ThroughATalk(0);
            yield return null;
            Assert.AreEqual(Aim.RowToTheDam, chapter.Next);
            Assert.IsTrue(recorder.Has(Friday.Nell), "Mina has not given her the tape");

            // Out on the lake.
            yield return GetIn();
            yield return RowTo(new Vector3(6f, 0f, 118f), 3f, 60f); // out past the jetty
            yield return RowTo(new Vector3(30f, 0f, 126f), 3f, 60f);
            SetTheBoat(new Vector3(128f, 0f, 186f), Friday.TheStage.position - new Vector3(128f, 0f, 186f));
            yield return null;
            yield return RowTo(Friday.TheStage.position, 3.4f, 40f);
            yield return GetOut("she cannot get out at the dam");
            yield return Until(() => chapter.Next == Aim.OpenTheGate, 1f, "she is not at the dam");
            Assert.Greater(wren.transform.position.y, Water.Level, "she stands in the lake");

            // The wheel, and who stands behind her.
            yield return TurnTheWheel();
            yield return Until(() => Anybody("Crewe").isActiveAndEnabled, 6f, "he does not come");
            Assert.AreEqual(Aim.TellCrewe, chapter.Next);
            Assert.IsNull(wren.GetComponent<Rider>().Near, "she could row away before he has asked her");
            Beside(Anybody("Crewe").transform, 1.2f);
            yield return Until(() => Prompt() == "TELL MR. CREWE", 3f, "she cannot tell him");
            yield return Press(Key.E);
            yield return ThroughATalk(2);
            yield return null;
            Assert.AreEqual(Aim.RowBack, chapter.Next);
            yield return Until(() => !Anybody("Crewe").gameObject.activeInHierarchy, 3f, "he stays");
            Assert.Less(Water.Level, Lake.Full - 0.005f, "the water does not fall");

            // Back.
            yield return GetIn();
            yield return RowTo(new Vector3(120f, 0f, 176f), 3f, 40f);
            yield return Until(() => said.Any(s => s.StartsWith("NELL")), 40f, "nobody is on the old telephone");
            SetTheBoat(new Vector3(9f, 0f, 107f), new Vector3(-1f, 0f, -1f));
            yield return null;
            yield return RowTo(Friday.TheShore.position, 4.2f, 20f);
            yield return GetOut("she cannot get out at the shore");
            yield return Until(() => chapter.Next == Aim.PlayNellOutside, 2f, "she is not ashore");

            // Over there.
            Put(new Vector3(0.8f, wren.transform.position.y + 5f, crossing.transform.position.z - 1f), 0f);
            Physics.Raycast(new Vector3(0.8f, 5f, crossing.transform.position.z - 1f), Vector3.down, out RaycastHit road, 20f);
            Put(road.point + Vector3.up * 0.05f, 180f);
            yield return Wait(0.3f);
            yield return PlayNell();
            yield return Until(() => crossing.Here == Town.LowTown && !crossing.Underway, 15f, "the road does not open");
            yield return Until(() => chapter.Next == Aim.LetHimHearHer, 1f, "she does not know what to do here");
            yield return Until(() => Friday.SomethingCalls, 3f, "nothing calls from the cottage");
            it.LetGo();
            Physics.Raycast(new Vector3(-1f, 5f, 16f), Vector3.down, out road, 20f);
            Put(road.point + Vector3.up * 0.05f, 180f);
            yield return Until(() => recorder.Mode == TapeRecorder.State.Stopped, 9f, "the tape does not end");
            yield return PlayNell();
            yield return Until(() => chapter.Now == Chapter.Part.Ending, 10f, "he does not hear her");
            Assert.IsFalse(chapter.Happened.HasFlag(Fact.HeNodded), "it counts before it has happened");
            yield return Until(() => Friday.HeIsHimself, 20f, "he stays what he is");
            yield return Until(() => Friday.ComeUp == 5, 60f, "three voices and the two of them make five");
            yield return Until(() => chapter.Now == Chapter.Part.Card, 40f, "it does not end");
            StringAssert.Contains("5 OF 18 CAME UP THE HILL.", Card);
            Assert.IsTrue(chapter.Happened.HasFlag(Fact.HeNodded));
            Assert.AreEqual(Town.PellLake, crossing.Here);
            Assert.IsTrue(SavedGame.Load().happened.HasFlag(Fact.HeNodded), "it is not kept");

            chapter.WalkOn();
            yield return Wait(0.6f);
            Assert.AreEqual(Chapter.Part.Playing, chapter.Now);
            Assert.AreEqual(Aim.None, chapter.Next);
            Assert.AreEqual(5, Friday.Lanterns, "a lantern for everybody who came up");
            Assert.IsFalse(it.gameObject.activeInHierarchy, "he still goes his round");
            Assert.AreEqual(Land.WaterY, Water.Level, 0.01f);
        }

        [UnityTest]
        public IEnumerator OnWednesdayTheLakeIsStillGone()
        {
            yield return Begin();
            Assert.AreEqual(Land.WaterY, Water.Level, 0.01f);
            Assert.IsFalse(Boat.gameObject.activeInHierarchy, "the boat floats on nothing");
            Assert.IsTrue(GameObject.Find("Stranded rowboat") != null, "nobody can have taken it yet");
        }

        [UnityTest]
        public IEnumerator SheCannotWalkIntoTheLake()
        {
            yield return StraightInto(Afloat);
            Put(new Vector3(-6f, Land.Drawn(-6f, 97f) + 0.05f, 97f), 0f);
            Hold(Key.W);
            yield return Wait(6f);
            LetGo();
            float deep = Water.Level - wren.transform.position.y;
            Assert.Less(deep, 0.6f, "she stands in it up to her chest");
            Assert.Greater(deep, 0.1f, "she cannot even get her feet wet");
            // And whoever lands in the middle of it comes out again.
            Put(new Vector3(-6f, Land.Drawn(-6f, 112f) + 0.05f, 112f), 0f);
            yield return Until(() => Water.Level - wren.transform.position.y < 0.6f, 14f, "she stays in the lake");
        }

        [UnityTest]
        public IEnumerator WhoeverRowsOnIsHeldAndWhoeverSitsStillIsNot([Values(true, false)] bool rowsOn)
        {
            yield return StraightInto(Afloat);
            yield return GetIn();
            Drowned one = Object.FindObjectsByType<Drowned>(FindObjectsSortMode.None).Where(d => d.name.StartsWith("The Drowned") && Land.Drawn(d.transform.position.x, d.transform.position.z) < Water.Level)
                .OrderBy(d => Flat(d.transform.position - Boat.transform.position)).First();
            Vector3 them = one.transform.position, beside = them + Vector3.forward * 3.2f;
            SetTheBoat(new Vector3(rowsOn ? beside.x - 13f : beside.x, 0f, beside.z), Vector3.right);
            var struggle = wren.GetComponent<Struggle>();
            var wounds = wren.GetComponent<Wounds>();
            if (rowsOn) Hold(Key.W, Key.LeftShift);
            bool held = false;
            for (float t = 0f; t < 14f && !held; t += Step)
            {
                held = struggle.Held;
                if (held) one = Object.FindObjectsByType<Drowned>(FindObjectsSortMode.None).Single(d => d.Taking);
                yield return null;
            }
            LetGo();
            Assert.AreEqual(rowsOn, held, rowsOn ? "they do not hear her" : "it comes though she makes no sound");
            Assert.AreEqual(rowsOn ? 1 : 0, wounds.Level);
            if (!rowsOn) yield break;
            Assert.AreSame(Boat, Riding, "it has pulled her out of the boat");
            Vector3 where = Boat.transform.position;
            for (int i = 0; i < 40 && struggle.Held; i++) yield return Press(Key.Space);
            Assert.IsFalse(struggle.Held, "she cannot get free");
            yield return Wait(1.2f);
            Assert.AreSame(Boat, Riding);
            Assert.Less(Quaternion.Angle(wren.transform.rotation, Boat.Seat.rotation), 1f, "she sits askew");
            Assert.Greater(Flat(one.transform.position - Boat.transform.position), 1.2f, "it still leans on the boat");
            Assert.Less(Flat(Boat.transform.position - where), 6f);
        }

        [UnityTest]
        public IEnumerator CaughtOnTheLakeSheWakesBesideTheBoat()
        {
            yield return StraightInto(Afloat);
            yield return GetIn();
            SetTheBoat(new Vector3(40f, 0f, 122f), Vector3.right);
            Drowned one = Object.FindObjectsByType<Drowned>(FindObjectsSortMode.None).First(d => d.name.StartsWith("The Drowned"));
            wren.GetComponent<Wounds>().Restore(Wounds.Most, 0);
            one.ComesUp(new Vector3(41f, Land.Drawn(41f, 124f), 124f), Quaternion.Euler(0f, 180f, 0f));
            Hold(Key.W, Key.LeftShift);
            var wake = Object.FindFirstObjectByType<WakeOnTheShore>();
            yield return Until(() => wake.Happening, 12f, "nothing takes her");
            LetGo();
            yield return Until(() => !wake.Happening, 12f, "she never wakes");
            Assert.IsNull(Riding);
            Assert.Less(Water.Level - wren.transform.position.y, 0.4f, "she wakes in the lake");
            yield return Wait(0.3f);
            Assert.Less(Flat(Boat.transform.position - wren.transform.position), 9f, "the boat is still out there");
            yield return GetIn();
        }

        [UnityTest]
        public IEnumerator SheCanGoOnAtTheDam()
        {
            yield return StraightInto(Under);
            Assert.Less(Flat(wren.transform.position - Friday.TheStage.position), 2f, "she is not on the landing stage");
            Assert.Greater(wren.transform.position.y, Water.Level);
            Assert.AreEqual(Aim.OpenTheGate, chapter.Next);
            yield return TurnTheWheel();
            Assert.IsTrue(SavedGame.Load().happened.HasFlag(Fact.GateOpen));
        }

        [UnityTest]
        public IEnumerator HeWaitsForHerIfSheLeavesInTheMiddle()
        {
            yield return StraightInto(Falling);
            yield return Until(() => Anybody("Crewe").isActiveAndEnabled, 6f, "he does not come");
            Beside(Anybody("Crewe").transform, 1.2f);
            yield return Until(() => Prompt() == "TELL MR. CREWE", 3f, "she cannot tell him");
        }

        [UnityTest]
        public IEnumerator WhoeverRecordsOverNellGetsHerAgain()
        {
            yield return StraightInto(Back);
            Assert.AreEqual(Aim.CopyNell, chapter.Next);
            yield return Until(() => said.Any(s => s.StartsWith("GUS")), 9f, "nobody tells her where to get it");
            Beside(Thing("Odell's old machine").transform, 1f);
            yield return Until(() => Prompt() == "COPY NELL'S TAPE", 2f, "the machine does nothing");
            yield return Press(Key.E);
            yield return Until(() => recorder.Has(Friday.Nell), 9f, "she has no copy");
            yield return Until(() => chapter.Next == Aim.PlayNellOutside, 1f, "she does not know what to do with it");
            Assert.AreEqual(Chapter.Part.Playing, chapter.Now, "the machine has ended the chapter before");
        }

        [UnityTest]
        public IEnumerator WhatFallsIntoTheLakeComesBackToHer()
        {
            yield return StraightInto(Afloat);
            Put(new Vector3(-4f, Land.Drawn(-4f, 98f) + 0.05f, 98f), 0f);
            yield return Wait(0.2f);
            var carrier = wren.GetComponent<RecorderCarrier>();
            carrier.Throw(Vector3.forward);
            yield return Until(() => !carrier.Holding, 2f, "it does not leave her hand");
            yield return Until(() => carrier.Holding, 25f, "the recorder lies in the lake for good");
        }

        [UnityTest]
        public IEnumerator EveryVoiceFoundAfterwardsHangsOneMoreLantern()
        {
            yield return StraightInto(Back | Fact.HeNodded, Lost.All[4].Key);
            Assert.AreEqual(3, Friday.Lanterns);
            Assert.IsFalse(it.gameObject.activeInHierarchy, "he still goes his round");
            SoundCue voice = Resources.FindObjectsOfTypeAll<SoundCue>().First(c => c.name == Lost.All[7].Cue);
            var tape = new Tape();
            tape.Write(voice, 0, 1f);
            tape.Advance(voice.clips[0].length + 0.1f); // to the last word
            recorder.Insert(0, tape);
            recorder.ChangeTape(-recorder.Selected);
            yield return Press(Key.F);
            yield return Until(() => Friday.Lanterns == 4, 12f, "nobody lights one for them");
        }

        [Test]
        public void HerLastTwoLinesFitOnATape()
        {
            Assert.AreEqual(1, Friday.Nell.clips.Length);
            Assert.Less(Friday.Nell.clips[0].length, Tape.Capacity - 0.1f);
            Assert.Greater(Friday.Nell.clips[0].length, 7f, "something is missing");
            Assert.AreEqual(Town.LowTown, Friday.Nell.town, "it would not open the road");
        }
    }
}
