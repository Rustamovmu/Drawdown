using UnityEngine;

namespace Drawdown
{
    /// <summary>A bullet, a handful of pellets or a bat, as whoever is hit by it feels it.</summary>
    public readonly struct Blow
    {
        public readonly Vector3 At, Way;
        /// <summary>For how many seconds it would stop something the size of the Lamplighter.</summary>
        public readonly float Power;

        public Blow(Vector3 at, Vector3 way, float power)
        {
            At = at;
            Way = way;
            Power = power;
        }
    }

    /// <summary>Something that notices when it is hit. Nothing in this game dies of it.</summary>
    public interface ITakesAHit
    {
        void Struck(Blow blow);
    }

    /// <summary>Wren will not point anything at this, whatever the player does.</summary>
    public interface ISpared { }
}
