using System.Collections.Generic;
using System.Linq;

namespace Drawdown
{
    /// <summary>One thing a machine sells.</summary>
    public readonly struct Ware
    {
        public enum What { Rounds, Weapon, Bandage }

        public readonly What Is;
        public readonly Weapon.Kind Kind;
        public readonly int HowMany, Price;
        /// <summary>What it is good for, in one line.</summary>
        public readonly string Tells;

        public Ware(What what, Weapon.Kind kind, int howMany, int price, string tells)
        {
            Is = what;
            Kind = kind;
            HowMany = howMany;
            Price = price;
            Tells = tells;
        }

        public string Name => Is == What.Bandage ? "A BANDAGE" : Is == What.Rounds ? HowMany + " " + Weapon.Of(Kind).Rounds : "THE " + Weapon.Of(Kind).Label;
    }

    /// <summary>What the machines sell, and for how much.</summary>
    public static class Wares
    {
        static readonly Ware[] All =
        {
            new Ware(Ware.What.Bandage, default, 1, 6, "BINDS UP ONE WOUND."),
            new Ware(Ware.What.Rounds, Weapon.Kind.Rifle, 20, 8, "AS MANY AS YOU CAN PAY FOR."),
            new Ware(Ware.What.Rounds, Weapon.Kind.Shotgun, 12, 8, "AS MANY AS YOU CAN PAY FOR."),
            new Ware(Ware.What.Weapon, Weapon.Kind.Bat, 0, 20, "LONG, QUIET, AND IT KNOCKS THEM BACK."),
            new Ware(Ware.What.Weapon, Weapon.Kind.Hatchet, 0, 25, "SHORT AND SHARP."),
            new Ware(Ware.What.Weapon, Weapon.Kind.Shotgun, 8, 60, "NEXT TO NOTHING STANDS UP AFTER IT, IF IT IS CLOSE."),
            new Ware(Ware.What.Weapon, Weapon.Kind.Rifle, 15, 90, "ONE SHOT, FROM FAR AWAY.")
        };

        /// <summary>Weapons she does not have yet, and rounds for those she has.</summary>
        public static IEnumerable<Ware> For(Armed armed) => All.Where(w => w.Is == Ware.What.Bandage || armed.Rack.Any(r => r.Is == w.Kind && r.Hers == (w.Is == Ware.What.Rounds)));

        /// <summary>False, and nothing is paid, if she has too few coins or no room for it.</summary>
        public static bool Buy(Ware one, Purse purse, Armed armed, Wounds wounds)
        {
            if (purse.Coins < one.Price || one.Is == Ware.What.Bandage && !wounds.Take()) return false;
            purse.Pay(one.Price);
            Weapon weapon = one.Is == Ware.What.Bandage ? null : armed.Rack.First(w => w.Is == one.Kind);
            if (one.Is == Ware.What.Rounds) weapon.Find(0, one.HowMany);
            if (one.Is == Ware.What.Weapon) armed.Own(one.Kind, one.HowMany);
            return true;
        }
    }
}
