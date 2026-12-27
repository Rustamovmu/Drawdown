using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A voice that has lost whoever it belonged to. It calls from somewhere she cannot see, as somebody she knows, and then it listens.
    /// Any noise is an answer: it comes to where that was, backwards, so that from behind it could still be them.
    /// Its own voice, from a tape, makes it stand still and listen. Then it is only a hollow cast, and breaks.
    /// </summary>
    public class Echo : MonoBehaviour, IHunter, IHoldsOn, ITakesAHit, IUnmarked, IRammed, IHunted
    {
        public enum Mood { Away, Calling, Coming, Still, Taking, Down, Leaving }

        /// <summary>Somebody it can sound like.</summary>
        [Serializable]
        public class Guise
        {
            [Tooltip("Written under the picture. She cannot be sure of it, so it ends with a question mark.")]
            public string who;
            public SoundCue call, goes;
        }

        const string Asks = "IS THERE ANYBODY THERE?", Goodbye = "TELL THEM I CAME, AND NO ONE ANSWERED, THAT I KEPT MY WORD.";
        const string Mine = "YOU?", HerWords = "YOUR OWN VOICE, FROM SOMEWHERE OVER THERE.";

        const float FirstLeast = 45f, FirstMost = 80f, NextLeast = 70f, NextMost = 140f; // seconds in which nothing else is about
        const float SoonCalled = 1.5f;
        const float WholeLeast = 480f, WholeMost = 900f, AfterHaving = 180f;
        const float Nearest = 14f, Furthest = 30f, InTheDark = 21f, Behind = 95f, TriesEvery = 0.5f;
        const float Carries = 48f, Ears = 1.5f, Least = 0.02f;
        const float Waits = 6.5f, StopsIn = 0.5f, Pause = 1.4f;             // seconds it listens, she has to be quiet, and it stands before it asks again
        const int Asked = 3, AskedAgain = 2;
        const float Slowest = 1.5f, Fastest = 3.7f, Quickens = 5f, Halts = 9f, Turns = 200f, TurnsRound = 560f;
        const float ArmsLength = 0.95f, SameFloor = 1.6f, Arrived = 0.8f, TooClose = 3.6f, GivesUp = 40f;
        const float Listens = 3f, NobodyLooks = 0.5f, TooFar = 55f;
        const float Takes = 5.5f, Longest = 3f, FallsBack = 1.5f, HoldsHer = 2.5f, TakesFor = 2.6f, LiesFor = 2.4f, KickedBack = 1.3f, ClosesOnNothing = 0.5f;
        const double WithHers = 0.45;
        const float WalksAt = 1.4f, RunsAt = 5.5f;                          // metres a second, as they were recorded

        static readonly string[][] Lessons = { new[] { "IT CALLS. IF I ANSWER,", "IT KNOWS WHERE I AM." }, new[] { "IT STANDS STILL FOR ITS OWN VOICE.", "THEN IT IS ONLY PLASTER." } };

        [SerializeField] Transform prey, eyes;
        [SerializeField] Guise[] guises = new Guise[0];
        [SerializeField] SoundCue breaks;
        [Tooltip("Whose noise is nobody's answer: the dog's, and what the others make.")]
        [SerializeField] SoundCue[] deafTo = new SoundCue[0];
        [SerializeField] Director director;
        [SerializeField] Crossing crossing;
        [Tooltip("The player's own voice. Without it, it only has the others.")]
        [SerializeField] Voice voice;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        readonly Footpath way = new Footpath(true);
        System.Random dice = new System.Random();
        Spots spots;
        Struggle struggle;
        float left, untilNext, untilTry, listensFrom, wants, unseen, coming, life, sated, dt;
        const float Falters = 0.5f;
        float felt;
        int calls, most, had;
        bool leaves;

        /// <summary>Somebody calls: who it seems to be, what they say, and for how long.</summary>
        public static event Action<string, string, float> Speaks;
        /// <summary>For its body: which sound, and which take of it.</summary>
        public event Action<SoundCue, int> Says;
        public event Action Caught;
        /// <summary>Which way the blow went that broke it.</summary>
        public event Action<Vector3> Broke;
        /// <summary>It has called, and now it is gone again.</summary>
        public event Action Left;

        public Mood Now { get; private set; } = Mood.Away;
        /// <summary>From behind it could still be them, and where it calls from she has to find out herself.</summary>
        public bool Unmarked => Now == Mood.Away || Now == Mood.Calling || Now == Mood.Coming;
        /// <summary>Which of the voices, and so which of the bodies.</summary>
        public int Wears { get; private set; }
        /// <summary>Something she has said herself, if it calls with that.</summary>
        public SoundCue Borrowed { get; private set; }
        /// <summary>How many of the voices she would know.</summary>
        public int Knows { get; set; } = 1;
        /// <summary>It has called her on some evening already.</summary>
        public bool Before { get; set; }
        /// <summary>Somebody has asked for it: it does not wait until nothing else is about.</summary>
        public bool Called { get; set; }
        float skin = 1f;
        bool gone;

        public bool Hunted => skin > 1f;
        public bool Fallen => gone;
        public float Life => gone ? 0f : Now == Mood.Away ? 1f - lost : Mathf.Clamp01(life / Takes);
        float lost;
        public void Harden(float times) => skin = times;

        /// <summary>What she has said out loud lately, if anybody listens to that.</summary>
        public Func<IReadOnlyList<SoundCue>> Hers { get; set; }

        public string[] Lesson => Lessons[Mathf.Clamp(had - 1, 0, 1)];
        public float HoldsFor => 1.7f;
        public Transform Prey => prey;
        public Vector3 At => transform.position;
        public Vector3 Goal { get; private set; }
        public Vector3 Pushed { get; private set; }
        public float Speed { get; private set; }
        public bool Moving => Speed > 0.001f;
        public int Blows { get; private set; }
        /// <summary>Two steps are one round, from 0 to 1. It walks backwards, so it runs backwards.</summary>
        public float Stride { get; private set; }
        public float Haste { get; private set; }

        public float Threat
        {
            get
            {
                if (Now == Mood.Away || prey == null) return 0f;
                float away = Vector3.Distance(prey.position, transform.position);
                return Now == Mood.Taking ? 1f : Now == Mood.Coming ? Mathf.InverseLerp(30f, 7f, away) : 0.4f * Mathf.InverseLerp(34f, 10f, away);
            }
        }

        public void Configure(Transform whom, Transform herEyes, Guise[] voices, SoundCue breaking, SoundCue[] hearsNot, Director theDirector, Crossing theCrossing, int seed = 0)
        {
            prey = whom;
            eyes = herEyes;
            guises = voices;
            breaks = breaking;
            deafTo = hearsNot;
            director = theDirector;
            crossing = theCrossing;
            if (seed != 0) dice = new System.Random(seed);
            Begin();
        }

        void Awake()
        {
            WorldSound.Made += Hear;
            if (voice != null) Hers = () => voice.On ? voice.Said : null;
            Begin();
        }

        void Begin()
        {
            ground &= ~(1 << Townsperson.Layer);
            spots = new Spots(prey, eyes, crossing, ground, dice);
            untilNext = Called ? SoonCalled : spots.Between(FirstLeast, FirstMost);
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

        /// <summary>The other town has come up around her. It has never been here.</summary>
        void OnDisable()
        {
            if (Now == Mood.Away) return;
            if (struggle != null) struggle.Over();
            struggle = null;
            Vanish(spots.Between(NextLeast, NextMost));
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            dt = deltaTime;
            left -= dt;
            sated -= dt;
            listensFrom -= dt;
            if (Now == Mood.Away)
            {
                if (!Called && director != null && !director.LeavesHerAlone || (untilNext -= dt) > 0f || (untilTry -= dt) > 0f) return;
                untilTry = TriesEvery;
                if (!spots.Safe()) Appear();
                return;
            }
            unseen = spots.Sees(transform.position, transform) ? 0f : unseen + dt;
            if (Now == Mood.Taking) Hold();
            else if (NotNow()) Go();
            else if (Now == Mood.Down) Lie();
            else if (Now == Mood.Coming) Come();
            else
            {
                Slow();
                Stand();
            }
        }

        /// <summary>She has got away, or is among people, or somebody talks to her. It is not there any more when she looks again.</summary>
        bool NotNow() => unseen > NobodyLooks && (spots.Safe() || director != null && director.Busy || Vector3.Distance(transform.position, prey.position) > TooFar);

        // ---- it calls ----

        bool once;

        /// <summary>It comes soon, whatever else is about, and only this time.</summary>
        public void ComesNow()
        {
            if (Now != Mood.Away) return;
            Called = once = true;
            untilNext = SoonCalled;
        }

        void Appear()
        {
            bool found = false;
            Vector3 there = default;
            for (int i = 0; i < 3 && !found; i++) found = spots.Find(0f, 360f, Nearest, Furthest, false, at => !spots.InTheOpen(at), out there);
            if (!found && !spots.Find(Behind, 360f - Behind, InTheDark, Furthest, false, _ => true, out there)) return;

            Wears = Before ? dice.Next(Mathf.Clamp(Knows, 1, guises.Length)) : 0;
            IReadOnlyList<SoundCue> said = Hers?.Invoke();
            Borrowed = Before && said != null && said.Count > 0 && dice.NextDouble() < WithHers ? said[dice.Next(said.Count)] : null;
            if (voice != null) voice.Taken = Borrowed;
            if (Borrowed != null) Borrowed.carry = Mathf.Max(Borrowed.carry, Carries * 0.6f); // it has made it louder than she was

            transform.SetPositionAndRotation(there, Quaternion.LookRotation(Footpath.Flat(there - prey.position)));
            way.Forget();
            calls = 0;
            most = Before ? Asked : 1;
            life = Takes * (1f - lost); // one of the ten comes back as she has left it
            if (!Hunted) life = Takes;
            Speed = unseen = sated = 0f;
            leaves = false;
            Hunters.Wakes(this);
            Call();
        }

        void Call()
        {
            calls++;
            Now = Mood.Calling;
            float lasts = Borrowed != null ? Say(Borrowed, 0, Mine, HerWords) : Say(guises[Wears].call, calls - 1, guises[Wears].who, Asks);
            listensFrom = lasts + StopsIn;
            left = lasts + Waits;
        }

        float Say(SoundCue cue, int take, string who, string words)
        {
            take %= Mathf.Max(1, cue.clips.Length);
            AudioClip clip = cue.clips.Length > 0 ? cue.clips[take] : null;
            float lasts = clip != null ? clip.length : 1.5f;
            var sound = new WorldSound(cue, take, transform.position + Vector3.up * 1.5f, Carries, echo: true);
            Says?.Invoke(cue, take);
            if (sound.LoudnessAt(prey.position) > 0f) Speaks?.Invoke(who, words, lasts + 1.5f);
            WorldSound.Make(sound);
            return lasts;
        }

        /// <summary>It stands there. It listens, or it listens to itself, or it only waits until nobody looks.</summary>
        void Stand()
        {
            if (Now == Mood.Calling)
            {
                if (Footpath.Flat(prey.position - transform.position).magnitude < TooClose) Answered(prey.position, 0.5f);
                else if (left <= 0f && calls < most) Call();
                else if (left <= 0f) SayGoodbye();
                return;
            }
            if (left > 0f) return;
            Now = Mood.Leaving;
            if (unseen > NobodyLooks) Go();
        }

        void SayGoodbye()
        {
            Now = Mood.Leaving;
            leaves = true;
            left = Say(guises[Wears].goes, 0, guises[Wears].who, Goodbye) + StopsIn;
        }

        void Go(float restsFor = 0f)
        {
            Vanish(restsFor > 0f ? restsFor : spots.Between(NextLeast, NextMost));
            Before = true;
            Left?.Invoke();
        }

        void Vanish(float restsFor)
        {
            Now = Mood.Away;
            if (once) Called = once = false;
            Borrowed = null;
            if (voice != null) voice.Taken = null;
            Speed = 0f;
            calls = 0;
            untilNext = restsFor;
            Hunters.Rests(this);
        }

        // ---- it listens ----

        bool IsMine(SoundCue cue) => cue != null && (cue == Borrowed || guises.Any(g => g.call == cue || g.goes == cue));

        void Hear(WorldSound sound)
        {
            if (Now == Mood.Away || Now == Mood.Taking || Now == Mood.Down || sound.Echo || sound.Carry <= 0f) return;
            float loud = 1f - Vector3.Distance(sound.Position, transform.position) / (sound.Carry * WorldSound.Air * Ears);
            if (loud < Least) return;
            if (sound.FromTape && IsMine(sound.Cue))
            {
                if (sound.GoesOn) return;
                AudioClip clip = sound.Take < sound.Cue.clips.Length ? sound.Cue.clips[sound.Take] : null;
                Now = Mood.Still;
                Goal = sound.Position;
                left = (clip != null ? clip.length : 1.5f) + Listens;
                return;
            }
            if (Now == Mood.Still || Now == Mood.Leaving || listensFrom > 0f) return;
            if (!sound.FromTape && Array.IndexOf(deafTo, sound.Cue) >= 0) return;
            Answered(sound.Position, loud);
        }

        void Answered(Vector3 from, float loud)
        {
            if (Now != Mood.Coming) coming = 0f;
            Now = Mood.Coming;
            Goal = from;
            wants = Mathf.Lerp(Slowest, Fastest, loud);
        }

        // ---- it comes ----

        void Come()
        {
            coming += dt;
            if (way.There(transform.position, Goal, Arrived) || coming > GivesUp)
            {
                Slow();
                if (Moving) return;
                // Nobody here. Then it asks again.
                Now = Mood.Calling;
                left = Pause;
                listensFrom = 0f;
                calls = Mathf.Max(0, Mathf.Min(calls, most - AskedAgain));
                return;
            }
            Speed = Mathf.MoveTowards(Speed, wants, Quickens * dt);
            Vector3 ahead = Footpath.Flat(way.Next(transform.position, Goal) - transform.position);
            if (ahead.sqrMagnitude > 0.0001f) Face(transform.position - ahead, Turns);
            float facing = ahead.sqrMagnitude < 0.0001f ? 1f : Mathf.Clamp01((Vector3.Dot(-transform.forward, ahead.normalized) - 0.2f) / 0.6f);
            Step(Mathf.Min(Speed * facing * dt, Mathf.Max(ahead.magnitude, 0.01f)));
            if (CanTouchHer()) Grab();
        }

        void Slow()
        {
            if (!Moving) return;
            Speed = Mathf.MoveTowards(Speed, 0f, Halts * dt);
            Step(Speed * dt);
        }

        /// <summary>Backwards. She only ever sees it from behind.</summary>
        void Step(float goes)
        {
            transform.position = way.Keeps(Door.Holds(transform.position, transform.position - transform.forward * goes, dt), ground);
            Haste = Mathf.InverseLerp(WalksAt, RunsAt, Speed);
            Stride = Mathf.Repeat(Stride - goes / Round(Haste), 1f);
        }

        /// <summary>Metres for two steps, measured at the feet of both casts. Between walking and running it is less than half way.</summary>
        static float Round(float haste) => 1.55f + (1.2f + 0.55f * haste) * haste;

        void Face(Vector3 point, float degreesPerSecond)
        {
            Vector3 there = Footpath.Flat(point - transform.position);
            if (there.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(there), degreesPerSecond * dt);
        }

        bool CanTouchHer()
        {
            if (sated > 0f) return false;
            Vector3 there = prey.position - transform.position;
            return Mathf.Abs(there.y) < SameFloor && Footpath.Flat(there).magnitude < ArmsLength && !Door.Between(transform.position, prey.position);
        }

        // ---- it has her ----

        void Grab()
        {
            if (!prey.TryGetComponent(out Struggle hers))
            {
                Have();
                return;
            }
            if (!hers.Seize(this))
            {
                sated = ClosesOnNothing;
                return;
            }
            struggle = hers;
            Now = Mood.Taking;
            Speed = 0f;
            left = HoldsHer;
            if (prey.TryGetComponent(out Wounds wounds) && !wounds.Hurt(1)) Have();
        }

        void Hold()
        {
            Face(prey.position, TurnsRound); // now it shows her
            if (left > 0f) return;
            if (struggle != null) Have();
            else Go(AfterHaving);
        }

        void Have()
        {
            if (struggle != null) struggle.Over();
            struggle = null;
            Now = Mood.Taking;
            Speed = 0f;
            left = TakesFor;
            had++;
            Caught?.Invoke();
        }

        public void ShakenOff()
        {
            struggle = null;
            Throw(Footpath.Flat(transform.position - prey.position).normalized, KickedBack, LiesFor);
        }

        public void LetGo()
        {
            if (struggle != null) struggle.Over();
            struggle = null;
            if (Now != Mood.Away) Go(AfterHaving);
        }

        // ---- it is hit ----

        public bool There => Now != Mood.Away && Now != Mood.Taking;

        public bool Rammed(Blow blow)
        {
            Struck(blow);
            return true;
        }

        public void Struck(Blow blow)
        {
            if (Now == Mood.Away || Now == Mood.Taking) return;
            Vector3 push = Footpath.Flat(blow.Way).normalized;
            bool hollow = Now == Mood.Still || Now == Mood.Leaving && !leaves;
            if (blow.With != Means.Fist)
            {
                life = !Hunted ? hollow ? 0f : life - blow.Power : life - blow.Power * (hollow ? 3f : 1f) / skin;
                lost = 1f - Mathf.Clamp01(life / Takes);
                if (life <= 0f)
                {
                    WorldSound.Make(new WorldSound(breaks, dice.Next(Mathf.Max(1, breaks.clips.Length)), transform.position + Vector3.up, breaks.carry));
                    gone = true;
                    Broke?.Invoke(push);
                    Bounty.Tell(Quarry.Echo, transform.position);
                    Go(spots.Between(WholeLeast, WholeMost));
                    return;
                }
            }
            if (Hunted && blow.With != Means.Fist && (felt += blow.Power / skin) < Falters) return;
            felt = 0f;
            if (!hollow) Throw(push, FallsBack * 0.25f + blow.Push, Mathf.Clamp(0.9f * blow.Power, 0.5f, Longest));
        }

        void Throw(Vector3 to, float metres, float seconds)
        {
            Blows++;
            Pushed = to;
            Now = Mood.Down;
            Speed = Mathf.Sqrt(4f * FallsBack * metres);
            left = Mathf.Max(seconds, Speed / (FallsBack * 2f) + 0.2f);
        }

        void Lie()
        {
            Speed = Mathf.MoveTowards(Speed, 0f, FallsBack * 2f * dt);
            if (Speed > 0f) transform.position = Footpath.OnGround(Door.Holds(transform.position, transform.position + Pushed * (Speed * dt), 0f), ground, true);
            if (left > 0f) return;
            Speed = 0f;
            Now = Mood.Calling;
            left = Pause;
            listensFrom = 0f;
            calls = Mathf.Max(0, Mathf.Min(calls, most - AskedAgain));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Speaks = null;
    }
}
