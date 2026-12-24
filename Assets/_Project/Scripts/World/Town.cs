namespace Drawdown
{
    /// <summary>The same street has two versions: the one people live in, and the one that never got past the night of the flood.</summary>
    public enum Town { Both, PellLake, LowTown }

    public static class Towns
    {
        public static Town Other(this Town town) => town == Town.PellLake ? Town.LowTown : town == Town.LowTown ? Town.PellLake : Town.Both;
    }
}
