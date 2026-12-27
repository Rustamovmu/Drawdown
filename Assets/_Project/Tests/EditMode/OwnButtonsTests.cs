using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>Every player may put the buttons where their own thumbs are, and as large as they like.</summary>
    public class OwnButtonsTests
    {
        static readonly Vector2 Usual = new Vector2(1600f, 900f), Long = new Vector2(1951f, 900f), Tablet = new Vector2(1600f, 1200f);
        static readonly FingerPlan.Situation OnFoot = new FingerPlan.Situation { HasRecorder = true, RecorderNear = true, SomethingOnTape = true, HasWeapon = true, HasTorch = true };
        static readonly FingerPlan.Situation Drives = new FingerPlan.Situation { Riding = true, CanUse = true, Stowed = true };

        [SetUp]
        public void Before() => OwnButtons.Forget();

        [TearDown]
        public void After() => OwnButtons.Forget();

        static List<FingerPlan.Button> Shown(FingerPlan.Situation now, Vector2 screen)
        {
            List<FingerPlan.Button> list = FingerPlan.For(now).ToList();
            OwnButtons.Arrange(now.Riding, list, screen);
            return list;
        }

        static FingerPlan.Button One(FingerPlan.Situation now, FingerKey key, Vector2 screen) => Shown(now, screen).Single(b => b.Key == key);

        [Test]
        public void WhereAButtonIsPutThereItStaysAndTheOthersDoNotMove()
        {
            var before = Shown(OnFoot, Usual);
            OwnButtons.Put(false, FingerKey.Jump, new Vector2(700f, 400f), Usual);
            foreach (var one in Shown(OnFoot, Usual))
            {
                if (one.Key == FingerKey.Jump) Assert.Less(Vector2.Distance(new Vector2(700f, 400f), one.On(Usual)), 0.5f);
                else Assert.AreEqual(before.Single(b => b.Key == one.Key).On(Usual), one.On(Usual), one.Key.ToString());
            }
            Assert.AreEqual(before.Single(b => b.Key == FingerKey.Jump).Sign, One(OnFoot, FingerKey.Jump, Usual).Sign, "it is the same button");
        }

        [Test]
        public void OnAnotherScreenItIsAsFarFromItsCornerAsBefore()
        {
            OwnButtons.Put(false, FingerKey.Jump, new Vector2(1500f, 200f), Usual);
            Assert.Less(Vector2.Distance(new Vector2(Long.x - 100f, 200f), One(OnFoot, FingerKey.Jump, Long).On(Long)), 0.5f);
            OwnButtons.Put(false, FingerKey.Torch, new Vector2(300f, 800f), Usual);
            Assert.Less(Vector2.Distance(new Vector2(300f, Tablet.y - 100f), One(OnFoot, FingerKey.Torch, Tablet).On(Tablet)), 0.5f);
        }

        [TestCase(-500f, 400f)]
        [TestCase(1700f, 1000f)]
        [TestCase(1f, 1f)]
        public void NoneLeavesTheScreen(float x, float y)
        {
            OwnButtons.Resize(false, FingerKey.Jump, 5);
            OwnButtons.Put(false, FingerKey.Jump, new Vector2(x, y), Long);
            foreach (Vector2 screen in new[] { Usual, Long, Tablet })
            {
                var one = One(OnFoot, FingerKey.Jump, screen);
                Vector2 at = one.On(screen);
                float half = one.Wide * 0.5f;
                Assert.IsTrue(at.x - half >= 0f && at.y - half >= 0f && at.x + half <= screen.x && at.y + half <= screen.y, $"{at} on {screen}");
            }
        }

        [Test]
        public void ItCanBeMadeLargerAndSmallerButNeverTooSmallForAThumb()
        {
            float usual = One(OnFoot, FingerKey.Sneak, Usual).Wide;
            Vector2 at = One(OnFoot, FingerKey.Sneak, Usual).On(Usual);
            OwnButtons.Resize(false, FingerKey.Sneak, 1);
            Assert.AreEqual(usual * 1.1f, One(OnFoot, FingerKey.Sneak, Usual).Wide, 0.5f);
            for (int i = 0; i < 40; i++) OwnButtons.Resize(false, FingerKey.Sneak, 1);
            Assert.AreEqual(usual * 2f, One(OnFoot, FingerKey.Sneak, Usual).Wide, 0.5f, "there is an end to it");
            for (int i = 0; i < 40; i++) OwnButtons.Resize(false, FingerKey.Sneak, -1);
            Assert.GreaterOrEqual(One(OnFoot, FingerKey.Sneak, Usual).Wide, OwnButtons.Smallest);
            Assert.Less(One(OnFoot, FingerKey.Sneak, Usual).Wide, usual);
            foreach (FingerKey key in new[] { FingerKey.Stop, FingerKey.Torch, FingerKey.Strike })
            {
                for (int i = 0; i < 40; i++) OwnButtons.Resize(false, key, -1);
                Assert.GreaterOrEqual(One(OnFoot, key, Usual).Wide, OwnButtons.Smallest, key.ToString());
            }
            for (int i = 0; i < 40; i++) if (OwnButtons.Of(false, FingerKey.Sneak).Size < 0.999f) OwnButtons.Resize(false, FingerKey.Sneak, 1);
            Assert.Less(Vector2.Distance(at, One(OnFoot, FingerKey.Sneak, Usual).On(Usual)), 0.5f, "a button that only grows does not wander");
        }

        [Test]
        public void ItCanBeFainterButNeverGone()
        {
            Assert.AreEqual(1f, OwnButtons.Of(false, FingerKey.Jump).Clear, 0.001f);
            OwnButtons.Fade(false, FingerKey.Jump, -1);
            Assert.AreEqual(0.9f, OwnButtons.Of(false, FingerKey.Jump).Clear, 0.001f);
            for (int i = 0; i < 40; i++) OwnButtons.Fade(false, FingerKey.Jump, -1);
            Assert.AreEqual(0.2f, OwnButtons.Of(false, FingerKey.Jump).Clear, 0.001f);
            for (int i = 0; i < 40; i++) OwnButtons.Fade(false, FingerKey.Jump, 1);
            Assert.AreEqual(1f, OwnButtons.Of(false, FingerKey.Jump).Clear, 0.001f);
        }

        [Test]
        public void OnFootAndDrivingAreTwoScreens()
        {
            Vector2 use = One(OnFootAtACar, FingerKey.Use, Usual).On(Usual);
            OwnButtons.Put(true, FingerKey.Use, new Vector2(800f, 700f), Usual);
            Assert.AreEqual(use, One(OnFootAtACar, FingerKey.Use, Usual).On(Usual), "getting out has moved getting in");
            Assert.Less(Vector2.Distance(new Vector2(800f, 700f), One(Drives, FingerKey.Use, Usual).On(Usual)), 0.5f);
            OwnButtons.Forget(true);
            Assert.AreNotEqual(new Vector2(800f, 700f), One(Drives, FingerKey.Use, Usual).On(Usual));
        }

        static FingerPlan.Situation OnFootAtACar
        {
            get
            {
                var now = OnFoot;
                now.CanUse = now.Boards = true;
                return now;
            }
        }

        [Test]
        public void TheStickCanBeMovedAndResizedToo()
        {
            var stick = new ThumbStick();
            OwnButtons.Arrange(stick, Usual);
            Assert.AreEqual(new Vector2(225f, 205f), stick.Middle);
            Assert.AreEqual(ThumbStick.Reach, stick.Far, 0.01f);
            OwnButtons.PutStick(new Vector2(400f, 300f), Usual);
            OwnButtons.ResizeStick(2);
            OwnButtons.Arrange(stick, Usual);
            Assert.Less(Vector2.Distance(new Vector2(400f, 300f), stick.Middle), 0.5f);
            Assert.AreEqual(ThumbStick.Reach * 1.2f, stick.Far, 0.1f);
            stick.Down(stick.Middle);
            stick.Drag(stick.Middle + Vector2.right * stick.Far * 0.95f, 0.02f);
            Assert.AreEqual(1f, stick.Way.x, 0.01f);
            Assert.IsFalse(stick.Beyond, "a larger ring is further away");
            stick.Drag(stick.Middle + Vector2.right * stick.Far * 1.2f, 0.02f);
            Assert.IsTrue(stick.Beyond);
        }

        [Test]
        public void AStickInTheMiddleDoesNotTakeTheWholeSideOfTheScreen()
        {
            var stick = new ThumbStick();
            OwnButtons.PutStick(new Vector2(1300f, 500f), Usual);
            OwnButtons.Arrange(stick, Usual);
            Assert.IsTrue(stick.Takes(new Vector2(1300f, 500f)));
            Assert.IsFalse(stick.Takes(new Vector2(200f, 200f)), "the other thumb wants to look round there");
            Assert.IsFalse(stick.Takes(new Vector2(1300f, 20f)));
        }

        [Test]
        public void ItIsWrittenDownAndReadAgainAlsoInAnotherLanguage()
        {
            CultureInfo spoken = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); // 0,5 and not 0.5
                OwnButtons.Put(false, FingerKey.Jump, new Vector2(700.5f, 400.25f), Usual);
                OwnButtons.Resize(false, FingerKey.Jump, 3);
                OwnButtons.Fade(true, FingerKey.Gas, -4);
                OwnButtons.PutStick(new Vector2(300f, 300f), Usual);
                string written = OwnButtons.Written;
                Vector2 at = One(OnFoot, FingerKey.Jump, Usual).On(Usual);
                OwnButtons.Forget();
                Assert.AreEqual("", OwnButtons.Written);
                OwnButtons.Written = written;
                Assert.Less(Vector2.Distance(at, One(OnFoot, FingerKey.Jump, Usual).On(Usual)), 0.2f);
                Assert.AreEqual(1.3f, OwnButtons.Of(false, FingerKey.Jump).Size, 0.001f);
                Assert.AreEqual(0.6f, OwnButtons.Of(true, FingerKey.Gas).Clear, 0.001f);
                var stick = new ThumbStick();
                OwnButtons.Arrange(stick, Usual);
                Assert.Less(Vector2.Distance(new Vector2(300f, 300f), stick.Middle), 0.2f);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = spoken;
            }
        }

        [TestCase("nonsense")]
        [TestCase("foot Jump 0 0 NaN 5 1 1 1;drive Gas 1 0 1e30 x 9 9 1")]
        [TestCase("foot Dance 0 0 10 10 1 1 1")]
        [TestCase(";;; ;")]
        public void WhatCannotBeReadIsForgotten(string words)
        {
            Assert.DoesNotThrow(() => OwnButtons.Written = words);
            Assert.AreEqual("", OwnButtons.Written);
            Assert.AreEqual(FingerPlan.For(OnFoot).Single(b => b.Key == FingerKey.Jump).On(Usual), One(OnFoot, FingerKey.Jump, Usual).On(Usual));
        }

        /// <summary>Everything one could need on foot is on one page, so nothing may cover anything else there either.</summary>
        [Test]
        public void ThePagesShowEveryButtonAndNoneCoversAnother()
        {
            foreach (bool rides in new[] { false, true })
            {
                var all = FingerPlan.Everything(rides).ToArray();
                CollectionAssert.AllItemsAreUnique(all.Select(b => b.Key));
                foreach (Vector2 screen in new[] { Usual, Long, Tablet })
                    foreach (var one in all)
                        foreach (var other in all.Where(b => b.Key != one.Key))
                            Assert.Greater(Vector2.Distance(one.On(screen), other.On(screen)), (one.Wide + other.Wide) * 0.5f, $"{one.Key} and {other.Key}");
            }
            CollectionAssert.IsSubsetOf(new[] { FingerKey.Strike, FingerKey.Aim, FingerKey.Jump, FingerKey.Sneak, FingerKey.Draw, FingerKey.Use, FingerKey.Record, FingerKey.Play, FingerKey.PutDown, FingerKey.Torch, FingerKey.Stop }, FingerPlan.Everything(false).Select(b => b.Key));
            CollectionAssert.AreEquivalent(new[] { FingerKey.Gas, FingerKey.Brake, FingerKey.Left, FingerKey.Right, FingerKey.Throw, FingerKey.Use, FingerKey.Play, FingerKey.Stop }, FingerPlan.Everything(true).Select(b => b.Key));
        }
    }
}
