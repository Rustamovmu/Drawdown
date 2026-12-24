using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>Writes a line of text with a marker pen instead of a font. As tall as its rectangle, and narrower if it must be.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class HandLettering : MaskableGraphic
    {
        const float Gap = 1.7f;
        const float SpaceWidth = 2.4f;
        const float Slant = 0.10f;
        const float Shake = 0.22f;

        [SerializeField] string words = "";
        [SerializeField, Range(0f, 1f)] float align = 0f;
        [SerializeField] float penWidth = 0.95f;

        public string Words
        {
            get => words;
            set
            {
                if (words == value) return;
                words = value;
                written = int.MaxValue;
                SetVerticesDirty();
            }
        }

        /// <summary>How many of the letters are on the page already. Usually all of them.</summary>
        public int Written
        {
            get => written;
            set
            {
                value = Mathf.Clamp(value, 0, words.Length);
                if (Mathf.Min(written, words.Length) == value) return;
                written = value;
                SetVerticesDirty();
            }
        }

        int written = int.MaxValue;

        public void Style(float alignment, float pen)
        {
            align = alignment;
            penWidth = pen;
        }

        /// <summary>How wide the words are on the page.</summary>
        public float Width
        {
            get
            {
                Rect box = rectTransform.rect;
                return Mathf.Min(box.width, Letters() * box.height / HandAlphabet.LetterHeight);
            }
        }

        float Letters()
        {
            float width = -Gap;
            foreach (char letter in words) width += Advance(letter);
            return width;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float width = Letters();
            if (width <= 0f) return;

            Rect box = rectTransform.rect;
            float scale = box.height / HandAlphabet.LetterHeight;
            if (width * scale > box.width) scale = box.width / width;
            float x = box.xMin + (box.width - width * scale) * align;
            float y = box.center.y - HandAlphabet.LetterHeight * 0.5f * scale;

            for (int i = 0; i < words.Length && i < written; i++)
            {
                if (HandAlphabet.CanWrite(words[i])) Write(mesh, i, new Vector2(x, y), scale);
                x += Advance(words[i]) * scale;
            }
        }

        static float Advance(char letter)
        {
            if (letter == ' ') return SpaceWidth + Gap;
            return (letter == 'I' || letter == '1' || letter == '\'' || letter == '.' || letter == ',' || letter == '!' ? 2f : HandAlphabet.LetterWidth) + Gap;
        }

        void Write(VertexHelper mesh, int index, Vector2 origin, float scale)
        {
            char letter = words[index];
            float inset = Advance(letter) < HandAlphabet.LetterWidth ? -1f : 0f;
            Vector2 lift = new Vector2(inset, Shaken(index, 7) * 0.9f);
            int point = 0;
            foreach (Vector2[] stroke in HandAlphabet.StrokesOf(letter))
            {
                Vector2 last = Vector2.zero;
                for (int p = 0; p < stroke.Length; p++, point++)
                {
                    Vector2 at = stroke[p] + lift + new Vector2(Shaken(index, point * 2), Shaken(index, point * 2 + 1));
                    at = origin + new Vector2(at.x + at.y * Slant, at.y) * scale;
                    if (p > 0) Line(mesh, last, at, penWidth * 0.5f * scale);
                    last = at;
                }
            }
        }

        // The same letter in the same place always shakes the same way, so the writing holds still.
        static float Shaken(int index, int point)
        {
            float n = Mathf.Sin(index * 12.9898f + point * 78.233f) * 43758.5453f;
            return (n - Mathf.Floor(n) - 0.5f) * 2f * Shake;
        }

        void Line(VertexHelper mesh, Vector2 a, Vector2 b, float half)
        {
            Vector2 along = (b - a).normalized * half, across = new Vector2(-along.y, along.x);
            // A chisel tip: the ends run past the corner so strokes join up.
            Vector2 start = a - along * 0.8f, end = b + along * 0.8f;
            int first = mesh.currentVertCount;
            mesh.AddVert(start - across, color, Vector4.zero);
            mesh.AddVert(start + across, color, Vector4.zero);
            mesh.AddVert(end + across, color, Vector4.zero);
            mesh.AddVert(end - across, color, Vector4.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
