using UnityEngine;

namespace Drawdown
{
    /// <summary>Something that sounds again and again for as long as the story needs it: the bell in the drowned chapel, the siren at the pump station.</summary>
    public class Toll : MonoBehaviour
    {
        const float FirstAfter = 1.5f;

        [SerializeField] SoundCue bell;
        [SerializeField] AudioSource source;
        [Tooltip("Seconds from one to the next.")]
        [SerializeField] float every = 7.5f;

        float left = FirstAfter;

        public bool Rings { get; set; }

        void Update()
        {
            if (!Rings) return;
            left -= Time.deltaTime;
            if (left > 0f) return;
            left = every;
            source.PlayOneShot(bell.clips[0]);
            WorldSound.Make(new WorldSound(bell, 0, transform.position, bell.carry, echo: true));
        }
    }
}
