using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Which buttons are on the glass, and where: as few as there can be. Round the right thumb lies what she does with her body, the largest for striking,
    /// and in a bow outside it the recorder. Whatever she drives has two large arrows for each thumb and hardly anything else: the left one steers, the right one goes and stops.
    /// </summary>
    public static class FingerPlan
    {
        /// <summary>What she is doing, as far as it matters for the buttons.</summary>
        public struct Situation
        {
            /// <summary>The recorder is in her hand, or at least near enough to press its keys.</summary>
            public bool HasRecorder, RecorderNear;
            public bool SomethingOnTape, Plays, Stowed;
            public bool HasWeapon, NeedsRounds, HasTorch;
            public Weapon.Kind? InHand;
            public bool Held;
            /// <summary>Something can be used here. Boards: it is a car, a bicycle or a boat.</summary>
            public bool CanUse, Boards;
            public bool Riding, ByStrength, Silent;
            public bool AtTheRange;
            /// <summary>A thumb stays on the button that puts the recorder down.</summary>
            public bool GetsReadyToThrow;
            /// <summary>Somebody has put the small map away, so there is nothing to touch for the large one.</summary>
            public bool NoSmallMap;
        }

        public readonly struct Button
        {
            public readonly FingerKey Key;
            public readonly FingerSign Sign;
            public readonly Vector2 Corner, At;
            public readonly float Wide;

            public Button(FingerKey key, FingerSign sign, Button place)
            {
                Key = key;
                Sign = sign;
                Corner = place.Corner;
                At = place.At;
                Wide = place.Wide;
            }

            public Button(float x, float y, float wide, float top = 0f, float right = 1f)
            {
                Key = default;
                Sign = default;
                Corner = new Vector2(right, top);
                At = new Vector2(x, y);
                Wide = wide;
            }

            /// <summary>Its middle, from the lower left corner of a screen of this size.</summary>
            public Vector2 On(Vector2 screen) => Vector2.Scale(Corner, screen) + At;
        }

        /// <summary>Where the running figure stands while she drives something by her own strength: just over the arrow for forwards.</summary>
        public static Vector2 Strength(in Button forwards, Vector2 screen) => forwards.On(screen) + Vector2.up * (forwards.Wide * 0.5f + 52.5f);

        static readonly Button Thumb = new Button(-190f, 205f, 170f), Edge = new Button(-66f, 350f, 112f), Low = new Button(-70f, 72f, 112f), Over = new Button(-200f, 372f, 104f), Hip = new Button(-66f, 478f, 112f);
        static readonly Button Bow1 = new Button(-372f, 110f, 108f), Bow2 = new Button(-385f, 232f, 108f), Bow3 = new Button(-330f, 345f, 108f), Near = new Button(-520f, 150f, 116f), High = new Button(-66f, 600f, 104f);
        static readonly Button Corner = new Button(-58f, -58f, 92f, 1f), BesideIt = new Button(-166f, -58f, 92f, 1f), WhereTheMapWas = new Button(70f, -70f, 104f, 1f, 0f);
        static readonly Button ToTheLeft = new Button(160f, 205f, 150f, 0f, 0f), ToTheRight = new Button(370f, 205f, 150f, 0f, 0f), Forwards = new Button(-225f, 305f, 150f), Backwards = new Button(-225f, 120f, 150f);

        public static IEnumerable<Button> For(Situation now)
        {
            var list = new List<Button>();
            For(now, list);
            return list;
        }

        public static void For(in Situation now, List<Button> list)
        {
            list.Clear();
            if (now.Held)
            {
                list.Add(new Button(FingerKey.Strike, FingerSign.BreakFree, Thumb));
                return;
            }
            list.Add(new Button(FingerKey.Stop, FingerSign.Pause, Corner));
            if (now.NoSmallMap) list.Add(new Button(FingerKey.Map, FingerSign.Map, WhereTheMapWas));
            if (now.AtTheRange) list.Add(new Button(FingerKey.Call, FingerSign.Call, High));
            if (now.Riding) Ride(now, list);
            else Walk(now, list);
        }

        /// <summary>Every button there can be on foot, or while she drives, for whoever wants to put them somewhere else.</summary>
        public static List<Button> Everything(bool rides, bool noSmallMap = false)
        {
            var list = new List<Button>();
            var now = new Situation { HasRecorder = true, RecorderNear = true, SomethingOnTape = true, Plays = rides, HasWeapon = true, HasTorch = true, CanUse = true, Riding = rides, Stowed = rides, NoSmallMap = noSmallMap };
            For(now, list);
            if (!rides) list.Add(new Button(FingerKey.Aim, FingerSign.Aim, Over));
            return list;
        }

        static void Ride(in Situation now, List<Button> list)
        {
            list.Add(new Button(FingerKey.Gas, FingerSign.Gas, Forwards));
            list.Add(new Button(FingerKey.Brake, FingerSign.Brake, Backwards));
            list.Add(new Button(FingerKey.Left, FingerSign.ToTheLeft, ToTheLeft));
            list.Add(new Button(FingerKey.Right, FingerSign.ToTheRight, ToTheRight));
            list.Add(new Button(FingerKey.Use, FingerSign.GetOut, Hip));
            if (!now.Silent) list.Add(new Button(FingerKey.Throw, now.ByStrength ? FingerSign.Bell : FingerSign.Horn, Edge));
            if (now.Plays && now.RecorderNear) list.Add(new Button(FingerKey.Play, FingerSign.StopTape, Bow2));
        }

        static void Walk(in Situation now, List<Button> list)
        {
            list.Add(new Button(FingerKey.Jump, FingerSign.Jump, Edge));
            list.Add(new Button(FingerKey.Sneak, FingerSign.Sneak, Low));
            if (now.HasTorch) list.Add(new Button(FingerKey.Torch, FingerSign.Light, BesideIt));
            if (now.HasWeapon || now.InHand != null) list.Add(new Button(FingerKey.Draw, now.InHand != null ? FingerSign.PutAway : FingerSign.Draw, Hip));
            if (now.CanUse) list.Add(new Button(FingerKey.Use, now.Boards ? FingerSign.GetIn : FingerSign.Use, Near));
            if (now.InHand == null)
            {
                list.Add(new Button(FingerKey.Strike, FingerSign.Punch, Thumb));
                if (now.RecorderNear) Tape(now, list);
                return;
            }
            bool swings = Weapon.Of(now.InHand.Value).Swings;
            list.Add(new Button(FingerKey.Strike, !swings ? FingerSign.Shoot : now.InHand == Weapon.Kind.Knife ? FingerSign.Stab : FingerSign.Swing, Thumb));
            if (!swings) list.Add(new Button(FingerKey.Aim, FingerSign.Aim, Over));
            if (now.NeedsRounds) list.Add(new Button(FingerKey.Record, FingerSign.Load, Bow1));
        }

        static void Tape(in Situation now, List<Button> list)
        {
            list.Add(new Button(FingerKey.Record, FingerSign.Record, Bow1));
            if (now.SomethingOnTape) list.Add(new Button(FingerKey.Play, now.Plays ? FingerSign.StopTape : FingerSign.Play, Bow2));
            if (now.Stowed) return;
            list.Add(new Button(FingerKey.PutDown, !now.HasRecorder ? FingerSign.PickUp : now.GetsReadyToThrow ? FingerSign.Throw : FingerSign.PutDown, Bow3));
        }
    }
}
