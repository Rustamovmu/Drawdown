using System;
using UnityEngine;
using UnityEngine.AI;

namespace Drawdown
{
    /// <summary>
    /// Somebody lives in the empty houses. Doors she has shut are open again, a board gives under somebody, and then it stands in a dark room.
    /// It moves only where no light falls on it. In the light it is as still as the wall, and only paper: then a blade tears it.
    /// </summary>
    public class Tenant : MonoBehaviour, IHunter, IHoldsOn, ITakesAHit, IUnmarked, IRammed
    {
        public enum Mood { Away, Near, Here, Taking, Folded }

        const float FirstSign = 5f, FirstSignMost = 10f, BetweenLeast = 7f, BetweenMost = 12f;  // seconds
        const int Signs = 2;
        const float RestsLeast = 90f, RestsMost = 160f, TriesEvery = 0.5f, StaysAlone = 7f;
        const float Nearest = 3.2f, SameFloor = 1.2f, Shoulders = 0.3f, Thin = 0.15f;           // metres
        const float Walks = 1.9f, Quickens = 3.5f, Turns = 420f, Waits = 1.1f;                  // slower than she runs, faster than she walks backwards
        const float Boards = 2.3f;                                                              // metres between two that give
        const float FailsWithin = 9f, FailsLeast = 4f, FailsMost = 8f, DarkLeast = 0.55f, DarkMost = 0.95f;
        const float ArmsLength = 0.9f, HoldsHer = 2.4f, TakesFor = 2.6f, FoldsFor = 2.4f, FallsBack = 1.5f, KickedBack = 1.5f, ClosesOnNothing = 0.5f;
        const float Tears = 1f, Bears = 6f, Dulls = 0.5f;                                       // the power of a blade, what all other blows together have to come to, and how much of a blunt one counts
        const float Knees = 0.45f, Chest = 1.15f, Eyes = 1.62f;
        const float StandsLit = 12f;                                                            // seconds under a lamp that she does not see
        const float GivesUp = 3.5f;                                                             // seconds before a door it has no key to
        const int Tries = 16;

        static readonly string[] Learned = { "IT ONLY MOVES IN THE DARK.", "IN THE LIGHT IT IS ONLY PAPER." };

        [SerializeField] Transform prey, eyes;
        [SerializeField] SoundCue boards;
        [SerializeField] Director director;
        [SerializeField] Crossing crossing;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        static readonly RaycastHit[] between = new RaycastHit[8];

        readonly Footpath way = new Footpath(true);
        System.Random dice = new System.Random();
        Spots spots;
        NavMeshPath path;
        Struggle struggle;
        Home home;
        float dt, left, rests, untilTry, untilFails, unseen, walked, life, sated, held, dazzled;
        int signs;

        public event Action Caught;
        /// <summary>A blade has gone through it, this way.</summary>
        public event Action<Vector3> Torn;
        /// <summary>A bullet has made a hole in it, or a blow has gone through where it is not.</summary>
        public event Action<Vector3, bool> Hit;
        /// <summary>A board gives here: which take of the sound.</summary>
        public event Action<Vector3, int> Creaks;

        public Mood Now { get; private set; } = Mood.Away;
        /// <summary>In the dark nobody sees it, and there a bullet goes through it.</summary>
        public bool Unmarked => !Lit;
        public string[] Lesson => Learned;
        public float HoldsFor => 1.7f;
        public Transform Prey => prey;
        public Vector3 At => transform.position;
        public float Speed { get; private set; }
        /// <summary>Somebody has asked for it: it does not wait until nothing else is about, and gives only one sign.</summary>
        public bool Called { get; set; }
        /// <summary>Metres it has walked since it came.</summary>
        public float Walked { get; private set; }
        /// <summary>Light falls on it.</summary>
        public bool Lit { get; private set; }
        public int Blows { get; private set; }
        public Vector3 Pushed { get; private set; }

