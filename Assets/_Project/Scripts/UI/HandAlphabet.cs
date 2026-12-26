using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Wren's handwriting. Each letter is a few pen strokes on a grid 4 wide and 6 high.</summary>
    public static class HandAlphabet
    {
        public const float LetterWidth = 4f, LetterHeight = 6f;

        // Pairs of digits are x and y. A space lifts the pen.
        static readonly Dictionary<char, string> Drawn = new Dictionary<char, string>
        {
            { 'A', "002640 1232" }, { 'B', "0006 063645443303 3342413000" }, { 'C', "4536160501103041" },
            { 'D', "0006 0626444220 2000" }, { 'E', "46060040 0333" }, { 'F', "460600 0333" },
            { 'G', "45361605011030414323" }, { 'H', "0006 4640 0343" }, { 'I', "2620" }, { 'J', "4641301001" },
            { 'K', "0006 460340" }, { 'L', "060040" }, { 'M', "0006234640" }, { 'N', "00064046" },
            { 'O', "160501103041453616" }, { 'P', "00063645443303" }, { 'Q', "160501103041453616 2240" },
            { 'R', "00063645443303 2340" }, { 'S', "453616050413334241301001" }, { 'T', "0646 2620" },
            { 'U', "060110304146" }, { 'V', "062046" }, { 'W', "0610243046" }, { 'X', "0046 0640" },
            { 'Y', "062346 2320" }, { 'Z', "06460040" },
            { '0', "160501103041453616 1135" }, { '1', "152620" }, { '2', "05163645440040" },
            { '3', "05163645443313 334241301001" }, { '4', "30360242" }, { '5', "460603334241301001" },
            { '6', "36150301103041423303" }, { '7', "064610" }, { '8', "13040516364544331302011030414233" },
            { '9', "10314345361605041343" }, { '-', "1333" }, { '+', "0343 2125" }, { '\'', "2625" }, { '.', "2021" }, { ',', "2110" }, { '!', "2622 2021" }, { '?', "0516364544332322 2021" }, { ' ', "" }
        };

        static readonly Dictionary<char, Vector2[][]> Strokes = new Dictionary<char, Vector2[][]>();

        public static bool CanWrite(char letter) => Drawn.ContainsKey(letter);

        public static Vector2[][] StrokesOf(char letter)
        {
            if (Strokes.TryGetValue(letter, out var known)) return known;
            string[] parts = Drawn[letter].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            var strokes = new Vector2[parts.Length][];
            for (int s = 0; s < parts.Length; s++)
            {
                strokes[s] = new Vector2[parts[s].Length / 2];
                for (int p = 0; p < strokes[s].Length; p++)
                    strokes[s][p] = new Vector2(parts[s][p * 2] - '0', parts[s][p * 2 + 1] - '0');
            }
            return Strokes[letter] = strokes;
        }
    }
}
