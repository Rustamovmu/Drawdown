using UnityEngine;

namespace Drawdown
{
    public enum Stance { Standing, Crouching }

    public enum Surface { Road, Grass, Gravel, Wood, Mud, Leaves }

    /// <summary>How far away a footstep can be heard, in metres. The Lamplighter hunts with this number.</summary>
    public static class NoiseModel
    {
        const float ReferenceSpeed = 1.7f;
        const float ReferenceRadius = 4f;
        const float SpeedExponent = 0.91f;
        const float CrouchMultiplier = 0.5f;
        const float SilentBelowSpeed = 0.05f;

        public static float Radius(float speed, Stance stance, Surface surface)
        {
            if (speed < SilentBelowSpeed) return 0f;
            float radius = ReferenceRadius * Mathf.Pow(speed / ReferenceSpeed, SpeedExponent);
            if (stance == Stance.Crouching) radius *= CrouchMultiplier;
            return radius * SurfaceMultiplier(surface);
        }

        static float SurfaceMultiplier(Surface surface)
        {
            switch (surface)
            {
                case Surface.Grass: return 0.7f;
                case Surface.Mud: return 0.85f;
                case Surface.Leaves: return 1.15f;
                case Surface.Wood: return 1.25f;
                case Surface.Gravel: return 1.5f;
                default: return 1f;
            }
        }
    }
}
