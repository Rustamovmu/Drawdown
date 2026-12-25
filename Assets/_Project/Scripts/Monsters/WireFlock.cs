using UnityEngine;

namespace Drawdown
{
    /// <summary>The space along the wire where one flock sits, for whoever shoots at it.</summary>
    public class WireFlock : MonoBehaviour, ITakesAHit
    {
        [SerializeField] WireBirds birds;
        [SerializeField] int flock;

        public void Configure(WireBirds all, int which)
        {
            birds = all;
            flock = which;
        }

        public void Struck(Blow blow) => birds.Struck(flock, blow);
    }
}
