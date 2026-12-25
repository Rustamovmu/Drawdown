using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// A house somebody lives in, though nobody has lived in it for years: where it ends, its doors and its lamps.
    /// Once whoever lives there has been torn to pieces it stays empty.
    /// </summary>
    public class Home : MonoBehaviour, IMortal
    {
        const float Lights = 0.62f;     // of a lamp's range: further away it is only a glimmer
        const float LeastLight = 0.4f, OutOfTheShade = 0.25f;

        static readonly List<Home> all = new List<Home>();

        [SerializeField] Vector3 middle, size;
        [SerializeField] Door[] doors = new Door[0];
        [SerializeField] Light[] lamps = new Light[0];
        [SerializeField] LayerMask solid = Physics.DefaultRaycastLayers;

        public Door[] Doors => doors;
        public Light[] Lamps => lamps;
        /// <summary>Nobody lives here any more.</summary>
        public bool Dead { get; private set; }

        /// <param name="theMiddle">Of the rooms, measured from the house itself.</param>
        public void Configure(Vector3 theMiddle, Vector3 itsSize, Door[] itsDoors, Light[] itsLamps)
        {
            middle = theMiddle;
            size = itsSize;
            doors = itsDoors;
            lamps = itsLamps;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public void Gone() => Dead = true;
        /// <summary>Somebody lives here again.</summary>
        public void Haunted() => Dead = false;

        /// <summary>The house this is in, or nothing under the open sky.</summary>
        public static Home Of(Vector3 at)
        {
            foreach (Home one in all) if (one.Contains(at)) return one;
            return null;
        }

        public bool Contains(Vector3 at)
        {
            Vector3 off = transform.InverseTransformPoint(at + Vector3.up * 0.5f) - middle;
            return Mathf.Abs(off.x) < size.x * 0.5f && Mathf.Abs(off.y) < size.y * 0.5f && Mathf.Abs(off.z) < size.z * 0.5f;
        }

        /// <summary>Somewhere on its floor.</summary>
        public Vector3 Somewhere(System.Random dice)
        {
            float Off(float wide) => ((float)dice.NextDouble() - 0.5f) * (wide - 0.8f);
            return transform.TransformPoint(middle + new Vector3(Off(size.x), -size.y * 0.5f + 0.2f, Off(size.z)));
        }

        /// <summary>Whether one of its lamps lights up this place.</summary>
        public bool LitAt(Vector3 at)
        {
            foreach (Light lamp in lamps)
            {
                if (lamp == null || !lamp.isActiveAndEnabled || lamp.intensity < LeastLight) continue;
                Vector3 from = lamp.transform.position;
                if (Vector3.Distance(from, at) < lamp.range * Lights && Clear(Vector3.MoveTowards(from, at, OutOfTheShade), at, solid)) return true;
            }
            return false;
        }

        /// <summary>Nothing solid stands between the two. People do not count: light goes round them.</summary>
        internal static bool Clear(Vector3 from, Vector3 to, LayerMask solid) =>
            !Physics.Linecast(from, to, out RaycastHit hit, solid & ~(1 << Townsperson.Layer), QueryTriggerInteraction.Ignore) || hit.collider is CharacterController;
    }
}
