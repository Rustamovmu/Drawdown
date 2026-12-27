using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// The page where the player puts the buttons for fingers where their own thumbs are: touch one, pull it, make it larger or fainter.
    /// It shows every button there can be, on foot or while driving, and the game waits meanwhile.
    /// </summary>
    [DefaultExecutionOrder(-50)] // after the fingers have been read
    public class ButtonsPage : MonoBehaviour
    {
        /// <summary>What can be touched on the panel in the middle, in the order it is wired in.</summary>
        public enum Row { OnFoot, Driving, Smaller, Larger, Fainter, Clearer, StartAgain, Done }

        const float Forgives = 10f, FadePerSecond = 5f, WhileOneMoves = 0.2f;
        public const string Asks = "TOUCH ONE AND PULL IT";

        [SerializeField] Canvas canvas;
        [SerializeField] CanvasGroup all, panel;
        [Tooltip("One for each key, in the same order.")]
        [SerializeField] SignDrawn[] buttons = new SignDrawn[0];
        [SerializeField] StickDrawn ring;
        [SerializeField] HandLettering chosenIs, size, clear;
        [SerializeField] RectTransform[] rows = new RectTransform[0];
        [SerializeField] HandLettering onFoot, driving;
        [SerializeField] Color plain = Color.white, lit = Color.yellow;

        readonly List<FingerPlan.Button> plan = new List<FingerPlan.Button>();
        readonly ThumbStick stick = new ThumbStick();
        Action afterwards;
        FingerKey? chosen;
        bool stickChosen;
        int pulls = -1;
        Vector2 beside;

        public bool IsOpen { get; private set; }
        /// <summary>The buttons for driving, not those for walking.</summary>
        public bool Rides { get; private set; }

        Vector2 Size => new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height) / canvas.scaleFactor;
        public Vector2 Smaller => On(Row.Smaller);
        public Vector2 Larger => On(Row.Larger);
        public Vector2 Fainter => On(Row.Fainter);
        public Vector2 Clearer => On(Row.Clearer);
        Vector2 On(Row row) => rows[(int)row].TransformPoint(rows[(int)row].rect.center);

        /// <summary>Where a button is on this page, in dots of the screen.</summary>
        public Vector2 At(FingerKey key)
        {
            foreach (FingerPlan.Button one in plan) if (one.Key == key) return Middle(one) * canvas.scaleFactor;
            throw new ArgumentException("There is no " + key + " on this page");
        }

        public Vector2 StickAt => stick.Middle * canvas.scaleFactor;

        /// <summary>What the panel in the middle covers on a screen of so many units.</summary>
        public Rect Panel(Vector2 screen)
        {
            var it = (RectTransform)panel.transform;
            return new Rect(Vector2.Scale(it.anchorMin, screen) + it.anchoredPosition - it.sizeDelta * 0.5f, it.sizeDelta);
        }

        Vector2 Middle(FingerPlan.Button one) => one.On(Size) + FingerScreen.Aside(one.Corner);

        void Awake()
        {
            all.alpha = 0f;
            Show(false);
        }

        /// <param name="whenDone">Back to the list that led here.</param>
        public void Open(Action whenDone)
        {
            afterwards = whenDone;
            IsOpen = true;
            Turn(false);
            Show(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            pulls = -1;
            Choices.KeepButtons();
            afterwards?.Invoke();
        }

        void Turn(bool toDriving)
        {
            Rides = toDriving;
            chosen = null;
            stickChosen = false;
            pulls = -1;
        }

        void Show(bool on)
        {
            for (int i = 0; i < transform.childCount; i++) transform.GetChild(i).gameObject.SetActive(on);
        }

        void Update()
        {
            if (!IsOpen && all.alpha <= 0f) return;
            all.alpha = Mathf.MoveTowards(all.alpha, IsOpen ? 1f : 0f, FadePerSecond * Menu.Passing);
            if (!IsOpen)
            {
                if (all.alpha <= 0f) Show(false);
                return;
            }
            Arrange();
            foreach (Finger finger in Fingers.Now)
            {
                Vector2 at = finger.At / canvas.scaleFactor;
                if (finger.Began && pulls < 0) Take(finger, at);
                else if (finger.Id == pulls)
                {
                    if (finger.By != Vector2.zero) Pull(at + beside);
                    if (finger.Ended) pulls = -1;
                }
                if (!IsOpen) return;
            }
            Arrange();
            Draw();
        }

        void Arrange()
        {
            plan.Clear();
            plan.AddRange(FingerPlan.Everything(Rides, !CornerMap.Wanted));
            OwnButtons.Arrange(Rides, plan, Size);
            OwnButtons.Arrange(stick, Size);
        }

        /// <summary>A button first, whatever lies under it: otherwise one that was dropped on the panel could never be fetched again.</summary>
        void Take(Finger finger, Vector2 at)
        {
            float best = Forgives;
            FingerKey? found = null;
            bool stickFound = false;
            foreach (FingerPlan.Button one in plan)
            {
                float away = Vector2.Distance(at, Middle(one)) - one.Wide * 0.5f;
                if (away >= best) continue;
                best = away;
                found = one.Key;
                beside = Middle(one) - at;
            }
            if (!Rides && found == null && Vector2.Distance(at, stick.Middle) < stick.Far + Forgives)
            {
                stickFound = true;
                beside = stick.Middle - at;
            }
            if (found != null || stickFound)
            {
                chosen = found;
                stickChosen = stickFound;
                pulls = finger.Id;
                return;
            }
            for (int i = 0; i < rows.Length; i++) if (RectTransformUtility.RectangleContainsScreenPoint(rows[i], finger.At)) Press((Row)i);
        }

        void Pull(Vector2 to)
        {
            if (stickChosen) OwnButtons.PutStick(to, Size);
            else if (chosen != null) OwnButtons.Put(Rides, chosen.Value, to, Size);
        }

        void Press(Row row)
        {
            switch (row)
            {
                case Row.OnFoot: Turn(false); break;
                case Row.Driving: Turn(true); break;
                case Row.Smaller: Grow(-1); break;
                case Row.Larger: Grow(1); break;
                case Row.Fainter: Fade(-1); break;
                case Row.Clearer: Fade(1); break;
                case Row.StartAgain:
                    OwnButtons.Forget(Rides);
                    Turn(Rides);
                    break;
                case Row.Done: Close(); break;
            }
        }

        void Grow(int by)
        {
            if (stickChosen) OwnButtons.ResizeStick(by);
            else if (chosen != null) OwnButtons.Resize(Rides, chosen.Value, by);
        }

        void Fade(int by)
        {
            if (stickChosen) OwnButtons.FadeStick(by);
            else if (chosen != null) OwnButtons.Fade(Rides, chosen.Value, by);
        }

        void Draw()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int place = plan.FindIndex(b => (int)b.Key == i);
                buttons[i].gameObject.SetActive(place >= 0);
                if (place < 0) continue;
                FingerPlan.Button one = plan[place];
                FingerScreen.Stand(buttons[i], one, OwnButtons.Of(Rides, one.Key).Clear);
                buttons[i].Burns = chosen == one.Key;
            }
            ring.gameObject.SetActive(!Rides);
            FingerScreen.Stand(ring, stick, OwnButtons.OfStick.Clear);
            ring.Show(Vector2.zero, stickChosen, stickChosen);
            bool any = stickChosen || chosen != null;
            OwnButtons.Place place2 = stickChosen ? OwnButtons.OfStick : chosen != null ? OwnButtons.Of(Rides, chosen.Value) : default;
            chosenIs.Words = stickChosen ? "WALK" : chosen != null ? Name(chosen.Value) : Asks;
            size.Words = any ? "SIZE  " + Mathf.RoundToInt(place2.Size * 100f) : "SIZE";
            clear.Words = any ? "HOW CLEAR  " + Mathf.RoundToInt(place2.Clear * 100f) : "HOW CLEAR";
            onFoot.color = Rides ? plain : lit;
            driving.color = Rides ? lit : plain;
            panel.alpha = Mathf.MoveTowards(panel.alpha, pulls >= 0 ? WhileOneMoves : 1f, FadePerSecond * 2f * Menu.Passing);
        }

        string Name(FingerKey key)
        {
            switch (key)
            {
                case FingerKey.Strike: return "STRIKE, SHOOT";
                case FingerKey.Jump: return "JUMP";
                case FingerKey.Sneak: return "SNEAK";
                case FingerKey.Aim: return "AIM";
                case FingerKey.Draw: return "DRAW, PUT AWAY";
                case FingerKey.Record: return "RECORD, LOAD";
                case FingerKey.Play: return "PLAY THE TAPE";
                case FingerKey.PutDown: return "PUT DOWN, THROW";
                case FingerKey.Throw: return "HORN, BELL";
                case FingerKey.Torch: return "FLASHLIGHT";
                case FingerKey.Use: return Rides ? "GET OUT" : "USE, GET IN";
                case FingerKey.Map: return "MAP";
                case FingerKey.Stop: return "PAUSE";
                case FingerKey.Gas: return "FORWARDS";
                case FingerKey.Brake: return "BACKWARDS";
                case FingerKey.Left: return "LEFT";
                case FingerKey.Right: return "RIGHT";
                default: return key.ToString().ToUpperInvariant();
            }
        }
    }
}
