using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>What a car does to somebody: how fast it goes decides, and it does so with the square of it.</summary>
    public static class Ram
    {
        /// <summary>Metres a second. A car that creeps only pushes.</summary>
        public const float From = 3f;
        const float Hardness = 36f;
        const float NeverFaster = 17f, Along = 0.94f, Aside = 0.22f, LeastAside = 3.1f, Up = 0.11f, LeastUp = 1.7f; // no higher than over the corner of the hood

        /// <summary>For how many seconds it would stop something the size of the Lamplighter: 1 at 20 km/h, 4 at 43, 11 at 72.</summary>
        public static float Power(float pace) => pace * pace / Hardness;

        /// <summary>Which way it throws them, and how fast: along with the car, up, and to the side on which they stood, so that it never goes through them.</summary>
        public static Vector3 Away(Vector3 going, Vector3 car, Vector3 them)
        {
            going.y = 0f;
            float pace = Mathf.Min(going.magnitude, NeverFaster);
            Vector3 way = going.normalized, right = Vector3.Cross(Vector3.up, way);
            float side = Vector3.Dot(them - car, right) < 0f ? -1f : 1f;
            return going * Along + right * (side * Mathf.Max(LeastAside, pace * Aside)) + Vector3.up * (LeastUp + pace * Up);
        }
    }

    /// <summary>The way of somebody who has been thrown: through the air, then along the ground, and no further than to the next wall.</summary>
    public class Flung
    {
        const float Slides = 10f, Thick = 0.4f, Bounces = 0.15f, Falls = 9.81f, FromTheHip = 1.2f;

        static readonly RaycastHit[] found = new RaycastHit[8];

        Vector3 goes;

        public bool Over { get; private set; } = true;

        public void Go(Vector3 thatWay)
        {
            goes = thatWay;
            Over = false;
        }

        public void Stop() => Over = true;

        /// <summary>Where they are after so many seconds more.</summary>
        public Vector3 Step(Vector3 at, float deltaTime)
        {
            if (Over) return at;
            Vector3 along = new Vector3(goes.x, 0f, goes.z);
            if (along.sqrMagnitude > 0.01f && Meets(at + Vector3.up * 0.5f, along.normalized, Thick + along.magnitude * deltaTime, out _)) goes = new Vector3(-goes.x * Bounces, goes.y, -goes.z * Bounces);
            goes.y -= Falls * deltaTime;
            at += goes * deltaTime;
            if (goes.y > 0f || !Meets(at + Vector3.up * FromTheHip, Vector3.down, FromTheHip - goes.y * deltaTime + 0.05f, out RaycastHit floor)) return at;
            at.y = floor.point.y;
            Vector3 slides = Vector3.MoveTowards(new Vector3(goes.x, 0f, goes.z), Vector3.zero, Slides * deltaTime);
            goes = new Vector3(slides.x, -0.5f, slides.z);
            Over = slides == Vector3.zero;
            return at;
        }

        /// <summary>The nearest thing that way that is no car and nobody.</summary>
        static bool Meets(Vector3 from, Vector3 way, float far, out RaycastHit nearest)
        {
            nearest = default;
            bool any = false;
            int count = Physics.RaycastNonAlloc(from, way, found, far, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (any && found[i].distance >= nearest.distance || found[i].collider.GetComponentInParent<Vehicle>() != null) continue;
                nearest = found[i];
                any = true;
            }
            return any;
        }
    }

    /// <summary>
    /// Somebody, or something, that a car can run into. They have no shell that a car could feel, so this knows how much room they take.
    /// Whoever does not have this is never run into: children and the dog are always out of the way in time.
    /// </summary>
    public class InTheRoad : MonoBehaviour
    {
        const float Again = 0.9f, Tall = 2f, Bounces = 0.12f, TipsFor = 0.9f;

        public static readonly List<InTheRoad> All = new List<InTheRoad>();

        [SerializeField] float kilos = 75f, wide = 0.35f;
        [Tooltip("How many degrees the body leans over the hood while it flies, if it does not know by itself how one falls.")]
        [SerializeField] float tips;

        readonly Flung flung = new Flung();
        IRammed who;
        Transform body;
        Quaternion stood;
        Vector3 way;
        float next, flies;

        public void Configure(float weighs, float radius, float leans = 0f)
        {
            kilos = weighs;
            wide = radius;
            tips = leans;
        }

        /// <summary>A car has thrown them, and they do not lie still yet.</summary>
        public bool Flies => !flung.Over;

        void OnEnable()
        {
            who = GetComponent<IRammed>();
            next = 0f;
            All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
            flung.Stop();
            Upright();
        }

        /// <summary>Whether a box that goes this way touches them within its next step.</summary>
        public bool Meets(Transform car, Bounds shell, Vector3 step)
        {
            Vector3 at = car.InverseTransformPoint(transform.position), low = Vector3.Min(shell.min, shell.min + step), high = Vector3.Max(shell.max, shell.max + step);
            if (at.y > high.y || at.y + Tall < low.y) return false;
            float x = Mathf.Max(low.x - at.x, 0f, at.x - high.x), z = Mathf.Max(low.z - at.z, 0f, at.z - high.z);
            return x * x + z * z < wide * wide;
        }

        /// <summary>A car has them. What is left of its speed afterwards, 0 to 1 and a little backwards if they do not give way; or nothing if they have already been hit.</summary>
        public float? Hit(Vector3 going, float pace, float weighs, Vector3 car)
        {
            if (who == null || !who.There || Time.time < next) return null;
            next = Time.time + Again;
            Vector3 away = Ram.Away(going, car, transform.position);
            if (!who.Rammed(new Blow(transform.position + Vector3.up * 0.7f, going / pace, Ram.Power(pace), Means.Ram))) return -Bounces;
            if (isActiveAndEnabled) // some are gone at once
            {
                flung.Go(away);
                way = going / pace;
                flies = 0f;
                if (tips > 0f && body == null)
                {
                    var moves = GetComponentInChildren<Animator>();
                    if (moves != null && moves.transform != transform)
                    {
                        body = moves.transform;
                        stood = body.localRotation;
                    }
                }
            }
            return weighs / (weighs + kilos);
        }

        void LateUpdate()
        {
            if (Flies) Fly(Time.deltaTime); // after they have decided for themselves where they are
        }

        /// <summary>On through the air, for so many seconds.</summary>
        public void Fly(float deltaTime)
        {
            transform.position = flung.Step(transform.position, deltaTime);
            flies += deltaTime;
            if (body == null) return;
            if (flung.Over)
            {
                Upright();
                return;
            }
            float lean = tips * Mathf.Sin(Mathf.Clamp01(flies / TipsFor) * Mathf.PI);
            body.rotation = Quaternion.AngleAxis(lean, Vector3.Cross(way, Vector3.up)) * transform.rotation * stood;
        }

        void Upright()
        {
            if (body != null) body.localRotation = stood;
        }

        /// <summary>Whoever still stands there holds up a car that only creeps.</summary>
        public Vector3 Holds(Vector3 car, Vector3 going)
        {
            if (who == null || !who.There) return going;
            Vector3 to = transform.position - car;
            to.y = 0f;
            float into = Vector3.Dot(going, to.normalized);
            return into > 0f ? going - to.normalized * into : going;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => All.Clear();
    }
}
