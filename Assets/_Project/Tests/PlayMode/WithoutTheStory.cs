using NUnit.Framework;

namespace Drawdown.Tests
{
    /// <summary>Most tests are about the town alone. The chapter's own tests switch the story on for themselves.</summary>
    [SetUpFixture]
    public class WithoutTheStory
    {
        [OneTimeSetUp]
        public void SwitchItOff() => Chapter.Wanted = Director.Wanted = Wildlife.Wanted = Hunt.Wanted = false;
    }
}
