using UnityEngine;

namespace Drawdown
{
    /// <summary>Coins that go into her pocket can be heard, but only by her.</summary>
    public class PurseSounds : MonoBehaviour
    {
        [SerializeField] Purse purse;
        [SerializeField] AudioSource hand;
        [SerializeField] AudioClip[] coins = new AudioClip[0];

        void OnEnable() => purse.Changed += Ring;
        void OnDisable() => purse.Changed -= Ring;

        void Ring(int by)
        {
            if (by <= 0) return; // the machine rings by itself
            hand.pitch = Random.Range(0.94f, 1.06f);
            hand.PlayOneShot(coins[Random.Range(0, coins.Length)]);
        }
    }
}
