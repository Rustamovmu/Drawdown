using UnityEngine;

namespace Drawdown
{
    /// <summary>It hangs from somebody's hand, and hangs straight whatever the hand does.</summary>
    [DefaultExecutionOrder(60)]
    public class Hangs : MonoBehaviour
    {
        [SerializeField] Transform hand, who;
        [SerializeField] float below = 0.3f;

        void LateUpdate() => transform.SetPositionAndRotation(hand.position + Vector3.down * below, Quaternion.Euler(0f, who.eulerAngles.y, 0f));
    }
}
