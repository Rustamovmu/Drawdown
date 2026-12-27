using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// One of those who stayed when the water came. It stands on the lakebed like a post, and as long as nothing makes a sound it is one.
    /// Every noise moves it towards that noise, for as long as the noise lasts. Then it stops, in the middle of a step.
    /// It can be ended: with a blade from behind while it stands still, or by hitting it often enough.
    /// </summary>
    public class Drowned : MonoBehaviour, ITakesAHit, IHunter, IHoldsOn, IMortal, IRammed, IHunted
    {
        const float Keen = 2f;                                  // it hears twice as far as a person
        const float Least = 0.02f, KeepsGoing = 0.6f;           // loudness, seconds
        const float Slowest = 0.85f, Fastest = 3.3f, Quickens = 5f, Halts = 9f; // she walks at 1.7 and runs at 5
        const float Turns = 160f, Arrived = 0.8f;
        const float ArmsLength = 0.95f, SameFloor = 1.6f, TakesFor = 2.6f, Sated = 6f;
        const float StaysDown = 0.9f, Longest = 4f, FallsBack = 1.5f;
        const float Takes = 2.7f, FromBehind = 0.35f;           // what it can bear: two pistol shots, or two blows with a bat
        const float HoldsHer = 2.5f, LiesFor = 2.4f, KickedBack = 1.3f, LeavesHer = 3f, ClosesOnNothing = 0.5f;
        const float Falters = 0.6f;                             // so much of its life at once, and even one of the ten goes down
        const float Elbows = 0.8f;                              // how close to each other they stand
        const float WalkStride = 1.53f, HurryStride = 2.08f;    // metres for two steps, measured on all four bodies in the mud
        const float WalksAt = 0.9f, HurriesAt = 3.2f;

        static readonly List<Drowned> all = new List<Drowned>();
        public static IReadOnlyList<Drowned> All => all;
        static readonly string[] Learned = { "THEY ONLY MOVE", "WHEN I MAKE A SOUND." };

        [SerializeField] Transform prey;
        [Tooltip("What it has heard for so long that it means nothing: the Lamplighter's steps, and its own.")]
        [SerializeField] SoundCue[] deafTo = new SoundCue[0];
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        Footpath way = new Footpath();
        Vector3 home, pushed;
        Quaternion facedHome;
        Struggle struggle;
        float wakes, wants, attention, down, sated, taking, dt, life = Takes, skin = 1f, felt;

        public event Action Caught;
        public string[] Lesson => Learned;
        public float HoldsFor => 1.7f;
        public Transform Prey => prey;
        /// <summary>Which way the last blow pushed it.</summary>
        public Vector3 Pushed => pushed;

        public float Threat
        {
            get
            {
                if (prey == null || Dead) return 0f;
                float away = Vector3.Distance(prey.position, transform.position);
                return Taking ? 1f : Moving ? Mathf.InverseLerp(26f, 9f, away) : 0.45f * Mathf.InverseLerp(11f, 5f, away);
            }
        }

        public bool Hunted => skin > 1f;
        public bool Fallen => Dead;
        public float Life => Dead ? 0f : Mathf.Clamp01(life / Takes);
        public void Harden(float times) => skin = times;

        public bool Dead { get; private set; }
        /// <summary>It has gone down for good.</summary>
        public event Action<Drowned> Died;
        /// <summary>Where the last sound came from.</summary>
        public Vector3 Goal { get; private set; }
        public float Speed { get; private set; }
        public bool Moving => Speed > 0.001f;
        /// <summary>It has hold of her.</summary>
        public bool Taking => taking > 0f;
        public Vector3 At => transform.position;
        public bool Down => down > 0f;
        public int Blows { get; private set; }
        /// <summary>Two steps are one round, from 0 to 1. It goes on where it stopped.</summary>
        public float Stride { get; private set; }
        /// <summary>0 when it walks, 1 when it hurries.</summary>
        public float Haste { get; private set; }

        public void Configure(Transform preyTransform, SoundCue[] hearsNoMore, float stride = 0f)
        {
            prey = preyTransform;
            deafTo = hearsNoMore;
            startsAt = stride;
            Remember();
        }

        [SerializeField] float startsAt;

        [SerializeField] float ears = 1f, legs = 1f;
        [SerializeField] bool knowsTheStreets;

        /// <summary>Some have come up into the town. They listen better than the others, walk faster, and go round the houses.</summary>
        public void Sharpen(float hearsBetter, float walksFaster)
        {
            knowsTheStreets = true;
            way = new Footpath(true);
            ears = hearsBetter;
            legs = walksFaster;
        }

        void Awake()
        {
            ground &= ~(1 << Townsperson.Layer);
            way = new Footpath(knowsTheStreets);
            all.Add(this);
            WorldSound.Made += Hear;
            Remember();
        }

        void OnEnable() => Hunters.Wakes(this);
        void OnDisable() => Hunters.Rests(this);

        void OnDestroy()
        {
            all.Remove(this);
            WorldSound.Made -= Hear;
        }

        void Remember()
        {
            home = transform.position;
            facedHome = transform.rotation;
            Stride = startsAt;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            dt = deltaTime;
            wakes -= dt;
            sated -= dt;
            attention = Mathf.Max(0f, attention - 0.5f * dt);
            if (Taking)
            {
                taking -= dt;
                Speed = 0f;
                Face(prey.position, 220f);
                if (!Taking && struggle != null) Have(); // she did not get free in time
                return;
            }
            if (Down || Dead)
            {
                down -= dt;
                Speed = Mathf.MoveTowards(Speed, 0f, FallsBack * 2f * dt);
                if (Speed > 0f) transform.position = Footpath.OnGround(Door.Holds(transform.position, transform.position + pushed * (Speed * dt), 0f), ground, knowsTheStreets);
                if (!Down) Speed = 0f;
                return;
            }

            bool goes = wakes > 0f && !way.There(transform.position, Goal, Arrived);
            Speed = goes ? Mathf.MoveTowards(Speed, wants, Quickens * dt) : Mathf.MoveTowards(Speed, 0f, Halts * dt);
            if (!Moving) return;
            Walk();
            if (CanTouchHer()) Grab();
        }

        /// <summary>It gets hold of her. If she can fight, she has a moment to get free.</summary>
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
            Speed = 0f;
            if (prey.TryGetComponent(out Wounds wounds) && !wounds.Hurt(1)) Have();
            else taking = HoldsHer;
        }

        void Have()
        {
            if (struggle != null) struggle.Over();
            struggle = null;
            taking = TakesFor;
            sated = TakesFor + Sated;
            Caught?.Invoke();
        }

        public void ShakenOff()
        {
            struggle = null;
            taking = wakes = 0f;
            Throw(Footpath.Flat(transform.position - prey.position).normalized, KickedBack, LiesFor);
            sated = down + LeavesHer;
        }

        void Throw(Vector3 way, float metres, float seconds)
        {
            Blows++;
            pushed = way;
            Speed = Mathf.Sqrt(4f * FallsBack * metres);
            down = Mathf.Clamp(Mathf.Max(seconds, Speed / (FallsBack * 2f) + 0.2f), down, Longest);
        }

        void Walk()
        {
            Vector3 ahead = Footpath.Flat(way.Next(transform.position, Goal) - transform.position);
            if (ahead.sqrMagnitude > 0.0001f) Face(transform.position + ahead, Turns);
            float facing = ahead.sqrMagnitude < 0.0001f ? 1f : Mathf.Clamp01((Vector3.Dot(transform.forward, ahead.normalized) - 0.2f) / 0.6f);
            float goes = Mathf.Min(Speed * facing * dt, Mathf.Max(ahead.magnitude, 0.01f));
            Vector3 to = transform.position + transform.forward * goes;
            foreach (Drowned other in all)
            {
                if (other == this || !other.isActiveAndEnabled) continue;
                Vector3 apart = Footpath.Flat(to - other.transform.position);
                if (apart.sqrMagnitude < Elbows * Elbows && apart.sqrMagnitude > 0.0001f) to += apart.normalized * ((Elbows - apart.magnitude) * Mathf.Min(1f, 6f * dt));
            }
            transform.position = way.Keeps(Door.Holds(transform.position, to, dt), ground);
            Haste = Mathf.InverseLerp(WalksAt, HurriesAt, Speed);
            Stride = Mathf.Repeat(Stride + goes / (Mathf.Lerp(WalkStride, HurryStride, Haste) * transform.lossyScale.y), 1f); // long legs take long steps
        }

        void Face(Vector3 point, float degreesPerSecond)
        {
            Vector3 there = Footpath.Flat(point - transform.position);
            if (there.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(there), degreesPerSecond * dt);
        }

        bool CanTouchHer()
        {
            if (prey == null || sated > 0f) return false;
            if (prey.parent != null && prey.GetComponentInParent<Vehicle>() is Vehicle hers && hers.InReach(transform.position)) return true;
            Vector3 there = prey.position - transform.position;
            return Mathf.Abs(there.y) < SameFloor && Footpath.Flat(there).magnitude < ArmsLength && !Door.Between(transform.position, prey.position);
        }

        void Hear(WorldSound sound)
        {
            if (Dead || sound.Echo || Taking || sated > 0f || sound.Carry <= 0f) return;
            if (!sound.FromTape && Array.IndexOf(deafTo, sound.Cue) >= 0) return;
            float loud = 1f - Vector3.Distance(sound.Position, transform.position) / (sound.Carry * WorldSound.Air * Keen * ears);
            if (loud < Least || loud < attention * 0.85f) return;
            attention = loud;
            Goal = sound.Position;
            wakes = KeepsGoing;
            wants = Mathf.Lerp(Slowest, Fastest, loud) * legs;
        }

        public bool There => !Dead;

        public bool Rammed(Blow blow)
        {
            Struck(blow);
            return true;
        }

        /// <summary>It is mud and water, and something that holds them together. Fists only push it.</summary>
        public void Struck(Blow blow)
        {
            if (Taking || Dead) return;
            Vector3 way = Footpath.Flat(blow.Way).normalized;
            bool unaware = !Moving && !Down && Vector3.Dot(way, transform.forward) > FromBehind;
            float hurts = blow.With == Means.Fist ? 0f : blow.Power / skin;
            if (blow.With == Means.Edge && unaware) life = Hunted ? life - hurts * 3f : 0f;
            else life -= hurts;
            if (Hunted && life > 0f)
            {
                // One like that is not knocked down by every shot, or it would never get up again.
                Goal = prey.position;
                attention = 1f;
                wakes = KeepsGoing;
                wants = Fastest * legs;
                if ((felt += hurts) < Falters) return;
                felt = 0f;
            }
            float stays = StaysDown * Mathf.Min(blow.Power, Hunted ? 1.2f : float.MaxValue);
            if (!Down || down < stays - 0.15f) Throw(way, FallsBack * 0.25f + blow.Push, stays);
            if (life <= 0f) End();
        }

        void End()
        {
            Dead = true;
            wakes = 0f;
            all.Remove(this);
            Hunters.Rests(this);
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
            Died?.Invoke(this);
            Mortals.End(this);
            Bounty.Tell(Quarry.Drowned, transform.position);
        }

        public void Gone()
        {
            Dead = true;
            gameObject.SetActive(false);
        }

        /// <summary>It has come up out of the lake, and stands here now.</summary>
        public void ComesUp(Vector3 at, Quaternion facing)
        {
            home = at;
            facedHome = facing;
            sated = down = 0f;
            LetGo();
        }

        public void LetGo()
        {
            if (struggle != null) struggle.Over();
            struggle = null;
            if (Dead) return;
            taking = wakes = Speed = attention = 0f;
            way.Forget();
            transform.SetPositionAndRotation(home, facedHome);
        }
    }
}
