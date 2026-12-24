using UnityEngine;

namespace Drawdown
{
    /// <summary>Quick, nearly silent, and hard work uphill. It is steered like a real one: the faster it goes, the more it leans.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class Bicycle : Vehicle
    {
        const float Easy = 6.2f, Hard = 9.2f, Backwards = 0.9f;
        const float Kick = 2.6f, HardKick = 3.4f, Brake = 6.5f, Rolling = 0.28f;
        const float Wheelbase = 1.02f, WheelRadius = 0.305f, Gearing = 2.3f;
        const float LockSlow = 38f, LockFast = 7f, SteeringSpeed = 130f, MostLean = 32f;
        const float StandLean = 7f;                 // to the left, onto its stand
        const float Gravity = -20f, Pitching = 9f;

        [SerializeField] Transform front, rear, handlebars, crank;
        [SerializeField] Transform[] pedals = new Transform[0];
        [SerializeField] Vector3 steeringAxis = new Vector3(0f, 0.936f, -0.351f);
        [SerializeField] GameObject beam;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        CharacterController body;
        float steer, pedal, angle, speed, falling, lean, pitch, yaw, turning, spin, cranked;
        bool hard;
        Quaternion barsAtRest = Quaternion.identity, crankAtRest = Quaternion.identity, frontAtRest = Quaternion.identity, rearAtRest = Quaternion.identity;

        public override float Speed => speed;
        public override float SafeToLeave => 3.5f;
        /// <summary>Degrees to the right.</summary>
        public float LeaningBy => lean;
        /// <summary>How far the cranks have gone round, in degrees.</summary>
        public float Cranked => cranked;
        /// <summary>1 while her legs push, 0 while it runs by itself.</summary>
        public float Pushing { get; private set; }
        public Surface Underneath { get; private set; }

        public override float NoiseRadius => Occupied ? Mathf.Abs(speed) * (Underneath == Surface.Gravel || Underneath == Surface.Leaves ? 0.75f : 0.4f) : 0f;

        void Awake()
        {
            ground &= ~(1 << Townsperson.Layer);
            body = GetComponent<CharacterController>();
            body.radius = 0.3f;
            body.height = 1.5f;
            body.center = Vector3.up * 0.78f;
            body.stepOffset = 0.25f;
            body.slopeLimit = 42f;
            body.minMoveDistance = 0f; // or it could never pull away
            yaw = transform.eulerAngles.y;
            lean = -StandLean;
            if (handlebars != null) barsAtRest = handlebars.localRotation;
            if (crank != null) crankAtRest = crank.localRotation;
            if (front != null) frontAtRest = front.localRotation;
            if (rear != null) rearAtRest = rear.localRotation;
            if (beam != null) beam.SetActive(false);
            Pose(0f);
        }

        public override void Drive(float steering, float pushing, bool allHerStrength)
        {
            steer = Mathf.Clamp(steering, -1f, 1f);
            pedal = Mathf.Clamp(pushing, -1f, 1f);
            hard = allHerStrength;
        }

        public override void GetIn()
        {
            base.GetIn();
            yaw = transform.eulerAngles.y;
            if (beam != null) beam.SetActive(true);
        }

        public override void GetOut()
        {
            base.GetOut();
            speed = 0f;
            if (beam != null) beam.SetActive(false);
        }

        void Update() => Step(Time.deltaTime);

        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f || !body.enabled) return;
            if (!Occupied)
            {
                if (Mathf.Abs(lean + StandLean) < 0.05f) return;
                lean = Mathf.MoveTowards(lean, -StandLean, 40f * deltaTime);
                Pose(deltaTime);
                return;
            }

