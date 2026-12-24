using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The camera while two people talk: over the shoulder of whoever listens, on the side with more room.</summary>
    public class FaceToFace : MonoBehaviour
    {
        const float Behind = 0.95f, Aside = 0.52f, Up = 1.60f, Eyes = 1.50f, OffCentre = 0.10f, Room = 0.18f;
        const int Solid = Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer);

        [SerializeField] CinemachineCamera view;

        Transform wren, other;
        float side = 1f;

        void Awake() => view.gameObject.SetActive(false);

        public void Begin(Transform her, Transform them)
        {
            wren = her;
            other = them;
            side = Crowded(1f) > Crowded(-1f) ? -1f : 1f;
            Look(atWren: false);
            view.gameObject.SetActive(true);
        }

        public void Look(bool atWren)
        {
            if (other == null) return;
            Pose pose = atWren ? From(other, wren, -side) : From(wren, other, side);
            view.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        public void End()
        {
            view.gameObject.SetActive(false);
            other = null;
        }

        /// <summary>From behind one of them, the other in the picture. Both shots stay on the same side of the two.</summary>
        static Pose From(Transform near, Transform far, float side)
        {
            Vector3 way = far.position - near.position;
            way.y = 0f;
            way.Normalize();
            Vector3 right = new Vector3(way.z, 0f, -way.x) * side;
            Vector3 at = near.position - way * Behind + right * Aside + Vector3.up * Up;
            Vector3 seen = far.position + Vector3.up * Eyes + right * OffCentre;
            return new Pose(at, Quaternion.LookRotation(seen - at));
        }

        int Crowded(float which)
        {
            int count = 0;
            foreach (Pose pose in new[] { From(wren, other, which), From(other, wren, -which) })
            {
                if (Physics.CheckSphere(pose.position, Room, Solid, QueryTriggerInteraction.Ignore)) count += 2;
                foreach (RaycastHit hit in Physics.RaycastAll(pose.position, pose.forward, 2f, Solid, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(wren)) count++;
            }
            return count;
        }
    }
}
