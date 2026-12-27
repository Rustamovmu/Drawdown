using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>Four short pen strokes round the point she aims at. They open with every shot.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class AimMark : MaskableGraphic
    {
        const float Long = 10f, Half = 1.5f;
        float gap = 8f;

        public float Gap
        {
            get => gap;
            set
            {
                if (Mathf.Abs(value - gap) < 0.05f) return;
                gap = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 0; i < 4; i++)
            {
                float turn = i * Mathf.PI * 0.5f + (i == 1 ? 0.05f : i == 2 ? -0.04f : 0f); // drawn by hand
                var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                Stroke(mesh, way * gap, way * (gap + Long + (i == 3 ? 2f : 0f)));
            }
            Stroke(mesh, new Vector2(-1.1f, 0f), new Vector2(1.1f, 0f));
        }

        void Stroke(VertexHelper mesh, Vector2 a, Vector2 b)
        {
            Vector2 side = Vector2.Perpendicular((b - a).normalized) * Half, shade = new Vector2(1.2f, -1.2f);
            Add(mesh, a + shade, b + shade, side, new Color(0.08f, 0.06f, 0.05f, color.a * 0.6f));
            Add(mesh, a, b, side, color);
        }

        static void Add(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 side, Color colour)
        {
            int first = mesh.currentVertCount;
            foreach (Vector2 p in new[] { a - side, a + side, b + side, b - side }) mesh.AddVert(p, colour, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
