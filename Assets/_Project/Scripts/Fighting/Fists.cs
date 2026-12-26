using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>What she can do with nothing in her hands: a left, a right, a hook, and a kick. None of it kills anything, but it makes room.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Fists : MonoBehaviour
    {
        public enum Move { Jab, Cross, Hook, Kick }

        readonly struct Nature
        {
            public readonly float Seconds, Lands, Reach, High, Power, Push, Costs;

            public Nature(float seconds, float lands, float reach, float high, float power, float push, float costs)
            {
                Seconds = seconds;
                Lands = lands;
                Reach = reach;
                High = high;
                Power = power;
                Push = push;
                Costs = costs;
            }
        }

        static readonly Nature[] Natures =
        {
            //         seconds lands  reach  high   power push  breath
            new Nature(0.42f,  0.17f, 1.05f, 1.28f, 0.5f, 0.1f, 0.02f),
            new Nature(0.50f,  0.21f, 1.10f, 1.28f, 0.7f, 0.2f, 0.03f),
            new Nature(0.66f,  0.27f, 1.05f, 1.25f, 1.1f, 0.6f, 0.05f),
            new Nature(0.80f,  0.30f, 1.35f, 0.95f, 1.3f, 1.7f, 0.07f),
        };

        const float TurnsBy = 65f, Notices = 2.1f;          // degrees and metres: whoever is as close as that, she turns to
        const float Wide = 0.38f, GoesOn = 0.75f;           // metres; seconds after a punch in which the next one belongs to it
        const float KeepsGuard = 1.8f, PunchCarry = 7f, KickCarry = 11f, Shoves = 26f;

        [SerializeField] SoundCue thud;
        [SerializeField] RecorderCarrier carrier;
        [Tooltip("Where the recorder hangs while she needs both her hands.")]
        [SerializeField] Transform belt;

        static readonly Collider[] around = new Collider[24];
        PlayerMotor motor;
        Breath breath;
        Struggle struggle;
        Armed armed;
        Rider rider;
        Move now;
        float since = 99f, guard;
        bool landed = true, stowed;
        float? yaw;

        /// <summary>What she is doing with them, and how far through it she is, from 0 to 1.</summary>
        public Move Now => now;
        public float Share => Busy ? since / Natures[(int)now].Seconds : -1f;
        /// <summary>How far through it is when it hits.</summary>
        public float LandsAt => Natures[(int)now].Lands / Natures[(int)now].Seconds;
        public bool Busy => since < Natures[(int)now].Seconds;
        /// <summary>Her hands are up.</summary>
        public bool OnGuard => guard > 0f;
        /// <summary>While she strikes she looks this way.</summary>
        public float? Faces => Busy ? yaw : null;

        /// <summary>After a left and a right a kick would come next, for whoever has only one button for all of it.</summary>
        public bool KickComesNext => now == Move.Cross && since <= Natures[(int)now].Seconds + GoesOn && motor.Limp < 2 && motor.Stance != Stance.Crouching && (armed == null || armed.InHand == null);

        public event Action<Move> Threw;
        /// <summary>It has hit something: where, and whether that was alive in its way.</summary>
        public event Action<Move, Vector3, bool> Landed;

        public void Configure(SoundCue cue, RecorderCarrier recorder = null, Transform hangsRecorderHere = null)
        {
            thud = cue;
            carrier = recorder;
            belt = hangsRecorderHere;
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            breath = GetComponent<Breath>();
            struggle = GetComponent<Struggle>();
            armed = GetComponent<Armed>();
            rider = GetComponent<Rider>();
        }

        // ---- throwing them ----

        /// <param name="towards">Which way the player looks, in degrees. Without it she strikes straight ahead of her.</param>
        public bool Punch(float? towards = null)
        {
            if (armed != null && armed.InHand != null) return false;
            Move next = since > Natures[(int)now].Seconds + GoesOn || now >= Move.Hook ? Move.Jab : now + 1;
            return Throw(next, towards);
        }

        public bool Kick(float? towards = null) => Throw(Move.Kick, towards);

        bool Throw(Move move, float? towards)
        {
            if (Busy || motor.Airborne || motor.Doing != PlayerMotor.Act.None || motor.Stance == Stance.Crouching) return false;
            if (struggle != null && struggle.Held || rider != null && rider.Riding != null || armed != null && (armed.Swing >= 0f || armed.Loading)) return false;
            if (move == Move.Kick && motor.Limp == 2) return false;
            Vector3 ahead = Nearest(transform, towards.HasValue ? Quaternion.Euler(0f, towards.Value, 0f) * Vector3.forward : Flat(transform.forward), out bool somebody);
            Reach(move, ahead, out _, out bool friend, out _);
            if (friend) return false;
            now = move;
            since = 0f;
            landed = false;
            yaw = towards.HasValue || somebody ? Quaternion.LookRotation(ahead).eulerAngles.y : null;
            if (breath != null) breath.Costs(Natures[(int)move].Costs);
            motor.Plant(move == Move.Kick ? 0.55f : Natures[(int)move].Lands + 0.08f);
            if (move != Move.Kick) FreeHands();
            Threw?.Invoke(move);
            return true;
        }

        void FreeHands()
        {
            guard = KeepsGuard;
            if (stowed || carrier == null || !carrier.Holding) return;
            stowed = true;
            carrier.Stow(belt, withinReach: false);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            since += deltaTime;
            guard -= deltaTime;
            if (armed == null) motor.Facing = Faces; // otherwise that is for Armed to say
            if (!landed && since >= Natures[(int)now].Lands) Land();
            if (guard > 0f || !stowed) return;
            stowed = false;
            if (armed == null || armed.InHand == null) carrier.TakeAlong(); // or it stays on her belt until she puts the other thing away
        }

        // ---- and what they hit ----

        void Land()
        {
            landed = true;
            Nature can = Natures[(int)now];
            Vector3 ahead = yaw.HasValue ? Quaternion.Euler(0f, yaw.Value, 0f) * Vector3.forward : Flat(transform.forward);
            bool something = Reach(now, ahead, out Collider hit, out bool friend, out Vector3 at);
            if (friend || !something) return;
            var alive = hit.GetComponentInParent<ITakesAHit>();
            var blow = new Blow(at, ahead, can.Power, Means.Fist, can.Push);
            if (alive != null) alive.Struck(blow);
            else hit.GetComponentInParent<IBreaks>()?.Struck(blow);
            Rigidbody body = hit.attachedRigidbody;
            if (body != null && !body.isKinematic && !hit.isTrigger) body.AddForceAtPosition((ahead + Vector3.up * 0.25f) * (Shoves * can.Power), at, ForceMode.Impulse);
            Landed?.Invoke(now, at, alive != null);
            if (thud != null && thud.clips.Length > 0) WorldSound.Make(new WorldSound(thud, Random.Range(0, thud.clips.Length), at, now == Move.Kick ? KickCarry : PunchCarry));
        }

        /// <summary>Towards the closest thing that could feel it, if that is more or less where she means to strike.</summary>
        internal static Vector3 Nearest(Transform her, Vector3 ahead, out bool somebody)
        {
            somebody = false;
            Vector3 way = ahead;
            float best = Notices * Notices;
            int count = Physics.OverlapSphereNonAlloc(her.position + Vector3.up, Notices, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (around[i].transform.IsChildOf(her) || around[i].GetComponentInParent<ITakesAHit>() == null) continue;
                Vector3 there = Vector3.ProjectOnPlane(around[i].bounds.center - her.position, Vector3.up);
                if (there.sqrMagnitude >= best || there.sqrMagnitude < 0.01f || Vector3.Angle(ahead, there) > TurnsBy) continue;
                best = there.sqrMagnitude;
                way = there.normalized;
                somebody = true;
            }
            return way;
        }

        /// <summary>What is within reach that way: first whatever can feel it, then whatever is solid.</summary>
        bool Reach(Move move, Vector3 ahead, out Collider hit, out bool friend, out Vector3 at)
        {
            Nature can = Natures[(int)move];
            hit = null;
            friend = false;
            Vector3 from = transform.position + Vector3.up * can.High, end = from + ahead * (can.Reach - Wide);
            at = end;
            int count = Physics.OverlapCapsuleNonAlloc(from + ahead * Wide, end, Wide, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider one = around[i];
                if (one.transform.IsChildOf(transform)) continue;
                if (one.GetComponentInParent<ISpared>() != null) friend = true;
                bool feels = one.GetComponentInParent<ITakesAHit>() != null;
                if (one.isTrigger && !feels) continue;
                float away = (one.bounds.center - from).sqrMagnitude + (feels ? 0f : 10000f);
                if (away >= best) continue;
                best = away;
                hit = one;
            }
            if (hit != null) at = hit is MeshCollider mesh && !mesh.convex ? end : hit.ClosestPoint(from);
            return hit != null;
        }

        static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up).normalized;
    }
}
