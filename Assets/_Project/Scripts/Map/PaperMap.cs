using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// The whole map, folded in her pocket. While she reads it everything else waits.
    /// One can look closer, and move it about.
    /// </summary>
    public class PaperMap : MonoBehaviour
    {
        const float Whole = 1200f, Close = 430f, Moves = 420f, Unfolds = 6f; // metres, metres a second, shares a second

        [SerializeField] CanvasGroup all;
        [SerializeField] MapPage page;
        [SerializeField] HandLettering goalWords, closerWords, cornerWords, moveKeys, moveWords, ringWords;
        [SerializeField] PlayerInputReader wren;
        [SerializeField] GoalHud goal;
        [SerializeField] AudioSource hands;
        [SerializeField] AudioClip unfold;

        MenuKeys keys;
        Vector2 middle;
        float across = Whole;
        int shut = -1;

        /// <summary>The story says when she has no time to look at a map.</summary>
        public bool Allowed { get; set; } = true;
        public bool IsOpen { get; private set; }
        /// <summary>It is open, or the key that has just been pressed was for putting it away.</summary>
        public bool Busy => IsOpen || shut == Time.frameCount;
        public bool Closer { get; private set; }
        public MapPage Page => page;

        void Awake() => all.alpha = 0f;
        void OnEnable() => keys = new MenuKeys();

        void OnDisable()
        {
            if (IsOpen) Shut();
            keys.Dispose();
        }

        void Update()
        {
            all.alpha = Mathf.MoveTowards(all.alpha, IsOpen ? 1f : 0f, Unfolds * Menu.Passing);
            if (!IsOpen)
            {
                if (keys.Map && Allowed && Time.timeScale > 0f) Open();
                return;
            }
            if (keys.Map || keys.Back)
            {
                Shut();
                return;
            }
            if (keys.Choose || keys.Click) Look(!Closer);
            if (keys.Number == 0) CornerMap.Wanted = !CornerMap.Wanted;
            if (Closer) middle += keys.Pan * (Moves * Menu.Passing);
            float wants = Closer ? Close : Whole;
            across = Mathf.Lerp(wants, across, Mathf.Exp(-12f * Menu.Passing));
            Draw();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            across = Whole;
            Look(false);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            wren.enabled = false;
            if (unfold != null) hands.PlayOneShot(unfold, 0.4f);
            Draw();
        }

        public void Shut()
        {
            if (!IsOpen) return;
            IsOpen = false;
            shut = Time.frameCount;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (wren != null) wren.enabled = true; // when the street is taken down she may be gone already
        }

        void Look(bool closer)
        {
            Closer = closer;
            Vector3 her = wren.transform.position;
            if (closer) middle = new Vector2(her.x, her.z);
        }

        void Draw()
        {
            float half = across * 0.5f;
            Vector2 centre = new Vector2(Mathf.Clamp(middle.x, Land.West + half, Land.East - half), Mathf.Clamp(middle.y, Land.South + half, Land.North - half));
            if (Closer) middle = centre; // it does not run on behind the edge
            page.Draw(centre, across, across < (Whole + Close) * 0.5f, wren.transform.position, goal != null ? goal.Place : null);
            goalWords.Words = goal != null ? goal.Words : "";
            ringWords.Words = MapPage.RingsMean;
            closerWords.Words = Closer ? "ALL OF IT" : "LOOK CLOSER";
            cornerWords.Words = CornerMap.Wanted ? "HIDE THE SMALL MAP" : "SHOW THE SMALL MAP";
            moveKeys.Words = Closer ? "W A S D" : "";
            moveWords.Words = Closer ? "MOVE IT" : "";
        }
    }
}
