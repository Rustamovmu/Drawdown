using UnityEngine;

namespace Drawdown
{
    /// <summary>Makes each of Wren's steps a real sound in the world, so it can be recorded, and heard by the wrong ears.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Footsteps : MonoBehaviour
    {
        /// <summary>The cue holds this many takes for each kind of ground, in the order of <see cref="Surface"/>.</summary>
        public const int TakesPerSurface = 3;
        const float LoudestRadius = 11f;

        [SerializeField] SoundCue steps;
        [SerializeField] AudioSource shoes;

        PlayerMotor motor;
        int last = -1;

        public void Configure(SoundCue cue, AudioSource source = null)
        {
            steps = cue;
            shoes = source;
        }

        void Awake() => motor = GetComponent<PlayerMotor>();

        /// <summary>A shoe has just come down here.</summary>
        public void Land(Vector3 at)
        {
            float carry = motor.NoiseRadius;
            if (carry <= 0f) return;
            int one = Random.Range(0, TakesPerSurface);
            if (one == last) one = (one + 1) % TakesPerSurface; // never the same one twice running
            last = one;
            int take = (int)motor.Underfoot * TakesPerSurface + one;
            if (shoes != null)
            {
                shoes.pitch = Random.Range(0.93f, 1.07f);
                shoes.PlayOneShot(steps.clips[take], Mathf.Clamp01(carry / LoudestRadius));
            }
            WorldSound.Make(new WorldSound(steps, take, at, carry));
        }
    }
}
