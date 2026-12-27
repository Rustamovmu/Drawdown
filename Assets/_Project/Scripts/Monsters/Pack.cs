using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// The dogs of Old Pell, who were on their chains when the water came. First one hears them far away, then not at all, and then their feet.
    /// They run round her, and one after the other leaps. Up on something, in a car or behind a door she only has to wait.
    /// </summary>
    public class Pack : MonoBehaviour, IHunter, IHunted
    {
        public enum Mood { Away, Howling, Hunting, Leaving }

        const float FirstLeast = 170f, FirstMost = 260f, NextLeast = 220f, NextMost = 380f; // seconds in which nothing else is about
        const float LoudFrom = 85f, Calls = 60f, CallsWithin = 160f;                         // metres a sound carries; seconds it saves them
        const float Nearest = 38f, Furthest = 62f, TriesEvery = 0.5f;
        const float Howls = 4.5f, HowlsAgain = 1.7f;
        const float RingWide = 4.4f, RingBelow = 3.1f, TurnFrom = 3.2f, TurnTo = 6.2f;       // metres
        const float TurnLeast = 1.1f, TurnMost = 2.6f, FirstTurn = 1.6f;                     // seconds between two leaps
        const float Above = 0.72f, GivesUp = 15f, BarkLeast = 0.5f, BarkMost = 1.4f;
        const float GoneAt = 55f, GoneAfter = 14f, WhistleAfter = 1.4f, Among = 0.35f;
        const float ForgetsTheDead = 55f;
        const int AtOnce = 4;

        static readonly string[] Learned = { "THEY ARE FASTER THAN I AM.", "BUT THEY CANNOT CLIMB." };

        [SerializeField] Transform prey, eyes;
        [SerializeField] Hound[] dogs = new Hound[0];
        [SerializeField] SoundCue howl, bark, whistle;
        [SerializeField] Director director;
        [SerializeField] Crossing crossing;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        readonly List<Hound> come = new List<Hound>();
        System.Random dice = new System.Random();
        Spots spots;
        float dt, untilNext, untilTry, untilTurn, untilBark, untilHowl, inMood, above, whistles = -1f;
        Vector3 fell;
        int began;

        public event Action Caught;
        /// <summary>One of them gives tongue: which sound, which take of it, and where.</summary>
        public event Action<SoundCue, int, Vector3> Says;

        public bool Hunted { get; private set; }
        public bool Fallen => Beaten;
        public float Life => Beaten || Now != Mood.Away && come.Count == 0 ? 0f : Now == Mood.Away ? 1f : come.Sum(d => d.Life) / come.Count; // only those that run with it tonight

        public void Harden(float skin)
        {
            Hunted = skin > 1f;
            foreach (Hound dog in dogs) dog.Skin = skin;
        }

        public Mood Now { get; private set; } = Mood.Away;
        public string[] Lesson => Learned;
        public float HoldsFor => 1.5f;
        public Transform Prey => prey;
        /// <summary>Those that are here now, the dead of this evening among them.</summary>
        public IReadOnlyList<Hound> Out => come;
        /// <summary>Half of them are dead, and the others run.</summary>
        public bool Beaten { get; private set; }
        /// <summary>She is up on something, or shut in.</summary>
        public bool CannotReachHer { get; private set; }
        /// <summary>How far away they run round her.</summary>
        public float Wide => CannotReachHer ? RingBelow : RingWide;

        public float Threat
        {
            get
            {
                if (Now == Mood.Away || prey == null) return 0f;
                if (Now == Mood.Howling) return 0.5f;
                if (Now == Mood.Leaving) return 0.2f;
                return CannotReachHer ? 0.7f : Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(30f, 6f, Vector3.Distance(prey.position, transform.position)));
            }
        }

        public void Configure(Transform whom, Transform herEyes, Hound[] all, SoundCue howling, SoundCue barking, SoundCue whistling, Director theDirector, Crossing theCrossing, int seed = 0)
        {
            prey = whom;
            eyes = herEyes;
            dogs = all;
            howl = howling;
            bark = barking;
            whistle = whistling;
            director = theDirector;
            crossing = theCrossing;
            if (seed != 0) dice = new System.Random(seed);
            Begin();
        }

        void Awake()
        {
            WorldSound.Made += Hear;
            Begin();
        }

        void Begin()
        {
            ground &= ~(1 << Townsperson.Layer);
            spots = new Spots(prey, eyes, crossing, ground, dice);
            untilNext = Between(FirstLeast, FirstMost);
            foreach (Hound dog in dogs) dog.Joins(this);
        }

        void Start()
        {
            spots.Folk = FindObjectsByType<Townsperson>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (prey != null) spots.Rider = prey.GetComponent<Rider>();
        }

        void OnDestroy()
        {
            WorldSound.Made -= Hear;
            Hunters.Rests(this);
        }

        /// <summary>The other town has come up around her. There they are still on their chains.</summary>
        void OnDisable() => LetGo();

        void Update() => Tick(Time.deltaTime);

        /// <summary>Shots, and what the birds tell.</summary>
        void Hear(WorldSound sound)
        {
            if (Now != Mood.Away || sound.Echo || sound.Carry < LoudFrom || prey == null || Vector3.Distance(sound.Position, prey.position) > CallsWithin) return;
            untilNext -= Calls;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            dt = deltaTime;
            Whistle();
            Bury();
            if (Now == Mood.Away)
            {
                if (Hunted || director != null && !director.LeavesHerAlone || (untilNext -= dt) > 0f || (untilTry -= dt) > 0f) return;
                untilTry = TriesEvery;
                if (!spots.Safe() && Home.Of(prey.position) == null) Come();
                return;
            }
            inMood += dt;
            transform.position = Closest();
            if (Now == Mood.Howling) Howl();
            else if (Now == Mood.Hunting) Hunt();
            foreach (Hound dog in come) dog.Tick(dt);
            if (Now == Mood.Leaving && (inMood > GoneAfter || come.All(d => d.Dead || Vector3.Distance(d.transform.position, prey.position) > GoneAt))) Away(Between(NextLeast, NextMost));
        }

        Vector3 Closest()
        {
            Vector3 best = transform.position;
            float near = float.MaxValue;
            foreach (Hound dog in come)
            {
                float away = (dog.transform.position - prey.position).sqrMagnitude;
                if (dog.Dead || away >= near) continue;
                near = away;
                best = dog.transform.position;
            }
            return best;
        }

        // ---- they come ----

        void Come()
        {
            if (dogs.All(d => d.Dead) || Thick(prey.position)) return;
            if (spots.Find(0f, 360f, Nearest, Furthest, false, at => !Thick(at) && Home.Of(at) == null, out Vector3 there)) ComeFrom(there);
        }

        /// <summary>As many as run together, from this place.</summary>
        public void ComeFrom(Vector3 there)
        {
            Hound[] left = dogs.Where(d => !d.Dead).ToArray();
            Beaten = false;
            come.Clear();
            come.AddRange(left.OrderBy(_ => dice.Next()).Take(AtOnce));
            began = come.Count;
            transform.position = there;
            for (int i = 0; i < come.Count; i++)
            {
                Vector3 aside = Quaternion.Euler(0f, 90f * i + 20f, 0f) * Vector3.forward * (i == 0 ? 0f : 1.6f);
                come[i].Comes(Footpath.OnGround(there + aside, ground, true), i % 2 == 0 ? 1 : -1);
            }
            Turn(Mood.Howling);
            above = 0f;
            CannotReachHer = false;
            untilTurn = FirstTurn;
            untilHowl = 0f;
            Hunters.Wakes(this);
            Howl();
        }

        /// <summary>Among the trees they lose each other.</summary>
        static bool Thick(Vector3 at) => Forest.Thickness(at.x, at.z) > Among;

        void Howl()
        {
            if ((untilHowl -= dt) <= 0f && inMood < Howls - 1f)
            {
                untilHowl = HowlsAgain;
                Say(howl, come[dice.Next(come.Count)].transform.position, true); // a tape can catch it; the others know it
            }
            if (inMood >= Howls) Turn(Mood.Hunting);
        }

        // ---- they are there ----

        void Hunt()
        {
            if (Away()) return;
            CannotReachHer = OutOfReach();
            above = CannotReachHer ? above + dt : Mathf.Max(0f, above - dt);
            untilTurn -= dt;
            if (above > GivesUp && !Hunted)
            {
                Turn(Mood.Leaving);
                return;
            }
            if ((untilBark -= dt) > 0f || Vector3.Distance(transform.position, prey.position) > 14f) return;
            untilBark = Between(BarkLeast, BarkMost) * (CannotReachHer ? 1f : 2.2f);
            Hound one = come[dice.Next(come.Count)];
            if (!one.Dead) Say(bark, one.transform.position + Vector3.up * 0.7f, false);
        }

        /// <summary>People, or the story, or the forest have got her.</summary>
        bool Away()
        {
            if (come.Any(d => d.Now == Hound.Mood.Holding)) return false;
            if (Hunted && !(director != null && director.Busy)) return false; // it is theirs, where she is
            bool driving = spots.Rider != null && spots.Rider.Riding != null;
            if (!(director != null && director.Busy) && !(spots.Safe() && !driving) && !Thick(prey.position)) return false;
            Turn(Mood.Leaving);
            return true;
        }

        bool OutOfReach()
        {
            if (spots.Rider != null && spots.Rider.Riding != null || Home.Of(prey.position) != null && come.All(d => d.Dead || Door.Between(d.transform.position, prey.position))) return true;
            float floor = float.MaxValue;
            foreach (Hound dog in come)
                if (!dog.Dead && Vector3.Distance(dog.transform.position, prey.position) < 9f) floor = Mathf.Min(floor, Mathf.Abs(prey.position.y - dog.transform.position.y));
            return floor < float.MaxValue && floor > Above;
        }

        internal bool MayLeap(Hound who, float away)
        {
            if (untilTurn > 0f || CannotReachHer || Now != Mood.Hunting || away < TurnFrom || away > TurnTo || come.Any(d => d.HasATurn)) return false;
            untilTurn = Between(TurnLeast, TurnMost) + 1.2f;
            return true;
        }

        internal void Has() => Caught?.Invoke();

        /// <summary>One of them is dead. If that was the half of them, the others have had enough.</summary>
        internal void Lost()
        {
            fell = come.Last(d => d.Dead).transform.position;
            whistles = WhistleAfter;
            if (come.Count(d => d.Dead) * (Hunted ? 1 : 2) < began) return;
            Beaten = true;
            if (Now != Mood.Leaving) Turn(Mood.Leaving);
        }

        /// <summary>The dead lie there as long as she is about, or looks that way.</summary>
        void Bury()
        {
            foreach (Hound dog in dogs)
                if (dog.Dead && dog.gameObject.activeSelf && !come.Contains(dog) && Vector3.Distance(dog.transform.position, prey.position) > ForgetsTheDead && !spots.Ahead(dog.transform.position)) dog.Rots();
        }

        /// <summary>Somebody still calls for them. Only a tape, or she, can hear it.</summary>
        void Whistle()
        {
            if (whistles < 0f || (whistles -= dt) >= 0f) return;
            Say(whistle, fell + Vector3.up, true);
        }

        void Say(SoundCue what, Vector3 at, bool echo)
        {
            if (what == null) return;
            int take = dice.Next(Mathf.Max(1, what.clips.Length));
            Says?.Invoke(what, take, at);
            WorldSound.Make(new WorldSound(what, take, at, what.carry, echo: echo));
        }

        void Turn(Mood mood)
        {
            Now = mood;
            inMood = 0f;
        }

        public void LetGo()
        {
            if (Now != Mood.Away) Away(Between(NextLeast, NextMost));
        }

        void Away(float rests)
        {
            Turn(Mood.Away);
            foreach (Hound dog in come) dog.Goes();
            come.Clear();
            CannotReachHer = false;
            untilNext = rests;
            Hunters.Rests(this);
        }

        float Between(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());
    }
}
