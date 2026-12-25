using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Takes the current away from some lamps, and gives it back. Whatever else sets how bright they are comes before this.</summary>
    [DefaultExecutionOrder(65)]
    public class PowerCut : MonoBehaviour
    {
        const float Dark = 0.3f; // below this share a bulb no longer looks lit

        [SerializeField] Light[] lamps = new Light[0];
        [SerializeField] Renderer[] bulbs = new Renderer[0];
        [Tooltip("What a bulb is painted with while it burns, and what it looks like without current.")]
        [SerializeField] Material[] burning = new Material[0];
        [SerializeField] Material dead;

        Material[][] before;

        /// <summary>1 is all the current there is, 0 none.</summary>
        public float Level { get; set; } = 1f;
        public Light[] Lamps => lamps;

        void Update()
        {
            bool dark = Level < Dark;
            if (dark != (before != null)) Paint(dark);
            if (Level >= 1f) return;
            foreach (Light lamp in lamps) lamp.intensity *= Level;
        }

        void Paint(bool dark)
        {
            if (dark) before = bulbs.Select(b => b.sharedMaterials).ToArray();
            for (int i = 0; i < bulbs.Length; i++)
                bulbs[i].sharedMaterials = dark ? before[i].Select(m => burning.Contains(m) ? dead : m).ToArray() : before[i];
            if (!dark) before = null;
        }
    }
}
