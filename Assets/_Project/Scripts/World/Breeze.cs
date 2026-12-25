using UnityEngine;

namespace Drawdown
{
    /// <summary>The wind in Pell Lake: from the west, in gusts that travel through the valley. Leaves and smoke go where it goes.</summary>
    public static class Breeze
    {
        /// <summary>Where it blows to. The mist drifts the same way.</summary>
        public static readonly Vector3 Way = new Vector3(0.7f, 0f, 0.4f).normalized;
        const float Calm = 0.3f, Strong = 3.4f; // metres a second

        /// <summary>0 is almost still, 1 the middle of a gust.</summary>
        public static float Gust(Vector3 at, float time) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.78f, Mathf.PerlinNoise(at.x * 0.02f - time * 0.13f + 100f, at.z * 0.02f - time * 0.07f + 100f)));

        /// <summary>In metres a second.</summary>
        public static Vector3 At(Vector3 at, float time)
        {
            float turn = (Mathf.PerlinNoise(at.x * 0.05f + 31f, at.z * 0.05f + time * 0.2f) - 0.5f) * 110f;
            return Quaternion.Euler(0f, turn, 0f) * Way * Mathf.Lerp(Calm, Strong, Gust(at, time));
        }
    }
}
