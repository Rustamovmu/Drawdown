using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The torch on the strap of her bag. It shines where she looks, and what lives in the dark does not care for it.</summary>
    [DefaultExecutionOrder(70)] // after the camera and her body
    public class Torch : MonoBehaviour
    {
        const float Reaches = 13f, HalfWay = 26f;        // metres and degrees within which it really lights something up
        const float Chest = 1.32f, Aside = 0.16f, Ahead = 0.24f, Follows = 11f;
        const float Warms = 9f, Steady = 1f;

        [SerializeField] Light beam;
        [SerializeField] Transform view;
        [SerializeField] AudioSource hand;
        [SerializeField] AudioClip click;
        [SerializeField] LayerMask solid = Physics.DefaultRaycastLayers;

        float fails, warm, full;

        /// <summary>The one there is, if there is one.</summary>
        public static Torch Hers { get; private set; }

        /// <summary>She has switched it on.</summary>
        public bool On { get; private set; }
        /// <summary>It gives light just now.</summary>
        public bool Shines => On && fails <= 0f;

        public void Configure(Light itsBeam, Transform whereSheLooks)
        {
            beam = itsBeam;
            view = whereSheLooks;
            Begin();
        }

        void Awake()
        {
            if (beam != null) Begin();
        }

        void Begin()
        {
            full = beam.intensity;
            beam.enabled = false;
        }

        void OnEnable() => Hers = this;
        void OnDisable()
        {
            if (Hers == this) Hers = null;
        }

        public void Toggle()
        {
            On = !On;
            fails = 0f;
            if (hand != null && click != null) hand.PlayOneShot(click);
        }

        /// <summary>Its contact is bad. For that long there is no light.</summary>
        public void Fail(float seconds)
        {
            if (On) fails = Mathf.Max(fails, seconds);
        }

        void LateUpdate() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            fails -= deltaTime;
            if (beam == null) return;
            warm = Shines ? Mathf.MoveTowards(warm, Steady, Warms * deltaTime) : 0f;
            beam.enabled = Shines;
            beam.intensity = full * warm;
            if (view == null) return;
            Quaternion yaw = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
            beam.transform.position = From + yaw * new Vector3(Aside, 0f, Ahead);
            beam.transform.rotation = Quaternion.Slerp(beam.transform.rotation, view.rotation, 1f - Mathf.Exp(-Follows * deltaTime));
        }

        Vector3 From => transform.position + Vector3.up * Chest;

        /// <summary>Whether its light falls on this place.</summary>
        public bool Falls(Vector3 at)
        {
            if (!Shines || view == null) return false;
            Vector3 way = at - From;
            return way.magnitude < Reaches && Vector3.Angle(view.forward, way) < HalfWay && Home.Clear(From, at, solid);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Hers = null;
    }
}
