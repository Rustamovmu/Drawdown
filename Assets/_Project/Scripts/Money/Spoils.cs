using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Lets coins roll out of whatever has fallen.</summary>
    public class Spoils : MonoBehaviour
    {
        /// <summary>So many heaps lie about at once. After that the oldest goes into the newest.</summary>
        public const int Most = 40;
        const int Some = 9, Many = 40;
        const float Rolls = 0.55f, Above = 1.5f, Below = 30f; // metres; what falls off a wire falls far

        [Tooltip("A few, some and many.")]
        [SerializeField] Coins[] samples = new Coins[0];

        readonly Queue<Coins> dropped = new Queue<Coins>();

        public void Configure(params Coins[] heaps) => samples = heaps;

        void OnEnable() => Bounty.Fell += Drop;
        void OnDisable() => Bounty.Fell -= Drop;

        void Drop(Quarry what, Vector3 at)
        {
            int worth = Bounty.Of(what);
            while (dropped.Count > 0 && !dropped.Peek().gameObject.activeSelf) Destroy(dropped.Dequeue().gameObject);
            if (dropped.Count >= Most)
            {
                Coins oldest = dropped.Dequeue();
                if (oldest.gameObject.activeSelf) worth += oldest.Worth;
                Coins.Forget(oldest);
                Destroy(oldest.gameObject);
            }
            Vector2 aside = Random.insideUnitCircle * Rolls;
            Vector3 to = at + new Vector3(aside.x, 0f, aside.y);
            int ground = Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer);
            if (Physics.Raycast(to + Vector3.up * Above, Vector3.down, out RaycastHit floor, Above + Below, ground, QueryTriggerInteraction.Ignore)) to = floor.point;
            Coins one = Instantiate(samples[Mathf.Min(samples.Length - 1, worth < Some ? 0 : worth < Many ? 1 : 2)], to, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            one.name = "Coins of a " + what;
            one.Configure(worth);
            one.gameObject.SetActive(true);
            one.Hop(at + Vector3.up * 0.4f, to);
            dropped.Enqueue(one);
        }
    }
}
