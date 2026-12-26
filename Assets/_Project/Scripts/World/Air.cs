using UnityEngine;
using UnityEngine.Rendering;

namespace Drawdown
{
    /// <summary>
    /// What hangs in the air: a thin haze everywhere, and mist that lies on the lake, in hollows and between the trees.
    /// Lamps, headlights, her torch and the low sun are seen in it. The drawing is done by the package URP Volumetric Fog; this tells it where the mist is.
    /// </summary>
    [ExecuteAlways, DefaultExecutionOrder(70)]
    public class Air : MonoBehaviour
    {
        [System.Serializable]
        public struct Weather
        {
            [Tooltip("How thick the haze is, and how quickly it thins out upwards.")] public float haze, thins;
            [Tooltip("How thick the mist is, how deep it lies in metres, and how fast it drifts.")] public float mist, deep, drift;
            [Tooltip("How much of the light of the sky it holds.")] public float glow;
            [Tooltip("How much thicker the haze is between trees, where no wind goes.")] public float woods;
        }

        static readonly int Map = Shader.PropertyToID("_AirMap"), Area = Shader.PropertyToID("_AirArea"), Haze = Shader.PropertyToID("_AirHaze"),
            Mist = Shader.PropertyToID("_AirMist"), Colour = Shader.PropertyToID("_AirColour");
        /// <summary>The corner of the map and how much land is on it.</summary>
        public static readonly Rect Covers = new Rect(-600f, -570f, 1200f, 1200f);
        const float SunShadowsEnd = 50f;

        [SerializeField] Texture2D map;
        [SerializeField] Volume volume;
        [SerializeField] Crossing crossing;
        [SerializeField] Lake lake;
        [SerializeField] Weather pellLake, lowTown;

        static int steps = 28;
        int stepsShown = -1;
        Vector4 haze, mist;

        /// <summary>How finely the air is drawn. Nothing at all is 0.</summary>
        public static int Steps { get => steps; set => steps = Mathf.Clamp(value, 0, 64); }

        public void Configure(Weather ofPellLake, Weather ofLowTown)
        {
            pellLake = ofPellLake;
            lowTown = ofLowTown;
        }

        /// <summary>What the map says about a place: how high the ground is, how much mist lies there, how many trees are in the way of the sun, and whether it is lake.</summary>
        public Color At(float x, float z) => map.GetPixelBilinear((x - Covers.x) / Covers.width, (z - Covers.y) / Covers.height);

        /// <summary>How thick the air is in one place, without the drifting. The shaders of a phone work it out like this, too (Phone.hlsl).</summary>
        public float Thick(Vector3 at)
        {
            Color land = At(at.x, at.z);
            float up = Mathf.Max(at.y - Mathf.Max(land.r, Mathf.Lerp(land.r, haze.w, land.a)), 0f);
            return haze.x * Mathf.Exp(-up * haze.y) * (1f + mist.w * land.b) + mist.x * land.g * 0.62f * Mathf.Exp(-up / Mathf.Max(mist.y, 0.01f));
        }

        void OnEnable() => Show();

        void LateUpdate() => Show();

        void Show()
        {
            if (map == null) return;
            float share = Application.isPlaying && crossing != null ? crossing.LowTownShare : 0f;
            Weather a = pellLake, b = lowTown;
            Shader.SetGlobalTexture(Map, map);
            Shader.SetGlobalVector(Area, new Vector4(Covers.x, Covers.y, 1f / Covers.width, 1f / Covers.height));
            haze = new Vector4(Mathf.Lerp(a.haze, b.haze, share), Mathf.Lerp(a.thins, b.thins, share), SunShadowsEnd, lake != null ? lake.Level : Land.WaterY);
            mist = new Vector4(Mathf.Lerp(a.mist, b.mist, share), Mathf.Lerp(a.deep, b.deep, share), Mathf.Lerp(a.drift, b.drift, share), Mathf.Lerp(a.woods, b.woods, share));
            Shader.SetGlobalVector(Haze, haze);
            Shader.SetGlobalVector(Mist, mist);
            Shader.SetGlobalVector(Colour, RenderSettings.fogColor.linear * Mathf.Lerp(a.glow, b.glow, share));
            if (!Application.isPlaying || stepsShown == steps || !volume.profile.TryGet(out VolumetricFogVolumeComponent fog)) return;
            stepsShown = steps;
            fog.enabled.value = steps > 0;
            fog.maxSteps.value = Mathf.Max(steps, 8);
        }
    }
}