        public float Threat
        {
            get
            {
                if (Now == Mood.Away || prey == null) return 0f;
                if (Now == Mood.Near) return 0.25f;
                return Now == Mood.Taking ? 1f : Mathf.Lerp(0.4f, Lit ? 0.7f : 0.95f, Mathf.InverseLerp(12f, 2f, Vector3.Distance(prey.position, transform.position)));
            }
        }

        public void Configure(Transform whom, Transform herEyes, SoundCue itsBoards, Director theDirector, Crossing theCrossing, int seed = 0)
        {
            prey = whom;
            eyes = herEyes;
            boards = itsBoards;
            director = theDirector;
            crossing = theCrossing;
            if (seed != 0) dice = new System.Random(seed);
            Begin();
        }

        void Awake() => Begin();

        void Begin()
        {
            ground &= ~(1 << Townsperson.Layer);
            spots = new Spots(prey, eyes, crossing, ground, dice);
        }

        void OnDestroy() => Hunters.Rests(this);

        /// <summary>The other town has come up around her. There are no houses like this in it.</summary>
        void OnDisable() => LetGo();

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            dt = deltaTime;
            left -= dt;
            rests -= dt;
            sated -= dt;
            switch (Now)
            {
                case Mood.Away:
                    if (rests <= 0f) Wait();
                    return;
                case Mood.Near:
                    Warn();
                    return;
                case Mood.Taking:
                    Lit = false;
                    Hold();
                    return;
            }
            Lit = InTheLight(transform.position);
            unseen = Sees(transform.position) ? 0f : unseen + dt;
            if (Home.Of(prey.position) != home || director != null && director.Busy)
            {
                Speed = 0f;
                if (unseen > StaysAlone || Lit && unseen > 0.5f) Vanish(rests: Between(RestsLeast, RestsMost) * 0.5f);
                return;
            }
            if (Now == Mood.Folded) Fold();
            else
            {
                Spoil();
                if (Lit)
                {
                    Speed = 0f; // in the middle of a step
                    if (unseen > 0.5f) dazzled += dt; // a lamp holds it, and she does not even know
                }
                else Come();
                if ((held > GivesUp || dazzled > StandsLit) && unseen > 0.5f) TryElsewhere();
            }
        }

        // ---- before it comes ----

        void Wait()
        {
            home = Home.Of(prey.position);
            if (home == null || home.Dead || !Called && director != null && !director.LeavesHerAlone) return;
            Now = Mood.Near;
            signs = Called ? Signs - 1 : 0;
            left = Called ? BetweenLeast : Between(FirstSign, FirstSignMost);
        }

        /// <summary>First only something that could be anything.</summary>
        void Warn()
        {
            if (Home.Of(prey.position) != home || director != null && director.Busy)
            {
                Now = Mood.Away;
                return;
            }
            Door shut = Array.Find(home.Doors, d => d != null && d.isActiveAndEnabled && d.Shut && d.SheShut && !d.Locked && !Sees(d.transform.position) && Footpath.Flat(d.transform.position - prey.position).magnitude > 2f);
            if (shut != null && left <= BetweenLeast)
            {
                shut.Use(true);
                signs++;
                left = Mathf.Max(left, BetweenLeast);
                return;
            }
            if (left > 0f) return;
            if (signs < Signs)
            {
                if (!Place(2.5f, false, out Vector3 board)) board = home.Somewhere(dice);
                Creak(board);
                signs++;
                left = Between(BetweenLeast, BetweenMost);
                return;
            }
            if ((untilTry -= dt) > 0f) return;
            untilTry = TriesEvery;
            if (Place(Nearest, true, out Vector3 there)) Appear(there);
        }

        /// <summary>It cannot get to her from there. A house has more than one dark corner.</summary>
        void TryElsewhere()
        {
            Vanish(0f);
            Now = Mood.Near;
            signs = Signs;
            left = BetweenLeast;
        }

        void Appear(Vector3 there)
        {
            transform.SetPositionAndRotation(there, Quaternion.LookRotation(Footpath.Flat(prey.position - there)));
            Now = Mood.Here;
            life = Bears;
            Speed = Walked = walked = unseen = sated = held = dazzled = 0f;
            Lit = false;
            left = Waits;
            untilFails = Between(FailsLeast, FailsMost);
            way.Forget();
            Hunters.Wakes(this);
        }

