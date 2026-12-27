using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// One of the drowned dogs. It runs with the others and does what they do, until it is its turn to leap.
    /// If it misses, it lies on its side for a moment, and then nearly anything is enough.
    /// </summary>
    public class Hound : MonoBehaviour, ITakesAHit, IHoldsOn, IMortal, IRammed
    {
        public enum Mood { Away, Running, Circling, Crouching, Leaping, Holding, Sprawled, Dead }

        const float Runs = 7.6f, Trots = 3.9f, Quickens = 11f, Halts = 12f, Turns = 420f, Banks = 260f;  // she runs at 5
        const float Crouches = 0.55f, Leaps = 0.52f, Over = 1.5f, Highest = 0.55f;                       // seconds; metres further than where she stood
        const float Jaws = 0.8f, SameHeight = 0.75f;
        const float LiesFor = 1.5f, Slides = 2.2f, HoldsHer = 2.3f, KickedBack = 1.4f, LiesLonger = 2.2f;
        const float Bears = 1.5f, Enough = 1f, Elbows = 0.9f;                                            // blows on its feet, and one when it lies
        const float Slot = 32f;                                                                         // degrees round her ahead of where it is

        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        readonly Footpath way = new Footpath(true);
        Pack pack;
        Struggle struggle;
        Vector3 leaps;
        const float Falters = 0.35f;
        float dt, inMood, lasts, life, far, slides, felt;
        int round = 1;
        bool bit;

        public Mood Now { get; private set; } = Mood.Away;
        public bool Dead => Now == Mood.Dead;
        public Vector3 At => transform.position;
        public float Speed { get; private set; }
        /// <summary>How far through what it does now: 0 to 1.</summary>
        public float Share => lasts > 0f ? Mathf.Clamp01(inMood / lasts) : 0f;
        /// <summary>Metres its feet are off the ground.</summary>
        public float Height => Now == Mood.Leaping ? Highest * 4f * Share * (1f - Share) : 0f;
        public Transform Prey => pack != null ? pack.Prey : null;
        /// <summary>It has a turn: she must not be bitten by two at once.</summary>
        public bool HasATurn => Now == Mood.Crouching || Now == Mood.Leaping || Now == Mood.Holding;
        /// <summary>Which way the last blow went, and how many there have been.</summary>
        public Vector3 Pushed { get; private set; }
        public int Blows { get; private set; }

        /// <summary>It has gone down for good.</summary>
        public event Action<Hound> Died;

        internal void Joins(Pack others) => pack = others;

        /// <summary>So many times what others of its kind can bear.</summary>
        internal float Skin { get; set; } = 1f;
        internal float Life => Dead ? 0f : Mathf.Clamp01(life / Bears);

        /// <summary>It is there, a long way off.</summary>
        internal void Comes(Vector3 at, int side)
        {
            ground &= ~(1 << Townsperson.Layer);
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(Footpath.Flat(pack.Prey.position - at)));
            life = Bears;
            round = side;
            Speed = 0f;
            way.Forget();
            gameObject.SetActive(true);
            foreach (Collider part in GetComponentsInChildren<Collider>(true)) part.enabled = true;
            Turn(Mood.Running);
        }

        internal void Goes()
        {
            if (struggle != null) struggle.Over();
            struggle = null;
            Speed = 0f;
            if (Dead) return; // it lies where it fell
            Now = Mood.Away;
            gameObject.SetActive(false);
        }

        /// <summary>She is far away, and the next time there is nothing there.</summary>
        internal void Rots() => gameObject.SetActive(false);

        public void Gone()
        {
            Now = Mood.Dead;
            gameObject.SetActive(false);
        }

        void Turn(Mood mood, float seconds = 0f)
        {
            Now = mood;
            inMood = 0f;
            lasts = seconds;
        }

        internal void Tick(float deltaTime)
        {
            dt = deltaTime;
            inMood += dt;
            Vector3 her = pack.Prey.position, there = Footpath.Flat(her - transform.position);
            switch (Now)
            {
                case Mood.Running:
                case Mood.Circling:
                    if (pack.Now == Pack.Mood.Howling) Stop();
                    else if (pack.Now == Pack.Mood.Leaving) Go(transform.position - there.normalized * 12f, Runs);
                    else Round(her, there);
                    return;
                case Mood.Crouching:
                    Stop();
                    Face(there, Turns);
                    if (inMood >= lasts) Leap(there);
                    return;
                case Mood.Leaping:
                    Fly(there);
                    return;
                case Mood.Holding:
                    Face(there, Turns);
                    if (inMood >= lasts) Have();
                    return;
                case Mood.Sprawled:
                    slides = Mathf.MoveTowards(slides, 0f, Slides * 2f * dt);
                    if (slides > 0f) transform.position = Footpath.OnGround(Door.Holds(transform.position, transform.position + Pushed * (slides * dt), 0f), ground, true);
                    if (inMood >= lasts) Turn(Mood.Circling);
                    return;
            }
        }

        // ---- round her ----

        void Round(Vector3 her, Vector3 there)
        {
            float away = there.magnitude, wide = pack.Wide;
            if (away > wide + 3.5f)
            {
                Now = Mood.Running;
                Go(her, Runs);
                return;
            }
            Now = Mood.Circling;
            Vector3 out_ = away > 0.1f ? -there / away : transform.right;
            Vector3 next = her + Quaternion.Euler(0f, Slot * round, 0f) * out_ * wide;
            next.y = transform.position.y;
            Vector3 was = transform.position;
            Go(next, pack.CannotReachHer ? Trots * 0.8f : Trots);
            if ((transform.position - was).sqrMagnitude < 0.0001f && Speed > 1f) round = -round; // a wall: back the other way
            if (pack.MayLeap(this, away) && WayIsClear(her)) Turn(Mood.Crouching, Crouches);
        }

        /// <summary>No wall and no car between them.</summary>
        bool WayIsClear(Vector3 her)
        {
            Vector3 from = transform.position + Vector3.up * 0.6f, way_ = her + Vector3.up * 0.6f - from;
            return !Door.Between(transform.position, her) && (!Physics.SphereCast(from, 0.2f, way_.normalized, out RaycastHit hit, way_.magnitude, ground, QueryTriggerInteraction.Ignore) || hit.collider.transform.IsChildOf(pack.Prey));
        }

        void Go(Vector3 to, float pace)
        {
            Speed = Mathf.MoveTowards(Speed, pace, Quickens * dt);
            Vector3 ahead = Footpath.Flat((Now == Mood.Running ? way.Next(transform.position, to) : to) - transform.position);
            if (ahead.sqrMagnitude < 0.0001f) return;
            Face(ahead, Speed > Trots + 1f ? Banks : Turns);
            Vector3 next = transform.position + transform.forward * (Speed * Mathf.Clamp01(0.25f + Vector3.Dot(transform.forward, ahead.normalized)) * dt);
            foreach (Hound other in pack.Out)
            {
                if (other == this || other.Dead) continue;
                Vector3 apart = Footpath.Flat(next - other.transform.position);
                if (apart.sqrMagnitude < Elbows * Elbows && apart.sqrMagnitude > 0.0001f) next += apart.normalized * ((Elbows - apart.magnitude) * Mathf.Min(1f, 6f * dt));
            }
            transform.position = way.Keeps(Door.Holds(transform.position, next, dt * 0.5f), ground);
        }

        void Stop() => Speed = Mathf.MoveTowards(Speed, 0f, Halts * dt);

        void Face(Vector3 there, float degreesPerSecond)
        {
            if (there.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(there), degreesPerSecond * dt);
        }

        // ---- its turn ----

        void Leap(Vector3 there)
        {
            if (pack.CannotReachHer)
            {
                Turn(Mood.Circling);
                return;
            }
            leaps = there.normalized;
            far = there.magnitude + Over;
            transform.rotation = Quaternion.LookRotation(leaps);
            bit = false;
            Turn(Mood.Leaping, Leaps);
        }

        void Fly(Vector3 there)
        {
            Speed = far / Leaps;
            transform.position = Footpath.OnGround(Door.Holds(transform.position, transform.position + leaps * (Speed * dt), 0f), ground, true);
            there = pack.Prey.position - transform.position;
            if (!bit && Mathf.Abs(there.y) < SameHeight && Footpath.Flat(there).magnitude < Jaws && !Door.Between(transform.position, pack.Prey.position)) Bite();
            if (Now != Mood.Leaping || inMood < lasts) return;
            // It has missed her, and its legs go from under it.
            Pushed = leaps;
            slides = Slides;
            Speed = 0f;
            Turn(Mood.Sprawled, LiesFor);
        }

        void Bite()
        {
            bit = true;
            if (!pack.Prey.TryGetComponent(out Struggle hers))
            {
                Have();
                return;
            }
            if (!hers.Seize(this)) return; // she has thrown herself out of the way
            struggle = hers;
            Speed = 0f;
            transform.position = Footpath.OnGround(pack.Prey.position - leaps * Jaws, ground, true);
            Turn(Mood.Holding, HoldsHer);
            if (pack.Prey.TryGetComponent(out Wounds wounds) && !wounds.Hurt(1)) Have();
        }

        void Have()
        {
            if (struggle != null) struggle.Over();
            struggle = null;
            Turn(Mood.Holding, 99f);
            pack.Has();
        }

        public void ShakenOff()
        {
            struggle = null;
            Fall(Footpath.Flat(transform.position - pack.Prey.position).normalized, KickedBack, LiesLonger);
        }

        void Fall(Vector3 to, float metres, float seconds)
        {
            Blows++;
            Pushed = to;
            slides = Mathf.Sqrt(4f * Slides * metres);
            Speed = 0f;
            Turn(Mood.Sprawled, seconds);
        }

        // ---- it is hit ----

        public bool There => !Dead && Now != Mood.Away;

        public bool Rammed(Blow blow)
        {
            Struck(blow);
            return true;
        }

        public void Struck(Blow blow)
        {
            if (Dead || Now == Mood.Away) return;
            bool lies = Now == Mood.Sprawled;
            Vector3 push = Footpath.Flat(blow.Way).normalized;
            float hurts = blow.With == Means.Fist ? 0f : blow.Power / Skin;
            if (lies && blow.Power >= Enough) life = Skin > 1f ? life - hurts * 1.5f : 0f;
            else life -= hurts;
            if (life > 0f && Skin > 1f && (felt += hurts) < Falters && Now != Mood.Leaping && Now != Mood.Holding) return;
            felt = 0f;
            if (life > 0f)
            {
                if (Now == Mood.Holding) struggle?.Over();
                struggle = null;
                Fall(push, 0.3f + blow.Push, 0.9f);
                return;
            }
            if (struggle != null) struggle.Over();
            struggle = null;
            Blows++;
            Pushed = push;
            Speed = 0f;
            Turn(Mood.Dead);
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
            Died?.Invoke(this);
            pack.Lost();
            Mortals.End(this);
            Bounty.Tell(Quarry.Hound, transform.position);
        }
    }
}
