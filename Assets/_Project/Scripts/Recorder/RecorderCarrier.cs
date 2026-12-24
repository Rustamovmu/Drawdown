using UnityEngine;

namespace Drawdown
{
    /// <summary>Lets the player carry the recorder, leave it somewhere, throw it, and come back for it.</summary>
    public class RecorderCarrier : MonoBehaviour
    {
        const float ReachDistance = 2f;
        const float PlaceAhead = 0.6f;
        const float PlaceFrom = 0.5f;
        const float LowestStep = 0.7f;
        const float CastRadius = 0.12f;
        const float RaiseSpeed = 7f;

        const float WindUp = 0.24f, Swing = 0.13f;          // seconds: arm back, arm through
        const float ThrowAhead = 9.2f, ThrowUp = 4.6f;      // metres a second as it leaves her hand
        const float FlyRadius = 0.09f, FlyStep = 1f / 120f;
        const float Bounce = 0.32f, FlatEnough = 0.7f;
        const float LongestFlight = 6f;

        /// <summary>The middle of the carrying handle, seen from the recorder.</summary>
        public static readonly Vector3 Handle = new Vector3(0f, 0.039f, 0.137f);

        // Hanging by its handle at her side, or held up in front with the keys towards her.
        static readonly Pose Hanging = HeldBy(new Vector3(0.28f, 0.76f, 0.03f), Quaternion.Euler(0f, 42f, 0f) * Quaternion.Euler(-90f, 0f, 0f));
        static readonly Pose Raised = HeldBy(new Vector3(0.27f, 1.17f, 0.36f), Quaternion.Euler(0f, 8f, 0f) * Quaternion.Euler(-66f, 0f, 0f));

        static readonly Pose ArmBack = HeldBy(new Vector3(0.40f, 1.18f, -0.34f), Quaternion.Euler(0f, 30f, 0f) * Quaternion.Euler(-120f, 0f, 0f));
        static readonly Pose ArmThrough = HeldBy(new Vector3(0.20f, 1.42f, 0.46f), Quaternion.Euler(0f, 10f, 0f) * Quaternion.Euler(-40f, 0f, 0f));

        [SerializeField] TapeRecorder recorder;
        [SerializeField] Transform hand;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        [SerializeField] SoundCue clatter;
        [SerializeField] AudioSource landing;

        bool inHerPalm, keysWithinReach;
        float throwing = -1f, flying = -1f;
        int bounces;
        Vector3 aim, velocity, tumble;

        public TapeRecorder Recorder => recorder;
        public bool Holding => recorder.transform.parent == hand;

        /// <summary>It has left her hand and not come to rest yet.</summary>
        public bool InFlight => flying >= 0f;

        /// <summary>Where she means to hold the handle, seen from her feet.</summary>
        public Pose Grip
        {
            get
            {
                Pose held = Held();
                return new Pose(held.position + held.rotation * Handle, held.rotation);
            }
        }

        /// <summary>0 while it hangs at her side, 1 once she holds it up to record or listen.</summary>
        public float Raise { get; private set; }
        public bool WithinReach =>
            Stowed ? keysWithinReach : Holding || (!InFlight && Vector3.Distance(transform.position, recorder.transform.position) <= ReachDistance);

        public void Configure(TapeRecorder tapeRecorder, Transform handTransform)
        {
            recorder = tapeRecorder;
            hand = handTransform;
            hand.SetLocalPositionAndRotation(Hanging.position, Hanging.rotation);
            inHerPalm = false;
            TakeInHand();
        }

        /// <summary>The noise it makes when it lands, which is also a noise somebody can hear.</summary>
        public void Clatters(SoundCue cue, AudioSource source = null)
        {
            clatter = cue;
            landing = source;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (throwing >= 0f)
            {
                throwing += deltaTime;
                if (throwing >= WindUp + Swing) Release();
            }
            else if (InFlight) Fly(deltaTime);

            float goal = recorder.Mode == TapeRecorder.State.Stopped ? 0f : 1f;
            Raise = Mathf.Lerp(Raise, goal, 1f - Mathf.Exp(-RaiseSpeed * deltaTime));
            if (inHerPalm) return;
            Pose held = Held();
            hand.SetLocalPositionAndRotation(held.position, held.rotation);
        }

        /// <summary>For her body: from now on the handle is wherever her arm has really taken her palm.</summary>
        public void FollowPalm(Vector3 palm)
        {
            inHerPalm = true;
            Quaternion rotation = transform.rotation * Held().rotation;
            hand.SetPositionAndRotation(palm - rotation * Handle, rotation);
        }

        Pose Held()
        {
            Pose carried = Between(Hanging, Raised, Raise);
            if (throwing < 0f) return carried;
            if (throwing < WindUp) return Between(carried, ArmBack, Mathf.SmoothStep(0f, 1f, throwing / WindUp));
            return Between(ArmBack, ArmThrough, (throwing - WindUp) / Swing);
        }

