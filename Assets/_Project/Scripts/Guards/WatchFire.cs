using UnityEngine;

namespace Drawdown
{
    /// <summary>A fire in an old drum, and what it throws on the men who stand round it.</summary>
    public class WatchFire : MonoBehaviour
    {
        const float Dances = 0.35f, Fast = 7f;

        [SerializeField] Light glow;
        [SerializeField] AudioSource crackle;
        [SerializeField] AudioClip burns;

        float bright;

        void Awake() => bright = glow.intensity;

        void OnEnable()
        {
            crackle.clip = burns;
            crackle.loop = true;
            crackle.time = Random.value * burns.length * 0.9f;
            crackle.Play();
        }

        void Update() => glow.intensity = bright * (1f - Dances * Mathf.PerlinNoise(Time.time * Fast, transform.position.x));
    }
}
