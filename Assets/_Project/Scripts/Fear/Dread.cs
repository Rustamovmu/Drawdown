using UnityEngine;

namespace Drawdown
{
    /// <summary>What the night knows and Wren does not: something is near her. Whatever sings or plays reads it here.</summary>
    public static class Dread
    {
        /// <summary>0 nothing, 1 it is behind her.</summary>
        public static float Level { get; set; }
        /// <summary>One of them has just been ended, and this is still in the air, from 1 to 0.</summary>
        public static float Mourning { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Level = Mourning = 0f;
    }
}
