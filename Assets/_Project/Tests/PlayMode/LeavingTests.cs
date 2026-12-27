using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Fact = Drawdown.Story.Fact;

namespace Drawdown.Tests
{
    /// <summary>Stopping, starting again, going home and leaving: no way out is hidden, and none of them is taken by accident.</summary>
    public class LeavingTests : PlayedStory
    {
        const Fact SomeOfIt = Fact.MetOdell | Fact.HasTheBell;

        [TearDown]
        public void NoPhone() => Phone.Pretends = null;

        IEnumerator Stopped()
        {
            yield return Press(Key.Escape);
            Assert.IsTrue(chapter.Paused);
        }

        IEnumerator AfterLoading()
        {
            yield return null;
            yield return null;
            yield return Load(false);
            yield return Wait(0.3f);
        }

        [UnityTest]
        public IEnumerator ThePauseHasAWayToEverywhere()
        {
            yield return Begin();
            yield return Stopped();
            CollectionAssert.AreEqual(new[] { "GO ON", "RESTART", "HOME", "SETTINGS", "LEAVE THE GAME" }, Rows());
            yield return Choose("HOME");
            yield return AfterLoading();
            Assert.AreEqual(Chapter.Part.Title, chapter.Now);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator RestartFromTheLastStopKeepsWhatHasHappened()
        {
            yield return Continue(SomeOfIt);
            Vector3 stop = wren.transform.position;
            Put(new Vector3(0f, 0.3f, 8f), 0f);
            wren.GetComponent<Purse>().Restore(7);
            yield return Stopped();
            yield return Choose("RESTART");
            CollectionAssert.AreEqual(new[] { "RESTART FROM WHERE?", "FROM MY LAST STOP", "FROM THE VERY BEGINNING", "GO ON PLAYING" }, Rows());
            yield return Choose("FROM MY LAST STOP");
            yield return AfterLoading();
            Assert.AreEqual(Chapter.Part.Playing, chapter.Now, "one has to look for the way back");
            Assert.AreEqual(SomeOfIt, chapter.Happened & SomeOfIt);
            Assert.Less(Vector3.Distance(stop, wren.transform.position), 1f);
            Assert.AreEqual(7, wren.GetComponent<Purse>().Coins);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(chapter.Paused);
        }

        [UnityTest]
        public IEnumerator RestartFromTheBeginningForgetsIt()
        {
            yield return Continue(SomeOfIt);
            yield return Stopped();
            yield return Choose("RESTART");
            yield return Choose("FROM THE VERY BEGINNING");
            yield return AfterLoading();
            Assert.AreEqual(Chapter.Part.Playing, chapter.Now);
            Assert.AreEqual((Fact)0, chapter.Happened);
        }

        [UnityTest]
        public IEnumerator WhoeverDoesNotWantToRestartAfterAllGoesOn()
        {
            yield return Continue(SomeOfIt);
            yield return Stopped();
            yield return Choose("RESTART");
            yield return Choose("GO ON PLAYING");
            Assert.IsFalse(chapter.Paused);
            Assert.AreEqual(SomeOfIt, chapter.Happened & SomeOfIt);
        }

        [UnityTest]
        public IEnumerator ARangeAndANightStartAgainAtOnce()
        {
            chapter.Practise();
            yield return Wait(0.3f);
            yield return Stopped();
            yield return Choose("RESTART");
            yield return AfterLoading();
            Assert.IsTrue(chapter.Practising, "she is somewhere else now");

            NightShift.Next = 4711;
            yield return Load();
            yield return Wait(0.3f);
            yield return Stopped();
            yield return Choose("RESTART");
            yield return AfterLoading();
            Assert.IsTrue(chapter.OnShift);
            Assert.AreEqual(4711, Object.FindFirstObjectByType<NightShift>().Plan.Number, "it is another night");
        }

        /// <summary>One wrong touch, and everything she has done would be gone.</summary>
        [UnityTest]
        public IEnumerator TheTitleAsksBeforeItThrowsAnEveningAway()
        {
            yield return Continue(SomeOfIt);
            yield return Stopped();
            yield return Choose("HOME");
            yield return AfterLoading();
            yield return Choose("START AGAIN");
            Assert.AreEqual(Chapter.Part.Title, chapter.Now, "it is gone already");
            Assert.IsNotNull(SavedGame.Load());
            yield return Choose("KEEP MY GAME");
            CollectionAssert.Contains(Rows(), "GO ON");
            yield return Choose("START AGAIN");
            yield return Choose("START FROM NOTHING");
            Assert.AreEqual(Chapter.Part.Playing, chapter.Now);
            Assert.AreEqual((Fact)0, chapter.Happened);
        }

        // ---- the phone's own way back ----

        static readonly string[] Question = { "LEAVE THE GAME?", "STAY", "LEAVE" };

        [UnityTest]
        public IEnumerator OnAPhoneTheWayBackAsksWhetherSheStays()
        {
            yield return Begin();
            Phone.Pretends = true;
            yield return Press(Key.Escape);
            CollectionAssert.AreEqual(Question, Rows());
            Assert.AreEqual("STAY", chapter.Menu.WordsOf(chapter.Menu.Selected), "the wrong answer is the nearest");
            Assert.AreEqual(0f, Time.timeScale, "it catches her while she reads");
            yield return Choose("STAY");
            Assert.IsFalse(chapter.Paused);
            Assert.AreEqual(1f, Time.timeScale);
            yield return Press(Key.Escape);
            yield return Press(Key.Escape);
            Assert.IsFalse(chapter.Paused, "back from the question is staying");
        }

        [UnityTest]
        public IEnumerator AlsoOnTheTitleAndInAPause()
        {
            Phone.Pretends = true;
            string[] title = Rows();
            yield return Press(Key.Escape);
            CollectionAssert.AreEqual(Question, Rows());
            yield return Choose("STAY");
            CollectionAssert.AreEqual(title, Rows());
            yield return Choose("NIGHT SHIFT");
            yield return Press(Key.Escape);
            CollectionAssert.AreEqual(title, Rows(), "one page after the other");

            yield return Begin();
            chapter.Pause(true);
            yield return null;
            string[] stops = Rows();
            yield return Choose("LEAVE THE GAME");
            CollectionAssert.AreEqual(Question, Rows());
            yield return Choose("STAY");
            CollectionAssert.AreEqual(stops, Rows());
            Assert.AreEqual("LEAVE THE GAME", chapter.Menu.WordsOf(chapter.Menu.Selected));
        }

        [UnityTest]
        public IEnumerator AQuestionIsNoAnswer()
        {
            yield return Begin();
            Phone.Pretends = true;
            yield return Press(Key.Escape);
            for (int i = 0; i < 5; i++)
            {
                yield return Press(Key.S);
                Assert.AreNotEqual(0, chapter.Menu.Selected, "one can stand on the question");
            }
            for (int i = 0; i < 5; i++)
            {
                yield return Press(Key.W);
                Assert.AreNotEqual(0, chapter.Menu.Selected);
            }
        }

        [UnityTest]
        public IEnumerator EveryRowOfTheLongestListIsOnThePage()
        {
            Phone.Pretends = true;
            Choices.WithFingers = true;
            yield return Choose("SETTINGS");
            yield return Wait(0.3f);
            string[] written = Object.FindObjectsByType<HandLettering>(FindObjectsSortMode.None).Select(l => l.Words).ToArray();
            foreach (string row in Rows()) CollectionAssert.Contains(written, row, "the list is longer than the page");
            yield return Choose("GO BACK");
        }
    }
}
