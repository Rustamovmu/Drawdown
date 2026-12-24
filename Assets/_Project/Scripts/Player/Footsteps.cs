using UnityEngine;

namespace Drawdown
{
    /// <summary>Makes each of Wren's steps a real sound in the world, so it can be recorded, and heard by the wrong ears.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Footsteps : MonoBehaviour
    {
        /// <summary>The cue holds this many takes for each kind of ground, in the order of <see cref="Surface"/>: first walking, then running.</summary>
        public const int WalkingTakes = 6, RunningTakes = 4, TakesPerSurface = WalkingTakes + RunningTakes;
        const float LoudestRadius = 11f;
        const float RunsAbove = 3.2f; // metres a second
        const float LandCarry = 6f, FallCarry = 2.2f, LandsLoudest = 20f, RollCarry = 5f, ClimbCarry = 4f; // metres: the second for every metre she fell

        [SerializeField] SoundCue steps;
        [SerializeField] AudioSource shoes;

        PlayerMotor motor;
        int last = -1;

        public void Configure(SoundCue cue, AudioSource source = null)
        {
            steps = cue;
            shoes = source;
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            motor.Landed += ComeDown;
            motor.Began += Begin;
        }

        void OnDestroy()
        {
            motor.Landed -= ComeDown;
            motor.Began -= Begin;
        }

        /// <summary>Both shoes at once, after a jump or a fall.</summary>
        void ComeDown(float metres) => Sound(transform.position, Mathf.Min(LandsLoudest, LandCarry + FallCarry * metres), true);

        void Begin(PlayerMotor.Act act)
        {
            if (act == PlayerMotor.Act.Dodging) Sound(transform.position, RollCarry, false);
            else if (act == PlayerMotor.Act.Climbing) Sound(transform.position, ClimbCarry, false);
        }

        /// <summary>A shoe has just come down here.</summary>
        public void Land(Vector3 at)
        {
            float carry = motor.NoiseRadius;
            if (carry > 0f) Sound(at, carry, motor.Speed > RunsAbove);
        }

        void Sound(Vector3 at, float carry, bool running)
        {
            int first = running ? WalkingTakes : 0, count = running ? RunningTakes : WalkingTakes;
            int one = first + Random.Range(0, count);
            if (one == last) one = first + (one - first + 1) % count; // never the same one twice running
            last = one;
            int take = (int)motor.Underfoot * TakesPerSurface + one;
            if (shoes != null)
            {
                shoes.pitch = Random.Range(0.93f, 1.07f);
                shoes.PlayOneShot(steps.clips[take], Mathf.Sqrt(Mathf.Clamp01(carry / LoudestRadius)));
            }
            WorldSound.Make(new WorldSound(steps, take, at, carry));
        }
    }
}
