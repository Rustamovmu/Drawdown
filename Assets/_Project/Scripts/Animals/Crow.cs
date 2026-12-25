using UnityEngine;

namespace Drawdown
{
    /// <summary>What a shot hits of one crow. The flock knows the rest.</summary>
    public class Crow : MonoBehaviour, ITakesAHit
    {
        [SerializeField] Crows flock;
        [SerializeField] int which;

        public void Configure(Crows of, int number)
        {
            flock = of;
            which = number;
        }

        public void Struck(Blow blow) => flock.Struck(which, blow);
    }
}
