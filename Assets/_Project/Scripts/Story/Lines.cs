using System;
using System.Collections.Generic;

namespace Drawdown
{
    /// <summary>Breaks what somebody says into rows for the screen.</summary>
    public static class Lines
    {
        /// <summary>So many letters fit side by side at the bottom of the screen.</summary>
        public const int RowLength = 57;

        public static string[] Wrap(string text, int longest)
        {
            if (text.Length <= longest) return new[] { text };
            // Two rows of about the same length read best, so break as near to the middle as the words allow.
            int best = -1;
            for (int i = text.IndexOf(' '); i >= 0; i = text.IndexOf(' ', i + 1))
                if (i <= longest && text.Length - i - 1 <= longest && (best < 0 || Off(text, i) < Off(text, best))) best = i;
            return best >= 0 ? new[] { text.Substring(0, best), text.Substring(best + 1) } : Filled(text, longest);
        }

        static string[] Filled(string text, int longest)
        {
            var rows = new List<string>();
            string row = "";
            foreach (string word in text.Split(' '))
            {
                if (row != "" && row.Length + 1 + word.Length > longest)
                {
                    rows.Add(row);
                    row = "";
                }
                row += (row == "" ? "" : " ") + word;
            }
            rows.Add(row);
            return rows.ToArray();
        }

        /// <summary>And of the large ones, of which there may be more.</summary>
        public const int LargeRow = 40, LargeRows = 3;

        /// <summary>The same in as few rows as it takes, but not more than so many, and all about as long.</summary>
        public static string[] Wrap(string text, int longest, int most)
        {
            for (int many = 1; many <= most; many++)
                for (int wide = Math.Max(1, text.Length / many); wide <= longest; wide++)
                {
                    string[] rows = Filled(text, wide);
                    if (rows.Length <= many && Array.TrueForAll(rows, r => r.Length <= wide)) return rows;
                }
            return Filled(text, longest);
        }


        static int Off(string text, int at) => Math.Abs(at * 2 - text.Length);
    }
}
