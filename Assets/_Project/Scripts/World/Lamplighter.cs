using System;
using UnityEngine;
using UnityEngine.AI;
using UnityHFSM;

namespace Drawdown
{
    /// <summary>
    /// The Lamplighter's mind. It is blind: it goes to where a sound was made, never to where Wren is,
    /// and it cannot tell a sound from a recording of one. Only touching her tells it that she is there.
    /// </summary>
    public class Lamplighter : MonoBehaviour, ITakesAHit
    {
        public enum Mood { Patrolling, Listening, Investigating, Hunting, Searching, Taking, Reeling }

        const float PatrolSpeed = 1f, LookSpeed = 1.5f, HuntSpeed = 3.7f;   // she walks at 1.7 and runs at 5
        const float Quietest = 0.04f, Alarming = 0.4f;                      // loudness, 0 to 1
        const float Forgets = 0.09f;                                        // loudness it stops caring about each second
        const float StandsAtLamp = 3f, ListensFor = 1.5f, SearchesFor = 6f, TakesFor = 2.6f, Sated = 4f;
        const float Arrived = 0.9f, SameSpot = 1.7f;
        const float ArmsLength = 1.35f, Touch = 0.8f, SameFloor = 2f;
        const float Stuck = 1.5f;
        const float MapReach = 40f;
        const float LongestReel = 6f, OneBlow = 0.15f;                      // seconds; pellets closer together than this are one blow
        const float LearnsBy = 0.68f, LeastEffect = 0.22f, ForgetsBlows = 0.012f;

        [SerializeField] Transform prey;
        [SerializeField] SoundCue ownStep;
        [SerializeField] Vector3[] rounds = new Vector3[0];
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        StateMachine<Mood> mind;
        NavMeshPath path;
        Vector3[] corners = new Vector3[0];
        Vector3 pathGoal;
        int corner, nextLamp;
        float dt, inMood, atLamp, attention, stillFor, sated, pace;
        float reels, sinceBlow = 99f, effect = 1f, share;
        Vector3 pushed;

        /// <summary>Raised the moment it lays its hands on her.</summary>
        public event Action Caught;

        public Mood State => mind == null ? Mood.Patrolling : mind.ActiveStateName;

        /// <summary>Where it believes the last sound worth following came from.</summary>
        public Vector3 Goal { get; private set; }
        public float Speed { get; private set; }

        /// <summary>0 when she is far away, 1 when it could touch her. Its lamp burns by this.</summary>
        public float Nearness
        {
            get
            {
                if (prey == null) return 0f;
                float near = 1f - Mathf.Clamp01((Flat(prey.position - transform.position).magnitude - 2f) / 24f);
                return near * near;
            }
        }

        public void Configure(Transform preyTransform, SoundCue itsOwnStep, Vector3[] lamps)
        {
            prey = preyTransform;
            ownStep = itsOwnStep;
            rounds = lamps;
        }

        /// <summary>Puts it by another lamp, with other rounds to walk. If it is holding her it finishes that first.</summary>
        public void BeginRounds(Vector3[] lamps, int start)
        {
            rounds = lamps;
            Vector3 next = lamps[(start + 1) % lamps.Length];
            transform.position = lamps[start];
            if (Flat(next - lamps[start]) != Vector3.zero) transform.rotation = Quaternion.LookRotation(Flat(next - lamps[start]));
            nextLamp = start;
            corners = new Vector3[0];
            pace = atLamp = attention = 0f;
            if (State != Mood.Taking) Turn(Mood.Patrolling);
        }

