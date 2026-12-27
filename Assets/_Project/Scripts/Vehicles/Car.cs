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
        const float ParksAfter = 0.6f, Creeps = 0.12f;          // seconds; and how fast a steep hill still draws it along with its brakes on
        const float Flickers = 1.1f;
        const float Smooth = 0.1f;                              // the paint, along a wall
        const float Soft = 1.2f, Full = 10f;                    // metres a second into something: what nobody hears, and what is as loud as it gets
        const float BrushHeard = 12f, CrashHeard = 55f;
        const float Upright = 0.7f;                             // what looks up more than this is the road and no wall
        const float Looks = 0.08f, LetGo = 0.3f;                // metres round its shell, and for how long a pushed car is off its brakes
        const float Pushed = 350f, PushedGrip = 0.2f;
        const float Harmless = 5f, Ruinous = 27f;                // metres a second at once: what the bumper swallows, and what is the end of any car
        const float Dent = 0.026f, DentWide = 0.85f;            // metres for each metre a second
        const float BreaksWood = 4.5f, MendsIn = 3f;
        const float Limps = 0.4f, WreckPulls = 0.45f, Fails = 0.6f; // what is left of its top speed and of its pull, and from where on one notices
        const float OnItsSide = 0.4f, LiesFor = 1.2f, ComesUp = 0.8f, Clears = 0.7f;

        [SerializeField] Transform[] wheels = new Transform[0]; // front left, front right, back left, back right
        [SerializeField] float wheelRadius = 0.345f;
        [SerializeField] Transform steeringWheel;
        [Tooltip("Turns with the wheel, but only as far as arms can.")]
        [SerializeField] Transform hands;
        [Tooltip("Whatever is only there while somebody drives: the beams of the headlights.")]
        [SerializeField] GameObject beams;
        [SerializeField] Renderer headlights, taillights;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;
        [Tooltip("What it sounds like when it runs into a wall, and when it knocks something over.")]
        [SerializeField] SoundCue crash, knock;
        [Tooltip("A thin tree that breaks.")]
        [SerializeField] SoundCue splinter;

        class Wheel
        {
            public Vector3 Mount;
            public Quaternion Rest;
            public float Squeezed, Before, Load, Spin;
            public bool Down;
            public RaycastHit Road;
        }

        static readonly int Glow = Shader.PropertyToID("_Glow");
        static readonly Collider[] close = new Collider[24];
        static PhysicsMaterial paint;

        Rigidbody body;
        Collider[] shell;
        Bounds room;                                            // all of its shell, the way it stands
        Wheel[] on;
        Quaternion wheelAtRest, handsAtRest;
        MaterialPropertyBlock lit;
        float steer, pedal, angle, still, stiffness, damping, seenGlow = -1f, seenBrakes = -1f, dark;
        float scrapes, quiet, pushed, lies, rising;
        Pose fell, stands;
        float rolled;
        bool handbrake, parked;
        Dents skin;
        float dented;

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
        /// <summary>0 to 1: how much paint it leaves on a wall.</summary>
        public float Scraping { get; private set; }
        /// <summary>It has run into something: what that sounds like, and how hard it was, 0 to 1.</summary>
        public event System.Action<AudioClip, float> Crashed;
        /// <summary>1 as it left the works, 0 a wreck that only just rolls.</summary>
        public float Health { get; private set; } = 1f;
        /// <summary>How many metres a second it has lost at once. Whoever sits in it feels that.</summary>
        public event System.Action<float> Jolted;

        /// <summary>So much of it is broken, 0 to 1.</summary>
        public void Harm(float by) => Health = Mathf.Clamp01(Health - by);

        /// <summary>As good as new.</summary>
        public void Mend()
        {
            Health = 1f;
            if (skin != null) skin.Straighten();
        }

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
            shell = GetComponents<Collider>();
            for (int i = 0; i < shell.Length; i++)
            {
                Bounds part = shell[i] is BoxCollider box ? new Bounds(box.center, box.size) : ((MeshCollider)shell[i]).sharedMesh.bounds;
                if (i == 0) room = part;
                else room.Encapsulate(part);
            }
            skin = GetComponent<Dents>();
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
            Glide(true);
            if (beams != null) beams.SetActive(true);
        }

        public override void GetOut()
        {
            base.GetOut();
            Glide(false);
            still = Effort = Revs = 0f;
            if (beams != null) beams.SetActive(false);
        }

        /// <summary>While she drives, walls and posts lead it along instead of holding it. On a parked car everything stays where it is put.</summary>
        void Glide(bool along)
        {
            if (paint == null) paint = new PhysicsMaterial("Paint") { dynamicFriction = Smooth, staticFriction = Smooth, frictionCombine = PhysicsMaterialCombine.Minimum };
            foreach (Collider part in shell) part.sharedMaterial = along ? paint : null;
        }

        void Park(bool park)
        {
            parked = park;
            still = lies = rising = 0f;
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
            if (parked || ComesBackUp(deltaTime)) return;
            ClearTheWay(deltaTime);
            float speed = Speed, pace = Mathf.Abs(speed);
            angle = Mathf.MoveTowards(angle, steer * Mathf.Lerp(LockSlow, LockFast, Mathf.Sqrt(Mathf.Clamp01(pace / TopSpeed))), SteeringSpeed * deltaTime);

            foreach (Wheel wheel in on) Feel(wheel, deltaTime);
            for (int axle = 0; axle < on.Length; axle += 2) Lean(on[axle], on[axle + 1]);
            Work(speed, pace);
            Sliding = 0f;
            for (int i = 0; i < on.Length; i++) Grip(on[i], i < 2, deltaTime);

            if (Occupied) BeHeard(deltaTime);
            Scraping = Mathf.Max(scrapes, Mathf.MoveTowards(Scraping, 0f, 6f * deltaTime));
            scrapes = 0f;
            quiet -= deltaTime;
            pushed -= deltaTime;
            dented -= deltaTime;
            StandInTheWorkshop(deltaTime);
            still = !Occupied && lies <= 0f && body.linearVelocity.magnitude < Creeps && body.angularVelocity.magnitude < 0.04f ? still + deltaTime : 0f;
            if (still > ParksAfter) Park(true);
            Turn(deltaTime);
        }

        // ---- what it meets ----

        /// <summary>Whatever is too thin to stop it goes down before it is touched, and another car is let off its brakes.</summary>
        void ClearTheWay(float deltaTime)
        {
            Vector3 going = body.linearVelocity;
            float pace = new Vector2(going.x, going.z).magnitude;
            if (!Occupied || pace < 0.3f && pedal == 0f) return;
            Vector3 step = transform.InverseTransformDirection(going) * deltaTime;
            going = Meet(going, pace, step);
            pace = new Vector2(going.x, going.z).magnitude;
            Vector3 half = room.extents + new Vector3(Mathf.Abs(step.x), Mathf.Abs(step.y), Mathf.Abs(step.z)) + Vector3.one * Looks;
            int count = Physics.OverlapBoxNonAlloc(transform.TransformPoint(room.center + step), half, close, transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (close[i].transform.IsChildOf(transform)) continue;
                if (close[i].attachedRigidbody != null && close[i].attachedRigidbody.TryGetComponent(out Car other)) other.Yield();
                else if (close[i].TryGetComponent(out Bicycle bike)) Fling(bike, going, pace);
                else if (Forest.Here != null && Forest.Here.IsTrunk(close[i])) Break(close[i], going, pace);
                else if (close[i].TryGetComponent(out GivesWay thin) || close[i].transform.parent != null && close[i].transform.parent.TryGetComponent(out thin)) Knock(thin, close[i].bounds.center, going, pace);
            }
        }

        /// <summary>Whoever stands in the road. What is left of its speed afterwards.</summary>
        Vector3 Meet(Vector3 going, float pace, Vector3 step)
        {
            for (int i = InTheRoad.All.Count - 1; i >= 0; i--)
            {
                InTheRoad one = InTheRoad.All[i];
                if ((one.transform.position - transform.position).sqrMagnitude > 64f || !one.Meets(transform, room, step)) continue;
                Vector3 at = one.transform.position + Vector3.up * 0.7f;
                float? left = pace >= Ram.From ? one.Hit(going, pace, body.mass, transform.position) : null;
                if (left == null)
                {
                    if (pace < Ram.From) body.linearVelocity = going = one.Holds(transform.position, going);
                    continue;
                }
                Vector3 after = going * left.Value;
                Hit(knock, Mathf.Lerp(0.35f, 1f, pace / TopSpeed), at);
                Feel(at, (after - going) / pace, (going - after).magnitude);
                body.linearVelocity = going = after;
                pace = after.magnitude;
            }
            return going;
        }

        void Break(Collider trunk, Vector3 going, float pace)
        {
            Vector3 at = trunk.transform.position + Vector3.up * 0.6f;
            if (pace < BreaksWood || !Forest.Here.Breaks(trunk, going)) return;
            body.linearVelocity = going * 0.88f;
            Harm(0.012f);
            Hit(splinter, Mathf.Lerp(0.4f, 1f, pace / TopSpeed), at);
        }

        void Fling(Bicycle bike, Vector3 going, float pace)
        {
            if (pace < Ram.From || !bike.Thrown(going, transform.position)) return;
            body.linearVelocity = going * 0.96f;
            Hit(knock, Mathf.Lerp(0.3f, 0.9f, pace / TopSpeed), bike.transform.position + Vector3.up * 0.5f);
        }

        /// <summary>It has lost so much of its speed at once: it is dented, something in it breaks, and whoever sits in it feels that.</summary>
        void Feel(Vector3 at, Vector3 from, float lost)
        {
            if (lost < Soft * 2f) return;
            if (skin != null && dented <= 0f)
            {
                dented = 0.15f;
                Vector3 near = shell[0].ClosestPoint(at);
                skin.Push(near, from, Mathf.Min(Dents.Deepest, lost * Dent), DentWide);
            }
            if (lost <= Harmless) return;
            Harm(Mathf.Pow(Mathf.InverseLerp(Harmless, Ruinous, lost), 1.2f));
            Jolted?.Invoke(lost);
        }

        void Knock(GivesWay thin, Vector3 at, Vector3 going, float pace)
        {
            Vector3 where = transform.InverseTransformPoint(at);
            bool pressed = Mathf.Abs(pedal) > 0.5f && pedal * where.z > 0f; // she stands against it and will not be stopped
            if (pace < GivesWay.From && !pressed) return;
            Vector3 push = pace < GivesWay.From ? transform.forward * (GivesWay.From * Mathf.Sign(pedal)) : going;
            if (!thin.Fall(push + transform.right * (Mathf.Sign(where.x) * push.magnitude * 0.2f))) return;
            body.linearVelocity = going * thin.Leaves;
            Hit(knock, Mathf.Lerp(0.2f, 0.8f, push.magnitude / TopSpeed), at);
        }

        /// <summary>Another car leans on it. For a moment nothing holds it, so that it can be pushed out of the way.</summary>
        void Yield()
        {
            if (Occupied || !isActiveAndEnabled || rising > 0f) return;
            if (parked) Park(false);
            pushed = LetGo;
        }

        void OnCollisionEnter(Collision with)
        {
            ContactPoint there = with.GetContact(0);
            float hard = Mathf.InverseLerp(Soft, Full, Mathf.Abs(Vector3.Dot(with.relativeVelocity, there.normal)));
            if (hard <= 0f || there.normal.y >= Upright) return;
            if (Occupied) Hit(crash, hard, there.point);
            Feel(there.point, there.normal, Mathf.Abs(Vector3.Dot(with.relativeVelocity, there.normal)) * (with.rigidbody == null || with.rigidbody.isKinematic ? 1f : 0.5f)); // two cars share it
        }

        void OnCollisionStay(Collision with)
        {
            ContactPoint there = with.GetContact(0);
            if (!Occupied || there.normal.y > Upright) return;
            scrapes = Mathf.Max(scrapes, Mathf.InverseLerp(0.8f, 9f, Vector3.ProjectOnPlane(body.GetPointVelocity(there.point), there.normal).magnitude));
        }

        /// <summary>The driver hears it, the monsters hear it, and so does the recorder.</summary>
        void Hit(SoundCue what, float hard, Vector3 at)
        {
            if (quiet > 0f) return; // it is still ringing
            quiet = 0.2f;
            bool heard = what != null && what.clips.Length > 0;
            int take = heard ? Random.Range(0, what.clips.Length) : 0;
            Crashed?.Invoke(heard ? what.clips[take] : null, hard);
            Tremor.Shake(at, hard * 0.7f, 9f);
            WorldSound.Make(new WorldSound(what, take, at, Mathf.Lerp(BrushHeard, CrashHeard, hard)));
        }

        float mending;

        void StandInTheWorkshop(float deltaTime)
        {
            Workshop here = Health < 1f && Mathf.Abs(Speed) < 0.6f ? Workshop.At(transform.position) : null;
            mending = here != null ? mending + deltaTime : 0f;
            if (mending < MendsIn) return;
            mending = 0f;
            Mend();
            here.Done();
        }

        // ---- on its roof ----

        /// <summary>On its side or on its roof it is of no use to anybody, and there may be no way out of it. After a moment it rolls back onto its wheels.</summary>
        bool ComesBackUp(float deltaTime)
        {
            if (rising <= 0f)
            {
                bool over = transform.up.y < OnItsSide && body.linearVelocity.sqrMagnitude < 1f && body.angularVelocity.sqrMagnitude < 0.5f;
                lies = over ? lies + deltaTime : 0f;
                if (lies < LiesFor || !Cast(transform.TransformPoint(room.center) + Vector3.up * 1.5f, Vector3.down, 5f, out RaycastHit floor)) return false;
                Vector3 ahead = Vector3.ProjectOnPlane(transform.forward, floor.normal);
                if (ahead.sqrMagnitude < 0.05f) ahead = Vector3.ProjectOnPlane(transform.up, floor.normal); // it stands on its nose
                fell = new Pose(transform.position, transform.rotation);
                stands = new Pose(floor.point + floor.normal * 0.1f, Quaternion.LookRotation(ahead, floor.normal));
                rolled = Vector3.SignedAngle(floor.normal, Vector3.ProjectOnPlane(transform.up, ahead), ahead);
                body.isKinematic = true;
            }
            rising = Mathf.Min(1f, rising + deltaTime / ComesUp);
            float way = Mathf.SmoothStep(0f, 1f, rising);
            Vector3 along = stands.rotation * Vector3.forward;
            Quaternion rest = Quaternion.Inverse(Quaternion.AngleAxis(rolled, along) * stands.rotation) * fell.rotation; // whatever is not rolling
            body.MoveRotation(Quaternion.AngleAxis(rolled * (1f - way), along) * stands.rotation * Quaternion.Slerp(rest, Quaternion.identity, way));
            body.MovePosition(Vector3.Lerp(fell.position, stands.position, way) + Vector3.up * (Mathf.Sin(way * Mathf.PI) * Clears));
            if (rising >= 1f) lies = rising = 0f;
            if (rising > 0f) return true;
            body.isKinematic = false;
            return true;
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
            if (!Occupied && pushed > 0f) return Mathf.Clamp(hold, -Pushed, Pushed);
            if (!Occupied || (handbrake && !front)) return Mathf.Clamp(hold, -Brakes * 0.35f, Brakes * 0.35f);

            bool braking = (pedal < 0f && speed > 0.6f) || (pedal > 0f && speed < -0.6f);
            if (braking) return Mathf.Clamp(hold, -Brakes * 0.25f, Brakes * 0.25f) * Mathf.Abs(pedal);
            if (pedal == 0f) return Mathf.Clamp(hold, -Coasting, Coasting) * (pace < 1f ? 2.5f : 1f);
            if (front) return 0f; // it is driven from behind

            float well = Mathf.Clamp01(Health / Fails); // up to a point nobody notices
            float limit = pedal > 0f ? TopSpeed * Mathf.Lerp(Limps, 1f, well) : BackingSpeed;
            float pull = Mathf.Lerp(WreckPulls, 1f, well) * Mathf.Min(Pull, Power / Mathf.Max(pace, 1f)) * Mathf.Clamp01((limit - pace) / 1.5f);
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
            float grip = Traction(surface) * wheel.Load * (handbrake && !front && Occupied ? HandbrakeGrip : !Occupied && pushed > 0f ? PushedGrip : 1f);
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
