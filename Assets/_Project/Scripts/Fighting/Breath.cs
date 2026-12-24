using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>
    /// She is fifteen, not a soldier. She can run as fast as she likes for as long as her breath lasts, and when it is gone
    /// she cannot help being heard.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Breath : MonoBehaviour
    {
        const float LastsFor = 10f, ComesBackIn = 7f;       // seconds
        const float Running = 3f, StillRuns = 3.4f;         // metres a second
        const float EnoughAgain = 0.45f, Hard = 0.35f;
        const float JumpCosts = 0.07f, ClimbCosts = 0.09f, DodgeCosts = 0.15f;
        const float Every = 1.25f, SpentCarry = 9f, HardCarry = 4f, HandOverMouth = 0.45f;

        [SerializeField] SoundCue panting;
        [SerializeField] AudioSource mouth;

        PlayerMotor motor;
        float untilNext;

        /// <summary>1 when she is rested, 0 when there is none left.</summary>
        public float Left { get; private set; } = 1f;
        /// <summary>She has run until she had none left, and has not got it back yet.</summary>
        public bool Spent { get; private set; }

        public void Configure(SoundCue cue, AudioSource source = null)
        {
            panting = cue;
            mouth = source;
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            motor.Began += Pay;
        }

        void OnDestroy() => motor.Began -= Pay;

        void Pay(PlayerMotor.Act act)
        {
            if (act != PlayerMotor.Act.Down) Costs(act == PlayerMotor.Act.Dodging ? DodgeCosts : act == PlayerMotor.Act.Climbing ? ClimbCosts : JumpCosts);
        }

        public void Costs(float share) => Left = Mathf.Max(0f, Left - share);

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (motor.Speed > Running && motor.Doing == PlayerMotor.Act.None) Left = Mathf.Max(0f, Left - deltaTime / LastsFor);
            else if (motor.Doing == PlayerMotor.Act.None) Left = Mathf.Min(1f, Left + deltaTime / ComesBackIn * (motor.Speed < 0.1f ? 1.2f : 0.8f));
            if (Left <= 0f) Spent = true;
            else if (Left >= EnoughAgain) Spent = false;
            motor.Fastest = Spent ? StillRuns : float.MaxValue;

            untilNext -= deltaTime;
            if (!Spent && Left > Hard || untilNext > 0f) return;
            untilNext = Every * Random.Range(0.9f, 1.12f);
            Pant();
        }

        void Pant()
        {
            if (panting == null || panting.clips.Length == 0) return;
            int take = Random.Range(0, panting.clips.Length);
            float carry = (Spent ? SpentCarry : HardCarry) * (motor.Stance == Stance.Crouching ? HandOverMouth : 1f);
            if (mouth != null)
            {
                mouth.pitch = Random.Range(0.97f, 1.05f);
                mouth.PlayOneShot(panting.clips[take], Mathf.Clamp01(carry / SpentCarry));
            }
            WorldSound.Make(new WorldSound(panting, take, transform.position + Vector3.up * 1.4f, carry));
        }

        /// <summary>She has rested, however long that took.</summary>
        public void Rest()
        {
            Left = 1f;
            Spent = false;
        }
    }
}