            Push(deltaTime);
            float pace = Mathf.Abs(speed);
            angle = Mathf.MoveTowards(angle, steer * Mathf.Lerp(LockSlow, LockFast, Mathf.Clamp01(pace / Hard)), SteeringSpeed * deltaTime);
            turning = speed / Wheelbase * Mathf.Tan(angle * Mathf.Deg2Rad);
            yaw += turning * Mathf.Rad2Deg * deltaTime;
            float wanted = Mathf.Clamp(Mathf.Atan(speed * turning / 9.81f) * Mathf.Rad2Deg, -MostLean, MostLean);
            if (pace < 0.4f) wanted = -StandLean; // she has a foot on the ground
            lean = Mathf.Lerp(lean, wanted, 1f - Mathf.Exp(-7f * deltaTime));

            Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, before = transform.position;
            falling = body.isGrounded && falling < 0f ? -2f : falling + Gravity * deltaTime;
            body.Move((ahead * speed + Vector3.up * falling) * deltaTime);
            Vector3 gone = transform.position - before;
            gone.y = 0f;
            float really = Vector3.Dot(gone, ahead) / deltaTime;
            if (Mathf.Abs(really) < Mathf.Abs(speed) * 0.7f) speed = really; // something is in the way

            spin += speed * deltaTime / WheelRadius * Mathf.Rad2Deg;
            if (Pushing > 0f) cranked += Mathf.Max(speed, 0.8f) * deltaTime / WheelRadius * Mathf.Rad2Deg / Gearing;
            Lie(ahead, deltaTime);
            Pose(deltaTime);
            BeHeard(deltaTime);
        }

        void Push(float deltaTime)
        {
            float hill = -9.81f * Mathf.Sin(pitch * Mathf.Deg2Rad);
            bool forwards = pedal > 0f && speed > -0.3f;
            Pushing = forwards ? pedal : 0f;
            float soft = Underneath == Surface.Road || Underneath == Surface.Wood ? 1f : Underneath == Surface.Gravel ? 0.85f : 0.66f;
            if (forwards)
            {
                float limit = (hard ? Hard : Easy) * soft;
                speed += (hard ? HardKick : Kick) * pedal * Mathf.Clamp01((limit - speed) / 3.5f) * deltaTime;
                if (speed > limit) speed = Mathf.MoveTowards(speed, limit, (0.6f + 0.02f * (speed * speed - limit * limit)) * deltaTime);
            }
            else if (pedal < 0f && speed > 0.05f) speed = Mathf.MoveTowards(speed, 0f, Brake * deltaTime);
            else if (pedal < 0f) speed = Mathf.MoveTowards(speed, -Backwards, 1.5f * deltaTime);
            if (pedal >= 0f || speed > 0.05f) speed += hill * deltaTime;
            if (pedal == 0f) speed = Mathf.MoveTowards(speed, 0f, (Mathf.Abs(speed) < 0.6f ? 2.4f : Rolling / soft) * deltaTime);
        }

        /// <summary>Both wheels on the ground: that is how steep it is here.</summary>
        void Lie(Vector3 ahead, float deltaTime)
        {
            Vector3 at = transform.position + Vector3.up * 0.7f;
            float wanted = 0f;
            if (Physics.Raycast(at + ahead * 0.51f, Vector3.down, out RaycastHit f, 1.7f, ground, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(at - ahead * 0.51f, Vector3.down, out RaycastHit r, 1.7f, ground, QueryTriggerInteraction.Ignore)
                && !f.transform.IsChildOf(transform) && !r.transform.IsChildOf(transform))
            {
                wanted = Mathf.Atan2(f.point.y - r.point.y, Wheelbase) * Mathf.Rad2Deg;
                Underneath = r.collider.TryGetComponent(out SurfaceTag tag) ? tag.At(r.point) : Surface.Road;
            }
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(wanted, -35f, 35f), 1f - Mathf.Exp(-Pitching * deltaTime));
        }

        void Pose(float deltaTime)
        {
            transform.rotation = Quaternion.Euler(-pitch, yaw, -lean);
            if (front != null) front.localRotation = Quaternion.AngleAxis(Mathf.Repeat(spin, 360f), Vector3.right) * frontAtRest;
            if (rear != null) rear.localRotation = Quaternion.AngleAxis(Mathf.Repeat(spin, 360f), Vector3.right) * rearAtRest;
            if (handlebars != null) handlebars.localRotation = Quaternion.AngleAxis(Occupied ? angle : -14f, steeringAxis) * barsAtRest;
            if (crank == null) return;
            Quaternion round = Quaternion.AngleAxis(Mathf.Repeat(cranked, 360f), Vector3.right);
            crank.localRotation = round * crankAtRest;
            foreach (Transform one in pedals) one.rotation = transform.rotation; // pedals stay level
        }
    }
}
