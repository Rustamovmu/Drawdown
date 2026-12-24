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
        public float dodgeSpeed = 6.4f;

        [Header("Body, metres")]
        public float standingHeight = 1.65f;
        public float crouchingHeight = 1f;
        public float radius = 0.28f;

        [Header("Feel")]
        [Tooltip("How far her shoes leave the ground, in metres.")]
        public float jumpHeight = 0.85f;
        public float gravity = -20f;
        public float turnDegreesPerSecond = 540f;
    }
}
