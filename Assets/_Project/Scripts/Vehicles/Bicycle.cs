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
        const float Middle = 0.78f;                 // of what the walls feel, above the wheels
        const float Gravity = -20f, Pitching = 9f;
        const float Glances = 62f, Yields = 220f;   // degrees: a wall met more squarely stops it; how fast a second any other turns it aside
        const float Shoves = 90f;                   // degrees a second: before a wall she puts a foot down and shoves it round

        [SerializeField] Transform front, rear, handlebars, crank;
        [SerializeField] Transform[] pedals = new Transform[0];
        [SerializeField] Vector3 steeringAxis = new Vector3(0f, 0.936f, -0.351f);
        [SerializeField] GameObject beam;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        const int Loose = 2;                        // nobody looks for the ground on layer 2
        const float Kilos = 14f, Tumbles = 0.35f, AtTheLatest = 7f;

        CharacterController body;
        Rigidbody flying;
        GameObject solid;
        Vector3 foot;
        float flies;
        float steer, pedal, angle, speed, falling, lean, pitch, yaw, turning, spin, cranked;
        Vector3 wall;                               // which way the wall looks that it has just run into, or nothing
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
            body.center = Vector3.up * Middle;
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
            if (Lies) StandUp();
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


        // ---- something has run into it ----

        /// <summary>It lies where it fell. Whoever takes it stands it up first.</summary>
        public bool Lies { get; private set; }
        public override bool CanBeTaken => flying == null;

        /// <summary>A car as fast as this has hit it. False if it flies already.</summary>
        public bool Thrown(Vector3 going, Vector3 from)
        {
            if (Occupied || flying != null || !isActiveAndEnabled) return false;
            foot = transform.position;
            body.enabled = false;
            Lies = false;
            var frame = new GameObject("Frame") { layer = Loose };
            frame.transform.SetParent(transform, false);
            var box = frame.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.5f, 0f);
            box.size = new Vector3(0.22f, 0.95f, 1.65f);
            solid = frame;
            flying = gameObject.AddComponent<Rigidbody>();
            flying.mass = Kilos;
            flying.excludeLayers = 1 << Townsperson.Layer;
            flying.interpolation = RigidbodyInterpolation.Interpolate;
            flying.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            flying.maxDepenetrationVelocity = 2f;
            flying.linearDamping = 0.3f;
            flying.angularDamping = 1.1f;
            foreach (Vehicle one in All)
                foreach (Collider its in one.GetComponents<Collider>()) Physics.IgnoreCollision(box, its); // nothing gets stuck under a car
            going.y = 0f;
            flying.linearVelocity = Ram.Away(going, from, transform.position);
            flying.angularVelocity = Vector3.Cross(Vector3.up, going) * Tumbles + Vector3.up * (going.magnitude * 0.25f);
            flies = 0f;
            return true;
        }

        void FixedUpdate()
        {
            if (Physics.simulationMode == SimulationMode.FixedUpdate) Lie(Time.fixedDeltaTime);
        }

        /// <summary>While it flies, and until it lies still.</summary>
        public void Lie(float deltaTime)
        {
            if (flying == null) return;
            flies += deltaTime;
            if (transform.position.y < foot.y - 8f) transform.position = foot + Vector3.up * 0.3f; // down the dam, or through the world
            else if (flies < 0.6f || flies < AtTheLatest && (flying.linearVelocity.sqrMagnitude > 0.02f || flying.angularVelocity.sqrMagnitude > 0.05f)) return;
            Rest();
        }

        void Rest(bool atOnce = true)
        {
            if (flying == null) return;
            if (atOnce) DestroyImmediate(flying);
            else Destroy(flying); // while everything here is being switched off nothing can be taken away at once
            Destroy(solid);
            flying = null;
            Lies = true;
            if (transform.up.y > 0.5f) transform.rotation *= Quaternion.Euler(0f, 0f, -80f); // it never comes to stand on its wheels
        }

        /// <summary>The other town comes: whatever is in the air is down.</summary>
        protected override void OnDisable()
        {
            base.OnDisable();
            Rest(false);
        }

        void StandUp()
        {
            Vector3 ahead = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(transform.up, Vector3.up);
            Vector3 at = transform.position + transform.up * 0.4f;
            if (Physics.Raycast(at + Vector3.up * 0.8f, Vector3.down, out RaycastHit floor, 3f, ground & ~(1 << Loose), QueryTriggerInteraction.Ignore)) at = floor.point + Vector3.up * 0.03f;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(ahead));
            Lies = false;
            pitch = lean = 0f;
            body.enabled = true;
            Physics.SyncTransforms();
        }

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
            wall = Vector3.zero;
            body.Move((ahead * speed + Vector3.up * falling) * deltaTime);
            Vector3 gone = transform.position - before;
            gone.y = 0f;
            float really = Vector3.Dot(gone, ahead) / deltaTime;
            if (!FollowsTheWall(ahead, deltaTime) && Mathf.Abs(really) < Mathf.Abs(speed) * 0.7f) speed = really; // something is in the way

            spin += speed * deltaTime / WheelRadius * Mathf.Rad2Deg;
            if (Pushing > 0f) cranked += Mathf.Max(speed, 0.8f) * deltaTime / WheelRadius * Mathf.Rad2Deg / Gearing;
            Lie(ahead, deltaTime);
            Pose(deltaTime);
            BeHeard(deltaTime);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (Mathf.Abs(hit.normal.y) < 0.4f) wall = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
        }

        /// <summary>A wall it does not meet squarely turns the front wheel, and it runs on beside it with what is left of its speed. Before any other it stands, until she shoves it round.</summary>
        bool FollowsTheWall(Vector3 ahead, float deltaTime)
        {
            if (speed <= 0f || wall == Vector3.zero || Vector3.Dot(ahead, wall) >= 0f) return false;
            Vector3 along = Vector3.ProjectOnPlane(ahead, wall);
            if (along.magnitude < Mathf.Cos(Glances * Mathf.Deg2Rad))
            {
                yaw += steer * Shoves * deltaTime;
                return false;
            }
            float into = Vector3.SignedAngle(ahead, along, Vector3.up);
            float left = Mathf.MoveTowards(into, 0f, Yields * deltaTime);
            yaw += into - left;
            speed *= Mathf.Cos(into * Mathf.Deg2Rad) / Mathf.Cos(left * Mathf.Deg2Rad); // what goes into the wall is lost, what goes along it is not
            return true;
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
            else if (pedal > 0f || speed > 0.05f && pedal < 0f) speed = Mathf.MoveTowards(speed, 0f, Brake * deltaTime); // it rolls the other way: stop it first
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
            body.center = Quaternion.Inverse(transform.rotation) * Vector3.up * Middle; // it stays above the wheels, or leaning towards a wall would push it away again and again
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
