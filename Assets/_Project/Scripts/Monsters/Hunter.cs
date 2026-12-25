using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Something that can get hold of Wren.</summary>
    public interface IHunter
    {
        event Action Caught;
        /// <summary>What she has learned about it when she comes round: two short lines.</summary>
        string[] Lesson { get; }
        /// <summary>Seconds from the moment it has her until everything goes dark.</summary>
        float HoldsFor { get; }
        /// <summary>How much there is to be afraid of just now: 0 nothing, about 0.4 something is not right, 1 run.</summary>
        float Threat { get; }
        /// <summary>She is gone, and nobody sees it: back to where it belongs.</summary>
        void LetGo();
    }

    /// <summary>All of them that are awake.</summary>
    public static class Hunters
    {
        static readonly List<IHunter> awake = new List<IHunter>();

        public static float Threat
        {
            get
            {
                float most = 0f;
                foreach (IHunter one in awake) most = Mathf.Max(most, one.Threat);
                return most;
            }
        }

        /// <summary>Metres to the nearest of them.</summary>
        public static float Nearest(Vector3 to)
        {
            float best = float.MaxValue;
            foreach (IHunter one in awake)
                if (one is Component it && it != null) best = Mathf.Min(best, Vector3.Distance(it.transform.position, to));
            return best;
        }

        /// <summary>Whether one of them is this near, and where the nearest is.</summary>
        public static bool Near(Vector3 to, float within, out Vector3 where)
        {
            where = to;
            float best = within * within;
            foreach (IHunter one in awake)
            {
                if (!(one is Component it) || it == null || !it.gameObject.activeInHierarchy) continue;
                float away = (it.transform.position - to).sqrMagnitude;
                if (away >= best) continue;
                best = away;
                where = it.transform.position;
            }
            return best < within * within;
        }

        public static void Wakes(IHunter one)
        {
            if (!awake.Contains(one)) awake.Add(one);
        }

        public static void Rests(IHunter one) => awake.Remove(one);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => awake.Clear();
    }

    /// <summary>The ground shakes here. The camera feels it.</summary>
    public static class Tremor
    {
        /// <summary>Where, how hard (1 is a tree coming down beside her), and how far away it can still be felt.</summary>
        public static event Action<Vector3, float, float> Felt;

        public static void Shake(Vector3 at, float strength, float reach) => Felt?.Invoke(at, strength, reach);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Felt = null;
    }
}
