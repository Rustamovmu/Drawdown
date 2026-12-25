using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Yarn.Unity;
using Aim = Drawdown.Story.Aim;
using Fact = Drawdown.Story.Fact;
using Kept = Drawdown.Story.Kept;

namespace Drawdown.Tests
{
    /// <summary>What Wren has to do next, worked out from what has happened, and whether every word of the chapter can be written on the screen.</summary>
    public class StoryTests
    {
        const Fact Bell = Fact.MetOdell | Fact.HasTheBell, Over = Bell | Fact.WasInLowTown;
        const Fact First = Over | Fact.HasTheNotice | Fact.CameHome | Fact.ToldAda;
        const Fact Asked = First | Fact.MetGus, Water = Asked | Fact.MetCrewe | Fact.HeardTheWater, Alone = Water | Fact.CreweLeft;
        const Fact Second = Alone | Fact.HasTheGateBook | Fact.ShowedGus | Fact.HeardNell;
        const Fact Afloat = Second | Fact.MetMina, Under = Afloat | Fact.AtTheDam, Falling = Under | Fact.GateOpen, Told = Falling | Fact.ToldCrewe, Back = Told | Fact.Ashore;
        const Kept Nothing = Kept.Nothing;

        [TestCase((Fact)0, false, Nothing, ExpectedResult = Aim.MeetOdell)]
        [TestCase((Fact)0, false, Kept.Bell, ExpectedResult = Aim.MeetOdell, TestName = "OdellComesFirstEvenIfSheHasRecordedABell")]
        [TestCase(Fact.MetOdell, false, Kept.Home, ExpectedResult = Aim.RecordTheBell)]
        [TestCase(Bell, false, Kept.Bell | Kept.Home, ExpectedResult = Aim.PlayTheBell)]
        [TestCase(Bell, false, Kept.Home, ExpectedResult = Aim.RecordTheBell, TestName = "SheHasRecordedOverTheBell")]
        [TestCase(Over, true, Kept.Bell | Kept.Home, ExpectedResult = Aim.FollowTheVoice)]
        [TestCase(Over, false, Kept.Bell | Kept.Home, ExpectedResult = Aim.PlayTheBell, TestName = "CaughtBeforeSheHadTheNoticeSheGoesBack")]
        [TestCase(Over | Fact.HasTheNotice, true, Kept.Bell | Kept.Home, ExpectedResult = Aim.PlaySomethingFromHome)]
        [TestCase(Over | Fact.HasTheNotice, true, Kept.Bell, ExpectedResult = Aim.RecordSomethingFromHome, TestName = "SheHasRecordedOverOdellsTune")]
        [TestCase(Over | Fact.HasTheNotice, false, Kept.Bell, ExpectedResult = Aim.ShowAda)]
        // Thursday.
        [TestCase(First, false, Nothing, ExpectedResult = Aim.ShowGusTheNotice)]
        [TestCase(Asked, false, Nothing, ExpectedResult = Aim.TalkToCrewe)]
        [TestCase(Asked | Fact.MetCrewe, false, Kept.Crewe, ExpectedResult = Aim.PlayCrewe)]
        [TestCase(Asked | Fact.MetCrewe, false, Kept.Siren, ExpectedResult = Aim.TalkToCrewe, TestName = "SheHasRecordedOverMrCrewe")]
        [TestCase(Water, false, Kept.Crewe, ExpectedResult = Aim.RecordTheSiren)]
        [TestCase(Water, false, Kept.Siren, ExpectedResult = Aim.PlayTheSiren)]
        [TestCase(Alone, false, Nothing, ExpectedResult = Aim.FindTheGateBook)]
        [TestCase(Alone | Fact.HasTheGateBook, false, Nothing, ExpectedResult = Aim.ShowGusTheBook)]
        [TestCase(Asked | Fact.HasTheGateBook, false, Nothing, ExpectedResult = Aim.ShowGusTheBook, TestName = "SheGotInAnotherWayAndNeedsNoSiren")]
        [TestCase(Alone | Fact.HasTheGateBook | Fact.ShowedGus, false, Nothing, ExpectedResult = Aim.PlayNell)]
        // Friday.
        [TestCase(Second, false, Kept.Bell | Kept.Home, ExpectedResult = Aim.MeetMina)]
        [TestCase(Second, false, Kept.Nell | Kept.Bell, ExpectedResult = Aim.MeetMina, TestName = "MinaComesFirstEvenIfSheHasNellAlready")]
        [TestCase(Afloat, false, Nothing, ExpectedResult = Aim.RowToTheDam)]
        [TestCase(Under, false, Nothing, ExpectedResult = Aim.OpenTheGate)]
        [TestCase(Falling, false, Nothing, ExpectedResult = Aim.TellCrewe)]
        [TestCase(Told, false, Nothing, ExpectedResult = Aim.RowBack)]
        [TestCase(Back, false, Kept.Nell | Kept.Bell, ExpectedResult = Aim.PlayNellOutside)]
        [TestCase(Back, false, Kept.Bell, ExpectedResult = Aim.CopyNell, TestName = "SheHasRecordedOverNell")]
        [TestCase(Back, true, Kept.Nell | Kept.Bell, ExpectedResult = Aim.LetHimHearHer)]
        [TestCase(Back, true, Kept.Bell | Kept.Home, ExpectedResult = Aim.PlaySomethingFromHome, TestName = "InLowTownWithoutNellSheHasToGoBackForHer")]
        [TestCase(Back, true, Kept.Bell, ExpectedResult = Aim.RecordSomethingFromHome, TestName = "InLowTownWithoutAnythingSheStillGetsHome")]
        [TestCase(Afloat, true, Kept.Nell | Kept.Bell | Kept.Home, ExpectedResult = Aim.PlaySomethingFromHome, TestName = "HeDoesNotComeForNellBeforeTheGateIsOpen")]
        [TestCase(Back | Fact.HeNodded, false, Kept.Nell | Kept.Bell, ExpectedResult = Aim.None)]
        [TestCase(Back | Fact.HeNodded, true, Kept.Nell | Kept.Bell | Kept.Home, ExpectedResult = Aim.PlaySomethingFromHome, TestName = "AfterTheEndSheCanStillGoOverAndComeBack")]
        [TestCase(First, true, Kept.Bell, ExpectedResult = Aim.RecordSomethingFromHome, TestName = "OnThursdaySheStillNeedsSomethingFromHomeToComeBack")]
        [TestCase(Water, true, Kept.Home, ExpectedResult = Aim.PlaySomethingFromHome, TestName = "OnThursdaySheStillComesBackWithSomethingFromHome")]
        public Aim WhatComesNext(Fact happened, bool inLowTown, Kept onTape) => Story.Next(happened, inLowTown, onTape);

