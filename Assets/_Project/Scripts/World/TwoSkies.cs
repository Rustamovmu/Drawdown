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

        [SerializeField] Crossing crossing;
        [SerializeField] Light sun;
        [SerializeField] Volume lowTownVolume, shockVolume;
        [SerializeField] AudioSource air;
        [SerializeField] Sky pellLake, lowTown;

        Camera view;
        float shown = -1f, shock;

        public void Configure(Sky ofPellLake, Sky ofLowTown)
        {
            pellLake = ofPellLake;
            lowTown = ofLowTown;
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
            if (share != shown) Show(share);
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

        /// <summary>0 is an evening in Pell Lake, 1 is the night of the flood.</summary>
        public void Show(float lowTownShare)
        {
            shown = lowTownShare;
            Sky a = pellLake, b = lowTown;
            sun.color = Color.Lerp(a.sun, b.sun, shown);
            sun.intensity = Mathf.Lerp(a.sunStrength, b.sunStrength, shown);
            sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(a.sunAngles), Quaternion.Euler(b.sunAngles), shown);
            RenderSettings.ambientSkyColor = Color.Lerp(a.above, b.above, shown);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.around, b.around, shown);
            RenderSettings.ambientGroundColor = Color.Lerp(a.below, b.below, shown);
            RenderSettings.fogColor = Color.Lerp(a.fog, b.fog, shown);
            RenderSettings.fogDensity = Mathf.Lerp(a.fogThickness, b.fogThickness, shown);
            RenderSettings.reflectionIntensity = Mathf.Lerp(a.reflections, b.reflections, shown);
            lowTownVolume.weight = shown;
            Shader.SetGlobalFloat(NightShare, shown);
            if (view == null) view = Camera.main;
            if (view != null) view.backgroundColor = RenderSettings.fogColor;
        }
    }
}
