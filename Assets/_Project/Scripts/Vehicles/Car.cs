using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A heavy old car on four springs. Each wheel is a ray that feels for the road, a spring, a damper,
    /// and a tyre that only holds as much as the weight on it allows.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Car : Vehicle
    {
        const float Travel = 0.30f, Bump = 0.14f;               // how far a wheel moves, and how much of that is above where it rests
        const float Damping = 0.42f, AntiRoll = 0.55f;
        const float TopSpeed = 25f, BackingSpeed = 5.5f;
        const float Pull = 5600f, Power = 82000f, Brakes = 13500f, Coasting = 420f;
        const float LockSlow = 35f, LockFast = 6.5f, SteeringSpeed = 95f;   // degrees
        const float Rolls = 0.35f;                              // how much of the tyre's push may lean the body over
        const float HandbrakeGrip = 0.5f;
        const float WheelTurns = 5f, ArmsTurn = 38f;             // the steering wheel for each degree on the road, and the most her hands follow
        const float IdleHeard = 13f, FullHeard = 48f;
        const float ParksAfter = 0.6f;
        const float Flickers = 1.1f;

        [SerializeField] Transform[] wheels = new Transform[0]; // front left, front right, back left, back right
        [SerializeField] float wheelRadius = 0.345f;
        [SerializeField] Transform steeringWheel;
        [Tooltip("Turns with the wheel, but only as far as arms can.")]
        [SerializeField] Transform hands;
        [Tooltip("Whatever is only there while somebody drives: the beams of the headlights.")]
        [SerializeField] GameObject beams;
        [SerializeField] Renderer headlights, taillights;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        class Wheel
        {
            public Vector3 Mount;
            public Quaternion Rest;
            public float Squeezed, Before, Load, Spin;
            public bool Down;
            public RaycastHit Road;
        }

        static readonly int Glow = Shader.PropertyToID("_Glow");

        Rigidbody body;
        Wheel[] on;
        Quaternion wheelAtRest, handsAtRest;
        MaterialPropertyBlock lit;
        float steer, pedal, angle, still, stiffness, damping, seenGlow = -1f, seenBrakes = -1f, dark;
        bool handbrake, parked;

        public Rigidbody Body => body;
        public Transform[] Wheels => wheels;
        public float WheelRadius => wheelRadius;
        public override float Speed => body == null || body.isKinematic ? 0f : Vector3.Dot(body.linearVelocity, transform.forward);
        public override float SafeToLeave => 2.5f;
        public override bool Lit => Occupied && dark <= 0f;

        public override void LightsOut(float seconds) => dark = Mathf.Max(dark, seconds);

        /// <summary>0 to 1: how hard the engine works.</summary>
        public float Effort { get; private set; }
        /// <summary>0 at rest, 1 where the engine will not turn faster. There are three gears.</summary>
        public float Revs { get; private set; }
        /// <summary>0 to 1: how much the tyres slide over the road.</summary>
        public float Sliding { get; private set; }
        /// <summary>What the back wheels stand on.</summary>
        public Surface Underneath { get; private set; }

        public override float NoiseRadius => Occupied ? Mathf.Lerp(IdleHeard, FullHeard, Mathf.Max(Effort, Mathf.Abs(Speed) / TopSpeed * 0.7f)) : 0f;

        public void Configure(Transform[] fourWheels, float radius, float kilos)
        {
            wheels = fourWheels;
            wheelRadius = radius;
            GetComponent<Rigidbody>().mass = kilos;
        }

        void Awake()
        {
            ground &= ~(1 << Townsperson.Layer);
            body = GetComponent<Rigidbody>();
            body.excludeLayers = 1 << Townsperson.Layer; // they jump aside; nobody is ever run over
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.angularDamping = 0.6f;
            Vector3 middle = Vector3.zero;
            on = new Wheel[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
            {
                on[i] = new Wheel { Mount = transform.InverseTransformPoint(wheels[i].position), Rest = wheels[i].localRotation };
                middle += on[i].Mount / wheels.Length;
            }
            // Heavy things sit low, a little towards the engine.
            body.centerOfMass = middle + new Vector3(0f, 0.12f, 0.12f);
            body.inertiaTensor = body.mass * new Vector3(2.1f, 2.4f, 0.55f);
            body.inertiaTensorRotation = Quaternion.identity;
            float share = body.mass / wheels.Length;
            stiffness = share * -Physics.gravity.y / (Travel - Bump);
            damping = 2f * Damping * Mathf.Sqrt(stiffness * share);
            if (steeringWheel != null) wheelAtRest = steeringWheel.localRotation;
            if (hands != null) handsAtRest = hands.localRotation;
            if (beams != null) beams.SetActive(false);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Park(false);
        }

        /// <summary>While the other town is here it waits, instead of falling through a road it cannot feel.</summary>
        protected override void OnDisable()
        {
            base.OnDisable();
            Park(true);
        }

        public override void Drive(float steering, float pedals, bool hard)
        {
            steer = Mathf.Clamp(steering, -1f, 1f);
            pedal = Mathf.Clamp(pedals, -1f, 1f);
            handbrake = hard;
        }

        public override void GetIn()
        {
            base.GetIn();
            Park(false);
            if (beams != null) beams.SetActive(true);
        }

        public override void GetOut()
        {
            base.GetOut();
            still = Effort = Revs = 0f;
            if (beams != null) beams.SetActive(false);
        }

        void Park(bool park)
        {
            parked = park;
            still = 0f;
            if (body == null) return;
            if (park && !body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.isKinematic = park;
        }

        void FixedUpdate()
        {
            if (Physics.simulationMode == SimulationMode.FixedUpdate) Step(Time.fixedDeltaTime);
        }

        public void Step(float deltaTime)
        {
            if (parked) return;
            float speed = Speed, pace = Mathf.Abs(speed);
            angle = Mathf.MoveTowards(angle, steer * Mathf.Lerp(LockSlow, LockFast, Mathf.Sqrt(Mathf.Clamp01(pace / TopSpeed))), SteeringSpeed * deltaTime);

            foreach (Wheel wheel in on) Feel(wheel, deltaTime);
            for (int axle = 0; axle < on.Length; axle += 2) Lean(on[axle], on[axle + 1]);
            Work(speed, pace);
            Sliding = 0f;
            for (int i = 0; i < on.Length; i++) Grip(on[i], i < 2, deltaTime);

            if (Occupied) BeHeard(deltaTime);
            still = !Occupied && body.linearVelocity.magnitude < 0.06f && body.angularVelocity.magnitude < 0.04f ? still + deltaTime : 0f;
            if (still > ParksAfter) Park(true);
            Turn(deltaTime);
        }

        // ---- springs ----

        void Feel(Wheel wheel, float deltaTime)
        {
            Vector3 up = transform.up, from = transform.TransformPoint(wheel.Mount) + up * Bump;
            wheel.Down = Cast(from, -up, Travel + wheelRadius, out wheel.Road);
            wheel.Before = wheel.Squeezed;
            wheel.Squeezed = wheel.Down ? Mathf.Clamp(Travel + wheelRadius - wheel.Road.distance, 0f, Travel) : 0f;
            float push = wheel.Squeezed * stiffness + (wheel.Squeezed - wheel.Before) / deltaTime * damping;
            if (wheel.Squeezed > Travel * 0.92f) push += stiffness * 0.25f; // the rubber stop
            wheel.Load = wheel.Down ? Mathf.Max(0f, push) : 0f;
        }

        void Lean(Wheel left, Wheel right)
        {
            float shift = (left.Squeezed - right.Squeezed) * stiffness * AntiRoll;
            Press(left, shift);
            Press(right, -shift);
        }

        void Press(Wheel wheel, float more)
        {
            if (!wheel.Down) return;
            wheel.Load = Mathf.Max(0f, wheel.Load + more);
            body.AddForceAtPosition(transform.up * wheel.Load, wheel.Road.point);
        }

        bool Cast(Vector3 from, Vector3 way, float length, out RaycastHit hit)
        {
            // Its own shell is in the way, and so is whoever sits in it.
            float gone = 0f;
            hit = default;
            for (int tries = 0; tries < 4 && gone < length; tries++)
            {
                if (!Physics.Raycast(from + way * gone, way, out hit, length - gone, ground, QueryTriggerInteraction.Ignore)) return false;
                if (!hit.transform.IsChildOf(transform))
                {
                    hit.distance += gone;
                    return true;
                }
                gone += hit.distance + 0.01f;
            }
            return false;
        }

        // ---- engine ----

        void Work(float speed, float pace)
        {
            bool runs = Occupied;
            bool forwards = pedal > 0f && speed > -0.6f, backwards = pedal < 0f && speed < 0.6f;
            Effort = runs && (forwards || backwards) ? Mathf.Abs(pedal) : 0f;
            float[] gears = { 7.5f, 15f, TopSpeed + 3f };
            int gear = 0;
            while (gear < gears.Length - 1 && pace > gears[gear]) gear++;
            float target = runs ? Mathf.Clamp01(0.16f + 0.84f * pace / gears[gear]) : 0f;
            Revs = Mathf.Lerp(Revs, Mathf.Max(target, runs ? 0.16f + 0.25f * Effort : 0f), 0.12f);
        }

        /// <summary>What one wheel pushes with along the road, before the tyre has its say.</summary>
        float Along(bool front, float rolling, float deltaTime)
        {
            float speed = Speed, pace = Mathf.Abs(speed), share = body.mass / on.Length;
            float hold = -rolling * share / deltaTime; // whatever stops it right now
            if (!Occupied || (handbrake && !front)) return Mathf.Clamp(hold, -Brakes * 0.35f, Brakes * 0.35f);

            bool braking = (pedal < 0f && speed > 0.6f) || (pedal > 0f && speed < -0.6f);
            if (braking) return Mathf.Clamp(hold, -Brakes * 0.25f, Brakes * 0.25f) * Mathf.Abs(pedal);
            if (pedal == 0f) return Mathf.Clamp(hold, -Coasting, Coasting) * (pace < 1f ? 2.5f : 1f);
            if (front) return 0f; // it is driven from behind

            float limit = pedal > 0f ? TopSpeed : BackingSpeed;
            float pull = Mathf.Min(Pull, Power / Mathf.Max(pace, 1f)) * Mathf.Clamp01((limit - pace) / 1.5f);
            return pedal * pull * (pedal > 0f ? 0.5f : 0.35f);
        }

        // ---- tyres ----

        void Grip(Wheel wheel, bool front, float deltaTime)
        {
            if (!wheel.Down || wheel.Load <= 0f) return;
            Vector3 normal = wheel.Road.normal, at = wheel.Road.point;
            Vector3 ahead = Vector3.ProjectOnPlane(Quaternion.AngleAxis(front ? angle : 0f, transform.up) * transform.forward, normal).normalized;
            Vector3 across = Vector3.Cross(normal, ahead);
            Vector3 v = body.GetPointVelocity(at);
            if (wheel.Road.rigidbody != null) v -= wheel.Road.rigidbody.GetPointVelocity(at);
            float rolling = Vector3.Dot(v, ahead), slipping = Vector3.Dot(v, across);

            Surface surface = wheel.Road.collider.TryGetComponent(out SurfaceTag tag) ? tag.At(at) : Surface.Road;
            if (!front) Underneath = surface;
            float grip = Traction(surface) * wheel.Load * (handbrake && !front && Occupied ? HandbrakeGrip : 1f);
            float share = body.mass / on.Length;
            float sideways = Mathf.Clamp(-slipping * share / deltaTime * 0.8f, -grip, grip);
            float along = Along(front, rolling, deltaTime) - rolling * Drag(surface);
            float left = Mathf.Sqrt(Mathf.Max(0f, grip * grip - sideways * sideways * 0.8f)); // a tyre that corners has less to brake with
            along = Mathf.Clamp(along, -left, left);
            Sliding = Mathf.Max(Sliding, Mathf.Clamp01((Mathf.Abs(slipping) - 1.2f) / 4f));

            Vector3 lever = Vector3.Project(body.worldCenterOfMass - at, transform.up) * (1f - Rolls);
            body.AddForceAtPosition(across * sideways + ahead * along, at + lever);
            wheel.Spin += rolling * deltaTime / wheelRadius * Mathf.Rad2Deg;
        }

        static float Traction(Surface surface)
        {
            switch (surface)
            {
                case Surface.Road: return 1.0f;
                case Surface.Wood: return 0.8f;
                case Surface.Gravel: return 0.72f;
                case Surface.Mud: return 0.5f;
                default: return 0.62f;
            }
        }

        /// <summary>Soft ground swallows speed. In newtons for every metre a second, on each wheel.</summary>
        static float Drag(Surface surface)
        {
            switch (surface)
            {
                case Surface.Road: return 9f;
                case Surface.Wood: return 12f;
                case Surface.Gravel: return 26f;
                case Surface.Mud: return 150f;
                default: return 70f;
            }
        }

        // ---- what one sees ----

        void Turn(float deltaTime)
        {
            for (int i = 0; i < on.Length; i++)
            {
                Wheel wheel = on[i];
                float high = wheel.Down ? Mathf.Lerp(wheel.Before, wheel.Squeezed, 0.6f) - (Travel - Bump) : Mathf.MoveTowards(wheels[i].localPosition.y - wheel.Mount.y, Bump - Travel, 1.5f * deltaTime);
                wheels[i].SetPositionAndRotation(transform.TransformPoint(wheel.Mount + Vector3.up * high),
                    transform.rotation * Quaternion.Euler(0f, i < 2 ? angle : 0f, 0f) * Quaternion.AngleAxis(Mathf.Repeat(wheel.Spin, 360f), Vector3.right) * wheel.Rest);
            }
            if (steeringWheel != null) steeringWheel.localRotation = wheelAtRest * Quaternion.AngleAxis(-angle * WheelTurns, Vector3.forward);
            if (hands != null) hands.localRotation = handsAtRest * Quaternion.AngleAxis(Mathf.Clamp(-angle * WheelTurns, -ArmsTurn, ArmsTurn), Vector3.forward);
            dark -= deltaTime;
            bool burns = Lit || Occupied && dark < Flickers && Mathf.PerlinNoise(dark * 9f, 0.4f) > 0.52f; // they come back the way old lamps do
            if (beams != null && beams.activeSelf != burns) beams.SetActive(burns);
            Shine(headlights, burns ? 9f : 0f, ref seenGlow);
            Shine(taillights, !Occupied ? 0f : pedal < 0f && Speed > 0.3f || handbrake ? 5f : 1.1f, ref seenBrakes);
        }

        void Shine(Renderer lamps, float glow, ref float seen)
        {
            if (lamps == null || seen == glow) return;
            seen = glow;
            lit ??= new MaterialPropertyBlock();
            lit.SetFloat(Glow, glow);
            lamps.SetPropertyBlock(lit);
        }
    }
}
