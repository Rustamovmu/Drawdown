using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>A crate of the civil defence. There are rounds in it for every gun, and somebody still fills it up.</summary>
    [RequireComponent(typeof(Usable))]
    public class Supplies : MonoBehaviour
    {
        public const float FillsAfter = 90f;
        const int Loads = 3, AtLeast = 6;

        /// <summary>She has taken what was in one.</summary>
        public static event Action<Supplies> Took;

        public static readonly List<Supplies> All = new List<Supplies>();

        [Tooltip("What can be seen on it while there is something in it.")]
        [SerializeField] GameObject inside;

        Usable offer;
        Armed wren;
        float empty;

        public Usable Offer => offer != null ? offer : offer = GetComponent<Usable>();
        public bool Full => empty <= 0f;

        void Awake()
        {
            Offer.Used += Give;
            All.Add(this);
        }

        void OnDestroy() => All.Remove(this);

        void Update()
        {
            if (wren == null) wren = FindFirstObjectByType<Armed>();
            if (wren != null) Tick(wren, Time.deltaTime);
        }

        public void Tick(Armed her, float deltaTime)
        {
            wren = her;
            empty = Mathf.Max(0f, empty - deltaTime);
            Offer.Words = Full ? "TAKE ROUNDS" : "";
            if (inside != null && inside.activeSelf != Full) inside.SetActive(Full);
        }

        void Give()
        {
            if (!Full || wren == null) return;
            foreach (Weapon gun in wren.Rack)
                if (!gun.Can.Swings && !gun.Endless) gun.Find(0, Mathf.Max(AtLeast, gun.Can.Holds * Loads));
            empty = FillsAfter;
            Took?.Invoke(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Took = null;
            All.Clear();
        }
    }
}
