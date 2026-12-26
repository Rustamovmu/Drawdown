using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>One button on the glass: something dark behind it, a ring that is not quite closed, and what it does in a few strokes.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SignDrawn : MaskableGraphic
    {
        const int Steps = 32;
        const float Turn = 384f, Fills = 0.54f, Shakes = 0.16f, Softens = 7f;
        internal static readonly Color32 Dark = new Color32(8, 14, 13, 112);
        static readonly Color32 Red = new Color32(0xD8, 0x3A, 0x2C, 0xFF);

        [SerializeField] FingerSign sign;
        [SerializeField] bool bare;
        [SerializeField] Color lit = Color.yellow;
        bool down, burns;

        public FingerSign Sign
        {
            get => sign;
            set
            {
                if (sign == value) return;
                sign = value;
                SetVerticesDirty();
            }
        }

        /// <summary>A finger is on it.</summary>
        public bool Down
        {
            get => down;
            set
            {
                if (down == value) return;
                down = value;
                SetVerticesDirty();
            }
        }

        /// <summary>What it does is going on: the lamp is lit, the tape runs, she aims.</summary>
        public bool Burns
        {
            get => burns;
            set
            {
                if (burns == value) return;
                burns = value;
                SetVerticesDirty();
            }
        }

        public void Style(FingerSign what, Color whenLit, bool withoutARing)
        {
            sign = what;
            lit = whenLit;
            bare = withoutARing;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float half = Mathf.Min(box.width, box.height) * 0.5f;
            Color32 pen = burns || down ? (Color32)lit : (Color32)color;
            if (!bare)
            {
                Disc(mesh, box.center, half, down ? (Color32)new Color(lit.r, lit.g, lit.b, 0.34f) : Dark);
                Ring(mesh, box.center, half - 3f, half * 0.036f + 1.2f, pen);
            }
            float scale = half * 2f * (bare ? 0.94f : Fills) / FingerSigns.Side, thick = Mathf.Max(1.5f, half * 0.043f);
            if (sign == FingerSign.Record)
            {
                Disc(mesh, box.center, half * (down ? 0.42f : 0.36f), Red);
                return;
            }
            Strokes(mesh, sign, box.center, scale * FingerSigns.Side, thick, pen);
        }

        internal static void Strokes(VertexHelper mesh, FingerSign sign, Vector2 middle, float wide, float thick, Color32 pen)
        {
            float scale = wide / FingerSigns.Side;
            Vector2 corner = middle - Vector2.one * (wide * 0.5f);
            int point = 0;
            foreach (Vector2[] stroke in FingerSigns.StrokesOf(sign))
                for (int i = 1; i < stroke.Length; i++, point++)
                    HandLettering.Line(mesh, corner + (stroke[i - 1] + Shaken(point)) * scale, corner + (stroke[i] + Shaken(point + 1)) * scale, thick, pen);
        }

        static Vector2 Shaken(int point) => new Vector2(Mathf.Sin(point * 12.9f), Mathf.Sin(point * 7.7f + 2f)) * Shakes;

        internal static void Disc(VertexHelper mesh, Vector2 middle, float wide, Color32 colour)
        {
            var edge = new Color32(colour.r, colour.g, colour.b, 0);
            int first = mesh.currentVertCount;
            mesh.AddVert(middle, colour, Vector4.zero);
            for (int i = 0; i <= Steps; i++)
            {
                float angle = i * Mathf.PI * 2f / Steps;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(middle + way * (wide - Mathf.Min(Softens, wide * 0.1f)), colour, Vector4.zero);
                mesh.AddVert(middle + way * wide, edge, Vector4.zero);
                if (i == 0) continue;
                int at = first + i * 2;
                mesh.AddTriangle(first, at + 1, at - 1);
                mesh.AddTriangle(at - 1, at + 1, at + 2);
                mesh.AddTriangle(at - 1, at + 2, at);
            }
        }

        internal static void Ring(VertexHelper mesh, Vector2 middle, float wide, float pen, Color32 colour)
        {
            int first = mesh.currentVertCount;
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps, angle = (t * Turn + 104f) * Mathf.Deg2Rad;
                float far = wide * (1f - 0.045f * t + 0.012f * Mathf.Sin(t * 17f)), half = pen * 0.5f * Mathf.Lerp(1.15f, 0.6f, t * t);
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(middle + way * (far - half), colour, Vector4.zero);
                mesh.AddVert(middle + way * (far + half), colour, Vector4.zero);
                if (i == 0) continue;
                int at = first + i * 2 - 2;
                mesh.AddTriangle(at, at + 1, at + 3);
                mesh.AddTriangle(at, at + 3, at + 2);
            }
        }
    }
}
