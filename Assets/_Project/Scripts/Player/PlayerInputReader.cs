using System.Linq;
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

        const float Tap = 0.25f, HasStopped = 0.15f; // seconds
        const float Steadies = 0.6f; // a thumb is not as exact as a mouse, so it slows down over what she could hit
        const float Passes = 1.4f; // metres
        const float Walks = 0.7f;  // up to here a stick means walking, and all the way to its ring she jogs

        /// <summary>What the player prefers: 1 is what it was made for.</summary>
        public static float LookSpeed { get; set; } = 1f;

        PlayerMotor motor;
        Handy handy;
        RecorderCarrier carrier;
        Rider rider;
        Armed armed;
        readonly AimHelp help = new AimHelp();
        readonly OwnTrigger own = new OwnTrigger();
        readonly ViewFollows follows = new ViewFollows();
        Transform view;
        InputActionMap map;
        InputAction move, look, run, crouch, interact, jump;
        InputAction record, play, putDown, throwIt, nextTape, previousTape, attack, aim, draw, dodge, kick, bind, flashlight;
        Fists fists;
        Wounds wounds;
        Struggle struggle;
        Torch torch;
        bool crouching, runsOn, ranOn;
        float pressedFor, stoodFor, looked;

        /// <summary>
        /// Whoever plays with fingers has a button less to look for: rounds and bandages within her reach she takes in passing.
        /// A weapon she has to want.
        /// </summary>
        public bool TakesInPassing(Component thing)
        {
            if (!Fingers.On || armed == null || thing == null) return false;
            if (thing is Found found) return found.OnlyRounds;
            Vector3 there = thing.transform.position;
            return thing.TryGetComponent(out Bandage _) && Vector3.ProjectOnPlane(there - transform.position, Vector3.up).magnitude < Passes && !armed.Hidden(there);
        }

        /// <summary>Puts the camera behind her when she is set down somewhere.</summary>
        public void LookAlong(float yaw)
        {
            InputAxis axis = orbit.HorizontalAxis;
            axis.Value = Mathf.DeltaAngle(0f, yaw);
            orbit.HorizontalAxis = axis;
            follows.Forget();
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
            fists = GetComponent<Fists>();
            wounds = GetComponent<Wounds>();
            struggle = GetComponent<Struggle>();
            torch = GetComponent<Torch>();
            map = actions.FindActionMap("Player", throwIfNotFound: true);
            move = map.FindAction("Move", throwIfNotFound: true);
            look = map.FindAction("Look", throwIfNotFound: true);
            run = map.FindAction("Sprint", throwIfNotFound: true);
            crouch = map.FindAction("Crouch", throwIfNotFound: true);
            interact = map.FindAction("Interact", throwIfNotFound: true);
            jump = map.FindAction("Jump", throwIfNotFound: true);
            record = map.FindAction("Record", throwIfNotFound: true);
            play = map.FindAction("Play", throwIfNotFound: true);
            putDown = map.FindAction("PutDown", throwIfNotFound: true);
            throwIt = map.FindAction("Throw", throwIfNotFound: true);
            nextTape = map.FindAction("Next", throwIfNotFound: true);
            previousTape = map.FindAction("Previous", throwIfNotFound: true);
            attack = map.FindAction("Attack", throwIfNotFound: true);
            aim = map.FindAction("Aim", throwIfNotFound: true);
            draw = map.FindAction("Draw", throwIfNotFound: true);
            dodge = map.FindAction("Dodge", throwIfNotFound: true);
            kick = map.FindAction("Kick", throwIfNotFound: true);
            bind = map.FindAction("Bind", throwIfNotFound: true);
            flashlight = map.FindAction("Torch", throwIfNotFound: true);
        }

        void OnEnable()
        {
            map.Enable();
            Fingers.Changed += Share;
            InputSystem.onDeviceChange += ShareAgain;
            Share();
        }

        void OnDisable()
        {
            map.Disable();
            Fingers.Changed -= Share;
            InputSystem.onDeviceChange -= ShareAgain;
            map.devices = null;
            runsOn = false;
            Cursor.lockState = CursorLockMode.None;
        }

        void ShareAgain(InputDevice one, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Removed) Share();
        }

        /// <summary>While fingers play, the mouse is at most one of them: it neither looks round nor strikes. And it has to be free to move.</summary>
        void Share()
        {
            Cursor.lockState = Fingers.On ? CursorLockMode.None : CursorLockMode.Locked;
            bool all = map.devices == null;
            if (Fingers.On) map.devices = InputSystem.devices.Where(d => !(d is Pointer)).ToArray();
            else if (!all) map.devices = null;
        }

        void Update()
        {
            Turn();
            if (struggle != null && struggle.Held)
            {
                Fight();
                return;
            }
            if (flashlight.WasPressedThisFrame() && torch != null) torch.Toggle();
            if (armed != null && TakesInPassing(armed.Near)) armed.Take();
            bool took = handy != null && TakesInPassing(handy.Near) && handy.Use();
            // The story comes first, and what lies at her feet before the car next to it. If there is nothing at all, she sees to herself.
            if (interact.WasPressedThisFrame() && !took && !(handy != null && handy.Use()) && !(armed != null && armed.Take()) && !(rider != null && rider.GetInOrOut())) Bind();
            Vehicle vehicle = rider != null ? rider.Riding : null;
            if (vehicle != null)
            {
                Drive(vehicle);
                if (carrier != null) UseRecorder(carrier.Recorder);
                return;
            }
            Vector2 way = move.ReadValue<Vector2>();
            bool runs = Runs(way);
            Follow(way);
            Move(runs);
            motor.Tick(follows.Stick, runs, crouching, follows.From, Time.deltaTime);
            if (armed != null) UseWeapon(runs);
            if (carrier != null) UseRecorder(carrier.Recorder);
        }

        /// <summary>A hand on the mouse turns the picture itself. A thumb that walks has enough to do.</summary>
        void Follow(Vector2 way)
        {
            InputDevice from = move.activeControl?.device;
            InputAxis yaw = orbit.HorizontalAxis;
            float turns = follows.Follow(way, looked, motor.Facing.HasValue || !(from is FingerPad || from is Gamepad), yaw.Value, Time.deltaTime);
            yaw.Value = yaw.ClampValue(yaw.Value + turns);
            orbit.HorizontalAxis = yaw;
            motor.Brisk = from is FingerPad || from is Gamepad ? Mathf.InverseLerp(Walks, 1f, way.magnitude) : 0f;
        }

        /// <summary>Something holds her. Every key she would fight with helps.</summary>
        void Fight()
        {
            crouching = runsOn = false;
            if (jump.WasPressedThisFrame() || attack.WasPressedThisFrame() || kick.WasPressedThisFrame() || interact.WasPressedThisFrame()) struggle.Pull();
            if (carrier != null) carrier.Recorder.StopRecording();
            if (rider != null && rider.Riding != null) rider.Riding.Drive(0f, 0f, false);
            else motor.Tick(Vector2.zero, false, false, orbit.HorizontalAxis.Value, Time.deltaTime);
        }

        /// <summary>Whoever holds the key runs for as long as they hold it. After a short tap she runs until she stops.</summary>
        bool Runs(Vector2 way)
        {
            bool goes = way != Vector2.zero;
            if (run.WasPressedThisFrame())
            {
                ranOn = runsOn;
                runsOn = false;
                pressedFor = 0f;
            }
            if (run.IsPressed()) pressedFor += Time.deltaTime;
            if (run.WasReleasedThisFrame() && pressedFor < Tap && goes) runsOn = !ranOn;
            stoodFor = goes ? 0f : stoodFor + Time.deltaTime;
            if (stoodFor > HasStopped) runsOn = false;
            bool runs = goes && (run.IsPressed() || runsOn);
            if (runs) crouching = false; // nobody runs on their knees
            return runs;
        }

        void Move(bool runs)
        {
            bool low = crouch.WasPressedThisFrame();
            if (dodge.WasPressedThisFrame() || low && runs)
            {
                if (motor.Dodge(follows.Stick, follows.From)) crouching = false; // and if she cannot just now, she runs on
            }
            else if (low) crouching = !crouching;
            if (jump.WasPressedThisFrame())
            {
                if (crouching) crouching = false;
                else motor.Jump();
            }
            if (bind.WasPressedThisFrame()) Bind();
            if (fists == null) return;
            float yaw = orbit.HorizontalAxis.Value;
            if (kick.WasPressedThisFrame() && !crouching) fists.Kick(yaw);
            // On a gamepad the same trigger throws the recorder, if she has it in her hand.
            else if (attack.WasPressedThisFrame() && !throwIt.WasPressedThisFrame() && (armed == null || armed.InHand == null))
            {
                crouching = false;
                fists.Punch(yaw);
            }
        }

        void Bind()
        {
            if (wounds != null) wounds.Bind();
        }

        Transform View
        {
            get
            {
                if (view == null && Camera.main != null) view = Camera.main.transform;
                return view;
            }
        }

        void UseWeapon(bool runs)
        {
            if (View != null) armed.Point(aim.IsPressed(), View.position, help.Way ?? View.forward, runs);
            if (draw.WasPressedThisFrame() || aim.WasPressedThisFrame() && armed.InHand == null) armed.PutAwayOrDraw();
            if (armed.InHand == null) return;
            bool alone = Fingers.On && own.Pulled(armed, Time.deltaTime);
            armed.Holding = attack.IsPressed() || alone;
            if (attack.WasPressedThisFrame() || alone && (armed.Ready || !armed.Levelled)) armed.Trigger();
            if (record.WasPressedThisFrame()) armed.Reload();
            if (nextTape.WasPressedThisFrame()) armed.Change(1);
            if (previousTape.WasPressedThisFrame()) armed.Change(-1);
        }

        void Drive(Vehicle vehicle)
        {
            crouching = runsOn = false;
            Vector2 pedals = move.ReadValue<Vector2>();
            vehicle.Drive(pedals.x, pedals.y, vehicle.ByStrength ? run.IsPressed() : jump.IsPressed());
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
            InputDevice from = look.activeControl?.device;
            if (!(from is FingerPad)) delta *= from is Pointer ? mouseDegreesPerPixel : stickDegreesPerSecond * Time.deltaTime;
            else if (armed != null && armed.OnTarget) delta *= Steadies;
            delta *= LookSpeed;
            if (armed != null && armed.Levelled) delta *= whileAiming;
            looked = delta.x;
            if (armed != null && Fingers.On && View != null) delta += help.Pull(armed, View.position, View.forward, delta, attack.WasPressedThisFrame(), Time.deltaTime);

            InputAxis yaw = orbit.HorizontalAxis;
            yaw.Value = yaw.ClampValue(yaw.Value + delta.x);
            orbit.HorizontalAxis = yaw;

            InputAxis pitch = orbit.VerticalAxis;
            pitch.Value = pitch.ClampValue(pitch.Value - delta.y);
            orbit.VerticalAxis = pitch;
        }
    }
}
