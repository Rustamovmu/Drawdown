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

namespace Drawdown.Tests
{
    /// <summary>What Wren has to do next, worked out from what has happened, and whether every word of the chapter can be written on the screen.</summary>
    public class StoryTests
    {
        const Fact Bell = Fact.MetOdell | Fact.HasTheBell, Over = Bell | Fact.WasInLowTown;

        [TestCase((Fact)0, false, false, false, ExpectedResult = Aim.MeetOdell)]
        [TestCase((Fact)0, false, true, false, ExpectedResult = Aim.MeetOdell, TestName = "OdellComesFirstEvenIfSheHasRecordedABell")]
        [TestCase(Fact.MetOdell, false, false, true, ExpectedResult = Aim.RecordTheBell)]
        [TestCase(Bell, false, true, true, ExpectedResult = Aim.PlayTheBell)]
        [TestCase(Bell, false, false, true, ExpectedResult = Aim.RecordTheBell, TestName = "SheHasRecordedOverTheBell")]
        [TestCase(Over, true, true, true, ExpectedResult = Aim.FollowTheVoice)]
        [TestCase(Over, false, true, true, ExpectedResult = Aim.PlayTheBell, TestName = "CaughtBeforeSheHadTheNoticeSheGoesBack")]
        [TestCase(Over | Fact.HasTheNotice, true, true, true, ExpectedResult = Aim.PlaySomethingFromHome)]
        [TestCase(Over | Fact.HasTheNotice, true, true, false, ExpectedResult = Aim.RecordSomethingFromHome, TestName = "SheHasRecordedOverOdellsTune")]
        [TestCase(Over | Fact.HasTheNotice, false, true, false, ExpectedResult = Aim.ShowAda)]
        [TestCase(Over | Fact.HasTheNotice | Fact.ToldAda, false, true, true, ExpectedResult = Aim.None)]
        public Aim WhatComesNext(Fact happened, bool inLowTown, bool bellOnTape, bool homeOnTape) => Story.Next(happened, inLowTown, bellOnTape, homeOnTape);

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

        [Test]
        public void EveryLineOfTheChapterFitsOnTheScreen()
        {
            string text = File.ReadAllText("Assets/_Project/Dialogue/Chapter1.yarn");
            var said = Regex.Matches(text, @"^\s*(Odell|Wren|Ada): (.+)$", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[2].Value.Trim()).ToArray();
            Assert.Greater(said.Length, 50, "the chapter is almost silent");
            foreach (string line in said)
            {
                string[] rows = Lines.Wrap(line.ToUpperInvariant(), Lines.RowLength);
                Assert.LessOrEqual(rows.Length, 2, "too long: " + line);
                Assert.IsTrue(line.ToUpperInvariant().All(HandAlphabet.CanWrite), "cannot be written: " + line);
            }
            var options = Regex.Matches(text, @"^->\s*(.+)$", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value.Trim()).ToArray();
            Assert.AreEqual(6, options.Length);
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
