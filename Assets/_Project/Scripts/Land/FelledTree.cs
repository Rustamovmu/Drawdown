using UnityEngine;

namespace Drawdown
{
    /// <summary>A thin tree that a car has broken. It goes over slowly at first, then fast, and stays where it lies.</summary>
    public class FelledTree : MonoBehaviour
    {
        const float Rebounds = 0.16f, Stump = 0.12f;

        Vector3 axis;
        Quaternion stood;
        float tall, turning, leans, most;

        public void Fall(Vector3 way, float height, float push)
        {
            way.y = 0f;
            axis = Vector3.Cross(Vector3.up, way.normalized);
            stood = transform.rotation;
            tall = height;
            turning = Mathf.Clamp(push / height * 60f, 25f, 120f);
            // It lies on the ground there, however steep that is.
            Vector3 foot = transform.position, tip = foot + way.normalized * height;
            most = 88f - Mathf.Clamp(Mathf.Atan2(Land.Drawn(tip.x, tip.z) - foot.y, height) * Mathf.Rad2Deg, -30f, 45f);
            transform.position += Vector3.up * Stump;
        }

        void Update()
        {
            leans += turning * Time.deltaTime;
            turning += 1.5f * 9.81f / tall * Mathf.Sin(Mathf.Min(leans, 90f) * Mathf.Deg2Rad) * Mathf.Rad2Deg * Time.deltaTime;
            if (leans >= most)
            {
                leans = most;
                turning = -turning * Rebounds;
                if (turning > -6f) enabled = false;
            }
            transform.rotation = Quaternion.AngleAxis(leans, axis) * stood;
        }
    }
}