        static Pose Between(Pose a, Pose b, float share) =>
            new Pose(Vector3.Lerp(a.position, b.position, share), Quaternion.Slerp(a.rotation, b.rotation, share));

        static Pose HeldBy(Vector3 handle, Quaternion rotation) => new Pose(handle - rotation * Handle, rotation);

        /// <summary>It lies beside her while she drives. Its keys still work there.</summary>
        public bool Stowed { get; private set; }

        /// <param name="withinReach">Whether she can still press its keys there.</param>
        public void Stow(Transform place, bool withinReach = true)
        {
            if (!Holding) return;
            keysWithinReach = withinReach;
            throwing = -1f;
            Stowed = true;
            recorder.transform.SetParent(place, false);
            recorder.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        public void TakeAlong()
        {
            if (!Stowed) return;
            Stowed = false;
            TakeInHand();
        }

        public void PutDownOrPickUp()
        {
            if (Stowed) return;
            if (!WithinReach || throwing >= 0f) return;
            if (Holding) PutDown();
            else TakeInHand();
        }

        /// <summary>Swings her arm and lets go. A tape that is playing keeps playing.</summary>
        public void Throw(Vector3 direction)
        {
            if (!Holding || throwing >= 0f) return;
            recorder.StopRecording();
            aim = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            throwing = 0f;
        }

        void Release()
        {
            throwing = -1f;
            flying = 0f;
            bounces = 0;
            recorder.transform.SetParent(null, true);
            // Start from inside her own space, so she can stand with her back to a wall and never throw it through one.
            Vector3 chest = transform.position + Vector3.up * 1.3f;
            Vector3 reach = recorder.transform.position - chest;
            if (Cast(chest, reach.normalized, reach.magnitude, out RaycastHit wall)) recorder.transform.position = chest + reach.normalized * wall.distance;
            velocity = aim * ThrowAhead + Vector3.up * ThrowUp;
            tumble = Vector3.Cross(Vector3.up, aim) * 420f + Vector3.up * 90f;
        }

        void Fly(float deltaTime)
        {
            flying += deltaTime;
            Transform it = recorder.transform;
            for (float left = deltaTime; left > 0f && InFlight; left -= FlyStep)
            {
                float step = Mathf.Min(left, FlyStep);
                velocity += Physics.gravity * step;
                it.Rotate(tumble * step, Space.World);
                Vector3 middle = it.position;
                if (!Physics.SphereCast(middle, FlyRadius, velocity.normalized, out RaycastHit hit, velocity.magnitude * step, ground, QueryTriggerInteraction.Ignore))
                {
                    it.position = middle + velocity * step;
                    continue;
                }
                it.position = middle + velocity.normalized * hit.distance + hit.normal * 0.005f;
                if (bounces++ == 0) Clatter();
                if (hit.normal.y > FlatEnough && bounces > 1) Settle(hit);
                else velocity = Vector3.Reflect(velocity, hit.normal) * Bounce;
                tumble *= 0.5f;
            }
            if (InFlight && flying > LongestFlight) // over the edge of the world, or caught in the branches of something
            {
                flying = -1f;
                TakeInHand();
            }
        }

        void Settle(RaycastHit floor)
        {
            flying = -1f;
            Vector3 ahead = Vector3.ProjectOnPlane(aim, floor.normal);
            recorder.transform.SetPositionAndRotation(floor.point, Quaternion.LookRotation(ahead, floor.normal));
        }

        void Clatter()
        {
            if (clatter == null) return;
            int take = Random.Range(0, clatter.clips.Length);
            if (landing != null) landing.PlayOneShot(clatter.clips[take]);
            WorldSound.Make(new WorldSound(clatter, take, recorder.transform.position, clatter.carry));
        }

        void TakeInHand()
        {
            recorder.transform.SetParent(hand, false);
            recorder.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        void PutDown()
        {
            Vector3 from = transform.position + Vector3.up * PlaceFrom;
            float ahead = Cast(from, transform.forward, PlaceAhead, out RaycastHit wall) ? wall.distance : PlaceAhead;
            Vector3 above = from + transform.forward * ahead;

            Vector3 spot = new Vector3(above.x, transform.position.y, above.z);
            Vector3 up = Vector3.up;
            if (Cast(above, Vector3.down, PlaceFrom + LowestStep, out RaycastHit floor))
            {
                spot.y = floor.point.y;
                up = floor.normal;
            }
            recorder.transform.SetParent(null, true);
            recorder.transform.SetPositionAndRotation(spot,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, up), up));
        }

        bool Cast(Vector3 from, Vector3 direction, float distance, out RaycastHit hit) =>
            Physics.SphereCast(from, CastRadius, direction, out hit, distance, ground, QueryTriggerInteraction.Ignore);
    }
}