        [TestCase((Fact)0, ExpectedResult = 1)]
        [TestCase(Over | Fact.HasTheNotice, ExpectedResult = 1)]
        [TestCase(First, ExpectedResult = 2)]
        [TestCase(Alone, ExpectedResult = 2)]
        [TestCase(Second, ExpectedResult = 3)]
        [TestCase(Back | Fact.HeNodded, ExpectedResult = 3)]
        public int WhichEveningItIs(Fact happened) => Story.Evening(happened);

        [Test]
        public void AnEveningSavedAfterTheFirstChapterGoesOnWithTheSecond()
        {
            SavedGame old = SavedGame.Read("{\"version\":1,\"happened\":63,\"selected\":1,\"tapes\":[],\"weapons\":[],\"taken\":[]}");
            Assert.AreEqual(Aim.ShowGusTheNotice, Story.Next(old.happened, false, Nothing));
        }

        [Test]
        public void AnEveningSavedAfterTheSecondChapterGoesOnWithTheThird()
        {
            SavedGame old = SavedGame.Read("{\"version\":1,\"happened\":130111,\"selected\":1,\"tapes\":[],\"weapons\":[],\"taken\":[]}");
            Assert.AreEqual(Aim.MeetMina, Story.Next(old.happened, false, Nothing));
        }

