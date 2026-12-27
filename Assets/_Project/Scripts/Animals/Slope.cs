using UnityEngine;

namespace Drawdown
{
    /// <summary>What goes on four legs is as steep as the ground is under them.</summary>
    public class Slope
    {
        const float Above = 0.9f, Below = 1.6f; // metres: from where to where it feels for the ground
        const float Steepest = 34f, Comes = 7f, Step = 0.9f; // a ledge as high as this share of its own length is none of its slope

        readonly float half, side;
        float pitch, roll;

        /// <param name="half">From its middle to its front legs, and to its hind legs.</param>
        /// <param name="side">From its middle to its left legs, and to its right legs.</param>
        public Slope(float half, float side)
        {
            this.half = half;
            this.side = Mathf.Max(side, 0.15f); // closer together than that, every pebble would be a hill
        }

        /// <summary>It is somewhere else now, and has not been on its way there.</summary>
        public void Forget() => pitch = roll = 0f;

        /// <summary>How it is turned against somebody who stands upright where it stands.</summary>
        public Quaternion Under(Transform it, LayerMask ground, float deltaTime)
        {
            float ahead = Rises(it, it.forward * half, ground), behind = Rises(it, -it.forward * half, ground);
            float right = Rises(it, it.right * side, ground), left = Rises(it, -it.right * side, ground);
            float comes = 1f - Mathf.Exp(-Comes * deltaTime);
            pitch = Mathf.Lerp(pitch, Angle(ahead - behind, half), comes);
            roll = Mathf.Lerp(roll, Angle(right - left, side), comes);
            return Quaternion.Euler(-pitch, 0f, roll);
        }

        static float Angle(float rises, float half) => Mathf.Clamp(Mathf.Atan2(rises, 2f * half) * Mathf.Rad2Deg, -Steepest, Steepest);

        float Rises(Transform it, Vector3 off, LayerMask ground)
        {
            Vector3 at = it.position + off;
            if (!Physics.Raycast(at + Vector3.up * Above, Vector3.down, out RaycastHit hit, Above + Below, ground, QueryTriggerInteraction.Ignore)) return 0f;
            float rises = hit.point.y - it.position.y;
            return Mathf.Abs(rises) > off.magnitude * Step ? 0f : rises;
        }
    }
}
