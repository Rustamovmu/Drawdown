using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>A weapon or a box of rounds that somebody left somewhere in Pell Lake.</summary>
    public class Found : MonoBehaviour
    {
        /// <summary>Everything that lies where she could see it. The houses far away from her sleep.</summary>
        public static readonly List<Found> All = new List<Found>();
        /// <summary>Everything that still lies about, in the houses that sleep too.</summary>
        public static readonly List<Found> Everywhere = new List<Found>();

        [SerializeField] Weapon.Kind kind;
        [SerializeField] int rounds;
        [SerializeField] bool onlyRounds;
        [Tooltip("For what lies on its side: half of how thick it is.")]
        [SerializeField] float half;
        [Tooltip("On pegs, or in a log.")]
        [SerializeField] bool hangs;

        public Weapon.Kind Is => kind;
        public int Rounds => rounds;
        public bool OnlyRounds => onlyRounds;
        public float Half => half;
        public bool Hangs => hangs;

        /// <summary>What Wren would call it.</summary>
        public string Label => onlyRounds ? rounds + " " + Weapon.Of(kind).Rounds : "THE " + Weapon.Of(kind).Label;

        public void Configure(Weapon.Kind which, int howMany, bool justTheRounds = false)
        {
            kind = which;
            rounds = howMany;
            onlyRounds = justTheRounds;
        }

        public void LiesOnItsSide(float halfOfIt) => half = halfOfIt;
        public void StaysThere() => hangs = true;

        /// <summary>The same one has the same name the next evening.</summary>
        public static string KeyOf(Found found)
        {
            Vector3 at = found.transform.position;
            return $"{found.Label} {Mathf.RoundToInt(at.x * 10f)} {Mathf.RoundToInt(at.z * 10f)}";
        }

        /// <summary>Seconds until somebody has put a new box where one was, and how far she has to be away for it.</summary>
        public const float FillsAfter = 150f, NotBeforeHerEyes = 14f;

        static readonly List<Found> Emptied = new List<Found>();
        float gone;

        /// <summary>From now on it does not lie there any more, not even when the house wakes up. Rounds come back after a while, a weapon does not.</summary>
        public void Take()
        {
            Everywhere.Remove(this);
            gameObject.SetActive(false);
            if (!onlyRounds) return;
            gone = 0f;
            Emptied.Add(this);
        }

        /// <summary>So many seconds have passed, and she is there.</summary>
        public static void LieAgain(Vector3 her, float seconds)
        {
            for (int i = Emptied.Count - 1; i >= 0; i--)
            {
                Found one = Emptied[i];
                if ((one.gone += seconds) < FillsAfter || (one.transform.position - her).sqrMagnitude < NotBeforeHerEyes * NotBeforeHerEyes) continue;
                Emptied.RemoveAt(i);
                Everywhere.Add(one);
                one.gameObject.SetActive(true);
            }
        }

        void Awake() => Everywhere.Add(this);
        void OnDestroy()
        {
            Everywhere.Remove(this);
            Emptied.Remove(this);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            All.Clear();
            Everywhere.Clear();
            Emptied.Clear();
        }
    }
}
