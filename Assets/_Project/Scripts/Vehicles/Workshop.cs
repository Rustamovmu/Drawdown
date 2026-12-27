using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Whoever stops here with a broken car drives away with a whole one.</summary>
    public class Workshop : MonoBehaviour
    {
        const float Reach = 7f;
        static readonly List<Workshop> all = new List<Workshop>();
        static readonly string[] Words = { "THERE. LIKE NEW. NOW DRIVE LIKE YOU PAID FOR IT.", "I HAVE BEATEN THE WORST OF IT OUT. ON THE HOUSE.", "WHAT DID YOU HIT, A MOOSE? IT RUNS AGAIN." };

        [SerializeField] AudioSource tools;
        [Tooltip("Whoever has a word to say about it.")]
        [SerializeField] Townsperson owner;
        int next;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static Workshop At(Vector3 car)
        {
            foreach (Workshop one in all)
                if ((one.transform.position - car).sqrMagnitude < Reach * Reach) return one;
            return null;
        }

        public void Done()
        {
            if (tools != null) tools.Play();
            if (owner != null && owner.isActiveAndEnabled && !owner.Lies) owner.Say(Words[next++ % Words.Length]);
        }
    }
}
