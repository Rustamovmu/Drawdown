using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Yarn.Unity;

namespace Drawdown.Tests
{
    /// <summary>Everybody who stayed in Old Pell has a name, a voice, and somebody who remembers.</summary>
    public class LostNamesTests
    {
        [Test]
        public void SixteenPeopleStayedAndNoTwoAreTheSame()
        {
            Assert.AreEqual(16, Lost.All.Length);
            CollectionAssert.AllItemsAreUnique(Lost.All.Select(l => l.Key));
            CollectionAssert.AllItemsAreUnique(Lost.All.Select(l => l.Name));
            CollectionAssert.AllItemsAreUnique(Lost.All.Select(l => l.Words));
            CollectionAssert.AllItemsAreUnique(Lost.All.Select(l => l.Cue));
            foreach (var one in Lost.All) Assert.AreSame(one, Lost.Of(one.Key));
            Assert.IsNull(Lost.Of("The dog"));
        }

        [Test]
        public void TheirNamesAndWordsCanBeWrittenByHand()
        {
            foreach (var one in Lost.All)
            {
                Assert.IsTrue(one.Name.All(HandAlphabet.CanWrite) && one.Words.All(HandAlphabet.CanWrite), one.Name + ": " + one.Words);
                Assert.LessOrEqual(one.Name.Length, 14, one.Name + " is too long for the stone");
                Assert.LessOrEqual(one.Words.Length, 86, one.Words);
            }
        }

        [Test]
        public void EveryVoiceFitsOnATape()
        {
            foreach (var one in Lost.All)
            {
                var cue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/" + one.Cue + ".asset");
                Assert.IsNotNull(cue, one.Name + " has no voice");
                Assert.AreSame(one, Lost.On(cue));
                Assert.AreEqual(1, cue.clips.Length);
                Assert.That(cue.clips[0].length, Is.InRange(2f, 7.5f), one.Name);
                Assert.AreEqual(Town.Both, cue.town, "a voice of the dead may not open the road");
                Assert.IsTrue(cue.label.All(HandAlphabet.CanWrite), cue.label);
            }
        }

        [Test]
        public void SomebodyRemembersEachOfThem()
        {
            var project = AssetDatabase.LoadAssetAtPath<YarnProject>("Assets/_Project/Dialogue/Drawdown.yarnproject");
            CollectionAssert.IsSubsetOf(Lost.All.Select(l => l.Node).Concat(new[] { "Murmur", "BrokeOff", "TheStone", "AllOfThem" }), project.NodeNames);
        }

        [Test]
        public void TheNamesAreKeptBetweenTwoEvenings()
        {
            var saved = new SavedGame { known = new[] { "The stag", "The Drowned 1" }, written = new[] { "The stag" }, places = new[] { new Vector3(1f, 2f, 3f) } };
            SavedGame back = SavedGame.Read(saved.Written());
            CollectionAssert.AreEqual(saved.known, back.known);
            CollectionAssert.AreEqual(saved.written, back.written);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), back.places[0]);
            SavedGame old = SavedGame.Read("{\"version\":1,\"happened\":0,\"selected\":1,\"tapes\":[],\"weapons\":[],\"taken\":[]}");
            Assert.IsEmpty(old.known);
            Assert.IsEmpty(old.written);
            Assert.IsEmpty(old.places);
        }

        [Test]
        public void WhenSomethingIsNearTheMusicStops()
        {
            foreach (Score.Part part in System.Enum.GetValues(typeof(Score.Part))) Assert.AreEqual(0f, Score.Level(Score.Feeling.Listening, part), part.ToString());
            Assert.Greater(Score.Level(Score.Feeling.Mourning, Score.Part.Piano), 0.5f);
            Assert.AreEqual(0f, Score.Level(Score.Feeling.Mourning, Score.Part.Drums));
        }
    }
}
