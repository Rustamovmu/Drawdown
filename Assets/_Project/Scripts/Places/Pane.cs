using UnityEngine;

namespace Drawdown
{
    /// <summary>Glass in a window. It breaks loudly, and then there is a way in. Its middle is here, and its right goes along the wall.</summary>
    public class Pane : MonoBehaviour, IBreaks
    {
        const float Thin = 0.3f, Thick = 2.5f, Carry = 34f, TapCarry = 8f;

        [SerializeField] GameObject glass;
        [SerializeField] Vector2 size = Vector2.one;
        [SerializeField] bool strong;

        float strain;

        public bool Broken { get; private set; }

        public void Configure(GameObject theGlass, float wide, float high, bool isStrong)
        {
            glass = theGlass;
            size = new Vector2(wide, high);
            strong = isStrong;
        }

        public void Struck(Blow blow)
        {
            if (Broken) return;
            strain += blow.Power;
            if (strain < (strong ? Thick : Thin))
            {
                Racket.Make(Racket.Kind.Tap, blow.At, TapCarry);
                return;
            }
            Broken = true;
            glass.SetActive(false); // not just invisible: whoever switches the towns over would switch it on again
            Splinters.Of(transform, size, transform.InverseTransformPoint(blow.At), blow.Way * Mathf.Clamp(blow.Power, 0.6f, 2.2f), glass.GetComponent<Renderer>().sharedMaterial);
            Racket.Make(Racket.Kind.Glass, transform.position, Carry);
        }
    }
}
