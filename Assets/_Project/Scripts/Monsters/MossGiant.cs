using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>
    /// The hill behind Holt's cabin. It sleeps, and small sounds do not trouble it, but noise adds up. When it has had enough it gets up,
    /// walks along the one way that is wide enough for it, strikes where it heard something, listens, and goes back to bed.
    /// When it has struck, its fists are stuck for a moment and its back stands open. Three good hits there, and it is a hill for ever.
    /// </summary>
    public class MossGiant : MonoBehaviour, ITakesAHit, IHunter, IMortal, IUnmarked, IRammed, IHunted
    {
        public enum Mood { Sleeping, Stirring, Rising, Walking, Smashing, Listening, GoingHome, LyingDown, Open, Dying, Dead }

        const float StirsAt = 0.35f, HasHadEnough = 1f, Forgets = 0.045f, Adds = 0.16f, AtLeastStirs = 0.8f;
        const float Reference = 40f;                            // metres: the carry of an engine
        const float RisesFor = 5f, LiesDownFor = 5f, SmashesFor = 2.2f, Lands = 0.97f, ListensFor = 5f; // seconds, as long as the recorded moves
        const float Stuck = 1.25f, OpenFor = 4.4f, PullsOut = 1f, DiesFor = 5f;
        const float GoodHit = 1.5f, FromBehind = 0.2f;
        public const int Bears = 3;
        const float WalkSpeed = 2.6f, Hurries = 1.3f, Quickens = 1.6f, Turns = 46f;
        const float StrideLength = 5.46f, LeftLands = 0.222f, RightLands = 0.714f; // PACE in monsters.py
        const float Reaches = 3.6f, FistsWide = 3.4f, FromItsWay = 7.4f, FootWide = 1.5f, FootAside = 1.2f;
        const float Ahead = 3.5f, StepCarry = 70f, SmashCarry = 120f;
        const float HearsWalking = 0.08f, Heavy = 5200f;

        static readonly string[] Learned = { "THAT WAS NEVER", "A HILL." };

        [SerializeField] Transform prey;
        [SerializeField] SoundCue ownStep;
        [Tooltip("From its bed to the road: the trees leave it no other way.")]
        [SerializeField] Vector3[] way = new Vector3[0];
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;
        [Tooltip("What makes it solid while it is a hill.")]
        [SerializeField] GameObject hill;

        readonly Collider[] touched = new Collider[24];
        Rider rider;
        Quaternion bed = Quaternion.identity;
        const float GetsThrough = 0.35f, Hastens = 1.5f;        // when it is one of the ten
        float dt, inMood, disturbed, attention, speed, felt, skin = 1f;
        bool landed;

        public event Action Caught;
        /// <summary>A foot has come down here.</summary>
        public event Action<Vector3> FootFell;
        /// <summary>Its fists have come down here.</summary>
        public event Action<Vector3> Smashed;
        public string[] Lesson => Learned;
        public float HoldsFor => 0.1f;

        public float Threat
        {
            get
            {
                if (prey == null || State == Mood.Sleeping || Dead) return 0f;
                float near = Mathf.InverseLerp(95f, 55f, Vector3.Distance(prey.position, transform.position));
                return near * (State == Mood.Stirring || State == Mood.LyingDown ? 0.45f : 1f);
            }
        }

        public bool Hunted => skin > 1f;
        public bool Fallen => Dead;
        public float Life => Dead ? 0f : Mathf.Clamp01(1f - (Hurts + felt / GoodHit) / Bears);
        public void Harden(float times) => skin = times;

        public bool Dead => State >= Mood.Dying;
        public bool Unmarked => Dead;
        /// <summary>How many good hits it has had.</summary>
        public int Hurts { get; private set; }
        public event Action<MossGiant> Died;
        /// <summary>It has felt that one.</summary>
        public event Action<Vector3> Wounded;
        public Mood State { get; private set; }
        public Vector3 Goal { get; private set; }
        public float Speed => speed;
        public float Stride { get; private set; }
        /// <summary>0 to 1 through getting up, lying down or striking.</summary>
        public float Progress { get; private set; }
        /// <summary>0 when it sleeps deeply, 1 when it has had enough.</summary>
        public float Disturbed => Mathf.Clamp01(disturbed);
        public Transform Prey => prey;

        public void Configure(Transform preyTransform, SoundCue itsOwnStep, Vector3[] fromBedToRoad, GameObject solid = null)
        {
            prey = preyTransform;
            ownStep = itsOwnStep;
            way = fromBedToRoad;
            hill = solid;
            bed = transform.rotation;
        }

        /// <summary>Another bed, and another way from it.</summary>
        public void Lies(Vector3[] fromBedToRoad)
        {
            way = fromBedToRoad;
            bed = Quaternion.LookRotation(Footpath.Flat(way[1] - way[0]));
            transform.SetPositionAndRotation(way[0], bed);
        }

        /// <summary>It has had enough at once.</summary>
        public void Rouse()
        {
            if (State <= Mood.Stirring) Turn(Mood.Rising);
        }

        void Awake()
        {
            ground &= ~(1 << Townsperson.Layer);
            bed = transform.rotation;
            WorldSound.Made += Hear;
        }

        void Start()
        {
            if (prey != null) rider = prey.GetComponent<Rider>();
        }

        void OnEnable() => Hunters.Wakes(this);
        void OnDisable() => Hunters.Rests(this);
        void OnDestroy() => WorldSound.Made -= Hear;

        void Turn(Mood mood)
        {
            State = mood;
            inMood = 0f;
            landed = false;
            if (mood == Mood.Rising || mood == Mood.LyingDown || mood == Mood.Smashing || mood == Mood.Dying) Progress = 0f;
            if (mood == Mood.Open && !Hunted) felt = 0f;
            if (mood == Mood.Sleeping) disturbed = attention = 0f;
            if (hill != null) hill.SetActive(mood <= Mood.Stirring || mood == Mood.Dead);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || way.Length < 2) return;
            dt = deltaTime;
            inMood += dt;
            attention = Mathf.Max(0f, attention - 0.08f * dt);
            if (State != Mood.Walking && State != Mood.GoingHome) speed = Mathf.MoveTowards(speed, 0f, 3f * dt);
            switch (State)
            {
                case Mood.Sleeping:
                    disturbed = Mathf.Max(0f, disturbed - Forgets * dt);
                    if (disturbed >= StirsAt) Turn(Mood.Stirring);
                    break;
                case Mood.Stirring:
                    disturbed = Mathf.Max(0f, disturbed - Forgets * dt);
                    if (disturbed >= HasHadEnough && inMood > AtLeastStirs) Turn(Mood.Rising);
                    else if (disturbed < StirsAt * 0.6f) Turn(Mood.Sleeping);
                    break;
                case Mood.Rising:
                    Progress = Mathf.Clamp01(inMood / RisesFor);
                    if (inMood >= RisesFor) Turn(Mood.Walking);
                    break;
                case Mood.Walking: GoToTheSound(); break;
                case Mood.Smashing: Smash(); break;
                case Mood.Open:
                    Progress = Mathf.Lerp(Stuck / SmashesFor, 1f, (inMood - OpenFor) / PullsOut);
                    if (inMood < OpenFor + PullsOut) break;
                    attention = 0f;
                    Turn(Hunted ? Mood.Walking : Mood.Listening);
                    break;
                case Mood.Dying:
                    Progress = Mathf.Clamp01(inMood / DiesFor);
                    if (inMood >= DiesFor) Turn(Mood.Dead);
                    break;
                case Mood.Listening:
                    if (inMood > ListensFor) Turn(Mood.GoingHome);
                    break;
                case Mood.GoingHome: GoHome(); break;
                case Mood.LyingDown:
                    Progress = Mathf.Clamp01(inMood / LiesDownFor);
                    transform.SetPositionAndRotation(Vector3.MoveTowards(transform.position, way[0], 0.4f * dt), Quaternion.RotateTowards(transform.rotation, bed, 5f * dt));
                    if (inMood >= LiesDownFor) Turn(Mood.Sleeping);
                    break;
            }
        }

        // ---- ears ----

        void Hear(WorldSound sound)
        {
            if (Dead || sound.Echo || !sound.FromTape && sound.Cue == ownStep) return;
            float loud = sound.LoudnessAt(transform.position + Vector3.up * 1.5f);
            if (loud <= 0f) return;
            if (State <= Mood.Stirring) disturbed += loud * Adds * (sound.Carry / Reference) * (sound.Carry / Reference);
            else if (loud < HearsWalking) return;
            if (loud < attention * 0.85f) return;
            attention = loud;
            Goal = sound.Position;
            if (State == Mood.Listening || State == Mood.GoingHome) Turn(Mood.Walking);
        }

        public bool There => !Dead && State > Mood.Rising;

        public bool Rammed(Blow blow)
        {
            if (blow.Power < GoodHit || Hunted)
            {
                Struck(blow);
                return false;
            }
            Hurts++;
            Wounded?.Invoke(blow.At);
            if (Hurts >= Bears) End();
            else
            {
                attention = 1f;
                Goal = blow.At;
                Turn(Mood.Walking);
            }
            return false;
        }

        /// <summary>It is stone and earth. It only feels where that came from, unless its back is open.</summary>
        public void Struck(Blow blow)
        {
            if (Dead) return;
            if (Hunted)
            {
                if (blow.With == Means.Fist || State <= Mood.Rising) return;
                bool soft = State == Mood.Open && Vector3.Dot(Footpath.Flat(blow.Way).normalized, transform.forward) >= FromBehind;
                felt += blow.Power * (soft ? 1f : GetsThrough) / skin;
                if (felt < GoodHit) return;
                felt -= GoodHit;
                Hurts++;
                Wounded?.Invoke(blow.At);
                if (Hurts >= Bears) End();
                return;
            }
            if (State == Mood.Open)
            {
                if (blow.With == Means.Fist || Vector3.Dot(Footpath.Flat(blow.Way).normalized, transform.forward) < FromBehind) return;
                felt += blow.Power;
                if (felt < GoodHit) return;
                Hurts++;
                Wounded?.Invoke(blow.At);
                if (Hurts >= Bears)
                {
                    End();
                    return;
                }
                Turn(Mood.Walking); // round to whoever did that
            }
            attention = 1f;
            Goal = blow.At - Footpath.Flat(blow.Way).normalized * (blow.With == Means.Shot ? 22f : 1f);
            if (State <= Mood.Stirring) disturbed = Mathf.Max(disturbed, HasHadEnough + 0.2f);
            if (State == Mood.Listening || State == Mood.GoingHome) Turn(Mood.Walking);
        }

        void End()
        {
            Turn(Mood.Dying);
            speed = 0f;
            Hunters.Rests(this);
            Died?.Invoke(this);
            Mortals.End(this);
            Bounty.Tell(Quarry.Giant, transform.position);
        }

        /// <summary>It lies where it always lay, and will not get up again.</summary>
        public void Gone()
        {
            Hurts = Bears;
            Hunters.Rests(this);
            Turn(Mood.Dead);
        }

        // ---- legs ----

        void GoToTheSound()
        {
            if (Hunted)
            {
                After();
                return;
            }
            float along = Nearest(transform.position, out _), there = Nearest(Goal, out Vector3 closest);
            Vector3 left = Footpath.Flat(Goal - transform.position);
            bool inReach = left.magnitude < Reaches + 0.4f;
            if (!inReach && Mathf.Abs(there - along) > 1.3f)
            {
                Walk(At(along + Mathf.Sign(there - along) * Mathf.Min(Ahead, Mathf.Abs(there - along) + 0.6f)), WalkSpeed * Mathf.Lerp(1f, Hurries, attention));
                return;
            }
            speed = Mathf.MoveTowards(speed, 0f, 3f * dt);
            if (Footpath.Flat(Goal - closest).magnitude > FromItsWay) Turn(Mood.Listening); // the trees are too thick for it there
            else if (Face(Goal, Turns)) Turn(Mood.Smashing);
        }

        /// <summary>One of the ten goes wherever she goes. Only what people have built is in its way.</summary>
        void After()
        {
            Goal = prey.position;
            Vector3 left = Footpath.Flat(Goal - transform.position);
            if (left.magnitude < Reaches + 0.4f)
            {
                speed = Mathf.MoveTowards(speed, 0f, 3f * dt);
                if (Face(Goal, Turns * Hastens)) Turn(Mood.Smashing);
                return;
            }
            Vector3 to = left.normalized;
            foreach (float aside in Aside)
            {
                Vector3 one = Quaternion.Euler(0f, aside, 0f) * to;
                if (Built(one)) continue;
                to = one;
                break;
            }
            Walk(transform.position + to * Mathf.Min(left.magnitude, 6f), WalkSpeed * Hastens);
        }

        static readonly float[] Aside = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f };
        static readonly RaycastHit[] ahead = new RaycastHit[12];

        /// <summary>A house or a wall. Trees, cars and fences do not stop it.</summary>
        bool Built(Vector3 way)
        {
            int count = Physics.SphereCastNonAlloc(transform.position + Vector3.up * 2.6f, 1.1f, way, ahead, 4.5f, ground, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider one = ahead[i].collider;
                if (one.attachedRigidbody != null || one.transform.IsChildOf(transform) || one.CompareTag("Player") || Forest.Here != null && Forest.Here.IsTrunk(one) || ahead[i].normal.y > 0.7f) continue;
                return true;
            }
            return false;
        }

        void GoHome()
        {
            float along = Nearest(transform.position, out _);
            Vector3 left = Footpath.Flat(way[0] - transform.position);
            if (left.magnitude > 0.5f && inMood < 120f)
            {
                Walk(along > Ahead ? At(along - Ahead) : way[0], WalkSpeed);
                return;
            }
            speed = Mathf.MoveTowards(speed, 0f, 3f * dt);
            if (Face(transform.position + bed * Vector3.forward * 10f, Turns)) Turn(Mood.LyingDown);
        }

        void Walk(Vector3 to, float fastest)
        {
            Vector3 there = Footpath.Flat(to - transform.position);
            Face(to, Turns);
            float facing = Mathf.Clamp01((Vector3.Dot(transform.forward, there.normalized) - 0.1f) / 0.7f);
            speed = Mathf.MoveTowards(speed, fastest * Mathf.Clamp01(there.magnitude * 0.8f) * facing, Quickens * dt);
            // Where there is only just room it does not swing out: it steps sideways while it turns.
            Vector3 on = Vector3.Slerp(transform.forward, there.normalized, 0.5f) * (speed * dt);
            Vector3 at = transform.position + on;
            if (Physics.Raycast(at + Vector3.up * 6f, Vector3.down, out RaycastHit floor, 14f, ground, QueryTriggerInteraction.Ignore) && floor.rigidbody == null)
                at.y = Mathf.MoveTowards(transform.position.y, floor.point.y, 2.5f * dt);
            transform.position = at;

            float before = Stride;
            Stride = Mathf.Repeat(Stride + speed * dt / StrideLength, 1f);
            if (Passed(before, LeftLands)) Tread(-1f);
            if (Passed(before, RightLands)) Tread(1f);
        }

        bool Passed(float before, float mark) => before < mark && (Stride >= mark || Stride < before);

        void Tread(float side)
        {
            Vector3 foot = transform.position + transform.right * (side * FootAside) + transform.forward * 1.1f;
            int take = ownStep != null && ownStep.clips.Length > 0 ? Random.Range(0, ownStep.clips.Length) : 0;
            WorldSound.Make(new WorldSound(ownStep, take, foot, StepCarry));
            FootFell?.Invoke(foot);
            if (OnFoot && Mathf.Abs(prey.position.y - foot.y) < 2.5f && Footpath.Flat(prey.position - foot).magnitude < FootWide) Caught?.Invoke();
        }

        bool OnFoot => prey != null && (rider == null || rider.Riding == null);

        void Smash()
        {
            Progress = Mathf.Clamp01(inMood / SmashesFor);
            if (!landed && inMood >= Lands)
            {
                landed = true;
                Vector3 at = transform.position + transform.forward * Reaches;
                WorldSound.Make(new WorldSound(ownStep, 0, at, SmashCarry));
                Smashed?.Invoke(at);
                int count = Physics.OverlapSphereNonAlloc(at + Vector3.up, FistsWide, touched, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Rigidbody last = null;
                for (int i = 0; i < count; i++)
                {
                    Rigidbody body = touched[i].attachedRigidbody;
                    if (body == null || body == last || body.isKinematic) continue;
                    last = body;
                    Vector3 off = Footpath.Flat(body.worldCenterOfMass - transform.position).normalized;
                    body.AddForceAtPosition((off + Vector3.up * 0.7f) * Mathf.Min(Heavy, body.mass * 4.5f), at + Vector3.up * 0.6f, ForceMode.Impulse);
                    if (body.TryGetComponent(out Vehicle car)) car.LightsOut(8f);
                }
                if (OnFoot && Mathf.Abs(prey.position.y - at.y) < 3f && Footpath.Flat(prey.position - at).magnitude < FistsWide) Caught?.Invoke();
            }
            if (inMood >= Stuck) Turn(Mood.Open);
        }

        public void LetGo()
        {
            if (State <= Mood.Stirring || Dead) return;
            transform.SetPositionAndRotation(way[0], bed);
            speed = 0f;
            Turn(Mood.Sleeping);
        }

        /// <summary>True as soon as it looks there.</summary>
        bool Face(Vector3 point, float degreesPerSecond)
        {
            Vector3 there = Footpath.Flat(point - transform.position);
            if (there.sqrMagnitude < 0.01f) return true;
            var look = Quaternion.LookRotation(there);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, degreesPerSecond * dt);
            return Quaternion.Angle(transform.rotation, look) < 3f;
        }

        // ---- its way ----

        /// <summary>How many metres along its way the closest point is.</summary>
        float Nearest(Vector3 to, out Vector3 closest)
        {
            float best = float.MaxValue, at = 0f, sum = 0f;
            closest = way[0];
            for (int i = 1; i < way.Length; i++)
            {
                Vector3 a = way[i - 1], along = Footpath.Flat(way[i] - a);
                float length = along.magnitude, t = Mathf.Clamp(Vector3.Dot(Footpath.Flat(to - a), along / length), 0f, length);
                Vector3 point = Vector3.Lerp(a, way[i], t / length);
                float off = Footpath.Flat(to - point).sqrMagnitude;
                if (off < best)
                {
                    best = off;
                    at = sum + t;
                    closest = point;
                }
                sum += length;
            }
            return at;
        }

        Vector3 At(float metres)
        {
            for (int i = 1; i < way.Length; i++)
            {
                float length = Footpath.Flat(way[i] - way[i - 1]).magnitude;
                if (metres <= length || i == way.Length - 1) return Vector3.Lerp(way[i - 1], way[i], metres / length);
                metres -= length;
            }
            return way[0];
        }
    }
}
