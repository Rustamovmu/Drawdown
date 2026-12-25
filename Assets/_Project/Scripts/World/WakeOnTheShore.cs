using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Being caught is not the end. The light goes out, and Wren comes round by the water with her tapes.</summary>
    public class WakeOnTheShore : MonoBehaviour
    {
        const float Darkens = 0.7f, StaysDark = 2.6f, Lightens = 1.4f;

        [SerializeField] Lamplighter lamplighter;
        [Tooltip("Everything else that can get hold of her.")]
        [SerializeField] MonoBehaviour[] others = new MonoBehaviour[0];
        [Tooltip("What she has learned, in two lines.")]
        [SerializeField] HandLettering[] lines = new HandLettering[0];
        [SerializeField] PlayerMotor wren;
        [SerializeField] CanvasGroup dark;
        [SerializeField] CanvasGroup words;
        [SerializeField] Transform shore;
        [SerializeField] Crossing crossing;

        readonly List<(IHunter, System.Action)> hunters = new List<(IHunter, System.Action)>();

        /// <summary>From the moment she is caught until she can move again.</summary>
        public bool Happening { get; private set; }
        /// <summary>Nothing takes her while the story tells its end.</summary>
        public bool Off { get; set; }
        /// <summary>What happens when she does not come round: some nights being caught is the end.</summary>
        public System.Action<IHunter> Instead { get; set; }
        /// <summary>Where she comes round. Some evenings the shore is somewhere else.</summary>
        public Transform Shore { get => shore; set => shore = value; }
        /// <summary>She lies there, and it is still dark.</summary>
        public event System.Action Washed;

        void Awake()
        {
            dark.alpha = 0f;
            words.alpha = 0f;
            foreach (var one in others.Append(lamplighter).OfType<IHunter>()) Include(one);
        }

        /// <summary>This one can get hold of her too.</summary>
        public void Include(IHunter it)
        {
            System.Action caught = () => Begin(it);
            it.Caught += caught;
            hunters.Add((it, caught));
        }

        /// <summary>It is not there any more.</summary>
        public void Forget(IHunter it)
        {
            foreach (var (_, caught) in hunters.Where(h => h.Item1 == it)) it.Caught -= caught;
            hunters.RemoveAll(h => h.Item1 == it);
        }

        void OnDestroy()
        {
            foreach (var (it, caught) in hunters) it.Caught -= caught;
        }

        void Begin(IHunter by)
        {
            if (Happening || Off) return;
            if (Instead != null) Instead(by);
            else StartCoroutine(Wake(by));
        }

        IEnumerator Wake(IHunter by)
        {
            Happening = true;
            for (int i = 0; i < lines.Length; i++) lines[i].Words = by.Lesson[i];
            var input = wren.GetComponent<PlayerInputReader>();
            bool played = input.enabled;
            input.enabled = false;

            yield return Pass(by.HoldsFor, _ => { });
            yield return Pass(Darkens, t => dark.alpha = t);
            if (crossing != null) crossing.SnapTo(Town.PellLake); // wherever it caught her, she comes round at home
            foreach (var (it, _) in hunters) it.LetGo();
            if (wren.TryGetComponent(out Rider rider)) rider.Fall();
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.SetPositionAndRotation(shore.position, shore.rotation);
            wren.Rest();
            body.enabled = true;
            Washed?.Invoke();
            if (wren.TryGetComponent(out Wounds wounds)) wounds.Restore(0, wounds.Bandages); // the night has done that much for her
            if (wren.TryGetComponent(out Breath breath)) breath.Rest();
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
                if (!input.enabled && wren.GetComponent<CharacterController>().enabled) wren.Tick(Vector2.zero, false, wren.Stance == Stance.Crouching, 0f, Time.deltaTime); // she cannot move, but she still stands on the ground
                yield return null;
            }
            each(1f);
        }
    }
}
