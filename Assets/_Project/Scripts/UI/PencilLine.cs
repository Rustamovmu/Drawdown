using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>One line drawn on the screen, from point to point.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class PencilLine : MaskableGraphic
    {
        [SerializeField] Vector2[] points = new Vector2[0];
        [SerializeField] float pen = 2f;

        public void Drawn(Vector2[] through, float thick)
        {
            points = through;
            pen = thick;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 along = (points[i] - points[i - 1]).normalized * (pen * 0.3f), across = new Vector2(-along.y, along.x).normalized * (pen * 0.5f);
                int first = mesh.currentVertCount;
                foreach (Vector2 at in new[] { points[i - 1] - along - across, points[i - 1] - along + across, points[i] + along + across, points[i] + along - across })
                    mesh.AddVert(at, color, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
