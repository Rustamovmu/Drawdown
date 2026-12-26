using UnityEngine;

namespace Drawdown
{
    /// <summary>The small map at the bottom left: the streets round her, and where she is.</summary>
    public class CornerMap : MonoBehaviour
    {
        const float OnFoot = 170f, Driving = 330f, FastEnough = 14f, Widens = 60f; // metres, metres a second
        const float AsksEvery = 0.4f;
        static readonly Color Dry = Color.white, Drowned = new Color(0.46f, 0.70f, 0.66f);

        [SerializeField] CanvasGroup all;
        [SerializeField] MapPage page;
        [SerializeField] HandLettering where, key;
        [SerializeField] Rider wren;
        [SerializeField] GoalHud goal;
        [SerializeField] Crossing crossing;

        float across = OnFoot, untilAsked;

        /// <summary>Whether whoever plays wants to see it at all.</summary>
        public static bool Wanted
        {
            get => PlayerPrefs.GetInt("map", 1) == 1;
            set => PlayerPrefs.SetInt("map", value ? 1 : 0);
        }

        public MapPage Page => page;
        public string Where => where.Words;
        public bool Shown => all.alpha > 0f;

        void OnEnable() => all.alpha = Wanted ? 1f : 0f;

        void LateUpdate()
        {
            all.alpha = Wanted ? 1f : 0f;
            if (!Wanted) return;
            key.enabled = !Fingers.On; // whoever has fingers touches it
            Vector3 her = wren.transform.position;
            float wants = wren.Riding != null ? Mathf.Lerp(OnFoot, Driving, Mathf.Abs(wren.Riding.Speed) / FastEnough) : OnFoot;
            across = Mathf.MoveTowards(across, wants, Widens * Time.deltaTime);
            page.Draw(new Vector2(her.x, her.z), across, true, her, goal != null ? goal.Place : null);

            untilAsked -= Time.deltaTime;
            if (untilAsked > 0f) return;
            untilAsked = AsksEvery;
            bool there = crossing != null && crossing.Here == Town.LowTown;
            page.Tint = there ? Drowned : Dry;
            where.Words = there ? "LOW TOWN" : PlaceNames.Where(her);
        }
    }
}
