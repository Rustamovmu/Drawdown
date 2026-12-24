using UnityEngine;

namespace Drawdown
{
    /// <summary>What the story has within Wren's reach.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Handy : MonoBehaviour
    {
        const float SameFloor = 2.2f;

        Rider rider;

        public Usable Near { get; private set; }

        PlayerMotor motor;

        void Awake()
        {
            rider = GetComponent<Rider>();
            motor = GetComponent<PlayerMotor>();
        }

        void Update()
        {
            Near = null;
            if (rider != null && rider.Riding != null) return;
            float best = float.MaxValue;
            foreach (Usable one in Usable.All)
            {
                if (!one.Open) continue;
                Vector3 way = one.transform.position - transform.position;
                if (Mathf.Abs(way.y) > SameFloor) continue;
                way.y = 0f;
                float far = way.magnitude;
                if (far > one.Reach || far >= best) continue;
                best = far;
                Near = one;
            }
        }

        public bool Use()
        {
            if (Near == null || !Near.Open) return false;
            Near.Use(motor.Stance == Stance.Crouching);
            return true;
        }
    }
}
