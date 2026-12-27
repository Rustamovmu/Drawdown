using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>There is only one Lamplighter. Whichever town Wren is in, it lights the lamps there.</summary>
    public class LamplighterRounds : MonoBehaviour
    {
        [SerializeField] Crossing crossing;
        [SerializeField] Lamplighter lamplighter;
        [SerializeField] Transform wren;
        [SerializeField] Vector3[] oldPell = new Vector3[0], lowTown = new Vector3[0];
        [Tooltip("The map of where it can walk in each town.")]
        [SerializeField] Behaviour oldPellMap, lowTownMap;

        Town at = Town.PellLake;

        public void Configure(Vector3[] inOldPell, Vector3[] inLowTown)
        {
            oldPell = inOldPell;
            lowTown = inLowTown;
        }

        void Awake() => Unroll();

        bool upTheStreet, gone;

        /// <summary>It has been killed, or it walks somewhere else tonight.</summary>
        public bool Gone
        {
            get => gone;
            set
            {
                if (gone == value) return;
                gone = value;
                if (enabled && !upTheStreet) lamplighter.gameObject.SetActive(!gone);
            }
        }

        public Transform Lamplighter => lamplighter.transform;

        /// <summary>Once he does his round in 1987: from the lake up the hill, past the lamps that stand where his stood.</summary>
        public void WalkUpTheStreet()
        {
            upTheStreet = true;
            lamplighter.gameObject.SetActive(true);
            oldPellMap.enabled = false;
            lowTownMap.enabled = true;
            // He is already under the third lamp when it catches, and that is the first they see of him.
            lamplighter.BeginRounds(lowTown.Where(l => l.z < 55f).OrderByDescending(l => l.z).ToArray(), 0);
        }

        public void GoBackToTheLake()
        {
            upTheStreet = false;
            Unroll();
            lamplighter.BeginRounds(oldPell, oldPell.Length / 2);
            lamplighter.gameObject.SetActive(!gone);
        }

        void Update()
        {
            if (upTheStreet) return;
            // It stays until the edge reaches it, then it is somewhere else.
            Town there = crossing.Underway ? crossing.TownAt(lamplighter.transform.position) : crossing.Here;
            if (there == at) return;
            at = there;
            Unroll();
            Vector3[] rounds = at == Town.LowTown ? lowTown : oldPell;
            int start = 0;
            for (int i = 1; i < rounds.Length; i++)
                if ((rounds[i] - wren.position).sqrMagnitude > (rounds[start] - wren.position).sqrMagnitude) start = i;
            lamplighter.BeginRounds(rounds, start);
        }

        void Unroll()
        {
            oldPellMap.enabled = at == Town.PellLake;
            lowTownMap.enabled = at == Town.LowTown;
        }
    }
}
