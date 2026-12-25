using UnityEngine;

namespace Drawdown
{
    /// <summary>A camera that floats slowly from one place to another and back, for looking at the lake before the game begins.</summary>
    public class Drift : MonoBehaviour
    {
        [SerializeField] Vector3 from, to, lookFrom, lookTo;
        [SerializeField] float seconds = 50f;

        float gone;

        public void Configure(Vector3 start, Vector3 end, Vector3 seenFirst, Vector3 seenLast, float takes)
        {
            from = start;
            to = end;
            lookFrom = seenFirst;
            lookTo = seenLast;
            seconds = takes;
            gone = 0f;
            Place(0f);
        }

        void Update()
        {
            gone += Time.deltaTime;
            Place(0.5f - 0.5f * Mathf.Cos(gone / seconds * Mathf.PI));
        }

        void Place(float share)
        {
            transform.position = Vector3.Lerp(from, to, share);
            transform.rotation = Quaternion.LookRotation(Vector3.Lerp(lookFrom, lookTo, share) - transform.position);
        }
    }
}
