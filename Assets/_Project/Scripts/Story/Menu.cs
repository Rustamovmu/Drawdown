using System;
using System.Linq;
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

            Row() { }

            /// <summary>What the others are the answers to. It can be read, and not chosen.</summary>
            public static Row Question(string words) => new Row { Words = () => words };
            public bool Asks => Chosen == null && Changed == null;
        }

        const float FadePerSecond = 4f;

        [SerializeField] CanvasGroup all;
        [SerializeField] HandLettering[] rows = new HandLettering[8];
        [Tooltip("At the end of a row for something that can be less or more.")]
        [SerializeField] HandLettering[] less = new HandLettering[8], more = new HandLettering[8];
        [Tooltip("Where the first row is, and how far the next one below it.")]
        [SerializeField] float top = -190f, apart = 45f;
        [Tooltip("What stands above the list goes up when the list is long. There may be nothing.")]
        [SerializeField] RectTransform above;
        [SerializeField] Color plain = Color.white, chosen = Color.yellow;
        [SerializeField] AudioSource pencil;
        [SerializeField] AudioClip stroke;

        Row[] list = new Row[0];
        Rect[] places = new Rect[0];
        float letters, wide;
        Vector2 lastPointer;

        public bool IsOpen => list.Length > 0;
        public int Selected { get; private set; }
        public int Count => list.Length;
        public string WordsOf(int row) => list[row].Words();

        /// <summary>Seconds since the last frame, also for what has to fade while time stands still.</summary>
        public static float Passing => Time.timeScale > 0f ? Time.deltaTime : Time.unscaledDeltaTime;

        const float Left = 70f, Lowest = -415f, Wide = 560f, Signs = 120f; // the list for a mouse
        const float LargeLowest = -400f, LargeWide = 700f, LargeApart = 70f, LargeSigns = 190f, LargeLetters = 32f, Clear = 18f;
        const int InOneColumn = 9;
        const float Beside = 20f; // a thumb that comes down just before the first letter still means the word

        /// <summary>
        /// Where the rows are, from the middle of the left edge: as far down as they were made for, and higher if there are many of them.
        /// Large ones are far enough apart for a finger, and a long list of them has two columns.
        /// </summary>
        public static Rect[] Lay(int many, bool large, float top, float apart)
        {
            bool two = large && many > InOneColumn;
            int each = two ? (many + 1) / 2 : many;
            float wide = large ? two ? LargeWide * 0.8f : LargeWide : Wide;
            if (large) apart = LargeApart;
            top = Mathf.Max(top, (large ? LargeLowest : Lowest) + (each - 1) * apart);
            var rows = new Rect[many];
            for (int i = 0; i < many; i++) rows[i] = new Rect(Left + i / each * (wide + 20f), top - i % each * apart - apart * 0.47f, wide, apart * 0.94f);
            return rows;
        }

        void Awake()
        {
            all.alpha = 0f;
            letters = rows[0].rectTransform.rect.height;
            wide = rows[0].rectTransform.rect.width;
        }

        void OnEnable() => Fingers.Changed += Stand;
        void OnDisable() => Fingers.Changed -= Stand;

        static bool Big => Choices.Large || Fingers.On;

        void Stand()
        {
            if (!IsOpen) return; // the words stay where they are while they fade
            places = Lay(list.Length, Big, top, apart);
            for (int i = 0; i < list.Length && i < rows.Length; i++)
            {
                Rect place = places[i];
                bool either = list[i].Chosen == null && !list[i].Asks;
                float signs = Big ? LargeSigns : Signs, room = Big ? place.width - (either ? signs : 0f) : wide;
                Put(rows[i], place.xMin + room * 0.5f, place.center.y, room, Big ? LargeLetters : letters);
                float tall = (Big ? LargeLetters : letters) * 1.25f;
                Put(less[i], place.xMax - signs * 0.76f, place.center.y, tall, tall);
                Put(more[i], place.xMax - signs * 0.26f, place.center.y, tall, tall);
            }
            if (above == null) return;
            float up = places[0].center.y - top + (Big ? Clear : 0f);
            above.anchoredPosition = new Vector2(above.anchoredPosition.x, up);
            foreach (WordShade dark in above.GetComponentsInChildren<WordShade>(true)) dark.ReachDownTo(places.Min(p => p.center.y) - up);
        }

        static void Put(HandLettering words, float x, float y, float wide, float tall)
        {
            words.rectTransform.anchoredPosition = new Vector2(x, y);
            words.rectTransform.sizeDelta = new Vector2(wide, tall);
        }

        public void Open(params Row[] choices)
        {
            list = choices;
            Selected = 0;
            while (Selected < list.Length - 1 && list[Selected].Asks) Selected++;
            Stand();
        }

        /// <summary>Something else is asked for a moment. What this gives back brings the list again, with the same row chosen.</summary>
        public Action Aside()
        {
            Row[] before = list;
            int row = Selected;
            return () =>
            {
                Open(before);
                Selected = row;
            };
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
            int over = Under(keys.Pointer, out int by);
            // The mouse only takes over when it moves, and a finger when it comes down.
            if (over >= 0 && ((keys.Pointer - lastPointer).sqrMagnitude > 1f || Fingers.Tapped)) Go(over);
            lastPointer = keys.Pointer;
            if (keys.UpOrDown != 0)
            {
                int next = Selected;
                do next = (next + keys.UpOrDown + list.Length) % list.Length; while (list[next].Asks && next != Selected);
                Go(next);
            }
            Row row = list[Selected];
            if (keys.LeftOrRight != 0) row.Changed?.Invoke(keys.LeftOrRight);
            if (keys.Choose) Choose();
            else if (keys.Click && over == Selected)
            {
                if (row.Chosen == null) row.Changed?.Invoke(by);
                else row.Chosen();
            }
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

        /// <param name="by">Less than nothing on the sign for less, and more everywhere else.</param>
        int Under(Vector2 pointer, out int by)
        {
            by = 1;
            var panel = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, pointer, null, out Vector2 at)) return -1;
            at -= new Vector2(panel.rect.xMin, panel.rect.center.y);
            for (int i = 0; i < places.Length && i < rows.Length; i++)
            {
                if (list[i].Asks) continue;
                if (!places[i].Contains(at) && !places[i].Contains(at + Vector2.right * Beside)) continue;
                float signs = Big ? LargeSigns : Signs, beforeTheEnd = places[i].xMax - at.x;
                if (beforeTheEnd > signs * 0.5f && beforeTheEnd < signs) by = -1;
                return i;
            }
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
                rows[i].color = less[i].color = more[i].color = i == Selected ? chosen : plain;
                bool either = there && list[i].Chosen == null && !list[i].Asks;
                less[i].Words = either ? "-" : "";
                more[i].Words = either ? "+" : "";
            }
        }
    }
}
