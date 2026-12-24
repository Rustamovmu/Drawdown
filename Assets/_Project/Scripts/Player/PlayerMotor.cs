using UnityEngine;

namespace Drawdown
{
    /// <summary>Moves the player. Knows nothing about input devices, so tests and cutscenes can drive it too.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        const float GroundStickVelocity = -2f;
        const float SurfaceProbeDistance = 0.4f;
        const float AimTurn = 600f; // degrees a second

        [SerializeField] MovementSettings settings = new MovementSettings();
        [SerializeField] LayerMask obstacleMask = Physics.DefaultRaycastLayers;

        readonly Collider[] overlaps = new Collider[8];
        CharacterController controller;
        Vector3 horizontalVelocity;
        float verticalVelocity;

        public Stance Stance { get; private set; } = Stance.Standing;
        public float Speed { get; private set; }
        public float NoiseRadius { get; private set; }
        public Surface Underfoot { get; private set; } = Surface.Road;
        /// <summary>While she aims she looks this way (degrees), wherever she walks.</summary>
        public float? Facing { get; set; }
        /// <summary>Which way she goes, as she sees it: 0 is ahead, 90 to her right.</summary>
        public float Heading { get; private set; }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.radius = settings.radius;
            controller.stepOffset = 0.3f;
            ApplyHeight(settings.standingHeight);
        }

        void OnEnable() => Forest.Walkers.Add(transform);
        void OnDisable() => Forest.Walkers.Remove(transform);

        public void Tick(Vector2 move, bool run, bool crouch, float cameraYaw, float deltaTime)
        {
            if (deltaTime <= 0f) return;

            UpdateStance(crouch);

            Vector2 input = Vector2.ClampMagnitude(move, 1f);
            Vector3 direction = Quaternion.Euler(0f, cameraYaw, 0f) * new Vector3(input.x, 0f, input.y);
            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity, direction * TargetSpeed(run), settings.acceleration * deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = GroundStickVelocity;
            verticalVelocity += settings.gravity * deltaTime;

            Vector3 before = transform.position;
            controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * deltaTime);

            // Measured from real movement, so pushing against a wall is silent.
            Vector3 moved = transform.position - before;
            moved.y = 0f;
            Speed = moved.magnitude / deltaTime;
            Underfoot = SurfaceUnderfoot();
            NoiseRadius = controller.isGrounded ? NoiseModel.Radius(Speed, Stance, Underfoot) : 0f;

            if (Facing.HasValue) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, Facing.Value, 0f), AimTurn * deltaTime);
            else if (direction.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.LookRotation(direction), settings.turnDegreesPerSecond * deltaTime);
            }
            Heading = horizontalVelocity.sqrMagnitude > 0.01f ? Vector3.SignedAngle(transform.forward, horizontalVelocity, Vector3.up) : 0f;
        }

        /// <summary>She sits down in something: from now on that moves her.</summary>
        public void Rest()
        {
            UpdateStance(false);
            horizontalVelocity = Vector3.zero;
            verticalVelocity = Speed = NoiseRadius = 0f;
        }

        float TargetSpeed(bool run)
        {
            if (Stance == Stance.Crouching) return settings.crouchSpeed;
            return run && !Facing.HasValue ? settings.runSpeed : settings.walkSpeed;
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
