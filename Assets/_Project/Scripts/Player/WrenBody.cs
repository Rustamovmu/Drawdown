using System;
using OpenIK;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>
    /// Wren as the player sees her. The motor decides where she goes; this makes her body follow:
    /// recorded steps at the right speed, shoes on uneven ground, the recorder in her hand, a turned head, a blink.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    [DefaultExecutionOrder(-10)] // after her recorded moves, before her hair and satchel swing
    public class WrenBody : MonoBehaviour
    {
        const float Reach = 0.45f;          // how far up or down a foot looks for the ground
        const float FootSettle = 16f;
        const float GripSpeed = 6f;
        const float LooseArm = 0.86f;       // how much the recorder's weight quiets her arm while it hangs
        const float ToeDown = 0.022f;       // a toe this close to its standing height is carrying her
        const float LongestPin = 0.16f;     // further than this and she takes a step instead
        const float LetGo = 14f;
        const float ListenSeconds = 2.6f;
        public const float EyeLevel = 1.55f;
        const float EyesOf = 0.89f; // metres, and the share of somebody else's height
        const float HeadTurnSpeed = 3.2f;
        const float QuietestSound = 0.12f, LoudEnough = 0.5f;
        const float OwnReach = 1.2f, OwnHeight = 2f; // sounds nearer than this come from her own hands, or out of her own mouth
        // How far a neck goes, in degrees, and how fast. For somebody she talks to she makes more of an effort.
        const float LooksAside = 68f, LooksUp = 14f, LooksDown = 18f, LooksUpAtSomebody = 34f, LooksDownAtSomebody = 30f;
        const float HeadTurnsBy = 260f, HeadSettles = 0.16f, StraightBehind = 150f;
        const float WhileRunning = 0.3f, WithFullHands = 0.45f, RunsFrom = 2.4f;
        const float LooksAgain = 3.5f;      // seconds before the next small noise is worth a look
        const float QuickestSteps = 0.2f;   // seconds between two landings of the same shoe
        const int HandLayer = 1, LeftHandLayer = 2;
        const float HipsAbove = 0.095f;     // her hip joints over whatever she sits on
        const float LeanInCar = 13f, LeanOnBicycle = 27f;
        // Which piece of a recorded move is shown when: a roll begins as her hands go down and ends as she runs on.
        const float RollFrom = 0.05f, RollUntil = 0.78f, LiesFor = 0.4f, JumpSeconds = 40f / 30f;
        const float DropsFrom = 1.2f, FallsFrom = 2.5f; // metres she has to fall before one sees it in her knees
        const float OutOfBreath = 0.4f;
        const float HurtJerk = 6.5f, PullJerk = 4.5f, JerksBy = 34f;
        static readonly float[] FistIsOut = { 0.25f, 0.33f, 0.53f, 0.375f }; // of each recorded blow
        const float StandsStill = 0.35f;    // slower than this she puts a foot down
        // She walks one way and looks another: her hips turn part of the way, her feet step the rest of it, and her waist turns back.
        const float LegsTurnBy = 540f;      // degrees a second
        const float HipsShare = 0.5f, HipsTurnMost = 48f, FeetPoint = 0.45f;
        const float GoesBackwards = 112f, GoesAheadAgain = 98f; // beyond this she steps backwards
        const float LongerStrides = 1.6f, From = 0.66f, Until = 1.7f; // the recorded steps backwards are short ones; metres a second
        const float BendsHerKnees = 0.04f;  // metres, with a gun at her shoulder

        static readonly int SpeedValue = Animator.StringToHash("Speed");
        static readonly int CrouchingFlag = Animator.StringToHash("Crouching");
        static readonly int RidingFlag = Animator.StringToHash("Riding");
        static readonly int WayValue = Animator.StringToHash("Way");
        static readonly int BackingFlag = Animator.StringToHash("Backing");
        static readonly int FidgetNumber = Animator.StringToHash("Fidget");
        static readonly int FidgetTrigger = Animator.StringToHash("LookAround");
        static readonly int TakeNumber = Animator.StringToHash("Take");
        static readonly int ShareValue = Animator.StringToHash("Share");
        static readonly int LimpingFlag = Animator.StringToHash("Limping");
        static readonly int WindedFlag = Animator.StringToHash("Winded");

        /// <summary>What her whole body does instead of standing and walking.</summary>
        public enum Take { None, Climb, Roll, Down, GetUp, Held, Jab, Cross, Hook, Kick, JumpUp, InTheAir, Land }

        [Serializable]
        public class Limb
        {
            public TwoBoneIKSolver solver;
            public Transform start, bend, end, goal, pole;
        }

        class Foot
        {
            public Limb Limb;
            public Transform Toe;
            public float ToeHeight;
            public bool Pinned;
            public Vector3 PinnedAt, Shift;
            public float Lift;
            public float LandedAt;
            public Vector3 Slope = Vector3.up;
            public Vector3 Ankle;
            public Quaternion Turn;
        }

        [SerializeField] Limb leftLeg, rightLeg, rightArm, leftArm;
        [SerializeField] Transform leftToe, rightToe;
        [SerializeField] Transform hips;
        [SerializeField] Transform palm, leftPalm;
        [SerializeField] Transform neck, head;
        [SerializeField] Transform[] back = new Transform[0]; // from her waist up to her shoulders
        [SerializeField] SkinnedMeshRenderer face;
        [SerializeField] RecorderCarrier carrier;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        Animator moves;
        PlayerMotor motor;
        Footsteps steps;
        Rider rider;
        Armed armed;
        Fists fists;
        Wounds wounds;
        Struggle struggle;
        Breath breath;
        readonly Recoil jerk = new Recoil();
        Vector3 jerked = Vector3.back;
        Take now;
        float aloft, down = 99f, landsFrom, landsUntil, landsFor, guard, pulled;
        int level;
        bool jumped;
        Quaternion[] flat;
        float legs, strays, strides = 1f, chest, leftHold;
        bool backwards;
        Transform[] waist; // what of her back turns without her legs
        float footDown;
        Foot[] feet;
        int leftLid, rightLid;
        float sink, grip, attention, listenLeft, low;
        float stillFor, nextFidget, nextBlink, blink = 1f;
        Vector3 soundAt, shoulder;
        Vector3 nose;                       // which way that is for the bone of her head
        Vector2 gaze, turning;              // to her right and up, in degrees, and how fast that changes
        float sinceNoise = 99f;

        /// <summary>Somebody she looks in the face, whatever she hears.</summary>
        public Transform Regards { get; set; }
        /// <summary>How far above it her eyes are, if it is not somebody of a certain height.</summary>
        public float RegardsAt { get; set; } = EyeLevel;

        void Awake()
        {
            moves = GetComponent<Animator>();
            motor = GetComponentInParent<PlayerMotor>();
            steps = GetComponentInParent<Footsteps>();
            rider = GetComponentInParent<Rider>();
            armed = GetComponentInParent<Armed>();
            fists = GetComponentInParent<Fists>();
            wounds = GetComponentInParent<Wounds>();
            struggle = GetComponentInParent<Struggle>();
            breath = GetComponentInParent<Breath>();
            motor.Began += Leap;
            motor.Landed += ComeDown;
            flat = new[] { Quaternion.Inverse(transform.rotation) * leftLeg.end.rotation, Quaternion.Inverse(transform.rotation) * rightLeg.end.rotation };
            feet = new[] { new Foot { Limb = leftLeg, Toe = leftToe }, new Foot { Limb = rightLeg, Toe = rightToe } };
            foreach (Foot foot in feet) foot.ToeHeight = foot.Toe.position.y - transform.position.y;
            shoulder = transform.InverseTransformPoint(rightArm.start.position);
            nose = Quaternion.Inverse(head.rotation) * transform.forward;
            waist = Array.FindAll(back, bone => !leftLeg.start.IsChildOf(bone)); // her thighs hang from the lowest one
            leftLid = Lid("BlinkLeft");
            rightLid = Lid("BlinkRight");
            nextFidget = Random.Range(6f, 14f);
            nextBlink = Random.Range(1f, 4f);
            WorldSound.Made += Hear;
        }

        void OnDestroy()
        {
            WorldSound.Made -= Hear;
            if (motor == null) return;
            motor.Began -= Leap;
            motor.Landed -= ComeDown;
        }

        /// <summary>Another skin on the same bones, with a face of its own.</summary>
        public void Wears(SkinnedMeshRenderer another)
        {
            face = another;
            leftLid = Lid("BlinkLeft");
            rightLid = Lid("BlinkRight");
        }

        int Lid(string shape)
        {
            Mesh mesh = face.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
                if (mesh.GetBlendShapeName(i).EndsWith(shape)) return i;
            throw new InvalidOperationException(mesh.name + " has no " + shape);
        }

        void Update()
        {
            moves.SetBool(RidingFlag, Riding != null);
            if (Riding != null) stillFor = 0f;
            moves.SetFloat(SpeedValue, motor.Speed, 0.07f, Time.deltaTime);
            bool binds = wounds != null && wounds.Binding >= 0f, winded = breath != null && (breath.Spent || breath.Left < OutOfBreath);
            moves.SetBool(CrouchingFlag, motor.Stance == Stance.Crouching || binds);
            float off = Mathf.Abs(motor.Heading);
            backwards = motor.Facing.HasValue && motor.Speed > 0.2f && off > (backwards ? GoesAheadAgain : GoesBackwards);
            moves.SetBool(BackingFlag, backwards);
            moves.SetFloat(WayValue, backwards ? -1f : 1f); // for how she sneaks and limps nobody has recorded the way back
            moves.SetBool(LimpingFlag, motor.Limp > 0);
            moves.SetBool(WindedFlag, winded && Holds == null && motor.Speed < 0.1f);
            now = Now(Time.deltaTime, out float share);
            moves.SetInteger(TakeNumber, (int)now);
            if (now != Take.None) moves.SetFloat(ShareValue, share); // or it would begin again while it fades

            stillFor = motor.Speed > 0.1f || Holds != null || motor.Stance == Stance.Crouching || now != Take.None || binds || winded || motor.Limp > 0 ? 0f : stillFor + Time.deltaTime;
            if (stillFor < nextFidget) return;
            stillFor = 0f;
            nextFidget = Random.Range(8f, 18f);
            moves.SetInteger(FidgetNumber, Random.Range(0, 2));
            moves.SetTrigger(FidgetTrigger);
        }

        // ---- jumping, falling, fighting ----

        void Leap(PlayerMotor.Act act)
        {
            if (act == PlayerMotor.Act.None) jumped = true;
        }

        void ComeDown(float metres)
        {
            if (!jumped && metres < DropsFrom) return;
            bool hard = metres > FallsFrom;
            landsFrom = hard ? 0.05f : 0.32f;
            landsUntil = hard ? 0.68f : 0.64f;
            landsFor = hard ? 0.75f : 0.3f;
            down = 0f;
            jumped = false;
        }

        Take Now(float deltaTime, out float share)
        {
            share = 0f;
            down += deltaTime;
            aloft = motor.Airborne ? aloft + deltaTime : 0f;
            if (Riding != null) return Take.None;
            if (struggle != null && struggle.Held) return Take.Held;
            if (motor.Doing == PlayerMotor.Act.Climbing)
            {
                share = motor.Share;
                return Take.Climb;
            }
            if (motor.Doing == PlayerMotor.Act.Dodging)
            {
                share = Mathf.Lerp(RollFrom, RollUntil, motor.Share);
                return Take.Roll;
            }
            if (motor.Doing == PlayerMotor.Act.Down)
            {
                bool lies = motor.Share < LiesFor;
                share = lies ? motor.Share / LiesFor : (motor.Share - LiesFor) / (1f - LiesFor);
                return lies ? Take.Down : Take.GetUp;
            }
            if (motor.Airborne)
            {
                share = Mathf.Clamp01(aloft / JumpSeconds);
                return jumped ? Take.JumpUp : Take.InTheAir;
            }
            if (fists != null && fists.Busy)
            {
                float hits = fists.LandsAt, out_ = FistIsOut[(int)fists.Now], through = fists.Share;
                share = through < hits ? through / hits * out_ : Mathf.Lerp(out_, 1f, (through - hits) / (1f - hits));
                return Take.Jab + (int)fists.Now;
            }
            if (down < landsFor && (motor.Speed < 1.5f || landsFor > 0.5f))
            {
                share = Mathf.Lerp(landsFrom, landsUntil, down / landsFor);
                return Take.Land;
            }
            if (fists == null || !fists.OnGuard || Holds != null || motor.Speed > 0.3f) return Take.None;
            share = 1f; // her hands stay up for a moment
            return Take.Jab;
        }

        /// <summary>Something has hurt her, or she tears at what holds her.</summary>
        void Jerk(float deltaTime)
        {
            if (wounds != null)
            {
                if (wounds.Level > level)
                {
                    jerked = -transform.forward;
                    jerk.Kick(HurtJerk);
                }
                level = wounds.Level;
            }
            float pulls = struggle != null ? struggle.Share : 0f;
            if (pulls > pulled + 0.05f)
            {
                jerked = Vector3.Dot(jerked, transform.right) > 0f ? -transform.right - transform.forward * 0.5f : transform.right - transform.forward * 0.5f;
                jerk.Kick(PullJerk);
            }
            pulled = pulls;
            jerk.Tick(deltaTime, 0f);
            jerk.Bend(back, jerked, JerksBy);
        }

        bool Tumbles => motor.Doing != PlayerMotor.Act.None || now == Take.Held;

        Vehicle Riding => rider != null ? rider.Riding : null;
        Weapon Holds => armed != null ? armed.InHand : null;

        void LateUpdate()
        {
            if (Riding != null)
            {
                Sit(Riding, Time.deltaTime);
                Blink(Time.deltaTime);
                return;
            }
            TurnHerLegs(Time.deltaTime);
            if (motor.Airborne || motor.Doing != PlayerMotor.Act.None) LeaveTheGround(Time.deltaTime);
            else StandOnTheGround(Time.deltaTime);
            Jerk(Time.deltaTime);
            if (Tumbles) KeepHoldOfIt();
            else if (Holds != null) HoldTheWeapon(Holds, Time.deltaTime);
            else
            {
                chest = leftHold = 0f;
                HoldTheRecorder(Time.deltaTime);
                guard = Mathf.MoveTowards(guard, fists != null && fists.OnGuard && !carrier.Holding ? 1f : 0f, GripSpeed * 2f * Time.deltaTime);
                moves.SetLayerWeight(LeftHandLayer, guard); // two fists
                if (guard > grip) moves.SetLayerWeight(HandLayer, guard);
            }
            Blink(Time.deltaTime);
        }

        // ---- in a car, or on a bicycle ----

        void Sit(Vehicle vehicle, float deltaTime)
        {
            sink = grip = 0f;
            foreach (Foot foot in feet)
            {
                foot.Pinned = false;
                foot.Shift = Vector3.zero;
                foot.Lift = 0f;
            }

            // Her back leans towards the wheel, or low over the bars, and her eyes stay on the road.
            float lean = vehicle.LeansBy ?? (vehicle.Astride ? LeanOnBicycle : LeanInCar);
            hips.rotation = Quaternion.AngleAxis(lean, transform.right) * hips.rotation;
            hips.position = vehicle.Seat.position + vehicle.Seat.up * HipsAbove;
            neck.rotation = Quaternion.AngleAxis(-lean * 0.9f, transform.right) * neck.rotation;

            footDown = Mathf.MoveTowards(footDown, vehicle.Astride && Mathf.Abs(vehicle.Speed) < StandsStill ? 1f : 0f, 3.5f * deltaTime);
            for (int i = 0; i < 2; i++)
            {
                Transform rest = vehicle.Holds[2 + i];
                Limb leg = feet[i].Limb;
                Vector3 ankle = rest.position;
                if (i == 0 && footDown > 0f && Physics.Raycast(transform.position - transform.right * 0.27f + transform.forward * 0.12f, Vector3.down, out RaycastHit road, 1.6f, ground, QueryTriggerInteraction.Ignore))
                    ankle = Vector3.Lerp(ankle, road.point + Vector3.up * 0.09f, Mathf.SmoothStep(0f, 1f, footDown));
                Place(leg, ankle, transform.forward + transform.up * 0.6f, deltaTime);
                leg.end.rotation = rest.rotation * flat[i];
            }
            moves.SetLayerWeight(HandLayer, 1f);
            moves.SetLayerWeight(LeftHandLayer, 1f);
            Vector3 down = Vector3.down - transform.forward * 0.4f;
            Hold(leftArm, leftPalm, new Pose(vehicle.Holds[0].position, vehicle.Holds[0].rotation), down, deltaTime);
            Hold(rightArm, palm, new Pose(vehicle.Holds[1].position, vehicle.Holds[1].rotation), down, deltaTime);
        }

        /// <summary>Her palm goes to the bar: forward along her fingers, up out of the back of her hand.</summary>
        static void Hold(Limb arm, Transform inside, Pose bar, Vector3 elbow, float deltaTime)
        {
            Quaternion turn = bar.rotation * Quaternion.Inverse(inside.localRotation);
            Place(arm, bar.position - turn * inside.localPosition, elbow, deltaTime);
            arm.end.rotation = turn;
        }

        // ---- shoes on the ground ----

        void StandOnTheGround(float deltaTime)
        {
            float share = 1f - Mathf.Exp(-FootSettle * deltaTime);
            float lowest = float.MaxValue;
            foreach (Foot foot in feet)
            {
                Quaternion points = Quaternion.AngleAxis(strays * FeetPoint, Vector3.up);
                foot.Ankle = Steps(foot.Limb.end.position);
                foot.Turn = points * foot.Limb.end.rotation;
                Pin(foot, foot.Ankle + points * (foot.Toe.position - foot.Limb.end.position), deltaTime);
                foot.Ankle += foot.Shift;
                var from = new Vector3(foot.Ankle.x, transform.position.y + Reach, foot.Ankle.z);
                bool found = Physics.Raycast(from, Vector3.down, out RaycastHit hit, Reach * 2f, ground, QueryTriggerInteraction.Ignore);
                foot.Lift = Mathf.Lerp(foot.Lift, found ? hit.point.y - transform.position.y : 0f, share);
                foot.Slope = Vector3.Slerp(foot.Slope, found ? hit.normal : Vector3.up, share);
                lowest = Mathf.Min(lowest, foot.Lift);
            }

            // Her hips come down until the lower foot can reach.
            sink = Mathf.Lerp(sink, Mathf.Min(lowest, 0f), share);
            float knees = armed != null && Holds != null && !Holds.Can.Swings ? BendsHerKnees * Mathf.SmoothStep(0f, 1f, armed.Raise) : 0f;
            hips.position += Vector3.up * (sink - knees);
            foreach (Foot foot in feet)
            {
                Place(foot.Limb, foot.Ankle + Vector3.up * foot.Lift, transform.forward, deltaTime);
                foot.Limb.end.rotation = Quaternion.FromToRotation(Vector3.up, foot.Slope) * foot.Turn;
            }
        }

        /// <summary>In the air and in a roll nothing holds her shoes.</summary>
        void LeaveTheGround(float deltaTime)
        {
            sink = Mathf.MoveTowards(sink, 0f, deltaTime);
            foreach (Foot foot in feet)
            {
                foot.Pinned = false;
                foot.Shift = Vector3.zero;
                foot.Lift = Mathf.MoveTowards(foot.Lift, 0f, deltaTime);
            }
        }

        /// <summary>A shoe that has landed stays on that spot of road until it lifts again, however her speed changes.</summary>
        void Pin(Foot foot, Vector3 toe, float deltaTime)
        {
            bool down = toe.y - transform.position.y < foot.ToeHeight + ToeDown;
            if (down && !foot.Pinned)
            {
                foot.PinnedAt = toe + foot.Shift;
                Land(foot);
            }
            foot.Pinned = down;
            if (down)
            {
                Vector3 shift = foot.PinnedAt - toe;
                shift.y = 0f;
                if (shift.magnitude <= LongestPin)
                {
                    foot.Shift = shift;
                    return;
                }
                foot.Pinned = false;
            }
            foot.Shift = Vector3.Lerp(foot.Shift, Vector3.zero, 1f - Mathf.Exp(-LetGo * deltaTime));
        }

        void Land(Foot foot)
        {
            if (steps == null || Time.time - foot.LandedAt < QuickestSteps) return;
            foot.LandedAt = Time.time;
            steps.Land(foot.PinnedAt);
        }

        /// <summary>Knees and elbows keep bending the way they were recorded; the hint only decides for a straight limb.</summary>
        static void Place(Limb limb, Vector3 end, Vector3 hint, float deltaTime)
        {
            limb.goal.position = end;
            limb.pole.position = limb.bend.position + hint * 0.06f;
            limb.solver.Step(deltaTime);
        }

        // ---- the recorder in her hand ----

        void HoldTheRecorder(float deltaTime)
        {
            grip = Mathf.MoveTowards(grip, carrier.Holding ? 1f : 0f, GripSpeed * deltaTime);
            moves.SetLayerWeight(HandLayer, grip);
            if (grip <= 0f) return;

            Transform hand = rightArm.end;
            float firm = grip * Mathf.Lerp(LooseArm, 1f, carrier.Raise);

            // Her fingers wrap around the handle, and her wrist follows her forearm: down at her side, forward when raised.
            Pose goal = carrier.Grip;
            Vector3 bar = transform.rotation * goal.rotation * Vector3.right;
            Vector3 fingers = Vector3.Slerp(Vector3.down, (transform.forward + Vector3.down * 0.35f).normalized, carrier.Raise);
            fingers = Vector3.ProjectOnPlane(fingers, bar).normalized;
            Quaternion holding = Quaternion.LookRotation(fingers, Vector3.Cross(fingers, bar)) * Quaternion.Inverse(palm.localRotation);

            // It hangs from her shoulder, so it comes along when she leans, crouches or steps down.
            Vector3 lean = transform.InverseTransformPoint(rightArm.start.position) - shoulder;
            Quaternion turn = Quaternion.Slerp(hand.rotation, holding, grip);
            Vector3 at = Vector3.Lerp(palm.position, transform.TransformPoint(goal.position + lean), firm);
            Place(rightArm, at - turn * palm.localPosition, Vector3.down - transform.forward, deltaTime);
            hand.rotation = turn;
            if (carrier.Holding) carrier.FollowPalm(palm.position);
        }

        /// <summary>However she tumbles, whatever is in her hand stays there.</summary>
        void KeepHoldOfIt()
        {
            chest = leftHold = guard = 0f;
            moves.SetLayerWeight(LeftHandLayer, 0f);
            Weapon weapon = Holds;
            grip = weapon != null || carrier.Holding ? 1f : 0f;
            moves.SetLayerWeight(HandLayer, grip);
            if (weapon != null)
            {
                Quaternion turn = palm.rotation * Quaternion.Inverse(weapon.Grip.localRotation);
                weapon.transform.SetPositionAndRotation(palm.position - turn * weapon.Grip.localPosition, turn);
            }
            else if (carrier.Holding) carrier.FollowPalm(palm.position);
        }

        // ---- a weapon in her hands ----

        void TurnHerLegs(float deltaTime)
        {
            float wanted = 0f, longer = 1f;
            if (motor.Facing.HasValue && motor.Speed > 0.2f) wanted = backwards ? Mathf.DeltaAngle(180f, motor.Heading) : motor.Heading;
            if (backwards && motor.Limp == 0 && motor.Stance != Stance.Crouching) longer = Mathf.Lerp(1f, LongerStrides, Mathf.InverseLerp(From, Until, motor.Speed));
            legs = Mathf.MoveTowards(legs, wanted, LegsTurnBy * deltaTime * (legs * wanted < 0f ? 2f : 1f));
            strides = Mathf.MoveTowards(strides, longer, 4f * deltaTime);
            float turned = Mathf.Clamp(legs * HipsShare, -HipsTurnMost, HipsTurnMost);
            strays = legs - turned;
            if (Mathf.Abs(legs) < 0.1f) return;
            hips.rotation = Quaternion.AngleAxis(turned, Vector3.up) * hips.rotation;
            foreach (Transform bone in waist) bone.rotation = Quaternion.AngleAxis(-turned / waist.Length, Vector3.up) * bone.rotation;
        }

        /// <summary>Under her hips, where a foot has to go so that she gets where she wants to and not where her hips look.</summary>
        Vector3 Steps(Vector3 foot)
        {
            Vector3 middle = hips.position, off = Quaternion.AngleAxis(strays, Vector3.up) * new Vector3(foot.x - middle.x, 0f, foot.z - middle.z);
            if (strides > 1f)
            {
                Vector3 way = Quaternion.AngleAxis(motor.Heading, Vector3.up) * transform.forward;
                off += way * (Vector3.Dot(off, way) * (strides - 1f));
            }
            return new Vector3(middle.x + off.x, foot.y, middle.z + off.z);
        }

        /// <summary>Her neck does a part of it, and her head the rest.</summary>
        void FaceAlong(Vector3 way, float share)
        {
            neck.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(head.rotation * nose, way), share * 0.45f) * neck.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(head.rotation * nose, way), share) * head.rotation;
        }

        void HoldTheWeapon(Weapon weapon, float deltaTime)
        {
            grip = 0f;
            float raise = Mathf.SmoothStep(0f, 1f, armed.Raise), swing = armed.Swing, loading = armed.LoadingShare;
            Vector3 eyes = head.position + transform.up * 0.05f;
            Vector3 aim = Quaternion.Inverse(transform.rotation) * (armed.Mark - eyes).normalized;
            float pitch = -Mathf.Asin(Mathf.Clamp(aim.y, -0.9f, 0.9f)) * Mathf.Rad2Deg * raise;

            // Her chest turns so that both arms reach, and her head turns back to look along it.
            chest = Mathf.Lerp(chest, WeaponPose.Turn(weapon.Is, armed.Raise, swing), 1f - Mathf.Exp(-(swing >= 0f ? 40f : 14f) * deltaTime));
            for (int i = 0; i < back.Length; i++)
                back[i].rotation = Quaternion.AngleAxis(chest / back.Length, Vector3.up) * Quaternion.AngleAxis(pitch * 0.55f / back.Length, transform.right) * back[i].rotation;
            Quaternion ahead = Quaternion.AngleAxis(pitch * 0.45f, transform.right) * Quaternion.AngleAxis(-chest * 0.5f, Vector3.up);
            neck.rotation = Quaternion.AngleAxis(-chest * 0.45f, Vector3.up) * neck.rotation;
            head.rotation = ahead * head.rotation;
            // Whoever was recorded going backwards looked round for the way. She looks where her gun points.
            // With a wall before her nose that is no way to look, so there she looks ahead.
            if (raise > 0f && swing < 0f)
                FaceAlong(Vector3.Slerp(transform.forward, transform.rotation * aim, Mathf.InverseLerp(0.8f, 2.5f, Vector3.Distance(armed.Mark, eyes))), raise);
            if (loading >= 0f) head.rotation = Quaternion.AngleAxis(12f * Mathf.Clamp01(Mathf.Min(loading, 1f - loading) * 6f), transform.right) * head.rotation; // she looks at what she is doing
            if (weapon.Is == Weapon.Kind.Rifle) head.rotation = Quaternion.AngleAxis(-13f * raise, transform.forward) * Quaternion.AngleAxis(9f * raise, transform.right) * head.rotation; // her cheek on the stock

            Pose held = WeaponPose.At(weapon.Is, armed.Raise, aim, swing, loading, armed.SinceShot, weapon.Can.Kick);
            Vector3 at = rightArm.start.position;
            Transform it = weapon.transform;
            it.SetPositionAndRotation(at + transform.rotation * held.position, transform.rotation * held.rotation);
            if (raise > 0f && swing < 0f && loading < 0f && !weapon.Can.Swings)
            {
                // From where it is now to the very point she aims at.
                Quaternion straight = Quaternion.LookRotation(armed.Mark - weapon.Muzzle.position, it.up);
                float kicked = Quaternion.Angle(it.rotation, transform.rotation * Quaternion.LookRotation(aim));
                if (kicked < 25f) it.rotation = Quaternion.Slerp(it.rotation, straight * Quaternion.Inverse(Quaternion.LookRotation(transform.rotation * aim)) * it.rotation, raise);
            }

            moves.SetLayerWeight(HandLayer, 1f);
            float drawn = 0f, atBolt = weapon.HasABolt ? WeaponPose.AtTheBolt(weapon.Is, armed.SinceShot, out drawn) : 0f;
            Pose right = new Pose(weapon.Grip.position, weapon.Grip.rotation);
            if (atBolt > 0f)
            {
                Vector3 bolt = it.TransformPoint(new Vector3(0.055f, 0.045f, 0.13f - 0.085f * drawn));
                right = new Pose(Vector3.Lerp(right.position, bolt, atBolt), Quaternion.Slerp(right.rotation, it.rotation * Quaternion.LookRotation(new Vector3(-0.35f, -0.1f, 0.9f), new Vector3(0.8f, 0.6f, 0.2f)), atBolt));
            }
            Vector3 elbow = weapon.Is == Weapon.Kind.Rifle ? Vector3.down * 0.8f + transform.right * Mathf.Lerp(0.5f, 1.1f, raise) : Vector3.down + transform.right * 0.5f - transform.forward * 0.4f;
            Hold(rightArm, palm, right, elbow, deltaTime);
            it.position += Vector3.Lerp(palm.position - right.position, Vector3.zero, atBolt); // it is where her hand really is

            bool both = weapon.Support != null && WeaponPose.BothHands(weapon.Is, armed.Raise);
            leftHold = Mathf.MoveTowards(leftHold, both ? 1f : 0f, GripSpeed * deltaTime);
            moves.SetLayerWeight(LeftHandLayer, leftHold);
            if (leftHold <= 0f) return;
            Pose left = new Pose(weapon.Support.position, weapon.Support.rotation);
            if (loading >= 0f)
            {
                // Down to her satchel and back up to the breech, as often as it takes.
                Vector3 bag = hips.position - transform.right * 0.24f + transform.forward * 0.10f + Vector3.down * 0.02f, breech = it.TransformPoint(new Vector3(-0.03f, -0.02f, 0.12f));
                float round = Mathf.Repeat(loading * 3f, 1f), up = 0.5f - 0.5f * Mathf.Cos(round * 2f * Mathf.PI), busy = Mathf.Clamp01(Mathf.Min(loading, 1f - loading) * 8f);
                left.position = Vector3.Lerp(left.position, Vector3.Lerp(bag, breech, up), busy);
            }
            left.position = Vector3.Lerp(leftPalm.position, left.position, leftHold);
            left.rotation = Quaternion.Slerp(leftPalm.rotation, left.rotation, leftHold);
            Hold(leftArm, leftPalm, left, Vector3.down - transform.right * 0.35f, deltaTime);
        }

        // ---- her face ----

        void Hear(WorldSound sound)
        {
            float loud = sound.LoudnessAt(transform.position);
            if (loud < QuietestSound || loud < LoudEnough && sinceNoise < LooksAgain) return;
            Vector3 off = sound.Position - transform.position;
            bool hers = new Vector2(off.x, off.z).magnitude < OwnReach && off.y < OwnHeight; // measured from her shoes, and her mouth is far above them
            if (hers || (sound.Cue != null && sound.Cue.spoken && !sound.FromTape) || (Holds != null && sound.Cue == Holds.Report)) return; // that was her
            soundAt = sound.Position + Vector3.up * 0.4f;
            listenLeft = ListenSeconds;
            sinceNoise = 0f;
        }

        void OnAnimatorIK(int layer)
        {
            if (layer != 0) return;
            if (Tumbles)
            {
                moves.SetLookAtWeight(0f);
                gaze = turning = Vector2.zero;
                attention = listenLeft = 0f;
                return;
            }
            sinceNoise += Time.deltaTime;
            if (Regards != null)
            {
                soundAt = Regards.position + Vector3.up * (Regards.TryGetComponent(out CapsuleCollider them) ? them.height * EyesOf : RegardsAt);
                listenLeft = 0.2f;
            }
            listenLeft -= Time.deltaTime;
            attention = Mathf.MoveTowards(attention, listenLeft > 0f ? 1f : 0f, HeadTurnSpeed * Time.deltaTime);
            low = Mathf.MoveTowards(low, motor.Stance == Stance.Crouching ? 1f : 0f, HeadTurnSpeed * Time.deltaTime);
            Vector3 from = moves.GetBoneTransform(HumanBodyBones.Head).position;
            Vector2 wanted = listenLeft > 0f ? Towards(soundAt - from) * Notice : Vector2.zero;
            gaze = Vector2.SmoothDamp(gaze, wanted, ref turning, HeadSettles, HeadTurnsBy, Time.deltaTime);
            // Bent low, she still watches the road.
            moves.SetLookAtWeight(Mathf.Max(Mathf.SmoothStep(0f, 1f, attention), low * 0.8f), 0.12f, 0.85f, 0.6f, 0.45f);
            moves.SetLookAtPosition(from + transform.rotation * Quaternion.Euler(-gaze.y, gaze.x, 0f) * Vector3.forward * 4f);
        }

        /// <summary>Whoever runs watches where they run, whoever has a gun in their hands looks where it points, and only who stands about looks round.</summary>
        float Notice
        {
            get
            {
                float runs = Mathf.Lerp(1f, WhileRunning, Mathf.InverseLerp(0.3f, RunsFrom, motor.Speed));
                return Holds == null ? runs : Mathf.Min(runs, WithFullHands) * (1f - armed.Raise);
            }
        }

        /// <summary>As far that way as her neck lets her.</summary>
        Vector2 Towards(Vector3 there)
        {
            Vector3 way = Quaternion.Inverse(transform.rotation) * there;
            float aside = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, up = Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
            if (Mathf.Abs(aside) > StraightBehind && Mathf.Abs(gaze.x) > 1f) aside = Mathf.Abs(aside) * Mathf.Sign(gaze.x); // over the same shoulder as before
            bool somebody = Regards != null;
            return new Vector2(Mathf.Clamp(aside, -LooksAside, LooksAside), Mathf.Clamp(up, somebody ? -LooksDownAtSomebody : -LooksDown, somebody ? LooksUpAtSomebody : LooksUp));
        }

        void Blink(float deltaTime)
        {
            const float closing = 0.07f, opening = 0.13f;
            nextBlink -= deltaTime;
            if (nextBlink <= 0f)
            {
                nextBlink = Random.Range(2f, 5.5f);
                blink = 0f;
            }
            blink += deltaTime;
            float shut = blink < closing ? blink / closing : 1f - Mathf.Clamp01((blink - closing) / opening);
            face.SetBlendShapeWeight(leftLid, shut * 100f);
            face.SetBlendShapeWeight(rightLid, shut * 100f);
        }
    }
}
