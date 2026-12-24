using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>One thing Wren can hold to defend herself with: what it does, and how many rounds are left for it.</summary>
    public class Weapon : MonoBehaviour
    {
        public enum Kind { Rifle, Shotgun, Pistol, Hatchet, Bat, Knife }

        /// <summary>What a kind of weapon can do. Seconds, metres and degrees.</summary>
        public readonly struct Nature
        {
            public readonly string Label, Rounds;
            public readonly int Holds, Pellets;
            public readonly float Pause, Loads, Spread, Reach, Fades, Power, Carry, Kick;

            public Nature(string label, string rounds, int holds, int pellets, float pause, float loads, float spread, float reach, float fades, float power, float carry, float kick)
            {
                Label = label;
                Rounds = rounds;
                Holds = holds;
                Pellets = pellets;
                Pause = pause;
                Loads = loads;
                Spread = spread;
                Reach = reach;
                Fades = fades;
                Power = power;
                Carry = carry;
                Kick = kick;
            }

            public bool Swings => Holds == 0;
        }

        static readonly Nature[] Natures =
        {
            //         on the screen  its rounds       holds pellets pause loads spread reach fades power carry kick
            new Nature("RIFLE",       "RIFLE ROUNDS",   5,   1,      1.35f, 2.6f, 0.12f, 220f, 200f, 4.5f, 160f, 1f),
            new Nature("SHOTGUN",     "SHELLS",         2,   9,      0.50f, 2.0f, 3.6f,  40f,  14f,  0.7f, 150f, 1.5f),
            new Nature("PISTOL",      "PISTOL ROUNDS",  8,   1,      0.30f, 1.6f, 0.7f,  90f,  60f,  1.6f, 130f, 0.55f),
            new Nature("HATCHET",     "",               0,   1,      0.75f, 0f,   0f,    1.35f, 1f,  2.0f, 12f,  0f),
            new Nature("BAT",         "",               0,   1,      0.85f, 0f,   0f,    1.55f, 1f,  2.4f, 14f,  0f),
            new Nature("KNIFE",       "",               0,   1,      0.55f, 0f,   0f,    1.20f, 1f,  1.1f, 2f,   0f),
        };

        [SerializeField] Kind kind;
        [Tooltip("The sound it makes, which others hear and a tape can keep.")]
        [SerializeField] SoundCue report;
        [SerializeField] Transform grip, support, muzzle;
        [Tooltip("What is seen while it is in her hands, and what is seen on her back.")]
        [SerializeField] GameObject held, slung;

        public Kind Is => kind;
        public Nature Can => Natures[(int)kind];
        public Means With => Can.Swings ? kind == Kind.Bat ? Means.Blunt : Means.Edge : Means.Shot;
        public SoundCue Report => report;
        /// <summary>Where her right palm and her left palm close round it.</summary>
        public Transform Grip => grip != null ? grip : transform;
        public Transform Support => support;
        public Transform Muzzle => muzzle != null ? muzzle : transform;

        /// <summary>She has found it.</summary>
        public bool Hers { get; private set; }
        public bool InUse { get; private set; }
        public int Loaded { get; private set; }
        public int Spare { get; private set; }

        public static Nature Of(Kind kind) => Natures[(int)kind];

        public void Configure(Kind which, SoundCue sound)
        {
            kind = which;
            report = sound;
        }

        void Awake() => Show();

        /// <summary>She takes it as it lies there, or only the rounds out of it if she has one already.</summary>
        public void Receive(int rounds)
        {
            if (Hers) Spare += rounds;
            else
            {
                Hers = true;
                Loaded = Mathf.Min(rounds, Can.Holds);
                Spare += rounds - Loaded;
            }
            Show();
        }

        public void Find(int loaded, int spare)
        {
            Loaded = Mathf.Min(Can.Holds, Loaded + loaded);
            Spare += spare;
        }

        public void Take(bool inHand)
        {
            InUse = inHand;
            Show();
        }

        public bool NeedsRounds => !Can.Swings && Loaded < Can.Holds && Spare > 0;

        public void Load()
        {
            int into = Mathf.Min(Can.Holds - Loaded, Spare);
            Loaded += into;
            Spare -= into;
        }

        public void Spend()
        {
            if (Loaded <= 0) throw new InvalidOperationException(name + " is empty");
            Loaded--;
        }

        void Show()
        {
            if (held != null) held.SetActive(InUse);
            if (slung != null) slung.SetActive(Hers && !InUse);
        }
    }
}
