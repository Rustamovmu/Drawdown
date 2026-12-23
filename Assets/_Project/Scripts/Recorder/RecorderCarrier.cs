using UnityEngine;

namespace Drawdown
{
    /// <summary>Lets the player carry the recorder, leave it somewhere, and come back for it.</summary>
    public class RecorderCarrier : MonoBehaviour
    {
        const float ReachDistance = 2f;
        const float PlaceAhead = 0.6f;
        const float PlaceFrom = 0.5f;
        const float LowestStep = 0.7f;
        const float CastRadius = 0.12f;
        const float RaiseSpeed = 7f;

        /// <summary>The middle of the carrying handle, seen from the recorder.</summary>
        public static readonly Vector3 Handle = new Vector3(0f, 0.039f, 0.137f);

        // Hanging by its handle at her side, or held up in front with the keys towards her.
        static readonly Pose Hanging = HeldBy(new Vector3(0.28f, 0.76f, 0.03f), Quaternion.Euler(0f, 42f, 0f) * Quaternion.Euler(-90f, 0f, 0f));
        static readonly Pose Raised = HeldBy(new Vector3(0.27f, 1.17f, 0.36f), Quaternion.Euler(0f, 8f, 0f) * Quaternion.Euler(-66f, 0f, 0f));

        [SerializeField] TapeRecorder recorder;
        [SerializeField] Transform hand;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        bool inHerPalm;

        public TapeRecorder Recorder => recorder;
        public bool Holding => recorder.transform.parent == hand;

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
            Holding || Vector3.Distance(transform.position, recorder.transform.position) <= ReachDistance;

        public void Configure(TapeRecorder tapeRecorder, Transform handTransform)
        {
            recorder = tapeRecorder;
            hand = handTransform;
            hand.SetLocalPositionAndRotation(Hanging.position, Hanging.rotation);
            inHerPalm = false;
            TakeInHand();
        }

        void Update()
        {
            float goal = recorder.Mode == TapeRecorder.State.Stopped ? 0f : 1f;
            Raise = Mathf.Lerp(Raise, goal, 1f - Mathf.Exp(-RaiseSpeed * Time.deltaTime));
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

        Pose Held() => new Pose(Vector3.Lerp(Hanging.position, Raised.position, Raise), Quaternion.Slerp(Hanging.rotation, Raised.rotation, Raise));

        static Pose HeldBy(Vector3 handle, Quaternion rotation) => new Pose(handle - rotation * Handle, rotation);

        public void PutDownOrPickUp()
        {
            if (!WithinReach) return;
            if (Holding) PutDown();
            else TakeInHand();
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