        void Awake()
        {
            path = new NavMeshPath();
            mind = new StateMachine<Mood>();
            mind.AddState(Mood.Patrolling, onEnter: _ => { Begin(); attention = 0f; }, onLogic: _ => Patrol());
            mind.AddState(Mood.Listening, onEnter: _ => Begin(), onLogic: _ => { Slow(); Face(Goal, 70f); });
            mind.AddState(Mood.Investigating, onEnter: _ => Begin(), onLogic: _ => Go(Goal, LookSpeed, 120f));
            mind.AddState(Mood.Hunting, onEnter: _ => Begin(), onLogic: _ => Go(Goal, HuntSpeed, 230f));
            mind.AddState(Mood.Searching, onEnter: _ => Begin(), onLogic: _ => Slow());
            mind.AddState(Mood.Taking, onEnter: _ => { Begin(); Caught?.Invoke(); }, onLogic: _ => Reach(),
                onExit: _ => sated = Sated);
            mind.AddState(Mood.Reeling, onEnter: _ => Begin(), onLogic: _ => Reel());

            mind.AddTransition(Mood.Reeling, Mood.Hunting, _ => inMood > reels);
            mind.AddTransition(Mood.Listening, Mood.Investigating, _ => inMood > ListensFor);
            mind.AddTransition(Mood.Investigating, Mood.Searching, _ => AtGoal || stillFor > Stuck);
            mind.AddTransition(Mood.Hunting, Mood.Searching, _ => AtGoal || stillFor > Stuck);
            mind.AddTransition(Mood.Searching, Mood.Patrolling, _ => inMood > SearchesFor);
            mind.AddTransition(Mood.Taking, Mood.Patrolling, _ => inMood > TakesFor);
            mind.SetStartState(Mood.Patrolling);
            mind.Init();
            WorldSound.Made += Hear;
        }

        void OnDestroy() => WorldSound.Made -= Hear;

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            dt = deltaTime;
            inMood += dt;
            sated -= dt;
            sinceBlow += dt;
            effect = Mathf.Min(1f, effect + ForgetsBlows * dt);
            attention = Mathf.Max(0f, attention - Forgets * dt);

            Vector3 before = transform.position;
            mind.OnLogic();
            Speed = Flat(transform.position - before).magnitude / dt;
            stillFor = Speed < 0.15f ? stillFor + dt : 0f;
            if (CanTouchHer()) mind.RequestStateChange(Mood.Taking);
        }

        void Begin()
        {
            inMood = 0f;
            stillFor = 0f;
        }

        bool CanTouchHer()
        {
            if (prey == null || State == Mood.Taking || State == Mood.Reeling || sated > 0f) return false;
            Vector3 way = prey.position - transform.position;
            return Mathf.Abs(way.y) < SameFloor && Flat(way).magnitude < (State == Mood.Hunting ? ArmsLength : Touch);
        }

        /// <summary>Holds her at the length of its arms.</summary>
        void Reach()
        {
            Vector3 way = Flat(prey.position - transform.position);
            if (inMood > 0.9f || way.sqrMagnitude < 0.0001f) return;
            Face(prey.position, 260f);
            pace = 0f;
            float apart = Mathf.MoveTowards(way.magnitude, ArmsLength, 1.6f * dt) - way.magnitude;
            Step(-way.normalized * apart);
        }

        // ---- blows ----

        /// <summary>How often it has been hit. A cloud of pellets is one blow.</summary>
        public int Blows { get; private set; }
        /// <summary>Which way the last blow pushed it.</summary>
        public Vector3 Pushed => pushed;

        /// <summary>It cannot be killed. It can be stopped for a moment, and each time for a shorter one.</summary>
        public void Struck(Blow blow)
        {
            if (State == Mood.Taking) return;
            if (sinceBlow > OneBlow)
            {
                Blows++;
                share = effect;
                effect = Mathf.Max(LeastEffect, effect * LearnsBy);
                reels = State == Mood.Reeling ? inMood : 0f;
                if (State != Mood.Hunting && State != Mood.Reeling) Goal = transform.position - Flat(blow.Way).normalized * 6f; // it can tell where that came from
            }
            sinceBlow = 0f;
            reels = Mathf.Min(reels + blow.Power * share, (State == Mood.Reeling ? inMood : 0f) + LongestReel);
            pushed = Flat(blow.Way).normalized;
            Turn(Mood.Reeling);
        }

        void Reel()
        {
            pace = 0f;
            float falls = Mathf.Max(0f, 0.5f - inMood) * 1.6f;
            if (falls > 0f) Step(pushed * (falls * dt));
        }

        // ---- ears ----

