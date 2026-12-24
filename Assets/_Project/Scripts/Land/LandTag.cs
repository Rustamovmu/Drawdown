using UnityEngine;

namespace Drawdown
{
    /// <summary>The open country: what it is made of depends on where you stand.</summary>
    public class LandTag : SurfaceTag
    {
        public override Surface At(Vector3 point) => Land.SurfaceAt(point.x, point.z);
    }
}
