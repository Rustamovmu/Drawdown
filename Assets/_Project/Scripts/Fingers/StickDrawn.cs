using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>The stick on the glass: a ring that stays where it is, an arrow to each side, and a knob that goes with the thumb.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class StickDrawn : MaskableGraphic
    {
        const float Knob = 0.36f, Goes = 0.8f, Arrows = 0.74f, ArrowWide = 0.3f, Clearly = 0.45f; // shares of the ring
        static readonly FingerSign[] Signs = { FingerSign.Gas, FingerSign.ToTheRight, FingerSign.Brake, FingerSign.ToTheLeft };
        static readonly Vector2[] Ways = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        [SerializeField] Color lit = Color.yellow;
        Vector2 knob;
        bool walks, runs;

        public void Style(Color whenLit) => lit = whenLit;

        /// <param name="to">Where the knob is: 1 is the ring.</param>
        public void Show(Vector2 to, bool sheWalks, bool sheRuns)
        {
            if (to == knob && sheWalks == walks && sheRuns == runs) return;
            knob = to;
            walks = sheWalks;
            runs = sheRuns;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float half = Mathf.Min(box.width, box.height) * 0.5f;
            Color32 bright = lit, pen = color;
            var faint = (Color32)new Color(color.r, color.g, color.b, color.a * 0.62f);
            SignDrawn.Disc(mesh, box.center, half, SignDrawn.Dark);
            SignDrawn.Ring(mesh, box.center, half - 3f, runs ? 6f : 4f, runs ? bright : faint);
            float wide = half * ArrowWide;
            for (int i = 0; i < Ways.Length; i++)
                SignDrawn.Strokes(mesh, Signs[i], box.center + Ways[i] * (half * Arrows), wide, 2.4f, walks && Vector2.Dot(knob.normalized, Ways[i]) > Clearly ? bright : faint);
            Vector2 at = box.center + knob * (half * Goes);
            SignDrawn.Disc(mesh, at, half * Knob, walks ? (Color32)new Color(lit.r, lit.g, lit.b, 0.34f) : SignDrawn.Dark);
            SignDrawn.Ring(mesh, at, half * Knob - 2f, 3.6f, walks ? bright : pen);
        }
    }
}
