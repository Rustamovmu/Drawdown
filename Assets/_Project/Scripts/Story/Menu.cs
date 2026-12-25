using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>A short list written by hand. Keys, a mouse and a gamepad all work on it, also while time stands still.</summary>
    public class Menu : MonoBehaviour
    {
        public class Row
        {
            public Func<string> Words;
            public Action Chosen;
            /// <summary>For something that can be more or less: left and right.</summary>
            public Action<int> Changed;

            public Row(string words, Action chosen)
            {
                Words = () => words;
                Chosen = chosen;
            }

            public Row(Func<string> words, Action chosen)
            {
                Words = words;
                Chosen = chosen;
            }

            public Row(Func<string> words, Action<int> changed)
            {
                Words = words;
                Changed = changed;
            }
        }

        const float FadePerSecond = 4f;

        [SerializeField] CanvasGroup all;
        [SerializeField] HandLettering[] rows = new HandLettering[6];
        [SerializeField] Color plain = Color.white, chosen = Color.yellow;
        [SerializeField] AudioSource pencil;
        [SerializeField] AudioClip stroke;

        Row[] list = new Row[0];
        Vector2 lastPointer;

        public bool IsOpen => list.Length > 0;
        public int Selected { get; private set; }
        public int Count => list.Length;
        public string WordsOf(int row) => list[row].Words();

        /// <summary>Seconds since the last frame, also for what has to fade while time stands still.</summary>
        public static float Passing => Time.timeScale > 0f ? Time.deltaTime : Time.unscaledDeltaTime;

        void Awake() => all.alpha = 0f;

        public void Open(params Row[] choices)
        {
            list = choices;
            Selected = 0;
        }

        /// <summary>Back on the row that starts with these words.</summary>
        public void Select(string words)
        {
            for (int i = 0; i < list.Length; i++) if (list[i].Words().StartsWith(words)) Selected = i;
        }

        public void Close() => list = new Row[0];

        public void Tick(MenuKeys keys)
        {
            if (!IsOpen) return;
            int over = Under(keys.Pointer);
            // The mouse only takes over when it moves.
            if (over >= 0 && (keys.Pointer - lastPointer).sqrMagnitude > 1f) Go(over);
            lastPointer = keys.Pointer;
            if (keys.UpOrDown != 0) Go((Selected + keys.UpOrDown + list.Length) % list.Length);
            Row row = list[Selected];
            if (keys.LeftOrRight != 0) row.Changed?.Invoke(keys.LeftOrRight);
            if (keys.Choose || keys.Click && over == Selected) Choose();
        }

        public void Choose()
        {
            if (!IsOpen) return;
            Row row = list[Selected];
            if (row.Chosen != null) row.Chosen();
            else row.Changed?.Invoke(1);
        }

        void Go(int row)
        {
            if (row == Selected) return;
            Selected = row;
            pencil.PlayOneShot(stroke, 0.5f);
        }

        int Under(Vector2 pointer)
        {
            for (int i = 0; i < list.Length && i < rows.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(rows[i].rectTransform, pointer)) return i;
            return -1;
        }

        void Update()
        {
            all.alpha = Mathf.MoveTowards(all.alpha, IsOpen ? 1f : 0f, FadePerSecond * Passing);
            if (!IsOpen) return; // the words stay while they fade
            for (int i = 0; i < rows.Length; i++)
            {
                bool there = i < list.Length;
                rows[i].Words = there ? list[i].Words() : "";
                rows[i].color = i == Selected ? chosen : plain;
            }
        }
    }
}
