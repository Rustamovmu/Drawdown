using UnityEngine;

namespace Drawdown
{
    /// <summary>Ten digits to touch, for whoever has no keys to type the number of a friend's night.</summary>
    public class NumberPad : MonoBehaviour
    {
        const int RubsOut = 10;

        [SerializeField] CanvasGroup all;
        [Tooltip("0 to 9, and the one that rubs the last out.")]
        [SerializeField] RectTransform[] keys = new RectTransform[11];

        /// <summary>It is there when somebody could type, and plays with fingers.</summary>
        public bool Wanted { get; set; }
        /// <summary>What has been touched in this frame, or less than nothing.</summary>
        public int Digit => Under() is int key && key < RubsOut ? key : -1;
        public bool Rub => Under() == RubsOut;

        bool Shown => Wanted && Fingers.On;

        void Awake() => all.alpha = 0f;

        void Update() => all.alpha = Shown ? 1f : 0f;

        int Under()
        {
            if (!Shown || !Fingers.Tapped) return -1;
            for (int i = 0; i < keys.Length; i++) if (RectTransformUtility.RectangleContainsScreenPoint(keys[i], Fingers.At)) return i;
            return -1;
        }
    }
}
