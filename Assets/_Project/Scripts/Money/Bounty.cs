using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Everything that can fall in Pell Lake.</summary>
    public enum Quarry { WireBird, Crow, Fox, Deer, Hound, Drowned, Man, Echo, Tenant, Stag, Giant, Lamplighter }

    /// <summary>What each of them has swallowed, or had in its pockets: the harder it is, the more.</summary>
    public static class Bounty
    {
        static readonly int[] Worth = { 1, 3, 6, 10, 12, 15, 20, 25, 40, 50, 80, 500 };

        /// <summary>Something has fallen, and where.</summary>
        public static event Action<Quarry, Vector3> Fell;

        public static int Of(Quarry what) => Worth[(int)what];
        public static void Tell(Quarry what, Vector3 at) => Fell?.Invoke(what, at);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Fell = null;
    }
}