        void Hear(WorldSound sound)
        {
            if (State == Mood.Taking || sated > 0f || sound.Echo) return;
            if (sound.Cue == ownStep && !sound.FromTape) return;
            float loudness = sound.LoudnessAt(transform.position);
            if (loudness < Quietest) return;

            if (State == Mood.Searching && Flat(sound.Position - transform.position).magnitude < SameSpot)
            {
                inMood = 0f; // whatever it is, it is right here: stay and feel about for it
                return;
            }
            if (loudness < attention * 0.85f) return; // it is following something louder

            attention = loudness;
            Goal = sound.Position;
            if (State == Mood.Reeling) return; // it goes there as soon as it can stand
            if (loudness >= Alarming || State == Mood.Hunting) Turn(Mood.Hunting);
            else if (State == Mood.Patrolling) Turn(Mood.Listening);
            else if (State == Mood.Searching) Turn(Mood.Investigating);
        }

        void Turn(Mood mood)
        {
            stillFor = 0f;
            if (State != mood) mind.RequestStateChange(mood);
        }

        // ---- legs ----

        bool AtGoal => Flat(Goal - transform.position).magnitude < Arrived || (corners.Length > 0 && Same(pathGoal, Goal)
                           && Flat(corners[corners.Length - 1] - transform.position).magnitude < Arrived);

        void Patrol()
        {
            if (rounds.Length == 0) return;
            Vector3 lamp = rounds[nextLamp];
            if (Flat(lamp - transform.position).magnitude < Arrived || stillFor > Stuck + StandsAtLamp)
            {
                Slow();
                atLamp += dt;
                if (atLamp < StandsAtLamp) return;
                atLamp = 0f;
                stillFor = 0f;
                nextLamp = (nextLamp + 1) % rounds.Length;
                return;
            }
            Go(lamp, PatrolSpeed, 75f);
        }

        void Slow()
        {
            pace = Mathf.MoveTowards(pace, 0f, 5f * dt);
            if (pace > 0.01f) Step(transform.forward * (pace * dt));
        }

        /// <summary>Turns before it walks, the way something that tall has to.</summary>
        void Go(Vector3 goal, float speed, float turning)
        {
            Vector3 way = Flat(NextCorner(goal) - transform.position);
            if (way.sqrMagnitude < 0.0001f) { Slow(); return; }
            Face(transform.position + way, turning);
            float facing = Mathf.Clamp01((Vector3.Dot(transform.forward, way.normalized) - 0.3f) / 0.6f);
            pace = Mathf.MoveTowards(pace, speed * facing, 4f * dt);
            Step(transform.forward * Mathf.Min(pace * dt, way.magnitude));
        }

        void Face(Vector3 point, float degreesPerSecond)
        {
            Vector3 way = Flat(point - transform.position);
            if (way.sqrMagnitude < 0.0001f) return;
            if (Vector3.Angle(transform.forward, way) > 25f) stillFor = 0f; // turning round is not being stuck
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), degreesPerSecond * dt);
        }

        Vector3 NextCorner(Vector3 goal)
        {
            if (!Same(goal, pathGoal) || corners.Length == 0)
            {
                pathGoal = goal;
                corner = 1;
                path.ClearCorners();
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit from, 3f, NavMesh.AllAreas)
                    && NavMesh.SamplePosition(goal, out NavMeshHit to, MapReach, NavMesh.AllAreas))
                    NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
                corners = path.corners;
            }
            if (corners.Length < 2) return goal; // no map here: straight there
            while (corner < corners.Length - 1 && Flat(corners[corner] - transform.position).magnitude < 0.4f) corner++;
            return corners[Mathf.Min(corner, corners.Length - 1)];
        }

        void Step(Vector3 move)
        {
            Vector3 to = transform.position + move;
            if (NavMesh.SamplePosition(to, out NavMeshHit onMap, 1.5f, NavMesh.AllAreas)) to = onMap.position;
            if (Physics.Raycast(to + Vector3.up * 0.8f, Vector3.down, out RaycastHit floor, 2f, ground, QueryTriggerInteraction.Ignore)) to.y = floor.point.y;
            transform.position = to;
        }

        static bool Same(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 0.09f;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
