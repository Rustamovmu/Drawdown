using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drawdown
{
    /// <summary>Something one can get into, or onto. Who drives it is up to <see cref="Rider"/>.</summary>
    public abstract class Vehicle : MonoBehaviour
    {
        const float Shoulders = 0.26f, Height = 1.65f, Knee = 0.35f, Down = 1.6f;
        const float HeardEvery = 0.55f;

        /// <summary>Everything that can be driven right now.</summary>
        public static readonly List<Vehicle> All = new List<Vehicle>();

        [SerializeField] Transform seat;
        [Tooltip("Where one stands to get in, the driver's side first. Out again it is the same, if nothing is in the way.")]
        [SerializeField] Transform[] doors = new Transform[0];
        [Tooltip("Where hands and feet belong: left hand, right hand, left foot, right foot.")]
        [SerializeField] Transform[] holds = new Transform[4];
        [Tooltip("Where the recorder rides.")]
        [SerializeField] Transform shelf;
        [Tooltip("How far back the camera goes to see all of it.")]
        [SerializeField] float cameraDistance = 6.2f;
        [SerializeField] SoundCue sound;
        [Tooltip("A horn, or a bell.")]
        [SerializeField] SoundCue warning;
        [SerializeField] bool astride;

        float untilHeard;

        public bool Occupied { get; private set; }
        public Transform Seat => seat;
        public Transform[] Doors => doors;
        public Transform[] Holds => holds;
        public Transform Shelf => shelf;
        public float CameraDistance => cameraDistance;
        /// <summary>One sits on it rather than in it, with a foot on each side.</summary>
        public bool Astride => astride;
        /// <summary>It stands so that one can get into it, or can be stood up.</summary>
        public virtual bool CanBeTaken => transform.up.y >= 0.6f;
        /// <summary>It goes by her own strength, so there is a hard way of doing it.</summary>
        public virtual bool ByStrength => astride;
        /// <summary>The lake carries it.</summary>
        public virtual bool Floats => false;
        /// <summary>How far she leans forwards in it, in degrees, if that is not the same all the time.</summary>
        public virtual float? LeansBy => null;
        /// <summary>Nobody may get in just now.</summary>
        public bool Barred { get; set; }
        /// <summary>From there somebody could reach in and get hold of her.</summary>
        public virtual bool InReach(Vector3 hands) => false;
        protected SoundCue Sound => sound;

        /// <summary>Metres a second the way it looks; less than nothing backwards.</summary>
        public abstract float Speed { get; }
        /// <summary>How far away it can be heard, in metres.</summary>
        public abstract float NoiseRadius { get; }
        /// <summary>Faster than this nobody gets off.</summary>
        public abstract float SafeToLeave { get; }
        /// <summary>Its headlights are on.</summary>
        public virtual bool Lit => false;
        /// <summary>Something has hit it so hard that the lamps fail for a while.</summary>
        public virtual void LightsOut(float seconds) { }

        public void Seats(Transform driversSeat, Transform[] besideTheDoors)
        {
            seat = driversSeat;
            doors = besideTheDoors;
        }

        /// <summary>steer: -1 left to 1 right. pedal: 1 forwards, -1 brakes and then backs up. hard: the handbrake, or all her strength.</summary>
        public abstract void Drive(float steer, float pedal, bool hard);

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        public virtual void GetIn() => Occupied = true;

        public virtual void GetOut()
        {
            Drive(0f, 0f, false);
            Occupied = false;
        }

        /// <summary>Somebody has pressed the horn, or rung the bell.</summary>
        public event Action Warned;

        public void Warn()
        {
            Warned?.Invoke();
            if (warning != null) WorldSound.Make(new WorldSound(warning, 0, transform.position + Vector3.up * 0.7f, warning.carry));
        }

        /// <summary>How far somebody has to reach to get in.</summary>
        public float From(Vector3 feet)
        {
            float best = float.MaxValue;
            foreach (Transform door in doors)
            {
                Vector3 way = door.position - feet;
                if (Mathf.Abs(way.y) < 1.5f) best = Mathf.Min(best, new Vector2(way.x, way.z).magnitude);
            }
            return best;
        }

        /// <summary>The first door with room outside it.</summary>
        public virtual bool WayOut(out Vector3 feet)
        {
            foreach (Transform door in doors)
            {
                Vector3 above = new Vector3(door.position.x, door.position.y + 1f, door.position.z);
                if (!Physics.Raycast(above, Vector3.down, out RaycastHit floor, 1f + Down, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                feet = floor.point + Vector3.up * 0.03f;
                if (floor.normal.y < 0.6f || !CanStand(feet) || !Room(feet)) continue;
                Vector3 inside = seat.position, way = feet + Vector3.up * (Knee + Shoulders) - inside;
                if (!Blocked(inside, way)) return true;
            }
            feet = Vector3.zero;
            return false;
        }

        protected virtual bool CanStand(Vector3 feet) => true;

        static readonly Collider[] around = new Collider[12];
        static readonly RaycastHit[] between = new RaycastHit[12];

        bool Room(Vector3 feet)
        {
            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (Knee + Shoulders), feet + Vector3.up * (Height - Shoulders), Shoulders, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!around[i].transform.IsChildOf(transform) && !around[i].CompareTag("Player")) return false;
            return true;
        }

        bool Blocked(Vector3 from, Vector3 way)
        {
            int count = Physics.RaycastNonAlloc(from, way.normalized, between, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!between[i].transform.IsChildOf(transform) && !between[i].collider.CompareTag("Player")) return true;
            return false;
        }

        /// <summary>Lets everything with ears know, a few times a second, for as long as it makes a noise.</summary>
        protected void BeHeard(float deltaTime)
        {
            untilHeard -= deltaTime;
            float carry = NoiseRadius;
            if (carry <= 0f || untilHeard > 0f) return;
            untilHeard = HeardEvery;
            int take = sound != null && sound.clips.Length > 0 ? Random.Range(0, sound.clips.Length) : 0;
            WorldSound.Make(new WorldSound(sound, take, transform.position + Vector3.up * 0.6f, carry));
        }
    }
}
