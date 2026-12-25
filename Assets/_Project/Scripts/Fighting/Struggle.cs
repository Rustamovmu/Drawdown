using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Something that holds on to her with its hands, and can be got rid of.</summary>
    public interface IHoldsOn
    {
        Vector3 At { get; }
        /// <summary>She has got free, and has kicked it away.</summary>
        void ShakenOff();
    }

    /// <summary>Something has hold of her. If she fights hard enough she gets free of it; if she does nothing its hands only close again.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Struggle : MonoBehaviour
    {
        const float EachPull = 0.2f, ClosesAgain = 0.25f;   // of what it takes, for each try and for each second

        PlayerMotor motor;
        Rider rider;
        IHoldsOn holder;

        public bool Held => holder != null;
        /// <summary>0 when it holds her fast, 1 when she is free.</summary>
        public float Share { get; private set; }
        /// <summary>Seconds since she got free.</summary>
        public float SinceFree { get; private set; } = 99f;

        public event Action Seized, Freed;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            rider = GetComponent<Rider>();
        }

        /// <summary>False if its hands close on nothing.</summary>
        public bool Seize(IHoldsOn by)
        {
            if (Held || motor.Slips) return false;
            holder = by;
            Share = 0f;
            Seized?.Invoke();
            return true;
        }

        public void Pull()
        {
            if (!Held) return;
            Share += EachPull;
            if (Share < 1f) return;
            IHoldsOn was = holder;
            holder = null;
            Share = 0f;
            SinceFree = 0f;
            was.ShakenOff();
            Freed?.Invoke();
        }

        /// <summary>It has let go of her, or has her for good.</summary>
        public void Over()
        {
            holder = null;
            Share = 0f;
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            SinceFree += deltaTime;
            if (!Held) return;
            Share = Mathf.Max(0f, Share - ClosesAgain * deltaTime);
            motor.Plant(0.1f);
            if (rider != null && rider.Riding != null) return; // she sits, and stays sitting
            Vector3 there = Vector3.ProjectOnPlane(holder.At - transform.position, Vector3.up);
            if (there.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(there), 420f * deltaTime);
        }
    }
}
