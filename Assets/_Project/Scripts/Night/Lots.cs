using System.Collections.Generic;

namespace Drawdown
{
    /// <summary>Draws lots. The same number always draws the same ones, on every computer and in every version of the game.</summary>
    public sealed class Lots
    {
        uint state;

        public Lots(int number)
        {
            state = unchecked((uint)number * 2654435761u + 0x9E3779B9u) | 1u;
            for (int i = 0; i < 8; i++) Draw(); // neighbours begin alike
        }

        uint Draw()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        /// <summary>From 0 up to, but not including, this.</summary>
        public int Below(int end) => (int)(((ulong)Draw() * (uint)end) >> 32);

        public float Between(float least, float most) => least + (most - least) * (Draw() >> 8) / 16777216f;

        /// <summary>True as often as this share says.</summary>
        public bool Falls(float share) => Between(0f, 1f) < share;

        public void Mix<T>(IList<T> all)
        {
            for (int i = all.Count - 1; i > 0; i--)
            {
                int j = Below(i + 1);
                (all[i], all[j]) = (all[j], all[i]);
            }
        }
    }
}
