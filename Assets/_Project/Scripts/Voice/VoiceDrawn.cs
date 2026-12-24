using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>What the microphone has heard in the last moments, as strokes of a pencil. The newest is on the right.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class VoiceDrawn : MaskableGraphic
    {
        const int Strokes = 18;
        const float Every = 0.07f, Thick = 2f, Least = 0.07f;

        [SerializeField] Voice voice;
        [SerializeField] Color heard = new Color32(0xE0, 0xAE, 0x4C, 0xFF);

        readonly float[] levels = new float[Strokes];
        readonly bool[] spoken = new bool[Strokes];
        float most, left;
        bool speaking;
        int newest;

        void Update()
        {
            if (voice == null) return;
            most = Mathf.Max(most, voice.Level);
            speaking |= voice.Speaking;
            left -= Time.unscaledDeltaTime;
            if (left > 0f) return;
            left = Every;
            newest = (newest + 1) % Strokes;
            levels[newest] = most;
            spoken[newest] = speaking;
            most = 0f;
            speaking = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            for (int i = 0; i < Strokes; i++)
            {
                int which = (newest + 1 + i) % Strokes;
                float high = box.height * 0.5f * Mathf.Max(Least, levels[which]), lean = (Mathf.PerlinNoise(which * 2.3f, 0.7f) - 0.5f) * 3f;
                float x = Mathf.Lerp(box.xMin + 2f, box.xMax - 2f, i / (Strokes - 1f)), y = box.center.y + (Mathf.PerlinNoise(0.4f, which * 1.9f) - 0.5f) * 2.4f;
                Stroke(mesh, new Vector2(x - lean, y - high), new Vector2(x + lean, y + high), (spoken[which] ? heard : color) * new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, i / (Strokes - 1f))));
            }
        }

        static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, Color colour)
        {
            Vector2 side = Vector2.Perpendicular((b - a).normalized) * Thick;
            int first = mesh.currentVertCount;
            foreach (Vector2 p in new[] { a - side * 0.6f, a + side * 0.6f, b + side, b - side }) mesh.AddVert(p, colour, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
