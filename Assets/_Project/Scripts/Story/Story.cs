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
            MetGus = 1024, MetCrewe = 2048, HeardTheWater = 4096, CreweLeft = 8192, HasTheGateBook = 16384, ShowedGus = 32768, HeardNell = 65536
        }

        /// <summary>What is on one of her four tapes. Something recorded over is not there any more.</summary>
        [Flags]
        public enum Kept { Nothing = 0, Bell = 1, Home = 2, Siren = 4, Crewe = 8 }

        public enum Aim
        {
            None, MeetOdell, RecordTheBell, PlayTheBell, FollowTheVoice, PlaySomethingFromHome, RecordSomethingFromHome, ShowAda,
            ShowGusTheNotice, TalkToCrewe, PlayCrewe, RecordTheSiren, PlayTheSiren, FindTheGateBook, ShowGusTheBook, PlayNell
        }

        /// <summary>Which of the evenings it is, counted from one.</summary>
        public static int Evening(Fact happened) => happened.HasFlag(Fact.ToldAda) ? 2 : 1;

        /// <summary>Worked out afresh every time, so that nothing she does in the wrong order can leave her without a way on.</summary>
        public static Aim Next(Fact happened, bool inLowTown, Kept onTape)
        {
            if (inLowTown) return !happened.HasFlag(Fact.HasTheNotice) ? Aim.FollowTheVoice : onTape.HasFlag(Kept.Home) ? Aim.PlaySomethingFromHome : Aim.RecordSomethingFromHome;
            return Evening(happened) == 1 ? OnWednesday(happened, onTape) : OnThursday(happened, onTape);
        }

        static Aim OnWednesday(Fact happened, Kept onTape)
        {
            if (happened.HasFlag(Fact.HasTheNotice)) return Aim.ShowAda;
            if (!happened.HasFlag(Fact.MetOdell)) return Aim.MeetOdell;
            return onTape.HasFlag(Kept.Bell) ? Aim.PlayTheBell : Aim.RecordTheBell;
        }

        static Aim OnThursday(Fact happened, Kept onTape)
        {
            if (happened.HasFlag(Fact.HeardNell)) return Aim.None;
            if (happened.HasFlag(Fact.ShowedGus)) return Aim.PlayNell;
            if (happened.HasFlag(Fact.HasTheGateBook)) return Aim.ShowGusTheBook; // however she got in
            if (!happened.HasFlag(Fact.MetGus)) return Aim.ShowGusTheNotice;
            if (happened.HasFlag(Fact.CreweLeft)) return Aim.FindTheGateBook;
            if (happened.HasFlag(Fact.HeardTheWater)) return onTape.HasFlag(Kept.Siren) ? Aim.PlayTheSiren : Aim.RecordTheSiren;
            return happened.HasFlag(Fact.MetCrewe) && onTape.HasFlag(Kept.Crewe) ? Aim.PlayCrewe : Aim.TalkToCrewe;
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
                default: return "";
            }
        }
    }
}
