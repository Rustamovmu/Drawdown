using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>One thing Wren can hold to defend herself with: what it does, and how many rounds are left for it.</summary>
    public class Weapon : MonoBehaviour
    {
        public enum Kind { Rifle, Shotgun, Pistol, Hatchet, Bat, Knife }

        /// <summary>One like many others, or one of the nine that have to be earned. How it is held depends on its kind all the same.</summary>
        public enum Make { Plain, WarPistol, PumpGun, GreaseGun, Sword, FlareGun, LongRifle, DrumGun, AssaultRifle, BellGun }

        public static readonly Make[] Earned = { Make.WarPistol, Make.PumpGun, Make.GreaseGun, Make.Sword, Make.FlareGun, Make.LongRifle, Make.DrumGun, Make.AssaultRifle, Make.BellGun };

        /// <summary>What a kind of weapon can do. Seconds, metres and degrees.</summary>
        public readonly struct Nature
        {
            public readonly string Label, Rounds;
            public readonly int Holds, Pellets;
            public readonly float Pause, Loads, Spread, Reach, Fades, Power, Carry, Kick;
            /// <summary>It fires for as long as she holds the trigger.</summary>
            public readonly bool Runs;

            public Nature(string label, string rounds, int holds, int pellets, float pause, float loads, float spread, float reach, float fades, float power, float carry, float kick, bool runs = false)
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
                Runs = runs;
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

        /// <summary>In the order of what has to be earned. None of them ever runs dry.</summary>
        static readonly Nature[] Special =
        {
            //         on the screen  its rounds       holds pellets pause loads spread reach fades power carry kick
            new Nature("WAR PISTOL",    "", 8,  1, 0.24f, 1.3f, 0.45f, 120f, 80f,  2.6f,  130f, 0.6f),
            new Nature("PUMP GUN",      "", 6,  9, 0.90f, 2.4f, 3.2f,  50f,  17f,  0.9f,  150f, 1.35f),
            new Nature("GREASE GUN",    "", 30, 1, 0.14f, 1.9f, 1.5f,  90f,  45f,  1.2f,  120f, 0.26f, true),
            new Nature("SWORD",         "", 0,  1, 0.62f, 0f,   0f,    1.80f, 1f,  5.0f,  6f,   0f),
            new Nature("FLARE GUN",     "", 1,  1, 0.40f, 1.4f, 0.6f,  130f, 100f, 4.0f,  90f,  0.9f),
            new Nature("LONG RIFLE",    "", 6,  1, 1.15f, 2.4f, 0.04f, 320f, 320f, 10f,   170f, 1.1f),
            new Nature("DRUM GUN",      "", 60, 1, 0.10f, 2.8f, 1.7f,  90f,  45f,  1.3f,  125f, 0.22f, true),
            new Nature("ASSAULT RIFLE", "", 30, 1, 0.11f, 2.1f, 0.8f,  200f, 150f, 2.3f,  160f, 0.32f, true),
            new Nature("BELL GUN",      "", 2,  1, 0.70f, 2.0f, 0.25f, 150f, 150f, 12f,   180f, 1.6f),
        };

        static readonly Kind[] Built = { Kind.Pistol, Kind.Rifle, Kind.Rifle, Kind.Bat, Kind.Pistol, Kind.Rifle, Kind.Rifle, Kind.Rifle, Kind.Shotgun };

        [SerializeField] Kind kind;
        [SerializeField] Make make;
        [Tooltip("The sound it makes, which others hear and a tape can keep.")]
        [SerializeField] SoundCue report;
        [SerializeField] Transform grip, support, muzzle;
        [Tooltip("What is seen while it is in her hands, and what is seen on her back.")]
        [SerializeField] GameObject held, slung;

        public Kind Is => kind;
        public Make Made => make;
        public Nature Can => make == Make.Plain ? Natures[(int)kind] : Of(make);
        public Means With => make == Make.FlareGun ? Means.Fire : make == Make.BellGun ? Means.Bell
            : !Can.Swings ? Means.Shot : kind == Kind.Bat && make == Make.Plain ? Means.Blunt : Means.Edge;
        /// <summary>She works a bolt or a slide after every shot.</summary>
        public bool HasABolt => kind == Kind.Rifle && !Can.Runs;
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
        public static Nature Of(Make make) => Special[(int)make - 1];
        /// <summary>What kind of weapon it is held and used like.</summary>
        public static Kind BuiltOn(Make make) => Built[(int)make - 1];

        public void Configure(Kind which, SoundCue sound, Make made = Make.Plain)
        {
            kind = which;
            make = made;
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

        /// <summary>For her own pistol, and for whatever she has earned, there is always another magazine in her pocket. She has to load it, but she never stands there with nothing.</summary>
        public bool Endless => !Can.Swings && (kind == Kind.Pistol || make != Make.Plain);

        public bool NeedsRounds => !Can.Swings && Loaded < Can.Holds && (Spare > 0 || Endless);

        public void Load()
        {
            int into = Endless ? Can.Holds - Loaded : Mathf.Min(Can.Holds - Loaded, Spare);
            Loaded += into;
            Spare = Mathf.Max(0, Spare - into);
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
