using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A deer or a fox. It eats, wanders a little, and listens. It runs from whatever is loud, from whoever comes too near, and from
    /// everything that hunts, so a wood full of running deer means something. It can be shot, and the shot is heard by the others too.
    /// </summary>
    public class Animal : MonoBehaviour, ITakesAHit, IUnmarked
    {
        public enum Kind { Deer, Fox }
        public enum Mood { Feeding, Strolling, Listening, Fleeing, Dead }

        public class Nature
        {
            /// <summary>Of what a rifle takes 4.5.</summary>
            public float Life;
            public float Walks, Runs, Gathers;              // metres a second
            /// <summary>Metres in one round of its legs, as in animals.py.</summary>
            public float WalkStride, RunStride;
            /// <summary>Metres at which it runs from somebody who walks upright.</summary>
            public float LetsNear;
            public float Tall, Turns;
        }

        static readonly Nature[] Natures =
        {
            new Nature { Life = 2.1f, Walks = 1.05f, Runs = 12f, Gathers = 9f, WalkStride = 1.60f, RunStride = 5.2f, LetsNear = 25f, Tall = 1.1f, Turns = 150f },
            new Nature { Life = 1f, Walks = 1.35f, Runs = 8.5f, Gathers = 9f, WalkStride = 0.72f, RunStride = 1.7f, LetsNear = 21f, Tall = 0.35f, Turns = 230f }
        };

        const float Crept = 0.45f, Notices = 1.5f;                              // shares of the distance it runs at
        const float Loud = 0.34f;                                               // above this share of its loudness a sound is a reason to run
        const float HunterNear = 26f, HerdNear = 24f;                           // metres
        const float RunsFor = 6f, RunsAtMost = 13f, FarEnough = 60f, Hurt = 0.75f;
        const float Range = 14f, Fast = 6f, CarWide = 1.9f;
        const float LooksEvery = 0.15f;
        const float TurnsFrom = 48f, Lately = 1.1f;                             // so far round it looks without moving its feet; and seconds until it does
        const float Slides = 9f, SlidesAtMost = 8.5f, Knocked = 0.9f, KnockedByACar = 0.55f; // metres a second (each second), and what a blow adds to it

        static readonly float[] Around = { 0f, 20f, -20f, 42f, -42f, 66f, -66f, 92f, -92f, 125f, -125f };
        static event Action<Animal> Bolted;
        /// <summary>Somebody or something has ended one.</summary>
        public static event Action<Animal> Fell;

        [SerializeField] Kind kind;
        [SerializeField] Transform wren;
        [Tooltip("What it has always known: the wind, the dog of the town, and the others of its own.")]
        [SerializeField] SoundCue[] deafTo = new SoundCue[0];
        [Tooltip("How big it is next to its model.")]
        [SerializeField] float size = 1f;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        PlayerMotor hers;
        Vector3 home, goal, danger, way, thrown;
        float dt, inMood, lasts, untilLook, life, bolts = -1f;

        public Nature Is => Natures[(int)kind];
        public Kind Which => kind;
        public Mood State { get; private set; }
        public bool Dead => State == Mood.Dead;
        public bool Unmarked => Dead;
        public float Speed { get; private set; }
        /// <summary>Where its legs are in their round, 0 to 1.</summary>
        public float Stride { get; private set; }
        /// <summary>It wanders where this one wanders.</summary>
        public Animal Follows { get; set; }
        /// <summary>Whether it would set its foot there. Without this it goes anywhere.</summary>
        public Func<Vector3, bool> MayGo { get; set; }
        /// <summary>What it is looking at while it listens.</summary>
        public Vector3 Attention => danger;
        /// <summary>How often it has been hit, and which way the last one went.</summary>
        public int Hits { get; private set; }
        public Vector3 Pushed { get; private set; }
        /// <summary>It lives, but not as it did.</summary>
        public bool Wounded => !Dead && life < Is.Life;
        public LayerMask Ground => ground;
        public float Size => size;

        public void Configure(Kind which, Transform her, SoundCue[] hearsNot, float asBig = 1f)
        {
            kind = which;
            wren = her;
            deafTo = hearsNot ?? new SoundCue[0];
            size = asBig;
        }

        void Awake()
        {
            ground &= ~(1 << Townsperson.Layer);
            WorldSound.Made += Hear;
            Bolted += RunsToo;
        }

        void Start() => home = home == Vector3.zero ? transform.position : home;

        void OnDestroy()
        {
            WorldSound.Made -= Hear;
            Bolted -= RunsToo;
            Forest.Walkers.Remove(transform);
        }

        void OnDisable() => Forest.Walkers.Remove(transform);

        /// <summary>A new one, somewhere else.</summary>
        public void Lives(Vector3 at, float yaw)
        {
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            home = at;
            life = Is.Life;
            thrown = Pushed = Vector3.zero;
            Speed = 0f;
            bolts = -1f;
            Stride = UnityEngine.Random.value;
            Turn(Mood.Feeding, UnityEngine.Random.Range(3f, 14f));
        }

        void Turn(Mood mood, float seconds = 0f)
        {
            State = mood;
            inMood = 0f;
            lasts = seconds;
            // Trees are only solid round whoever is on this list.
            if (mood == Mood.Fleeing && !Forest.Walkers.Contains(transform)) Forest.Walkers.Add(transform);
            else if (mood != Mood.Fleeing) Forest.Walkers.Remove(transform);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            dt = deltaTime;
            if (Dead)
            {
                FallOnTheWay();
                return;
            }
            inMood += dt;
            if (bolts >= 0f && (bolts -= dt) < 0f) Bolt(danger, false);
            if ((untilLook -= dt) <= 0f)
            {
                untilLook = LooksEvery;
                LookAround();
                if (Dead) return;
            }
            switch (State)
            {
                case Mood.Feeding:
                    Slow();
                    if (inMood > lasts) Stroll();
                    break;
                case Mood.Strolling: Wander(); break;
                case Mood.Listening:
                    Slow();
                    // First its head, and only then its feet, if it cannot see it like that.
                    if (inMood > Lately || Vector3.Angle(Footpath.Flat(danger - transform.position), transform.forward) > TurnsFrom * 2f) Face(danger - transform.position, Is.Turns * 0.6f);
                    if (inMood > lasts) Turn(Mood.Feeding, UnityEngine.Random.Range(6f, 16f));
                    break;
                case Mood.Fleeing: Flee(); break;
            }
        }

        // ---- eyes and ears ----

        void LookAround()
        {
            foreach (Vehicle car in Vehicle.All)
                if (car.Speed > Fast && Footpath.Flat(car.transform.position + car.transform.forward - transform.position).magnitude < CarWide)
                {
                    Struck(new Blow(transform.position, car.transform.forward, car.Speed, Means.Blunt));
                    return;
                }
            if (State == Mood.Fleeing) return;
            if (Hunters.Near(transform.position, HunterNear, out Vector3 hunter))
            {
                Bolt(hunter, true);
                return;
            }
            if (wren == null) return;
            if (hers == null) hers = wren.GetComponent<PlayerMotor>();
            float lets = Is.LetsNear * (hers != null && hers.Stance == Stance.Crouching ? Crept : 1f), away = Vector3.Distance(wren.position, transform.position);
            if (away < lets) Bolt(wren.position, true);
            else if (away < lets * Notices && State != Mood.Listening) Listen(wren.position);
        }

        void Hear(WorldSound sound)
        {
            if (!gameObject.activeInHierarchy || Dead || sound.Echo || sound.Cue != null && Array.IndexOf(deafTo, sound.Cue) >= 0) return;
            float loud = sound.LoudnessAt(transform.position);
            if (loud <= 0f) return;
            if (loud > Loud || sound.Carry > 100f) Bolt(sound.Position, true);
            else if (State == Mood.Feeding || State == Mood.Strolling) Listen(sound.Position);
        }

        void Listen(Vector3 to)
        {
            danger = to;
            Turn(Mood.Listening, UnityEngine.Random.Range(3f, 6f));
        }

        void RunsToo(Animal other)
        {
            if (other == this || other.kind != kind || Dead || State == Mood.Fleeing || bolts >= 0f || !gameObject.activeInHierarchy) return;
            if (Vector3.Distance(other.transform.position, transform.position) > HerdNear) return;
            danger = other.danger;
            bolts = UnityEngine.Random.Range(0.08f, 0.45f);
        }

        // ---- legs ----

        void Bolt(Vector3 from, bool tellsTheOthers)
        {
            danger = from;
            if (State == Mood.Fleeing)
            {
                inMood = Mathf.Min(inMood, RunsFor * 0.5f); // it had nearly stopped
                return;
            }
            bolts = -1f;
            Vector3 off = Footpath.Flat(transform.position - from);
            way = Quaternion.Euler(0f, UnityEngine.Random.Range(-18f, 18f), 0f) * (off.sqrMagnitude > 0.01f ? off.normalized : transform.forward);
            Turn(Mood.Fleeing, UnityEngine.Random.Range(RunsFor, RunsAtMost - 3f));
            if (tellsTheOthers) Bolted?.Invoke(this);
        }

        void Flee()
        {
            bool far = Footpath.Flat(transform.position - danger).magnitude > FarEnough;
            if (inMood > lasts && far || inMood > RunsAtMost)
            {
                home = transform.position;
                Turn(Mood.Listening, UnityEngine.Random.Range(3f, 6f));
                return;
            }
            Vector3 clear = Clear(way, 9f), off = Footpath.Flat(transform.position - danger).normalized;
            if (Vector3.Dot(clear, off) < 0f) // that would lead it back: perhaps there is another way round
            {
                Vector3 other = Clear(off, 9f);
                if (Vector3.Dot(other, off) > Vector3.Dot(clear, off)) clear = other;
            }
            if (Vector3.Angle(clear, way) > 60f) way = clear; // no way through: it does not try the same wall again
            Face(clear, Is.Turns * 1.6f);
            Go(Is.Runs * (life < Is.Life ? Hurt : 1f), Is.Gathers, Is.RunStride);
        }

        void Stroll()
        {
            Vector3 about = Follows != null && !Follows.Dead ? Follows.transform.position : home;
            Vector2 off = UnityEngine.Random.insideUnitCircle * (Range * 0.8f);
            goal = about + new Vector3(off.x, 0f, off.y);
            if (Footpath.Flat(goal - home).magnitude > Range && Follows == null) goal = home;
            Turn(Mood.Strolling, 16f);
        }

        void Wander()
        {
            Vector3 there = Footpath.Flat(goal - transform.position);
            if (there.magnitude < 0.8f || inMood > lasts)
            {
                if (Follows != null) home = transform.position;
                Turn(Mood.Feeding, UnityEngine.Random.Range(6f, 18f));
                return;
            }
            Vector3 clear = Clear(there.normalized, 2.5f);
            if (Vector3.Angle(clear, there) > 80f) inMood = lasts;
            Face(clear, Is.Turns * 0.45f);
            Go(Is.Walks, 1.6f, Is.WalkStride);
        }

        void Slow() => Speed = Mathf.MoveTowards(Speed, 0f, Is.Gathers * 1.4f * dt);

        /// <summary>Nothing that runs lies still at once.</summary>
        void FallOnTheWay()
        {
            if (thrown == Vector3.zero) return;
            thrown = Vector3.MoveTowards(thrown, Vector3.zero, Slides * dt);
            Speed = thrown.magnitude;
            Vector3 to = transform.position + thrown * dt;
            Vector3 chest = transform.position + Vector3.up * (Is.Tall * size * 0.5f);
            if (Physics.Raycast(chest, thrown, out RaycastHit wall, Is.Tall * size * 0.5f + Speed * dt, ground, QueryTriggerInteraction.Ignore) && wall.normal.y < 0.6f)
            {
                thrown = Vector3.zero;
                Speed = 0f;
                return;
            }
            to.y = Floor(to);
            transform.position = to;
        }

        void Go(float speed, float gathers, float stride)
        {
            Speed = Mathf.MoveTowards(Speed, speed, gathers * dt);
            Vector3 to = transform.position + transform.forward * (Speed * dt);
            to.y = Floor(to);
            transform.position = to;
            Stride = Mathf.Repeat(Stride + Speed * dt / (stride * size), 1f);
        }

        float Floor(Vector3 at) => Physics.Raycast(at + Vector3.up * 1.8f, Vector3.down, out RaycastHit floor, 6f, ground, QueryTriggerInteraction.Ignore) ? floor.point.y : at.y;

        /// <summary>The nearest way to where it is going that has room for it.</summary>
        Vector3 Clear(Vector3 to, float ahead)
        {
            Vector3 from = transform.position + Vector3.up * (Is.Tall * size * 0.75f);
            foreach (float angle in Around)
            {
                Vector3 one = Quaternion.Euler(0f, angle, 0f) * to;
                if (MayGo != null && !MayGo(transform.position + one * ahead)) continue;
                if (!Physics.SphereCast(from, Is.Tall * size * 0.3f, one, out RaycastHit hit, ahead, ground, QueryTriggerInteraction.Ignore)
                    || hit.normal.y > 0.6f || hit.transform.IsChildOf(transform)) return one;
            }
            return -to;
        }

        void Face(Vector3 to, float degreesPerSecond)
        {
            to = Footpath.Flat(to);
            if (to.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), degreesPerSecond * dt);
        }

        // ---- the hunt ----

        public void Struck(Blow blow)
        {
            if (Dead) return;
            life -= blow.Power;
            Hits++;
            Pushed = Footpath.Flat(blow.Way).normalized;
            if (life > 0f)
            {
                Bolt(transform.position - Footpath.Flat(blow.Way) * 4f, true);
                return;
            }
            bool car = blow.With == Means.Blunt || blow.With == Means.Ram;
            thrown = Vector3.ClampMagnitude(transform.forward * Speed + Pushed * (car ? blow.Power * KnockedByACar : Knocked), SlidesAtMost);
            Speed = thrown.magnitude;
            Turn(Mood.Dead);
            Bolted?.Invoke(this);
            Fell?.Invoke(this);
            Bounty.Tell(kind == Kind.Deer ? Quarry.Deer : Quarry.Fox, transform.position);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Bolted = Fell = null;
    }
}