        [TestCase(0, "2 OF 18 CAME UP THE HILL.", "16 ARE STILL DOWN THERE.")]
        [TestCase(9, "11 OF 18 CAME UP THE HILL.", "7 ARE STILL DOWN THERE.")]
        [TestCase(15, "17 OF 18 CAME UP THE HILL.", "ONE IS STILL DOWN THERE.")]
        [TestCase(16, "ALL 18 CAME UP THE HILL.", "NOBODY IS DOWN THERE ANY MORE.")]
        public void TheLastCardCountsWhoCameUp(int voices, string came, string left)
        {
            Assert.AreEqual(18, Lost.All.Length + 2, "Elias and Nell stand on no list");
            CollectionAssert.AreEqual(new[] { "END OF CHAPTER THREE", came, left }, Story.LastCard(voices));
            Assert.IsTrue(Story.LastCard(voices).All(l => l.All(HandAlphabet.CanWrite)));
        }

        [Test]
        public void EveryGoalCanBeWrittenByHand()
        {
            foreach (Aim aim in Enum.GetValues(typeof(Aim)))
                foreach (bool again in new[] { false, true })
                {
                    string words = Story.Words(aim, again);
                    Assert.AreEqual(aim == Aim.None, words == "", aim.ToString());
                    Assert.IsTrue(words.All(HandAlphabet.CanWrite), words);
                    Assert.LessOrEqual(words.Length, 54, words);
                }
        }

        [TestCase("Chapter1", 50, 6)]
        [TestCase("Chapter2", 60, 6)]
        [TestCase("Chapter3", 60, 6)]
        [TestCase("Night", 8, 0)]
        public void EveryLineOfTheChapterFitsOnTheScreen(string chapter, int atLeast, int answers)
        {
            string text = File.ReadAllText("Assets/_Project/Dialogue/" + chapter + ".yarn");
            var said = Regex.Matches(text, @"^\s*(Odell|Wren|Ada|Gus|Mina|Mr. Crewe|Nell): (.+)$", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[2].Value.Trim()).ToArray();
            Assert.Greater(said.Length, atLeast, "the chapter is almost silent");
            Assert.AreEqual(Regex.Matches(text, @"^\s*[A-Z][A-Za-z. ]*: ", RegexOptions.Multiline).Count, said.Length, "somebody speaks whom nobody knows");
            foreach (string line in said)
            {
                string[] rows = Lines.Wrap(line.ToUpperInvariant(), Lines.RowLength);
                Assert.LessOrEqual(rows.Length, 2, "too long: " + line);
                Assert.IsTrue(line.ToUpperInvariant().All(HandAlphabet.CanWrite), "cannot be written: " + line);
            }
            var options = Regex.Matches(text, @"^->\s*(.+)$", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value.Trim()).ToArray();
            Assert.AreEqual(answers, options.Length);
            foreach (string option in options)
            {
                Assert.LessOrEqual(option.Length, 30, option);
                Assert.IsTrue(option.ToUpperInvariant().All(HandAlphabet.CanWrite), option);
            }
        }

        [Test]
        public void TheChapterCompilesAndHasEveryTalk()
        {
            var project = AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/_Project/Dialogue/Drawdown.yarnproject");
            Assert.IsNotNull(project, "there is no Yarn project");
            CollectionAssert.IsSubsetOf(new[] { "Called", "Odell", "OdellRecordTheBell", "OdellPlayTheBell", "OdellShowAda", "Lakebed", "BellOnTape", "OverThere", "Tore", "Home", "Ada" }, project.NodeNames);
            CollectionAssert.IsSubsetOf(new[] { "LampsStayedOn", "Gus", "Crewe", "CreweAgain", "TheTapeRan", "OnlyWater", "SirenOnTape", "HeIsGone", "TheBook", "GusBook" }, project.NodeNames);
            CollectionAssert.IsSubsetOf(new[] { "WaterIsBack", "Mina", "OnTheWater", "UnderTheBoat", "TheWheel", "SomebodyIsHere", "CreweCounts", "OnlyAPuddle", "TheOldLine", "BackOnLand", "NellIsGone", "NotHer", "CloserToTheCottage", "TheLanterns" }, project.NodeNames);
        }

