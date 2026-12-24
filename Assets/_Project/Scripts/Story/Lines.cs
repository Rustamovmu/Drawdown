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
            if (best >= 0) return new[] { text.Substring(0, best), text.Substring(best + 1) };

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

        static int Off(string text, int at) => System.Math.Abs(at * 2 - text.Length);
    }
}
