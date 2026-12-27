using UnityEngine;

namespace Drawdown
{
    /// <summary>What she means to do next, written down when it changes and shown again when she asks. A ring is drawn round where that is.</summary>
    public class GoalHud : MonoBehaviour
    {
        const float Shows = 9f, FadePerSecond = 3f, LettersPerSecond = 24f, Edge = 120f, AboveTheTape = 270f, AboveTheHunt = 437f, AboveTheLargeHunt = 496f, MapWide = 385f, Head = 1.7f; // on the map stands what she hunts
        const float Buttons = 620f, Stick = 440f, AboveTheStick = 470f, UnderTheHunt = 310f, Larger = 1.33f;
        const int LargeRow = 30;

        [SerializeField] CanvasGroup all, mark;
        [SerializeField] HandLettering words, below, far, away, key, hint;
        [SerializeField] RectTransform ring;
        [SerializeField] AudioSource pencil;
        [SerializeField] AudioClip[] writing = new AudioClip[0];
        [SerializeField] Transform wren;

        Transform place;
        Camera eye;
        string goal = "";
        Vector2 usual;
        float usualAt, since = 99f;
        int times;

        public string Words => goal;
        public Transform Place => place;
        /// <summary>What the key beside it does.</summary>
        public string Hint { get => hint.Words; set => hint.Words = value; }
        /// <summary>She is looking it up.</summary>
        public bool Asked { get; set; }
        /// <summary>Somebody talks to her, and she has no thought for it.</summary>
        public bool Quiet { get; set; }
        public bool Shown => Words != "" && !Quiet && (Asked || since < Shows);

        public void Aim(string what, Transform where)
        {
            place = where;
            if (what == goal) return;
            goal = what;
            Write();
            since = 0f;
            if (goal != "" && writing.Length > 0) pencil.PlayOneShot(writing[times++ % writing.Length]);
        }

        /// <summary>Shows it once more, as when she has just come back.</summary>
        public void Remind() => since = Mathf.Min(since, 2f);

        /// <summary>Where the ring is drawn, from the middle of a screen of this size: never on what stands in the corners, nor under a thumb.</summary>
        /// <param name="seen">Where the place is, from the middle, in shares of the screen.</param>
        public static Vector2 Within(Vector2 seen, Vector2 size, bool fingers, bool large = false)
        {
            Vector2 half = size * 0.5f - Vector2.one * Edge, at = Vector2.Scale(seen, size);
            at.x = Mathf.Clamp(at.x, -half.x, fingers ? size.x * 0.5f - Buttons : half.x);
            bool left = at.x < (fingers ? Stick : MapWide + 40f) - size.x * 0.5f;
            float least = fingers ? left ? AboveTheStick : Edge : left ? large ? AboveTheLargeHunt : AboveTheHunt : AboveTheTape, most = fingers && left ? half.y - UnderTheHunt : half.y;
            return new Vector2(at.x, Mathf.Clamp(at.y, least - size.y * 0.5f, most));
        }

        void Awake()
        {
            usual = words.rectTransform.sizeDelta;
            usualAt = words.rectTransform.anchoredPosition.y;
        }

        void OnEnable()
        {
            Fingers.Changed += Write;
            Write();
        }

        void OnDisable() => Fingers.Changed -= Write;

        /// <summary>
        /// Large letters need two rows, and fingers no key to look it up: it stands on the map. How far it is stands below then,
        /// because at the ring, in the middle of the picture, it would lie across what people say.
        /// </summary>
        void Write()
        {
            string[] rows = Choices.Large ? Lines.Wrap(goal, LargeRow, 2) : new[] { goal };
            words.Words = rows[0];
            below.Words = rows.Length > 1 ? rows[1] : "";
            Vector2 box = Choices.Large ? new Vector2(usual.x, usual.y * Larger) : usual;
            words.rectTransform.sizeDelta = below.rectTransform.sizeDelta = away.rectTransform.sizeDelta = box;
            float row = box.y * 1.45f, down = rows.Length > 1 ? row : 0f;
            below.rectTransform.anchoredPosition = new Vector2(0f, usualAt - row);
            away.rectTransform.anchoredPosition = new Vector2(0f, usualAt - row - down);
            foreach (RectTransform one in new[] { key.rectTransform, hint.rectTransform }) one.anchoredPosition = new Vector2(one.anchoredPosition.x, usualAt - 32f - down);
            key.enabled = hint.enabled = !Fingers.On;
        }

        void LateUpdate()
        {
            float dt = Menu.Passing;
            since += Time.deltaTime;
            int letters = Mathf.FloorToInt(since * LettersPerSecond);
            words.Written = letters;
            below.Written = letters - words.Words.Length;
            all.alpha = Mathf.MoveTowards(all.alpha, Shown ? 1f : 0f, FadePerSecond * dt);
            mark.alpha = Mathf.MoveTowards(mark.alpha, Shown && place != null ? 1f : 0f, FadePerSecond * dt);
            if (place == null) away.Words = "";
            if (place == null || mark.alpha <= 0f) return;
            if (eye == null) eye = Camera.main;
            if (eye == null) return;

            Vector3 seen = eye.WorldToViewportPoint(place.position + Vector3.up * Head);
            Vector2 size = ((RectTransform)ring.parent).rect.size, at = new Vector2(seen.x - 0.5f, seen.y - 0.5f);
            if (seen.z < 0f) at = new Vector2(at.x > 0f ? -1f : 1f, -0.3f); // behind her: she has to turn round
            ring.anchoredPosition = Within(at, size, Fingers.On, Choices.Large);
            float metres = Vector3.Distance(wren.position, place.position);
            string so = metres > 6f ? Mathf.RoundToInt(metres) + " M" : "";
            far.Words = Fingers.On ? "" : so;
            away.Words = Fingers.On ? so : "";
        }
    }
}
