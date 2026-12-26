using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>A soft dark patch behind words, so that they can be read against a bright sky. It is as long as they are.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class WordShade : MaskableGraphic
    {
        const float Shortest = 300f; // on a screen that is 1600 wide
        const float Further = 210f;  // it ends so far below the last row, and is still dark behind it
        const int Steps = 7, Points = 2 * Steps + 2;

        [SerializeField] HandLettering words;
        [SerializeField] float soft = 56f;

        /// <param name="edge">How wide the edge is over which it fades.</param>
        public void Behind(HandLettering these, float edge = 56f, float dark = 0.74f)
        {
            words = these;
            soft = edge;
            raycastTarget = false;
            color = new Color(0.012f, 0.028f, 0.024f, dark);
        }

        float usual, top;

        void LateUpdate() => Fit();

        /// <summary>Where the last row stands of what is written below the words. However far that is, it gets something dark behind it as well.</summary>
        public void ReachDownTo(float row)
        {
            RectTransform box = rectTransform;
            if (usual <= 0f) (usual, top) = (box.rect.height, box.anchoredPosition.y + box.rect.height * 0.5f);
            float tall = Mathf.Max(usual, top - row + Further);
            box.sizeDelta = new Vector2(box.sizeDelta.x, tall);
            box.anchoredPosition = new Vector2(box.anchoredPosition.x, top - tall * 0.5f);
        }

        /// <summary>As long as the words are now.</summary>
        public void Fit()
        {
            float wide = Mathf.Max(words.Width, Shortest) + soft * 2f;
            if (Mathf.Abs(rectTransform.rect.width - wide) > 1f) rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, wide);
        }

        protected override void OnPopulateMesh(VertexHelper mesh) => Draw(mesh);

        /// <summary>Full in the middle, and thinner and thinner towards the edge, also round the corners.</summary>
        public void Draw(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float aside = Mathf.Min(soft, box.width * 0.5f), above = Mathf.Min(soft, box.height * 0.42f);
            for (int y = 0; y < Points; y++)
                for (int x = 0; x < Points; x++)
                {
                    float left = In(x), down = In(y);
                    Color here = color;
                    here.a *= Mathf.SmoothStep(0f, 1f, Mathf.Abs(left)) * Mathf.SmoothStep(0f, 1f, Mathf.Abs(down));
                    mesh.AddVert(new Vector3(left >= 0f && x < Steps + 1 ? box.xMin + aside * left : box.xMax + aside * left, down >= 0f && y < Steps + 1 ? box.yMin + above * down : box.yMax + above * down), here, Vector4.zero);
                }
            for (int y = 0; y < Points - 1; y++)
                for (int x = 0; x < Points - 1; x++)
                {
                    int one = y * Points + x;
                    mesh.AddTriangle(one, one + Points, one + Points + 1);
                    mesh.AddTriangle(one, one + Points + 1, one + 1);
                }
        }

        /// <summary>How far in a point lies, 0 at the edge and 1 where it is full. Counted backwards, below nothing, on the far side.</summary>
        static float In(int i) => i <= Steps ? i / (float)Steps : -(Points - 1 - i) / (float)Steps;
    }
}
