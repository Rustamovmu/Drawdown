using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// For whoever wants it, as in Special Forces Group 2: with something alive in the sight the gun goes off without a button.
    /// Until somebody asks for it, it does nothing, because no button may press itself and every shot is heard.
    /// </summary>
    public class OwnTrigger
    {
        const float Looks = 0.2f;   // seconds: to pass over something is not yet to aim at it
        const float Reach = 40f;    // metres

        float seen;

        /// <summary>What the player has chosen.</summary>
        public static bool Wanted { get; set; }

        /// <summary>Whether it is pulled now.</summary>
        public bool Pulled(Armed armed, float deltaTime)
        {
            bool there = Wanted && armed.InHand != null && !armed.InHand.Can.Swings && armed.OnLife && Vector3.Distance(armed.Mark, armed.transform.position) < Reach;
            seen = there ? seen + deltaTime : 0f;
            return seen >= Looks;
        }
    }
}
