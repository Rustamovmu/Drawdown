using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>Whoever turns to the side or back sees at once what lies there.</summary>
    public class ViewFollowsTests
    {
        const float Step = 1f / 60f;
        ViewFollows view;
        float yaw;

        [SetUp]
        public void SetUp()
        {
            view = new ViewFollows();
            yaw = 20f;
        }

        void Push(float degrees, float seconds, float looked = 0f, bool aims = false, float far = 1f)
        {
            Vector2 stick = far * new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));
            for (float t = 0f; t < seconds - 0.001f; t += Step)
            {
                yaw += looked * Step;
                yaw += view.Follow(stick, looked * Step, aims, yaw, Step);
            }
        }

        /// <summary>Which way she goes, as a yaw in the world.</summary>
        float Goes => view.From + Mathf.Atan2(view.Stick.x, view.Stick.y) * Mathf.Rad2Deg;
        float OutOfSight => Mathf.Abs(Mathf.DeltaAngle(yaw, Goes));

        [Test]
        public void StraightAheadNothingTurns()
        {
            Push(0f, 2f);
            Push(9f, 2f);
            Assert.AreEqual(20f, yaw, 0.01f);
            Assert.AreEqual(29f, Goes, 0.1f, "a thumb that is a little beside the middle still steers");
        }

        [TestCase(90f), TestCase(-90f), TestCase(120f), TestCase(-60f)]
        public void ToTheSideTheViewTurnsWithHer(float side)
        {
            Push(side, 0.15f);
            Assert.Less(OutOfSight, 50f, "one sees her from the side and not what lies before her");
            Push(side, 0.85f);
            Assert.That(Mathf.Sign(side) * (yaw - 20f), Is.InRange(70f, 190f), "it turns too slowly, or too fast to follow");
            Assert.Less(OutOfSight, 50f);
        }

        [TestCase(180f), TestCase(150f), TestCase(-145f)]
        public void BackTheViewComesRoundOnceAndThenSheGoesStraight(float back)
        {
            Push(back, 0.1f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(20f + back, Goes), 1f, "she turns round at once");
            Push(back, 0.9f);
            Assert.Less(OutOfSight, 4f, "one still looks her in the face");
            float then = Goes;
            Push(back, 3f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(then, Goes), 1f, "she goes round in circles");
            Assert.Less(OutOfSight, 2f);
        }

        [Test]
        public void AfterTurningBackAheadIsWhereSheIsGoing()
        {
            Push(180f, 1.2f);
            float then = Goes;
            Push(0f, 0.02f, far: 0f);
            Push(0f, 0.5f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(then, Goes), 3f);
        }

        [Test]
        public void SheCanTurnBackTwice()
        {
            Push(180f, 1.2f);
            Push(0f, 0.1f, far: 0f);
            Push(180f, 1.2f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(20f, yaw), 4f);
        }

        [Test]
        public void ATremblingThumbDoesNotTurnHerTwice()
        {
            Push(180f, 0.6f);
            Push(140f, 0.3f);
            Push(-150f, 0.3f);
            Push(180f, 0.6f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(200f, Goes), 3f);
        }

        [Test]
        public void WhileSheAimsTheStickOnlyWalks()
        {
            Push(90f, 1f, aims: true);
            Assert.AreEqual(20f, yaw, 0.01f, "the sight has moved by itself");
            Assert.AreEqual(0f, Mathf.DeltaAngle(110f, Goes), 0.1f, "she does not step aside");
            Push(180f, 1f, aims: true);
            Assert.AreEqual(20f, yaw, 0.01f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(200f, Goes), 0.1f, "she does not step back");
        }

        [Test]
        public void WhoeverLooksRoundThemselvesIsLeftAlone()
        {
            Push(90f, 0.5f, looked: -60f);
            Assert.AreEqual(-10f, yaw, 1f, "it pulls against the other thumb");
            Push(90f, 0.3f);
            Assert.AreEqual(-10f, yaw, 3f, "it does not wait for a moment");
            Push(90f, 1.2f);
            Assert.Greater(yaw, 30f, "and then it follows her again");
        }

        [Test]
        public void LookingRoundOnTheWayBackTurnsHerToo()
        {
            Push(180f, 1.2f);
            Push(180f, 0.5f, looked: 80f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(240f, Goes), 2f);
            Assert.Less(OutOfSight, 5f);
        }

        [Test]
        public void WhoeverStandsKeepsTheirView()
        {
            Push(90f, 2f, far: 0f);
            Assert.AreEqual(20f, yaw, 0.01f);
            Assert.AreEqual(Vector2.zero, view.Stick);
        }

        [Test]
        public void ItCanBeSwitchedOff()
        {
            ViewFollows.Wanted = false;
            try
            {
                Push(180f, 1f);
                Assert.AreEqual(20f, yaw, 0.01f);
                Assert.AreEqual(0f, Mathf.DeltaAngle(200f, Goes), 0.1f);
            }
            finally { ViewFollows.Wanted = true; }
        }

        [Test]
        public void ASlowStickStaysSlow()
        {
            Push(90f, 0.2f, far: 0.4f);
            Assert.AreEqual(0.4f, view.Stick.magnitude, 0.001f);
        }
    }
}
