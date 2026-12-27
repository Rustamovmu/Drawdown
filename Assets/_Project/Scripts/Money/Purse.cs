using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The coins Wren has. Whatever lies in her way she takes in passing.</summary>
    public class Purse : MonoBehaviour
    {
        const float Reach = 1.7f, FromACar = 3.2f, SameFloor = 1.8f;

        Rider rider;

        public int Coins { get; private set; }

        /// <summary>By how many there are more or fewer.</summary>
        public event Action<int> Changed;

        void Awake() => rider = GetComponent<Rider>();
        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            float reach = rider != null && rider.Riding != null ? FromACar : Reach;
            for (int i = Drawdown.Coins.All.Count - 1; i >= 0; i--)
            {
                Coins one = Drawdown.Coins.All[i];
                Vector3 way = one.transform.position - transform.position;
                bool near = Mathf.Abs(way.y) < SameFloor && way.x * way.x + way.z * way.z < reach * reach;
                if (one.Comes(near, transform, deltaTime)) Gain(one.Take());
            }
        }

        public void Gain(int coins)
        {
            if (coins <= 0) return;
            Coins += coins;
            Changed?.Invoke(coins);
        }

        /// <summary>False, and nothing is gone, if she has too few.</summary>
        public bool Pay(int coins)
        {
            if (coins > Coins) return false;
            Coins -= coins;
            Changed?.Invoke(-coins);
            return true;
        }

        /// <summary>What she had the evening before.</summary>
        public void Restore(int coins) => Coins = Mathf.Max(0, coins);
    }
}
