using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>Where she is, and which way she looks: up is up.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ArrowDrawn : MaskableGraphic
    {
        static readonly Vector2[] Shape = { new Vector2(0f, 1f), new Vector2(0.72f, -0.80f), new Vector2(0f, -0.38f), new Vector2(-0.72f, -0.80f) };

        [SerializeField] Color edge = new Color(0.14f, 0.09f, 0.06f, 1f);
        [SerializeField] float pen = 0.26f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Draw(mesh, 1f + pen, edge);
            Draw(mesh, 1f, color);
        }

        void Draw(VertexHelper mesh, float size, Color paint)
        {
            Rect box = rectTransform.rect;
            int first = mesh.currentVertCount;
            foreach (Vector2 point in Shape) mesh.AddVert(box.center + Vector2.Scale(point * size + new Vector2(0f, -0.10f * (size - 1f)), box.size * 0.5f), paint, Vector4.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
