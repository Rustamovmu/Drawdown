using NUnit.Framework;
using Mood = Drawdown.Lamplighter.Mood;

namespace Drawdown.Tests
{
    /// <summary>What she hears around her: the music that knows what is happening, and a forest that does too.</summary>
    public class SoundtrackTests
    {
        const float Later = 500f;

        [Test]
        public void TheGameOpensWithTheTheme()
        {
            Assert.AreEqual(Score.Feeling.Opening, Score.Feel(0f, Mood.Patrolling, 0f, 1f));
            Assert.AreEqual(Score.Feeling.Wandering, Score.Feel(0f, Mood.Patrolling, 0f, Later));
        }

        [Test]
        public void OnlyTheHuntBringsTheDrumsToFullStrength()
        {
            Assert.AreEqual(Score.Feeling.Hunted, Score.Feel(0f, Mood.Hunting, 0f, 1f));
            float hunted = Score.Level(Score.Feeling.Hunted, Score.Part.Drums);
            Assert.Greater(hunted, 0.7f);
            Assert.AreEqual(0f, Score.Level(Score.Feeling.Wandering, Score.Part.Drums), "drums on a quiet walk");
            Assert.AreEqual(0f, Score.Level(Score.Feeling.Uneasy, Score.Part.Piano), "a pretty tune while it is looking for her");
        }

        [Test]
        public void ItsNearnessIsFeltBeforeItIsSeen()
        {
            Assert.AreEqual(Score.Feeling.Uneasy, Score.Feel(0f, Mood.Patrolling, 0.3f, Later));
            Assert.AreEqual(Score.Feeling.Uneasy, Score.Feel(0f, Mood.Investigating, 0f, Later));
        }

        [Test]
        public void LowTownHasItsOwnMusicAndNothingOfOurs()
        {
            Assert.AreEqual(Score.Feeling.LowTown, Score.Feel(1f, Mood.Patrolling, 0f, 1f));
            foreach (Score.Part part in System.Enum.GetValues(typeof(Score.Part)))
                if (part == Score.Part.Echoes) Assert.Greater(Score.Level(Score.Feeling.LowTown, part), 0.3f);
                else Assert.AreEqual(0f, Score.Level(Score.Feeling.LowTown, part), part.ToString());
        }

        [Test]
        public void TheCricketsStopWhenItComes()
        {
            Assert.Greater(Nature.Crickets(0f, 60f, 0f), 0.9f);
            Assert.AreEqual(0f, Nature.Crickets(0.3f, 60f, 0f), 0.01f);
        }

        [Test]
        public void TheCricketsStopWhenSheRunsPastAndThenDareAgain()
        {
            Assert.AreEqual(0f, Nature.Crickets(0f, 0f, 0f), 0.01f);
            Assert.Greater(Nature.Crickets(0f, 12f, 0f), 0.9f);
        }
    }
}
