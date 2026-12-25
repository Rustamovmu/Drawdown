using System;
using System.Globalization;
using UnityEngine;

namespace Drawdown
{
    /// <summary>What time it is, counted in minutes since ten in the evening, and how one says it.</summary>
    public static class Hours
    {
        const int Ten = 22 * 60, Day = 24 * 60, Rounds = 5;

        static readonly string[] Names = { "TWELVE", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE", "TEN", "ELEVEN" };
        static readonly string[] Past = { "", "FIVE", "TEN", "QUARTER", "TWENTY", "TWENTY-FIVE", "HALF" };

        /// <summary>As she would say it: nobody is more exact than five minutes.</summary>
        public static string Say(float minute)
        {
            int all = (Ten + Mathf.RoundToInt(minute / Rounds) * Rounds) % Day, hour = all / 60, past = all % 60;
            if (past == 0) return hour == 0 ? "MIDNIGHT" : Names[hour % 12] + " O'CLOCK";
            return past <= 30 ? Past[past / Rounds] + " PAST " + Names[hour % 12] : Past[(60 - past) / Rounds] + " TO " + Names[(hour + 1) % 12];
        }

        /// <summary>As the clock has it.</summary>
        public static string Digits(float minute)
        {
            int all = (Ten + Mathf.FloorToInt(minute)) % Day, hour = all / 60;
            return string.Format(CultureInfo.InvariantCulture, "{0}.{1:00} {2}", hour % 12 == 0 ? 12 : hour % 12, all % 60, hour < 12 ? "AM" : "PM");
        }

        /// <summary>How often the bell strikes when this many hours have gone by.</summary>
        public static int Strokes(int hour) => (10 + hour - 1) % 12 + 1;

        /// <summary>Where that is on a dial, in degrees from the top to the right.</summary>
        public static float Angle(float minute) => (Ten + minute) % 720f * 0.5f;
    }
}
