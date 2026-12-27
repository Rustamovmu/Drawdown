using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Moves the player. Knows nothing about input devices, so tests and cutscenes can drive it too.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        /// <summary>What takes all of her: while it lasts, nobody steers her.</summary>
        public enum Act { None, Climbing, Dodging, Down }

        const float GroundStickVelocity = -2f;
        const float SurfaceProbeDistance = 0.4f;
        const float AimTurn = 600f;                         // degrees a second
        const float SteersInTheAir = 0.3f;                  // of what she can do with a foot on the ground
        const float StillGrounded = 0.12f;                  // seconds after the edge in which she can still jump
        const float DodgeSeconds = 0.62f, DodgeRests = 0.45f, SlipsUntil = 0.8f;
        const float DownSeconds = 2.1f, SlidesFor = 0.7f;
        const float SamePlace = 0.5f;                       // metres: further than that and somebody has moved her

        // How she is hindered by a hurt leg: not at all, limping, hardly walking. Metres a second.
        static readonly float[] LimpWalks = { 99f, 1.5f, 1.06f }, LimpRuns = { 99f, 3.4f, 2.45f };

        [SerializeField] MovementSettings settings = new MovementSettings();
        [SerializeField] LayerMask obstacleMask = Physics.DefaultRaycastLayers;

        readonly Collider[] overlaps = new Collider[8];
        CharacterController controller;
        Vector3 horizontalVelocity, thrown;
        float verticalVelocity, highest, sinceGround, inAct, planted, sinceDodge = 99f;
        Ledge ledge;
        Vector3 climbedFrom, last;
        bool setDown = true;                                // and not come down by herself, so nobody hears it

        public Stance Stance { get; private set; } = Stance.Standing;
        public float Speed { get; private set; }
        public float NoiseRadius { get; private set; }
        public Surface Underfoot { get; private set; } = Surface.Road;
        /// <summary>While she aims she looks this way (degrees), wherever she walks.</summary>
        public float? Facing { get; set; }
        /// <summary>0 for a walk, 1 for a jog: how far a stick is pushed. Keys know nothing in between.</summary>
        public float Brisk { get; set; }
        /// <summary>Which way she goes, as she sees it: 0 is ahead, 90 to her right.</summary>
        public float Heading { get; private set; }

        public Act Doing { get; private set; }
        /// <summary>0 to 1 through climbing, dodging or lying there.</summary>
        public float Share => Doing == Act.Climbing ? Mathf.Clamp01(inAct / ledge.Seconds) : Doing == Act.Dodging ? Mathf.Clamp01(inAct / DodgeSeconds) : Doing == Act.Down ? Mathf.Clamp01(inAct / DownSeconds) : 0f;
        /// <summary>Neither foot is on anything.</summary>
        public bool Airborne { get; private set; }
        /// <summary>Whatever reaches for her just now misses her.</summary>
        public bool Slips => Doing == Act.Dodging && Share < SlipsUntil;
        /// <summary>0 when her legs are well, 1 when she limps, 2 when she can hardly walk.</summary>
        public int Limp { get; set; }
        /// <summary>Metres a second she can manage at most, when she is out of breath.</summary>
        public float Fastest { get; set; } = float.MaxValue;

        /// <summary>She is down again, after falling this many metres.</summary>
        public event Action<float> Landed;
        /// <summary>She has left the ground on purpose, or begun to climb or to dodge.</summary>
        public event Action<Act> Began;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.radius = settings.radius;
            controller.stepOffset = 0.3f;
            ApplyHeight(settings.standingHeight);
            highest = transform.position.y;
        }

        void OnEnable() => Forest.Walkers.Add(transform);
        void OnDisable() => Forest.Walkers.Remove(transform);

        public void Tick(Vector2 move, bool run, bool crouch, float cameraYaw, float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (Doing == Act.Climbing && !Climb(deltaTime)) return;
            inAct += deltaTime;
            if (Doing == Act.Dodging && inAct >= DodgeSeconds || Doing == Act.Down && inAct >= DownSeconds) Finish();

            UpdateStance(Doing == Act.Dodging || crouch && Doing == Act.None);

            planted -= deltaTime;
            sinceDodge += deltaTime;
            Vector2 input = Doing != Act.None || planted > 0f ? Vector2.zero : Vector2.ClampMagnitude(move, 1f);
            Vector3 direction = Quaternion.Euler(0f, cameraYaw, 0f) * new Vector3(input.x, 0f, input.y);
            if (Doing == Act.Dodging) horizontalVelocity = thrown * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(0.45f, 1f, Share));
            else if (Doing == Act.Down) horizontalVelocity = thrown * Mathf.Clamp01(1f - inAct / SlidesFor);
            else horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, direction * TargetSpeed(run, direction), settings.acceleration * (Airborne ? SteersInTheAir : 1f) * deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = GroundStickVelocity;
            verticalVelocity += settings.gravity * deltaTime;

            Vector3 before = transform.position;
            CollisionFlags touched = controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * deltaTime);
            if ((touched & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            Underfoot = SurfaceUnderfoot();
            Touch(deltaTime);

            // Measured from real movement, so pushing against a wall is silent.
            Vector3 moved = transform.position - before;
            moved.y = 0f;
            Speed = moved.magnitude / deltaTime;
            NoiseRadius = controller.isGrounded ? NoiseModel.Radius(Speed, Stance, Underfoot) : 0f;

            if (Doing != Act.None) return;
            if (Facing.HasValue) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, Facing.Value, 0f), AimTurn * deltaTime);
            else if (direction.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.LookRotation(direction), settings.turnDegreesPerSecond * deltaTime);
            }
            Heading = horizontalVelocity.sqrMagnitude > 0.01f ? Vector3.SignedAngle(transform.forward, horizontalVelocity, Vector3.up) : 0f;
        }

        /// <summary>She sits down in something, or is put somewhere: whatever she was in the middle of is over.</summary>
        public void Rest()
        {
            if (Doing != Act.None) Finish();
            UpdateStance(false);
            horizontalVelocity = Vector3.zero;
            verticalVelocity = Speed = NoiseRadius = planted = sinceGround = 0f;
            Airborne = false;
            setDown = true;
            highest = transform.position.y;
        }

        /// <summary>For so many seconds she stands on one leg, or puts all her weight behind something.</summary>
        public void Plant(float seconds) => planted = seconds;

        // ---- off the ground ----

        /// <summary>Over what is in front of her, or up onto it, or simply up. False if she can do neither just now.</summary>
        public bool Jump()
        {
            if (Doing != Act.None || Airborne || Stance == Stance.Crouching || planted > 0f) return false;
            if (Limp < 2 && Ledge.Find(transform, settings, obstacleMask, out ledge))
            {
                climbedFrom = last = transform.position;
                controller.enabled = false;
                horizontalVelocity = Vector3.zero;
                verticalVelocity = 0f;
                Begin(Act.Climbing);
                return true;
            }
            if (Limp == 2) return false;
            verticalVelocity = Mathf.Sqrt(-2f * settings.gravity * settings.jumpHeight);
            Airborne = true;
            setDown = false;
            highest = transform.position.y;
            Began?.Invoke(Act.None);
            return true;
        }

        /// <summary>True as soon as she stands on her own feet again.</summary>
        bool Climb(float deltaTime)
        {
            if (Vector3.Distance(transform.position, last) > SamePlace) // somebody has taken her away from there
            {
                Finish();
                return true;
            }
            inAct += deltaTime;
            float share = Share;
            transform.position = last = ledge.At(climbedFrom, share);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ledge.Ahead), settings.turnDegreesPerSecond * deltaTime);
            Speed = NoiseRadius = 0f;
            if (share < 1f) return false;
            Finish();
            highest = transform.position.y;
            UpdateStance(ledge.Low);
            return true;
        }

        void Touch(float deltaTime)
        {
            float y = transform.position.y;
            if (controller.isGrounded)
            {
                if (Airborne && !setDown || highest - y > 1f) Landed?.Invoke(Mathf.Max(0f, highest - y));
                Airborne = setDown = false;
                sinceGround = 0f;
                highest = y;
                return;
            }
            sinceGround += deltaTime;
            highest = Mathf.Max(highest, y);
            if (sinceGround > StillGrounded) Airborne = true;
        }

        // ---- out of the way ----

        /// <summary>A roll the way she is going, or backwards. For most of it nothing gets hold of her.</summary>
        public bool Dodge(Vector2 move, float cameraYaw)
        {
            if (Doing != Act.None || Airborne || Limp == 2 || sinceDodge < DodgeRests || planted > 0f) return false;
            Vector3 way = move.sqrMagnitude < 0.04f ? Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.back : Quaternion.Euler(0f, cameraYaw, 0f) * new Vector3(move.x, 0f, move.y).normalized;
            thrown = way * settings.dodgeSpeed;
            transform.rotation = Quaternion.LookRotation(way); // she rolls over her shoulder, so she always rolls ahead
            Begin(Act.Dodging);
            return true;
        }

        /// <summary>Something heavy has hit her. She flies, falls, and gets up again.</summary>
        public void KnockOver(Vector3 velocity)
        {
            if (Doing == Act.Climbing) Finish();
            thrown = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (thrown.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(-thrown); // she sees it coming, and lands on her back
            Begin(Act.Down);
        }

        void Begin(Act act)
        {
            Doing = act;
            inAct = 0f;
            Began?.Invoke(act);
        }

        void Finish()
        {
            if (Doing == Act.Climbing) controller.enabled = true;
            if (Doing == Act.Dodging) sinceDodge = 0f;
            Doing = Act.None;
            inAct = 0f;
        }

        float TargetSpeed(bool run, Vector3 direction)
        {
            if (Stance == Stance.Crouching) return settings.crouchSpeed;
            if (Facing.HasValue)
            {
                // Whoever shoots has to get out of the way as well. Nobody is as quick backwards as ahead.
                float off = direction == Vector3.zero ? 0f : Vector3.Angle(Quaternion.Euler(0f, Facing.Value, 0f) * Vector3.forward, direction) / 90f;
                float share = off < 1f ? Mathf.Lerp(1f, settings.sideways, off) : Mathf.Lerp(settings.sideways, settings.backwards, off - 1f);
                return share * Mathf.Min(run ? settings.aimHurrySpeed : settings.aimSpeed, run ? Mathf.Min(Fastest, LimpRuns[Limp]) : LimpWalks[Limp]);
            }
            float walks = Mathf.Lerp(settings.walkSpeed, Mathf.Min(settings.jogSpeed, Fastest), Brisk);
            return Mathf.Min(run ? settings.runSpeed : walks, run ? Mathf.Min(Fastest, LimpRuns[Limp]) : Mathf.Lerp(LimpWalks[Limp], LimpRuns[Limp], Brisk));
        }

        void UpdateStance(bool wantsCrouch)
        {
            if (wantsCrouch && Stance == Stance.Standing)
            {
                Stance = Stance.Crouching;
                ApplyHeight(settings.crouchingHeight);
            }
            else if (!wantsCrouch && Stance == Stance.Crouching && HasRoomToStand())
            {
                Stance = Stance.Standing;
                ApplyHeight(settings.standingHeight);
            }
        }

        void ApplyHeight(float height)
        {
            controller.height = height;
            controller.center = Vector3.up * (height * 0.5f);
        }

        bool HasRoomToStand()
        {
            float radius = settings.radius * 0.95f;
            Vector3 feet = transform.position;
            Vector3 bottom = feet + Vector3.up * (settings.crouchingHeight - radius);
            Vector3 top = feet + Vector3.up * (settings.standingHeight - radius);
            int count = Physics.OverlapCapsuleNonAlloc(
                bottom, top, radius, overlaps, obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!overlaps[i].transform.IsChildOf(transform)) return false;
            }
            return true;
        }

        Surface SurfaceUnderfoot()
        {
            // As wide as a foot, so a gap between boards does not count as the ground.
            // Starts inside our own capsule, which the cast ignores, and reaches just below the feet.
            float radius = settings.radius * 0.6f;
            Vector3 origin = transform.position + Vector3.up * (radius + 0.1f);
            if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, 0.1f + SurfaceProbeDistance,
                    obstacleMask, QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent(out SurfaceTag tag))
            {
                return tag.At(hit.point);
            }
            return Surface.Road;
        }
    }
}
