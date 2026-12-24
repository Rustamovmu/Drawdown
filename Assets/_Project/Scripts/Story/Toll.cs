using UnityEngine;

namespace Drawdown
{
    /// <summary>The bell in the drowned chapel. It rings again since the water went down, but only when somebody has asked about it.</summary>
    public class Toll : MonoBehaviour
    {
        const float Between = 7.5f, FirstAfter = 1.5f;

        [SerializeField] SoundCue bell;
        [SerializeField] AudioSource source;

        float left = FirstAfter;

        public bool Rings { get; set; }

        void Update()
        {
            if (!Rings) return;
            left -= Time.deltaTime;
            if (left > 0f) return;
            left = Between;
            source.PlayOneShot(bell.clips[0]);
            WorldSound.Make(new WorldSound(bell, 0, transform.position, bell.carry, echo: true));
        }
    }
}
