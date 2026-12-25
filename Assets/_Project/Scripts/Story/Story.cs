using System;

namespace Drawdown
{
    /// <summary>What has happened to Wren so far, and what she has to do because of it.</summary>
    public static class Story
    {
        [Flags]
        public enum Fact
        {
            // Wednesday, October 21, 1987.
            MetOdell = 1, HasTheBell = 2, WasInLowTown = 4, HasTheNotice = 8, CameHome = 16, ToldAda = 32,
            // At any time.
            HeardTheEcho = 64, HeardTheBirds = 128, MetTheTenant = 256, HeardThePack = 512,
            // Thursday.
            MetGus = 1024, MetCrewe = 2048, HeardTheWater = 4096, CreweLeft = 8192, HasTheGateBook = 16384, ShowedGus = 32768, HeardNell = 65536,
            // Friday.
            MetMina = 131072, AtTheDam = 262144, GateOpen = 524288, ToldCrewe = 1048576, Ashore = 2097152, HeNodded = 4194304
        }

        /// <summary>What is on one of her four tapes. Something recorded over is not there any more.</summary>
        [Flags]
        public enum Kept { Nothing = 0, Bell = 1, Home = 2, Siren = 4, Crewe = 8, Nell = 16 }

        public enum Aim
        {
            None, MeetOdell, RecordTheBell, PlayTheBell, FollowTheVoice, PlaySomethingFromHome, RecordSomethingFromHome, ShowAda,
            ShowGusTheNotice, TalkToCrewe, PlayCrewe, RecordTheSiren, PlayTheSiren, FindTheGateBook, ShowGusTheBook, PlayNell,
            MeetMina, RowToTheDam, OpenTheGate, TellCrewe, RowBack, CopyNell, PlayNellOutside, LetHimHearHer
        }

        /// <summary>Which of the evenings it is, counted from one.</summary>
        public static int Evening(Fact happened) => happened.HasFlag(Fact.HeardNell) ? 3 : happened.HasFlag(Fact.ToldAda) ? 2 : 1;

        /// <summary>Worked out afresh every time, so that nothing she does in the wrong order can leave her without a way on.</summary>
        public static Aim Next(Fact happened, bool inLowTown, Kept onTape)
        {
            if (inLowTown && happened.HasFlag(Fact.Ashore) && !happened.HasFlag(Fact.HeNodded) && onTape.HasFlag(Kept.Nell)) return Aim.LetHimHearHer;
            if (inLowTown) return !happened.HasFlag(Fact.HasTheNotice) ? Aim.FollowTheVoice : onTape.HasFlag(Kept.Home) ? Aim.PlaySomethingFromHome : Aim.RecordSomethingFromHome;
            switch (Evening(happened))
            {
                case 1: return OnWednesday(happened, onTape);
                case 2: return OnThursday(happened, onTape);
                default: return OnFriday(happened, onTape);
            }
        }

        static Aim OnWednesday(Fact happened, Kept onTape)
        {
            if (happened.HasFlag(Fact.HasTheNotice)) return Aim.ShowAda;
            if (!happened.HasFlag(Fact.MetOdell)) return Aim.MeetOdell;
            return onTape.HasFlag(Kept.Bell) ? Aim.PlayTheBell : Aim.RecordTheBell;
        }

        static Aim OnThursday(Fact happened, Kept onTape)
        {
            if (happened.HasFlag(Fact.ShowedGus)) return Aim.PlayNell;
            if (happened.HasFlag(Fact.HasTheGateBook)) return Aim.ShowGusTheBook; // however she got in
            if (!happened.HasFlag(Fact.MetGus)) return Aim.ShowGusTheNotice;
            if (happened.HasFlag(Fact.CreweLeft)) return Aim.FindTheGateBook;
            if (happened.HasFlag(Fact.HeardTheWater)) return onTape.HasFlag(Kept.Siren) ? Aim.PlayTheSiren : Aim.RecordTheSiren;
            return happened.HasFlag(Fact.MetCrewe) && onTape.HasFlag(Kept.Crewe) ? Aim.PlayCrewe : Aim.TalkToCrewe;
        }

