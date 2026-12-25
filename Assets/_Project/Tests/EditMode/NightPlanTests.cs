using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What is decided about a night before it begins, all of it by its number.</summary>
    public class NightPlanTests
    {
        const int Nights = 300;

        /// <summary>Thirty places in a town of about the right size.</summary>
        static readonly Vector2[] Town = Enumerable.Range(0, 30).Select(i => Quaternion.Euler(0f, 0f, i * 137.5f) * Vector2.right * (22f + i * 11f)).Select(v => (Vector2)v).ToArray();

        static NightPlan Night(int number) => new NightPlan(number, Town, Vector2.zero, 9, 25, 4, 6);
        static IEnumerable<NightPlan> All => Enumerable.Range(1, Nights).Select(Night);
        static string Told(NightPlan night) => string.Join(",", night.Posts) + "|" + string.Join(",", night.Large) + "|" + string.Join(",", night.Small) + "|" + night.Bed + "|" + night.Bend + "|" +
            string.Join(",", night.Visits.Select(v => $"{v.Minute} {v.Who} {v.Post} {v.Several}"));

        [Test]
        public void TheSameNumberIsTheSameNightForEverybody()
        {
            foreach (int number in new[] { 1, 412, 9999 }) Assert.AreEqual(Told(Night(number)), Told(Night(number)));
            // Written down once: another computer, or the next version, has to come to the same.
            Assert.AreEqual("2,5,3,1,4,0", string.Join(",", Drawn(new Lots(412), 6)));
        }

        static int[] Drawn(Lots lots, int many)
        {
            int[] all = Enumerable.Range(0, many).ToArray();
            lots.Mix(all);
            return all;
        }

        [Test]
        public void EveryOtherNumberIsAnotherNight() => Assert.AreEqual(Nights, All.Select(Told).Distinct().Count());

        [Test]
        public void SixPostsAndNoneOfThemTwice()
        {
            foreach (NightPlan night in All)
            {
                Assert.AreEqual(NightPlan.Keys, night.Posts.Length);
                Assert.AreEqual(NightPlan.Keys, night.Posts.Distinct().Count());
            }
            Assert.AreEqual(Town.Length, All.SelectMany(n => n.Posts).Distinct().Count(), "some places never have a key");
        }

        [Test]
        public void TwoKeysNeverHangAtTheSameCorner()
        {
            Vector2[] pairs = Town.Concat(Town.Select(p => p + Vector2.one * 5f)).ToArray(); // a second post beside every one
            for (int number = 1; number <= 300; number++)
            {
                Vector2[] at = new NightPlan(number, pairs, Vector2.zero, 4, 4, 4, 4).Posts.Select(i => pairs[i]).ToArray();
                for (int i = 0; i < at.Length; i++)
                    for (int j = 0; j < i; j++)
                        Assert.Greater(Vector2.Distance(at[i], at[j]), NightPlan.Apart, "night " + number);
            }
        }

        [Test]
        public void TheFirstIsNotFarAndTheRoundCanBeWalked()
        {
            foreach (NightPlan night in All)
            {
                Vector2[] at = night.Posts.Select(i => Town[i]).ToArray();
                Assert.Less(at.Min(p => p.magnitude), 130f, "night " + night.Number);
                float round = NightPlan.Round(at, Vector2.zero);
                Assert.That(round, Is.InRange(NightPlan.ShortestRound, NightPlan.LongestRound), "night " + night.Number);
                for (int i = 0; i < at.Length; i++)
                    for (int j = 0; j < i; j++) Assert.Greater(Vector2.Distance(at[i], at[j]), NightPlan.Apart, "night " + night.Number);
            }
        }

        [Test]
        public void EverythingThatLiesAboutLiesInExactlyOnePlace()
        {
            foreach (NightPlan night in All)
            {
                CollectionAssert.AreEquivalent(Enumerable.Range(0, 9), night.Large);
                CollectionAssert.AreEquivalent(Enumerable.Range(0, 25), night.Small);
            }
            for (int i = 0; i < 9; i++) Assert.Greater(All.Select(n => n.Large[i]).Distinct().Count(), 7, "it nearly always lies in the same place");
        }

        [Test]
        public void TheHillAndTheStagAreSomewhereElse()
        {
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 4), All.Select(n => n.Bed).Distinct());
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 6), All.Select(n => n.Bend).Distinct());
        }

        [Test]
        public void ItBeginsQuietlyAndGetsWorse()
        {
            foreach (NightPlan night in All)
            {
                CollectionAssert.IsOrdered(night.Visits.Select(v => v.Minute));
                Assert.GreaterOrEqual(night.Visits[0].Minute, 45, "they come before she has turned a key");
                Assert.Less(night.Visits.Last().Minute, NightPlan.Dawn - 20);
                int half = NightPlan.Dawn / 2;
                Assert.Greater(night.Visits.Count(v => v.Minute >= half), night.Visits.Count(v => v.Minute < half), "night " + night.Number);
                Assert.IsTrue(night.Visits.All(v => v.Post >= 0 && v.Post < NightPlan.Keys && v.Several >= 1 && v.Several <= 3));
            }
        }

        [Test]
        public void HeComesUpFromTheLakeOnceAndTheDogsNotTooOften()
        {
            foreach (NightPlan night in All)
            {
                Assert.AreEqual(1, night.Visits.Count(v => v.Who == Visit.Kind.Lamplighter), "night " + night.Number);
                Assert.That(night.Visits.Count(v => v.Who == Visit.Kind.Dogs), Is.InRange(1, 3), "night " + night.Number);
                Assert.LessOrEqual(night.Visits.Count(v => v.Who == Visit.Kind.Echo), 2, "night " + night.Number);
                Assert.GreaterOrEqual(night.Visits.Count(v => v.Who == Visit.Kind.Drowned), 5, "night " + night.Number);
            }
        }

        [Test]
        public void TonightIsTheSameForEverybodyUntilMidnight()
        {
            var day = new DateTime(2027, 1, 1);
            int tonight = NightPlan.Tonight(day.AddHours(3));
            Assert.AreEqual(tonight, NightPlan.Tonight(day.AddHours(23)));
            int[] month = Enumerable.Range(0, 60).Select(i => NightPlan.Tonight(day.AddDays(i))).ToArray();
            Assert.IsTrue(month.All(n => n >= 1 && n <= NightPlan.Most));
            Assert.Greater(month.Distinct().Count(), 57);
            Assert.Greater(Enumerable.Range(1, 59).Average(i => Mathf.Abs(month[i] - month[i - 1])), 800f, "one can guess tomorrow's from today's");
        }

        // ---- what time it is ----

        [TestCase(0f, "TEN O'CLOCK", "10.00 PM")]
        [TestCase(31f, "HALF PAST TEN", "10.31 PM")]
        [TestCase(120f, "MIDNIGHT", "12.00 AM")]
        [TestCase(118f, "MIDNIGHT", "11.58 PM")]
        [TestCase(250f, "TEN PAST TWO", "2.10 AM")]
        [TestCase(284.5f, "QUARTER TO THREE", "2.44 AM")]
        [TestCase(455f, "TWENTY-FIVE TO SIX", "5.35 AM")]
        [TestCase(480f, "SIX O'CLOCK", "6.00 AM")]
        public void OneSaysWhatTimeItIs(float minute, string words, string digits)
        {
            Assert.AreEqual(words, Hours.Say(minute));
            Assert.AreEqual(digits, Hours.Digits(minute));
        }

        [Test]
        public void HerHandCanWriteAnyTime()
        {
            for (int minute = 0; minute <= NightPlan.Dawn; minute++)
                foreach (char letter in Hours.Say(minute) + Hours.Digits(minute))
                    Assert.IsTrue(letter == ' ' || HandAlphabet.CanWrite(letter), Hours.Say(minute) + " " + letter);
        }

        [Test]
        public void TheBellStrikesAsOftenAsItIsLate() =>
            CollectionAssert.AreEqual(new[] { 11, 12, 1, 2, 3, 4, 5, 6 }, Enumerable.Range(1, 8).Select(Hours.Strokes));

        // ---- how one writes to a friend ----

        [Test]
        public void WhatIsSentToAFriendSaysWhichNightItWas()
        {
            string words = NightResult.Tell(new NightResult { number = 412, lived = true, keys = 11, fallen = 3, minute = 480f });
            StringAssert.Contains("NIGHT 412", words);
            StringAssert.Contains("11 keys", words);
            StringAssert.Contains("dawn", words);
            words = NightResult.Tell(new NightResult { number = 7, lived = false, keys = 1, fallen = 0, minute = 250f, by = "THE DOGS" });
            StringAssert.Contains("NIGHT 7", words);
            StringAssert.Contains("1 key,", words);
            StringAssert.Contains("2.10 AM", words);
            StringAssert.Contains("the dogs", words);
        }

        [Test]
        public void ALongerNightIsBetterAndAmongThoseWhoLivedTheMostKeys()
        {
            var early = new NightResult { lived = false, minute = 100f, keys = 9 };
            var late = new NightResult { lived = false, minute = 300f, keys = 2 };
            var lived = new NightResult { lived = true, minute = 480f, keys = 0 };
            var busy = new NightResult { lived = true, minute = 480f, keys = 12 };
            CollectionAssert.AreEqual(new[] { busy, lived, late, early }, new[] { late, busy, early, lived }.OrderByDescending(r => r.Worth));
        }
    }
}
