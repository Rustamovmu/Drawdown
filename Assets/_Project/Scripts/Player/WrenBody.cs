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
        const float EyeLevel = 1.55f;
        const float HeadTurnSpeed = 3.2f;
        const float QuietestSound = 0.05f;
        const float OwnReach = 1.2f;        // sounds nearer than this come from her own hands
        const float QuickestSteps = 0.2f;   // seconds between two landings of the same shoe
        const int HandLayer = 1, LeftHandLayer = 2;
        const float HipsAbove = 0.095f;     // her hip joints over whatever she sits on
        const float LeanInCar = 13f, LeanOnBicycle = 27f;
        const float StandsStill = 0.35f;    // slower than this she puts a foot down
        const float LegsTurnBy = 420f;      // degrees a second, when she walks one way and looks another
        const float GoesBackwards = 105f;   // beyond this she walks backwards instead of twisting further

        static readonly int SpeedValue = Animator.StringToHash("Speed");
        static readonly int CrouchingFlag = Animator.StringToHash("Crouching");
        static readonly int RidingFlag = Animator.StringToHash("Riding");
        static readonly int WayValue = Animator.StringToHash("Way");
        static readonly int FidgetNumber = Animator.StringToHash("Fidget");
        static readonly int FidgetTrigger = Animator.StringToHash("LookAround");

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
        Quaternion[] flat;
        float legs, chest, leftHold;
        float footDown;
        Foot[] feet;
        int leftLid, rightLid;
        float sink, grip, attention, listenLeft, low;
        float stillFor, nextFidget, nextBlink, blink = 1f;
        Vector3 soundAt, shoulder;

        /// <summary>Somebody she looks in the face, whatever she hears.</summary>
        public Transform Regards { get; set; }

        void Awake()
        {
            moves = GetComponent<Animator>();
            motor = GetComponentInParent<PlayerMotor>();
            steps = GetComponentInParent<Footsteps>();
            rider = GetComponentInParent<Rider>();
            armed = GetComponentInParent<Armed>();
            flat = new[] { Quaternion.Inverse(transform.rotation) * leftLeg.end.rotation, Quaternion.Inverse(transform.rotation) * rightLeg.end.rotation };
            feet = new[] { new Foot { Limb = leftLeg, Toe = leftToe }, new Foot { Limb = rightLeg, Toe = rightToe } };
            foreach (Foot foot in feet) foot.ToeHeight = foot.Toe.position.y - transform.position.y;
            shoulder = transform.InverseTransformPoint(rightArm.start.position);
            leftLid = Lid("BlinkLeft");
            rightLid = Lid("BlinkRight");
            nextFidget = Random.Range(6f, 14f);
            nextBlink = Random.Range(1f, 4f);
            WorldSound.Made += Hear;
        }

        void OnDestroy() => WorldSound.Made -= Hear;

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
            moves.SetBool(CrouchingFlag, motor.Stance == Stance.Crouching);
            moves.SetFloat(WayValue, Backwards ? -1f : 1f);

            stillFor = motor.Speed > 0.1f || Holds != null || motor.Stance == Stance.Crouching ? 0f : stillFor + Time.deltaTime;
            if (stillFor < nextFidget) return;
            stillFor = 0f;
            nextFidget = Random.Range(8f, 18f);
            moves.SetInteger(FidgetNumber, Random.Range(0, 2));
            moves.SetTrigger(FidgetTrigger);
        }

        Vehicle Riding => rider != null ? rider.Riding : null;
        Weapon Holds => armed != null ? armed.InHand : null;
        bool Backwards => motor.Facing.HasValue && motor.Speed > 0.2f && Mathf.Abs(motor.Heading) > GoesBackwards;

        void LateUpdate()
        {
            if (Riding != null)
            {
                Sit(Riding, Time.deltaTime);
                Blink(Time.deltaTime);
                return;
            }
            TurnHerLegs(Time.deltaTime);
            StandOnTheGround(Time.deltaTime);
            if (Holds != null) HoldTheWeapon(Holds, Time.deltaTime);
            else
            {
                chest = leftHold = 0f;
                moves.SetLayerWeight(LeftHandLayer, 0f);
                HoldTheRecorder(Time.deltaTime);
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
            float lean = vehicle.Astride ? LeanOnBicycle : LeanInCar;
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
                foot.Ankle = foot.Limb.end.position;
                foot.Turn = foot.Limb.end.rotation;
                Pin(foot, deltaTime);
                foot.Ankle += foot.Shift;
                var from = new Vector3(foot.Ankle.x, transform.position.y + Reach, foot.Ankle.z);
                bool found = Physics.Raycast(from, Vector3.down, out RaycastHit hit, Reach * 2f, ground, QueryTriggerInteraction.Ignore);
                foot.Lift = Mathf.Lerp(foot.Lift, found ? hit.point.y - transform.position.y : 0f, share);
                foot.Slope = Vector3.Slerp(foot.Slope, found ? hit.normal : Vector3.up, share);
                lowest = Mathf.Min(lowest, foot.Lift);
            }

            // Her hips come down until the lower foot can reach.
            sink = Mathf.Lerp(sink, Mathf.Min(lowest, 0f), share);
            hips.position += Vector3.up * sink;
            foreach (Foot foot in feet)
            {
                Place(foot.Limb, foot.Ankle + Vector3.up * foot.Lift, transform.forward, deltaTime);
                foot.Limb.end.rotation = Quaternion.FromToRotation(Vector3.up, foot.Slope) * foot.Turn;
            }
        }

        /// <summary>A shoe that has landed stays on that spot of road until it lifts again, however her speed changes.</summary>
        void Pin(Foot foot, float deltaTime)
        {
            Vector3 toe = foot.Toe.position;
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

        // ---- a weapon in her hands ----

        /// <summary>She can walk one way and look another: her hips turn with her steps, and her waist turns back.</summary>
        void TurnHerLegs(float deltaTime)
        {
            float wanted = 0f;
            if (motor.Facing.HasValue && motor.Speed > 0.2f) wanted = Backwards ? Mathf.DeltaAngle(180f, motor.Heading) : motor.Heading;
            legs = Mathf.MoveTowards(legs, wanted, LegsTurnBy * deltaTime);
            if (Mathf.Abs(legs) < 0.1f) return;
            hips.rotation = Quaternion.AngleAxis(legs, Vector3.up) * hips.rotation;
            back[0].rotation = Quaternion.AngleAxis(-legs, Vector3.up) * back[0].rotation;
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
            if (loading >= 0f) head.rotation = Quaternion.AngleAxis(24f * Mathf.Clamp01(Mathf.Min(loading, 1f - loading) * 6f), transform.right) * head.rotation; // she looks at what she is doing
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
            float atBolt = WeaponPose.AtTheBolt(weapon.Is, armed.SinceShot, out float drawn);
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
            if (sound.LoudnessAt(transform.position) < QuietestSound) return;
            if (Vector3.Distance(sound.Position, transform.position) < OwnReach || (Holds != null && sound.Cue == Holds.Report)) return; // that was her
            soundAt = sound.Position + Vector3.up * 0.4f;
            listenLeft = ListenSeconds;
        }

        void OnAnimatorIK(int layer)
        {
            if (layer != 0) return;
            if (Regards != null)
            {
                soundAt = Regards.position + Vector3.up * EyeLevel;
                listenLeft = 0.2f;
            }
            listenLeft -= Time.deltaTime;
            attention = Mathf.MoveTowards(attention, listenLeft > 0f ? 1f : 0f, HeadTurnSpeed * Time.deltaTime);
            float notice = Mathf.Lerp(1f, 0.45f, motor.Speed / 5f); // she glances while running, and looks properly when she stops
            float turned = Mathf.SmoothStep(0f, 1f, attention) * notice;
            if (Holds != null) turned *= 1f - armed.Raise; // while she aims she looks at nothing else
            low = Mathf.MoveTowards(low, motor.Stance == Stance.Crouching ? 1f : 0f, HeadTurnSpeed * Time.deltaTime);
            Vector3 ahead = moves.GetBoneTransform(HumanBodyBones.Head).position + transform.forward * 4f; // bent low, she still watches the road
            moves.SetLookAtWeight(Mathf.Max(turned, low * 0.8f), 0.12f, 0.85f, 0.6f, 0.45f);
            moves.SetLookAtPosition(Vector3.Lerp(ahead, soundAt, low > 0f ? turned : 1f));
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
