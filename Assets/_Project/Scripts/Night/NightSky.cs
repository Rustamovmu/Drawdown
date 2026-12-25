using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// The same valley by night: a moon over the lake, stars, and hardly any light but what people have left burning.
    /// Towards six the evening's own sky comes up on the other side.
    /// </summary>
    public class NightSky : MonoBehaviour
    {
        static readonly int Share = Shader.PropertyToID("_NightShare"), Dawn = Shader.PropertyToID("_DawnTurn");
        const float GetsLightFrom = 405f, IsLightAt = 484f;     // minutes since ten
        const float DawnFrom = 75f, DawnUp = 8f;                 // degrees: where the sun comes up, and how high it gets

        [SerializeField] TwoSkies skies;
        [SerializeField] Volume volume;
        [SerializeField] Cubemap reflections;
        [SerializeField] AudioSource air;
        [SerializeField] AudioClip[] owls = new AudioClip[0];
        [SerializeField] TwoSkies.Sky night;

        TwoSkies.Sky evening;
        float untilOwl = 40f, loud;

        public float NightShare { get; private set; }
        public void Configure(TwoSkies.Sky asItIs) => night = asItIs;

        void Awake()
        {
            loud = air.volume;
            Forget();
        }

        void OnDestroy() => Forget();

        static void Forget()
        {
            Shader.SetGlobalFloat(Share, 0f);
            Shader.SetGlobalFloat(Dawn, 0f);
        }

        /// <summary>From now on it is night.</summary>
        public void Begin()
        {
            evening = skies.PellLake;
            RenderSettings.customReflectionTexture = reflections;
            float sunSetAt = Mathf.DeltaAngle(0f, evening.sunAngles.y + 180f);
            Shader.SetGlobalFloat(Dawn, (sunSetAt - DawnFrom) / 360f);
            evening.sunAngles = new Vector3(DawnUp, DawnFrom + 180f, 0f);
            air.volume = 0f;
            air.Play();
            Show(0f);
        }

        /// <summary>As it looks at that minute of the night.</summary>
        public void Show(float minute)
        {
            float light = Mathf.InverseLerp(GetsLightFrom, IsLightAt, minute);
            light = light * light * (3f - 2f * light);
            NightShare = 1f - light;
            TwoSkies.Sky now = TwoSkies.Between(night, evening, light);
            // The moon goes under and the sun comes up. Neither of them runs across the sky from one to the other.
            bool sunIsUp = light > 0.5f;
            now.sunAngles = sunIsUp ? evening.sunAngles : night.sunAngles;
            now.sun = sunIsUp ? evening.sun : night.sun;
            now.sunStrength = sunIsUp ? evening.sunStrength * (light - 0.5f) * 2f : night.sunStrength * (0.5f - light) * 2f;
            skies.PellLake = now;
            volume.weight = NightShare;
            Shader.SetGlobalFloat(Share, NightShare);
        }

        void Update()
        {
            if (!air.isPlaying) return;
            air.volume = Mathf.MoveTowards(air.volume, loud * NightShare, Time.deltaTime * 0.2f);
            if (NightShare < 0.9f || owls.Length == 0 || (untilOwl -= Time.deltaTime) > 0f) return;
            untilOwl = Random.Range(45f, 130f);
            air.PlayOneShot(owls[Random.Range(0, owls.Length)], Random.Range(0.25f, 0.6f));
        }
    }
}
