using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Which buttons are on the glass, and where. Round the right thumb lies what she does with her body, the largest for striking;
    /// in a wider bow outside it is the recorder, and up the edge what is in her pockets.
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

            public Button(float x, float y, float wide, float top = 0f)
            {
                Key = default;
                Sign = default;
                Corner = new Vector2(1f, top);
                At = new Vector2(x, y);
                Wide = wide;
            }

            /// <summary>Its middle, from the lower left corner of a screen of this size.</summary>
            public Vector2 On(Vector2 screen) => Vector2.Scale(Corner, screen) + At;
        }

        static readonly Button Thumb = new Button(-168f, 184f, 160f);
        static readonly Button Low = new Button(-292f, 66f, 104f), Side = new Button(-326f, 178f, 104f), Slant = new Button(-288f, 285f, 104f), Above = new Button(-182f, 340f, 104f);
        static readonly Button Bow1 = new Button(-452f, 132f, 100f), Bow2 = new Button(-446f, 250f, 100f), Bow3 = new Button(-386f, 362f, 100f), Bow4 = new Button(-288f, 436f, 100f);
        static readonly Button Edge1 = new Button(-66f, 350f, 104f), Edge2 = new Button(-66f, 466f, 104f), Edge3 = new Button(-66f, 582f, 104f), Edge4 = new Button(-66f, 698f, 100f);
        static readonly Button Near = new Button(-592f, 150f, 116f), Corner = new Button(-58f, -58f, 92f, 1f), BesideIt = new Button(-166f, -58f, 92f, 1f);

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
            list.Add(new Button(FingerKey.Map, FingerSign.Map, BesideIt));
            if (now.AtTheRange) list.Add(new Button(FingerKey.Call, FingerSign.Call, Edge4));
            if (now.Riding) Ride(now, list);
            else Walk(now, list);
            if (now.HasTorch && !now.Riding) list.Add(new Button(FingerKey.Torch, FingerSign.Light, Edge3));
            if (now.CanUse || now.Riding) list.Add(new Button(FingerKey.Use, now.Riding ? FingerSign.GetOut : now.Boards ? FingerSign.GetIn : FingerSign.Use, Near));
        }

        static void Ride(in Situation now, List<Button> list)
        {
            if (now.ByStrength) list.Add(new Button(FingerKey.Run, FingerSign.Gas, Thumb));
            else
            {
                list.Add(new Button(FingerKey.Gas, FingerSign.Gas, Thumb));
                list.Add(new Button(FingerKey.Brake, FingerSign.Brake, Side));
                list.Add(new Button(FingerKey.Jump, FingerSign.Handbrake, Slant));
            }
            if (!now.Silent) list.Add(new Button(FingerKey.Throw, now.ByStrength ? FingerSign.Bell : FingerSign.Horn, Above));
            Tape(now, list);
        }

        static void Walk(in Situation now, List<Button> list)
        {
            list.Add(new Button(FingerKey.Run, FingerSign.Run, Low));
            list.Add(new Button(FingerKey.Sneak, FingerSign.Sneak, Side));
            list.Add(new Button(FingerKey.Jump, FingerSign.Jump, Slant));
            list.Add(new Button(FingerKey.Kick, FingerSign.Kick, Above));
            if (now.HasWeapon || now.InHand != null) list.Add(new Button(FingerKey.Draw, now.InHand != null ? FingerSign.PutAway : FingerSign.Draw, Edge2));
            if (now.InHand == null)
            {
                list.Add(new Button(FingerKey.Strike, FingerSign.Punch, Thumb));
                Tape(now, list);
                if (!now.RecorderNear) return;
                if (!now.Stowed) list.Add(new Button(FingerKey.PutDown, now.HasRecorder ? FingerSign.PutDown : FingerSign.PickUp, Bow4));
                if (now.HasRecorder) list.Add(new Button(FingerKey.Throw, FingerSign.Throw, Bow3));
                return;
            }
            bool swings = Weapon.Of(now.InHand.Value).Swings;
            list.Add(new Button(FingerKey.Strike, !swings ? FingerSign.Shoot : now.InHand == Weapon.Kind.Knife ? FingerSign.Stab : FingerSign.Swing, Thumb));
            list.Add(new Button(FingerKey.Aim, FingerSign.Aim, Edge1));
            if (now.NeedsRounds) list.Add(new Button(FingerKey.Record, FingerSign.Load, Bow1));
            list.Add(new Button(FingerKey.Next, FingerSign.Change, Bow2));
        }

        static void Tape(in Situation now, List<Button> list)
        {
            if (!now.RecorderNear) return;
            list.Add(new Button(FingerKey.Record, FingerSign.Record, Bow1));
            if (now.SomethingOnTape) list.Add(new Button(FingerKey.Play, now.Plays ? FingerSign.StopTape : FingerSign.Play, Bow2));
        }
    }
}
