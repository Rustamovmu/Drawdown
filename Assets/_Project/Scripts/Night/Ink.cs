using UnityEngine;

namespace Drawdown
{
    /// <summary>A pen on a photograph. What it writes is dried in: the paper still shows through.</summary>
    public class Ink
    {
        const float Gap = 1.7f, Space = 2.6f, Slant = 0.10f;

        readonly Color[] pixels;
        readonly float[] wet;
        readonly int width, height;

        public Ink(Texture2D photo)
        {
            width = photo.width;
            height = photo.height;
            pixels = photo.GetPixels();
            wet = new float[pixels.Length];
        }

        /// <summary>As a picture that can be looked at and kept.</summary>
        public Texture2D Dry()
        {
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false) { name = "What is left of the night" };
            picture.SetPixels(pixels);
            picture.Apply();
            return picture;
        }

        /// <summary>One stroke, from the top left corner of the picture to the right and down. Where a colour crosses itself it is no darker.</summary>
        void Stroke(Vector2 from, Vector2 to, float pen)
        {
            float half = pen * 0.5f + 1f;
            int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.x, to.x) - half)), right = Mathf.Min(width - 1, Mathf.CeilToInt(Mathf.Max(from.x, to.x) + half));
            int top = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.y, to.y) - half)), bottom = Mathf.Min(height - 1, Mathf.CeilToInt(Mathf.Max(from.y, to.y) + half));
            Vector2 way = to - from;
            float length = Mathf.Max(way.sqrMagnitude, 0.0001f);
            for (int y = top; y <= bottom; y++)
                for (int x = left; x <= right; x++)
                {
                    var at = new Vector2(x + 0.5f, y + 0.5f);
                    float off = Vector2.Distance(at, from + way * Mathf.Clamp01(Vector2.Dot(at - from, way) / length));
                    float much = Mathf.Clamp01(pen * 0.5f - off + 0.5f);
                    int i = (height - 1 - y) * width + x;
                    if (much > wet[i]) wet[i] = much;
                }
        }

        /// <summary>What has been drawn since the last time gets its colour.</summary>
        void Settle(Color colour, float thick, int seed)
        {
            for (int i = 0; i < wet.Length; i++)
            {
                if (wet[i] <= 0f) continue;
                float dry = Mathf.PerlinNoise(i % width * 0.09f + seed, i / width * 0.09f), share = wet[i] * thick * (0.72f + 0.45f * dry); // the pen did not press everywhere alike
                Color under = pixels[i];
                pixels[i] = Color.Lerp(under, new Color(under.r * colour.r, under.g * colour.g, under.b * colour.b), Mathf.Clamp01(share));
                wet[i] = 0f;
            }
        }

        public static float Wide(string words, float tall)
        {
            float all = -Gap;
            foreach (char letter in words) all += (letter == ' ' ? Space : HandAlphabet.LetterWidth) + Gap;
            return all * tall / HandAlphabet.LetterHeight;
        }

        /// <param name="at">The left end of the line it stands on, or its middle.</param>
        /// <param name="turned">Degrees to the right.</param>
        public void Write(string words, Vector2 at, float tall, float pen, Color colour, float turned = 0f, bool middle = false, float thick = 0.9f)
        {
            float size = tall / HandAlphabet.LetterHeight, along = 0f;
            Vector2 right = Way(turned), down = new Vector2(-right.y, right.x);
            Vector2 begins = middle ? at - right * (Wide(words, tall) * 0.5f) + down * (tall * 0.5f) : at;
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i] == ' ')
                {
                    along += Space + Gap;
                    continue;
                }
                float shakes = Mathf.PerlinNoise(i * 0.83f + at.x, at.y * 0.31f) - 0.5f;
                Vector2 On(Vector2 p) => begins + (right * (along + p.x + p.y * Slant) - down * (p.y * (1f + shakes * 0.08f) + shakes * 0.45f)) * size;
                foreach (Vector2[] stroke in HandAlphabet.StrokesOf(words[i]))
                    for (int k = 1; k < stroke.Length; k++) Stroke(On(stroke[k - 1]), On(stroke[k]), pen);
                along += HandAlphabet.LetterWidth + Gap;
            }
            Settle(colour, thick, words.Length);
        }

        public void Line(Color colour, float pen, float thick, params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++) Stroke(points[i - 1], points[i], pen);
            Settle(colour, thick, points.Length);
        }

        /// <summary>A ring that is not quite closed.</summary>
        public void Ring(Vector2 middle, float wide, float high, Color colour, float pen)
        {
            Vector2 last = default;
            for (int i = 0; i <= 40; i++)
            {
                float t = i / 40f, angle = 100f + t * 395f;
                Vector2 at = middle + Vector2.Scale(Way(angle), new Vector2(wide, high)) * (1f - 0.10f * t + 0.03f * Mathf.Sin(t * 15f));
                if (i > 0) Stroke(last, at, pen * Mathf.Lerp(1.1f, 0.6f, t));
                last = at;
            }
            Settle(colour, 0.9f, 7);
        }

        /// <summary>That many degrees from the right, downwards.</summary>
        static Vector2 Way(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    }
}
