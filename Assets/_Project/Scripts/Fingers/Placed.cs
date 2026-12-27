using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Something on the screen that stands somewhere else for large writing, and somewhere else again when thumbs need the lower half.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class Placed : MonoBehaviour
    {
        [Serializable]
        public struct Spot
        {
            public Vector2 anchor, at;
            public float scale;

            public Spot(float x, float y, float right, float up, float scale)
            {
                anchor = new Vector2(x, y);
                at = new Vector2(right, up);
                this.scale = scale;
            }
        }

        [SerializeField] Spot large, fingers;

        Spot usual;
        RectTransform it;

        public Spot ForFingers => fingers;
        public Spot ForLarge => large;
        public Spot ForKeys => usual;

        public void Configure(Spot whenLarge, Spot whenFingers)
        {
            large = whenLarge;
            fingers = whenFingers;
        }

        void Awake()
        {
            it = (RectTransform)transform;
            usual = new Spot { anchor = it.anchorMin, at = it.anchoredPosition, scale = it.localScale.x };
        }

        void OnEnable()
        {
            Fingers.Changed += Stand;
            Stand();
        }

        void OnDisable() => Fingers.Changed -= Stand;

        void Stand()
        {
            Spot now = Fingers.On ? fingers : Choices.Large ? large : usual;
            it.anchorMin = it.anchorMax = now.anchor;
            it.anchoredPosition = now.at + FingerScreen.Aside(now.anchor);
            it.localScale = Vector3.one * now.scale;
        }
    }
}
