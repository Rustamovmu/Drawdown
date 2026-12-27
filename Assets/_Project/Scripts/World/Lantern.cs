using UnityEngine;

namespace Drawdown
{
    /// <summary>The Lamplighter's lamp. A shot or a blow puts it out, and without it, it is as blind as she is.</summary>
    [RequireComponent(typeof(Collider))]
    public class Lantern : MonoBehaviour, ITakesAHit
    {
        [SerializeField] Lamplighter mind;

        public void Struck(Blow blow)
        {
            if (blow.With == Means.Fist || blow.With == Means.Bell || mind.State == Lamplighter.Mood.Dark) mind.Struck(blow);
            if (blow.With != Means.Fist) mind.LampOut();
        }
    }
}
