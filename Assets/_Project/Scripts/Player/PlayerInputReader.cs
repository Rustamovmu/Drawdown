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
        [SerializeField, Tooltip("Share of the usual speed while she aims.")] float whileAiming = 0.55f;

        /// <summary>What the player prefers: 1 is what it was made for.</summary>
        public static float LookSpeed { get; set; } = 1f;

        PlayerMotor motor;
        Handy handy;
        RecorderCarrier carrier;
        Rider rider;
        Armed armed;
        Transform view;
        InputActionMap map;
        InputAction move, look, run, crouch, interact, brake;
        InputAction record, play, putDown, throwIt, nextTape, previousTape, attack, aim, draw;
        bool crouching;

        /// <summary>Puts the camera behind her when she is set down somewhere.</summary>
        public void LookAlong(float yaw)
        {
            InputAxis axis = orbit.HorizontalAxis;
            axis.Value = Mathf.DeltaAngle(0f, yaw);
            orbit.HorizontalAxis = axis;
        }

        public void Configure(InputActionAsset inputActions, CinemachineOrbitalFollow orbitCamera)
        {
            actions = inputActions;
            orbit = orbitCamera;
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            handy = GetComponent<Handy>();
            carrier = GetComponent<RecorderCarrier>();
            rider = GetComponent<Rider>();
            armed = GetComponent<Armed>();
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
            attack = map.FindAction("Attack", throwIfNotFound: true);
            aim = map.FindAction("Aim", throwIfNotFound: true);
            draw = map.FindAction("Draw", throwIfNotFound: true);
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
            // The story comes first, and what lies at her feet before the car next to it.
            if (interact.WasPressedThisFrame() && !(handy != null && handy.Use()) && !(armed != null && armed.Take()) && rider != null) rider.GetInOrOut();
            Vehicle vehicle = rider != null ? rider.Riding : null;
            if (vehicle != null)
            {
                Drive(vehicle);
                if (carrier != null) UseRecorder(carrier.Recorder);
                return;
            }
            if (crouch.WasPressedThisFrame()) crouching = !crouching;
            motor.Tick(move.ReadValue<Vector2>(), run.IsPressed(), crouching, orbit.HorizontalAxis.Value, Time.deltaTime);
            if (armed != null) UseWeapon();
            if (carrier != null) UseRecorder(carrier.Recorder);
        }

        void UseWeapon()
        {
            if (view == null && Camera.main != null) view = Camera.main.transform;
            if (view != null) armed.Point(aim.IsPressed(), view.position, view.forward);
            if (draw.WasPressedThisFrame()) armed.PutAwayOrDraw();
            if (armed.InHand == null) return;
            if (attack.WasPressedThisFrame()) armed.Trigger();
            if (record.WasPressedThisFrame()) armed.Reload();
            if (nextTape.WasPressedThisFrame()) armed.Change(1);
            if (previousTape.WasPressedThisFrame()) armed.Change(-1);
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
            delta *= LookSpeed;
            if (armed != null && armed.Aiming) delta *= whileAiming;

            InputAxis yaw = orbit.HorizontalAxis;
            yaw.Value = yaw.ClampValue(yaw.Value + delta.x);
            orbit.HorizontalAxis = yaw;

            InputAxis pitch = orbit.VerticalAxis;
            pitch.Value = pitch.ClampValue(pitch.Value - delta.y);
            orbit.VerticalAxis = pitch;
        }
    }
}
