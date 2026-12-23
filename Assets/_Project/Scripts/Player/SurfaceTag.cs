using UnityEngine;

namespace Drawdown
{
    /// <summary>Marks what a collider is made of. Untagged ground counts as road.</summary>
    public class SurfaceTag : MonoBehaviour
    {
        public Surface surface = Surface.Road;
    }
}
