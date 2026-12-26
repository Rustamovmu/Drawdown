using UnityEngine;

namespace Drawdown
{
    /// <summary>Who speaks, and below it what is said: two rows of a line each, or for larger writing up to three shorter ones that grow upwards.</summary>
    public class Caption
    {
        const float Larger = 1.36f, Apart = 1.5f; // times the height of a letter

        readonly HandLettering who;
        readonly HandLettering[] rows;
        readonly Vector2[] at;
        readonly Vector2 whoAt, whoWide, wide;

        /// <summary>As they are placed now, so they stand in the usual size.</summary>
        public Caption(HandLettering who, HandLettering[] rows)
        {
            this.who = who;
            this.rows = rows;
            whoAt = who.rectTransform.anchoredPosition;
            whoWide = who.rectTransform.sizeDelta;
            wide = rows[0].rectTransform.sizeDelta;
            at = System.Array.ConvertAll(rows, r => r.rectTransform.anchoredPosition);
        }

        public void Write(string speaker, string words)
        {
            bool large = Choices.Large;
            string[] parts = large ? Lines.Wrap(words, Lines.LargeRow, Lines.LargeRows) : Lines.Wrap(words, Lines.RowLength);
            float tall = wide.y * Larger, lowest = at[1].y;
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].Words = i < parts.Length ? parts[i] : "";
                RectTransform row = rows[i].rectTransform;
                row.sizeDelta = large ? new Vector2(wide.x, tall) : wide;
                row.anchoredPosition = large ? new Vector2(at[0].x, lowest + (parts.Length - 1 - i) * tall * Apart) : at[i];
            }
            who.Words = speaker;
            who.rectTransform.sizeDelta = large ? whoWide * Larger : whoWide;
            who.rectTransform.anchoredPosition = large ? new Vector2(whoAt.x, lowest + (parts.Length - 0.1f) * tall * Apart) : whoAt;
        }

        /// <summary>So many letters are on the page already.</summary>
        public void Written(int letters)
        {
            foreach (HandLettering row in rows)
            {
                row.Written = Mathf.Max(0, letters);
                letters -= row.Words.Length;
            }
        }
    }
}
