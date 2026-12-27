using UnityEngine;

namespace Drawdown
{
    /// <summary>A flare has gone into it. It burns for a few seconds, and everybody can see where it is.</summary>
    public class Burning : MonoBehaviour
    {
        /// <summary>How often it hurts, and how much each time.</summary>
        public const int Times = 8;
        const float Hurts = 0.8f, Every = 0.55f, Shines = 11f;

        /// <summary>The fire, as it is laid on whatever burns. Without it there is only the light.</summary>
        public static ParticleSystem Flames { get; set; }

        ITakesAHit whom;
        Light glow;
        ParticleSystem fire;
        float untilNext;
        int left;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Flames = null;

        public static void Light(GameObject who, Vector3 at)
        {
            if (!who.TryGetComponent(out Burning it)) it = who.AddComponent<Burning>();
            it.Begin(at);
        }

        void Begin(Vector3 at)
        {
            whom = GetComponent<ITakesAHit>();
            left = Times;
            untilNext = Every;
            if (glow == null)
            {
                glow = new GameObject("It burns").AddComponent<Light>();
                glow.transform.SetParent(transform, true);
                glow.color = new Color(1f, 0.36f, 0.16f);
                glow.range = Shines;
                if (Flames != null) fire = Instantiate(Flames, glow.transform);
            }
            glow.transform.position = at;
            if (fire != null)
            {
                fire.transform.localPosition = Vector3.zero;
                fire.gameObject.SetActive(true);
                fire.Play();
            }
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (left <= 0) return;
            glow.intensity = 14f * (0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 9f, 0.4f)) * Mathf.Clamp01(left * 0.5f);
            if ((untilNext -= deltaTime) > 0f) return;
            untilNext += Every;
            left--;
            whom.Struck(new Blow(glow.transform.position, Vector3.zero, Hurts, Means.Fire));
            if (left > 0) return;
            glow.intensity = 0f;
            if (fire != null) fire.Stop();
        }
    }
}
