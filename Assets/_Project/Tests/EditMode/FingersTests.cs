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

        [Test]
        public void TheStickIsWhereTheThumbLands()
        {
            var stick = new ThumbStick();
            Assert.AreEqual(Vector2.zero, stick.Way);
            stick.Down(new Vector2(231f, 317f));
            Assert.AreEqual(new Vector2(231f, 317f), stick.Middle);
            Assert.AreEqual(Vector2.zero, stick.Way, "she walks before the thumb has moved");
            stick.Drag(new Vector2(231f, 317f + ThumbStick.Reach));
            Assert.AreEqual(1f, stick.Way.y, 0.01f);
            Assert.AreEqual(0f, stick.Way.x, 0.01f);
        }

        [Test]
        public void AShorterPushIsASlowerWalkAndATremorIsNone()
        {
            var stick = new ThumbStick();
            stick.Down(Vector2.zero);
            stick.Drag(new Vector2(ThumbStick.Reach * 0.06f, 0f));
            Assert.AreEqual(Vector2.zero, stick.Way);
            stick.Drag(new Vector2(ThumbStick.Reach * 0.5f, 0f));
            Assert.That(stick.Way.x, Is.InRange(0.3f, 0.6f));
            Assert.IsFalse(stick.Beyond);
        }

        [Test]
        public void PushedWellBeyondItsRingSheRuns()
        {
            var stick = new ThumbStick();
            stick.Down(Vector2.zero);
            stick.Drag(new Vector2(0f, ThumbStick.Reach * 1.15f));
            Assert.IsFalse(stick.Beyond, "she runs although the thumb is hardly over the ring");
            stick.Drag(new Vector2(0f, ThumbStick.Reach * 1.6f));
            Assert.IsTrue(stick.Beyond);
            Assert.AreEqual(1f, stick.Way.magnitude, 0.01f);
            stick.Up();
            Assert.IsFalse(stick.Beyond);
            Assert.AreEqual(Vector2.zero, stick.Way);
        }

        [Test]
        public void ItComesAlongSoThatTurningRoundIsNeverALongWay()
        {
            var stick = new ThumbStick();
            stick.Down(Vector2.zero);
            stick.Drag(new Vector2(0f, 900f));
            Assert.Less(Vector2.Distance(stick.Middle, new Vector2(0f, 900f)), ThumbStick.Reach * 2f, "the thumb has left the stick behind");
            stick.Drag(new Vector2(0f, 900f - ThumbStick.Reach * 3f));
            Assert.Less(stick.Way.y, -0.9f);
        }

        // ---- the buttons ----

        [Test]
        public void EverythingShePlaysWithHasAButton()
        {
            var shown = FingerPlan.For(OnFoot).Select(b => b.Key).ToArray();
            foreach (var key in new[] { FingerKey.Run, FingerKey.Record, FingerKey.Play, FingerKey.Strike, FingerKey.Map, FingerKey.Stop, FingerKey.Jump, FingerKey.Sneak, FingerKey.Kick, FingerKey.Draw, FingerKey.PutDown, FingerKey.Throw, FingerKey.Torch })
                CollectionAssert.Contains(shown, key);
            CollectionAssert.DoesNotContain(shown, FingerKey.Use, "there is nothing to use");
            CollectionAssert.DoesNotContain(shown, FingerKey.Aim, "there is nothing to aim with");
            CollectionAssert.DoesNotContain(shown, FingerKey.Call, "nobody can be called in the town");
        }

        [Test]
        public void WithAPistolTheyAreForShooting()
        {
            var now = OnFoot;
            now.InHand = Weapon.Kind.Pistol;
            now.NeedsRounds = true;
            now.RecorderNear = false; // it hangs from her belt
            var shown = FingerPlan.For(now).ToArray();
            Assert.AreEqual(FingerSign.Shoot, shown.Single(b => b.Key == FingerKey.Strike).Sign);
            Assert.AreEqual(FingerSign.Load, shown.Single(b => b.Key == FingerKey.Record).Sign, "the key that records loads a gun");
            CollectionAssert.IsSubsetOf(new[] { FingerKey.Aim, FingerKey.Next, FingerKey.Draw }, shown.Select(b => b.Key));
            now.NeedsRounds = false;
            CollectionAssert.DoesNotContain(FingerPlan.For(now).Select(b => b.Key), FingerKey.Record, "it is full");
            now.InHand = Weapon.Kind.Knife;
            Assert.AreEqual(FingerSign.Stab, FingerPlan.For(now).Single(b => b.Key == FingerKey.Strike).Sign);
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
        public void InACarThereAreTwoPedals()
        {
            var now = OnFoot;
            now.Riding = true;
            now.CanUse = true;
            var shown = FingerPlan.For(now).Select(b => b.Key).ToArray();
            CollectionAssert.IsSubsetOf(new[] { FingerKey.Gas, FingerKey.Brake, FingerKey.Jump, FingerKey.Throw, FingerKey.Use, FingerKey.Record }, shown);
            foreach (var key in new[] { FingerKey.Strike, FingerKey.Kick, FingerKey.Sneak, FingerKey.Draw }) CollectionAssert.DoesNotContain(shown, key);
            now.ByStrength = true;
            shown = FingerPlan.For(now).Select(b => b.Key).ToArray();
            CollectionAssert.Contains(shown, FingerKey.Run, "nobody can pedal hard");
            CollectionAssert.DoesNotContain(shown, FingerKey.Gas);
        }

        static IEnumerable<FingerPlan.Situation> Everything()
        {
            foreach (bool use in new[] { false, true })
                foreach (bool range in new[] { false, true })
                {
                    foreach (Weapon.Kind? arm in new Weapon.Kind?[] { null, Weapon.Kind.Pistol, Weapon.Kind.Knife })
                    {
                        var one = OnFoot;
                        one.CanUse = use;
                        one.AtTheRange = range;
                        one.InHand = arm;
                        one.NeedsRounds = arm == Weapon.Kind.Pistol;
                        one.RecorderNear = arm == null;
                        yield return one;
                    }
                    foreach (bool strength in new[] { false, true })
                    {
                        var one = OnFoot;
                        one.CanUse = one.Riding = true;
                        one.AtTheRange = range;
                        one.ByStrength = strength;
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
                        // 44 points on an iPhone and 48 on Android are about 104 of these. What stops the game may be a little smaller.
                        Assert.GreaterOrEqual(one.Wide, one.Key == FingerKey.Stop || one.Key == FingerKey.Map ? 92f : 100f, one.Key.ToString());
                        Vector2 at = one.On(screen);
                        float half = one.Wide * 0.5f;
                        Assert.IsTrue(at.x - half >= 8f && at.y - half >= 8f && at.x + half <= screen.x - 8f && at.y + half <= screen.y - 8f, $"{one.Key} leaves a screen of {screen}");
                        foreach (var other in shown)
                            if (other.Key != one.Key) Assert.Greater(Vector2.Distance(at, other.On(screen)), half + other.Wide * 0.5f + 8f, $"{one.Key} and {other.Key} on {screen}");
                    }
                }
        }

        [Test]
        public void TheOneForStrikingIsTheLargestAndNearestTheThumb()
        {
            var shown = FingerPlan.For(OnFoot).ToArray();
            var strike = shown.Single(b => b.Key == FingerKey.Strike);
            Vector2 screen = Screens[0], thumb = new Vector2(screen.x, 0f);
            foreach (var one in shown.Where(b => b.Key != FingerKey.Strike))
            {
                Assert.Greater(strike.Wide, one.Wide * 1.3f);
                Assert.Greater(Vector2.Distance(one.On(screen), thumb), Vector2.Distance(strike.On(screen), thumb), one.Key.ToString());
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
                        foreach (var one in FingerPlan.For(OnFoot)) Assert.Greater(Vector2.Distance(at, one.On(screen)), one.Wide * 0.5f + 20f, $"{one.Key} on {screen}, for {x:0.00} {y:0.00}");
                    }
        }
    }
}
