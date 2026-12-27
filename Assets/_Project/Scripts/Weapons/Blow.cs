using UnityEngine;

namespace Drawdown
{
    /// <summary>What a blow is dealt with.</summary>
    public enum Means { Shot, Blunt, Edge, Fist, Ram, Fire, Bell }

    /// <summary>A bullet, a handful of pellets or a bat, as whoever is hit by it feels it.</summary>
    public readonly struct Blow
    {
        public readonly Vector3 At, Way;
        /// <summary>For how many seconds it would stop something the size of the Lamplighter.</summary>
        public readonly float Power;
        public readonly Means With;
        /// <summary>Metres it throws them back, on top of that.</summary>
        public readonly float Push;

        public Blow(Vector3 at, Vector3 way, float power, Means with = Means.Shot, float push = 0f)
        {
            With = with;
            Push = push;
            At = at;
            Way = way;
            Power = power;
        }
    }

    /// <summary>Something that notices when it is hit. What it takes to end it, each of them knows for itself.</summary>
    public interface ITakesAHit
    {
        void Struck(Blow blow);
    }

    /// <summary>The sight of a gun does not go to this, and does not tell that it is there: it is dead, or nobody knows yet what it is.</summary>
    public interface IUnmarked
    {
        bool Unmarked { get; }
    }

    /// <summary>Glass, or a door: it feels nothing, but it gives way.</summary>
    public interface IBreaks
    {
        void Struck(Blow blow);
    }

    /// <summary>A car can run into it.</summary>
    public interface IRammed
    {
        /// <summary>False while it is dead, or somewhere else.</summary>
        bool There { get; }
        /// <summary>True if it is thrown out of the way, false if it stands like a wall.</summary>
        bool Rammed(Blow blow);
    }

    /// <summary>Wren will not point anything at this, whatever the player does.</summary>
    public interface ISpared { }
}
