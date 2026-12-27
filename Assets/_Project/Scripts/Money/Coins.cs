using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>A few coins on the ground.</summary>
    public class Coins : MonoBehaviour
    {
        const float Hops = 0.45f, Flies = 0.22f, HopsUp = 0.55f, AtHerBelt = 0.9f; // seconds, seconds, metres, metres

        /// <summary>Everything that lies where she could see it.</summary>
        public static readonly List<Coins> All = new List<Coins>();
        /// <summary>Everything that still lies about, where it sleeps too.</summary>
        public static readonly List<Coins> Everywhere = new List<Coins>();
        /// <summary>She has them now.</summary>
        public static event Action<Coins> Took;

        [SerializeField] int worth = 5;
        [Tooltip("Somebody lost them here long ago. What falls out of something she has killed is not remembered.")]
        [SerializeField] bool lost;

        Vector3 from, to;
        float hop = -1f, fly = -1f;

        public int Worth => worth;
        public bool Lost => lost;

        public void Configure(int coins, bool longAgo = false)
        {
            worth = coins;
            lost = longAgo;
        }

        public void Adds(int more) => worth += more;

        /// <summary>They jump out of what has fallen.</summary>
        public void Hop(Vector3 start, Vector3 end)
        {
            from = start;
            to = end;
            hop = 0f;
            transform.position = end; // whoever asks where they are means where they will lie
        }

        /// <summary>The same ones have the same name the next evening.</summary>
        public static string KeyOf(Coins one)
        {
            Vector3 at = one.transform.position;
            return $"COINS {Mathf.RoundToInt(at.x * 10f)} {Mathf.RoundToInt(at.z * 10f)}";
        }

        void Awake() => Everywhere.Add(this);
        void OnDestroy() => Everywhere.Remove(this);
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Lets them hop and fly. True when they have reached her.</summary>
        public bool Comes(bool near, Transform her, float dt)
        {
            Transform shown = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (hop >= 0f)
            {
                hop += dt / Hops;
                if (shown != null) shown.position = Vector3.Lerp(from, to, hop) + Vector3.up * (4f * HopsUp * Mathf.Clamp01(hop) * (1f - Mathf.Clamp01(hop)));
                if (hop < 1f) return false;
                hop = -1f;
                if (shown != null) shown.localPosition = Vector3.zero;
            }
            if (fly < 0f && !near) return false;
            fly = Mathf.Max(fly, 0f) + dt / Flies;
            if (shown != null) shown.position = Vector3.Lerp(transform.position, her.position + Vector3.up * AtHerBelt, fly * fly);
            return fly >= 1f;
        }

        /// <summary>From now on they do not lie there any more.</summary>
        public int Take()
        {
            Forget(this);
            Took?.Invoke(this);
            return worth;
        }

        /// <summary>Somebody took them on an earlier evening, or they were swept together with others.</summary>
        public static void Forget(Coins one)
        {
            Everywhere.Remove(one);
            one.gameObject.SetActive(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll()
        {
            All.Clear();
            Everywhere.Clear();
            Took = null;
        }
    }
}
