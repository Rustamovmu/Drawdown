using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// How badly she is hurt. There are no numbers for it on the screen: one can see it in how she walks. She can take two wounds.
    /// The third is too much. A limp passes, a bad wound wants a bandage.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Wounds : MonoBehaviour
    {
        public const int Most = 2, MostBandages = 3;
        const float Mercy = 1f;                             // seconds after a wound in which nothing hurts her again
        const float Passes = 75f, BindsFor = 2.4f, StandsStill = 0.3f;
        const float HurtsFrom = 4.5f, BreaksFrom = 8f;      // metres she can fall

        PlayerMotor motor;
        float sinceHurt = 99f, binding = -1f;

        /// <summary>0 when she is well, 1 when she limps, 2 when one more would be the end.</summary>
        public int Level { get; private set; }
        public int Bandages { get; private set; }
        /// <summary>0 to 1 while she puts a bandage on, less than nothing when she does not.</summary>
        public float Binding => binding < 0f ? -1f : Mathf.Clamp01(binding / BindsFor);

        /// <summary>Something has hurt her, or she feels better: how bad it is now.</summary>
        public event Action<int> Changed;
        public event Action<bool> Bound;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            motor.Landed += Fall;
        }

        void OnDestroy() => motor.Landed -= Fall;

        void Fall(float metres)
        {
            if (metres > HurtsFrom) Hurt(metres > BreaksFrom ? Most : 1);
        }

        /// <summary>False if that was more than she can take.</summary>
        public bool Hurt(int by)
        {
            if (sinceHurt < Mercy) return true;
            bool stands = Level + by <= Most;
            sinceHurt = 0f;
            binding = -1f;
            Set(Mathf.Min(Most, Level + by));
            return stands;
        }

        void Set(int level)
        {
            Level = level;
            motor.Limp = level;
            Changed?.Invoke(level);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            sinceHurt += deltaTime;
            if (Level == 1 && sinceHurt > Passes) Set(0);
            if (binding < 0f) return;
            if (motor.Speed > StandsStill || motor.Doing != PlayerMotor.Act.None || motor.Airborne)
            {
                binding = -1f;
                Bound?.Invoke(false);
                return;
            }
            binding += deltaTime;
            if (binding < BindsFor) return;
            binding = -1f;
            Bandages--;
            sinceHurt = Mercy;
            Set(Level - 1);
            Bound?.Invoke(true);
        }

        /// <summary>She finds a bandage. False if she has enough of them.</summary>
        public bool Take()
        {
            if (Bandages >= MostBandages) return false;
            Bandages++;
            return true;
        }

        /// <summary>Begins to put one on. She has to stand still for it.</summary>
        public bool Bind()
        {
            if (Level == 0 || Bandages == 0 || binding >= 0f || motor.Doing != PlayerMotor.Act.None || motor.Airborne || motor.Speed > StandsStill) return false;
            binding = 0f;
            return true;
        }

        /// <summary>As she was when the game was saved, or when she comes round by the water.</summary>
        public void Restore(int level, int bandages)
        {
            Bandages = Mathf.Clamp(bandages, 0, MostBandages);
            binding = -1f;
            Set(Mathf.Clamp(level, 0, Most));
        }
    }
}
