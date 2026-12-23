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

        // Hanging by its handle at her side, or held out in front with the keys towards her.
        static readonly Pose Hanging = new Pose(new Vector3(0.30f, 0.84f, 0.06f), Quaternion.Euler(0f, -55f, 0f) * Quaternion.Euler(-90f, 0f, 0f));
        static readonly Pose Raised = new Pose(new Vector3(0.36f, 1.12f, 0.26f), Quaternion.Euler(-38f, 8f, 0f));

        [SerializeField] TapeRecorder recorder;
        [SerializeField] Transform hand;
        [SerializeField] LayerMask ground = Physics.DefaultRaycastLayers;

        public TapeRecorder Recorder => recorder;
        public bool Holding => recorder.transform.parent == hand;
        public bool WithinReach =>
            Holding || Vector3.Distance(transform.position, recorder.transform.position) <= ReachDistance;

        public void Configure(TapeRecorder tapeRecorder, Transform handTransform)
        {
            recorder = tapeRecorder;
            hand = handTransform;
            hand.SetLocalPositionAndRotation(Hanging.position, Hanging.rotation);
            TakeInHand();
        }

        void Update()
        {
            Pose pose = recorder.Mode == TapeRecorder.State.Stopped ? Hanging : Raised;
            float share = 1f - Mathf.Exp(-RaiseSpeed * Time.deltaTime);
            hand.SetLocalPositionAndRotation(
                Vector3.Lerp(hand.localPosition, pose.position, share),
                Quaternion.Slerp(hand.localRotation, pose.rotation, share));
        }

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