        /// <summary>Somewhere in the house where it could stand and she does not see it.</summary>
        bool Place(float nearest, bool dark, out Vector3 there)
        {
            for (int i = 0; i < Tries; i++)
            {
                there = home.Somewhere(dice);
                there.y = prey.position.y;
                if (NavMesh.SamplePosition(prey.position, out _, 1.5f, NavMesh.AllAreas))
                {
                    if (!NavMesh.SamplePosition(there, out NavMeshHit its, 0.7f, NavMesh.AllAreas)) continue;
                    if (!Footpath.Leads(its.position, prey.position, 1.5f, path ??= new NavMeshPath(), out there) || !Array.TrueForAll(path.corners, home.Contains)) continue; // it does not leave the house
                }
                there = Footpath.OnGround(there, ground, true);
                if (!home.Contains(there) || Mathf.Abs(there.y - prey.position.y) > SameFloor || Footpath.Flat(there - prey.position).magnitude < nearest || Sees(there)) continue;
                if (dark && (InTheLight(there) || Physics.CheckSphere(there + Vector3.up * 1.1f, Shoulders, ground, QueryTriggerInteraction.Ignore))) continue;
                return true;
            }
            there = default;
            return false;
        }

        bool Sees(Vector3 at) => spots.Sees(at, transform);

        bool InTheLight(Vector3 at) => OnIt(at + Vector3.up * Chest) || OnIt(at + Vector3.up * Eyes) || OnIt(at + Vector3.up * Knees);
        bool OnIt(Vector3 at) => home.LitAt(at) || Torch.Hers != null && Torch.Hers.Falls(at);

        // ---- it is there ----

        /// <summary>Near it her torch cannot be trusted.</summary>
        void Spoil()
        {
            if (Torch.Hers == null || !Torch.Hers.On || Vector3.Distance(transform.position, prey.position) > FailsWithin || (untilFails -= dt) > 0f) return;
            untilFails = Between(FailsLeast, FailsMost);
            Torch.Hers.Fail(Between(DarkLeast, DarkMost));
        }

