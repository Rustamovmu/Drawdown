using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Drawdown
{
    /// <summary>
    /// The glass under the thumbs: a stick that stays where it is, or two arrows for each thumb while she drives, few buttons, and everywhere else looks round.
    /// It only turns fingers into a <see cref="FingerPad"/>; what that means for her is decided where all keys are read.
    /// </summary>
    [DefaultExecutionOrder(-100)] // before anybody asks what was pressed
    public class FingerScreen : MonoBehaviour
    {
        const float DegreesPerUnit = 0.19f, Upwards = 0.8f; // an inch of thumb is about a quarter of a turn
        const float Forgives = 10f, ForgivesArrows = 36f; // so far beside a button still counts
        const float Slips = 16f; // a thumb on a button moves a little without meaning to look round
        const float RunsAtLeast = 0.3f; // seconds, so that it is never taken for a tap
        const float GetsReady = 0.35f; // seconds on the button that puts the recorder down, and she will throw it
        const float LooksDown = 0.35f; // seconds before she sees that the gun is empty
        const float TurnsTheWheel = 5f, LetsItGo = 10f; // of the whole way in a second
        const float AllHerStrength = 46f, StillAllOfIt = 72f; // units below the running figure
        const float SlowEnough = 0.8f; // of the speed at which she can get out
        const float FadePerSecond = 8f;
        const float LearnedWalking = 2.5f, LearnedLooking = 70f; // seconds, degrees
        enum Role { Nothing, Stick, Look, Button, Arrow, PutsDown }

        struct Task
        {
            public Role Role;
            /// <summary>What it lies on, and what the rest of the game hears of it.</summary>
            public FingerKey On, Does;
            public Vector2 From;
            public bool Looks;
            public float Since;
        }

        [SerializeField] Canvas canvas;
        [SerializeField] CanvasGroup all, game;
        [Tooltip("The two hints of the first minute. Each goes as soon as it has been done.")]
        [SerializeField] CanvasGroup walking, looking;
        [SerializeField] PlayerInputReader wren;
        [SerializeField] Chapter chapter;
        [Tooltip("One for each key, in the same order. The arrows are among them.")]
        [SerializeField] SignDrawn[] buttons = new SignDrawn[0];
        [SerializeField] StickDrawn ring;
        [SerializeField] RectTransform overTheStick;
        [Tooltip("The running figure over the stick, and what shows that the weapon in the corner can be touched.")]
        [SerializeField] SignDrawn runsOn, nextOne;
        [Tooltip("They can be touched too: the first opens the whole map, the others turn to the next tape and the next weapon.")]
        [SerializeField] CanvasGroup smallMap, tape, inHerHand;
        [Tooltip("What she could take. It is written up to the button for it, wherever that is.")]
        [SerializeField] RectTransform couldTake;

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
        HandLettering couldSay;
        Torch torch;
        Fists fists;
        uint down, lit, comes, waits;
        bool aims, leaves, hard, getsReady;
        float runs, wheel, emptyFor, walked, looked;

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
        public Vector2 At(FingerPlan.Button one) => Middle(one) * Scale;

        void Awake()
        {
            armed = wren.GetComponent<Armed>();
            handy = wren.GetComponent<Handy>();
            rider = wren.GetComponent<Rider>();
            carrier = wren.GetComponent<RecorderCarrier>();
            wounds = wren.GetComponent<Wounds>();
            struggle = wren.GetComponent<Struggle>();
            torch = wren.GetComponent<Torch>();
            fists = wren.GetComponent<Fists>();
            couldSay = couldTake.Find("Words").GetComponent<HandLettering>();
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
            Phone.KeepsEdges = false;
        }

        void Update()
        {
            Fingers.Read();
            Edges();
            OwnButtons.Arrange(stick, Size);
            bool plays = Fingers.On && wren.isActiveAndEnabled && Time.timeScale > 0f;
            Phone.KeepsEdges = plays;
            all.alpha = Mathf.Min(game.alpha, Mathf.MoveTowards(all.alpha, plays ? 1f : 0f, FadePerSecond * Menu.Passing));
            var state = new FingerPadState();
            if (plays)
            {
                FingerPlan.For(Situation(), plan);
                OwnButtons.Arrange(rider.Riding != null, plan, Size);
                Feel(ref state);
                Draw();
            }
            else
            {
                LetGo();
                nextOne.gameObject.SetActive(false);
            }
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
            Phone.KeepsEdges = false; // they are somewhere else now, and asked for again at once
            Fingers.Tell();
        }

        FingerPlan.Situation Situation()
        {
            Weapon weapon = armed.InHand;
            TapeRecorder recorder = carrier.Recorder;
            Vehicle riding = rider.Riding;
            bool toUse = handy.Near != null && !wren.TakesInPassing(handy.Near) || armed.Near != null && !wren.TakesInPassing(armed.Near) || wounds.Level > 0 && wounds.Bandages > 0 && wounds.Binding < 0f;
            return new FingerPlan.Situation
            {
                HasRecorder = carrier.Holding,
                RecorderNear = carrier.WithinReach,
                Stowed = carrier.Stowed,
                SomethingOnTape = !recorder.Current.IsBlank,
                Plays = recorder.Mode == TapeRecorder.State.Playing,
                HasWeapon = Array.Exists(armed.Rack, w => w.Hers),
                InHand = weapon != null ? weapon.Is : (Weapon.Kind?)null,
                NeedsRounds = weapon != null && weapon.NeedsRounds && weapon.Loaded * 2 <= weapon.Can.Holds && !armed.Loading,
                HasTorch = torch != null,
                Held = struggle.Held,
                CanUse = toUse || rider.Near != null,
                Boards = !toUse && rider.Near != null,
                Riding = riding != null,
                ByStrength = riding != null && riding.ByStrength,
                Silent = riding != null && riding.Floats,
                AtTheRange = chapter.Practising,
                GetsReadyToThrow = getsReady,
                NoSmallMap = !CornerMap.Wanted
            };
        }

        void LetGo()
        {
            tasks.Clear();
            stick.Up();
            stick.Drop();
            down = lit = waits = 0;
            aims = leaves = hard = getsReady = false;
            runs = wheel = emptyFor = 0f;
        }

        void Feel(ref FingerPadState state)
        {
            Vehicle riding = rider.Riding;
            uint pressed = 0;
            Vector2 look = Vector2.zero, arrows = Vector2.zero;
            bool harder = false;
            lifted.Clear();
            comes = lit = 0;
            getsReady = false;
            foreach (Finger finger in Fingers.Now)
            {
                Vector2 at = finger.At / Scale;
                if (finger.Began) Take(finger, at);
                if (!tasks.TryGetValue(finger.Id, out Task task)) continue; // it lay there before the buttons did
                switch (task.Role)
                {
                    case Role.Stick:
                        stick.Drag(at, Time.deltaTime);
                        if (finger.Ended) stick.Up();
                        break;
                    case Role.Look:
                        look += finger.By / Scale;
                        break;
                    case Role.Arrow:
                        task.On = Slid(task.On, at);
                        if (finger.Ended) break;
                        lit |= Bit(task.On);
                        arrows += Way(task.On);
                        harder |= task.On == FingerKey.Gas && at.y > Strength.y - (hard ? StillAllOfIt : AllHerStrength);
                        break;
                    case Role.Button:
                    case Role.PutsDown:
                        bool ready = task.Role == Role.PutsDown && Time.time - task.Since >= GetsReady;
                        if (!finger.Ended)
                        {
                            lit |= Bit(task.On);
                            getsReady |= ready;
                            if (task.Role == Role.Button) pressed |= Bit(task.Does);
                        }
                        else if (task.Role == Role.PutsDown && carrier.Holding && !struggle.Held) comes |= Bit(ready ? FingerKey.Throw : FingerKey.PutDown);
                        if (task.Looks) look += finger.By / Scale;
                        else task.Looks = (at - task.From).magnitude > Slips;
                        break;
                }
                tasks[finger.Id] = task;
                if (finger.Ended) lifted.Add(finger.Id);
            }
            foreach (int id in lifted) tasks.Remove(id);

            hard = harder && riding != null && riding.ByStrength;
            if (riding == null || arrows.y != 0f) leaves = false; // or she has thought better of it
            if (leaves)
            {
                if (Mathf.Abs(riding.Speed) > riding.SafeToLeave * SlowEnough) arrows.y = -Mathf.Sign(riding.Speed);
                else
                {
                    comes |= Bit(FingerKey.Use);
                    leaves = false;
                }
            }
            LoadsItself();
            // Each touch is one press, and one press needs the button to be up before: if it was not, it goes up now and down in the next picture.
            comes |= waits;
            waits = comes & down;
            down = pressed = (pressed | comes) & ~waits;

            if (armed.InHand == null || struggle.Held) aims = false;
            if (aims || struggle.Held || riding != null) stick.Drop();
            runs = stick.Beyond ? RunsAtLeast : runs - Time.deltaTime;
            uint keys = pressed & ~Bit(FingerKey.Aim);
            if (aims) keys |= Bit(FingerKey.Aim);
            if (riding == null ? runs > 0f : hard) keys |= Bit(FingerKey.Run);
            state.keys = keys;
            wheel = riding == null ? 0f : Mathf.MoveTowards(wheel, arrows.x, (arrows.x * wheel <= 0f && wheel != 0f ? LetsItGo : TurnsTheWheel) * Time.deltaTime);
            state.move = riding == null ? stick.Way : new Vector2(wheel, arrows.y);
            state.look = new Vector2(look.x, look.y * Upwards) * DegreesPerUnit;
            if (stick.Way != Vector2.zero) walked += Time.deltaTime;
            looked += state.look.magnitude;
        }

        /// <summary>Nobody stands there with an empty gun as long as there are rounds in a pocket.</summary>
        void LoadsItself()
        {
            Weapon weapon = armed.InHand;
            bool empty = weapon != null && weapon.Loaded == 0 && weapon.NeedsRounds && !armed.Loading;
            emptyFor = empty ? emptyFor + Time.deltaTime : 0f;
            if (emptyFor < LooksDown) return;
            emptyFor = 0f;
            comes |= Bit(FingerKey.Record);
        }

        static uint Bit(FingerKey key) => 1u << (int)key;

        static bool IsArrow(FingerKey key) => key == FingerKey.Gas || key == FingerKey.Brake || key == FingerKey.Left || key == FingerKey.Right;

        static Vector2 Way(FingerKey arrow) => arrow == FingerKey.Gas ? Vector2.up : arrow == FingerKey.Brake ? Vector2.down : arrow == FingerKey.Left ? Vector2.left : Vector2.right;

        /// <summary>From one arrow to its partner a thumb slides. It need not be lifted.</summary>
        FingerKey Slid(FingerKey from, Vector2 at)
        {
            FingerKey partner = from == FingerKey.Gas ? FingerKey.Brake : from == FingerKey.Brake ? FingerKey.Gas : from == FingerKey.Left ? FingerKey.Right : FingerKey.Left;
            return Away(partner, at) < Away(from, at) - Slips ? partner : from;
        }

        float Away(FingerKey key, Vector2 at)
        {
            foreach (FingerPlan.Button one in plan) if (one.Key == key) return Vector2.Distance(at, Middle(one));
            return float.MaxValue * 0.5f;
        }

        Vector2 Middle(FingerPlan.Button one) => one.On(Size) + Aside(one.Corner);

        /// <summary>Where the running figure is while she drives.</summary>
        Vector2 Strength
        {
            get
            {
                foreach (FingerPlan.Button one in plan) if (one.Key == FingerKey.Gas) return FingerPlan.Strength(one, Size) + Aside(one.Corner);
                return stick.Sign;
            }
        }

        /// <summary>A finger has come down. What it is for is decided once.</summary>
        void Take(Finger finger, Vector2 at)
        {
            var task = new Task { Role = Role.Nothing, From = at, Since = Time.time };
            if (Under(finger.At, at, out FingerKey key)) Presses(ref task, key);
            else if (struggle.Held) Presses(ref task, FingerKey.Strike); // whoever is held may hit anywhere
            else if (rider.Riding == null && stick.Takes(at))
            {
                if (!Taken(Role.Stick))
                {
                    task.Role = Role.Stick;
                    stick.Down(at);
                }
            }
            else task.Role = Role.Look;
            tasks[finger.Id] = task;
        }

        void Presses(ref Task task, FingerKey key)
        {
            task.On = task.Does = key;
            task.Role = IsArrow(key) ? Role.Arrow : Role.Button;
            if (task.Role == Role.Arrow) return;
            if (!struggle.Held && StillOn(key, out Task other))
            {
                task.Does = other.Does;
                task.Role = other.Role == Role.Button ? Role.Button : Role.Nothing;
                return;
            }
            Vehicle riding = rider.Riding;
            if (key == FingerKey.PutDown && carrier.Holding) task.Role = Role.PutsDown; // which of the two it is, she knows when the thumb lets go
            else if (key == FingerKey.Use && riding != null && Mathf.Abs(riding.Speed) > riding.SafeToLeave)
            {
                task.Role = Role.Nothing;
                leaves = true;
            }
            else
            {
                if (key == FingerKey.Strike && !struggle.Held && fists.KickComesNext) task.Does = FingerKey.Kick;
                comes |= Bit(task.Does);
                if (key == FingerKey.Aim) aims = !aims;
            }
        }

        /// <summary>A broad thumb can be two touches, and nobody presses a button that is held down. Only whoever fights is heard each time.</summary>
        bool StillOn(FingerKey key, out Task other)
        {
            other = default;
            foreach (KeyValuePair<int, Task> one in tasks)
            {
                if (one.Value.Role < Role.Button || one.Value.On != key || lifted.Contains(one.Key)) continue;
                other = one.Value;
                return true;
            }
            return false;
        }

        bool Taken(Role role)
        {
            foreach (KeyValuePair<int, Task> one in tasks) if (one.Value.Role == role && !lifted.Contains(one.Key)) return true;
            return false;
        }

        bool Under(Vector2 dots, Vector2 at, out FingerKey key)
        {
            float best = float.MaxValue;
            key = default;
            foreach (FingerPlan.Button one in plan)
            {
                float beside = Vector2.Distance(at, Middle(one)) - one.Wide * 0.5f;
                if (beside > (IsArrow(one.Key) ? ForgivesArrows : Forgives) || beside >= best) continue;
                best = beside;
                key = one.Key;
            }
            if (best < float.MaxValue) return true;
            if (On(smallMap, dots)) key = FingerKey.Map;
            else if (On(tape, dots) || armed.InHand != null && On(inHerHand, dots)) key = FingerKey.Next;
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
                Show(one, place >= 0);
                if (place < 0) continue;
                FingerPlan.Button wanted = plan[place];
                Stand(one, wanted, OwnButtons.Of(rider.Riding != null, wanted.Key).Clear);
                if (wanted.Key == FingerKey.Use && rider.Riding == null) Write(wanted);
                one.Down = (lit & Bit(wanted.Key)) != 0;
                one.Burns = Burns(wanted.Key);
            }
            Vehicle riding = rider.Riding;
            bool walks = riding == null && !struggle.Held, pushes = riding != null && riding.ByStrength && (lit & Bit(FingerKey.Gas)) != 0;
            Show(ring, walks);
            Stand(ring, stick, OwnButtons.OfStick.Clear);
            overTheStick.anchoredPosition = stick.Middle + Vector2.up * (stick.Far - ThumbStick.Reach);
            ring.Show(stick.Knob, stick.Way != Vector2.zero, stick.Beyond);
            Show(runsOn, walks && stick.Offers || pushes);
            runsOn.rectTransform.anchoredPosition = walks ? stick.Sign : Strength;
            runsOn.Burns = walks ? stick.RunsOn || stick.WouldRunOn : hard;
            Show(nextOne, armed.InHand != null && riding == null && Array.FindAll(armed.Rack, w => w.Hers).Length > 1);
            overTheStick.gameObject.SetActive(!runsOn.gameObject.activeSelf);
            walking.alpha = Mathf.MoveTowards(walking.alpha, walks && walked < LearnedWalking ? 1f : 0f, Time.deltaTime * 2f);
            looking.alpha = Mathf.MoveTowards(looking.alpha, walks && looked < LearnedLooking ? 1f : 0f, Time.deltaTime * 2f);
        }

        /// <summary>A button on the glass, where and as large as it should be.</summary>
        public static void Stand(SignDrawn one, in FingerPlan.Button wanted, float clear)
        {
            var box = one.rectTransform;
            box.anchorMin = box.anchorMax = wanted.Corner;
            box.anchoredPosition = wanted.At + Aside(wanted.Corner);
            box.sizeDelta = Vector2.one * wanted.Wide;
            one.Sign = wanted.Sign;
            one.canvasRenderer.SetAlpha(clear);
        }

        public static void Stand(StickDrawn ring, ThumbStick stick, float clear)
        {
            ring.rectTransform.anchoredPosition = stick.Middle;
            ring.rectTransform.sizeDelta = Vector2.one * (stick.Far * 2f);
            ring.canvasRenderer.SetAlpha(clear);
        }

        /// <summary>What she could take is written up to its button, and behind it where there is no room before it.</summary>
        void Write(FingerPlan.Button button)
        {
            Vector2 at = Middle(button);
            float half = button.Wide * 0.5f;
            couldTake.anchorMin = couldTake.anchorMax = Vector2.zero;
            float wide = couldSay.Width * couldTake.localScale.x; // the words end where this stands
            couldTake.anchoredPosition = at + Vector2.right * (at.x - half - Beside > wide ? -half - Beside : half + Beside + wide);
        }

        const float Beside = 18f;

        static void Show(Component one, bool shown)
        {
            if (one.gameObject.activeSelf != shown) one.gameObject.SetActive(shown);
        }

        bool Burns(FingerKey key)
        {
            switch (key)
            {
                case FingerKey.Aim: return aims;
                case FingerKey.Torch: return torch.On;
                case FingerKey.Play: return carrier.Recorder.Mode == TapeRecorder.State.Playing;
                case FingerKey.PutDown: return getsReady;
                case FingerKey.Use: return leaves;
                default: return false;
            }
        }
    }
}
