using UnityEngine;

namespace Drawdown
{
    /// <summary>What she means to do next, written down when it changes and shown again when she asks. A ring is drawn round where that is.</summary>
    public class GoalHud : MonoBehaviour
    {
        const float Shows = 9f, FadePerSecond = 3f, LettersPerSecond = 24f, Edge = 120f, AboveTheTape = 270f, AboveTheMap = 372f, MapWide = 330f, Head = 1.7f;

        [SerializeField] CanvasGroup all, mark;
        [SerializeField] HandLettering words, far, hint;
        [SerializeField] RectTransform ring;
        [SerializeField] AudioSource pencil;
        [SerializeField] AudioClip[] writing = new AudioClip[0];
        [SerializeField] Transform wren;

        Transform place;
        Camera eye;
        float since = 99f;
        int times;

        public string Words => words.Words;
        public Transform Place => place;
        /// <summary>What the key beside it does.</summary>
        public string Hint { get => hint.Words; set => hint.Words = value; }
        /// <summary>She is looking it up.</summary>
        public bool Asked { get; set; }
        /// <summary>Somebody talks to her, and she has no thought for it.</summary>
        public bool Quiet { get; set; }
        public bool Shown => Words != "" && !Quiet && (Asked || since < Shows);

        public void Aim(string goal, Transform where)
        {
            place = where;
            if (goal == words.Words) return;
            words.Words = goal;
            since = 0f;
            if (goal != "" && writing.Length > 0) pencil.PlayOneShot(writing[times++ % writing.Length]);
        }

        /// <summary>Shows it once more, as when she has just come back.</summary>
        public void Remind() => since = Mathf.Min(since, 2f);

        void LateUpdate()
        {
            float dt = Menu.Passing;
            since += Time.deltaTime;
            words.Written = Mathf.FloorToInt(since * LettersPerSecond);
            all.alpha = Mathf.MoveTowards(all.alpha, Shown ? 1f : 0f, FadePerSecond * dt);
            mark.alpha = Mathf.MoveTowards(mark.alpha, Shown && place != null ? 1f : 0f, FadePerSecond * dt);
            if (place == null || mark.alpha <= 0f) return;
            if (eye == null) eye = Camera.main;
            if (eye == null) return;

            Vector3 seen = eye.WorldToViewportPoint(place.position + Vector3.up * Head);
            Vector2 size = ((RectTransform)ring.parent).rect.size, at = new Vector2(seen.x - 0.5f, seen.y - 0.5f);
            if (seen.z < 0f) at = new Vector2(at.x > 0f ? -1f : 1f, -0.3f); // behind her: she has to turn round
            Vector2 half = size * 0.5f - Vector2.one * Edge;
            at = Vector2.Scale(at, size);
            at.x = Mathf.Clamp(at.x, -half.x, half.x);
            float least = at.x < MapWide + 40f - size.x * 0.5f ? AboveTheMap : AboveTheTape;
            ring.anchoredPosition = new Vector2(at.x, Mathf.Clamp(at.y, least - size.y * 0.5f, half.y));
            float metres = Vector3.Distance(wren.position, place.position);
            far.Words = metres > 6f ? Mathf.RoundToInt(metres) + " M" : "";
        }
    }
}
