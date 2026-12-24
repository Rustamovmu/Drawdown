using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>The town is too big to have all of it awake. What is further away than it can be seen sleeps until somebody comes.</summary>
    public class Pieces : MonoBehaviour
    {
        const float Edge = 18f;          // metres further away than it woke up, so that nothing blinks while she walks to and fro
        const int EachFrame = 6;

        [Serializable]
        public class Piece
        {
            public GameObject thing;
            public Vector3 middle;
            [Tooltip("How big it is, and from how far away it can be seen.")]
            public float radius, reach;

            public Piece(GameObject thing, Vector3 middle, float radius, float reach)
            {
                this.thing = thing;
                this.middle = middle;
                this.radius = radius;
                this.reach = reach;
            }
        }

        [SerializeField] Piece[] pieces = new Piece[0];

        Transform eye;
        int next;

        public int Count => pieces.Length;

        public void Configure(Piece[] all) => pieces = all;

        void Start() => LookAround(true);
        void Update() => LookAround(false);

        void LookAround(bool all)
        {
            if (eye == null)
            {
                if (Camera.main == null) return;
                eye = Camera.main.transform;
            }
            Look(eye.position, all);
        }

        /// <summary>Wakes what is near and puts to sleep what is far, a few at a time and never two at once awake.</summary>
        public void Look(Vector3 from, bool all = false)
        {
            for (int i = all ? pieces.Length : Mathf.Min(EachFrame, pieces.Length); i > 0; i--)
            {
                Piece one = pieces[next = (next + 1) % pieces.Length];
                if (one.thing == null) continue;
                float x = one.middle.x - from.x, z = one.middle.z - from.z, away = Mathf.Sqrt(x * x + z * z) - one.radius;
                bool awake = one.thing.activeSelf, should = away < one.reach + (awake ? Edge : 0f);
                if (awake == should) continue;
                one.thing.SetActive(should);
                if (should && !all) return;
            }
        }
    }
}
