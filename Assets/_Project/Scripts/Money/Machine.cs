using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>A machine that takes coins.</summary>
    [RequireComponent(typeof(Usable))]
    public class Machine : MonoBehaviour
    {
        /// <summary>She stands before one and wants something.</summary>
        public static event Action<Machine> Asked;

        public static readonly List<Machine> All = new List<Machine>();

        [SerializeField] AudioSource hum;
        [SerializeField] AudioClip takesCoins, drops;

        public Usable Offer { get; private set; }

        void Awake()
        {
            Offer = GetComponent<Usable>();
            Offer.Words = "BUY SOMETHING";
            Offer.Used += () => Asked?.Invoke(this);
            All.Add(this);
        }

        void OnDestroy() => All.Remove(this);

        /// <summary>Something has been paid for, and falls into the tray.</summary>
        public void Pays()
        {
            hum.PlayOneShot(takesCoins, 0.8f);
            hum.PlayOneShot(drops);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Asked = null;
            All.Clear();
        }
    }
}
