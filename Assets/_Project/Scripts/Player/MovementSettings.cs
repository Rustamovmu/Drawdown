using System;
using UnityEngine;

namespace Drawdown
{
    [Serializable]
    public class MovementSettings
    {
        [Header("Speeds, metres per second")]
        public float walkSpeed = 2.2f;
        public float runSpeed = 5f;
        public float crouchSpeed = 1.2f;
        public float acceleration = 30f;

        [Header("Body, metres")]
        public float standingHeight = 1.65f;
        public float crouchingHeight = 1f;
        public float radius = 0.28f;

        [Header("Feel")]
        public float gravity = -20f;
        public float turnDegreesPerSecond = 720f;
    }
}
