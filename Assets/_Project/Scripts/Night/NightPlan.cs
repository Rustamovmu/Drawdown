using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Who comes, when, and near which of the night's six posts.</summary>
    public readonly struct Visit
    {
        public enum Kind { Drowned, Dogs, Lamplighter, Echo }

        /// <summary>Since ten o'clock.</summary>
        public readonly int Minute;
        public readonly Kind Who;
        public readonly int Post, Several;

        public Visit(int minute, Kind who, int post, int several)
        {
            Minute = minute;
            Who = who;
            Post = post;
            Several = several;
        }
    }

    /// <summary>
    /// Everything about a night that is not left to chance once it has begun: where the keys hang, what lies where, and what comes.
    /// It is all in the number, so two people who play the same one have had the same night.
    /// </summary>
    public class NightPlan
    {
        /// <summary>Minutes from ten in the evening until six in the morning.</summary>
        public const int Dawn = 480;
        public const int Keys = 6, Most = 9999;
        /// <summary>Metres: from her door to all six, the shortest way.</summary>
        public const float ShortestRound = 260f, LongestRound = 1150f, Apart = 30f;
        const float Close = 130f;
        const int Tries = 400;

        /// <summary>How many visits each hour has.</summary>
        static readonly int[] EachHour = { 0, 1, 2, 2, 3, 3, 4, 2 };

        public readonly int Number;
        /// <summary>Which of all the posts in the town have a key tonight.</summary>
        public readonly int[] Posts;
        /// <summary>In whose place each thing lies tonight: long ones, and those that fit on a shelf.</summary>
        public readonly int[] Large, Small;
        /// <summary>Where the hill sleeps, and at which bend the stag stands.</summary>
        public readonly int Bed, Bend;
        public readonly Visit[] Visits;

        /// <param name="posts">Every place where a key can hang.</param>
        public NightPlan(int number, IReadOnlyList<Vector2> posts, Vector2 start, int large, int small, int beds, int bends)
        {
            Number = number;
            var lots = new Lots(number);
            Posts = Hang(posts, start, lots);
            Large = Mixed(large, lots);
            Small = Mixed(small, lots);
            Bed = lots.Below(beds);
            Bend = lots.Below(bends);
            Visits = Comings(lots);
        }

        static int[] Mixed(int many, Lots lots)
        {
            int[] all = Enumerable.Range(0, many).ToArray();
            lots.Mix(all);
            return all;
        }

        static int[] Hang(IReadOnlyList<Vector2> posts, Vector2 start, Lots lots)
        {
            int[] best = null;
            float bestOff = float.MaxValue;
            for (int i = 0; i < Tries; i++)
            {
                var chosen = new List<int>();
                foreach (int one in Mixed(posts.Count, lots))
                {
                    if (chosen.Count == 0 && Vector2.Distance(posts[one], start) >= Close) continue; // the first is not far
                    if (chosen.Any(c => Vector2.Distance(posts[c], posts[one]) <= Apart)) continue;
                    chosen.Add(one);
                    if (chosen.Count == Keys) break;
                }
                if (chosen.Count < Keys) continue;
                float round = Round(chosen.Select(c => posts[c]).ToArray(), start);
                float off = Mathf.Max(0f, ShortestRound - round, round - LongestRound);
                if (off >= bestOff) continue;
                best = chosen.ToArray();
                bestOff = off;
                if (off <= 0f) break;
            }
            return best ?? throw new ArgumentException("there are not enough places for the keys");
        }

        /// <summary>How far it is from the start to all of them, always to the next one that is nearest.</summary>
        public static float Round(IReadOnlyList<Vector2> at, Vector2 start)
        {
            var left = new List<Vector2>(at);
            float all = 0f;
            while (left.Count > 0)
            {
                int next = 0;
                for (int i = 1; i < left.Count; i++)
                    if ((left[i] - start).sqrMagnitude < (left[next] - start).sqrMagnitude) next = i;
                all += Vector2.Distance(start, left[next]);
                start = left[next];
                left.RemoveAt(next);
            }
            return all;
        }

        static Visit[] Comings(Lots lots)
        {
            var all = new List<Visit>();
            int dogs = 0, echoes = 0, heComes = 3 + lots.Below(2), firstDogs = 2 + lots.Below(3);
            for (int hour = 0; hour < EachHour.Length; hour++)
                for (int i = 0; i < EachHour[hour]; i++)
                {
                    var who = Visit.Kind.Drowned;
                    if (i == 0 && hour == heComes) who = Visit.Kind.Lamplighter;
                    else if (i == 0 && hour == firstDogs || i == 1 && hour > firstDogs && dogs < 3 && lots.Falls(0.4f))
                    {
                        who = Visit.Kind.Dogs;
                        dogs++;
                    }
                    else if (i == 1 && hour >= 2 && echoes < 2 && lots.Falls(0.4f))
                    {
                        who = Visit.Kind.Echo;
                        echoes++;
                    }
                    int minute = hour * 60 + Mathf.FloorToInt((i + lots.Between(0.1f, 0.9f)) * 58f / EachHour[hour]);
                    if (hour == EachHour.Length - 1) minute = hour * 60 + (minute - hour * 60) / 2; // the last half hour is for running
                    all.Add(new Visit(minute, who, lots.Below(Keys), who == Visit.Kind.Drowned ? 1 + lots.Below(hour < 3 ? 1 : hour < 6 ? 2 : 3) : 1));
                }
            if (dogs == 0) // he came in the hour that was theirs
            {
                int at = all.FindIndex(v => v.Minute >= 300 && v.Who == Visit.Kind.Drowned);
                all[at] = new Visit(all[at].Minute, Visit.Kind.Dogs, all[at].Post, 1);
            }
            return all.OrderBy(v => v.Minute).ToArray();
        }

        /// <summary>The night that everybody has today.</summary>
        public static int Tonight(DateTime day) => 1 + new Lots(day.Year * 1000 + day.DayOfYear).Below(Most);
    }
}
