using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>A roll of bandage in somebody's cupboard. She takes it if she has room for one more.</summary>
    [RequireComponent(typeof(Usable))]
    public class Bandage : MonoBehaviour
    {
        /// <summary>Everything that lies where she could see it. The houses far away from her sleep.</summary>
        public static readonly List<Bandage> All = new List<Bandage>();
        /// <summary>Everything that still lies about, in the houses that sleep too.</summary>
        public static readonly List<Bandage> Everywhere = new List<Bandage>();
        public static event Action<Bandage> Took;

        [SerializeField] Wounds wren;

        /// <summary>What it says when she stands before it.</summary>
        public Usable Offer { get; private set; }

        public void Configure(Wounds hers) => wren = hers;

        /// <summary>The same one has the same name the next evening.</summary>
        public static string KeyOf(Bandage one)
        {
            Vector3 at = one.transform.position;
            return $"BANDAGE {Mathf.RoundToInt(at.x * 10f)} {Mathf.RoundToInt(at.z * 10f)}";
        }

        void Awake()
        {
            Offer = GetComponent<Usable>();
            Offer.Used += Give;
            Everywhere.Add(this);
        }

        void OnDestroy() => Everywhere.Remove(this);

        /// <summary>From now on it does not lie there any more, not even when the house wakes up.</summary>
        public void Take()
        {
            Everywhere.Remove(this);
            gameObject.SetActive(false);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            if (wren != null) Tick(wren.transform);
        }

        public void Tick(Transform her)
        {
            if (wren == null) wren = her.GetComponent<Wounds>();
            Offer.Words = wren.Bandages < Wounds.MostBandages ? "TAKE THE BANDAGE" : "";
        }

        void Give()
        {
            if (!wren.Take()) return;
            Take();
            Took?.Invoke(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            All.Clear();
            Everywhere.Clear();
            Took = null;
        }
    }
}
