using UnityEngine;

namespace Drawdown
{
    /// <summary>White steam from under the hood when something in there is broken, and dark smoke when hardly anything is whole.</summary>
    public class CarSmoke : MonoBehaviour
    {
        const float From = 0.65f, Least = 6f, Most = 26f;
        static readonly Color Steam = new Color(0.9f, 0.91f, 0.92f, 0.75f), Oil = new Color(0.11f, 0.10f, 0.095f, 0.7f);

        [SerializeField] Car car;
        [SerializeField] ParticleSystem smoke;

        /// <summary>0 to 1.</summary>
        public float Thick { get; private set; }

        void Update()
        {
            Thick = Mathf.InverseLerp(From, 0f, car.Health);
            var emission = smoke.emission;
            emission.enabled = Thick > 0f;
            emission.rateOverTime = Mathf.Lerp(Least, Most, Thick) * (car.Occupied ? 1f : 0.35f);
            var main = smoke.main;
            main.startColor = Color.Lerp(Steam, Oil, Mathf.InverseLerp(0.35f, 0.75f, Thick));
        }
    }
}
