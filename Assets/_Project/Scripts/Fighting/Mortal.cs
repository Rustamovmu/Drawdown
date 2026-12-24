using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>One of those that can be ended, if one knows how.</summary>
    public interface IMortal
    {
        string name { get; }
        bool Dead { get; }
        /// <summary>It happened on an earlier evening.</summary>
        void Gone();
    }

    /// <summary>Those that Wren has ended.</summary>
    public static class Mortals
    {
        public static event Action<IMortal> Died;

        public static void End(IMortal one) => Died?.Invoke(one);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Died = null;
    }
}
