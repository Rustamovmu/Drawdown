namespace Drawdown
{
    /// <summary>One that can be hunted. While it is, it bears more than others of its kind, every shot counts, and it does not run away.</summary>
    public interface IHunted
    {
        /// <param name="skin">So many times as much as usual. 1: it is like all the others again.</param>
        void Harden(float skin);
        bool Hunted { get; }
        /// <summary>What it still has in it: 1 when nothing has happened to it yet.</summary>
        float Life { get; }
        bool Fallen { get; }
    }
}