        void Come()
        {
            if (left > 0f) return;
            if (CanTouchHer())
            {
                Grab();
                return;
            }
            Vector3 ahead = Footpath.Flat(way.Next(transform.position, prey.position) - transform.position);
            if (ahead.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ahead), Turns * dt);
            Speed = Mathf.MoveTowards(Speed, Walks, Quickens * dt);
            Vector3 to = transform.position + ahead.normalized * Mathf.Min(Speed * dt, ahead.magnitude);
            Door shut = Door.Ahead(transform.position, to);
            if (shut != null)
            {
                Speed = 0f;
                if (shut.Locked)
                {
                    held += dt;
                    return;
                }
                shut.Use(true); // it has a key to everything that is not locked
                left = Waits;
                return;
            }
            to = Footpath.OnGround(to, ground, true);
            if (!home.Contains(to) || Walled(to + ahead.normalized * Thin))
            {
                Speed = 0f;
                held += dt;
                return;
            }
            float went = Footpath.Flat(to - transform.position).magnitude;
            held = went < Speed * dt * 0.3f ? held + dt : 0f; // sliding along a wall is not walking
            transform.position = to;
            Walked += went;
            if ((walked += went) < Boards) return;
            walked = 0f;
            Creak(to);
        }

        void Creak(Vector3 at)
        {
            int take = dice.Next(Mathf.Max(1, boards != null ? boards.clips.Length : 1));
            Creaks?.Invoke(at, take);
            if (boards != null) WorldSound.Make(new WorldSound(boards, take, at, boards.carry, echo: true)); // whoever else is about knows it
        }

        bool CanTouchHer()
        {
            if (sated > 0f) return false;
            Vector3 there = prey.position - transform.position;
            return Mathf.Abs(there.y) < SameFloor && Footpath.Flat(there).magnitude < ArmsLength && !Door.Between(transform.position, prey.position) && !Walled(prey.position);
        }

        /// <summary>A wall stands between it and that, or something as high as one. An open door does not: it goes round that.</summary>
        bool Walled(Vector3 there)
        {
            Vector3 from = transform.position + Vector3.up * Chest, way_ = there + Vector3.up * Chest - from;
            int hits = Physics.RaycastNonAlloc(from, way_.normalized, between, way_.magnitude, ground, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
                if (!(between[i].collider is CharacterController) && between[i].collider.GetComponentInParent<Door>() == null) return true;
            return false;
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
            Vector3 there = Footpath.Flat(prey.position - transform.position);
            if (there.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(there), Turns * dt);
            if (left > 0f) return;
            if (struggle != null) Have();
            else Vanish(Between(RestsLeast, RestsMost));
        }

        void Have()
        {
            if (struggle != null) struggle.Over();
            struggle = null;
            Now = Mood.Taking;
            Speed = 0f;
            left = TakesFor;
            Caught?.Invoke();
        }

        public void ShakenOff()
        {
            struggle = null;
            Throw(Footpath.Flat(transform.position - prey.position).normalized, KickedBack, FoldsFor);
        }

        public void LetGo()
        {
            if (struggle != null) struggle.Over();
            struggle = null;
            if (Now != Mood.Away) Vanish(Between(RestsLeast, RestsMost));
        }

        void Vanish(float rests)
        {
            Now = Mood.Away;
            Speed = 0f;
            Lit = false;
            this.rests = rests;
            Hunters.Rests(this);
        }

        // ---- it is hit ----

        public bool There => Now == Mood.Here || Now == Mood.Folded;

        public bool Rammed(Blow blow)
        {
            Vector3 push = Footpath.Flat(blow.Way).normalized;
            Hit?.Invoke(blow.At, true);
            life -= blow.Power;
            if (life <= 0f) Tear(push);
            else Throw(push, FallsBack * 0.4f + blow.Push, 1.2f);
            return true;
        }

        public void Struck(Blow blow)
        {
            if (Now != Mood.Here && Now != Mood.Folded) return;
            Vector3 push = Footpath.Flat(blow.Way).normalized;
            bool paper = InTheLight(transform.position);
            Hit?.Invoke(blow.At, paper);
            if (!paper) return;
            if (blow.With == Means.Edge && blow.Power >= Tears) life = 0f;
            else if (blow.With == Means.Shot) life -= blow.Power;
            else if (blow.With == Means.Blunt) life -= blow.Power * Dulls;
            if (life <= 0f)
            {
                Tear(push);
                return;
            }
            if (blow.With == Means.Blunt || blow.With == Means.Fist) Throw(push, FallsBack * 0.4f + blow.Push, 1.2f);
        }

        void Tear(Vector3 push)
        {
            Torn?.Invoke(push);
            Home was = home;
            Vector3 at = transform.position;
            was.Gone();
            Vanish(Between(RestsLeast, RestsMost));
            Mortals.End(was);
            Bounty.Tell(Quarry.Tenant, at);
        }

        void Throw(Vector3 to, float metres, float seconds)
        {
            Blows++;
            Pushed = to;
            Now = Mood.Folded;
            Speed = Mathf.Sqrt(4f * FallsBack * metres);
            left = Mathf.Max(seconds, Speed / (FallsBack * 2f) + 0.2f);
        }

        void Fold()
        {
            Speed = Mathf.MoveTowards(Speed, 0f, FallsBack * 2f * dt);
            if (Speed > 0f)
            {
                Vector3 to = Footpath.OnGround(Door.Holds(transform.position, transform.position + Pushed * (Speed * dt), 0f), ground, true);
                if (home.Contains(to) && !Walled(to + Pushed * Thin)) transform.position = to;
            }
            if (left > 0f) return;
            Speed = 0f;
            Now = Mood.Here;
        }

        float Between(float least, float most) => Mathf.Lerp(least, most, (float)dice.NextDouble());
    }
}
