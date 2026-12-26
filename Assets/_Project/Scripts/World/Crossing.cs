using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// Changes the street from one town into the other. Both are always here: around this spot, where the street is thin,
    /// there is a hole with the other town in it. A recording from over there makes the hole open until it has swallowed everything.
    /// </summary>
    public class Crossing : MonoBehaviour
    {
        public const float RestingRadius = 1.1f;
        const float TapeReach = 4.5f, HerReach = 6f;            // metres from the thin place
        const float DrawsIn = 1.15f, SmallestRadius = 0.45f;    // it pulls together first, as long as the bell takes to swell
        const float Burst = 8f, Quickens = 2.18f;               // metres after the first second, and how it speeds up
        const float Wakes = 0.4f;                               // metres a second, when it shows for the first time
        const float EndOfTheWorld = 190f;
        const float LowTownAir = 1.5f;                          // sound travels strangely there

        /// <summary>For the shaders of a phone: no wall is cut anywhere now, so none of them has to ask at every dot which town it is in.</summary>
        public const string Whole = "DRAWDOWN_WHOLE";
        const int BothWays = 3;                                 // pictures: a phone stops for a moment whenever it draws in a new way. So it uses both once while the game opens, and not when she steps up to the thin place
        const float SeesTheCut = 12f;                           // metres: from further away nobody sees whether somebody who stands in the small hole is cut

        static readonly int ThinPlace = Shader.PropertyToID("_ThinPlace");
        static readonly int ThinEdge = Shader.PropertyToID("_ThinEdge");
        static readonly int WrenAt = Shader.PropertyToID("_WrenAt");

        [SerializeField] PlayerMotor wren;

        Town outside = Town.PellLake;
        float elapsed = -1f;

        /// <summary>Raised as the front passes Wren, with the town she is in from then on.</summary>
        public event Action<Town> Crossed;

        /// <summary>The town Wren is in.</summary>
        public Town Here { get; private set; } = Town.PellLake;

        public bool Underway => elapsed >= 0f;

        /// <summary>Nothing shows yet, nothing can be heard, and no tape opens it.</summary>
        public bool Sleeping
        {
            get => sleeping;
            set
            {
                sleeping = value;
                if (sleeping && !Underway) Front = 0f;
            }
        }

        bool sleeping;
        GlobalKeyword whole;
        int pictures;
        Camera eye;

        /// <summary>How far the other town reaches, in metres from this spot.</summary>
        public float Front { get; private set; } = RestingRadius;

        /// <summary>0 in Pell Lake, 1 in Low Town, and in between while the front is on its way past her.</summary>
        public float LowTownShare
        {
            get
            {
                float inside = Underway ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1.5f, 30f, Front - Away(Eyes))) : 0f;
                return outside == Town.LowTown ? 1f - inside : inside;
            }
        }

        Vector3 Eyes => wren != null ? wren.transform.position : transform.position;

        public void Configure(PlayerMotor player) => wren = player;

        public Town TownAt(Vector3 point) => Away(point) < Front ? outside.Other() : outside;

        void Awake()
        {
            whole = GlobalKeyword.Create(Whole);
            WorldSound.Made += Hear;
            WorldSound.Air = 1f;
            Show();
        }

        void OnDestroy()
        {
            WorldSound.Made -= Hear;
            WorldSound.Air = 1f;
            Shader.SetGlobalVector(ThinEdge, Vector4.zero); // so the editor shows today's street again
            Shader.SetKeyword(whole, false);
        }

        void Update()
        {
            pictures++;
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (Underway)
            {
                elapsed += deltaTime;
                float open = elapsed - DrawsIn;
                Front = open < 0f
                    ? Mathf.Lerp(RestingRadius, SmallestRadius, Mathf.SmoothStep(0f, 1f, elapsed / DrawsIn))
                    : SmallestRadius + Burst * Mathf.Pow(open, Quickens);
                if (open > 0f && Here == outside && Front > Away(Eyes)) Arrive(outside.Other());
                if (Front >= EndOfTheWorld) Settle(outside.Other());
            }
            else if (!Sleeping) Front = Mathf.MoveTowards(Front, RestingRadius, deltaTime * Wakes);
            Show();
        }

        /// <summary>No crossing: the other town is simply not there any more.</summary>
        public void SnapTo(Town town)
        {
            Settle(town);
            Arrive(town);
            Show();
        }

        void Settle(Town town)
        {
            outside = town;
            elapsed = -1f;
            Front = Sleeping ? 0f : RestingRadius;
        }

        void Arrive(Town town)
        {
            if (Here == town) return;
            Here = town;
            WorldSound.Air = town == Town.LowTown ? LowTownAir : 1f;
            Crossed?.Invoke(town);
        }

        void Hear(WorldSound sound)
        {
            if (Sleeping || Underway || !sound.FromTape || sound.Cue.town != outside.Other()) return;
            if (Away(sound.Position) > TapeReach || Away(Eyes) > HerReach) return;
            elapsed = 0f;
        }

        float Away(Vector3 point)
        {
            Vector3 way = point - transform.position;
            return Mathf.Sqrt(way.x * way.x + way.z * way.z);
        }

        void Show()
        {
            Vector3 at = transform.position;
            float wild = Mathf.Lerp(0.34f, 3.2f, Mathf.InverseLerp(RestingRadius, 40f, Front));
            float bright = Underway ? Mathf.Lerp(0.4f, 2.4f, elapsed / DrawsIn) : 0.4f * Mathf.Clamp01(Front / RestingRadius); // hardly more than wet tarmac, until it opens
            Shader.SetGlobalVector(ThinPlace, new Vector4(at.x, at.y, at.z, Front));
            Shader.SetGlobalVector(ThinEdge, new Vector4((float)outside, wild, bright, LowTownShare));
            Shader.SetGlobalVector(WrenAt, new Vector4(Eyes.x, Eyes.y, Eyes.z, 1f));
            if (Application.isPlaying) Shader.SetKeyword(whole, Phone.Here && pictures > BothWays && !Underway && outside == Town.PellLake && (Front <= 0f || !CanBeSeen()));
        }

        /// <summary>What counts is the camera: on the title page it is not where she is.</summary>
        bool CanBeSeen()
        {
            if (eye == null) eye = Camera.main;
            return Away(eye != null ? eye.transform.position : Eyes) < SeesTheCut;
        }

        /// <summary>For looking at one town while the game is not running.</summary>
        public void ShowIn(Town town)
        {
            outside = town;
            Show();
        }
    }
}
