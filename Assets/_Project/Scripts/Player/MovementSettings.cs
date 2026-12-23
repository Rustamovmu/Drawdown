using System;
using UnityEngine;

namespace Drawdown
{
    [Serializable]
    public class MovementSettings
    {
        [Header("Speeds, metres per second")]
        public float walkSpeed = 1.7f;
        public float runSpeed = 5f;
        public float crouchSpeed = 1f;
        public float acceleration = 14f;

        [Header("Body, metres")]
        public float standingHeight = 1.65f;
        public float crouchingHeight = 1f;
        public float radius = 0.28f;

        [Header("Feel")]
        public float gravity = -20f;
        public float turnDegreesPerSecond = 540f;
    }
}
