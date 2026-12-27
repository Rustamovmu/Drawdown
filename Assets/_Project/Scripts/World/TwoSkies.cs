using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>The light, the air and the quiet of each town, and everything in between while one turns into the other.</summary>
    [DefaultExecutionOrder(60)]
    public class TwoSkies : MonoBehaviour
    {
        [System.Serializable]
        public struct Sky
        {
            public Color sun, above, around, below, fog;
            public float sunStrength, fogThickness, reflections;
            public Vector3 sunAngles;
        }

        static readonly int NightShare = Shader.PropertyToID("_LowTownShare");
        const float AirVolume = 0.55f;
        const float ShockLasts = 1.6f;
        const float InTheWoods = 0.36f, ThinnerAir = 0.3f, GetsUsedToIt = 2.4f, LooksEvery = 0.2f; // so much more light her eyes find there, and in how many seconds

        [SerializeField] Crossing crossing;
        [SerializeField] Light sun;
        [SerializeField] Volume lowTownVolume, shockVolume;
        [SerializeField] AudioSource air;
        [SerializeField] Sky pellLake, lowTown;

        Camera view;
        float shown = -1f, shock, eyes, trees, untilLook;

        public void Configure(Sky ofPellLake, Sky ofLowTown)
        {
            pellLake = ofPellLake;
            lowTown = ofLowTown;
        }

        /// <summary>What it looks like over Pell Lake just now. The nights change it.</summary>
        public Sky PellLake
        {
            get => pellLake;
            set
            {
                pellLake = value;
                Show(Mathf.Max(shown, 0f));
            }
        }

        void Awake()
        {
            crossing.Crossed += Passed;
            Show(0f);
        }

        void OnDestroy()
        {
            if (crossing != null) crossing.Crossed -= Passed;
        }

        void Passed(Town _) => shock = crossing.Underway ? 1f : 0f;

        void Update()
        {
            float share = crossing.LowTownShare;
            bool used = GetUsedToTheDark();
            if (share != shown || used) Show(share);
            shock = Mathf.MoveTowards(shock, 0f, Time.deltaTime / ShockLasts);
            shockVolume.weight = shock * shock;
            if (air == null) return;
            air.volume = share * AirVolume;
            if (share > 0f != air.isPlaying)
            {
                if (share > 0f) air.Play();
                else air.Stop();
            }
        }

        /// <summary>Under trees it is dark only for whoever has just come in. True if anything has changed.</summary>
        bool GetUsedToTheDark()
        {
            if ((untilLook -= Time.deltaTime) <= 0f && view != null)
            {
                untilLook = LooksEvery;
                Vector3 at = view.transform.position;
                trees = Forest.Thickness(at.x, at.z);
            }
            float before = eyes;
            eyes = Mathf.MoveTowards(eyes, trees, Time.deltaTime / GetsUsedToIt);
            return eyes != before;
        }

        /// <summary>0 is an evening in Pell Lake, 1 is the night of the flood.</summary>
        public void Show(float lowTownShare)
        {
            shown = lowTownShare;
            Sky now = Between(pellLake, lowTown, shown);
            sun.color = now.sun;
            sun.intensity = now.sunStrength;
            sun.transform.rotation = Quaternion.Euler(now.sunAngles);
            float dark = Mathf.SmoothStep(0f, 1f, eyes) * (1f - shown), more = 1f + InTheWoods * dark;
            RenderSettings.ambientSkyColor = now.above * more;
            RenderSettings.ambientEquatorColor = now.around * more;
            RenderSettings.ambientGroundColor = now.below * more;
            RenderSettings.fogColor = now.fog;
            RenderSettings.fogDensity = now.fogThickness * (1f - ThinnerAir * dark);
            RenderSettings.reflectionIntensity = now.reflections;
            lowTownVolume.weight = shown;
            Shader.SetGlobalFloat(NightShare, shown);
            if (view == null) view = Camera.main;
            if (view != null) view.backgroundColor = RenderSettings.fogColor;
        }

        /// <summary>Part of one and part of the other.</summary>
        public static Sky Between(Sky a, Sky b, float share) => new Sky
        {
            sun = Color.Lerp(a.sun, b.sun, share), above = Color.Lerp(a.above, b.above, share), around = Color.Lerp(a.around, b.around, share),
            below = Color.Lerp(a.below, b.below, share), fog = Color.Lerp(a.fog, b.fog, share),
            sunStrength = Mathf.Lerp(a.sunStrength, b.sunStrength, share), fogThickness = Mathf.Lerp(a.fogThickness, b.fogThickness, share),
            reflections = Mathf.Lerp(a.reflections, b.reflections, share),
            sunAngles = Quaternion.Slerp(Quaternion.Euler(a.sunAngles), Quaternion.Euler(b.sunAngles), share).eulerAngles
        };
    }
}
