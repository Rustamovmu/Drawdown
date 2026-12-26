using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Drawdown
{
    /// <summary>One finger on the glass, in dots of the screen.</summary>
    public struct Finger
    {
        /// <summary>Its own number. The same thumb gets another one each time it comes down.</summary>
        public int Id;
        public Vector2 At, By;
        /// <summary>It came down in this frame, or it is lifted in this one. A tap has both, but never at once.</summary>
        public bool Began, Ended;
        /// <summary>What it is known by in the next frame. The numbers a phone gives are used again and again.</summary>
        internal object Hand;
        internal double Since;
    }

    /// <summary>
    /// The fingers on the screen, and whether the game is played with them now. Whatever was used last decides:
    /// a touch brings the buttons, a key or a gamepad takes them away. To try it without a phone the mouse can be the finger.
    /// </summary>
    public static class Fingers
    {
        const float NotAtOnce = 0.5f; // some computers move the mouse to where they are touched
        const float Pushed = 0.4f, MouseMoves = 3f; // of a stick, and dots in one frame

        static readonly List<Finger> now = new List<Finger>();
        static readonly List<int> seen = new List<int>();
        static bool always, glass;
        static float touchedAt;
        static int tappedIn, many;

        public static bool On { get; private set; }
        /// <summary>Somebody plays with something else now, or wants larger writing: things on the screen have to move.</summary>
        public static event Action Changed;
        public static IReadOnlyList<Finger> Now => now;
        /// <summary>Where the last one came down.</summary>
        public static Vector2 At { get; private set; }
        /// <summary>The last one was a real finger, not the mouse.</summary>
        public static bool Real { get; private set; } = true;
        /// <summary>One came down in this frame, on a screen that was ready for it.</summary>
        public static bool Tapped => tappedIn == Time.frameCount;

        /// <summary>The player says so, for instance to try it with the mouse.</summary>
        public static bool Always
        {
            get => always;
            set
            {
                always = value;
                Decide();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        /// <summary>As if the game had just been started.</summary>
        public static void Forget()
        {
            now.Clear();
            Changed = null;
            always = Phone.Here && !Application.isMobilePlatform; // a computer that pretends: its mouse is the finger
            tappedIn = many = 0;
            Real = true;
            touchedAt = -99f;
            On = glass = Phone.Here;
        }

        public static void Tell() => Changed?.Invoke();

        static void Decide()
        {
            if (On == (always || glass)) return;
            On = !On;
            Tell();
        }

        /// <summary>Whether touches are written down as they come. Without that nobody can read them.</summary>
        public static void Listen(bool on)
        {
            if (on) EnhancedTouchSupport.Enable();
            else EnhancedTouchSupport.Disable();
        }

        /// <summary>
        /// Once in every frame, before anybody wants to know. It asks for what has happened, not what lies on the glass:
        /// there a touch that is over keeps its place until another one needs it, and looks like a new one.
        /// </summary>
        public static void Read()
        {
            for (int i = now.Count - 1; i >= 0; i--) if (now[i].Ended) now.RemoveAt(i);
            seen.Clear();
            foreach (Touch touch in Touch.activeTouches) See(touch.finger, touch.startTime, touch.screenPosition, touch.began, touch.ended);
            Mouse mouse = Mouse.current;
            if (always && mouse != null) See(mouse, 0.0, mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, !mouse.leftButton.isPressed);
            for (int i = 0; i < now.Count; i++)
                if (!seen.Contains(now[i].Id))
                {
                    Finger one = now[i];
                    one.Began = false;
                    one.Ended = true;
                    now[i] = one;
                }
            if (glass && KeysAreUsed()) glass = false;
            Decide();
        }

        static int Index(object hand, double since)
        {
            for (int i = 0; i < now.Count; i++) if (now[i].Hand == hand && now[i].Since == since) return i;
            return -1;
        }

        static void See(object hand, double since, Vector2 at, bool comes, bool goes)
        {
            int i = Index(hand, since);
            if (i >= 0)
            {
                Finger one = now[i];
                one.By = at - one.At;
                one.At = at;
                one.Began = false;
                one.Ended = goes;
                now[i] = one;
                seen.Add(one.Id);
                return;
            }
            if (goes) return; // nobody saw it come
            now.Add(new Finger { Id = ++many, Hand = hand, Since = since, At = at, Began = comes });
            seen.Add(many);
            Real = !(hand is Mouse);
            if (Real)
            {
                glass = true;
                touchedAt = Time.unscaledTime;
            }
            if (!comes) return; // it lay there before anybody looked
            At = at;
            if (On) tappedIn = Time.frameCount; // the first one only brings the buttons: what lies under it is about to move
        }

        static bool KeysAreUsed()
        {
            if (now.Count > 0) return false;
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftStick.ReadValue().magnitude > Pushed || pad.rightStick.ReadValue().magnitude > Pushed) return true;
                foreach (InputControl one in pad.allControls) if (one is ButtonControl button && !one.synthetic && button.wasPressedThisFrame) return true;
            }
            if (Phone.Here) return false; // there the way back is a key too
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            Mouse mouse = Mouse.current;
            return mouse != null && Time.unscaledTime - touchedAt > NotAtOnce && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.delta.ReadValue().magnitude > MouseMoves);
        }
    }
}
