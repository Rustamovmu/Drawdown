using System.Collections;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Being caught is not the end. The light goes out, and Wren comes round by the water with her tapes.</summary>
    public class WakeOnTheShore : MonoBehaviour
    {
        const float HoldsHerFor = 1.5f, Darkens = 0.7f, StaysDark = 2.6f, Lightens = 1.4f;

        [SerializeField] Lamplighter lamplighter;
        [SerializeField] PlayerMotor wren;
        [SerializeField] CanvasGroup dark;
        [SerializeField] CanvasGroup words;
        [SerializeField] Transform shore;
        [SerializeField] Crossing crossing;

        /// <summary>From the moment she is caught until she can move again.</summary>
        public bool Happening { get; private set; }

        void Awake()
        {
            dark.alpha = 0f;
            words.alpha = 0f;
            lamplighter.Caught += Begin;
        }

        void OnDestroy()
        {
            if (lamplighter != null) lamplighter.Caught -= Begin;
        }

        void Begin()
        {
            if (!Happening) StartCoroutine(Wake());
        }

        IEnumerator Wake()
        {
            Happening = true;
            var input = wren.GetComponent<PlayerInputReader>();
            bool played = input.enabled;
            input.enabled = false;

            yield return Pass(HoldsHerFor, _ => { });
            yield return Pass(Darkens, t => dark.alpha = t);
            if (crossing != null) crossing.SnapTo(Town.PellLake); // wherever it caught her, she comes round at home
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(shore.position, shore.rotation);
            body.enabled = true;
            yield return Pass(StaysDark, t => words.alpha = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 5f));
            words.alpha = 0f;
            input.enabled = played;
            yield return Pass(Lightens, t => dark.alpha = 1f - t);
            Happening = false;
        }

        IEnumerator Pass(float seconds, System.Action<float> each)
        {
            var input = wren.GetComponent<PlayerInputReader>();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                each(t / seconds);
                if (!input.enabled) wren.Tick(Vector2.zero, false, wren.Stance == Stance.Crouching, 0f, Time.deltaTime); // she cannot move, but she still stands on the ground
                yield return null;
            }
            each(1f);
        }
    }
}
