using UnityEngine;

namespace Drawdown
{
    /// <summary>A parking meter, a mailbox, a road sign, a lamp post: too thin to stop a car. It is knocked over and stays where it lands.</summary>
    public class GivesWay : MonoBehaviour
    {
        /// <summary>Metres a second. A car that rolls against it more gently than that is held by it.</summary>
        public const float From = 3f;
        const int Loose = 2;                                            // nobody looks for the ground on layer 2
        const float Kilos = 25f, Hops = 1.3f;                           // how heavy each metre of it is, metres a second upwards
        const float Tips = 0.55f, Rolls = 0.15f;                        // how fast it goes over, and a little to the side, or a sign would come to stand on its edge
        const float AtTheLatest = 8f, OverTheEdge = 6f;                 // seconds, metres

        [Tooltip("What goes out when it falls: a bulb, and its light.")]
        [SerializeField] GameObject[] burning = new GameObject[0];

        Collider[] solid;
        Rigidbody body;
        Vector3 foot, middle;
        float high, falls;

        public bool Down { get; private set; }
        /// <summary>How much of its speed a car has left behind it.</summary>
        public float Leaves => 1f - 0.04f * high;

        public void Burns(params GameObject[] these) => burning = these;

        void Awake()
        {
            enabled = false; // most of them are never touched
            solid = GetComponentsInChildren<Collider>();
            Bounds all = solid[0].bounds;
            foreach (Collider part in solid) all.Encapsulate(part.bounds);
            high = all.size.y;
            foot = new Vector3(all.center.x, all.min.y, all.center.z);
            middle = transform.InverseTransformPoint(all.center);
        }

        /// <summary>A car as fast as this has hit it, and drives on. False if it is falling already.</summary>
        public bool Fall(Vector3 push)
        {
            if (body == null)
            {
                foreach (Collider part in solid) part.gameObject.layer = Loose;
                // Its foot is in the earth, and whatever turns over down there stays under it.
                if (Physics.Raycast(foot + Vector3.up, Vector3.down, out RaycastHit earth, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && earth.point.y > foot.y)
                {
                    transform.position += earth.point - foot;
                    foot = earth.point;
                }
                body = gameObject.AddComponent<Rigidbody>();
                body.mass = Kilos * high;
                body.excludeLayers = 1 << Townsperson.Layer;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.maxDepenetrationVelocity = 2f; // wherever it ends up, nothing shoots it over the roofs
                body.linearDamping = 0.5f;
                body.angularDamping = 1.5f;
                foreach (GameObject one in burning) one.SetActive(false);
            }
            else if (!body.isKinematic) return false;
            // It never lies on a car either: that may be driven away from under it.
            foreach (Vehicle one in Vehicle.All)
                foreach (Collider its in one.GetComponents<Collider>())
                    foreach (Collider mine in solid) Physics.IgnoreCollision(mine, its);
            body.isKinematic = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; // the only one that sees it turning: a sign is thinner than the way it goes in one step
            var way = new Vector3(push.x, 0f, push.z);
            body.linearVelocity = way * Mathf.Clamp(1.1f / high, 0.25f, 0.8f) + Vector3.up * Hops; // what is tall goes over, what is small flies
            body.angularVelocity = Vector3.Cross(Vector3.up, way) * Tips + way * Rolls;
            falls = 0f;
            enabled = Down = true;
            return true;
        }

        void FixedUpdate()
        {
            if (Physics.simulationMode == SimulationMode.FixedUpdate) Step(Time.fixedDeltaTime);
        }

        public void Step(float deltaTime)
        {
            if (body == null || body.isKinematic) return;
            falls += deltaTime;
            bool nothingUnderIt = !solid[0].enabled || transform.position.y < foot.y - OverTheEdge; // the other town has come, or it has gone down the dam
            if (nothingUnderIt)
            {
                transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
                transform.position += foot + Vector3.up * 0.12f - transform.TransformPoint(middle);
            }
            else if (falls < AtTheLatest && !body.IsSleeping()) return;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            enabled = false;
        }
    }
}