        [Test]
        public void LongLinesBreakBetweenWords()
        {
            CollectionAssert.AreEqual(new[] { "ONE" }, Lines.Wrap("ONE", 10));
            CollectionAssert.AreEqual(new[] { "" }, Lines.Wrap("", 10));
            string[] rows = Lines.Wrap("SUNSET AND EVENING STAR AND ONE CLEAR CALL", 24);
            Assert.AreEqual(2, rows.Length);
            Assert.AreEqual("SUNSET AND EVENING STAR AND ONE CLEAR CALL", string.Join(" ", rows));
            Assert.Less(Mathf.Abs(rows[0].Length - rows[1].Length), 8, "two rows of about the same length are easier to read");
            Assert.IsTrue(rows.All(r => r.Length <= 24));
        }

        [Test]
        public void TheVoiceNeverFinishesUntilTheEnd()
        {
            foreach (string line in Broadcast.Poem.Append(Broadcast.LastVerse[0]).Append(Broadcast.LastVerse[1])) Assert.IsTrue(line.All(HandAlphabet.CanWrite), line);
            StringAssert.EndsWith("THE DARK", Broadcast.Poem.Last());
        }

        [Test]
        public void ASavedGameComesBackAsItWas()
        {
            var bell = ScriptableObject.CreateInstance<SoundCue>();
            bell.name = "ChapelBell";
            var tape = new Tape();
            tape.Advance(1.25f);
            tape.Write(bell, 2, 0.75f);
            tape.Advance(2f);
            var saved = new SavedGame { happened = Bell, selected = 2, tapes = new[] { SavedGame.Pack(tape), SavedGame.Pack(new Tape()) }, taken = new[] { "a rifle" } };
            saved.weapons = new[] { new SavedGame.Arm { kind = Weapon.Kind.Rifle, loaded = 3, spare = 7 } };
            saved.fallen = new[] { "The stag" };
            saved.hurt = 1;
            saved.bandages = 2;

            SavedGame back = SavedGame.Read(saved.Written());
            Assert.AreEqual(Bell, back.happened);
            Assert.AreEqual(2, back.selected);
            CollectionAssert.AreEqual(new[] { "a rifle" }, back.taken);
            Assert.AreEqual(7, back.weapons[0].spare);
            CollectionAssert.AreEqual(new[] { "The stag" }, back.fallen);
            Assert.AreEqual(1, back.hurt);
            Assert.AreEqual(2, back.bandages);
            Tape again = SavedGame.Unpack(back.tapes[0], name => name == "ChapelBell" ? bell : null);
            Assert.AreEqual(3.25f, again.Length, 0.001f);
            Assert.AreEqual(1, again.Marks.Count);
            Assert.AreSame(bell, again.Marks[0].Cue);
            Assert.AreEqual(1.25f, again.Marks[0].At, 0.001f);
            Assert.AreEqual(2, again.Marks[0].Take);
            Assert.AreEqual(0.75f, again.Marks[0].Loudness, 0.001f);
            Assert.IsTrue(SavedGame.Unpack(back.tapes[1], _ => null).IsBlank);
        }

        [Test]
        public void AnEveningSavedBeforeAnythingCouldDieStillOpens()
        {
            SavedGame old = SavedGame.Read("{\"version\":1,\"happened\":0,\"selected\":1,\"tapes\":[],\"weapons\":[],\"taken\":[\"a rifle\"]}");
            Assert.IsNotNull(old);
            Assert.IsEmpty(old.fallen);
            Assert.AreEqual(0, old.hurt);
        }

        [Test]
        public void ASpoiltSavedGameIsNoGame()
        {
            Assert.IsNull(SavedGame.Read(""));
            Assert.IsNull(SavedGame.Read("{ this is not"));
            Assert.IsNull(SavedGame.Read("{\"version\":999}"));
            // A sound that is not in the game any more leaves a gap, not a crash.
            var gone = new SavedGame.Reel { length = 2f, marks = new[] { new SavedGame.Heard { cue = "Gone", at = 1f, loudness = 1f } } };
            Tape tape = SavedGame.Unpack(gone, _ => null);
            Assert.AreEqual(2f, tape.Length, 0.001f);
            Assert.AreEqual(0, tape.Marks.Count);
        }
    }
}
