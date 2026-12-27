using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>
    /// One of the men whom the Water Authority pays to keep people away. No one from the town: nobody has ever seen their faces.
    /// They see what is in front of them, come when there is shooting, and strike. They can be shot, like anybody.
    /// </summary>
    public class Guard : MonoBehaviour, ITakesAHit, IHunter, IMortal, IRammed
    {
        public enum Mood { OnWatch, Looking, Chasing, Striking, Hurt, Dead }

        const float Walks = 1.36f, Hurries = 3.4f, Runs = 4.7f, Gathers = 7f, Turns = 420f;  // she runs at 5
        const float SeesStanding = 26f, SeesCrouched = 11f, SeesAside = 65f, FeelsNear = 1.6f; // metres, degrees to either side
        const float NoticesAtOnce = 6f, NoticesNear = 0.25f, NoticesFar = 1.1f;                // metres, seconds
        const float Hears = 1f, WorthALook = 0.14f, CallsOthers = 42f;
        const float LooksFor = 9f, GivesUp = 7f, TooFar = 75f, Stands = 9f;                    // seconds, metres
        const float Reaches = 1.45f, Hits = 1.8f, StrikesFor = 0.8f, Lands = 0.34f, NotBefore = 1.5f, SameFloor = 1.7f;
        const float Bears = 3f, Helmet = 1.5f, HeadCounts = 3f, FromBehind = 0.35f, Winces = 0.7f, Steps = 1.1f, LiesFlat = 1f, Slides = 6f;
        const float LooksAhead = 2.6f, Wide = 0.4f;
        const float FromTheFire = 0.85f, AtIt = 0.5f, RotsAfter = 60f, AwakeWithin = 150f, LampWithin = 70f;

        static readonly float[] Around = { 0f, 20f, -20f, 40f, -40f, 65f, -65f, 90f, -90f };
        static readonly string[] Learned = { "THEY ONLY SEE", "WHAT IS IN FRONT OF THEM." };
        static readonly string[] Shouts = { "YOU! STAND STILL!", "THE LAKE IS CLOSED. YOU WERE TOLD.", "THAT'S THE KID WITH THE RECORDER!", "OVER THERE! TAKE THE TAPES!", "NOBODY LEAVES WITH A TAPE!" };
        static readonly string[] Loses = { "GONE. BACK TO THE ROAD.", "LET IT GO. THE LAKE WILL SEE TO IT." };
        static readonly int SpeedValue = Animator.StringToHash("Speed"), DoesValue = Animator.StringToHash("Does");
        static readonly List<Guard> all = new List<Guard>();
        static Guard strikes;
        static float nextShout;

        public static IReadOnlyList<Guard> All => all;
        /// <summary>Who, what, and for how long it is written there.</summary>
        public static event Action<string, string, float> Speaks;

        [SerializeField] PlayerMotor wren;
        [SerializeField] Pose[] post = new Pose[0];
        [Tooltip("What one sees of him. It is not there while she is far away.")]
        [SerializeField] GameObject shown;
        [SerializeField] Light lamp;
        [Tooltip("What he stands round. Nobody walks through it.")]
        [SerializeField] Transform fire;
        [SerializeField] AudioSource voice;
        [SerializeField] AudioClip[] steps = new AudioClip[0], hits = new AudioClip[0], falls = new AudioClip[0];
        [SerializeField] AudioClip calls;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        readonly Footpath way = new Footpath(true);
        Animator body;
        Wounds wounds;
        Rider rider;
        Vector3 goal, seenAt, pushed;
        float past = 1f; // on which side he goes round things
        float inMood, notices, sinceSeen = 99f, sinceStrike = 99f, life = Bears, dt, stood, slide, walked;
        int at;
        bool struck;

        public Mood Now { get; private set; } = Mood.OnWatch;
        public bool Dead => Now == Mood.Dead;
        /// <summary>A car can run into him.</summary>
        public bool There => !Dead;
        public float Speed { get; private set; }
        public event Action Caught;
        public string[] Lesson => Learned;
        public float HoldsFor => 1f;
        public float Threat => Now == Mood.Chasing || Now == Mood.Striking || Now == Mood.Hurt ? 1f : Now == Mood.Looking ? 0.5f : 0f;

        public void Configure(PlayerMotor her, Pose[] stands, Transform round = null)
        {
            fire = round;
            wren = her;
            post = stands;
            ground &= ~(1 << Townsperson.Layer);
            transform.SetPositionAndRotation(post[0].position, post[0].rotation);
        }

        void Awake()
        {
            ground &= ~(1 << Townsperson.Layer);
            body = GetComponentInChildren<Animator>(true);
            if (post.Length == 0) post = new[] { new Pose(transform.position, transform.rotation) };
            all.Add(this);
            WorldSound.Made += Hear;
        }

        void OnEnable()
        {
            if (!Dead) Hunters.Wakes(this);
        }

        void OnDisable()
        {
            Hunters.Rests(this);
            if (strikes == this) strikes = null;
        }

        void OnDestroy()
        {
            all.Remove(this);
            if (all.Count == 0) nextShout = 0f;
            WorldSound.Made -= Hear;
        }

        void Update()
        {
            float away = wren == null ? 0f : Vector3.Distance(wren.transform.position, transform.position);
            bool near = away < AwakeWithin && !(Dead && away > RotsAfter);
            if (shown != null && shown.activeSelf != near)
            {
                shown.SetActive(near);
                if (!near && Dead) gameObject.SetActive(false);
            }
            if (!near && Now == Mood.OnWatch) return;
            Tick(Time.deltaTime);
            if (lamp != null) lamp.enabled = !Dead && away < LampWithin;
            if (body == null || !near) return;
            body.SetFloat(SpeedValue, Speed, 0.08f, Time.deltaTime);
            body.SetInteger(DoesValue, Now == Mood.Striking ? 2 : Now == Mood.Hurt ? 3 : Now == Mood.Dead ? thrown ? 5 : 4 : Speed < 0.1f && Now == Mood.OnWatch && at % 2 == 1 ? 1 : 0);
        }

        bool thrown;

        public void Tick(float deltaTime)
        {
            dt = deltaTime;
            inMood += dt;
            sinceSeen += dt;
            sinceStrike += dt;
            if (Now == Mood.Dead)
            {
                Slide();
                return;
            }
            if (wounds == null && wren != null)
            {
                wounds = wren.GetComponent<Wounds>();
                rider = wren.GetComponent<Rider>();
            }
            bool sees = Sees();
            if (sees)
            {
                sinceSeen = 0f;
                seenAt = wren.transform.position;
            }
            switch (Now)
            {
                case Mood.OnWatch:
                    Watch();
                    Notice(sees);
                    return;
                case Mood.Looking:
                    if (Go(goal, Hurries)) transform.rotation *= Quaternion.Euler(0f, Mathf.Sin(inMood * 1.3f) * 70f * dt, 0f);
                    Notice(sees);
                    if (Now == Mood.Looking && inMood > LooksFor && Speed < 0.2f) Back(false);
                    return;
                case Mood.Chasing:
                    Chase(sees);
                    return;
                case Mood.Striking:
                    Strike();
                    return;
                case Mood.Hurt:
                    Slide();
                    if (inMood > Winces) Turn(Mood.Chasing);
                    return;
            }
        }

        void Turn(Mood mood)
        {
            if (strikes == this && mood != Mood.Striking) strikes = null;
            Now = mood;
            inMood = 0f;
        }

        // ---- what he notices ----

        Vector3 Eyes => transform.position + Vector3.up * 1.68f;

        bool Sees()
        {
            if (wren == null || !wren.isActiveAndEnabled) return false;
            Vector3 her = wren.transform.position + Vector3.up * (wren.Stance == Stance.Crouching ? 0.6f : 1.2f), to = her - Eyes;
            float far = to.magnitude;
            if (Now == Mood.OnWatch || Now == Mood.Looking)
            {
                if (far > (wren.Stance == Stance.Crouching ? SeesCrouched : SeesStanding)) return false;
                if (far > FeelsNear && Vector3.Angle(transform.forward, new Vector3(to.x, 0f, to.z)) > SeesAside) return false;
            }
            else if (far > TooFar) return false;
            return !Physics.Raycast(Eyes, to, out RaycastHit first, far, ground, QueryTriggerInteraction.Ignore) || first.collider.transform.IsChildOf(wren.transform.root);
        }

        void Notice(bool sees)
        {
            if (!sees)
            {
                notices = Mathf.MoveTowards(notices, 0f, dt * 0.5f);
                return;
            }
            float far = Vector3.Distance(transform.position, wren.transform.position);
            Speed = Mathf.MoveTowards(Speed, 0f, Gathers * dt);
            Face(wren.transform.position, Turns * 0.5f);
            notices += dt / Mathf.Lerp(NoticesNear, NoticesFar, Mathf.InverseLerp(NoticesAtOnce, SeesStanding, far));
            if (notices < 1f) return;
            Shout(Shouts, true);
            foreach (Guard other in all)
                if (other != this && (other.Now == Mood.OnWatch || other.Now == Mood.Looking) && Vector3.Distance(other.transform.position, transform.position) < CallsOthers) other.Joins(wren.transform.position);
            Joins(wren.transform.position);
        }

        void Joins(Vector3 where)
        {
            seenAt = where;
            sinceSeen = 0f;
            notices = 1f;
            Turn(Mood.Chasing);
        }

        void Shout(string[] these, bool aloud)
        {
            if (aloud && voice != null && calls != null) voice.PlayOneShot(calls, 0.8f);
            if (Time.time < nextShout && Time.time > nextShout - 6f) return;
            nextShout = Time.time + 5f;
            string words = these[Random.Range(0, these.Length)];
            Speaks?.Invoke("A GUARD", words, 1.8f + words.Length * 0.05f);
        }

        void Hear(WorldSound sound)
        {
            if (!isActiveAndEnabled || Dead || sound.Echo || Now != Mood.OnWatch && Now != Mood.Looking || sound.Carry <= 0f) return;
            if (sound.LoudnessAt(transform.position) * Hears < WorthALook || sound.Carry < 12f) return;
            goal = sound.Position; // whoever is thrown a voice goes to where it is
            Turn(Mood.Looking);
        }

        // ---- what he does ----

        void Watch()
        {
            Pose here = post[at];
            if (!Go(here.position, Walks)) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, here.rotation, 120f * dt);
            stood += dt;
            if (post.Length < 2 || stood < Stands) return;
            stood = 0f;
            at = (at + 1) % post.Length;
        }

        void Chase(bool sees)
        {
            Vector3 her = wren.transform.position;
            bool rides = rider != null && rider.Riding != null;
            if (sinceSeen > GivesUp || Vector3.Distance(her, transform.position) > TooFar)
            {
                Back(true);
                return;
            }
            Vector3 there = sees ? her : seenAt;
            float far = Flat(there - transform.position).magnitude;
            if (sees && far < Reaches && Mathf.Abs(her.y - transform.position.y) < SameFloor && !rides)
            {
                Speed = Mathf.MoveTowards(Speed, 0f, Gathers * 2f * dt);
                Face(her, Turns);
                if (strikes != null && !strikes.isActiveAndEnabled) strikes = null;
                if (strikes == null && sinceStrike > NotBefore)
                {
                    strikes = this;
                    struck = false;
                    Turn(Mood.Striking);
                }
                return;
            }
            Go(there, Runs, Reaches * 0.8f);
        }

        void Strike()
        {
            Speed = Mathf.MoveTowards(Speed, 0f, Gathers * 2f * dt);
            Face(wren.transform.position, Turns * 0.4f);
            if (!struck && inMood >= Lands)
            {
                struck = true;
                Vector3 there = Flat(wren.transform.position - transform.position);
                bool meets = there.magnitude < Hits && Vector3.Dot(there.normalized, transform.forward) > 0.35f && Mathf.Abs(wren.transform.position.y - transform.position.y) < SameFloor && !wren.Slips;
                if (meets)
                {
                    Play(hits, 0.9f);
                    if (wounds != null && !wounds.Hurt(1)) Caught?.Invoke();
                }
            }
            if (inMood < StrikesFor) return;
            sinceStrike = 0f;
            Turn(Mood.Chasing);
        }

        void Back(bool lost)
        {
            if (lost) Shout(Loses, false);
            notices = 0f;
            stood = 0f;
            Turn(Mood.OnWatch);
        }

        /// <summary>One step on the way there. True once he is there.</summary>
        bool Go(Vector3 to, float pace, float enough = AtIt)
        {
            float far = Flat(to - transform.position).magnitude;
            if (far < enough)
            {
                Speed = Mathf.MoveTowards(Speed, 0f, Gathers * dt);
                return true;
            }
            Vector3 ahead = Flat(way.Next(transform.position, to) - transform.position);
            if (ahead.sqrMagnitude < 0.0004f) ahead = Flat(to - transform.position);
            if (way.Straight) ahead = Clear(ahead.normalized, Mathf.Min(LooksAhead, far - Wide * 2f)) * ahead.magnitude;
            Face(transform.position + ahead, Turns);
            float facing = Mathf.Clamp01((Vector3.Dot(transform.forward, ahead.normalized) - 0.1f) / 0.6f);
            Speed = Mathf.MoveTowards(Speed, pace, Gathers * dt);
            Vector3 next = transform.position + transform.forward * Mathf.Min(Speed * facing * dt, Mathf.Max(ahead.magnitude, 0.01f));
            foreach (Guard other in all)
            {
                if (other == this || other.Dead || !other.isActiveAndEnabled) continue;
                Vector3 apart = Flat(next - other.transform.position);
                if (apart.sqrMagnitude < 0.81f && apart.sqrMagnitude > 0.0001f) next += apart.normalized * ((0.9f - apart.magnitude) * Mathf.Min(1f, 6f * dt));
            }
            next = RoundTheFire(next);
            transform.position = way.Keeps(Door.Holds(transform.position, next, dt), ground);
            walked += Speed * facing * dt;
            if (walked > (Speed > 2.5f ? 1.5f : 0.75f))
            {
                walked = 0f;
                Play(steps, Speed > 2.5f ? 0.8f : 0.45f);
            }
            return false;
        }

        /// <summary>Between the trees: the nearest way to where he is going that has room for him.</summary>
        Vector3 Clear(Vector3 to, float ahead)
        {
            if (ahead < Wide) return to;
            foreach (float angle in Around)
            {
                Vector3 one = Quaternion.Euler(0f, angle * past, 0f) * to;
                if (Physics.SphereCast(transform.position + Vector3.up, Wide, one, out RaycastHit hit, ahead, ground, QueryTriggerInteraction.Ignore)
                    && hit.normal.y < 0.6f && !hit.transform.IsChildOf(wren.transform.root)) continue;
                if (angle != 0f) past *= Mathf.Sign(angle); // he does not change his mind in front of every tree
                return one;
            }
            return to;
        }

        /// <summary>Whoever would step into it is led past it, on the side on which he already is.</summary>
        Vector3 RoundTheFire(Vector3 next)
        {
            if (fire == null) return next;
            Vector3 off = Flat(next - fire.position);
            if (off.sqrMagnitude >= FromTheFire * FromTheFire) return next;
            Vector3 aside = Vector3.Cross(Vector3.up, off.normalized), goes = transform.forward;
            float step = Flat(next - transform.position).magnitude;
            Vector3 past = off.normalized * FromTheFire + aside * ((Vector3.Dot(goes, aside) >= 0f ? 1f : -1f) * step);
            return new Vector3(fire.position.x + past.x, next.y, fire.position.z + past.z);
        }

        void Face(Vector3 point, float degrees)
        {
            Vector3 there = Flat(point - transform.position);
            if (there.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(there), degrees * dt);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Play(AudioClip[] these, float loud)
        {
            if (voice != null && these.Length > 0) voice.PlayOneShot(these[Random.Range(0, these.Length)], loud);
        }

        // ---- what is done to him ----

        public bool Rammed(Blow blow)
        {
            thrown = true;
            Struck(blow);
            return true;
        }

        public void Struck(Blow blow)
        {
            if (Dead) return;
            Vector3 along = Flat(blow.Way).normalized;
            bool unaware = Now == Mood.OnWatch && Vector3.Dot(along, transform.forward) > FromBehind;
            float hurts = blow.Power;
            if (blow.With == Means.Shot && blow.At.y - transform.position.y > Helmet) hurts *= HeadCounts;
            if (blow.With == Means.Edge && unaware) hurts = Bears;
            life -= hurts;
            pushed = along;
            slide = Mathf.Max(slide, Steps + blow.Push * 1.6f);
            if (life <= 0.001f)
            {
                End();
                return;
            }
            Play(hits, 0.6f);
            if (Now != Mood.Striking) Turn(Mood.Hurt);
            seenAt = transform.position - along * 14f; // he can tell where that came from
            sinceSeen = 0f;
        }

        void Slide()
        {
            Speed = 0f;
            if (slide <= 0f) return;
            slide = Mathf.MoveTowards(slide, 0f, Slides * dt);
            transform.position = way.Keeps(Door.Holds(transform.position, transform.position + pushed * (slide * dt), dt), ground);
        }

        void End()
        {
            Turn(Mood.Dead);
            if (pushed != Vector3.zero) transform.rotation = Quaternion.LookRotation(-pushed); // he falls the way he is thrown
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
            Hunters.Rests(this);
            Play(falls, 1f);
            Mortals.End(this);
            Bounty.Tell(Quarry.Man, transform.position);
        }

        /// <summary>It happened on an earlier evening.</summary>
        public void Gone()
        {
            Now = Mood.Dead;
            gameObject.SetActive(false);
        }

        public void LetGo()
        {
            if (Dead) return;
            Speed = slide = notices = 0f;
            life = Bears;
            sinceSeen = 99f;
            at = 0;
            way.Forget();
            transform.SetPositionAndRotation(post[0].position, post[0].rotation);
            Turn(Mood.OnWatch);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Speaks = null;
            strikes = null;
            nextShout = 0f;
            all.Clear();
        }
    }
}
