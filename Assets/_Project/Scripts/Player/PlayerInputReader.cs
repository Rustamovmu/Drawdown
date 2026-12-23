using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drawdown
{
    /// <summary>The only class that reads input devices. Drives the motor and the orbit camera.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] CinemachineOrbitalFollow orbit;
        [SerializeField] float mouseDegreesPerPixel = 0.12f;
        [SerializeField] float stickDegreesPerSecond = 160f;

        PlayerMotor motor;
        InputActionMap map;
        InputAction move, look, run, crouch;
        bool crouching;

        public void Configure(InputActionAsset inputActions, CinemachineOrbitalFollow orbitCamera)
        {
            actions = inputActions;
            orbit = orbitCamera;
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            map = actions.FindActionMap("Player", throwIfNotFound: true);
            move = map.FindAction("Move", throwIfNotFound: true);
            look = map.FindAction("Look", throwIfNotFound: true);
            run = map.FindAction("Sprint", throwIfNotFound: true);
            crouch = map.FindAction("Crouch", throwIfNotFound: true);
        }

        void OnEnable()
        {
            map.Enable();
            Cursor.lockState = CursorLockMode.Locked;
        }

        void OnDisable()
        {
            map.Disable();
            Cursor.lockState = CursorLockMode.None;
        }

        void Update()
        {
            if (crouch.WasPressedThisFrame()) crouching = !crouching;
            Turn();
            motor.Tick(move.ReadValue<Vector2>(), run.IsPressed(), crouching, orbit.HorizontalAxis.Value, Time.deltaTime);
        }

        void Turn()
        {
            Vector2 delta = look.ReadValue<Vector2>();
            bool fromPointer = look.activeControl != null && look.activeControl.device is Pointer;
            delta *= fromPointer ? mouseDegreesPerPixel : stickDegreesPerSecond * Time.deltaTime;

            InputAxis yaw = orbit.HorizontalAxis;
            yaw.Value = yaw.ClampValue(yaw.Value + delta.x);
            orbit.HorizontalAxis = yaw;

            InputAxis pitch = orbit.VerticalAxis;
            pitch.Value = pitch.ClampValue(pitch.Value - delta.y);
            orbit.VerticalAxis = pitch;
        }
    }
}
