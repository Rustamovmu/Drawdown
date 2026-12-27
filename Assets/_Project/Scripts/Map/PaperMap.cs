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
        const float Still = 14f, Pulled = 1.25f; // dots of a screen 900 high, and times as far apart

        [SerializeField] CanvasGroup all;
        [SerializeField] MapPage page;
        [SerializeField] HandLettering goalWords, closerWords, cornerWords, moveKeys, moveWords, ringWords;
        [Tooltip("The sign of the one she hunts, and what it means.")]
        [SerializeField] GameObject[] hunted = new GameObject[0];
        [SerializeField] PlayerInputReader wren;
        [SerializeField] GoalHud goal;
        [Tooltip("What only keys need, and what only fingers need.")]
        [SerializeField] GameObject[] forKeys = new GameObject[0], forFingers = new GameObject[0];
        [SerializeField] RectTransform close, cornerRow;
        [SerializeField] AudioSource hands;
        [SerializeField] AudioClip unfold;

        MenuKeys keys;
        Vector2 middle;
        float across = Whole;
        int shut = -1, finger;
        float moved, apart;

        /// <summary>The story says when she has no time to look at a map.</summary>
        public bool Allowed { get; set; } = true;
        public bool IsOpen { get; private set; }
        /// <summary>It is open, or the key that has just been pressed was for putting it away.</summary>
        public bool Busy => IsOpen || shut == Time.frameCount;
        public bool Closer { get; private set; }
        /// <summary>East and north, of what lies in the middle of the page.</summary>
        public Vector2 Middle => middle;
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
            if (Fingers.On) Feel();
            if (!IsOpen) return;
            if (keys.Choose || keys.Click && !Fingers.On) Look(!Closer);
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
            finger = 0; // the one that opened it has nothing to do with it any more
            foreach (GameObject one in forKeys) one.SetActive(!Fingers.On);
            foreach (GameObject one in forFingers) one.SetActive(Fingers.On);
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

        /// <summary>A touch looks closer at that place, and a drag moves the map. Two fingers pull it nearer or push it away.</summary>
        void Feel()
        {
            float unit = Screen.height / 900f;
            if (Fingers.Now.Count == 2)
            {
                float now = Vector2.Distance(Fingers.Now[0].At, Fingers.Now[1].At);
                if (Fingers.Now[0].Began || Fingers.Now[1].Began) apart = now;
                finger = 0;
                if (Closer ? now * Pulled > apart : now < apart * Pulled) return;
                Vector2 between = (Fingers.Now[0].At + Fingers.Now[1].At) * 0.5f;
                apart = now;
                if (Closer) Look(false);
                else LookAt(between);
                return;
            }
            foreach (Finger one in Fingers.Now)
            {
                if (one.Began)
                {
                    if (RectTransformUtility.RectangleContainsScreenPoint(close, one.At))
                    {
                        Shut();
                        return;
                    }
                    if (RectTransformUtility.RectangleContainsScreenPoint(cornerRow, one.At)) CornerMap.Wanted = !CornerMap.Wanted;
                    if (!RectTransformUtility.RectangleContainsScreenPoint(Sheet, one.At)) continue;
                    finger = one.Id;
                    moved = 0f;
                }
                if (one.Id != finger || finger == 0) continue;
                moved += one.By.magnitude / unit;
                if (Closer) middle -= one.By * (across / (Sheet.rect.width * Sheet.lossyScale.x));
                if (!one.Ended) continue;
                if (moved < Still) LookAt(one.At);
                finger = 0;
            }
        }

        RectTransform Sheet => (RectTransform)page.transform;

        /// <summary>Closer at the place that was touched, or at all of it again.</summary>
        void LookAt(Vector2 dots)
        {
            Vector2 place = middle;
            if (!Closer && RectTransformUtility.ScreenPointToLocalPointInRectangle(Sheet, dots, null, out Vector2 at))
                place = new Vector2((Land.West + Land.East) * 0.5f, (Land.South + Land.North) * 0.5f) + at / Sheet.rect.width * across;
            Look(!Closer);
            if (Closer) middle = place;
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
            foreach (GameObject one in hunted) one.SetActive(MapPage.Hunted.HasValue);
            closerWords.Words = Fingers.On ? Closer ? "TOUCH IT TO SEE ALL OF IT" : "TOUCH IT TO LOOK CLOSER" : Closer ? "ALL OF IT" : "LOOK CLOSER";
            cornerWords.Words = CornerMap.Wanted ? "HIDE THE SMALL MAP" : "SHOW THE SMALL MAP";
            moveKeys.Words = Closer && !Fingers.On ? "W A S D" : "";
            moveWords.Words = !Closer ? "" : Fingers.On ? "DRAG IT TO MOVE IT" : "MOVE IT";
        }
    }
}
