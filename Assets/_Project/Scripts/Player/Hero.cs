using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Whom one can be.</summary>
    public enum Kid { Wren, Jay }

    /// <summary>Who the player is. Both have the same evening, the same friends and the same two hands: only what one sees, and what one is called, is another.</summary>
    public static class Hero
    {
        const float Deeper = 0.9f;

        static readonly Regex Her = new Regex(@"\bWREN\b", RegexOptions.CultureInvariant);
        static Kid now;

        public static event Action Changed;

        /// <summary>To keep it for the next time, see <see cref="Choices.Who"/>.</summary>
        public static Kid Now
        {
            get => now;
            set
            {
                if (now == value) return;
                now = value;
                Changed?.Invoke();
            }
        }

        public static string Name => NameOf(now);
        public static string NameOf(Kid one) => one.ToString().ToUpperInvariant();

        /// <summary>How high the voice is, compared to hers.</summary>
        public static float Voice => now == Kid.Jay ? Deeper : 1f;

        /// <summary>The story was written for Wren. What is said to her is said to whoever is there.</summary>
        public static string Calls(string words) => now == Kid.Wren || string.IsNullOrEmpty(words) ? words : Her.Replace(words, Name);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Changed = null;
            now = Kid.Wren;
        }
    }
}