        static Aim OnFriday(Fact happened, Kept onTape)
        {
            if (happened.HasFlag(Fact.HeNodded)) return Aim.None;
            if (!happened.HasFlag(Fact.MetMina)) return Aim.MeetMina;
            if (!happened.HasFlag(Fact.AtTheDam)) return Aim.RowToTheDam;
            if (!happened.HasFlag(Fact.GateOpen)) return Aim.OpenTheGate;
            if (!happened.HasFlag(Fact.ToldCrewe)) return Aim.TellCrewe;
            if (!happened.HasFlag(Fact.Ashore)) return Aim.RowBack;
            return onTape.HasFlag(Kept.Nell) ? Aim.PlayNellOutside : Aim.CopyNell;
        }

        /// <summary>The sixteen on the stone, and two on no list at all.</summary>
        public const int StayedBehind = 18;

        /// <summary>How many came up in the end: everybody whose voice she has found, and two more.</summary>
        public static string[] LastCard(int voices)
        {
            int came = voices + 2, left = StayedBehind - came;
            return new[]
            {
                "END OF CHAPTER THREE",
                (left == 0 ? "ALL " + StayedBehind : came + " OF " + StayedBehind) + " CAME UP THE HILL.",
                left == 0 ? "NOBODY IS DOWN THERE ANY MORE." : left == 1 ? "ONE IS STILL DOWN THERE." : left + " ARE STILL DOWN THERE."
            };
        }

        /// <param name="roadIsThin">Once the road has opened, the bell can be heard there too.</param>
        public static string Words(Aim aim, bool roadIsThin)
        {
            switch (aim)
            {
                case Aim.MeetOdell: return "MEET ODELL AT THE RADIO STATION";
                case Aim.RecordTheBell: return roadIsThin ? "RECORD THE BELL WHERE THE ROAD IS THIN" : "RECORD THE BELL AT THE OLD CHAPEL";
                case Aim.PlayTheBell: return "PLAY THE BELL WHERE THE ROAD IS GREEN";
                case Aim.FollowTheVoice: return "FOLLOW THE VOICE";
                case Aim.PlaySomethingFromHome: return "GO BACK, AND PLAY SOMETHING FROM HOME";
                case Aim.RecordSomethingFromHome: return "GO BACK, AND RECORD SOMETHING FROM HOME";
                case Aim.ShowAda: return "SHOW ADA THE NOTICE";
                case Aim.ShowGusTheNotice: return "SHOW GUS THE NOTICE";
                case Aim.TalkToCrewe: return "TALK TO MR. CREWE OUTSIDE THE WATER AUTHORITY";
                case Aim.PlayCrewe: return "PLAY WHAT MR. CREWE SAID";
                case Aim.RecordTheSiren: return "RECORD THE SIREN AT THE PUMP STATION";
                case Aim.PlayTheSiren: return "PLAY THE SIREN OUTSIDE THE WATER AUTHORITY";
                case Aim.FindTheGateBook: return "FIND THE GATE BOOK IN THE BACK ROOM";
                case Aim.ShowGusTheBook: return "TAKE THE GATE BOOK TO GUS";
                case Aim.PlayNell: return "PLAY NELL'S TAPE IN THE GARAGE";
                case Aim.MeetMina: return "MEET MINA AT THE LAKE";
                case Aim.RowToTheDam: return "ROW TO THE FOOT OF THE DAM";
                case Aim.OpenTheGate: return "OPEN THE GATE UNDER THE DAM";
                case Aim.TellCrewe: return "TELL MR. CREWE HOW MANY THERE WERE";
                case Aim.RowBack: return "ROW BACK TO MINA";
                case Aim.CopyNell: return "COPY NELL'S TAPE IN THE GARAGE";
                case Aim.PlayNellOutside: return "PLAY NELL WHERE THE ROAD IS GREEN";
                case Aim.LetHimHearHer: return "LET HIM HEAR HER";
                default: return "";
            }
        }
    }
}
