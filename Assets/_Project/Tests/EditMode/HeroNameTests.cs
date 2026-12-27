using NUnit.Framework;

namespace Drawdown.Tests
{
    /// <summary>Everybody calls the player by the name of whoever was chosen.</summary>
    public class HeroNameTests
    {
        [TearDown]
        public void TearDown() => Hero.Now = Kid.Wren;

        [TestCase(Kid.Wren, "WREN, COME HOME.", "WREN, COME HOME.")]
        [TestCase(Kid.Jay, "WREN, COME HOME.", "JAY, COME HOME.")]
        [TestCase(Kid.Jay, "THE WRENCH IS WREN'S.", "THE WRENCH IS JAY'S.")]
        [TestCase(Kid.Jay, "WREN", "JAY")]
        [TestCase(Kid.Jay, "", "")]
        [TestCase(Kid.Jay, null, null)]
        public void TheNameIsChangedWhereItIsTheName(Kid who, string words, string said)
        {
            Hero.Now = who;
            Assert.AreEqual(said, Hero.Calls(words));
        }

        [Test]
        public void WhoeverHasToKnowIsToldOnce()
        {
            int told = 0;
            void Count() => told++;
            Hero.Changed += Count;
            Hero.Now = Kid.Jay;
            Hero.Now = Kid.Jay;
            Hero.Changed -= Count;
            Assert.AreEqual(1, told);
        }
    }
}
