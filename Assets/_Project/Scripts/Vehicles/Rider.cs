using UnityEngine;

namespace Drawdown
{
    /// <summary>Lets Wren get into a car or onto a bicycle, and out again where there is room.</summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Rider : MonoBehaviour
    {
        const float Reach = 1.25f, HurtsFrom = 13f;     // metres; metres a second at once

        [SerializeField] RecorderCarrier carrier;
        [SerializeField] Crossing crossing;

        CharacterController body;
        PlayerMotor motor;
        Collider[] shell = new Collider[0];
        string[] tags = new string[0];

        /// <summary>What she sits in, or nothing.</summary>
        public Vehicle Riding { get; private set; }
        /// <summary>What she could get into from here.</summary>
        public Vehicle Near { get; private set; }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            motor = GetComponent<PlayerMotor>();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (Riding != null)
            {
                if (!Riding.isActiveAndEnabled || (crossing != null && crossing.Underway)) Fall();
                return;
            }
            Near = null;
            float best = Reach;
            foreach (Vehicle one in Vehicle.All)
            {
                if (one.Occupied || one.Barred || !one.CanBeTaken) continue;
                float away = one.From(transform.position);
                if (away >= best) continue;
                best = away;
                Near = one;
            }
        }

        public bool GetInOrOut()
        {
            if (Riding == null)
            {
                if (Near == null) return false;
                Enter(Near);
                return true;
            }
            if (Mathf.Abs(Riding.Speed) > Riding.SafeToLeave || !Riding.WayOut(out Vector3 feet)) return false;
            Leave(feet);
            return true;
        }

        /// <summary>Out of it, whether she wants to or not.</summary>
        public void Fall()
        {
            if (Riding != null) Leave(Riding.WayOut(out Vector3 feet) ? feet : Riding.transform.position + Vector3.up * 0.1f);
        }

        void Enter(Vehicle vehicle)
        {
            if (TryGetComponent(out Armed armed)) armed.PutAway();
            Riding = vehicle;
            Near = null;
            motor.Rest();
            body.enabled = false;
            transform.SetParent(vehicle.Seat, true);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            // The camera looks past whatever belongs to the player.
            shell = vehicle.GetComponentsInChildren<Collider>();
            tags = new string[shell.Length];
            for (int i = 0; i < shell.Length; i++)
            {
                tags[i] = shell[i].tag;
                shell[i].tag = "Player";
            }
            if (carrier != null && vehicle.Shelf != null) carrier.Stow(vehicle.Shelf);
            vehicle.GetIn();
            if (vehicle is Car car) car.Jolted += Jolt;
        }

        /// <summary>So hard that she hits the wheel. It hurts, but a car alone is never the end of her.</summary>
        void Jolt(float lost)
        {
            if (lost > HurtsFrom && TryGetComponent(out Wounds wounds) && wounds.Level == 0) wounds.Hurt(1);
        }

        void Leave(Vector3 feet)
        {
            Vector3 looks = Vector3.ProjectOnPlane(Riding.transform.forward, Vector3.up);
            for (int i = 0; i < shell.Length; i++) shell[i].tag = tags[i];
            if (Riding is Car car) car.Jolted -= Jolt;
            Riding.GetOut();
            Riding = null;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(feet, Quaternion.LookRotation(looks));
            transform.localScale = Vector3.one;
            Physics.SyncTransforms();
            motor.Rest(); // however far down the hill she got in
            body.enabled = true;
            if (carrier != null) carrier.TakeAlong();
        }
    }
}
