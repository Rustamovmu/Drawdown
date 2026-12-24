using Unity.Cinemachine;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Shakes the picture when something heavy comes down near her.</summary>
    public class Trembling : CinemachineExtension
    {
        const float Fades = 3.2f, Quick = 15f, Degrees = 1.5f, Metres = 0.09f;

        /// <summary>0 when the ground is still.</summary>
        public float Strength { get; private set; }

        protected override void OnEnable()
        {
            base.OnEnable();
            Tremor.Felt += Feel;
        }

        void OnDisable()
        {
            Tremor.Felt -= Feel;
            Strength = 0f;
        }

        void Feel(Vector3 at, float strength, float reach)
        {
            float near = 1f - Mathf.Clamp01(Vector3.Distance(at, transform.position) / reach);
            Strength = Mathf.Max(Strength, strength * near);
        }

        void Update() => Strength = Mathf.Max(0f, Strength - (Strength * Fades + 0.05f) * Time.deltaTime);

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase camera, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Noise || Strength <= 0.001f) return;
            float t = Time.time * Quick;
            Vector3 shake = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, Mathf.PerlinNoise(t, t * 0.7f) - 0.5f) * (2f * Mathf.Min(Strength, 1.5f));
            state.PositionCorrection += state.RawOrientation * new Vector3(shake.x, shake.y, 0f) * Metres;
            state.OrientationCorrection *= Quaternion.Euler(shake.y * Degrees, shake.x * Degrees * 0.6f, shake.z * Degrees);
        }
    }
}
