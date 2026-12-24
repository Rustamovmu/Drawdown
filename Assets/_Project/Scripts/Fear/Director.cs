using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Drawdown
{
    /// <summary>
    /// Nobody sees it, and it decides when Wren has to be afraid: first quiet, then a sign that something is near, then perhaps something, then rest.
    /// It listens. Whoever is loud has less quiet. It never brings anybody to the same place twice, and sometimes there was nothing.
    /// </summary>
    public class Director : MonoBehaviour
    {
        public enum Mood { Quiet, Unease, Attack, Rest }
        /// <summary>What she notices first. The birds fall silent every time.</summary>
        public enum Sign { Nothing, Steps, Figure }

        const float QuietLeast = 60f, QuietMost = 105f;         // seconds, if she makes no noise worth mentioning
        const float UneasyLeast = 15f, UneasyMost = 25f, RestLeast = 45f, RestMost = 75f;
        const float LoudFrom = 60f, OneNoise = 0.07f, Loudest = 0.5f, Hers = 8f; // metres a sound carries, and how much of the quiet it takes
        const float NothingThere = 0.35f;
        const int MostlyNothing = 2;                            // times in a row
        const float Nearest = 7f, Furthest = 14f, FigureFrom = 26f, FigureTo = 40f;
        const float Apart = 40f, FiguresApart = 30f;            // metres between two places
        const float LooksForAPlace = 8f, TriesEvery = 0.5f, Climbs = 3f;
        const float SeesWithin = 50f, SeesFor = 60f, Behind = 100f; // degrees, metres, degrees
        const float GoesAfter = 13f, LostAt = 38f;              // seconds it stands there unseen, metres she has got away
        const float Holds = 3.5f;                               // seconds until the dark hides what has caught her
        const float HerOwnNoise = 5f, Shoulders = 0.4f;
        const float AmongPeople = 12f, Others = 42f, NotTonight = 1f;
        const float Grows = 0.12f, Fades = 0.14f, Mourns = 16f;

        /// <summary>Those it sends hear further than the others, and walk faster.</summary>
        public const float Ears = 1.8f, Legs = 1.2f;

        /// <summary>Off for tests that are about something else.</summary>
        public static bool Wanted { get; set; } = true;

        [SerializeField] Transform wren, eyes;
        [Tooltip("Those who come up out of the lake after her, one at a time.")]
        [SerializeField] Drowned[] visitors = new Drowned[0];
        [SerializeField] Stalker stalker;
        [SerializeField] Crossing crossing;
        [SerializeField] LayerMask solid = Physics.DefaultRaycastLayers;

        readonly List<Vector3> places = new List<Vector3>(), figures = new List<Vector3>();
        System.Random dice = new System.Random();
        Townsperson[] folk = new Townsperson[0];
        Rider rider;
        Drowned leaving, caughtBy;
        NavMeshPath path;
        float inMood, lasts, untilTry, seenFor, unseenFor, stoodFor, leavesIn, disturbed;
        int nothings;
        bool begun, comes;

        public Mood State { get; private set; }
        public Sign Shows { get; private set; }
        /// <summary>The one that is there now.</summary>
        public Drowned With { get; private set; }
        /// <summary>The story leaves her time to be afraid. While somebody talks to her it does not.</summary>
        public bool Watching { get; set; }
        /// <summary>Somebody has warned her. Until then there are only signs.</summary>
        public bool Bold { get; set; }
        /// <summary>Where something has come up already. Never there again.</summary>
        public IReadOnlyList<Vector3> Places => places;

        public void Configure(Transform prey, Transform herEyes, Drowned[] whoMayCome, Stalker steps, Crossing theCrossing = null, int seed = 0)
        {
            Forget();
            wren = prey;
            eyes = herEyes;
            visitors = whoMayCome;
            stalker = steps;
            crossing = theCrossing;
            if (seed != 0) dice = new System.Random(seed);
            Meet();
        }

        /// <summary>Another evening has had its places, too.</summary>
        public void Remember(IEnumerable<Vector3> before)
        {
            places.Clear();
            places.AddRange(before);
        }

        void Awake()
        {
            WorldSound.Made += Hear;
            Mortals.Died += Mourn;
            Dread.Level = Dread.Mourning = 0f; // the last evening is over
            Turn(Mood.Quiet);
            Meet();
        }

        void Start()
        {
            folk = FindObjectsByType<Townsperson>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (wren != null) rider = wren.GetComponent<Rider>();
        }

        void OnDestroy()
        {
            WorldSound.Made -= Hear;
            Mortals.Died -= Mourn;
            Forget();
        }

        void Meet()
        {
            foreach (Drowned one in visitors) one.Caught += Have;
        }

        void Forget()
        {
            foreach (Drowned one in visitors) if (one != null) one.Caught -= Have;
        }

        void Have() => caughtBy = With;

        /// <summary>Whichever of them it was, and whoever ended it: now it is still for a while.</summary>
        void Mourn(IMortal one)
        {
            Dread.Mourning = 1f;
            With = ReferenceEquals(one, With) ? null : With; // it stays where it lies
            if (With == null && State != Mood.Rest) Turn(Mood.Rest);
        }

        void Hear(WorldSound sound)
        {
            if (sound.Echo || State != Mood.Quiet || !Watching || (sound.Position - wren.position).sqrMagnitude > Hers * Hers) return;
            float loud = sound.Carry / LoudFrom;
            disturbed += Mathf.Min(Loudest, OneNoise * loud * loud);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            Dread.Mourning = Mathf.MoveTowards(Dread.Mourning, 0f, deltaTime / Mourns);
            if (leaving != null && (leavesIn -= deltaTime) <= 0f) Leave();
            if (caughtBy != null) Taken();
            if (Watching || State == Mood.Attack) Think(deltaTime);
            else if (State == Mood.Unease) Turn(Mood.Rest);
            float goal = State == Mood.Attack ? 1f : State == Mood.Unease ? Mathf.Lerp(0.15f, 0.75f, inMood / lasts) : 0f;
            Dread.Level = Mathf.MoveTowards(Dread.Level, goal, (goal > Dread.Level ? Grows : Fades) * deltaTime);
        }

        void Think(float dt)
        {
            bool safe = Safe();
            switch (State)
            {
                case Mood.Quiet:
                    if (safe || Hunters.Nearest(wren.position) < Others) return; // there is enough to be afraid of already
                    disturbed += dt / lasts;
                    if (disturbed >= 1f) Begin();
                    return;
                case Mood.Unease:
                    inMood += dt;
                    if (With != null) Stand(dt);
                    else if (safe) Turn(Mood.Rest);
                    else if (inMood >= lasts) Come(dt);
                    return;
                case Mood.Attack:
                    inMood += dt;
                    Press(dt, safe);
                    return;
                default:
                    inMood += dt;
                    if (inMood >= lasts) Turn(Mood.Quiet);
                    return;
            }
        }

        void Turn(Mood mood)
        {
            State = mood;
            inMood = disturbed = untilTry = 0f;
            lasts = mood == Mood.Quiet ? Between(QuietLeast, QuietMost) : mood == Mood.Unease ? Between(UneasyLeast, UneasyMost) : Between(RestLeast, RestMost);
            if (mood != Mood.Unease && stalker != null) stalker.End();
            if (mood == Mood.Rest || mood == Mood.Quiet) Shows = Sign.Nothing;
        }

        /// <summary>The birds stop. She does not know yet whether it means anything.</summary>
        void Begin()
        {
            Turn(Mood.Unease);
            Drowned next = Next();
            comes = Bold && next != null && begun && (nothings >= MostlyNothing || dice.NextDouble() >= NothingThere);
            Shows = !begun ? Sign.Steps : (Sign)dice.Next(0, Bold && next != null ? 3 : 2);
            begun = true;
            if (Shows == Sign.Figure && !Appear(next)) Shows = Sign.Steps;
            if (Shows == Sign.Steps) stalker.Begin(Between(8f, 10f));
        }

        // ---- somebody stands there ----

        /// <summary>A long way off, where she is looking, and as still as a post.</summary>
        bool Appear(Drowned one)
        {
            if (!Find(-38f, 38f, FigureFrom, FigureTo, figures, FiguresApart, true, out Vector3 there)) return false;
            figures.Add(there);
            Put(one, there);
            return true;
        }

        void Stand(float dt)
        {
            if (ComesForHer) // she has woken it herself
            {
                Attack(With.transform.position);
                return;
            }
            if (Sees(With.transform.position))
            {
                seenFor += dt;
                unseenFor = 0f;
                return;
            }
            unseenFor += dt;
            if (unseenFor < (seenFor > 0.5f ? 0.35f : LooksForAPlace)) return;
            Leave(With);
            Shows = Sign.Steps;
            stalker.Begin(Between(8f, 10f));
        }

        // ---- somebody comes ----

        /// <summary>It moves, and not because some dog barks.</summary>
        bool ComesForHer => With.Moving && Vector3.Distance(With.Goal, wren.position) < HerOwnNoise;

        void Come(float dt)
        {
            if (comes && inMood < lasts + LooksForAPlace)
            {
                if ((untilTry -= dt) > 0f) return;
                untilTry = TriesEvery;
                if (!Bold || Next() is not Drowned one || !FromBehind(out Vector3 there)) return;
                Put(one, there);
                Attack(there);
                return;
            }
            nothings++;
            Turn(Mood.Rest);
        }

        /// <summary>If somebody walks behind her already, that is where it stands.</summary>
        bool FromBehind(out Vector3 there)
        {
            if (stalker.Follows)
            {
                there = stalker.At;
                float away = Vector3.Distance(there, wren.position);
                if (away >= Nearest && away <= Furthest && Good(ref there, places, Apart, false)) return true;
            }
            return Find(Behind, 360f - Behind, Nearest + 1f, Furthest, places, Apart, false, out there);
        }

        void Attack(Vector3 there)
        {
            places.Add(there);
            nothings = 0;
            stoodFor = unseenFor = 0f;
            Turn(Mood.Attack);
        }

        void Press(float dt, bool safe)
        {
            if (With == null)
            {
                Turn(Mood.Rest);
                return;
            }
            stoodFor = ComesForHer || With.Taking || With.Down ? 0f : stoodFor + dt;
            unseenFor = Sees(With.transform.position) ? 0f : unseenFor + dt;
            bool lost = Vector3.Distance(With.transform.position, wren.position) > LostAt;
            bool otherTown = crossing != null && crossing.Here != Town.PellLake;
            if (!otherTown && (With.Taking || unseenFor < 0.4f || !(lost || safe || !Watching || Mathf.Min(stoodFor, unseenFor) > GoesAfter))) return;
            Leave(With);
            Turn(Mood.Rest);
        }

        void Taken()
        {
            leaving = caughtBy;
            leavesIn = Holds;
            caughtBy = With = null;
            Turn(Mood.Rest);
        }

        void Leave(Drowned one)
        {
            With = null;
            leaving = one;
            Leave();
        }

        void Leave()
        {
            if (!leaving.Dead)
            {
                leaving.LetGo();
                leaving.gameObject.SetActive(false);
            }
            leaving = null;
        }

        void Put(Drowned one, Vector3 there)
        {
            With = one;
            seenFor = unseenFor = 0f;
            one.gameObject.SetActive(true);
            one.ComesUp(there, Quaternion.LookRotation(Footpath.Flat(wren.position - there)));
        }

        Drowned Next()
        {
            var left = visitors.Where(v => !v.Dead && v != leaving).ToArray();
            return left.Length == 0 ? null : left[dice.Next(left.Length)];
        }

        // ---- places ----

        bool Find(float from, float to, float nearest, float furthest, List<Vector3> before, float apart, bool inSight, out Vector3 there)
        {
            for (int i = 0; i < 18; i++)
            {
                Vector3 way = Quaternion.Euler(0f, eyes.eulerAngles.y + Between(from, to), 0f) * Vector3.forward;
                there = wren.position + way * Between(nearest, furthest);
                if (Good(ref there, before, apart, inSight)) return true;
            }
            there = default;
            return false;
        }

        /// <summary>One can stand there and walk from there, under the open sky, nobody is about, and it has not been there before.</summary>
        bool Good(ref Vector3 there, List<Vector3> before, float apart, bool inSight)
        {
            Vector3 at = there;
            if (NavMesh.SamplePosition(wren.position, out NavMeshHit hers, 3f, NavMesh.AllAreas))
            {
                if (!NavMesh.SamplePosition(at, out NavMeshHit its, 3f, NavMesh.AllAreas)) return false;
                at = its.position;
                path ??= new NavMeshPath();
                if (!NavMesh.CalculatePath(at, hers.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            }
            else if (!inSight && !WayIsClear(at)) return false;
            if (!Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out RaycastHit floor, 4f, solid, QueryTriggerInteraction.Ignore)) return false;
            at.y = floor.point.y;
            if (Mathf.Abs(at.y - wren.position.y) > (inSight ? 2f * Climbs : Climbs)) return false;
            if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.up, 6f, solid, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.CheckSphere(at + Vector3.up * 1.1f, 0.45f, solid, QueryTriggerInteraction.Ignore)) return false;
            if (before.Any(b => Vector3.Distance(b, at) < apart) || places.Any(b => Vector3.Distance(b, at) < Apart)) return false;
            if (AnybodyWithin(at, AmongPeople)) return false;
            there = at;
            return Sees(at) == inSight;
        }

        /// <summary>Out of town nobody has drawn a map. Then no tree may stand between them.</summary>
        bool WayIsClear(Vector3 from)
        {
            Vector3 begins = from + Vector3.up * 1.1f, way = wren.position + Vector3.up * 1.1f - begins;
            return !Physics.SphereCast(begins, Shoulders, way, out _, way.magnitude - 1f, solid, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Whether it would be in the picture, and nothing stands before it.</summary>
        bool Sees(Vector3 there)
        {
            Vector3 head = wren.position + Vector3.up * 1.55f, way = there + Vector3.up * 1.3f - head;
            if (way.magnitude > SeesFor || Vector3.Angle(Footpath.Flat(eyes.forward), Footpath.Flat(way)) > SeesWithin) return false;
            head += way.normalized * Mathf.Min(0.6f, way.magnitude * 0.5f); // out of herself
            return !Physics.Linecast(head, there + Vector3.up * 1.3f, out RaycastHit hit, solid, QueryTriggerInteraction.Ignore)
                || hit.collider.transform.IsChildOf(wren) || (With != null && hit.collider.transform.IsChildOf(With.transform));
        }

        /// <summary>In the other town, in a car, or with people about her.</summary>
        bool Safe() => (crossing != null && (crossing.Underway || crossing.Here != Town.PellLake)) || (rider != null && rider.Riding != null) || AnybodyWithin(wren.position, AmongPeople);

        bool AnybodyWithin(Vector3 at, float metres)
        {
            foreach (Townsperson one in folk)
                if (one != null && one.isActiveAndEnabled && (one.transform.position - at).sqrMagnitude < metres * metres) return true;
            return false;
        }

        float Between(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());
    }
}
