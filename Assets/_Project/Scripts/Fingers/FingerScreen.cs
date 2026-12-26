using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Drawdown
{
    /// <summary>
    /// The glass under the thumbs: a stick wherever the left one lands, the right one looks round, and buttons for everything else.
    /// It only turns fingers into a <see cref="FingerPad"/>; what that means for her is decided where all keys are read.
    /// </summary>
    [DefaultExecutionOrder(-100)] // before anybody asks what was pressed
    public class FingerScreen : MonoBehaviour
    {
        const float DegreesPerUnit = 0.19f, Upwards = 0.8f; // an inch of thumb is about a quarter of a turn
        const float Forgives = 10f; // so far beside a button still counts
        const float Slips = 16f; // a thumb on a button moves a little without meaning to look round
        const float RunsAtLeast = 0.3f; // seconds, so that it is never taken for a tap
        const float LeftPart = 0.46f, FadePerSecond = 8f;
        const float LearnedWalking = 2.5f, LearnedLooking = 70f; // seconds, degrees

        enum Role { Nothing, Stick, Look, Button }

        struct Task
        {
            public Role Role;
            public FingerKey Key;
            public Vector2 From;
            public bool Looks;
        }

        [SerializeField] Canvas canvas;
        [SerializeField] CanvasGroup all, game, lesson;
        [SerializeField] PlayerInputReader wren;
        [SerializeField] Chapter chapter;
        [Tooltip("One for each key, in the same order. The pedals are among them.")]
        [SerializeField] SignDrawn[] buttons = new SignDrawn[0];
        [SerializeField] RectTransform ring, overTheStick;
        [SerializeField] SignDrawn thumb;
        [Tooltip("They can be touched too: the one opens the whole map, the other turns to the next tape.")]
        [SerializeField] CanvasGroup smallMap, tape;

        readonly ThumbStick stick = new ThumbStick();
        readonly Dictionary<int, Task> tasks = new Dictionary<int, Task>();
        readonly List<FingerPlan.Button> plan = new List<FingerPlan.Button>();
        readonly List<int> lifted = new List<int>();

        static Vector4 inset; // left, below, right, above
        Rect safe;
        Vector2Int size;
        FingerPad pad;
        Armed armed;
        Handy handy;
        Rider rider;
        RecorderCarrier carrier;
        Wounds wounds;
        Struggle struggle;
        Torch torch;
        uint down, comes, waits;
        bool aims;
        float runs, walked, looked;

        public IReadOnlyList<FingerPlan.Button> Plan => plan;
        public ThumbStick Stick => stick;
        public bool Shown => all.alpha > 0.5f;
        /// <summary>Dots of the screen for each unit things are placed in.</summary>
        public float Scale => canvas.scaleFactor;
        Vector2 Size => new Vector2(Screen.width, Screen.height) / Scale;

        /// <summary>How far something in this corner has to stay away from the edge, because the glass is round there or has a hole.</summary>
        public static Vector2 Aside(Vector2 corner) => new Vector2(
            corner.x <= 0f ? inset.x : corner.x >= 1f ? -inset.z : 0f,
            corner.y <= 0f ? inset.y : corner.y >= 1f ? -inset.w : 0f);

        /// <summary>Where a button is, in dots of the screen.</summary>
        public Vector2 At(FingerPlan.Button one) => (one.On(Size) + Aside(one.Corner)) * Scale;

        void Awake()
        {
            armed = wren.GetComponent<Armed>();
            handy = wren.GetComponent<Handy>();
            rider = wren.GetComponent<Rider>();
            carrier = wren.GetComponent<RecorderCarrier>();
            wounds = wren.GetComponent<Wounds>();
            struggle = wren.GetComponent<Struggle>();
            torch = wren.GetComponent<Torch>();
            all.alpha = 0f;
        }

        void OnEnable()
        {
            pad = InputSystem.AddDevice<FingerPad>();
            Fingers.Listen(true);
        }

        void OnDisable()
        {
            tasks.Clear();
            Fingers.Listen(false);
            InputSystem.RemoveDevice(pad);
        }

        void Update()
        {
            Fingers.Read();
            Edges();
            bool plays = Fingers.On && wren.isActiveAndEnabled && Time.timeScale > 0f;
            all.alpha = Mathf.Min(game.alpha, Mathf.MoveTowards(all.alpha, plays ? 1f : 0f, FadePerSecond * Menu.Passing));
            var state = new FingerPadState();
            if (plays)
            {
                FingerPlan.For(Situation(), plan);
                Feel(ref state);
                Draw();
            }
            else LetGo();
            InputState.Change(pad, state);
        }

        /// <summary>Another window or another way of holding the phone.</summary>
        void Edges()
        {
            var now = new Vector2Int(Screen.width, Screen.height);
            if (safe == Screen.safeArea && size == now) return;
            safe = Screen.safeArea;
            size = now;
            inset = new Vector4(safe.xMin, safe.yMin, size.x - safe.xMax, size.y - safe.yMax) / Scale;
            Fingers.Tell();
        }

        FingerPlan.Situation Situation()
        {
            Weapon weapon = armed.InHand;
            TapeRecorder recorder = carrier.Recorder;
            Vehicle riding = rider.Riding;
            bool toUse = handy.Near != null || armed.Near != null || wounds.Level > 0 && wounds.Bandages > 0 && wounds.Binding < 0f;
            return new FingerPlan.Situation
            {
                HasRecorder = carrier.Holding,
                RecorderNear = carrier.WithinReach,
                Stowed = carrier.Stowed,
                SomethingOnTape = !recorder.Current.IsBlank,
                Plays = recorder.Mode == TapeRecorder.State.Playing,
                HasWeapon = Array.Exists(armed.Rack, w => w.Hers),
                InHand = weapon != null ? weapon.Is : (Weapon.Kind?)null,
                NeedsRounds = weapon != null && weapon.NeedsRounds && !armed.Loading,
                HasTorch = torch != null,
                Held = struggle.Held,
                CanUse = toUse || rider.Near != null,
                Boards = !toUse && rider.Near != null,
                Riding = riding != null,
                ByStrength = riding != null && riding.ByStrength,
                Silent = riding != null && riding.Floats,
                AtTheRange = chapter.Practising
            };
        }

        void LetGo()
        {
            tasks.Clear();
            stick.Up();
            down = waits = 0;
            aims = false;
            runs = 0f;
        }

        void Feel(ref FingerPadState state)
        {
            uint pressed = 0;
            Vector2 look = Vector2.zero;
            bool onStick = false;
            lifted.Clear();
            comes = 0;
            foreach (Finger finger in Fingers.Now)
            {
                Vector2 at = finger.At / Scale;
                if (finger.Began) Take(finger, at);
                if (!tasks.TryGetValue(finger.Id, out Task task)) continue; // it lay there before the buttons did
                switch (task.Role)
                {
                    case Role.Stick:
                        stick.Drag(at);
                        onStick = true;
                        break;
                    case Role.Look:
                        look += finger.By / Scale;
                        break;
                    case Role.Button:
                        if (!finger.Ended) pressed |= 1u << (int)task.Key;
                        if (task.Looks) look += finger.By / Scale;
                        else if ((at - task.From).magnitude > Slips)
                        {
                            task.Looks = true;
                            tasks[finger.Id] = task;
                        }
                        break;
                }
                if (finger.Ended) lifted.Add(finger.Id);
            }
            foreach (int id in lifted)
            {
                if (tasks[id].Role == Role.Stick) onStick = false;
                tasks.Remove(id);
            }
            if (!onStick) stick.Up();
            // Each touch is one press, and one press needs the button to be up before: if it was not, it goes up now and down in the next picture.
            comes |= waits;
            waits = comes & down;
            down = pressed = (pressed | comes) & ~waits;

            if (armed.InHand == null || struggle.Held) aims = false;
            runs = stick.Beyond ? RunsAtLeast : runs - Time.deltaTime;
            uint keys = pressed & ~Bit(FingerKey.Aim);
            if (aims) keys |= Bit(FingerKey.Aim);
            if (runs > 0f && rider.Riding == null) keys |= Bit(FingerKey.Run);
            state.keys = keys;
            state.move = stick.Way;
            if ((pressed & Bit(FingerKey.Gas)) != 0) state.move.y = 1f;
            if ((pressed & Bit(FingerKey.Brake)) != 0) state.move.y = -1f;
            state.look = new Vector2(look.x, look.y * Upwards) * DegreesPerUnit;
            if (stick.Way != Vector2.zero) walked += Time.deltaTime;
            looked += state.look.magnitude;
        }

        static uint Bit(FingerKey key) => 1u << (int)key;

        /// <summary>A finger has come down. What it is for is decided once.</summary>
        void Take(Finger finger, Vector2 at)
        {
            var task = new Task { Role = Role.Nothing, From = at };
            if (Under(finger.At, at, out FingerKey key))
            {
                task.Role = Role.Button;
                task.Key = key;
            }
            else if (struggle.Held)
            {
                task.Role = Role.Button; // whoever is held may hit anywhere
                task.Key = FingerKey.Strike;
            }
            else if (at.x < Size.x * LeftPart && !Taken(Role.Stick))
            {
                task.Role = Role.Stick;
                stick.Down(at);
            }
            else task.Role = Role.Look;
            if (task.Role == Role.Button && (struggle.Held || !StillOn(task.Key)))
            {
                comes |= Bit(task.Key);
                if (task.Key == FingerKey.Aim) aims = !aims;
            }
            tasks[finger.Id] = task;
        }

        /// <summary>A broad thumb can be two touches, and nobody presses a button that is held down. Only whoever fights is heard each time.</summary>
        bool StillOn(FingerKey key)
        {
            foreach (KeyValuePair<int, Task> one in tasks) if (one.Value.Role == Role.Button && one.Value.Key == key && !lifted.Contains(one.Key)) return true;
            return false;
        }

        bool Taken(Role role)
        {
            foreach (Task one in tasks.Values) if (one.Role == role) return true;
            return false;
        }

        bool Under(Vector2 dots, Vector2 at, out FingerKey key)
        {
            float best = float.MaxValue;
            key = default;
            foreach (FingerPlan.Button one in plan)
            {
                float beside = Vector2.Distance(at, one.On(Size) + Aside(one.Corner)) - one.Wide * 0.5f;
                if (beside > Forgives || beside >= best) continue;
                best = beside;
                key = one.Key;
            }
            if (best < float.MaxValue) return true;
            if (On(smallMap, dots)) key = FingerKey.Map;
            else if (On(tape, dots)) key = FingerKey.Next;
            else return false;
            return !struggle.Held;
        }

        static bool On(CanvasGroup thing, Vector2 dots) => thing.alpha > 0.5f && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)thing.transform, dots);

        void Draw()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                SignDrawn one = buttons[i];
                int place = plan.FindIndex(b => (int)b.Key == i);
                if (one.gameObject.activeSelf != place >= 0) one.gameObject.SetActive(place >= 0);
                if (place < 0) continue;
                FingerPlan.Button wanted = plan[place];
                var box = one.rectTransform;
                box.anchorMin = box.anchorMax = wanted.Corner;
                box.anchoredPosition = wanted.At + Aside(wanted.Corner);
                box.sizeDelta = Vector2.one * wanted.Wide;
                one.Sign = wanted.Sign;
                one.Down = (down & Bit(wanted.Key)) != 0;
                one.Burns = Burns(wanted.Key);
            }
            bool walks = Taken(Role.Stick);
            Vector2 rest = new Vector2(230f, 220f) + Aside(Vector2.zero), middle = walks ? stick.Middle : rest;
            ring.anchoredPosition = overTheStick.anchoredPosition = middle;
            thumb.rectTransform.anchoredPosition = walks ? middle + Vector2.ClampMagnitude(stick.Thumb - middle, ThumbStick.Reach * 1.5f) : rest;
            thumb.Sign = stick.Beyond ? FingerSign.Run : FingerSign.Walk;
            thumb.Burns = stick.Beyond;
            thumb.Down = false;
            bool learns = (walked < LearnedWalking || looked < LearnedLooking) && rider.Riding == null && !struggle.Held;
            lesson.alpha = Mathf.MoveTowards(lesson.alpha, learns ? 1f : 0f, Time.deltaTime * 2f);
        }

        bool Burns(FingerKey key)
        {
            switch (key)
            {
                case FingerKey.Aim: return aims;
                case FingerKey.Torch: return torch.On;
                case FingerKey.Play: return carrier.Recorder.Mode == TapeRecorder.State.Playing;
                case FingerKey.Run: return runs > 0f;
                default: return false;
            }
        }
    }
}
