using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Drawdown
{
    /// <summary>The only class that reads input devices. Drives the motor, the orbit camera and the recorder.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] CinemachineOrbitalFollow orbit;
        [SerializeField] float mouseDegreesPerPixel = 0.12f;
        [SerializeField] float stickDegreesPerSecond = 160f;

        PlayerMotor motor;
        RecorderCarrier carrier;
        Rider rider;
        InputActionMap map;
        InputAction move, look, run, crouch, interact, brake;
        InputAction record, play, putDown, throwIt, nextTape, previousTape;
        bool crouching;

        public void Configure(InputActionAsset inputActions, CinemachineOrbitalFollow orbitCamera)
        {
            actions = inputActions;
            orbit = orbitCamera;
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            carrier = GetComponent<RecorderCarrier>();
            rider = GetComponent<Rider>();
            map = actions.FindActionMap("Player", throwIfNotFound: true);
            move = map.FindAction("Move", throwIfNotFound: true);
            look = map.FindAction("Look", throwIfNotFound: true);
            run = map.FindAction("Sprint", throwIfNotFound: true);
            crouch = map.FindAction("Crouch", throwIfNotFound: true);
            interact = map.FindAction("Interact", throwIfNotFound: true);
            brake = map.FindAction("Jump", throwIfNotFound: true);
            record = map.FindAction("Record", throwIfNotFound: true);
            play = map.FindAction("Play", throwIfNotFound: true);
            putDown = map.FindAction("PutDown", throwIfNotFound: true);
            throwIt = map.FindAction("Throw", throwIfNotFound: true);
            nextTape = map.FindAction("Next", throwIfNotFound: true);
            previousTape = map.FindAction("Previous", throwIfNotFound: true);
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
            Turn();
            if (rider != null && interact.WasPressedThisFrame()) rider.GetInOrOut();
            Vehicle vehicle = rider != null ? rider.Riding : null;
            if (vehicle != null)
            {
                Drive(vehicle);
                if (carrier != null) UseRecorder(carrier.Recorder);
                return;
            }
            if (crouch.WasPressedThisFrame()) crouching = !crouching;
            motor.Tick(move.ReadValue<Vector2>(), run.IsPressed(), crouching, orbit.HorizontalAxis.Value, Time.deltaTime);
            if (carrier != null) UseRecorder(carrier.Recorder);
        }

        void Drive(Vehicle vehicle)
        {
            crouching = false;
            Vector2 pedals = move.ReadValue<Vector2>();
            vehicle.Drive(pedals.x, pedals.y, vehicle.Astride ? run.IsPressed() : brake.IsPressed());
            if (throwIt.WasPressedThisFrame()) vehicle.Warn();
        }

        void UseRecorder(TapeRecorder recorder)
        {
            bool reachable = carrier.WithinReach;
            if (record.WasReleasedThisFrame() || !reachable) recorder.StopRecording();
            if (!reachable) return;

            if (record.WasPressedThisFrame()) recorder.StartRecording();
            if (play.WasPressedThisFrame()) recorder.TogglePlay();
            if (nextTape.WasPressedThisFrame()) recorder.ChangeTape(1);
            if (previousTape.WasPressedThisFrame()) recorder.ChangeTape(-1);
            if (putDown.WasPressedThisFrame()) carrier.PutDownOrPickUp();
            if (throwIt.WasPressedThisFrame()) carrier.Throw(Quaternion.Euler(0f, orbit.HorizontalAxis.Value, 0f) * Vector3.forward);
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
