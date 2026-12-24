using UnityEngine;

namespace Drawdown
{
    /// <summary>Everything under this exists in one town only. Things without it are there in both.</summary>
    public class BelongsTo : MonoBehaviour
    {
        public Town town = Town.PellLake;
        [Tooltip("Parts that also have to rest while the other town is here, such as the dog's mind.")]
        public Behaviour[] minds = new Behaviour[0];
    }
}
