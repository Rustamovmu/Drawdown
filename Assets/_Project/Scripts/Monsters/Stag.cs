using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// The stag at the bend. Somebody hit it with a car, and it got up again. It does not mind people. It minds light:
    /// headlights that point at it, or the flash of a gun. It warns first. Then it comes, and it cannot turn quickly.
    /// Nothing stops it while it runs, but a tree or a car does, and then it stands there for a moment and can be ended.
    /// </summary>
    public class Stag : MonoBehaviour, ITakesAHit, IHunter, IMortal, IUnmarked, IRammed, IHunted
    {
        public enum Mood { Standing, Watching, Warning, Charging, Leaving, Away, Dazed, Dead }

        const float SeesLight = 46f, HalfBeam = 17f, SeesFlash = 60f, Eyes = 1.75f, Lamps = 0.75f;
        const float Watches = 28f;
        const float WarnsFor = 1.3f, CalmsAfter = 0.45f;
        const float Fastest = 13f, Gathers = 11f, TurnsWarning = 190f, TurnsCharging = 34f, TurnsLeaving = 70f, GivesUp = 7f;
        const float Heavy = 420f, DarkFor = 6f;                 // kilos, seconds
        const float Chest = 1.15f, Wide = 0.85f;
        const float Takes = 4f, DazedFor = 4.6f;                // one rifle shot, or two blows with a hatchet
        const float RunsInto = 1.35f, Skull = 0.35f, Throws = 7.5f;
        const float LeavesFor = 6f, LeavesAtMost = 11f, OutOfSight = 48f, StaysAway = 55f, FarFromHer = 38f;
        const float StrideLength = 5.2f;                        // LEAP in monsters.py

        static readonly string[] Learned = { "IT DOESN'T MIND ME.", "IT MINDS THE LIGHT." };
        static readonly float[] Around = { 0f, 18f, -18f, 38f, -38f, 62f, -62f, 88f, -88f };

        [SerializeField] Transform prey;
        [Tooltip("Where it stands at the edge of the trees, and which way it looks.")]
        [SerializeField] Vector3[] places = new Vector3[0];
        [SerializeField] float[] yaws = new float[0];
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        readonly Collider[] touched = new Collider[16];
        Vehicle dazzledBy;
        Rider rider;
        Vector3 away;
        const float GetsThrough = 0.35f, Runs = 2.4f, Waits = 1.1f, TooFar = 95f; // when it is one of the ten
        float dt, inMood, unlit, untilLook, life = Takes, skin = 1f;
        int place;

        public event Action Caught;
        /// <summary>It has run into something heavy.</summary>
        public event Action<Vector3> Crashed;
        /// <summary>It has run her over.</summary>
        public event Action RanHerOver;
        /// <summary>A blow has hurt it.</summary>
        public event Action Wounded;
        public string[] Lesson => Learned;
        public float HoldsFor => 0.12f;

        public float Threat
        {
            get
            {
                if (prey == null || State == Mood.Away || State == Mood.Standing || Dead) return 0f;
                float near = Mathf.InverseLerp(70f, 45f, Vector3.Distance(prey.position, transform.position));
                return near * (State == Mood.Watching || State == Mood.Dazed ? 0.4f : 1f);
            }
        }

        public bool Hunted => skin > 1f;
        public bool Fallen => Dead;
        public float Life => Dead ? 0f : Mathf.Clamp01(life / Takes);
        public void Harden(float times) => skin = times;

        public bool Dead => State == Mood.Dead;
        public bool Unmarked => Dead;
        public event Action<Stag> Died;
        public Mood State { get; private set; }
        /// <summary>The light it minds.</summary>
        public Vector3 Goal { get; private set; }
        public float Speed { get; private set; }
        public float Stride { get; private set; }
        /// <summary>How often it has run into a car.</summary>
        public int Hits { get; private set; }
        public Transform Prey => prey;

        public void Configure(Transform preyTransform, Pose[] stands)
        {
            prey = preyTransform;
            places = Array.ConvertAll(stands, s => s.position);
            yaws = Array.ConvertAll(stands, s => s.rotation.eulerAngles.y);
            if (stands.Length > 0) Stand(0);
        }

        void Awake()
        {
            ground &= ~(1 << Townsperson.Layer);
            Armed.Flashed += SeeFlash;
        }

        void Start()
        {
            if (prey != null) rider = prey.GetComponent<Rider>();
        }

        void OnEnable() => Hunters.Wakes(this);
        void OnDisable() => Hunters.Rests(this);

        void OnDestroy()
        {
            Armed.Flashed -= SeeFlash;
            Forest.Walkers.Remove(transform);
        }

        void Stand(int which)
        {
            place = which;
            transform.SetPositionAndRotation(places[which], Quaternion.Euler(0f, yaws[which], 0f));
            Speed = 0f;
            Turn(Mood.Standing);
        }

        void Turn(Mood mood)
        {
            State = mood;
            inMood = 0f;
            unlit = 0f;
            bool runs = mood == Mood.Charging || mood == Mood.Leaving;
            if (runs && !Forest.Walkers.Contains(transform)) Forest.Walkers.Add(transform);
            else if (!runs) Forest.Walkers.Remove(transform);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            dt = deltaTime;
            inMood += dt;
            switch (State)
            {
                case Mood.Standing:
                case Mood.Watching: Look(); break;
                case Mood.Warning: Warn(); break;
                case Mood.Charging: Charge(); break;
                case Mood.Leaving: Leave(); break;
                case Mood.Away: ComeBack(); break;
                case Mood.Dazed:
                    if (inMood > DazedFor) Turn(Mood.Leaving);
                    break;
            }
        }

        // ---- eyes ----

        void Look()
        {
            untilLook -= dt;
            if (untilLook > 0f) return;
            untilLook = 0.1f;
            dazzledBy = Dazzles();
            if (dazzledBy != null)
            {
                Goal = dazzledBy.transform.position;
                Turn(Mood.Warning);
                return;
            }
            if (Hunted && inMood > Waits)
            {
                After();
                return;
            }
            bool near = prey != null && Footpath.Flat(prey.position - transform.position).magnitude < Watches;
            if (near != (State == Mood.Watching)) Turn(near ? Mood.Watching : Mood.Standing);
        }

        /// <summary>One of the ten needs no light to know where she is.</summary>
        void After()
        {
            dazzledBy = null;
            Goal = prey.position;
            Turn(Mood.Warning);
        }

        Vehicle Dazzles()
        {
            foreach (Vehicle one in Vehicle.All)
                if (one.Lit && Dazzles(one)) return one;
            return null;
        }

        bool Dazzles(Vehicle one)
        {
            if (one == null || !one.Lit) return false;
            Vector3 lamps = one.transform.position + Vector3.up * Lamps, eyes = transform.position + Vector3.up * Eyes, there = eyes - lamps;
            if (there.magnitude > SeesLight || Vector3.Angle(Footpath.Flat(one.transform.forward), Footpath.Flat(there)) > HalfBeam) return false;
            foreach (RaycastHit hit in Physics.RaycastAll(lamps, there.normalized, there.magnitude, ground, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(one.transform) && !hit.transform.IsChildOf(transform) && !hit.collider.CompareTag("Player")) return false;
            return true;
        }

        void SeeFlash(Vector3 at)
        {
            if (State > Mood.Warning || (at - transform.position).magnitude > SeesFlash) return;
            dazzledBy = null;
            Goal = at;
            if (State != Mood.Warning) Turn(Mood.Warning);
        }

        // ---- the charge ----

        void Warn()
        {
            if (Hunted) Goal = prey.position;
            Face(Goal, TurnsWarning);
            if (dazzledBy != null)
            {
                Goal = dazzledBy.transform.position;
                unlit = Dazzles(dazzledBy) ? 0f : unlit + dt;
                if (unlit > CalmsAfter)
                {
                    Turn(Mood.Standing);
                    return;
                }
            }
            if (inMood > WarnsFor) Turn(Mood.Charging);
        }

        void Charge()
        {
            Vector3 there = Footpath.Flat(Goal - transform.position);
            if (dazzledBy != null && there.magnitude > 7f) Goal = dazzledBy.transform.position;
            else if (Hunted && there.magnitude > 9f) Goal = prey.position;
            bool past = Vector3.Dot(there, transform.forward) < 0f;
            if (!past) Face(Goal, TurnsCharging);
            Run(transform.forward);

            Vector3 chest = transform.position + Vector3.up * Chest + transform.forward * 1.1f;
            int count = Physics.OverlapSphereNonAlloc(chest, Wide, touched, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var car = touched[i].GetComponentInParent<Vehicle>();
                if (car == null) continue;
                Hits++;
                car.LightsOut(DarkFor);
                if (car.TryGetComponent(out Rigidbody body) && !body.isKinematic)
                    body.AddForceAtPosition((transform.forward + Vector3.up * 0.18f) * (Heavy * Speed), touched[i].ClosestPoint(chest), ForceMode.Impulse);
                Stagger(chest, Quaternion.Euler(0f, Vector3.Dot(car.transform.right, transform.forward) > 0f ? 50f : -50f, 0f) * transform.forward);
                return;
            }
            if (RunsIntoSomething(out RaycastHit wall))
            {
                Stagger(wall.point, Vector3.Reflect(transform.forward, Footpath.Flat(wall.normal).normalized));
                return;
            }
            if (Reaches() && !(prey.TryGetComponent(out PlayerMotor hers) && hers.Slips)) Hit(hers);
            else if (past && there.magnitude > 9f || inMood > GivesUp) Go(transform.forward);
        }

        bool RunsIntoSomething(out RaycastHit wall) =>
            Physics.SphereCast(transform.position + Vector3.up * 1.35f - transform.forward * 0.3f, Skull, transform.forward, out wall, RunsInto + 0.3f, ground, QueryTriggerInteraction.Ignore)
            && wall.normal.y < 0.5f && (wall.rigidbody == null || wall.rigidbody.isKinematic) && !wall.collider.CompareTag("Player") && !wall.transform.IsChildOf(transform);

        void Stagger(Vector3 at, Vector3 then)
        {
            Crashed?.Invoke(at);
            Speed = 0f;
            away = Footpath.Flat(then).normalized;
            Turn(Mood.Dazed);
        }

        void Hit(PlayerMotor hers)
        {
            if (hers == null || !prey.TryGetComponent(out Wounds wounds) || !wounds.Hurt(Wounds.Most)) Caught?.Invoke();
            else hers.KnockOver(transform.forward * Throws);
            RanHerOver?.Invoke();
            Go(transform.forward);
        }

        bool Reaches()
        {
            if (prey == null || rider != null && rider.Riding != null) return false;
            Vector3 there = prey.position - transform.position;
            float ahead = Vector3.Dot(there, transform.forward), aside = Vector3.Dot(there, transform.right);
            return Mathf.Abs(there.y) < 1.8f && ahead > -0.6f && ahead < 1.9f && Mathf.Abs(aside) < Wide;
        }

        // ---- away and back ----

        void Go(Vector3 way)
        {
            away = Footpath.Flat(way).normalized;
            Turn(Mood.Leaving);
        }

        void Leave()
        {
            Face(transform.position + away * 10f, TurnsLeaving);
            Run(transform.forward);
            if (Hunted)
            {
                if (inMood > Runs || Footpath.Flat(prey.position - transform.position).magnitude > TooFar) After(); // round, and once more
                return;
            }
            bool far = prey == null || Footpath.Flat(prey.position - transform.position).magnitude > OutOfSight;
            if (inMood > LeavesFor && far || inMood > LeavesAtMost) Turn(Mood.Away);
        }

        void ComeBack()
        {
            Speed = 0f;
            if (inMood < StaysAway || places.Length == 0) return;
            for (int i = 1; i <= places.Length; i++)
            {
                int which = (place + i) % places.Length;
                if (prey != null && Footpath.Flat(prey.position - places[which]).magnitude < FarFromHer) continue;
                Stand(which);
                return;
            }
        }

        public void LetGo()
        {
            if (State > Mood.Watching && !Dead) Turn(Mood.Away);
        }

        public bool There => !Dead && State != Mood.Away;

        public bool Rammed(Blow blow)
        {
            if (!Loses(blow.Power / skin) && State != Mood.Dazed) Turn(Mood.Dazed);
            return Dead;
        }

        /// <summary>As long as it can see what comes, a bullet hurts it no more than the car did. It only does not like it.</summary>
        public void Struck(Blow blow)
        {
            if (Hunted)
            {
                if (!Dead && State != Mood.Away && blow.With != Means.Fist && !Loses(blow.Power * (State == Mood.Dazed ? 1f : GetsThrough) / skin) && State < Mood.Warning) After();
                return;
            }
            if (State < Mood.Charging) Go(blow.Way);
            if (State != Mood.Dazed || blow.With == Means.Fist) return;
            Loses(blow.Power);
        }

        /// <summary>True if that was the end of it.</summary>
        bool Loses(float blood)
        {
            life -= blood;
            Wounded?.Invoke();
            if (life > 0f) return false;
            Turn(Mood.Dead);
            Hunters.Rests(this);
            Died?.Invoke(this);
            Mortals.End(this);
            Bounty.Tell(Quarry.Stag, transform.position);
            return true;
        }

        public void Gone()
        {
            Turn(Mood.Dead);
            gameObject.SetActive(false);
        }

        // ---- legs ----

        void Run(Vector3 way)
        {
            Speed = Mathf.MoveTowards(Speed, Fastest, Gathers * dt);
            Vector3 clear = Clear(way), to = transform.position + clear * (Speed * dt);
            if (clear != way) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(clear), 150f * dt);
            if (Physics.Raycast(to + Vector3.up * 2.2f, Vector3.down, out RaycastHit floor, 7f, ground, QueryTriggerInteraction.Ignore)) to.y = floor.point.y;
            transform.position = to;
            Stride = Mathf.Repeat(Stride + Speed * dt / StrideLength, 1f);
        }

        /// <summary>Between the trees: the nearest way to where it is going that has room for it.</summary>
        Vector3 Clear(Vector3 way)
        {
            float ahead = State == Mood.Charging ? Mathf.Min(7f, Footpath.Flat(Goal - transform.position).magnitude - 4f) : 7f;
            if (ahead < 1f) return way;
            foreach (float angle in Around)
            {
                Vector3 one = Quaternion.Euler(0f, angle, 0f) * way;
                if (!Physics.SphereCast(transform.position + Vector3.up * 1.5f, 0.45f, one, out RaycastHit hit, ahead, ground, QueryTriggerInteraction.Ignore)
                    || hit.collider.CompareTag("Player") || hit.normal.y > 0.6f || hit.transform.IsChildOf(transform)) return one;
            }
            return way;
        }

        void Face(Vector3 point, float degreesPerSecond)
        {
            Vector3 there = Footpath.Flat(point - transform.position);
            if (there.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(there), degreesPerSecond * dt);
        }
    }
}
