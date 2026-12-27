using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>A row of cartridges, drawn by hand: those still in the gun are filled in, the others are only outlines.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class RoundsDrawn : MaskableGraphic
    {
        [SerializeField] Color brass = new Color32(0xE0, 0xAE, 0x4C, 0xFF), tip = new Color32(0xB4, 0x6A, 0x3C, 0xFF), shell = new Color32(0xB2, 0x3A, 0x2C, 0xFF);

        /// <summary>More than this are not drawn. Of a gun that holds sixty, each stands for some.</summary>
        public const int Most = 10;

        Weapon.Kind kind;
        int full = -1, holds;

        public void Show(Weapon.Kind which, int loaded, int room)
        {
            if (room > Most)
            {
                loaded = Mathf.CeilToInt(loaded * (float)Most / room);
                room = Most;
            }
            if (which == kind && loaded == full && room == holds) return;
            kind = which;
            full = loaded;
            holds = room;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (holds <= 0) return;
            Rect box = rectTransform.rect;
            bool wide = kind == Weapon.Kind.Shotgun, small = kind == Weapon.Kind.Pistol;
            float high = box.height * (small ? 0.62f : 1f), width = high * (wide ? 0.42f : small ? 0.36f : 0.24f), step = width * 1.55f;
            for (int i = 0; i < holds; i++)
            {
                // From the right, so that the last one is always in the same corner. None stands quite straight.
                float lean = (Mathf.PerlinNoise(i * 3.7f, 0.3f) - 0.5f) * 0.16f;
                var foot = new Vector2(box.xMax - width - i * step, box.yMin + (Mathf.PerlinNoise(0.7f, i * 2.9f) - 0.5f) * 2.5f);
                Cartridge(mesh, foot, new Vector2(width, high), lean, holds - i <= full, wide);
            }
        }

        void Cartridge(VertexHelper mesh, Vector2 foot, Vector2 size, float lean, bool filled, bool wide)
        {
            Vector2 At(float x, float y) => foot + new Vector2((x - 0.5f) * size.x + y * size.y * lean, y * size.y);
            var outline = wide
                ? new[] { At(0f, 0f), At(1f, 0.01f), At(1f, 0.97f), At(0.02f, 1f) }
                : new[] { At(0f, 0f), At(1f, 0.01f), At(0.97f, 0.62f), At(0.72f, 0.70f), At(0.60f, 0.95f), At(0.48f, 1f), At(0.36f, 0.95f), At(0.26f, 0.70f), At(0.02f, 0.62f) };
            if (filled)
            {
                if (wide)
                {
                    Quad(mesh, At(0f, 0f), At(0f, 0.30f), At(1f, 0.30f), At(1f, 0f), brass);
                    Quad(mesh, At(0.03f, 0.30f), At(0.03f, 1f), At(0.97f, 0.97f), At(0.97f, 0.30f), shell);
                }
                else
                {
                    Quad(mesh, At(0f, 0f), At(0.02f, 0.62f), At(0.97f, 0.62f), At(1f, 0f), brass);
                    Quad(mesh, At(0.02f, 0.62f), At(0.26f, 0.70f), At(0.72f, 0.70f), At(0.97f, 0.62f), brass);
                    Quad(mesh, At(0.26f, 0.70f), At(0.40f, 1f), At(0.56f, 1f), At(0.72f, 0.70f), tip);
                }
                return;
            }
            for (int i = 0; i < outline.Length; i++) Line(mesh, outline[i], outline[(i + 1) % outline.Length], 0.9f, new Color(color.r, color.g, color.b, color.a * 0.55f));
        }

        static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float half, Color colour)
        {
            Vector2 side = Vector2.Perpendicular((b - a).normalized) * half;
            Quad(mesh, a - side, a + side, b + side, b - side, colour);
        }

        static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour)
        {
            int first = mesh.currentVertCount;
            foreach (Vector2 p in new[] { a, b, c, d }) mesh.AddVert(p, colour, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
