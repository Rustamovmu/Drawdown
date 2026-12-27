namespace Drawdown
{
    /// <summary>The ten who are waiting for her, one after the other. Whoever has brought one down takes what it kept, and can stand up to the next.</summary>
    public static class HuntLadder
    {
        /// <summary>What one of each kind can bear, with how much of every shot gets through.</summary>
        const float Drowned = 2.7f, Dogs = 6f, Stag = 4f / 0.35f, Giant = 4.5f / 0.35f, Echo = 5.5f, Lamplighter = 12f;

        public class Rung
        {
            public readonly string Name, How, Where;
            public readonly GunClub.Guest Who;
            public readonly int Count;
            public readonly float Skin, Size;
            /// <summary>What it kept. The last one has nothing left to give.</summary>
            public readonly Weapon.Make Reward;
            /// <summary>All it takes, in the measure of a blow.</summary>
            public readonly float Toll;

            public Rung(string name, string how, string where, GunClub.Guest who, int count, float skin, float size, float bears, Weapon.Make reward)
            {
                Name = name;
                How = how;
                Where = where;
                Who = who;
                Count = count;
                Skin = skin;
                Size = size;
                Reward = reward;
                Toll = bears * count * skin;
            }
        }

        public static readonly Rung[] All =
        {
            new Rung("THE FERRYMAN", "HE HEARS YOU. KEEP AWAY FROM HIS HANDS, AND SHOOT.", "LAKE CABIN", GunClub.Guest.Drowned, 1, 3f, 1.12f, Drowned, Weapon.Make.WarPistol),
            new Rung("THE YARD DOGS", "ONE LEAPS AT A TIME. ROLL ASIDE, THEN SHOOT.", "TRAILER PARK", GunClub.Guest.Dogs, 1, 2f, 1f, Dogs, Weapon.Make.PumpGun),
            new Rung("THE TWINS", "NEVER LET ONE COME ROUND BEHIND YOU.", "MARSH HOUSE", GunClub.Guest.Drowned, 2, 4f, 1.05f, Drowned, Weapon.Make.GreaseGun),
            new Rung("THE WHITE STAG", "ROLL OUT OF ITS WAY. IT HURTS MOST WHEN IT HAS CRASHED.", "SUMMER CAMP", GunClub.Guest.Stag, 1, 2.6f, 1.1f, Stag, Weapon.Make.Sword),
            new Rung("THE CHOIR", "IT CALLS YOU. ITS OWN VOICE ON A TAPE HOLDS IT STILL.", "CEMETERY", GunClub.Guest.Echo, 1, 7f, 1f, Echo, Weapon.Make.FlareGun),
            new Rung("THE DEEP ONES", "FOUR OF THEM. KEEP MOVING, AND LET THEM BURN.", "PUMP STATION", GunClub.Guest.Drowned, 4, 5f, 1.08f, Drowned, Weapon.Make.LongRifle),
            new Rung("THE BLACK PACK", "TWO PACKS. CLIMB ON SOMETHING AND THIN THEM OUT.", "FARMHOUSE", GunClub.Guest.Dogs, 2, 5.5f, 1.12f, Dogs, Weapon.Make.DrumGun),
            new Rung("OLD MAN OF THE HILL", "KEEP OUT OF REACH. ITS BACK IS SOFT WHEN ITS FISTS STICK.", "SAWMILL", GunClub.Guest.Giant, 1, 6.2f, 1f, Giant, Weapon.Make.AssaultRifle),
            new Rung("THE DIVER", "THE BIGGEST THE LAKE HAS. DO NOT STAND STILL.", "DAM", GunClub.Guest.Drowned, 1, 38f, 1.5f, Drowned, Weapon.Make.BellGun),
            new Rung("THE LAMPLIGHTER", "ONLY THE BELL GUN HURTS HIM. SHOOT HIS LAMP OUT FIRST.", "FAIRGROUND", GunClub.Guest.Lamplighter, 1, 10f, 1f, Lamplighter, Weapon.Make.Plain),
        };
    }
}
