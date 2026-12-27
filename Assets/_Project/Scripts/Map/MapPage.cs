using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Drawdown
{
    /// <summary>
    /// A piece of the map with everything on it: the names, where she is, where she wants to go, and the weapons she has heard of.
    /// The small one in the corner and the whole one in her hands are both drawn by this.
    /// </summary>
    public class MapPage : MonoBehaviour
    {
        const float FromTheWall = 5f, AtTheEdge = 15f, Air = 2f, AboutTheSame = 0.03f;

        static readonly PlaceNames.Side[] Round = { PlaceNames.Side.Right, PlaceNames.Side.Left, PlaceNames.Side.Below, PlaceNames.Side.Above };
        /// <summary>Whose name is written first when there is not enough room: a place, then a house, and roads last.</summary>
        static readonly int[] Order = Enumerable.Range(0, PlaceNames.All.Length).OrderBy(i => (PlaceNames.All[i].IsRoad ? 2 : 0) + (PlaceNames.All[i].Close ? 1 : 0)).ToArray();

        /// <summary>How far from the start she has been told of weapons, in metres.</summary>
        public static float Told { get; set; } = float.MaxValue;

        /// <summary>What stands beside the sign of a red ring.</summary>
        public static string RingsMean { get; set; } = Weapons;
        public const string Weapons = "WEAPONS YOU KNOW OF";

        /// <summary>What else is marked in red just now: where it is, and what it is called.</summary>
        public static readonly List<(Vector3 at, string words)> Marks = new List<(Vector3, string)>();

        /// <summary>Where the one is that she hunts.</summary>
        public static Vector3? Hunted { get; set; }

        [SerializeField] RawImage paper;
        [Tooltip("One for every place, in the same order.")]
        [SerializeField] HandLettering[] names = new HandLettering[0];
        [SerializeField] RectTransform arrow, goal, prey;
        [SerializeField] RectTransform[] rings = new RectTransform[0];
        [SerializeField] HandLettering[] ringNames = new HandLettering[0];
        [Tooltip("Machines that take coins, and crates with rounds.")]
        [SerializeField] RectTransform[] shops = new RectTransform[0], crates = new RectTransform[0];
        [Tooltip("The small one in the corner: the goal stays at its edge, and there is no room for what the weapons are called.")]
        [SerializeField] bool small;

        readonly List<Rect> written = new List<Rect>();
        readonly Vector2[] beside = new Vector2[PlaceNames.All.Length];
        readonly bool[] fits = new bool[PlaceNames.All.Length];
        float arranged;
        bool arrangedCloser;
        Transform eye;
        Vector2 centre;
        float across = 1f;

        public float Across => across;
        public Vector2 Centre => centre;
        public HandLettering[] Names => names;
        public RectTransform Arrow => arrow;
        public RectTransform Goal => goal;
        public RectTransform Prey => prey;
        public Color Tint { set => paper.color = value; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Told = float.MaxValue;
            RingsMean = Weapons;
            Marks.Clear();
            Hunted = null;
        }

        /// <summary>Has she heard of the weapon that lies there?</summary>
        public static bool Knows(Found one)
        {
            Vector3 at = one.transform.position;
            return !one.OnlyRounds && new Vector2(at.x, at.z).sqrMagnitude < Told * Told;
        }

        /// <param name="middle">The point of the land in the middle of the page.</param>
        /// <param name="metres">How much of the land is on it, from left to right.</param>
        /// <param name="closer">With the names of single houses.</param>
        public void Draw(Vector2 middle, float metres, bool closer, Vector3 her, Transform place)
        {
            centre = middle;
            across = metres;
            float wide = Land.East - Land.West, tall = Land.North - Land.South;
            float up = metres * Size.y / Size.x;
            paper.uvRect = new Rect((middle.x - metres * 0.5f - Land.West) / wide, (middle.y - up * 0.5f - Land.South) / tall, metres / wide, up / tall);

            Arrange(closer);
            for (int i = 0; i < names.Length; i++)
            {
                Vector2 at = OnPage(PlaceNames.All[i].At) + beside[i];
                bool shown = fits[i] && On(at, names[i].rectTransform.sizeDelta, PlaceNames.All[i].Turned);
                Show(names[i], shown);
                if (shown) names[i].rectTransform.anchoredPosition = at;
            }

            arrow.anchoredPosition = OnPage(new Vector2(her.x, her.z));
            if (eye == null && Camera.main != null) eye = Camera.main.transform;
            if (eye != null) arrow.localRotation = Quaternion.Euler(0f, 0f, -eye.eulerAngles.y);

            Show(goal, place != null);
            if (place != null) goal.anchoredPosition = Kept(place.position);
            Show(prey, Hunted.HasValue);
            if (Hunted.HasValue) prey.anchoredPosition = Kept(Hunted.Value);
            Rings(closer);
            Signs(shops, Machine.All);
            Signs(crates, Supplies.All);
        }

        /// <summary>On the small one it stays at the edge when it is further away.</summary>
        Vector2 Kept(Vector3 there)
        {
            Vector2 to = OnPage(new Vector2(there.x, there.z)), half = Size * 0.5f - Vector2.one * AtTheEdge;
            return small ? new Vector2(Mathf.Clamp(to.x, -half.x, half.x), Mathf.Clamp(to.y, -half.y, half.y)) : to;
        }

        void Signs<T>(RectTransform[] signs, List<T> all) where T : Component
        {
            int next = 0;
            for (int i = 0; i < all.Count && next < signs.Length; i++)
            {
                Vector3 there = all[i].transform.position;
                Vector2 at = OnPage(new Vector2(there.x, there.z));
                if (!On(at, 6f)) continue;
                signs[next].anchoredPosition = at;
                Show(signs[next++], true);
            }
            for (; next < signs.Length; next++) Show(signs[next], false);
        }

        void Rings(bool closer)
        {
            int next = 0, places = written.Count;
            foreach (var (there, words) in Marks) Ring(there, words);
            foreach (Found one in Found.Everywhere)
            {
                if (next >= rings.Length) break;
                if (Knows(one)) Ring(one.transform.position, Weapon.Of(one.Is).Label);
            }
            for (int i = 0; i < next; i++) Show(ringNames[i], !small && closer && Fits(ringNames[i], rings[i]));
            for (; next < rings.Length; next++) Show(rings[next], false);
            written.RemoveRange(places, written.Count - places);

            void Ring(Vector3 there, string words)
            {
                Vector2 at = OnPage(new Vector2(there.x, there.z));
                if (next >= rings.Length || !On(at, 6f)) return;
                rings[next].anchoredPosition = at;
                Show(rings[next], true);
                ringNames[next].Words = words;
                Write(at + centre * Scale, rings[next].sizeDelta * 0.7f, 0f);
                next++;
            }
        }

        /// <summary>What it is, on whichever side of its ring nothing else is written.</summary>
        bool Fits(HandLettering name, RectTransform ring)
        {
            var size = new Vector2(name.Width, name.rectTransform.sizeDelta.y);
            float half = ring.sizeDelta.x * 0.5f;
            foreach (PlaceNames.Side side in Round)
            {
                Vector2 off = Beside(side, half + Air, size), at = ring.anchoredPosition + off;
                if (!On(at, size, 0f) || !Free(at + centre * Scale, size, 0f)) continue;
                name.rectTransform.anchoredPosition = off;
                Write(at + centre * Scale, size, 0f);
                return true;
            }
            return false;
        }

        // ---- where there is room for a name ----

        /// <summary>
        /// Finds a side for every name on which no other one stands. It looks at the whole land and not only at what is on the page,
        /// so nothing jumps about while she walks.
        /// </summary>
        void Arrange(bool closer)
        {
            if (arranged > 0f && closer == arrangedCloser && Mathf.Abs(Scale / arranged - 1f) < AboutTheSame) return;
            arranged = Scale;
            arrangedCloser = closer;
            written.Clear();
            foreach (int i in Order)
            {
                PlaceNames.Place one = PlaceNames.All[i];
                Vector2 size = names[i].rectTransform.sizeDelta;
                fits[i] = false;
                if (one.Close && !closer) continue;
                for (int turn = -1; turn < Round.Length && !fits[i]; turn++)
                {
                    if (turn >= 0 && one.Beside == PlaceNames.Side.On) break;
                    beside[i] = Beside(turn < 0 ? one.Beside : Round[turn], one.Half * Scale + FromTheWall, size);
                    fits[i] = Free(one.At * Scale + beside[i], size, one.Turned);
                }
                if (fits[i]) Write(one.At * Scale + beside[i], size, one.Turned);
            }
        }

        bool Free(Vector2 at, Vector2 size, float turned)
        {
            for (int piece = 0; piece < Pieces(size, turned); piece++)
            {
                Rect here = Piece(at, size, turned, piece);
                foreach (Rect other in written)
                    if (here.Overlaps(other)) return false;
            }
            return true;
        }

        void Write(Vector2 at, Vector2 size, float turned)
        {
            for (int piece = 0; piece < Pieces(size, turned); piece++) written.Add(Piece(at, size, turned, piece));
        }

        /// <summary>A name that leans is as many small squares, one behind the other.</summary>
        static int Pieces(Vector2 size, float turned) => turned == 0f ? 1 : Mathf.CeilToInt(size.x / size.y);

        static Rect Piece(Vector2 at, Vector2 size, float turned, int piece)
        {
            if (turned == 0f) return new Rect(at - size * 0.5f - Vector2.one * Air, size + Vector2.one * (Air * 2f));
            int all = Pieces(size, turned);
            float along = ((piece + 0.5f) / all - 0.5f) * size.x, half = size.y * 0.5f + Air + 1f;
            var middle = at + new Vector2(Mathf.Cos(turned * Mathf.Deg2Rad), Mathf.Sin(turned * Mathf.Deg2Rad)) * along;
            return new Rect(middle - Vector2.one * half, Vector2.one * (half * 2f));
        }

        Vector2 Size => ((RectTransform)transform).rect.size;
        float Scale => Size.x / across;

        public Vector2 OnPage(Vector2 land) => (land - centre) * Scale;

        bool On(Vector2 at, float inside)
        {
            Vector2 half = Size * 0.5f - Vector2.one * inside;
            return Mathf.Abs(at.x) < half.x && Mathf.Abs(at.y) < half.y;
        }

        /// <summary>Is all of the name on the page?</summary>
        bool On(Vector2 at, Vector2 size, float turned)
        {
            float along = Mathf.Abs(Mathf.Cos(turned * Mathf.Deg2Rad)), up = Mathf.Abs(Mathf.Sin(turned * Mathf.Deg2Rad));
            Vector2 half = Size * 0.5f - new Vector2(size.x * along + size.y * up, size.x * up + size.y * along) * 0.5f;
            return Mathf.Abs(at.x) < half.x && Mathf.Abs(at.y) < half.y;
        }

        /// <summary>From the middle of a place to the middle of its name.</summary>
        static Vector2 Beside(PlaceNames.Side side, float off, Vector2 name)
        {
            switch (side)
            {
                case PlaceNames.Side.Above: return new Vector2(0f, off + name.y * 0.5f);
                case PlaceNames.Side.Below: return new Vector2(0f, -off - name.y * 0.5f);
                case PlaceNames.Side.Left: return new Vector2(-off - name.x * 0.5f, 0f);
                case PlaceNames.Side.Right: return new Vector2(off + name.x * 0.5f, 0f);
                default: return Vector2.zero;
            }
        }

        static void Show(Component one, bool shown)
        {
            if (one.gameObject.activeSelf != shown) one.gameObject.SetActive(shown);
        }
    }
}
