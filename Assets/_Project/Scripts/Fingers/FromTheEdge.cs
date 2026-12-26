using UnityEngine;

namespace Drawdown
{
    /// <summary>A whole page that moves in from the left as far as a phone is round there, or has a hole for its camera.</summary>
    public class FromTheEdge : MonoBehaviour
    {
        void OnEnable()
        {
            Fingers.Changed += Stand;
            Stand();
        }

        void OnDisable() => Fingers.Changed -= Stand;

        void Stand()
        {
            var page = (RectTransform)transform;
            page.anchoredPosition = new Vector2(FingerScreen.Aside(Vector2.zero).x, page.anchoredPosition.y);
        }
    }
}
