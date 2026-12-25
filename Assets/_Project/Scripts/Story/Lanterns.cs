using UnityEngine;

namespace Drawdown
{
    /// <summary>One lantern beside the stone for everybody who has come up the hill. Nobody has seen who puts them there.</summary>
    public class Lanterns : MonoBehaviour
    {
        const float Flickers = 0.22f;

        [SerializeField] GameObject[] all = new GameObject[0];
        [Tooltip("A few real lights stand for all the flames together.")]
        [SerializeField] Light[] glow = new Light[0];
        [SerializeField] float bright = 6f;

        public int Lit { get; private set; }

        void Awake() => Light(0);

        /// <summary>In the other town nobody has lit any.</summary>
        void OnEnable() => Burn(true);
        void OnDisable() => Burn(false);

        void Burn(bool lit)
        {
            foreach (Light one in glow) if (one != null) one.enabled = lit;
        }

        public void Light(int how)
        {
            Lit = Mathf.Clamp(how, 0, all.Length);
            for (int i = 0; i < all.Length; i++) all[i].SetActive(i < Lit);
        }

        void Update()
        {
            for (int i = 0; i < glow.Length; i++)
            {
                float share = Mathf.Clamp01((float)Lit * glow.Length / all.Length - i);
                if (Lit > 0 && i == 0) share = Mathf.Max(share, 0.4f);
                glow[i].intensity = bright * share * (1f - Flickers * Mathf.PerlinNoise(Time.time * 4.3f, i * 7.7f));
            }
        }
    }
}
