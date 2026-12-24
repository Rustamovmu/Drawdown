using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>The edge of the picture closes in dark red when she is hurt, and beats with her heart.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class WoundsView : MaskableGraphic
    {
        const int Around = 48;
        const float Clear = 0.44f;                              // of the way from the middle to a corner, where nothing covers the picture
        const float Held = 0.5f, Flashes = 0.55f, FlashFades = 1.1f, Comes = 6f, Goes = 0.45f;
        const float CalmHeart = 1.15f, FastHeart = 2.1f, Beats = 0.16f;

        static readonly float[] Worse = { 0f, 0.42f, 0.85f };

        [SerializeField] Wounds wounds;
        [SerializeField] Struggle struggle;

        float rests, flash, heart;
        int level;

        /// <summary>How dark the edge is now, from 0 to 1.</summary>
        public float Shown { get; private set; }

        protected override void OnEnable()
        {
            base.OnEnable();
            canvasRenderer.SetAlpha(Shown);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || wounds == null) return;
            float dt = Time.deltaTime;
            bool held = struggle.Held;
            if (wounds.Level > level) flash = Flashes;
            level = wounds.Level;
            flash = Mathf.MoveTowards(flash, 0f, FlashFades * dt * Flashes);
            float wants = Mathf.Max(Worse[level], held ? Held : 0f);
            rests = Mathf.MoveTowards(rests, wants, (wants > rests ? Comes : Goes) * dt);
            heart = Mathf.Repeat(heart + dt * (held ? FastHeart : CalmHeart), 1f);
            float beat = Mathf.Exp(-heart * 7f) + 0.6f * Mathf.Exp(-Mathf.Repeat(heart - 0.28f, 1f) * 9f); // two strokes, and a rest
            Shown = Mathf.Clamp01(rests + flash + (rests > 0.02f ? Beats * beat * rests : 0f));
            canvasRenderer.SetAlpha(Shown);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            Vector2 half = box.size * 0.5f;
            var rings = new[] { (Clear, 0f), (0.62f, 0.14f), (0.78f, 0.44f), (0.94f, 0.80f), (1.5f, 0.97f) };
            for (int ring = 0; ring < rings.Length; ring++)
                for (int i = 0; i <= Around; i++)
                {
                    float turn = i * Mathf.PI * 2f / Around, uneven = 1f + 0.05f * Mathf.Sin(turn * 3f + 0.7f) + 0.03f * Mathf.Sin(turn * 7f);
                    var at = new Vector2(Mathf.Cos(turn) * half.x, Mathf.Sin(turn) * half.y) * (1.41f * rings[ring].Item1 * (ring < rings.Length - 1 ? uneven : 1f));
                    mesh.AddVert(box.center + at, new Color(color.r, color.g, color.b, rings[ring].Item2), Vector2.zero);
                }
            for (int ring = 0; ring < rings.Length - 1; ring++)
                for (int i = 0; i < Around; i++)
                {
                    int a = ring * (Around + 1) + i, b = a + Around + 1;
                    mesh.AddTriangle(a, b, b + 1);
                    mesh.AddTriangle(a, b + 1, a + 1);
                }
        }
    }
}
