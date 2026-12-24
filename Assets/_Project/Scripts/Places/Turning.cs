using UnityEngine;

namespace Drawdown
{
    /// <summary>A big wheel that nobody switched on. It turns slowly, and what hangs on it keeps its head up.</summary>
    public class Turning : MonoBehaviour
    {
        [SerializeField] Vector3 axis = Vector3.up;
        [SerializeField] float speed = 2f;
        [SerializeField] Transform[] hangs = new Transform[0];

        public void Configure(Vector3 around, float degreesPerSecond, Transform[] hanging)
        {
            axis = around;
            speed = degreesPerSecond;
            hangs = hanging;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            Vector3 round = transform.TransformDirection(axis);
            float angle = speed * deltaTime;
            transform.Rotate(axis, angle, Space.Self);
            foreach (Transform one in hangs) one.Rotate(round, -angle, Space.World);
        }
    }
}
