using System;

namespace Drawdown
{
    /// <summary>What has happened to Wren so far in the first chapter, and what she has to do because of it.</summary>
    public static class Story
    {
        [Flags]
        public enum Fact { MetOdell = 1, HasTheBell = 2, WasInLowTown = 4, HasTheNotice = 8, CameHome = 16, ToldAda = 32, HeardTheEcho = 64, HeardTheBirds = 128, MetTheTenant = 256, HeardThePack = 512 }

        public enum Aim { None, MeetOdell, RecordTheBell, PlayTheBell, FollowTheVoice, PlaySomethingFromHome, RecordSomethingFromHome, ShowAda }

        /// <summary>Worked out afresh every time, so that nothing she does in the wrong order can leave her without a way on.</summary>
        public static Aim Next(Fact happened, bool inLowTown, bool bellOnTape, bool homeOnTape)
        {
            if (happened.HasFlag(Fact.ToldAda)) return Aim.None;
            bool notice = happened.HasFlag(Fact.HasTheNotice);
            if (inLowTown) return !notice ? Aim.FollowTheVoice : homeOnTape ? Aim.PlaySomethingFromHome : Aim.RecordSomethingFromHome;
            if (notice) return Aim.ShowAda;
            if (!happened.HasFlag(Fact.MetOdell)) return Aim.MeetOdell;
            return bellOnTape ? Aim.PlayTheBell : Aim.RecordTheBell;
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
                default: return "";
            }
        }
    }
}
