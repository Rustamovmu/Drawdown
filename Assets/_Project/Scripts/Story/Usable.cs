using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Something the story lets Wren do in one place: talk to somebody, or take a notice off a door.</summary>
    public class Usable : MonoBehaviour
    {
        public static readonly List<Usable> All = new List<Usable>();

        [SerializeField] float reach = 2.3f;

        /// <summary>What the screen offers her, such as TALK TO ODELL. Nothing while it is not the moment for it.</summary>
        public string Words { get; set; } = "";
        public bool Open => Words != "";
        public float Reach { get => reach; set => reach = value; }
        /// <summary>She takes her time over it.</summary>
        public bool Quietly { get; private set; }

        public event Action Used;

        public void Use(bool quietly = false)
        {
            Quietly = quietly;
            Used?.Invoke();
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => All.Clear();
    }
}
