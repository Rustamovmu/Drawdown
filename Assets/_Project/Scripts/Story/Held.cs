using System;
using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>Something flat she can hold in her hands: a notice, a page, a photograph.</summary>
    [Serializable]
    public class Sheet
    {
        public Texture picture;
        [Tooltip("On a screen of 1600 by 900.")]
        public Vector2 size = new Vector2(608f, 860f);
        [Tooltip("What the key does. Nothing if somebody else says when she puts it down.")]
        public string hint = "";
    }

    /// <summary>What she holds, large enough to read.</summary>
    public class Held : MonoBehaviour
    {
        [SerializeField] CanvasGroup all;
        [SerializeField] RawImage picture;
        [SerializeField] HandLettering key, hint;

        public bool Shown { get; private set; }

        void Awake() => Hide();

        public void Show(Sheet sheet)
        {
            picture.texture = sheet.picture;
            picture.rectTransform.sizeDelta = sheet.size;
            if (hint != null)
            {
                hint.Words = sheet.hint;
                key.Words = sheet.hint == "" ? "" : Fingers.On ? "TOUCH" : "E";
            }
            Set(true);
        }

        public void Hide() => Set(false);

        void Set(bool shown)
        {
            Shown = shown;
            all.alpha = shown ? 1f : 0f;
            picture.enabled = shown;
        }
    }
}
