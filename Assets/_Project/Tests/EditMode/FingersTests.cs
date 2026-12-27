using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    /// <summary>What thumbs do on glass, without a street round it.</summary>
    public class FingersTests
    {
        /// <summary>A screen of 16 to 9, a long phone, and a tablet, in the units everything is placed in.</summary>
        static readonly Vector2[] Screens = { new Vector2(1600f, 900f), new Vector2(1951f, 900f), new Vector2(1600f, 1200f) };

        static FingerPlan.Situation OnFoot => new FingerPlan.Situation { HasRecorder = true, RecorderNear = true, SomethingOnTape = true, HasWeapon = true, HasTorch = true };

        // ---- the stick ----

        static ThumbStick Stick() => new ThumbStick { Middle = new Vector2(225f, 205f) };
        static Vector2 Beside(float right, float up) => new Vector2(225f, 205f) + new Vector2(right, up) * ThumbStick.Reach;

        [Test]
        public void TheStickStaysWhereItIs()
        {
            var stick = Stick();
            Assert.AreEqual(Vector2.zero, stick.Way);
            foreach (Vector2 at in new[] { Beside(0.3f, -0.4f), Beside(-0.9f, 0.2f), Beside(1.2f, 1.1f) })
            {
                stick.Down(at);
                stick.Drag(at + new Vector2(500f, 300f), 0.02f);
                Assert.AreEqual(new Vector2(225f, 205f), stick.Middle, "it has come along with the thumb");
                Assert.LessOrEqual(stick.Knob.magnitude, 1.001f, "the knob has left its ring");
                stick.Up();
            }
            stick.Down(Beside(0f, 0.8f));
            Assert.AreEqual(1f, stick.Way.y, 0.01f, "where the thumb lands is already a way to go");
            Assert.AreEqual(0f, stick.Way.x, 0.01f);
        }

        [Test]
        public void OnlyWhatLandsInItsCornerIsForTheStick()
        {
            var stick = Stick();
            foreach (Vector2 at in new[] { Vector2.zero, Beside(0f, 0f), Beside(1.4f, 0f), Beside(0f, 1.4f), Beside(-1.5f, -1f) }) Assert.IsTrue(stick.Takes(at), at.ToString());
            foreach (Vector2 at in new[] { Beside(2.2f, 0f), Beside(0f, 2.2f), new Vector2(700f, 500f) }) Assert.IsFalse(stick.Takes(at), at.ToString());
        }

        [Test]
        public void AShorterPushIsASlowerWalkAndATremorIsNone()
        {
            var stick = Stick();
            stick.Down(Beside(0f, 0f));
            stick.Drag(Beside(0.08f, 0f), 0.02f);
            Assert.AreEqual(Vector2.zero, stick.Way);
            stick.Drag(Beside(0.42f, 0f), 0.02f);
            Assert.That(stick.Way.x, Is.InRange(0.3f, 0.6f));
            Assert.IsFalse(stick.Beyond);
            stick.Drag(Beside(0.85f, 0f), 0.02f);
            Assert.AreEqual(1f, stick.Way.x, 0.01f);
            Assert.IsFalse(stick.Beyond, "inside the ring she only walks");
        }

        [Test]
        public void PastItsRingSheRuns()
        {
            var stick = Stick();
            stick.Down(Beside(0f, 0f));
            stick.Drag(Beside(-1.15f, 0f), 0.02f);
            Assert.IsTrue(stick.Beyond, "to every side");
            Assert.AreEqual(1f, stick.Way.magnitude, 0.01f);
            stick.Drag(Beside(-0.95f, 0f), 0.02f);
            Assert.IsTrue(stick.Beyond, "a thumb trembles");
            stick.Drag(Beside(-0.7f, 0f), 0.02f);
            Assert.IsFalse(stick.Beyond);
            stick.Up();
            Assert.AreEqual(Vector2.zero, stick.Way);
        }

        [Test]
        public void AThumbThatHasMissedTheRingOnlyWalksUntilItIsPushed()
        {
            var stick = Stick();
            stick.Down(Beside(1.2f, 0f));
            for (int i = 0; i < 20; i++) stick.Drag(Beside(1.2f, 0f), 0.02f);
            Assert.AreEqual(1f, stick.Way.x, 0.01f);
            Assert.IsFalse(stick.Beyond, "she runs although nobody has pushed anything");
            stick.Drag(Beside(1.4f, 0f), 0.02f);
            Assert.IsTrue(stick.Beyond);
        }

        [Test]
        public void SlidUpToTheRunningFigureSheRunsOnUntilItIsTouchedAgain()
        {
            var stick = Stick();
            stick.Down(Beside(0f, 0f));
            Assert.IsFalse(stick.Offers, "nobody runs yet");
            stick.Drag(Beside(0f, 1.2f), 0.02f);
            Assert.IsTrue(stick.Offers);
            for (int i = 0; i < 20; i++) stick.Drag(stick.Sign, 0.02f);
            Assert.IsTrue(stick.WouldRunOn);
            stick.Up();
            Assert.IsTrue(stick.RunsOn);
            Assert.AreEqual(Vector2.up, stick.Way);
            Assert.IsTrue(stick.Beyond && stick.Offers);
            stick.Down(Beside(0f, 0f));
            Assert.IsFalse(stick.RunsOn);
            Assert.AreEqual(Vector2.zero, stick.Way);
        }

        /// <summary>Things that go on by themselves were the worst of the first evening on a phone.</summary>
        [Test]
        public void SheNeverRunsOnByAccident()
        {
            var stick = Stick();
            stick.Down(Beside(0f, 0f));
            stick.Drag(Beside(0f, 1.3f), 0.02f);
            stick.Drag(stick.Sign, 0.02f);
            stick.Drag(stick.Sign, 0.02f);
            stick.Up();
            Assert.IsFalse(stick.RunsOn, "the thumb only shot past");
            stick.Down(Beside(0f, 0f));
            for (int i = 0; i < 30; i++) stick.Drag(Beside(0f, 1.3f), 0.02f);
            stick.Up();
            Assert.IsFalse(stick.RunsOn, "running is not running on");
            stick.Down(stick.Sign);
            for (int i = 0; i < 30; i++) stick.Drag(stick.Sign, 0.02f);
            stick.Up();
            Assert.IsFalse(stick.RunsOn, "whoever wants to stop her touches just there");
            stick.Down(Beside(0f, 0f));
            for (int i = 0; i < 30; i++) stick.Drag(stick.Sign, 0.02f);
            stick.Up();
            stick.Drop();
            Assert.IsFalse(stick.RunsOn || stick.Beyond || stick.Offers);
            Assert.AreEqual(Vector2.zero, stick.Way);
        }

        // ---- the buttons ----

        static FingerPlan.Situation Armed(Weapon.Kind kind, bool low = false)
        {
            var now = OnFoot;
            now.InHand = kind;
            now.NeedsRounds = low;
            now.HasRecorder = now.RecorderNear = false; // it hangs from her belt
            return now;
        }

        static FingerPlan.Situation Driving(bool strength = false)
        {
            var now = OnFoot;
            now.Riding = now.CanUse = now.Stowed = true;
            now.HasRecorder = false;
            now.ByStrength = strength;
            return now;
        }

        static FingerKey[] Keys(FingerPlan.Situation now) => FingerPlan.For(now).Select(b => b.Key).ToArray();

        [Test]
        public void OnFootThereIsOneButtonForEachThingAndNoMore()
        {
            CollectionAssert.AreEquivalent(new[] { FingerKey.Stop, FingerKey.Torch, FingerKey.Strike, FingerKey.Jump, FingerKey.Sneak, FingerKey.Draw, FingerKey.Record, FingerKey.Play, FingerKey.PutDown }, Keys(OnFoot));
            var blank = OnFoot;
            blank.SomethingOnTape = false;
            CollectionAssert.DoesNotContain(Keys(blank), FingerKey.Play, "there is nothing to play");
            var here = OnFoot;
            here.CanUse = true;
            CollectionAssert.Contains(Keys(here), FingerKey.Use);
            var range = OnFoot;
            range.AtTheRange = true;
            CollectionAssert.Contains(Keys(range), FingerKey.Call);
        }

        [Test]
        public void WithAPistolTheyAreForShooting()
        {
            CollectionAssert.AreEquivalent(new[] { FingerKey.Stop, FingerKey.Torch, FingerKey.Strike, FingerKey.Jump, FingerKey.Sneak, FingerKey.Draw, FingerKey.Aim }, Keys(Armed(Weapon.Kind.Pistol)));
            var low = FingerPlan.For(Armed(Weapon.Kind.Pistol, true)).ToArray();
            Assert.AreEqual(FingerSign.Shoot, low.Single(b => b.Key == FingerKey.Strike).Sign);
            Assert.AreEqual(FingerSign.Load, low.Single(b => b.Key == FingerKey.Record).Sign, "the key that records loads a gun");
            Assert.AreEqual(FingerSign.PutAway, low.Single(b => b.Key == FingerKey.Draw).Sign);
            var knife = FingerPlan.For(Armed(Weapon.Kind.Knife)).ToArray();
            Assert.AreEqual(FingerSign.Stab, knife.Single(b => b.Key == FingerKey.Strike).Sign);
            Assert.IsFalse(knife.Any(b => b.Key == FingerKey.Aim), "nobody takes aim with a knife");
        }

        [Test]
        public void OneButtonPutsTheRecorderDownPicksItUpAndThrowsIt()
        {
            FingerSign Shows(FingerPlan.Situation now) => FingerPlan.For(now).Single(b => b.Key == FingerKey.PutDown).Sign;
            var now = OnFoot;
            Assert.AreEqual(FingerSign.PutDown, Shows(now));
            now.GetsReadyToThrow = true;
            Assert.AreEqual(FingerSign.Throw, Shows(now));
            now.GetsReadyToThrow = now.HasRecorder = false;
            Assert.AreEqual(FingerSign.PickUp, Shows(now));
        }

        [Test]
        public void WithoutTheSmallMapThereIsAButtonForTheLargeOne()
        {
            CollectionAssert.DoesNotContain(Keys(OnFoot), FingerKey.Map);
            var now = OnFoot;
            now.NoSmallMap = true;
            CollectionAssert.Contains(Keys(now), FingerKey.Map);
            now = Driving();
            now.NoSmallMap = true;
            CollectionAssert.Contains(Keys(now), FingerKey.Map);
        }

        [Test]
        public void WhatHoldsHerLeavesHerOneBigButton()
        {
            var now = OnFoot;
            now.Held = true;
            var shown = FingerPlan.For(now).ToArray();
            Assert.AreEqual(1, shown.Length);
            Assert.AreEqual(FingerKey.Strike, shown[0].Key);
            Assert.AreEqual(FingerSign.BreakFree, shown[0].Sign);
        }

        [Test]
        public void WhateverSheDrivesHasFourArrowsAHornAndAWayOut()
        {
            var expected = new[] { FingerKey.Gas, FingerKey.Brake, FingerKey.Left, FingerKey.Right, FingerKey.Throw, FingerKey.Use, FingerKey.Stop };
            CollectionAssert.AreEquivalent(expected, Keys(Driving()));
            CollectionAssert.AreEquivalent(expected, Keys(Driving(true)), "a bicycle is driven the same way");
            var boat = Driving(true);
            boat.Silent = true;
            CollectionAssert.DoesNotContain(Keys(boat), FingerKey.Throw, "a boat has no bell");
            var loud = Driving();
            loud.Plays = true;
            CollectionAssert.Contains(Keys(loud), FingerKey.Play, "nobody can stop the tape");
            foreach (Vector2 screen in Screens)
            {
                Vector2 On(FingerKey key) => FingerPlan.For(Driving()).Single(b => b.Key == key).On(screen);
                Assert.Greater(On(FingerKey.Gas).x, screen.x * 0.8f, "the right thumb goes and stops");
                Assert.AreEqual(On(FingerKey.Gas).x, On(FingerKey.Brake).x, 1f);
                Assert.Greater(On(FingerKey.Gas).y, On(FingerKey.Brake).y);
                Assert.Less(On(FingerKey.Right).x, screen.x * 0.33f, "the left one steers");
                Assert.AreEqual(On(FingerKey.Left).y, On(FingerKey.Right).y, 1f);
                Assert.Greater(On(FingerKey.Right).x, On(FingerKey.Left).x);
            }
        }

        /// <summary>The running figure stands over the arrow for forwards then, and a thumb that slides up to it must not get out or ring the bell.</summary>
        [Test]
        public void OverTheArrowForwardsThereIsRoomForAllHerStrength()
        {
            foreach (Vector2 screen in Screens)
            {
                var shown = FingerPlan.For(Driving(true)).ToArray();
                Vector2 figure = FingerPlan.Strength(shown.Single(b => b.Key == FingerKey.Gas), screen);
                Assert.Greater(figure.y, shown.Single(b => b.Key == FingerKey.Gas).On(screen).y + 75f + 42f, "it lies on the arrow");
                foreach (var one in shown) Assert.Greater(Vector2.Distance(figure, one.On(screen)), 42f + one.Wide * 0.5f + 8f, $"{one.Key} on {screen}");
            }
        }

        static IEnumerable<FingerPlan.Situation> Everything()
        {
            foreach (bool use in new[] { false, true })
                foreach (bool range in new[] { false, true })
                {
                    var many = new List<FingerPlan.Situation> { OnFoot, Armed(Weapon.Kind.Pistol, true), Armed(Weapon.Kind.Knife), Driving(), Driving(true) };
                    for (int i = 0; i < many.Count; i++)
                    {
                        var one = many[i];
                        one.CanUse |= use;
                        one.AtTheRange = one.NoSmallMap = range;
                        one.Plays = use;
                        yield return one;
                    }
                }
        }

        [Test]
        public void EveryButtonIsWideEnoughForAThumbAndNoneTouchesAnother()
        {
            foreach (Vector2 screen in Screens)
                foreach (var now in Everything())
                {
                    var shown = FingerPlan.For(now).ToArray();
                    CollectionAssert.AllItemsAreUnique(shown.Select(b => b.Key));
                    foreach (var one in shown)
                    {
                        // 44 points on an iPhone and 48 on Android are about 104 of these. What stops the game may be a little smaller, and so may a lamp.
                        Assert.GreaterOrEqual(one.Wide, one.Key == FingerKey.Stop || one.Key == FingerKey.Torch ? 92f : 104f, one.Key.ToString());
                        Vector2 at = one.On(screen);
                        float half = one.Wide * 0.5f;
                        Assert.IsTrue(at.x - half >= 8f && at.y - half >= 8f && at.x + half <= screen.x - 8f && at.y + half <= screen.y - 8f, $"{one.Key} leaves a screen of {screen}");
                        if (!now.Riding) Assert.Greater(Vector2.Distance(at, new Vector2(225f, 205f)), ThumbStick.Reach + half + 20f, $"{one.Key} on the stick");
                        foreach (var other in shown)
                            if (other.Key != one.Key) Assert.Greater(Vector2.Distance(at, other.On(screen)), half + other.Wide * 0.5f + 8f, $"{one.Key} and {other.Key} on {screen}");
                    }
                }
        }

        /// <summary>On most phones a swipe from the edge goes back. As high as thumbs play beside one it belongs to the game, and above that to the phone.</summary>
        [Test]
        public void TheEdgesAreHersAsHighAsThumbsPlayThere()
        {
            const float dots = 2f, justInside = 3f; // for each unit; units
            foreach (Vector2 screen in Screens)
            {
                RectInt[] edges = Phone.Edges(Mathf.RoundToInt(screen.x * dots), Mathf.RoundToInt(screen.y * dots));
                bool Hers(float x, float y) => edges.Any(e => e.Contains(new Vector2Int(Mathf.RoundToInt(x * dots), Mathf.RoundToInt((screen.y - y) * dots)))); // a phone counts downwards
                var stick = new ThumbStick { Middle = new Vector2(225f, 205f) };
                for (float up = justInside; up < stick.Sign.y + 60f; up += 20f) Assert.IsTrue(Hers(justInside, up), $"beside the stick, {up} up, on {screen}");
                foreach (FingerPlan.Situation now in Everything())
                    foreach (FingerPlan.Button one in FingerPlan.For(now).Where(b => b.Corner.y == 0f)) // those at the top are only touched
                        foreach (float half in new[] { -0.45f, 0f, 0.45f })
                        {
                            Vector2 at = one.On(screen);
                            Assert.IsTrue(Hers(at.x < screen.x * 0.5f ? justInside : screen.x - justInside, Mathf.Max(justInside, at.y + one.Wide * half)), $"beside {one.Key} on {screen}");
                        }
                foreach (float side in new[] { justInside, screen.x - justInside }) Assert.IsFalse(Hers(side, screen.y * 0.8f), "no way back is left on " + screen);
                Assert.IsFalse(Hers(screen.x * 0.5f, 100f), "the middle was never the phone's");
            }
        }

        [Test]
        public void TheOneForStrikingIsTheLargestAndTheOthersLieRoundIt()
        {
            foreach (var now in new[] { OnFoot, Armed(Weapon.Kind.Pistol, true) })
            {
                var shown = FingerPlan.For(now).ToArray();
                var strike = shown.Single(b => b.Key == FingerKey.Strike);
                Vector2 middle = strike.On(Screens[0]);
                Assert.Less(Vector2.Distance(middle, new Vector2(1600f, 0f)), 320f, "a thumb has to stretch for it");
                foreach (var one in shown.Where(b => b.Key != FingerKey.Strike)) Assert.Greater(strike.Wide, one.Wide * 1.3f);
                foreach (var key in new[] { FingerKey.Jump, FingerKey.Sneak, FingerKey.Aim })
                    foreach (var one in shown.Where(b => b.Key == key)) Assert.Less(Vector2.Distance(one.On(Screens[0]), middle), 215f, key + " is out of reach");
            }
        }

        [Test]
        public void EverySignIsDrawnWithAFewStrokes()
        {
            foreach (FingerSign sign in Enum.GetValues(typeof(FingerSign)))
            {
                Vector2[][] strokes = FingerSigns.StrokesOf(sign);
                Assert.Greater(strokes.Length, 0, sign.ToString());
                Assert.LessOrEqual(strokes.Sum(s => s.Length), 160, sign + " is no quick drawing");
                foreach (Vector2 at in strokes.SelectMany(s => s)) Assert.IsTrue(at.x >= 0f && at.x <= FingerSigns.Side && at.y >= 0f && at.y <= FingerSigns.Side, sign + " runs over its edge");
            }
        }

        // ---- larger writing ----

        [Test]
        public void EverythingSaidFitsInThreeLargeRows()
        {
            int lines = 0;
            foreach (string chapter in new[] { "Chapter1", "Chapter2", "Chapter3", "Night" })
                foreach (Match said in Regex.Matches(File.ReadAllText("Assets/_Project/Dialogue/" + chapter + ".yarn"), @"^\s*[A-Z][A-Za-z. ]*: (.+)$", RegexOptions.Multiline))
                {
                    string words = said.Groups[1].Value.Trim().ToUpperInvariant();
                    string[] rows = Lines.Wrap(words, Lines.LargeRow, Lines.LargeRows);
                    Assert.LessOrEqual(rows.Length, Lines.LargeRows, words);
                    Assert.LessOrEqual(rows.Max(r => r.Length), Lines.LargeRow, words);
                    Assert.AreEqual(words, string.Join(" ", rows));
                    lines++;
                }
            Assert.Greater(lines, 150);
        }

        [Test]
        public void EveryGoalFitsInTwoLargeRows()
        {
            foreach (Story.Aim aim in Enum.GetValues(typeof(Story.Aim)))
                foreach (bool again in new[] { false, true })
                    foreach (string row in Lines.Wrap(Story.Words(aim, again), 30, 2)) Assert.LessOrEqual(row.Length, 30, Story.Words(aim, again));
        }

        [Test]
        public void RowsAreAboutTheSameLength()
        {
            string[] rows = Lines.Wrap("ONE TWO THREE FOUR FIVE SIX SEVEN EIGHT NINE TEN ELEVEN TWELVE THIRTEEN FOURTEEN FIFTEEN", 40, 3);
            Assert.AreEqual(3, rows.Length);
            Assert.Less(rows.Max(r => r.Length) - rows.Min(r => r.Length), 12, string.Join("|", rows));
            Assert.AreEqual(1, Lines.Wrap("SHORT", 40, 3).Length);
        }

        [Test]
        public void ALongListStandsHigherAndALargeOneStaysOnTheScreen()
        {
            foreach (int many in new[] { 1, 4, 6, 8, 16 })
                foreach (bool large in new[] { false, true })
                {
                    Rect[] rows = Menu.Lay(many, large, many > 9 ? 268f : -190f, many > 9 ? 41f : 45f);
                    Assert.AreEqual(many, rows.Length);
                    foreach (Rect row in rows) Assert.IsTrue(row.yMin >= -440f && row.yMax <= 330f && row.xMin >= 60f && row.xMax <= 1240f, $"{many} rows, large {large}: {row}");
                    for (int i = 0; i < many; i++)
                        for (int j = 0; j < i; j++) Assert.IsFalse(rows[i].Overlaps(rows[j]), $"rows {i} and {j} of {many}, large {large}");
                    if (large) foreach (Rect row in rows) Assert.GreaterOrEqual(row.height, 62f, "too low for a finger");
                }
            Assert.AreEqual(-190f, Menu.Lay(6, false, -190f, 45f)[0].center.y, 0.01f, "a short list stays where it was");
        }

        // ---- where the ring round the goal may go ----

        [Test]
        public void TheRingRoundHerGoalNeverLiesOnAButton()
        {
            foreach (Vector2 screen in Screens)
                for (float x = -0.7f; x <= 0.7f; x += 0.05f)
                    for (float y = -0.7f; y <= 0.7f; y += 0.05f)
                    {
                        Vector2 at = GoalHud.Within(new Vector2(x, y), screen, true) + screen * 0.5f;
                        Assert.IsTrue(at.x > 40f && at.y > 40f && at.x < screen.x - 40f && at.y < screen.y - 40f);
                        foreach (var now in Everything()) foreach (var one in FingerPlan.For(now)) Assert.Greater(Vector2.Distance(at, one.On(screen)), one.Wide * 0.5f + 20f, $"{one.Key} on {screen}, for {x:0.00} {y:0.00}");
                        Assert.Greater(Vector2.Distance(at, new Vector2(225f, 205f)), ThumbStick.Reach + 20f, $"the stick on {screen}, for {x:0.00} {y:0.00}");
                    }
        }
    }
}
