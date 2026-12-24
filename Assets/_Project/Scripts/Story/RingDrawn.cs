using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>A ring drawn round something with a marker pen, not quite closed.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RingDrawn : MaskableGraphic
    {
        const int Steps = 30;
        const float Turn = 392f;

        [SerializeField] float pen = 3.4f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps, angle = (t * Turn + 118f) * Mathf.Deg2Rad;
                // The pen comes in from outside, wanders a little, and lifts at the end.
                float wide = 1f - 0.13f * t + 0.035f * Mathf.Sin(t * 15f), half = pen * 0.5f * Mathf.Lerp(1.15f, 0.55f, t * t);
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 at = box.center + Vector2.Scale(way * wide, box.size * 0.5f);
                mesh.AddVert(at - way * half, color, Vector4.zero);
                mesh.AddVert(at + way * half, color, Vector4.zero);
                if (i == 0) continue;
                int first = i * 2 - 2;
                mesh.AddTriangle(first, first + 1, first + 3);
                mesh.AddTriangle(first, first + 3, first + 2);
            }
        }
    }
}
